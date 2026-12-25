import { EmbeddedBrowser } from "@mindattic/electron-react";
import { PAGE_VIEW } from "../../pageView";
import "./home.css";

/**
 * The browsed page: all the space between the frame's chrome strip and its status bar. Main draws the page over this
 * element, and the kit moves it whenever the element, the window or the display's scale changes.
 */
export function HomePage() {
  return <EmbeddedBrowser className="browser-page" name={PAGE_VIEW} label="Web page" addressBar={false} />;
}
