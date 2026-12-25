import { browserUrl, type MindAtticApp } from "@mindattic/electron-main";
import {
  app,
  BrowserWindow,
  screen,
  session,
  type BrowserWindowConstructorOptions,
  type HandlerDetails,
  type Rectangle,
  type WebContents,
  type WindowOpenHandlerResponse,
} from "electron";
import { PAGE_VIEW } from "../pageView";
import { guardPage, PAGE_PARTITION } from "./pageGuard";

/** Electron has no popup blocker, so a page could open windows without end. */
const MAX_POPUPS = 8;
const DEFAULT_SIZE = { width: 800, height: 600 };
const MIN_SIZE = { width: 240, height: 160 };

type Log = ReturnType<MindAtticApp["logger"]["forCategory"]>;

/** The size and place in window.open's features; undefined when they have neither, as for a plain new tab. */
function requestedPlace(features: string): Partial<Rectangle> | undefined {
  const values = new Map<string, number>();
  for (const pair of features.split(/[,\s]+(?=[a-z])/i)) {
    const [name = "", value = ""] = pair.split("=");
    const number = Number.parseInt(value, 10);
    if (Number.isFinite(number)) values.set(name.trim().toLowerCase(), number);
  }
  const place: Partial<Rectangle> = {};
  const read = (key: keyof Rectangle, ...names: string[]): void => {
    const value = names.map((name) => values.get(name)).find((found) => found !== undefined);
    if (value !== undefined) place[key] = value;
  };
  read("width", "width", "innerwidth");
  read("height", "height", "innerheight");
  read("x", "left", "screenx");
  read("y", "top", "screeny");
  return Object.keys(place).length > 0 ? place : undefined;
}

const between = (value: number, low: number, high: number): number =>
  Math.max(low, Math.min(value, Math.max(low, high)));

/** The popup's place, whole on one screen: a page can't hide a window. Without a position it is centred on `owner`. */
function placeOnScreen(place: Partial<Rectangle>, owner: Rectangle): Rectangle {
  const wanted = { ...DEFAULT_SIZE, ...place };
  const near = {
    x: wanted.x ?? Math.round(owner.x + (owner.width - wanted.width) / 2),
    y: wanted.y ?? Math.round(owner.y + (owner.height - wanted.height) / 2),
  };
  const { workArea } = screen.getDisplayNearestPoint(near);
  const width = between(wanted.width, MIN_SIZE.width, workArea.width);
  const height = between(wanted.height, MIN_SIZE.height, workArea.height);
  return {
    x: between(near.x, workArea.x, workArea.x + workArea.width - width),
    y: between(near.y, workArea.y, workArea.y + workArea.height - height),
    width,
    height,
  };
}

function hostOf(url: string): string {
  try {
    return new URL(url).host;
  } catch {
    return "";
  }
}

class PagePopups {
  readonly #open = new Set<BrowserWindow>();

  constructor(
    private readonly getOwner: () => BrowserWindow | undefined,
    private readonly log: Log,
    private readonly refused: (protocol: string) => void,
  ) {}

  /** Decides what a new window of `contents` becomes: the WPF Browser's NewWindowRequested. */
  attach(contents: WebContents): void {
    contents.setWindowOpenHandler((details) => {
      const place = requestedPlace(details.features);
      if (place) return this.#allow(details.url, place);
      this.#openHere(contents, details);
      return { action: "deny" };
    });
  }

