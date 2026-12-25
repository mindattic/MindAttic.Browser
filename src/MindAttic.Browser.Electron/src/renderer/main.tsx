import "@mindattic/electron-react/styles.css";
import "@mindattic/electron-shell/styles.css";
import { defineApp, mountApp } from "@mindattic/electron-shell";
import contract from "../../contract";
import { HomePage } from "./pages/HomePage";

const app = defineApp({
  name: "MindAttic Browser",
  pages: [{ id: "home", title: "Browser", path: "/", keepAlive: true, component: HomePage }],
});

// The text is the chrome strip's placeholder, where the address bar goes (M.BRWS-T113).
mountApp(app, "#root", { contract, role: "electron", frame: { titleBarCenter: "MindAttic Browser" } });
