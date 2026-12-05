// The editor's right-click menu: the formatting commands, and the table commands inside a table, so no syntax has to
// be typed (PRD LIVE-7, LIVE-8). The WebView's own menu would offer browser commands that do not belong in a
// document editor; cut, copy and paste stay on their keys.

/** One menu item: its label and what it runs; a `null` separates groups. */
export type MenuItem = { readonly label: string; readonly run: () => void } | null;

/** The open menu, if any. */
let open: HTMLElement | undefined;

/** Closes the menu. */
function close(): void {
  open?.remove();
  open = undefined;
}

/**
 * Builds the menu's element.
 * @param items The items.
 * @returns The element.
 */
function build(items: readonly MenuItem[]): HTMLElement {
  const menu = document.createElement('div');
  menu.className = 'markpad-menu';
  menu.setAttribute('role', 'menu');
  for (const item of items) {
    if (item === null) {
      const rule = document.createElement('hr');
      rule.setAttribute('role', 'separator');
      menu.append(rule);
      continue;
    }

    const button = document.createElement('button');
    button.type = 'button';
    button.setAttribute('role', 'menuitem');
    button.textContent = item.label;
    button.addEventListener('mousedown', (event) => event.preventDefault());
    button.addEventListener('click', () => {
      close();
      item.run();
    });
    menu.append(button);
  }

  return menu;
}

/**
 * Opens the menu where the user right-clicked, kept inside the window.
 * @param event The right-click.
 * @param items The items.
 */
export function openMenu(event: MouseEvent, items: readonly MenuItem[]): void {
  event.preventDefault();
  close();
  const menu = build(items);
  document.body.append(menu);
  const left = Math.min(event.clientX, window.innerWidth - menu.offsetWidth - 4);
  const top = Math.min(event.clientY, window.innerHeight - menu.offsetHeight - 4);
  menu.style.left = `${Math.max(0, left)}px`;
  menu.style.top = `${Math.max(0, top)}px`;
  open = menu;
  menu.querySelector('button')?.focus();
}

document.addEventListener('mousedown', (event) => {
  if (open !== undefined && !(event.target instanceof Node && open.contains(event.target))) {
    close();
  }
});
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') {
    close();
  }
});
window.addEventListener('blur', close);
