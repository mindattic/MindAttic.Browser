import { createApp } from "@mindattic/electron-main";
import { app } from "electron";
import { PAGE_VIEW } from "../pageView";
import { guardPageNavigation, LOCAL_SITE, PAGE_PARTITION, refuseClientCertificates } from "./pageGuard";
import { openPopups } from "./popups";
import { useProfileFolder } from "./profileFolder";
import { serveSite } from "./siteHost";
import { linkUiHost } from "./uiHostLink";
import { recordVisits } from "./visits";

/** Until the home page setting comes from the UiHost: that setting's default (BrowserSettings.DefaultHomePage). */
const START_PAGE = "https://mindattic.com/";

useProfileFolder();
const warn = (message: string): void => {
  void starting.then((kit) => kit?.logger.forCategory("page")("warn", message));
};
const refusedAddress = (protocol: string): void => {
  warn(`The page was kept from opening an address of a kind not allowed here (${protocol}).`);
};
guardPageNavigation(refusedAddress);
refuseClientCertificates(() => {
  warn("A site asked for a client certificate; none was sent.");
});
// Before createApp, whose window and page come after its own wait for the same event.
if (LOCAL_SITE) {
  const site = LOCAL_SITE;
  void app.whenReady().then(() => {
    serveSite(site, PAGE_PARTITION);
  });
}

// The page shows any site on the web. The kit gives its view no preload, the sandbox, context isolation, no Node, and
// no permission that isn't named here; Electron refuses a bad certificate unless a "certificate-error" handler accepts
// it, and there is none. No DevTools port is opened: it would let any program on this computer drive the app.
const starting = createApp({
  name: "browser",
  title: "MindAttic Browser",
  logName: "MindAttic.Browser",
  // The WPF MainWindow's numbers.
  window: { width: 1600, height: 900, minWidth: 560, minHeight: 320 },
  // The kit refuses new windows until openPopups takes over from it.
  browsers: { [PAGE_VIEW]: { partition: PAGE_PARTITION, url: LOCAL_SITE?.url ?? START_PAGE, popups: "deny" } },
  bridgeRole: "electron",
  // The kit reuses the user's running UiHost or starts one, and starts it again when it dies.
  backend: {
    appName: "MindAttic.Browser",
    devPath: "../MindAttic.Browser.UiHost/bin/Debug/net10.0/MindAttic.Browser.UiHost.exe",
  },
});

void starting.then((kit) => {
  if (!kit) return;
  openPopups(kit, refusedAddress);
  if (kit.backend) recordVisits(kit, linkUiHost(kit.backend));
});
