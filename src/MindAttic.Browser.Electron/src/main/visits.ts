import type { MindAtticApp } from "@mindattic/electron-main";
import { app, session, type WebContents } from "electron";
import { PAGE_VIEW } from "../pageView";
import { PAGE_PARTITION } from "./pageGuard";
import { failureCode, type UiHostLink } from "./uiHostLink";

/** Visits kept while there is no UiHost. When there are more, the oldest is dropped. */
const MAX_WAITING = 20;
/** The kit gives a slow UiHost 3 minutes to start. The host stamps a visit when it arrives, so an older one is dropped. */
const MAX_WAIT_MS = 3 * 60_000;
const CALL_TIMEOUT_MS = 10_000;
/** A page may change its title many times a second; the latest is sent this often. */
const TITLE_INTERVAL_MS = 1_000;
/** The host's limits (docs/electron/CONTRACT.md). */
const MAX_ADDRESS = 8192;
const MAX_TITLE = 500;

type Log = ReturnType<MindAtticApp["logger"]["forCategory"]>;

interface Visit {
  readonly url: string;
  readonly at: number;
  title: string | undefined;
  /** The title the host has, or was last sent. */
  sentTitle?: string | undefined;
  recorded: boolean;
  retitling: boolean;
}

/** Sends visits to the UiHost in order, one at a time. No log line here holds an address or a title. */
class VisitSender {
  readonly #waiting: Visit[] = [];
  #sending = false;
  #dropped = 0;

  constructor(
    private readonly link: UiHostLink,
    private readonly log: Log,
  ) {
    link.onOpen(() => void this.#send());
  }

  add(visit: Visit): void {
    this.#waiting.push(visit);
    if (this.#waiting.length > MAX_WAITING) {
      this.#waiting.shift();
      this.#dropped++;
    }
    void this.#send();
  }

  retitle(visit: Visit, title: string): void {
    visit.title = title;
    void this.#sendTitle(visit);
  }

  async #send(): Promise<void> {
    if (this.#sending) return;
    this.#sending = true;
    while (this.link.isOpen) {
      const visit = this.#waiting.shift();
      if (!visit) break;
      if (Date.now() - visit.at > MAX_WAIT_MS) {
        this.#dropped++;
        continue;
      }
      const { url, title } = visit;
      try {
        await this.link.call("browser.visit.record", { url, ...(title === undefined ? {} : { title }) }, { timeoutMs: CALL_TIMEOUT_MS });
        visit.recorded = true;
        visit.sentTitle = title;
        void this.#sendTitle(visit);
      } catch (error) {
        const code = failureCode(error);
        if (code === "notConnected") {
          // It was never sent, so the next connection can take it.
          this.#waiting.unshift(visit);
          break;
        }
        // The host may have recorded it before the answer was lost: a second try could record it twice.
        this.log("warn", `A visit may be missing from the history: the UiHost didn't confirm it (${code}).`);
      }
    }
    this.#sending = false;
    if (this.#dropped > 0 && this.link.isOpen) {
      this.log("warn", `${String(this.#dropped)} visits are missing from the history: the UiHost was away too long.`);
      this.#dropped = 0;
    }
  }

  /** Until the visit is recorded this does nothing: its title goes with it, and a later one is sent right after. */
  async #sendTitle(visit: Visit): Promise<void> {
    if (!visit.recorded || visit.retitling) return;
    visit.retitling = true;
    while (this.link.isOpen && visit.title !== undefined && visit.title !== visit.sentTitle) {
      visit.sentTitle = visit.title;
      try {
        await this.link.call("browser.title.update", { url: visit.url, title: visit.title }, { timeoutMs: CALL_TIMEOUT_MS });
      } catch (error) {
        // Not tried again; the page's next title is.
        this.log("debug", `The UiHost didn't take a page's title (${failureCode(error)}).`);
        break;
      }
    }
    visit.retitling = false;
  }
}

const withoutFragment = (url: string): string => url.split("#", 1)[0] ?? "";

const isRecordable = (url: string): boolean => /^https?:/i.test(url) && url.length <= MAX_ADDRESS;

/**
 * Follows one page and hands over a visit each time its main frame has finished loading an http(s) page, as the WPF
 * Browser does on a successful NavigationCompleted. Not for a failed load, which never reaches `did-navigate`, for an
 * HTTP error, or for an address that only redirected.
 */
function followPage(contents: WebContents, isPageView: () => boolean, sender: VisitSender): void {
  /** The page that has opened and is still loading. */
  let loading: string | undefined;
  /** The visit whose title the page's title is. */
  let visit: Visit | undefined;
  let nextTitle: string | undefined;
  let titleTimer: NodeJS.Timeout | undefined;

  const leaveVisit = (): void => {
    clearTimeout(titleTimer);
    titleTimer = undefined;
    visit = undefined;
  };

  contents.on("did-navigate", (_event, url, httpResponseCode) => {
    leaveVisit();
    // -1 when there was no HTTP answer, as for a page restored on going back.
    loading = httpResponseCode < 400 ? url : undefined;
  });
  contents.on("did-navigate-in-page", (_event, url, isMainFrame) => {
    if (!isMainFrame) return;
    if (loading !== undefined) loading = url;
    // The page has moved itself to another address, which its titles are now of.
    if (visit && withoutFragment(visit.url) !== withoutFragment(url)) leaveVisit();
  });
  contents.on("did-fail-load", (_event, _code, _description, url, isMainFrame) => {
    if (isMainFrame && url === loading) loading = undefined;
  });
  contents.on("did-finish-load", () => {
    const url = loading;
    loading = undefined;
    if (url === undefined || !isRecordable(url) || !isPageView()) return;
    const title = contents.getTitle().trim().slice(0, MAX_TITLE);
    // Chromium gives a page without a title its address as one.
    const hasTitle = title !== "" && !url.includes(title);
    visit = { url, at: Date.now(), title: hasTitle ? title : undefined, recorded: false, retitling: false };
    sender.add(visit);
  });
  contents.on("page-title-updated", (_event, title, explicitSet) => {
    if (!visit || !explicitSet || title.trim() === "") return;
    nextTitle = title.trim().slice(0, MAX_TITLE);
    titleTimer ??= setTimeout(() => {
      titleTimer = undefined;
      if (visit && nextTitle !== undefined) sender.retitle(visit, nextTitle);
    }, TITLE_INTERVAL_MS);
  });
  contents.once("destroyed", leaveVisit);
}

/**
 * Sends the page view's visits and titles to the UiHost, which keeps the history. Browsing never waits for it: without
 * a UiHost a few visits wait a few minutes in memory, and the rest are dropped.
 */
export function recordVisits(kit: MindAtticApp, link: UiHostLink): void {
  const sender = new VisitSender(link, kit.logger.forCategory("visits"));
  app.on("web-contents-created", (_event, contents) => {
    if (contents.session !== session.fromPartition(PAGE_PARTITION)) return;
    // Asked later: the kit lists the view only after its page is made.
    followPage(contents, () => kit.browsers.get(PAGE_VIEW) === contents, sender);
  });
}
