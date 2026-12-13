// The menu a property's icon opens in Live Preview's properties block (docs/SDD.md section 12.30): Property type, a
// submenu of the types with the property's own ticked and those its value cannot hold unavailable, then Remove. It
// sits inside the name's cell, so the editor leaves its events alone, and closes on Escape or when focus leaves it.
// The arrow keys move through it: up and down within a menu, right into the submenu and left out of it.
import type { EditorView } from '@codemirror/view';

/** The class of a property's menu, and of its submenu. */
export const menuClass = 'markpad-property-menu';

/** One item of a menu. */
export interface MenuEntry {
  /** What the item says. */
  readonly label: string;

  /** What choosing it does; an item with a submenu has none. */
  readonly act?: () => void;

  /** The submenu it opens. */
  readonly submenu?: readonly MenuEntry[];

  /** Whether it is the ticked one of a set, such as the property's own type; absent for an item of no set. */
  readonly checked?: boolean;

  /** Whether it is shown but cannot be chosen. */
  readonly disabled?: boolean;

  /** Whether it deletes something, which draws it in red after a line. */
  readonly danger?: boolean;

  /** The property type whose icon it shows before its label, as `data-property-kind` names one. */
  readonly icon?: string;
}

/**
 * Makes a property's menu, which focuses its first item once it is shown.
 * @param view The editor, which takes focus back when the menu closes on a choice or Escape.
 * @param entries The menu's items.
 * @returns The menu.
 */
export function menuOf(view: EditorView, entries: readonly MenuEntry[]): HTMLElement {
  let closed = false;
  const close = (): void => {
    // Removing the menu while its item has focus fires focusout, which calls this again during the removal.
    if (closed) {
      return;
    }

    closed = true;
    menu.previousElementSibling?.setAttribute('aria-expanded', 'false');
    menu.remove();
  };
  const choose = (act: () => void): void => {
    close();
    act();
    view.focus();
  };
  const menu = levelOf(entries, choose);
  menu.addEventListener('keydown', (key) => {
    if (key.key === 'Escape') {
      key.preventDefault();
      close();
      view.focus();
    }
  });
  // A press in the menu keeps focus where it is, so a press on an unavailable item does not close the menu.
  menu.addEventListener('mousedown', (event) => event.preventDefault());
  menu.addEventListener('focusout', (event) => {
    if (!(event.relatedTarget instanceof Node && menu.contains(event.relatedTarget))) {
      close();
    }
  });
  requestAnimationFrame(() => firstItem(menu)?.focus());
  return menu;
}

/**
 * Makes one level of a menu: the menu itself, or a submenu.
 * @param entries The level's items.
 * @param choose Closes the whole menu and does what an item does.
 * @returns The level.
 */
function levelOf(entries: readonly MenuEntry[], choose: (act: () => void) => void): HTMLElement {
  const level = document.createElement('div');
  level.className = menuClass;
  level.setAttribute('role', 'menu');
  entries.forEach((entry, index) => {
    if (entry.danger === true && index > 0) {
      const line = document.createElement('div');
      line.className = 'markpad-property-menu-separator';
      line.setAttribute('role', 'separator');
      level.append(line);
    }

    level.append(itemOf(level, entry, choose));
  });
  level.addEventListener('keydown', (key) => {
    if (key.key === 'ArrowDown' || key.key === 'ArrowUp') {
      key.preventDefault();
      key.stopPropagation();
      moveFocus(level, key.key === 'ArrowDown' ? 1 : -1);
    }
  });
  return level;
}

/**
 * Makes one item of a menu.
 * @param level The menu it is in.
 * @param entry The item.
 * @param choose Closes the whole menu and does what an item does.
 * @returns The item.
 */
