/** Options for `mindattic-electron` (build, dev, release); everything left out is the kit's default. */
export default {
  appName: "ServoBout.Studio",
  main: { bundle: [/^@mindattic\//] },
  builder: {
    appId: "com.mindattic.servobout.studio",
    icon: "build/icon.ico",
    config: { productName: "ServoBout Robot Studio", executableName: "ServoBout.Studio.Electron" },
  },
};
