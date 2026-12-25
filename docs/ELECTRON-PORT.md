---
layer: port
status: living
ticket: M.BRWS-T126
---
# Electron port: callers, windows and ids

The caller inventory that section 6 of the Electron standard
(`mindattic-agent-standard/docs/ELECTRON-STANDARD.md`) asks for. Taken on 2026-12-25 at MindAttic.Browser
`2941510` (the scaffold, M.BRWS-T109). Line numbers in other repos are as their checkouts stood that day.
Nothing here was run: what the Electron app will do is read from its source and the kit's.

Searched: the repos under `D:\Projects\MindAttic`, the shortcuts in `R:\Apps`, the Start menu and the desktop,
the `\MindAttic\` scheduled tasks, Auto.GamePlay's TourGroup and MindAttic.Scheduler's `jobs.json`.
`GunGreenEyes` was not searched.

The WPF exe is `MindAttic.Browser.exe`. The Electron exe is `MindAttic.Browser.Electron.exe`, to be deployed to
the same `R:\Apps\MindAttic.Browser` folder, with `resources\backend\MindAttic.Browser.UiHost.exe` as its backend.

Each entry is **kept** (the UiHost, Core or the kit keeps it), **repointed** (a ticket changes the caller) or
**shimmed**. **Nothing is shimmed.** `BrowserLocator.DeployedPath` compiles the exe name into the capture agent,
which is rebuilt from source; no other binary that names it was found.

## 1. The CDP endpoint

The most important outside contract: four programs drive the Browser over the Chrome DevTools Protocol.

### Today

- The Browser has no switch of its own. WebView2 reads
  `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=N` from the environment its caller sets.
- The port is on `127.0.0.1` and asks for no credentials: any program on the computer can connect and drive the
  page, with that profile's logins.
- A launch that shares a user data folder with an open Browser shares its browser process, so the variable is
  ignored and the port does not open. `--profile <name|path>` (`MindAttic.Browser.Core/BrowserTarget.cs:51`,
  `:85`-`89`, `MindAttic.Browser/MainWindow.xaml.cs:102`, commit `5b14c18`) gives an automation run its own process.
- Ports in use: 9333 (TourGroup, Auto.MidjourneyNav, Auto.SunoNav) and 9334 (Auto.YouTubeStudio). Each is the
  caller's choice.

### Callers

| Caller | Starts it | Port and profile | What it needs from the endpoint | Mark |
|---|---|---|---|---|
| Auto.MidjourneyNav | `Auto.MidjourneyNav/automjnav/browser.py:47`, `:68`-`69` | 9333 (`AUTOMJNAV_PORT`, `:49`), everyday profile | Playwright `connect_over_cdp` (`:79`), the midjourney.com page, else the first page (`:83`-`84`); the Midjourney login | Repointed: AMN2-T39 |
| Auto.SunoNav | `Auto.SunoNav/autosunonav/browser.py:48`, `:69`-`70` | 9333 (`AUTOSUNONAV_PORT`, `:50`), everyday profile | The same, for suno.com; the Suno login | Repointed: ASN-T6 |
| Auto.YouTubeStudio | `Auto.YouTubeStudio/ytstudio/studio.py:132`-`145`, exe `settings.py:23` | 9334, `--profile youtube-studio` (`settings.py:24`-`25`) | The studio.youtube.com page, else the first page, else a new one (`studio.py:157`-`160`); the channel's sign-in | Repointed: AYTS-T5 |
| Auto.GamePlay TourGroup, `web` entries | `Auto.GamePlay/src/AutoGamePlay.Cli/TourGroup/TourGroupRunner.cs:335`-`348`; `tours/mindattic.tourgroup.json:32`-`37`; defaults in `TourGroupFile.cs:267`-`270` | 9333, `--profile %LOCALAPPDATA%\MindAttic\TourGroup\browser` | The first `page` target of `/json` (`CdpBrowserSurface.cs:35`-`36`), `Page.navigate`, `Runtime.evaluate`, `Input.*` | Repointed: AUTO-T161 |

No other caller: MindAttic.Launcher, MindAttic.Orchestrator, KdpPublish and Prose name neither the exe nor the
port. The Launcher lists the repo in its settings like any other, by folder, and needs nothing.

`MindPuck.Web/tools/smoke-camera.mjs:26` (headless Chrome) and `Automata/tools/verify-ui.mjs:27` use port 9333 for
programs of their own. They do not call the Browser; they collide with it if run at the same time.

### What the Electron app has to offer

The scaffold opens no DevTools port, and needs no code to open one for these callers: Chromium reads
`--remote-debugging-port=N` from the command line, and the kit leaves it in place.

| Need | Electron today | Still to do |
|---|---|---|
| A port the caller chooses, only when asked for | `--remote-debugging-port=N`. The environment variable is **ignored** | Callers move to the switch |
| Loopback only | Chromium's default | Keep it; never set `--remote-debugging-address` wider |
| Its own process, lock and port beside the everyday window | `--user-data-dir=<path>` does it (`src/main/profileFolder.ts`) | `--profile <name\|path>`, applied before `createApp` (M.BRWS-T128) |
| A start URL or folder | A site folder or `.htm` file, with `--host`, on a first launch (`src/main/launchSite.ts`); it runs in its own partition `persist:site`, without the everyday logins | A URL or search text, and a second launch's arguments (M.BRWS-T128) |
| The browsed page as a target | A `WebContentsView` in partition `persist:page`, a `page` target | The app's own chrome (`app://browser/`) is a `page` target too: callers must skip it, or they drive the chrome |
| The page reachable from Playwright's `browser.contexts` | **Unsure**: the page is in a non-default session | Check before the callers move |
| Logins | A new partition: WebView2's cookies do not carry over | The owner signs in to Midjourney, Suno and YouTube Studio again; sized popups open as windows (`src/main/popups.ts`) |
| Google sign-in | **Unsure**: Google can refuse sign-in from an embedded browser | Check before the WPF app is deleted |

