---
codex: 1
project: MindAttic.Browser
code: M.BRWS
layer: stories
status: living
updated: 2026-10-12
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# MindAttic.Browser — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test.

## Priority backlog
_Nothing recorded yet._

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| M.BRWS-T1 | 2026-10-12 | docs | closed | Start the permanent ticket log in USER_STORIES.md | — |
| M.BRWS-T2 | 2026-10-12 | feature | closed | Use assets/browser.ico as the app icon (exe and every window), add the redeploy launch.bat | src/MindAttic.Browser/MindAttic.Browser.csproj |
| M.BRWS-T3 | 2026-10-13 | chore | closed | Move tools\deploy.ps1 to root deploy.ps1: rebuild only on change, -Force/-Launch, generate C:\Apps\MindAttic.Browser\deploy.bat (replaces launch.bat) | deploy.ps1 |
| M.BRWS-T4 | 2026-10-14 | chore | wont-do | NUnit tests for BrowserTarget.Parse/NormalizeUrl/HostName edge cases (src/MindAttic.Browser/BrowserTarget.cs) not yet in BrowserTests.cs: -capture-config consumes the next arg only without '=', --host=value form, a folder with no index.htm/html opens its root, a .txt file is treated as a URL/search, HostName turns spaces/non-ASCII into '-' and an all-symbol name into 'site.local', 127.0.0.1:port gets http://, blank text goes Home - a wrong parse opens the wrong page or virtual host | portfolio reset: audit nice-to-have; no reported misparse |
| M.BRWS-T5 | 2026-10-16 | chore | closed | install.ps1 adds this repo's 15 .prose/commands stubs for the shared global commands, so any LLM client finds them | mindattic-agent-standard/install.ps1 run 2026-10-16 |
| M.BRWS-T6 | 2026-10-16 | chore | closed | Bug hunt: run an exhaustive /bughunt over the whole repo and fix every real bug found (each fix under its own fix ticket), then hunt again; close this only when a full pass finds nothing | 144684b2151e620bea8eb082c8a2a76de979d9f7 |
| M.BRWS-T7 | 2026-10-16 | chore | wont-do | Run the full unit test suite and fix every failure (each under its own fix ticket) until it passes; put the passing run in --ref. No test project: close this wont-do saying so | portfolio reset: repo-sweep test loop; tests run only on explicit owner request |
| M.BRWS-T8 | 2026-10-16 | chore | wont-do | Clean up code and docs: remove dead code, stale comments and outdated or duplicated docs, and simplify where behaviour doesn't change (/simplify); tests stay green | portfolio reset: generic cleanup, audit nice-to-have |
| M.BRWS-T9 | 2026-10-16 | docs | open | docs/overview.md presents MindAttic.Browser 1.0 as released: status badge from work-in-progress to live, screenshots (browser.png, crop-lightbox.png) retaken from the current Release build, and a short section on the Ask Claude (AutoWebNav) operator panel | user request 2026-10-16: approved repo sweep |
| M.BRWS-T10 | 2026-10-16 | feature | closed | Log to MindAttic.Log: the app writes startup, user actions that change data, failures and unhandled exceptions (UI thread, AppDomain, unobserved tasks) to the MindAttic.Log database Vault assigns it, through the current MindAttic.Log package, tagged with its Component; tests point the log at a temp file | 15e1640 |
| M.BRWS-T11 | 2026-10-16 | docs | closed | Update USER_STORIES.md | — |
| M.BRWS-T12 | 2026-10-18 | feature | closed | Add Ctrl+H browsing history: recorded per visit, viewable in a History window, cleared in widening buckets | — |
| M.BRWS-T13 | 2026-10-18 | feature | closed | Add Ask Claude (AutoWebNav): a chat panel that drives the live browser pane via an agentic Operator tool-use loop | — |
| M.BRWS-T14 | 2026-10-19 | chore | wont-do | Convert tracked source files to LF line endings via .gitattributes, per HOUSE-LAW-13 (low priority) | — |
| M.BRWS-T15 | 2026-10-20 | docs | closed | Publish MindAttic.Browser docs to GitHub Pages via the shared Agency DocFX pipeline: run adopt-docs-site.ps1 (README.md as home page, docs/*.md as articles, API reference only where the code builds in CI), enable Pages with build_type=workflow, set the repo homepage URL, retire tools/build-readme.ps1 and README.htm, confirm the docs Actions run is green and https://mindattic.github.io/MindAttic.Browser/ returns 200. Depends on MAT-T8. | — |
| M.BRWS-T16 | 2026-10-20 | chore | closed | Move to MindAttic.Components.Wpf 19.0.0 (Mc->Ma rename): bump the PackageReference and rename every Mc-prefixed style/class reference to Ma across AutoWebNavWindow.xaml, CropWindow.xaml, HistoryWindow.xaml, MainWindow.xaml(.cs) and SettingsWindow.xaml (~53 occurrences) | 8dbe96e |
| M.BRWS-T17 | 2026-10-22 | docs | closed | Update USER_STORIES.md | — |
| M.BRWS-T18 | 2026-10-24 | docs | closed | Update USER_STORIES.md | — |
| M.BRWS-T19 | 2026-10-30 | feature | wont-do | Extract MindAttic.Browser's settings into a Vault Dashboard settings-tab package | superseded by Epic E redesign: target MindAttic.Vault.Desktop, not Vault Dashboard |
| M.BRWS-T20 | 2026-10-30 | chore | wont-do | Remove MindAttic.Browser's own settings page and wire its cog to open Vault Dashboard instead | superseded by Epic E redesign: target MindAttic.Vault.Desktop, not Vault Dashboard |
| M.BRWS-T21 | 2026-10-30 | feature | wont-do | Extract MindAttic.Browser's settings into a native WPF settings-tab package for Desktop | withdrawn: plan rejected by owner 2026-10-31, see M.VALT-T26 |
| M.BRWS-T22 | 2026-10-30 | chore | wont-do | Remove MindAttic.Browser's own settings page/window, wire its cog to MindAttic.Vault.Desktop | withdrawn: plan rejected by owner 2026-10-31, see M.VALT-T26 |
| M.BRWS-T23 | 2026-10-31 | feature | closed | LAMP: move MindAttic.Browser's app-level settings and keys to MindAttic.Vault.Desktop (manifest, LoadOrSeed, shared named keys, cog opens Vault) | 9c9823e LampSettingsTests (38/38) |
| M.BRWS-T24 | 2026-10-31 | fix | closed | A Vault edit to the Browser's toolbar buttons (pinnedActions) doesn't apply to the open window: RefreshSettingsInto swaps the PinnedActions list, but the cog menu's IsPinned delegate still reads the old list, so the toolbar and the menu's pin checks stay stale (found verifying M.VALT-T73) | b857d34 LampSettingsTests.Setting_PinnedActions_VaultEditReachesThePredicateTheOpenWindowBoundAtStartup |
| M.BRWS-T25 | 2026-10-31 | fix | closed | run.ps1 doesn't run the published exe with --write-settings-manifest (LAMP playbook step 7), so after a redeploy MindAttic Vault keeps showing the old settings manifest until the app next runs (found verifying M.VALT-T73) | e3a54cb LampSettingsTests.RunPs1_WritesTheSettingsManifestAfterPublishing |
| M.BRWS-T26 | 2026-10-31 | chore | closed | Vault tab named after the repo: SettingsApp DisplayName 'MindAttic Browser' -> 'MindAttic.Browser' | M.VALT-T75 bd3b631 |
| M.BRWS-T27 | 2026-10-31 | docs | closed | Update USER_STORIES.md | — |
| M.BRWS-T28 | 2026-11-02 | docs | closed | Adopt MindAttic.Agency docs-site pipeline, publish README to GitHub Pages (HOUSE-LAW-14) | — |
| M.BRWS-T29 | 2026-11-02 | fix | closed | Bughunt sweep, two passes: find and fix real bugs across tracked source (user request 2026-11-02) | — |
| M.BRWS-T30 | 2026-11-02 | fix | closed | Fix the open items the 2026-11-02 bughunt left for decision (per-monitor crop lightbox, serialize browser saves vs Vault edits) | — |
| M.BRWS-T31 | 2026-11-03 | fix | closed | Adopt MindAttic.Vault 8.0.0 TryLoad/LoadStrict in the settings refresh/save path (replaces the M.BRWS-T30 last-good-state fallback) so a failed read is detected explicitly | — |
| M.BRWS-T32 | 2026-11-10 | chore | closed | Crash recovery: commit the command-catalog sync (.agent/commands/*.md) and regenerated docs/USER_STORIES.md left uncommitted by the session crash | — |
| M.BRWS-T33 | 2026-11-10 | chore | closed | Adopt the shared docs-site pipeline: turn on GitHub Pages | — |
| M.BRWS-T34 | 2026-11-17 | docs | closed | Update USER_STORIES.md | — |
| M.BRWS-T35 | 2026-11-21 | fix | closed | NewWindowRequested navigates every popup in the same tab, so OAuth popups (Google/Discord sign-in on midjourney.com) lose window.opener and their handler page hangs blank; let real popups open as popup windows | — |
| M.BRWS-T36 | 2026-11-22 | docs | closed | 2026-11-22 morning | — |
| M.BRWS-T37 | 2026-11-24 | fix | wont-do | Hunt the whole repo for real bugs with no time limit and fix every confirmed one | portfolio reset: open-ended bughunt with no concrete defect |
| M.BRWS-T38 | 2026-11-24 | chore | closed | MindAttic.Browser moves to the MindAttic.Media.Capture.Wpf and .WebView2 packages | children done |
| M.BRWS-T39 | 2026-11-24 | chore | closed | MindAttic.Browser references MindAttic.Media.Capture.Wpf and .WebView2 1.0.0 (from MindAttic.Capture.Wpf 1.0.0 and .WebView2 2.0.0), usings, NuGet.config comment, README and run.ps1 package-name check updated; builds | c32d5c8 |
| M.BRWS-T40 | 2026-11-24 | fix | wont-do | Fails on main: MindAttic.Browser.Tests.CaptureFilesTests.Screenshot_names_never_overwrite — Assert.That(first, Is.EqualTo(@"R:\Cap\youtube.com\youtube.com_2026-10-11T14.30.05.123.png")) Expected string length 58 but was 55. Strings differ at index 35. Expected: "R:\\Cap\\youtube.com\\youtube.com_2026-10-11T14.30.05.123.png" But was: "R:\\Cap\\youtube.com\\youtube.com_2026.10.11T14.30.05... (landed on main since the last green run: tickets M.BRWS-T39 in c32d5c8 Build Browser on MindAttic.Media.Capture packages (M.BRWS-T39)) | superseded by M.BRWS-T41: bisected to c32d5c8 |
| M.BRWS-T41 | 2026-11-24 | fix | closed | Fails on main: MindAttic.Browser.Tests.CaptureFilesTests.Screenshot_names_never_overwrite — Assert.That(first, Is.EqualTo(@"R:\Cap\youtube.com\youtube.com_2026-10-11T14.30.05.123.png")) Expected string length 58 but was 55. Strings differ at index 35. Expected: "R:\\Cap\\youtube.com\\youtube.com_2026-10-11T14.30.05.123.png" But was: "R:\\Cap\\youtube.com\\youtube.com_2026.10.11T14.30.05... (bisected to c32d5c8 "Build Browser on MindAttic.Media.Capture packages (M.BRWS-T39)" on main, reopening M.BRWS-T39's work: fix what that commit changed so this passes again; bisected from the last green 42b3674 in 0 steps) | 6cc802d3393001e304d6682c4bd7de6dd304a844 |
| M.BRWS-T42 | 2026-11-24 | feature | closed | BrowserSettings.DefaultCaptureFolder becomes R:\MindAttic\Media\Capture (saved old default upgrades); README | 5bee60953c0ad60ea324626d2ef70e882fd53677 |
| M.BRWS-T43 | 2026-11-26 | fix | closed | WebNavOperatorService: an assistant turn with no parts (empty reply) is stored in history, and the API then rejects every later request with empty content until the conversation is reset | 4fbe85b |
| M.BRWS-T44 | 2026-11-26 | fix | closed | set_field blurs the field it just filled, so press_enter (which targets the focused element) hits the page body | d7bf90934cb13291f6fe91cba67ab9c8b514b56c |
| M.BRWS-T45 | 2026-11-26 | fix | closed | check_checkbox over-matches: labelOf appends the parent's whole text, so sibling checkboxes sharing a parent all match one phrase | aef04b0f20e1e1942050b0368395141d1b3fd65e |
| M.BRWS-T46 | 2026-11-26 | fix | closed | Crop box move/resize drifts from the cursor after hitting the image edge: _last tracks the unclamped cursor | 144684b |
| M.BRWS-T47 | 2026-11-27 | feature | closed | When the browser crashes, the owner can see why from one place | children done |
| M.BRWS-T48 | 2026-11-27 | feature | closed | Crash and error detail is written to the shared MindAttic.Log sink, not a private log | children done |
| M.BRWS-T49 | 2026-11-27 | feature | open | Present the Browser as a released 1.0 app (portfolio reset, M.EXPT-T48) | — |
| M.BRWS-T50 | 2026-11-27 | feature | open | docs/overview.md shows the released state with current screenshots | — |
| M.BRWS-T51 | 2026-11-29 | feature | closed | Replace the README-rendered GitHub Page with a marketing brochure (.github/brochure.json, shared Agency generator, MAT-T356) | ddf2707 |
| M.BRWS-T52 | 2026-11-29 | chore | closed | README.md becomes the standard short pointer to the repo's MindAttic docs wiki page; its full content moves to docs/overview.md, the wiki front page (MAT-T355) | — |
| M.BRWS-T53 | 2026-11-30 | feature | closed | A WebView2 browser for everyday browsing: navigation, address bar, local sites, favorites, history and popups | built: src/MindAttic.Browser MainWindow, BrowserTarget |
| M.BRWS-T54 | 2026-11-30 | feature | closed | Back, forward, reload, home and an address bar that takes a URL or search text | built: MainWindow.xaml.cs, BrowserTarget.cs |
| M.BRWS-T55 | 2026-11-30 | feature | closed | Back, forward, reload and home from the toolbar or Alt+Left, Alt+Right, F5; Ctrl+L focuses the address bar; F12 opens DevTools | built: MainWindow.xaml(.cs) |
| M.BRWS-T56 | 2026-11-30 | feature | closed | Text that is not a URL is searched with the engine set in Settings; a URL opens directly | built: BrowserTarget.Parse/NormalizeUrl, tests BrowserTests.cs |
| M.BRWS-T57 | 2026-11-30 | feature | closed | The exe opens a URL, search text, a site folder or a file (--host names its host) given on the command line | built: BrowserTarget.Parse, App.xaml.cs |
| M.BRWS-T58 | 2026-11-30 | feature | closed | A local folder or file is served at https://<site>.local/ through WebView2 virtual host mapping, with no web server | built: BrowserTarget.HostName, MainWindow virtual host mapping |
| M.BRWS-T59 | 2026-11-30 | feature | closed | A folder opens at https://<site>.local/ and behaves like the deployed page; only that site can use the page capture bridge | built: MainWindow virtual host mapping; MindAttic.Web capture.ps1 uses it (c9def19) |
| M.BRWS-T60 | 2026-11-30 | feature | closed | Favorites with soft removal, a history window and real popup windows | built: favorites, HistoryWindow, M.BRWS-T12, M.BRWS-T35 |
| M.BRWS-T61 | 2026-11-30 | feature | closed | Ctrl+D stars or unstars a page; the star menu lists favorites; unstarring marks a favorite removed so starring restores it | built: favorites in BrowserSettings, tests (soft removal) |
| M.BRWS-T62 | 2026-11-30 | feature | closed | A screenshot or a video lands on the clipboard in one action, named after the site | built: CaptureFiles, CropWindow, ClipboardService, MindAttic.Media.Capture packages (c32d5c8) |
| M.BRWS-T63 | 2026-11-30 | feature | closed | Ctrl+Shift+S shoots the page, opens the crop lightbox, saves and copies the image | built: CropWindow, CropMath, CaptureFiles, ClipboardService |
| M.BRWS-T64 | 2026-11-30 | feature | closed | One click or Ctrl+Shift+S shoots the page, saves the PNG and puts it on the clipboard; the status bar says where | built: CaptureFiles, ClipboardService |
| M.BRWS-T65 | 2026-11-30 | feature | closed | The screenshot opens over the browser to select, move or resize a box; Enter saves, Esc cancels, Ctrl+A selects all; it covers the monitor the window is on and tracks the cursor at the edge | built: CropWindow, CropMath; 8461af5 (M.BRWS-T30), 144684b (M.BRWS-T46) |
| M.BRWS-T66 | 2026-11-30 | feature | closed | Every capture is saved as <capture folder>\<site>\<site>_<timestamp>.png and never overwrites another | built: CaptureFiles, 6cc802d (M.BRWS-T41) |
| M.BRWS-T67 | 2026-11-30 | feature | closed | Ctrl+Shift+R records; the finished video file lands on the clipboard; -capture flags film a whole visit | built: MindAttic.Media.Capture.Wpf/.WebView2 (c32d5c8, M.BRWS-T39) |
| M.BRWS-T68 | 2026-11-30 | feature | closed | Record starts and stops from the toolbar or Ctrl+Shift+R and the finished video file is copied to the clipboard | built: c32d5c8 (M.BRWS-T39) |
| M.BRWS-T69 | 2026-11-30 | feature | closed | The -capture flags (video, screen N, hq, a duration) film or screenshot a whole visit; disk, memory and encoder limits stop long runs | built: Media.Capture flags via c32d5c8 |
| M.BRWS-T70 | 2026-11-30 | feature | closed | A served site's script can call window.mindattic.capture to mark moments | built: Media.Capture.WebView2 bridge; MindAttic.Web capture-demo comments (M.WEB-T25) |
| M.BRWS-T71 | 2026-11-30 | feature | closed | Captures go under R:\MindAttic\Media\Capture by default and the folder button opens the site's folder | built: BrowserSettings.DefaultCaptureFolder, 5bee609 (M.BRWS-T42) |
| M.BRWS-T72 | 2026-11-30 | feature | closed | The capture folder defaults to R:\MindAttic\Media\Capture (an old saved default upgrades, custom folders are kept) and the folder button opens this site's captures | built: 5bee609 (M.BRWS-T42) |
| M.BRWS-T73 | 2026-11-30 | feature | closed | A chat panel that drives the live page with LLM tool calls | built: AutoWebNavWindow, Operator/* (M.BRWS-T13, 0a752b7) |
| M.BRWS-T74 | 2026-11-30 | feature | closed | An agentic tool-use loop over the page: search, navigate, read, click, fill forms, wait | built: WebNavOperatorService, WebNavToolRegistry, Operator/Tools |
| M.BRWS-T75 | 2026-11-30 | feature | closed | Forms, checkboxes and Enter reach the right element, an empty reply does not poison the conversation, and a stopped run leaves history usable | built: f74017c (M.BRWS-T29), 4fbe85b (T43), d7bf909 (T44), aef04b0 (T45) |
| M.BRWS-T76 | 2026-11-30 | feature | closed | Settings live in MindAttic.Vault; the shared run menu deploys to R: without killing a capture in progress | built: M.BRWS-T23, 23e80b0 (MAT-T301) |
| M.BRWS-T77 | 2026-11-30 | feature | closed | The cog opens MindAttic.Vault and saved edits apply to the open window | built: 9c9823e (M.BRWS-T23), b857d34 (T24), fcf93bf (T31) |
| M.BRWS-T78 | 2026-11-30 | feature | closed | Home page, search engine, capture folder, clipboard, crop and pinned toolbar options are edited in MindAttic.Vault and apply to the open window; an unreadable settings file is detected and the current settings kept | built: 9c9823e (M.BRWS-T23), b857d34 (T24), fcf93bf (T31) |
| M.BRWS-T79 | 2026-11-30 | feature | closed | run.ps1 builds Debug and Release to R:\MindAttic\Apps\MindAttic.Browser and runs either | built: 23e80b0 (MAT-T301), e3a54cb (M.BRWS-T25) |
| M.BRWS-T80 | 2026-11-30 | feature | closed | Redeploy asks a running copy to close, waits up to 30 s and keeps the old build if it is still recording; it refreshes the Vault settings manifest and repoints old shortcuts | built: 23e80b0 (MAT-T301), e3a54cb (M.BRWS-T25) |
| M.BRWS-T81 | 2026-12-02 | fix | closed | RecordVisit stores url/title verbatim, so a secret-looking query param (e.g. a Google/Firebase apiKey) visited in-browser gets persisted to settings.json forever | b9101e4 |
| M.BRWS-T82 | 2026-12-02 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| M.BRWS-T83 | 2026-12-02 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.BRWS-T84 | 2026-12-03 | chore | closed | Commit the generated docs/CODE_LEDGER.md and regenerated USER_STORIES (MAT-T541) | 7f5b4d5 |
| M.BRWS-T85 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.BRWS-T86 | 2026-12-03 | fix | closed | Use the Release folder: one flat Release deploy, no C:\Apps or Debug/Release paths (MAT-T550) | 182f0b3 |
| M.BRWS-T87 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.BRWS-T88 | 2026-12-04 | feature | open | MS-70 check #2 (exists) fails: Release deploy exe | — |
| M.BRWS-T89 | 2026-12-07 | feature | open | MindAttic.Browser gets MindAttic.Browser.Electron.exe, an Electron browser (page in an Electron WebContentsView, chrome in React) over a headless MindAttic.Browser.UiHost, at parity or better with the WPF + WebView2 MindAttic.Browser, which stays installed beside it | — |
| M.BRWS-T90 | 2026-12-07 | feature | open | The Browser's settings, favorites, history, capture-file and operator logic run without WPF or WebView2 in a new MindAttic.Browser.Core, hosted by MindAttic.Browser.UiHost over the kit's Electron.Host | — |
| M.BRWS-T91 | 2026-12-07 | feature | open | Settings, favorites, history, targets, capture files and the operator live in a net10.0 library with no WPF or WebView2 reference | — |
| M.BRWS-T92 | 2026-12-07 | feature | open | Create MindAttic.Browser.Core and move settings, target, capture-file and crop logic into it | — |
| M.BRWS-T93 | 2026-12-07 | feature | open | Move the Ask Claude operator into Browser.Core, independent of WebView2 | — |
| M.BRWS-T94 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T95 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T96 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T97 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T98 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T99 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T100 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T101 | 2026-12-07 | feature | open | MindAttic.Browser.UiHost serves settings, favorites, history, capture and the operator, and drives the Electron page for Ask Claude | — |
| M.BRWS-T102 | 2026-12-07 | feature | open | Create MindAttic.Browser.UiHost with the browser state and methods | — |
| M.BRWS-T103 | 2026-12-07 | feature | open | Create MindAttic.Browser.UiHost with the browser state and methods | — |
| M.BRWS-T104 | 2026-12-07 | feature | open | Implement IBrowserSurface over the Bridge so the operator drives the Electron page | — |
| M.BRWS-T105 | 2026-12-07 | feature | open | docs/SPEC.md names the Electron app's features and stories before code lands | — |
| M.BRWS-T106 | 2026-12-07 | docs | open | Add the Electron app section to docs/SPEC.md | — |
| M.BRWS-T107 | 2026-12-07 | feature | open | src/MindAttic.Browser.Electron exists on the kit, shows the chrome over an Electron page view, and starts or reuses the UiHost | — |
| M.BRWS-T108 | 2026-12-07 | feature | open | MindAttic.Browser.Electron opens the chrome and a page view and connects to the UiHost | — |
| M.BRWS-T109 | 2026-12-07 | feature | open | Scaffold src/MindAttic.Browser.Electron with the kit and a sandboxed page view | — |
| M.BRWS-T110 | 2026-12-07 | feature | open | Electron main starts or reuses the Browser UiHost and wires page events to it | — |
| M.BRWS-T111 | 2026-12-07 | feature | open | Address bar, navigation, local sites, popups, favorites, the cog menu with pinned actions and the History window work in Electron at parity or better | — |
| M.BRWS-T112 | 2026-12-07 | feature | open | The address bar, back, forward, reload, home, search and status in Electron at parity | — |
| M.BRWS-T113 | 2026-12-07 | feature | open | Build the address bar, navigation buttons, title and status bar | — |
| M.BRWS-T114 | 2026-12-07 | feature | open | Serving a local folder as a site, and sized popups, in Electron at parity | — |
| M.BRWS-T115 | 2026-12-07 | feature | open | Serve local folders on a virtual host and handle popups | — |
| M.BRWS-T116 | 2026-12-07 | feature | open | The star and favorites menu in Electron at parity | — |
| M.BRWS-T117 | 2026-12-07 | feature | open | Build the star button and favorites menu | — |
| M.BRWS-T118 | 2026-12-07 | feature | open | The cog menu with pinnable actions in Electron at parity | — |
| M.BRWS-T119 | 2026-12-07 | feature | open | Build the cog menu and pinned action buttons | — |
| M.BRWS-T120 | 2026-12-07 | feature | open | The History window in Electron at parity | — |
| M.BRWS-T121 | 2026-12-07 | feature | open | Build the History window | — |
| M.BRWS-T122 | 2026-12-18 | feature | closed | Auto.GamePlay TourGroup (AUTO-T88) drives MindAttic.Browser through WebView2 remote debugging; setting WEBVIEW2_USER_DATA_FOLDER made it hang with no window, and an already-open browser keeps the debug port from opening. Add a profile switch (separate user data folder) so an automation instance runs beside the owner's browser | 5b14c18 |
| M.BRWS-T123 | 2026-12-18 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.BRWS-T124 | 2026-12-18 | feature | open | Intake works as one: wire its features together and prove the epic's acceptance end to end | — |
| M.BRWS-T125 | 2026-12-19 | feature | open | Every caller of MindAttic.Browser's WPF app is listed in docs/ELECTRON-PORT.md as kept, repointed or shimmed, and src/MindAttic.Browser.Electron/contract.ts with its generated C# declares every method and state path the WPF UI uses (MAT-T732, mindattic-agent-standard/docs/ELECTRON-STANDARD.md section 8 feature 1) | — |
| M.BRWS-T126 | 2026-12-19 | docs | open | MindAttic.Browser: write docs/ELECTRON-PORT.md, the caller inventory for the Electron port (mindattic-agent-standard/docs/ELECTRON-STANDARD.md section 6): grep the workspace D:\Projects\MindAttic (plus R:\Apps shortcuts, Auto.GamePlay's TourGroup entries and MindAttic.Scheduler jobs) for the exe built from MindAttic.Browser/src/MindAttic.Browser (WPF frame around WebView2), its command-line switches, named pipes, mutexes, x:// protocol, app-bus source names and every x:Name/AutomationId a tour, test or doc names; list each with file:line and mark it kept (UiHost or kit keeps it), repointed (a proposed task filed in the caller's repo) or shimmed (MindAttic.Components.Electron.Shim). Also record each WPF window/view with its XAML line count and the MainWindow size/min size for createApp({ window }). TourGroup's web kind and Auto.MidjourneyNav depend on its CDP endpoint: list the port and every caller; port it last among shape-B apps. Acceptance: docs-only commit; the repo still builds (dotnet build) | — |
| M.BRWS-T127 | 2026-12-19 | feature | open | MindAttic.Browser: src/MindAttic.Browser.Electron/contract.ts (defineContract) declares every call (<app>.<noun>.<verb>), state path (<app>.<noun>) and event the views of MindAttic.Browser/src/MindAttic.Browser (WPF frame around WebView2) use, read from its view models and code-behind, and the generated C# lands in src/MindAttic.Browser.UiHost/Contract/; no method bodies yet (mindattic-agent-standard/docs/ELECTRON-STANDARD.md sections 2-3, feature 1). Acceptance: npm run typecheck in src/MindAttic.Browser.Electron and dotnet build of the solution pass | — |
| M.BRWS-T128 | 2026-12-19 | feature | open | MindAttic.Browser.Electron.exe takes the WPF app's argv and deep links, tray and shortcuts where it had them, media roots and --tour safe demo state (MAT-T732, mindattic-agent-standard/docs/ELECTRON-STANDARD.md sections 3, 5 and 8 feature 5) | — |
| M.BRWS-T129 | 2026-12-19 | feature | open | .agent/publish.json kind electron with the WPF project in beside, the run.ps1 override Exe = 'MindAttic.Browser.Electron.exe', a TourGroup electron entry, the shortcut, and every caller repointed per docs/ELECTRON-PORT.md (MAT-T732, mindattic-agent-standard/docs/ELECTRON-STANDARD.md sections 4 and 8 feature 6) | — |
| M.BRWS-T130 | 2026-12-19 | feature | open | Playwright e2e specs (one per WPF view) and an owner sign-off note prove parity; then MindAttic.Browser/src/MindAttic.Browser (WPF frame around WebView2), its tests, its MindAttic.Components.Wpf reference and App.xaml are deleted in one task and beside is removed from .agent/publish.json (MAT-T732, mindattic-agent-standard/docs/ELECTRON-STANDARD.md section 8 feature 7) | — |
