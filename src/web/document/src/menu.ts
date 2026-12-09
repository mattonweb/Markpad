// The editor's right-click menu: the formatting commands, and the table commands inside a table, so no syntax has to
// be typed (PRD LIVE-7, LIVE-8). The WebView's own menu would offer browser commands that do not belong in a
// document editor; cut, copy and paste stay on their keys. An item can open a submenu beside it, as the table's Row
// and Column do.

/** One menu item: its label and what it runs, or the items of its submenu; a `null` separates groups. */
export type MenuItem =
  | { readonly label: string; readonly run: () => void }
  | { readonly label: string; readonly items: readonly MenuItem[] }
  | null;

/** The open menu first, then any submenu open from it. */
let open: HTMLElement[] = [];

/** Closes the menu and its submenus. */
function close(): void {
  for (const menu of open) {
    menu.remove();
  }

  open = [];
}

/**
 * Closes the submenus deeper than a level.
 * @param level How many menus stay open.
 */
function closeFrom(level: number): void {
  for (const menu of open.splice(level)) {
    menu.remove();
  }
}

/**
 * Places a menu at a point, kept inside the window, and focuses its first item.
 * @param menu The menu.
 * @param x Where its left edge goes.
 * @param y Where its top edge goes.
 * @param flipX Where its right edge goes instead, when it does not fit at `x`.
 */
function place(menu: HTMLElement, x: number, y: number, flipX: number): void {
  document.body.append(menu);
  const left = x + menu.offsetWidth + 4 <= window.innerWidth ? x : flipX - menu.offsetWidth;
  const top = Math.min(y, window.innerHeight - menu.offsetHeight - 4);
  menu.style.left = `${Math.max(0, left)}px`;
  menu.style.top = `${Math.max(0, top)}px`;
  menu.querySelector('button')?.focus();
}

/**
 * Opens a submenu beside its item.
 * @param button The item.
 * @param items The submenu's items.
 * @param level The submenu's level, 1 below the menu.
 */
function openSubmenu(button: HTMLElement, items: readonly MenuItem[], level: number): void {
  if (open[level]?.dataset['owner'] === button.id) {
    return;
  }

  closeFrom(level);
  const submenu = build(items, level + 1);
  submenu.dataset['owner'] = button.id;
  const box = button.getBoundingClientRect();
  open.push(submenu);
  place(submenu, box.right + 2, box.top - 5, box.left - 2);
}

/**
 * Builds a menu's element.
 * @param items The items.
 * @param level How many menus are open above it, itself included.
 * @returns The element.
 */
function build(items: readonly MenuItem[], level: number): HTMLElement {
  const menu = document.createElement('div');
  menu.className = 'markpad-menu';
  menu.setAttribute('role', 'menu');
  menu.addEventListener('keydown', (event) => {
    if (event.key === 'ArrowLeft' && level > 1) {
      const owner = menu.dataset['owner'];
      closeFrom(level - 1);
      document.getElementById(owner ?? '')?.focus();
    }
  });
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
    if ('items' in item) {
      button.id = `markpad-menu-${level}-${menu.childElementCount}`;
      button.classList.add('markpad-submenu');
      button.setAttribute('aria-haspopup', 'menu');
      button.addEventListener('mouseenter', () => openSubmenu(button, item.items, level));
      button.addEventListener('click', () => openSubmenu(button, item.items, level));
      button.addEventListener('keydown', (event) => {
        if (event.key === 'ArrowRight') {
          openSubmenu(button, item.items, level);
        }
      });
    } else {
      button.addEventListener('mouseenter', () => closeFrom(level));
      button.addEventListener('click', () => {
        close();
        item.run();
      });
    }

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
  const menu = build(items, 1);
  open = [menu];
  place(menu, event.clientX, event.clientY, event.clientX);
}

document.addEventListener('mousedown', (event) => {
  if (open.length > 0 && !open.some((menu) => event.target instanceof Node && menu.contains(event.target))) {
    close();
  }
});
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') {
    close();
  }
});
window.addEventListener('blur', close);
