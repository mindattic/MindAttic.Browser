---
layer: contract
status: living
ticket: M.BRWS-T103
---
# MindAttic.Browser.UiHost: methods and state

What `MindAttic.Browser.UiHost.exe` answers and publishes, as it is built. `contract.ts` declares the same shapes for
the app (M.BRWS-T127); when the two disagree, one of them is wrong and both are fixed in one commit. The wire protocol
is the kit's: `MindAttic.Components/docs/electron/PROTOCOL.md`.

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
| `browser.history.flushNext` | none | `count`, `label`, `saved` | Clears the narrowest of 15 minutes, an hour, a day, a week and all time that has a visit in it |
| `browser.pinned.toggle` | `id` | `pinned`, `saved` | Gives a cog action its toolbar button or takes it away |
| `browser.settings.open` | none | `opened`, `filePath` | Opens the Browser's tab in MindAttic Vault; not opened when Vault isn't installed |
| `browser.capture.saveScreenshot` | `png`, `crop?`, `url?` | `file` | Crops the picture and saves it; the full path of the file |
| `browser.capture.openFolder` | `url?` | `folder`, `opened` | Opens the site's capture folder in Explorer, or the whole one when the site has none |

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

### Errors

| Code | When |
|---|---|
| -32602 | A param is missing, too long or not valid; `data.fields` names it |
| 1004 | An address of another kind, or a screenshot that couldn't be written; the message can be shown as it is |

No message repeats an address or a title.

## State

| Path | Value |
|---|---|
| `browser.settings` | `homePage`, `searchUrl`, `captureFolder`, `copyToClipboard`, `cropScreenshots` |
| `browser.pinned` | `actions`: the ids with a toolbar button, in order |
| `browser.favorites` | `items`: `{ url, title, addedAt }`, newest first |
| `browser.history` | `entries`: `{ url, title, visitedAt }`, **newest last**; `total`: how many are kept |

- `browser.history` holds the newest 251 to 500 visits once there are more than 500. It moves on 250 at a time, so a
  visit is sent as one added entry. Nothing reads the older ones yet; the WPF History window lists them all.
- Times are ISO 8601 with an offset.
- There are no events.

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
Browser saved are in the state as they are in the file. To tell whether a page is starred, compare its address with the
same values redacted, ignoring case and a slash at the end.

## Not here yet

- Ask Claude (M.BRWS-T104), local site folders (M.BRWS-T115), recording, and `--tour`: a UiHost started for a tour would
  use the real settings file.
- The kit's sockets in Electron send at most 4 MiB a message by default, about 3 MB of PNG. The host takes 32 MB, but a
  larger screenshot can't be sent until the kit's limit is raised.
