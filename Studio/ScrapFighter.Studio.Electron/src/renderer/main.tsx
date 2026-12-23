import "@mindattic/electron-react/styles.css";
import "@mindattic/electron-shell/styles.css";
import "./theme.css";
import "./studio.css";
import { createBridge } from "@mindattic/electron-react";
import { defineApp, restoreTheme, ShellRoot } from "@mindattic/electron-shell";
import { createRoot } from "react-dom/client";
import contract from "../../contract";
import { StudioFrame } from "./StudioFrame";

const app = defineApp({ name: "Scrap Fighter Robot Studio" });
const root = document.querySelector("#root");
if (!root) throw new Error("index.html has no #root.");

restoreTheme("noir");
// ShellRoot, not mountApp: one screen, with no sidebar or pages.
createRoot(root).render(
  <ShellRoot app={app} bridge={createBridge({ role: "electron" })} contract={contract} defaultTheme="noir" deepLinks={false}>
    <StudioFrame />
  </ShellRoot>,
);
