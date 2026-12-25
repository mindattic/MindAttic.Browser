import { defineContract, t } from "@mindattic/electron-bridge/contract";

// Every call, state path and event between the app and MindAttic.Browser.UiHost. What each does in full, the limits on
// what is sent and the error codes: docs/electron/CONTRACT.md. A build of the UiHost generates its C# from this file.
//
// A description that starts with a ticket in brackets is of something not built yet: a call to it is refused with
// -32601, and state or an event never comes.
//
// Not here, because the host has no part in it: moving the page (back, forward, reload, its DevTools), the clipboard,
// the crop's own window, and which windows are open. Recording has no ticket.

/** Cropping and packing the largest picture can outlast the default timeout. */
const SCREENSHOT_TIMEOUT_MS = 120_000;

const time = (what: string) => t.string().describe(`${what} ISO 8601 with an offset.`);

const Done = t.object({}).named("Done").describe("The answer of a method that has nothing to return.");
const NoParams = t.object({}).named("NoParams");
const PageRef = t.object({ url: t.string() }).named("PageRef");
const Page = t.object({ url: t.string(), title: t.optional(t.string()) }).named("Page");

const Saved = t
  .object({ saved: t.boolean() })
  .named("SavedResult")
  .describe("Not saved when the settings file couldn't be written: the change shows, and is saved with the next one.");

const CropBox = t
  .object({ x: t.integer(), y: t.integer(), width: t.integer(), height: t.integer() })
  .named("CropBox")
  .describe("A part of the picture, in its own pixels.");

const FavoriteItem = t
  .object({ url: t.string(), title: t.string(), addedAt: time("When it was starred.") })
  .named("FavoriteItem");

const HistoryItem = t
  .object({ url: t.string(), title: t.string(), visitedAt: time("When it was opened.") })
  .named("HistoryItem");