A second launch without its own user data folder hands its arguments to the running instance and exits, so its
port switch does nothing. That is today's behaviour for the port, but not for the window (section 3).

The UiHost's Ask Claude operator also has to drive the page (M.BRWS-T104). The kit's
`createApp({ remoteDebuggingPort })` would open a port on **every** everyday run, giving any local program the
owner's logged-in pages. Drive the page from Main instead, or make that exposure the owner's decision.

## 2. Command line, single instance and exit

| Argument | Where | Callers | Mark |
|---|---|---|---|
| First plain argument: URL, search text, site folder or `.htm` file | `BrowserTarget.cs:56`-`82` | every caller in sections 1 and 3 | Kept: M.BRWS-T114, T128 |
| `--host <name>` | `BrowserTarget.cs:46` | `tickets view` | Kept: M.BRWS-T114 |
| `--profile <name\|path>` | `BrowserTarget.cs:51` | TourGroup, Auto.YouTubeStudio | Kept: M.BRWS-T128 (the kit does not provide it) |
| `-capture ...`, `-capture-config <file>` | skipped at `BrowserTarget.cs:36`-`45`, read by `CaptureWpf.Init` (`App.xaml.cs:39`) | `MindAttic.Web/capture.ps1`, typed by hand | **Unsure:** no feature of the Electron epic covers capture |
| `--write-settings-manifest` | `App.xaml.cs:24`-`29`, exits at once | `run.ps1:63` (PostBuild) | Kept: the UiHost; the caller moves in M.BRWS-T129 |

- **Single instance:** none. Each launch opens its own window and lives as long as that window. The Electron kit
  is single-instance per user data folder: a second launch focuses the first window, passes it the arguments and
  **exits at once**. The app has to act on them (M.BRWS-T128), and a caller that waits on its own process (the
  capture agent) must use its own profile.
- **Exit:** closing the main window ends the app (`App.xaml`, `OnMainWindowClose`). No exit code means anything to
  a caller. `run.ps1:48` finds the process by the name `MindAttic.Browser` and asks its window to close so a
  recording can be written; the Electron release needs the same wait (M.BRWS-T129).
- **Named pipes, mutexes:** none in this repo's code.
- **Protocol handlers:** none registered. `https://<site>.local/` is a WebView2 virtual host
  (`MainWindow.xaml.cs:118`), not a system protocol.
- **App-bus source names:** none.

## 3. Other programs and files that name the exe

| Caller | Where | What it does | Mark |
|---|---|---|---|
| This repo's run menu | `run.ps1:43`, `:44`, `:48`, `:62`, `:64` | `Exe`, the publish project, the running-instance check, PostBuild, old shortcuts | Repointed: M.BRWS-T129 |
| `R:\Apps\MindAttic Apps\MindAttic.Browser.lnk` | built by `mindattic-agent-standard/shared/refresh-shortcuts.ps1` | opens the deployed exe | Repointed: follows `run.ps1`'s `Exe` |
| MindAttic.Media.Capture | `src/MindAttic.Media.Capture.Windows/DesktopCapture.cs:140`; `src/MindAttic.Media.Capture.Agent/Program.cs:224`-`239`; test `tests/.../WindowsTests.cs:20` | `capture run --url` records the Browser until its window closes | Repointed: M.CAPT-T370 |
| MindAttic.Web | `capture.ps1:21`, `:31` | opens a site folder, passing `-capture` | Repointed: M.WEB-T102 |
| MindAttic.Tickets | `src/MindAttic.Tickets.Cli/Commands/ViewCommand.cs:17`, `:45`; test `tests/MindAttic.Tickets.Tests/SetupConfigTests.cs:24` | `tickets view` opens its export under `--host tickets.local` | Repointed: M.TIX-T1071 |
| MindAttic.Showcase | `catalog.json:43` | starts the app from `R:\Apps` | Repointed: **no ticket**, the repo is not in the ticket database; M.BRWS-T129 carries it |

