import { Readable } from "node:stream";
import { app, net, session, type Session } from "electron";
import type { LocalSite } from "./launchSite";
import { refusal, serveFile } from "./siteFiles";

/** A request reaches the handler right after it is announced; an older note is of one that was cancelled. */
const NOTE_LIFETIME_MS = 30_000;
const NULL_BODY_STATUSES = new Set([204, 205, 304]);
/** What an element of the page loads. Its script can't read these unless the element asks for CORS. */
const ELEMENT_KINDS = new Set(["image", "media", "object", "script", "stylesheet"]);

type Kind = "mainFrame" | "subFrame" | "element" | "script";

const withoutFragment = (url: string): string => url.split("#", 1)[0] ?? "";

/** Short-lived notes on the addresses about to be requested. */
class Notes<T> {
  readonly #notes = new Map<string, { value: T; at: number }[]>();

  add(url: string, value: T): void {
    const now = Date.now();
    for (const [key, notes] of this.#notes) {
      const fresh = notes.filter(({ at }) => now - at < NOTE_LIFETIME_MS);
      if (fresh.length > 0) this.#notes.set(key, fresh);
      else this.#notes.delete(key);
    }
    const key = withoutFragment(url);
    this.#notes.set(key, [...(this.#notes.get(key) ?? []), { value, at: now }]);
  }

  /** Takes every note on `url`, or only the oldest. */
  take(url: string, all: boolean): T[] {
    const key = withoutFragment(url);
    const now = Date.now();
    const notes = (this.#notes.get(key) ?? []).filter(({ at }) => now - at < NOTE_LIFETIME_MS);
    const taken = all ? notes.splice(0) : notes.splice(0, 1);
    if (notes.length > 0) this.#notes.set(key, notes);
    else this.#notes.delete(key);
    return taken.map(({ value }) => value);
  }
}

/**
 * Tells what a request of `pages` is for, which a protocol handler isn't told. When it can't tell, or a script asks for
 * an address that is also being opened, the answer is "script", the kind that may do least.
 */
function watchKinds(pages: Session): (url: string) => Kind {
  const navigations = new Notes<"mainFrame" | "subFrame">();
  const loads = new Notes<"element" | "script">();
  app.on("web-contents-created", (_event, contents) => {
    if (contents.session !== pages) return;
    const note = (details: {
      readonly url: string;
      readonly isMainFrame: boolean;
      readonly isSameDocument: boolean;
    }): void => {
      if (!details.isSameDocument) navigations.add(details.url, details.isMainFrame ? "mainFrame" : "subFrame");
    };
    contents.on("did-start-navigation", note);
    contents.on("did-redirect-navigation", note);
  });
  pages.webRequest.onBeforeRequest({ urls: ["https://*/*"] }, (details, callback) => {
    const { initiatorOrigin, resourceType, url } = details;
    // Electron calls this app's own requests "mainFrame" too, so the pages' navigations are noted above instead.
    if (initiatorOrigin !== undefined && resourceType !== "mainFrame" && resourceType !== "subFrame") {
      loads.add(url, ELEMENT_KINDS.has(resourceType) ? "element" : "script");
    }
    callback({});
  });
  return (url) => {
    const [load] = loads.take(url, false);
    if (load !== undefined) {
      navigations.take(url, true);
      return load;
    }
    return navigations.take(url, false)[0] ?? "script";
  };
}

/** Sends a request on to the web. `cors` has Chromium refuse an answer that doesn't let `cors` read it. */
async function sendOn(
  request: Request,
  pages: Session,
  credentials: "include" | "omit",
  cors?: string,
): Promise<Response> {
  const body = request.body ? Buffer.from(await request.arrayBuffer()) : undefined;
  return new Promise((resolve, reject) => {
    // A redirect goes back to the page, which then asks for the new address: it has to know where it is.
    const outgoing = net.request({
      method: request.method,
      url: request.url,
      session: pages,
      credentials,
      redirect: "manual",
      bypassCustomProtocolHandlers: true,
    });
    for (const [name, value] of request.headers) {
      if (name !== "host" && name !== "content-length") outgoing.setHeader(name, value);
    }
    if (/^https?:/.test(request.referrer)) outgoing.setHeader("Referer", request.referrer);
    if (cors !== undefined) {
      outgoing.setHeader("Origin", cors);
      outgoing.setHeader("Sec-Fetch-Mode", "cors");
    }

    const answer = (
      status: number,
      raw: Readonly<Record<string, string | string[]>>,
      content: ReadableStream<Uint8Array> | null,
    ): void => {
      const headers = new Headers();
      for (const [name, values] of Object.entries(raw)) {
        for (const value of [values].flat()) headers.append(name, Buffer.from(value).toString("latin1"));
      }
      // The body arrives here already decoded.
      if (headers.has("content-encoding")) {
        headers.delete("content-encoding");
        headers.delete("content-length");
      }
      resolve(new Response(content, { status, headers }));
    };
    const attempt = (act: () => void): void => {
      try {
        act();
      } catch (error) {
        outgoing.abort();
        reject(error instanceof Error ? error : new Error(String(error)));
      }
    };
    outgoing.on("redirect", (status, _method, _url, headers) => {
      attempt(() => {
        answer(status, headers, null);
      });
    });
    outgoing.on("response", (message) => {
      attempt(() => {
        const empty = request.method === "HEAD" || NULL_BODY_STATUSES.has(message.statusCode);
        // Electron's IncomingMessage is a Node Readable, which its types leave out.
        const content = empty
          ? null
          : (Readable.toWeb(message as unknown as Readable) as unknown as ReadableStream<Uint8Array>);
        answer(message.statusCode, message.headers, content);
      });
    });
    // After a redirect was handed back, this reports the request it ended.
    outgoing.on("error", reject);
    outgoing.end(body);
  });
}

/**
 * Shows `site.folder` as `https://<site.host>/` in the pages of `partition`, with no web server. Only the site's own
 * pages can read it: another site can link to it, and gets a refusal for everything else.
 *
 * Electron can only take over https as a whole, and then checks no request against CORS. So a request for another site
 * is sent on with the check put back: a script's is made as a CORS request without cookies, and an element's (an image,
 * a script tag) without cookies. That is also why a site gets a partition of its own, away from the owner's logins.
 *
 * Call it once, when the app is ready and before the first page is made.
 */
export function serveSite(site: LocalSite, partition: string): void {
  const pages = session.fromPartition(partition);
  const kindOf = watchKinds(pages);
  const siteOrigin = `https://${site.host}`;
  pages.protocol.handle("https", async (request) => {
    const { origin } = new URL(request.url);
    // Set by Electron, not by the page; absent when the app itself opens the address.
    const { initiatorOrigin: initiator } = request as Request & { readonly initiatorOrigin?: string };
    const kind = kindOf(request.url);
    const isOwn = initiator === undefined || initiator === origin;
    if (origin === siteOrigin) {
      return isOwn || kind === "mainFrame"
        ? serveFile(site.folder, request)
        : refusal(403, "Only this site's own pages can read it.");
    }
    try {
      if (isOwn || kind === "mainFrame" || kind === "subFrame") return await sendOn(request, pages, "include");
      return await sendOn(request, pages, "omit", kind === "script" ? initiator : undefined);
    } catch {
      return Response.error();
    }
  });
}
