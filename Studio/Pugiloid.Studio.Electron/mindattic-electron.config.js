/** Options for `mindattic-electron` (build, dev, release); everything left out is the kit's default. */
export default {
  appName: "Pugiloid.Studio",
  main: { bundle: [/^@mindattic\//] },
  builder: {
    appId: "com.mindattic.pugiloid.studio",
    icon: "build/icon.ico",
    config: { productName: "Pugiloid Robot Studio", executableName: "Pugiloid.Studio.Electron" },
  },
};
