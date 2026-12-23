import { createApp } from "@mindattic/electron-main";
import { nativeTheme } from "electron";

/** A switch's value on this command line: `--name value` or `--name=value`. */
function valueOf(name: string): string | undefined {
  const at = process.argv.findIndex((arg) => arg === name || arg.startsWith(`${name}=`));
  const arg = process.argv[at];
  if (arg === undefined) return undefined;
  return arg.includes("=") ? arg.slice(name.length + 1) : process.argv[at + 1];
}

/** Passed on to the backend: another robots folder, and another game exe. */
const backendArgs = ["--robots", "--game"].flatMap((name) => {
  const value = valueOf(name);
  return value === undefined ? [] : [name, value];
});

// The window is black whatever Windows is set to, so its title bar is too.
nativeTheme.themeSource = "dark";

void createApp({
  name: "scrapfighter-studio",
  title: "Scrap Fighter Robot Studio",
  bridgeRole: "electron",
  window: { width: 1600, height: 960, minWidth: 1120, minHeight: 680, backgroundColor: "#000000" },
  backend: {
    appName: "ScrapFighter.Studio",
    exeName: "ScrapFighter.Studio.UiHost.exe",
    args: backendArgs,
    devPath: "../ScrapFighter.Studio.UiHost/bin/Debug/net10.0/ScrapFighter.Studio.UiHost.exe",
  },
});
