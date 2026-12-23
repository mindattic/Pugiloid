/** Options for `mindattic-electron` (build, dev, release); everything left out is the kit's default. */
export default {
  appName: "ScrapFighter.Studio",
  main: { bundle: [/^@mindattic\//] },
  builder: {
    appId: "com.mindattic.scrapfighter.studio",
    icon: "build/icon.ico",
    config: { productName: "Scrap Fighter Robot Studio", executableName: "ScrapFighter.Studio.Electron" },
  },
};