The docs that name the exe in those repos move with their ticket. No scheduled task and no
MindAttic.Scheduler job names the Browser.

## 4. Other names something outside the process relies on

| Name | Where | Who | Mark |
|---|---|---|---|
| `window.mindattic.capture` on a served local site | `MainWindow.xaml.cs:122` (`CaptureWebView2.AttachAsync`) | `index.htm` of mindattic.com (`:240`), ryandebraal.com (`:635`), Hyperspace (`:2550`) | **Unsure:** the Electron page is never given `window.mindattic`. The pages test for it, so they keep working without it, but `capture.ps1` loses their marks |
| Window title `<page> — MindAttic Browser` | `MainWindow.xaml.cs:135` | no program found that reads it | Kept: M.BRWS-T112 |
| Settings app id `MindAttic.Browser` and `%APPDATA%\MindAttic\MindAttic.Browser\settings.json` | `MindAttic.Browser.Core/BrowserSettings.cs:223` | MindAttic.Vault.Desktop's tab; `MindAttic.Vault.Ecosystem.Tests/Ecosystem.cs:26` | Kept: Core |
| MindAttic.Log application `MindAttic.Browser` | `MindAttic.Browser.Core/BrowserLog.cs` | MindAttic.Log Reader | Kept: the scaffold's `logName` |
| Capture folder `<root>\<site>\<site>_<timestamp>` | `MindAttic.Browser.Core/CaptureFiles.cs` | the owner's files | Kept: Core |

## 5. Windows and views

| Window | XAML lines | Size | Mark |
|---|---|---|---|
| `MainWindow`, title `MindAttic Browser` | 52 | 1600 x 900, minimum 560 x 320, centred on screen | M.BRWS-T111 |
| `CropWindow`, title `Crop screenshot` | 36 | borderless modal laid over the main window | **Unsure:** no screen ticket found in SPEC section 9 |
| `HistoryWindow`, title `History — MindAttic Browser` | 27 | 560 x 480, minimum 360 x 260, centred on its owner | M.BRWS-T120 |
| `AutoWebNavWindow`, title `Ask Claude — MindAttic Browser` | 26 | 420 x 560, minimum 320 x 300, near the owner's right edge | **Unsure:** the UiHost side is M.BRWS-T104; no screen ticket found in SPEC section 9 |
| `App.xaml` (theme only, not a view) | 12 | - | goes with M.BRWS-T130 |

For `createApp({ window })`: `width: 1600, height: 900, minWidth: 560, minHeight: 320`, which the scaffold has.

The other surfaces are menus built in code: the favorites menu and the cog menu with its pinnable actions
(`screenshot`, `record`, `openFolder`, `history`, `autowebnav`, `settings`; the ids are saved in the settings and
must stay). Settings opens MindAttic.Vault.Desktop (`MainWindow.xaml.cs:418`).

## 6. `x:Name`, `AutomationId` and DOM ids

**No tour, test or doc names any of them**, so none has to be kept as a DOM id. The TourGroup drives web pages in
the Browser, never the Browser's own controls, and the tests cover only Core.

| Window | `x:Name` |
|---|---|
| `MainWindow` | `AddressBar`, `CaptureState`, `StarButton`, `PinnedActions`, `CogButton`, `Status`, `Web` |
| `CropWindow` | `SizeText`, `Host`, `Stage`, `Picture`, `Shade`, `Frame` |
| `HistoryWindow` | `FlushStatus`, `Entries` |
| `AutoWebNavWindow` | `Instruction`, `SendButton`, `StopButton`, `Log` |

The two accessible names, `Favorites` and `More actions` (`MainWindow.xaml:41`, `:43`), stay the accessible names
of those buttons.

## 7. Before the WPF app can be retired

The port order (section 9 of the standard) puts the Browser last among shape-B apps because of section 1. Before
the callers move, the Electron app needs: a start URL or folder, `--host`, `--profile`, handling of a second
launch, and a checked answer on Playwright's view of the page and on Google sign-in. No feature of the epic yet
covers screenshots, recording, the crop lightbox, the `-capture` switches or the Ask Claude panel.