function itemOf(level: HTMLElement, entry: MenuEntry, choose: (act: () => void) => void): HTMLButtonElement {
  const item = document.createElement('button');
  item.type = 'button';
  item.textContent = entry.label;
  if (entry.icon !== undefined) {
    const icon = document.createElement('span');
    icon.className = 'markpad-property-menu-icon';
    icon.setAttribute('aria-hidden', 'true');
    item.dataset['propertyKind'] = entry.icon;
    item.prepend(icon);
  }

  item.disabled = entry.disabled === true;
  item.setAttribute('role', entry.checked === undefined ? 'menuitem' : 'menuitemradio');
  if (entry.checked !== undefined) {
    item.setAttribute('aria-checked', String(entry.checked));
  }

  if (entry.danger === true) {
    item.classList.add('markpad-property-menu-danger');
  }

  const submenu = entry.submenu;
  if (submenu === undefined) {
    item.addEventListener('mouseenter', () => closeSubmenu(level));
    item.addEventListener('click', () => choose(entry.act ?? ((): void => undefined)));
    return item;
  }

  item.setAttribute('aria-haspopup', 'menu');
  item.setAttribute('aria-expanded', 'false');
  item.addEventListener('mouseenter', () => openSubmenu(level, item, submenu, choose, false));
  item.addEventListener('click', () => openSubmenu(level, item, submenu, choose, true));
  item.addEventListener('keydown', (key) => {
    if (key.key === 'ArrowRight' || key.key === 'Enter' || key.key === ' ') {
      key.preventDefault();
      openSubmenu(level, item, submenu, choose, true);
    }
  });
  return item;
}

/**
 * Opens a submenu beside its item, unless it is open already.
 * @param level The menu the item is in.
 * @param item The item.
 * @param entries The submenu's items.
 * @param choose Closes the whole menu and does what an item does.
 * @param focus Whether to focus the submenu's first item, as a click or a key does and a hover does not.
 */
function openSubmenu(
  level: HTMLElement,
  item: HTMLElement,
  entries: readonly MenuEntry[],
  choose: (act: () => void) => void,
  focus: boolean,
): void {
  let submenu = level.querySelector<HTMLElement>(':scope > .' + menuClass);
  if (submenu === null) {
    submenu = levelOf(entries, choose);
    submenu.classList.add('markpad-property-submenu');
    submenu.style.top = `${item.offsetTop - 5}px`;
    submenu.addEventListener('keydown', (key) => {
      if (key.key === 'ArrowLeft' || key.key === 'Escape') {
        key.preventDefault();
        key.stopPropagation();
        item.focus();
        closeSubmenu(level);
      }
    });
    level.append(submenu);
    item.setAttribute('aria-expanded', 'true');
  }

  if (focus) {
    firstItem(submenu)?.focus();
  }
}

/**
 * Closes a menu's open submenu, after moving focus out of it so its removal does not take focus from the menu.
 * @param level The menu.
 */
function closeSubmenu(level: HTMLElement): void {
  const submenu = level.querySelector<HTMLElement>(':scope > .' + menuClass);
  const trigger = level.querySelector<HTMLElement>(':scope > [aria-haspopup]');
  if (submenu === null) {
    return;
  }

  if (submenu.contains(document.activeElement)) {
    trigger?.focus();
  }

  trigger?.setAttribute('aria-expanded', 'false');
  submenu.remove();
}

/**
 * Moves focus to the next or the previous item of a menu that can be chosen, round from one end to the other.
 * @param level The menu.
 * @param step 1 for the next item, -1 for the previous.
 */
function moveFocus(level: HTMLElement, step: number): void {
  const items = [...level.querySelectorAll<HTMLButtonElement>(':scope > button:not(:disabled)')];
  const at = items.findIndex((item) => item === document.activeElement);
  const next = at === -1 ? (step > 0 ? 0 : items.length - 1) : (at + step + items.length) % items.length;
  items[next]?.focus();
}

/**
 * Gets a menu's first item that can be chosen.
 * @param level The menu.
 * @returns The item, or `null` when there is none.
 */
function firstItem(level: HTMLElement): HTMLButtonElement | null {
  return level.querySelector<HTMLButtonElement>(':scope > button:not(:disabled)');
}
