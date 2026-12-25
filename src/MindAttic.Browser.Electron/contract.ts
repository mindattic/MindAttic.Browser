import { defineContract } from "@mindattic/electron-bridge/contract";

/** The one contract the renderer and MindAttic.Browser.UiHost are typed by. Its calls and state come with M.BRWS-T127. */
export default defineContract({
  name: "MindAtticBrowser",
  namespace: "MindAttic.Browser.Contract",
  methods: {},
  state: {},
});
