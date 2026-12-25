import { createReadStream } from "node:fs";
import { realpath, stat } from "node:fs/promises";
import { extname, isAbsolute, join, relative, sep } from "node:path";
import { Readable } from "node:stream";

const INDEX_FILES = ["index.htm", "index.html"];

const CONTENT_TYPES: Readonly<Record<string, string>> = {
  ".aac": "audio/aac",
  ".apng": "image/apng",
  ".avif": "image/avif",
  ".bmp": "image/bmp",
  ".css": "text/css",
  ".csv": "text/csv",
  ".flac": "audio/flac",
  ".gif": "image/gif",
  ".htm": "text/html",
  ".html": "text/html",
  ".ico": "image/x-icon",
  ".jpeg": "image/jpeg",
  ".jpg": "image/jpeg",
  ".js": "text/javascript",
  ".json": "application/json",
  ".m4a": "audio/mp4",
  ".m4v": "video/mp4",
  ".map": "application/json",
  ".md": "text/plain",
  ".mjs": "text/javascript",
  ".mov": "video/quicktime",
  ".mp3": "audio/mpeg",
  ".mp4": "video/mp4",
  ".oga": "audio/ogg",
  ".ogg": "audio/ogg",
  ".ogv": "video/ogg",
  ".opus": "audio/ogg",
  ".otf": "font/otf",
  ".pdf": "application/pdf",
  ".png": "image/png",
  ".svg": "image/svg+xml",
  ".ttf": "font/ttf",
  ".txt": "text/plain",
  ".vtt": "text/vtt",
  ".wasm": "application/wasm",
  ".wav": "audio/wav",
  ".webm": "video/webm",
  ".webmanifest": "application/manifest+json",
  ".webp": "image/webp",
  ".woff": "font/woff",
  ".woff2": "font/woff2",
  ".xhtml": "application/xhtml+xml",
  ".xml": "text/xml",
};

/** Names Windows gives to devices, with any extension. */
const DEVICE_NAME = /^(con|prn|aux|nul|conin\$|conout\$|com[0-9¹²³]|lpt[0-9¹²³])(\.|$)/i;

export const refusal = (status: number, text: string): Response =>
  new Response(text, { status, headers: { "Content-Type": "text/plain; charset=utf-8" } });

/** The names in an address's path, or undefined when one of them is anything but a plain file or folder name. */
function pathNames(pathname: string): string[] | undefined {
  const names: string[] = [];
  for (const part of pathname.split("/")) {
    if (part === "") continue;
    let name: string;
    try {
      name = decodeURIComponent(part);
    } catch {
      return undefined;
    }
    // Separators, drives and streams (:), wildcards and control characters; Windows drops a last dot or space, so
    // "..", ".. " and "a." are all refused by it.
    // eslint-disable-next-line no-control-regex -- control characters are what it looks for.
    if (/[/\\:*?"<>|\u0000-\u001f]|[. ]$/.test(name) || DEVICE_NAME.test(name)) return undefined;
    names.push(name);
  }
  return names;
}

function isInside(root: string, path: string): boolean {
  const rest = relative(root, path);
  return rest !== ".." && !rest.startsWith(`..${sep}`) && !isAbsolute(rest);
}

/** The real path of a file or folder in `root`; undefined when there is none, or a link in the way leads outside. */
async function realInside(
  root: string,
  names: readonly string[],
): Promise<{ path: string; isFolder: boolean; size: number } | undefined> {
  try {
    const path = await realpath(join(root, ...names));
    if (!isInside(root, path)) return undefined;
    const stats = await stat(path);
    if (!stats.isFile() && !stats.isDirectory()) return undefined;
    return { path, isFolder: stats.isDirectory(), size: stats.size };
  } catch {
    return undefined;
  }
}

/**
 * The bytes a Range header asks for: undefined for the whole file (no header, or one that isn't a single range),
 * "unsatisfiable" when it starts past the end.
 */
function readRange(header: string | null, size: number): { start: number; end: number } | "unsatisfiable" | undefined {
  const match = /^bytes=(\d*)-(\d*)$/i.exec(header?.trim() ?? "");
  const [, first = "", last = ""] = match ?? [];
  if (first === "" && last === "") return undefined;
  if (first === "") {
    const length = Math.min(Number(last), size);
    return length === 0 ? "unsatisfiable" : { start: size - length, end: size - 1 };
  }
  const start = Number(first);
  if (last !== "" && Number(last) < start) return undefined;
  if (start >= size) return "unsatisfiable";
  return { start, end: last === "" ? size - 1 : Math.min(Number(last), size - 1) };
}

/** Answers a request for a file in `folder`. A folder's address gives its index page. Nothing outside is ever read. */
export async function serveFile(folder: string, request: Request): Promise<Response> {
  if (request.method !== "GET" && request.method !== "HEAD") {
    return new Response(null, { status: 405, headers: { Allow: "GET, HEAD", "Content-Type": "text/plain" } });
  }
  const notFound = (): Response => refusal(404, "Not found");
  const url = new URL(request.url);
  const names = pathNames(url.pathname);
  if (!names) return notFound();
  let root: string;
  try {
    root = await realpath(folder);
  } catch {
    return notFound();
  }

  let found = await realInside(root, names);
  if (found?.isFolder) {
    // Without the slash, the page's relative addresses would start one folder too high.
    if (!url.pathname.endsWith("/")) {
      const location = `/${names.map(encodeURIComponent).join("/")}/${url.search}`;
      return new Response(null, { status: 302, headers: { Location: location } });
    }
    found = undefined;
    for (const index of INDEX_FILES) {
      const page = await realInside(root, [...names, index]);
      if (page && !page.isFolder) {
        found = page;
        break;
      }
    }
  }
  if (!found) return notFound();

  const { path, size } = found;
  const type = CONTENT_TYPES[extname(path).toLowerCase()] ?? "application/octet-stream";
  // The owner edits these files: a reload has to show the change.
  const headers = new Headers({ "Content-Type": type, "Accept-Ranges": "bytes", "Cache-Control": "no-cache" });
  const range = readRange(request.headers.get("range"), size);
  if (range === "unsatisfiable") {
    headers.set("Content-Range", `bytes */${String(size)}`);
    return new Response(null, { status: 416, headers });
  }
  const { start, end } = range ?? { start: 0, end: size - 1 };
  headers.set("Content-Length", String(end - start + 1));
  if (range) headers.set("Content-Range", `bytes ${String(start)}-${String(end)}/${String(size)}`);
  const body =
    request.method === "HEAD" || size === 0
      ? null
      : (Readable.toWeb(createReadStream(path, { start, end })) as ReadableStream<Uint8Array>);
  return new Response(body, { status: range ? 206 : 200, headers });
}
