import { app, session } from "electron";

/** The browsed page's session: its cookies and storage, never the app's own. */
export const PAGE_PARTITION = "persist:page";

/** What the page may show in its main frame. `file:` and every other scheme wait for local sites (M.BRWS-T115). */
const PAGE_PROTOCOLS = new Set(["http:", "https:", "about:"]);

function protocolOf(url: string): string {
  try {
    return new URL(url).protocol;
  } catch {
    return "an invalid address";
  }
}

/**
 * Stops every page in PAGE_PARTITION from taking its main frame to anything but http, https and about, by a link, a
 * script or a redirect; `refused` gets the scheme only, as an address may be private. The kit checks the addresses the
 * app itself opens. Call it before createApp, so that no page is made without it.
 */
export function guardPageNavigation(refused: (protocol: string) => void): void {
  app.on("web-contents-created", (_event, contents) => {
    if (contents.session !== session.fromPartition(PAGE_PARTITION)) return;
    const guard = (event: { readonly url: string; readonly isMainFrame: boolean; preventDefault(): void }): void => {
      if (!event.isMainFrame) return;
      const protocol = protocolOf(event.url);
      if (PAGE_PROTOCOLS.has(protocol)) return;
      event.preventDefault();
      refused(protocol);
    };
    contents.on("will-navigate", guard);
    contents.on("will-redirect", guard);
  });
}
