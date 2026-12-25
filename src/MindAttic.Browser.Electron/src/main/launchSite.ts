import { statSync } from "node:fs";
import { basename, dirname, extname, join, resolve } from "node:path";
import { app } from "electron";

/** A local folder shown as `https://<host>/`, and the address the page starts on. */
export interface LocalSite {
  readonly folder: string;
  readonly host: string;
  readonly url: string;
}

const CAPTURE_WORDS = new Set(["video", "screen", "screenshots", "gif", "hq", "lossless"]);

const isDirectory = (path: string): boolean => statSync(path, { throwIfNoEntry: false })?.isDirectory() ?? false;
const isFile = (path: string): boolean => statSync(path, { throwIfNoEntry: false })?.isFile() ?? false;

/** A word `-capture` takes: a mode or a length such as `30s`, never a path. */
const isCaptureWord = (word: string): boolean =>
  CAPTURE_WORDS.has(word.toLowerCase()) || /^\d+(\.\d+)?[a-z]*$/i.test(word);

/** `mindattic.com` gives `mindattic.com.local`, as BrowserTarget.HostName does. */
function hostName(folder: string): string {
  const name = basename(folder)
    .toLowerCase()
    .replace(/[^a-z0-9.-]/g, "-")
    .replace(/^[-.]+|[-.]+$/g, "");
  return validHost(`${name}.local`) ?? "site.local";
}

/** The host as Chromium writes it, or undefined when it can't be the host of an address. */
function validHost(host: string): string | undefined {
  if (!/^[a-z0-9.-]+$/i.test(host)) return undefined;
  try {
    const { hostname } = new URL(`https://${host}/`);
    return hostname === host.toLowerCase() ? hostname : undefined;
  } catch {
    return undefined;
  }
}

/** The first plain argument and `--host`, read as BrowserTarget.Parse reads them. */
function readArguments(args: readonly string[]): { target?: string | undefined; host?: string | undefined } {
  let target: string | undefined;
  let host: string | undefined;
  for (let i = 0; i < args.length; i++) {
    const arg = args[i] ?? "";
    if (!arg.startsWith("-")) {
      target ??= arg;
      continue;
    }
    const name = arg.replace(/^-+/, "").toLowerCase();
    if (name === "host" || name === "profile" || name === "capture-config") {
      const value = args[++i];
      if (name === "host") host = value;
    } else if (name.startsWith("host=")) {
      host = arg.slice(arg.indexOf("=") + 1);
    } else if (name === "capture") {
      while (isCaptureWord(args[i + 1] ?? "")) i++;
    }
  }
  return { target, host };
}

/**
 * The site folder, or the folder of the .htm or .html file, that this launch names; undefined when it names neither.
 * A second launch's arguments, and an address or search text as the argument, come with M.BRWS-T128.
 */
export function launchSite(): LocalSite | undefined {
  // An unpacked start (`electron .`) has the app's own path before the user's arguments.
  const { target, host: asked } = readArguments(process.argv.slice(app.isPackaged ? 1 : 2));
  if (!target) return undefined;
  const path = resolve(target);
  const site = (folder: string, page: string): LocalSite => {
    const host = validHost(asked ?? "") ?? hostName(folder);
    return { folder, host, url: `https://${host}/${encodeURIComponent(page)}` };
  };
  if (isDirectory(path)) return site(path, ["index.htm", "index.html"].find((name) => isFile(join(path, name))) ?? "");
  if (/^\.html?$/i.test(extname(path)) && isFile(path)) return site(dirname(path), basename(path));
  return undefined;
}