  #allow(url: string, place: Partial<Rectangle>): WindowOpenHandlerResponse {
    const owner = this.getOwner();
    // A sign-in often opens an empty window first and sends it to the address after.
    const isAllowed = url === "" || browserUrl(url) !== undefined;
    if (!owner || owner.isDestroyed() || !isAllowed || this.#open.size >= MAX_POPUPS) {
      this.log(
        "warn",
        isAllowed
          ? "A popup was refused: too many are open."
          : "A popup was refused: its address is of a kind not allowed here.",
      );
      return { action: "deny" };
    }
    return {
      action: "allow",
      // Going to another site in the page must not end a sign-in; the main window closing does.
      outlivesOpener: true,
      createWindow: (options) => this.#create(owner, placeOnScreen(place, owner.getBounds()), options),
    };
  }

  #create(owner: BrowserWindow, bounds: Rectangle, options: BrowserWindowConstructorOptions): WebContents {
    // Electron passes the page it made, tied to its opener, in `webContents`, which its types leave out. Nothing else is
    // taken from `options`: the page chose those, and could ask for a window without a frame or on top of all others.
    const { webContents: contents } = options as BrowserWindowConstructorOptions & {
      readonly webContents: WebContents;
    };
    const own: BrowserWindowConstructorOptions & { readonly webContents: WebContents } = {
      ...bounds,
      minWidth: MIN_SIZE.width,
      minHeight: MIN_SIZE.height,
      parent: owner,
      autoHideMenuBar: true,
      title: "MindAttic Browser",
      webContents: contents,
    };
    const window = new BrowserWindow(own);
    window.removeMenu();
    this.#open.add(window);
    const closeWithOwner = (): void => {
      if (!window.isDestroyed()) window.destroy();
    };
    owner.once("closed", closeWithOwner);
    window.once("closed", () => {
      this.#open.delete(window);
      owner.removeListener("closed", closeWithOwner);
    });
    this.#release(contents);
    this.attach(contents);

    // There is no address bar here, so the title says whose page it is.
    const retitle = (): void => {
      const host = hostOf(contents.getURL());
      window.setTitle([contents.getTitle(), host, "MindAttic Browser"].filter((part) => part !== "").join(" — "));
    };
    window.on("page-title-updated", (event) => {
      event.preventDefault();
      retitle();
    });
    contents.on("did-navigate", retitle);
    // Electron would keep the window open without a word.
    contents.on("will-prevent-unload", (event) => {
      event.preventDefault();
    });
    return contents;
  }

  /**
   * The kit takes a popup for a window of the app: it holds it to the app's own address and logs its console. Its page
   * is the web's, so those rules go, and the page view's take their place.
   */
  #release(contents: WebContents): void {
    contents.removeAllListeners("will-navigate");
    contents.removeAllListeners("will-redirect");
    contents.removeAllListeners("console-message");
    guardPage(contents, this.refused);
  }

  /** Opens a new-tab link, and the form it posts, in the same view. */
  #openHere(contents: WebContents, { url, referrer, postBody }: HandlerDetails): void {
    const target = browserUrl(url);
    if (target === undefined || target === "about:blank") {
      this.log("warn", "A new tab was refused: it was empty, or its address is of a kind not allowed here.");
      return;
    }
    const boundary = postBody?.boundary ? `; boundary=${postBody.boundary}` : "";
    contents
      .loadURL(target, {
        httpReferrer: referrer,
        ...(postBody
          ? { postData: postBody.data, extraHeaders: `Content-Type: ${postBody.contentType}${boundary}` }
          : {}),
      })
      // The view reports a failed load.
      .catch(() => undefined);
  }
}

/** Keeps the page view's plain new-tab links in the view, and opens its sized popups as child windows. */
export function openPopups(kit: MindAtticApp, refused: (protocol: string) => void): void {
  const popups = new PagePopups(() => kit.mainWindow, kit.logger.forCategory("popups"), refused);
  const attachView = (contents: WebContents): void => {
    if (!contents.isDestroyed() && kit.browsers.get(PAGE_VIEW) === contents) popups.attach(contents);
  };
  app.on("web-contents-created", (_event, contents) => {
    if (contents.session !== session.fromPartition(PAGE_PARTITION)) return;
    // The kit lists the view, and sets its own handler, right after its page is made.
    setImmediate(attachView, contents);
  });
  const open = kit.browsers.get(PAGE_VIEW);
  if (open) attachView(open);
}
