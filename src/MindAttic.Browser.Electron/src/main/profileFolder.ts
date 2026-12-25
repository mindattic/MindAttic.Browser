import { mkdirSync } from "node:fs";
import { homedir } from "node:os";
import { join } from "node:path";
import { app } from "electron";

/**
 * Keeps cookies, logins and caches in `%LOCALAPPDATA%\MindAttic\Browser\Electron` (the page's own in `Partitions\page`
 * there), beside the WPF Browser's profile and apart from it. Call it before the app is ready. A run given a
 * `--user-data-dir` keeps everything there instead: it doesn't share the single-instance lock, and two processes in one
 * profile damage it.
 */
export function useProfileFolder(): void {
  if (app.commandLine.hasSwitch("user-data-dir")) return;
  const local = process.env.LOCALAPPDATA ?? join(homedir(), "AppData", "Local");
  const folder = join(local, "MindAttic", "Browser", "Electron");
  mkdirSync(folder, { recursive: true });
  app.setPath("sessionData", folder);
}
