// The app's shortcuts, and the zoom from Ctrl and the mouse wheel. While the page has focus, keystrokes and the wheel
// reach it rather than the window, so the page sends them to the host, which runs them.
import type { PageMessage } from './bridge';
import { shortcutFor, zoomFor } from './changes';

/** The least time between two zoom steps from the mouse wheel. */
const zoomPauseMilliseconds = 100;

/**
 * Sends the app's shortcuts to the host, and Ctrl with the mouse wheel as a zoom, at most one step per pause, so a
 * touchpad's pinch, which sends many small turns, does not race through the levels.
 * @param send Sends a message to the host.
 */
export function sendShortcuts(send: (message: PageMessage) => void): void {
  let lastZoomTime = Number.NEGATIVE_INFINITY;
  document.addEventListener(
    'keydown',
    (event) => {
      const command = shortcutFor(event);
      if (command !== undefined) {
        event.preventDefault();
        event.stopPropagation();
        send({ type: 'shortcut', command });
      }
    },
    { capture: true },
  );
  document.addEventListener(
    'wheel',
    (event) => {
      const command = zoomFor(event);
      if (command === undefined) {
        return;
      }

      event.preventDefault();
      if (event.timeStamp - lastZoomTime >= zoomPauseMilliseconds) {
        lastZoomTime = event.timeStamp;
        send({ type: 'shortcut', command });
      }
    },
    { capture: true, passive: false },
  );
}
