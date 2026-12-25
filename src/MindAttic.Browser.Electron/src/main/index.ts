import { createApp } from "@mindattic/electron-main";
import { PAGE_VIEW } from "../pageView";
import { guardPageNavigation, PAGE_PARTITION } from "./pageGuard";
import { useProfileFolder } from "./profileFolder";
import { linkUiHost } from "./uiHostLink";
import { recordVisits } from "./visits";

/** Until the home page setting comes from the UiHost: that setting's default (BrowserSettings.DefaultHomePage). */
const START_PAGE = "https://mindattic.com/";

useProfileFolder();
guardPageNavigation((protocol) => {
  void starting.then((kit) => {
    kit?.logger.forCategory("page")("warn", `The page was kept from opening an address of a kind not allowed here (${protocol}).`);
  });
});

// The page shows any site on the web. The kit gives its view no preload, the sandbox, context isolation, no Node, and
// no permission that isn't named here; Electron refuses a bad certificate unless a "certificate-error" handler accepts
// it, and there is none. No DevTools port is opened: it would let any program on this computer drive the app.
const starting = createApp({
  name: "browser",
  title: "MindAttic Browser",
  logName: "MindAttic.Browser",
  // The WPF MainWindow's numbers.
  window: { width: 1600, height: 900, minWidth: 560, minHeight: 320 },
  // New windows are refused until popups are built (M.BRWS-T115).
  browsers: { [PAGE_VIEW]: { partition: PAGE_PARTITION, url: START_PAGE, popups: "deny" } },
  bridgeRole: "electron",
  // The kit reuses the user's running UiHost or starts one, and starts it again when it dies.
  backend: {
    appName: "MindAttic.Browser",
    devPath: "../MindAttic.Browser.UiHost/bin/Debug/net10.0/MindAttic.Browser.UiHost.exe",
  },
});

void starting.then((kit) => {
  if (kit?.backend) recordVisits(kit, linkUiHost(kit.backend));
});
