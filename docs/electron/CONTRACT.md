---
layer: contract
status: living
ticket: M.BRWS-T103
---
# MindAttic.Browser.UiHost: methods and state

What `MindAttic.Browser.UiHost.exe` answers and publishes: the limits, errors and rules behind the shapes. The shapes
themselves are declared once, in `src/MindAttic.Browser.Electron/contract.ts` (M.BRWS-T127). The wire protocol is the
kit's: `MindAttic.Components/docs/electron/PROTOCOL.md`.

- **To change a shape**, edit `contract.ts` and build the UiHost. The build writes `src/MindAttic.Browser.UiHost/Contract/`
  again (commit it with the change), and `AppMethods` doesn't compile until it implements `IMindAtticBrowserMethods` as
  it now is. On a fresh clone the build runs `npm ci` in the app's folder first, when it has to generate.
  `npm run contract` in the app's folder does the same without a build.
- **Not built yet** marks what the contract declares ahead of its ticket. A call to such a method is refused with -32601,
  the code of a method the host doesn't have, and a message that names the ticket. Its state is never set and its event
  never sent.

- Names start with `browser.`, the app's name in `createApp`. Params are one object, by name.
- One UiHost per user (`SingleInstance`). Discovery: `%LOCALAPPDATA%\MindAttic\MindAttic.Browser\uihost.json`.
- Logs go to MindAttic.Log under `MindAttic.Browser`, Component `UiHost`.
- `MindAttic.Browser.UiHost.exe --write-settings-manifest` writes the manifest MindAttic Vault renders and exits.

## Who may call

The app's main process and its renderer, over the connection that proves the launch token. A web page can't: the page
view has no preload, and a socket needs the token. The inputs are still checked, because addresses, titles and pictures
come from web pages.

## Methods

| Method | Params | Result | What it does |
|---|---|---|---|
| `browser.url.normalize` | `text` | `url` | The address bar's text as an address, or as a search with the Search URL setting |
| `browser.visit.record` | `url`, `title?` | `saved` | Adds a visit to the history |
| `browser.title.update` | `url`, `title` | `updated` | Gives the newest visit to `url` its title; saved within about 2 s |
| `browser.favorites.star` | `url`, `title?` | `saved` | Stars the page; one starred before gets its old entry back |
| `browser.favorites.unstar` | `url` | `saved` | Marks the favorite removed |
| `browser.favorites.isStarred` | `url` | `starred` | **Not built yet (M.BRWS-T117).** Whether the page is a favorite |
| `browser.history.read` | `end`, `count` | `entries`, `start` | **Not built yet (M.BRWS-T121).** Reads visits older than the state holds |
| `browser.history.flushNext` | none | `count`, `label`, `saved` | Clears the narrowest of 15 minutes, an hour, a day, a week and all time that has a visit in it |
| `browser.pinned.toggle` | `id` | `pinned`, `saved` | Gives a cog action its toolbar button or takes it away |
| `browser.settings.open` | none | `opened`, `filePath` | Opens the Browser's tab in MindAttic Vault; not opened when Vault isn't installed |
| `browser.capture.saveScreenshot` | `png`, `crop?`, `url?` | `file` | Crops the picture and saves it; the full path of the file |
| `browser.capture.openFolder` | `url?` | `folder`, `opened` | Opens the site's capture folder in Explorer, or the whole one when the site has none |
| `browser.operator.send` | `text` | none | **Not built yet (M.BRWS-T104).** Tells Claude what to do on the open page; answers when the run has started, and 1005 while one runs |
| `browser.operator.stop` | none | none | **Not built yet (M.BRWS-T104).** Stops the run, if there is one |

- `saved: false` means the settings file couldn't be written. The change shows in the state all the same, and is saved
  with the next one that can be. Say so and don't call again.
- `url`: `http`, `https` or `about`, as `pageGuard.ts` allows, at most 8192 characters. `text`: at most 8192.
- `title`: anything after 500 characters is dropped. A blank one counts as none.
- `id`: `screenshot`, `record`, `openFolder`, `history`, `autowebnav` or `settings`.
- `png`: base64 without a `data:` prefix; at most 32 MB decoded, 16384 pixels a side and 64 million pixels in all; 8
  bits a channel, RGB or RGBA, not interlaced, which is what Electron's `NativeImage.toPNG()` should give.
- `crop`: `{ x, y, width, height }` in the picture's own pixels, all of it inside the picture. Left out: the whole one.
- The file is `<capture folder>\<site>\<site>_<time>.png`, named by the host from `url`; nothing sent names a file. It
  never replaces one.
