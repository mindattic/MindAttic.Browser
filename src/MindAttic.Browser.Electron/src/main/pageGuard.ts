import { app, session, type WebContents } from "electron";
import { launchSite } from "./launchSite";

/** The local folder this launch shows as a site, if it names one. */
export const LOCAL_SITE = launchSite();

/**
 * The browsed page's session: its cookies and storage, never the app's own. A local site has one apart from the
 * everyday logins (serveSite says why).
 */
export const PAGE_PARTITION = LOCAL_SITE ? "persist:site" : "persist:page";

/** What the page may show in its main frame. Not `file:`: a local site has an https address of its own. */
const PAGE_PROTOCOLS = new Set(["http:", "https:", "about:"]);

function protocolOf(url: string): string {
  try {
    return new URL(url).protocol;
  } catch {
    return "an invalid address";
  }
}

/**
 * Stops `contents` from taking its main frame to anything but http, https and about, by a link, a script or a redirect;
 * `refused` gets the scheme only, as an address may be private.
 */
export function guardPage(contents: WebContents, refused: (protocol: string) => void): void {
  const guard = (event: { readonly url: string; readonly isMainFrame: boolean; preventDefault(): void }): void => {
    if (!event.isMainFrame) return;
    const protocol = protocolOf(event.url);
    if (PAGE_PROTOCOLS.has(protocol)) return;
    event.preventDefault();
    refused(protocol);
  };
  contents.on("will-navigate", guard);
  contents.on("will-redirect", guard);
}

/**
 * Guards every page in PAGE_PARTITION with guardPage. The kit checks the addresses the app itself opens. Call it before
 * createApp, so that no page is made without it.
 */
export function guardPageNavigation(refused: (protocol: string) => void): void {
  app.on("web-contents-created", (_event, contents) => {
    if (contents.session === session.fromPartition(PAGE_PARTITION)) guardPage(contents, refused);
  });
}

/**
 * Sends no client certificate to a site that asks for one. Electron would send the first that fits, without a word, and
 * with it who the owner is. Every session of the app is covered.
 */
export function refuseClientCertificates(refused: () => void): void {
  app.on("select-client-certificate", (event, _contents, _url, _certificates, callback) => {
    event.preventDefault();
    callback();
    refused();
  });
}
