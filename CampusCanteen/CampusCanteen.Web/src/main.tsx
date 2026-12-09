import React from "react";
import ReactDOM from "react-dom/client";
import App from "./App";
import { removeLegacyPush } from "./api/removeLegacyPush";
import "./styles.css";
import "./components/ui.css";

void removeLegacyPush().catch(error => console.error("Could not remove the legacy push subscription.", error));

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>,
);