- **Reading older history:** places count from the oldest visit, which is 0, so new visits don't move them. The first
  page has `end` = the state's `total` less its number of entries; the next has `end` = the last answer's `start`; at
  `start` 0 there is nothing older. `count` is 1 to 500, and entries come newest last. Clearing the history takes away
  the newest visits: start again from the state when its `total` drops.

### Errors

| Code | When |
|---|---|
| -32602 | A param is missing, too long or not valid; `data.fields` names it |
| -32601 | The method isn't built yet; `data.method` names it |
| 1004 | An address of another kind, or a screenshot that couldn't be written; the message can be shown as it is |

No message repeats an address or a title.

## State

| Path | Value |
|---|---|
| `browser.settings` | `homePage`, `searchUrl`, `captureFolder`, `copyToClipboard`, `cropScreenshots` |
| `browser.pinned` | `actions`: the ids with a toolbar button, in order |
| `browser.favorites` | `items`: `{ url, title, addedAt }`, newest first |
| `browser.history` | `entries`: `{ url, title, visitedAt }`, **newest last**; `total`: how many are kept |
| `browser.operator` | **Not built yet (M.BRWS-T104).** `running`: whether Claude is working on the page |

- `browser.history` holds the newest 251 to 500 visits once there are more than 500. It moves on 250 at a time, so a
  visit is sent as one added entry. `browser.history.read` is for the older ones.
- Times are ISO 8601 with an offset.

## Events

| Event | Payload |
|---|---|
| `browser.operator.log` | **Not built yet (M.BRWS-T104).** One line of the Ask Claude panel's log: `kind` (`you`, `claude`, `toolStarted`, `toolCompleted`, `error`, `stopped`), `text`, `tool?`, `failed?` |

Events aren't sent again after a reconnect.

## The settings file

`%APPDATA%\MindAttic\MindAttic.Browser\settings.json`, which the WPF Browser and MindAttic Vault use too.

- **Each change is made on the file as it is then** (`BrowserSettingsStore.Change` in Core, used by both apps): take the
  lock, read, change, save, copy the result into memory. Visits, stars and clears by one app are kept by the other.
- **The lock** is `settings.json.lock`, held open by one process at a time. An app waits up to 2 s for it.
- **A file that can't be read or parsed is never written over.** Changes wait in memory until it can be. One that is
  missing or empty is written from memory.
- **Unknown keys stay**, in favorites and history entries too.
- **Outside edits** arrive through a file watcher after 300 ms. The host's own saves come back the same way and send
  nothing, because the file then says what the state does.
- MindAttic Vault doesn't take the lock. The store looks at the file again just before it saves and starts over if it
  changed, which leaves a gap of a moment.
- A WPF Browser built before M.BRWS-T103 knows none of this and still saves its whole memory. Release the new one before
  the two run side by side.

## Secrets in addresses

Visits, titles and favorites are stored with secret-looking query values replaced by `REDACTED` (M.BRWS-T81), and only
such addresses are logged. A starred page with a secret in its address therefore opens without it. Favorites the WPF
Browser saved are in the state as they are in the file. So the app can't
tell by itself whether a page is starred: `browser.favorites.isStarred` compares its address as it is and with the same
values redacted, ignoring case and a slash at the end.

## How the app's main process calls

Over its own connection, `src/main/uiHostLink.ts`; the renderer has another one.

- **Visits** (`src/main/visits.ts`): one each time the page view's main frame has finished loading an `http` or `https`
  page. Not for a failed load, an HTTP error, an address that only redirected, `about:` or a page that moves itself
  without loading. Later titles of that page are sent at most once a second.
- **Without a UiHost** calls fail at once with `notConnected`. Up to 20 visits wait up to 3 minutes for it, and the rest
  are dropped. A visit that was sent but not answered isn't sent again, as the host may have recorded it.
- **A picture too large to send** fails with `refused` and a message that can be shown, before it is sent. Sent, it would
  close the connection. So main sends screenshots, through this link's `call`, never the renderer.
- These modules log an error's code, never an address or a title.

## Not here yet

- Not in the contract: local site folders (M.BRWS-T115), the command line (M.BRWS-T128), recording (no ticket), and what
  the host asks of the app's main process to drive the page (M.BRWS-T104).
- `--tour`: a UiHost started for a tour would use the real settings file.
- The kit's sockets in Electron send at most 4 MiB a message by default, about 3 MB of PNG. The host takes 32 MB, but a
  larger screenshot can't be sent until the kit's limit is raised.