export default defineContract({
  name: "MindAtticBrowser",
  namespace: "MindAttic.Browser.Contract",
  methods: {
    "browser.url.normalize": {
      params: t.object({ text: t.string() }).named("UrlNormalizeParams"),
      result: t.object({ url: t.string() }).named("UrlResult"),
      description: "What the address bar's text opens: an address, or a search for it.",
    },
    "browser.visit.record": {
      params: Page,
      result: Saved,
      description: "A page has loaded: adds it to the history.",
    },
    "browser.title.update": {
      params: t.object({ url: t.string(), title: t.string() }).named("TitleUpdateParams"),
      result: t
        .object({ updated: t.boolean() })
        .named("UpdatedResult")
        .describe("Not updated when no visit to the address is kept, or it has that title."),
      description: "The page's title came, or changed, after its visit was recorded. A blank one is ignored.",
    },
    "browser.favorites.star": {
      params: Page,
      result: Saved,
      description: "Stars the page; one starred before gets its old entry back.",
    },
    "browser.favorites.unstar": {
      params: PageRef,
      result: Saved,
      description: "Marks the favorite removed.",
    },
    "browser.favorites.isStarred": {
      params: PageRef,
      result: t.object({ starred: t.boolean() }).named("StarredResult"),
      description:
        "(M.BRWS-T117) Whether the page is a favorite. The host tells, as favorites are kept with secrets in their addresses redacted. Ask again when browser.favorites changes.",
    },
    "browser.history.read": {
      params: t
        .object({
          end: t.integer().describe("Where to stop, counted from the oldest visit, which is 0; the visit at end is not included."),
          count: t.integer().describe("How many visits to read at most, 1 to 500."),
        })
        .named("HistoryReadParams"),
      result: t
        .object({
          entries: t.array(HistoryItem).describe("Newest last, as in browser.history."),
          start: t.integer().describe("Where the first entry is, and the end of the next page; 0 when there is nothing older."),
        })
        .named("HistoryPage"),
      description:
        "(M.BRWS-T121) Reads visits older than browser.history holds; the first page ends at its total less its number of entries. New visits go on at the other end, so they don't move a page. An end past the last visit counts as the last.",
    },
    "browser.history.flushNext": {
      params: NoParams,
      result: t
        .object({
          count: t.integer().describe("0 when the history was empty already."),
          label: t.string().describe("What was cleared, e.g. 'the last hour'."),
          saved: t.boolean(),
        })
        .named("FlushResult"),
      description: "Clears the narrowest of 15 minutes, an hour, a day, a week and all time that has a visit in it.",
    },
    "browser.pinned.toggle": {
      params: t
        .object({ id: t.string().describe("screenshot, record, openFolder, history, autowebnav or settings.") })
        .named("PinnedToggleParams"),
      result: t.object({ pinned: t.boolean(), saved: t.boolean() }).named("PinnedResult"),
      description: "Gives a cog action its own toolbar button, or takes it away.",
    },
    "browser.settings.open": {
      params: NoParams,
      result: t
        .object({ opened: t.boolean(), filePath: t.string().describe("The file to edit when Vault isn't installed.") })
        .named("OpenSettingsResult"),
      description: "Opens the browser's tab in MindAttic Vault, unless it isn't installed; its edits come back as state.",
    },
    "browser.capture.saveScreenshot": {
      params: t
        .object({
          png: t.string().describe("Base64, without a data: prefix."),
          crop: t.optional(CropBox),
          url: t.optional(t.string()).describe("The page's address, which the file is named after."),
        })
        .named("SaveScreenshotParams"),
      result: t.object({ file: t.string().describe("Its full path.") }).named("ScreenshotResult"),
      timeoutMs: SCREENSHOT_TIMEOUT_MS,
      description: "Crops the picture and saves it in the capture folder, under the page's site and the time.",
    },
    "browser.capture.openFolder": {
      params: t.object({ url: t.optional(t.string()) }).named("OpenFolderParams"),
      result: t
        .object({ folder: t.string(), opened: t.boolean() })
        .named("OpenFolderResult")
        .describe("Not opened when the folder isn't there yet."),
      description: "Opens the page's capture folder in Explorer, or the whole one when the site has no captures yet.",
    },
    "browser.operator.send": {
      params: t.object({ text: t.string() }).named("OperatorSendParams"),
      result: Done,
      description:
        "(M.BRWS-T104) Tells Claude what to do on the open page. Answers when the run has started; what it does comes as browser.operator.log. Refused with 1005 while one runs.",
    },
    "browser.operator.stop": {
      params: NoParams,
      result: Done,
      description: "(M.BRWS-T104) Stops the run, if there is one.",
    },
  },
  state: {
    "browser.settings": t
      .object({
        homePage: t.string(),
        searchUrl: t.string(),
        captureFolder: t.string(),
        copyToClipboard: t.boolean(),
        cropScreenshots: t.boolean(),
      })
      .named("SettingsState"),
    "browser.pinned": t
      .object({ actions: t.array(t.string()) })
      .named("PinnedState")
      .describe("The ids with a toolbar button, in order; the settings file may hold ones this app doesn't know."),
    "browser.favorites": t
      .object({ items: t.array(FavoriteItem) })
      .named("FavoritesState")
      .describe("Starred pages, newest first."),
    "browser.history": t
      .object({ entries: t.array(HistoryItem), total: t.integer() })
      .named("HistoryState")
      .describe("The newest visits, newest last, and how many there are in all."),
    "browser.operator": t
      .object({ running: t.boolean() })
      .named("OperatorState")
      .describe("(M.BRWS-T104) Whether Claude is working on the page."),
  },
  events: {
    "browser.operator.log": t
      .object({
        kind: t.enum(["you", "claude", "toolStarted", "toolCompleted", "error", "stopped"]).named("OperatorLineKind"),
        text: t.string().describe("What was said, or a tool's arguments or result, shortened."),
        tool: t.optional(t.string()).describe("The tool's name, for toolStarted and toolCompleted."),
        failed: t.optional(t.boolean()).describe("For toolCompleted."),
      })
      .named("OperatorLine")
      .describe("(M.BRWS-T104) One line of the Ask Claude panel's log."),
  },
});
