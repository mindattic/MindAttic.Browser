import "@mindattic/electron-react/styles.css";
import "@mindattic/electron-shell/styles.css";
import { defineApp, mountApp } from "@mindattic/electron-shell";
import { HomePage } from "./pages/HomePage";

const app = defineApp({
  name: "MindAttic Browser",
  pages: [{ id: "home", title: "Browser", path: "/", keepAlive: true, component: HomePage }],
});

// No backend until the UiHost is connected (M.BRWS-T110). The text is the chrome strip's placeholder, where the address
// bar goes (M.BRWS-T113).
mountApp(app, "#root", { bridge: false, frame: { titleBarCenter: "MindAttic Browser" } });
