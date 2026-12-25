/** Options for `mindattic-electron` (build, dev, release); everything left out is the kit's default. */
export default {
  appName: "MindAttic.Browser",
  main: { bundle: [/^@mindattic\//] },
  builder: {
    appId: "com.mindattic.browser",
    icon: "../../assets/browser.ico",
    config: { productName: "MindAttic.Browser.Electron", executableName: "MindAttic.Browser.Electron" },
  },
};
