import * as api from './api.js';
import { element, icon, showError, showToast } from './dom.js';
import { linkDetail, linkRow, sparklineScale } from './links.js';
import { tagDot, tagItems } from './tags.js';

const byId = id => document.getElementById(id);
const createForm = byId('create-form');
const menu = byId('menu');
const detail = byId('detail');

const statuses = [
  { value: 'all', label: 'Tutti', matches: () => true },
  { value: 'active', label: 'Attivi', matches: link => link.isActive },
  { value: 'expired', label: 'Scaduti', matches: link => !link.isActive }
];

const lastExpiry = Number.MAX_SAFE_INTEGER;
const expiryOrder = link => {
  if (!link.isActive) {
    return lastExpiry;
  }
  return link.expiresAt ? Date.parse(link.expiresAt) : lastExpiry - 1;
};
const sorts = [
  { value: 'clicks', label: 'Più cliccati', compare: (a, b) => b.clickCount - a.clickCount },
  { value: 'recent', label: 'Più recenti', compare: (a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt) },
  { value: 'name', label: 'Nome A-Z', compare: (a, b) => a.code.localeCompare(b.code, 'it') },
  { value: 'expiring', label: 'In scadenza', compare: (a, b) => expiryOrder(a) - expiryOrder(b) }
];

let links = [];
let tags = [];
let selectedId = null;
let status = statuses[0];
let tagId = null;
let search = '';
let sort = sorts.find(item => item.value === localStorage.getItem('sort')) ?? sorts[0];
let createTagId = null;
let menuButton = null;

function visibleLinks() {
  const text = search.trim().toLowerCase();
  return links
    .filter(link =>
      status.matches(link)
      && (tagId === null || link.tag?.id === tagId)
      && [link.code, link.title, link.targetUrl].some(value => value.toLowerCase().includes(text)))
    .sort(sort.compare);
}

function renderFilters() {
  byId('status-filter').replaceChildren(...statuses.map(item => element('button', {
    type: 'button',
    'aria-pressed': String(item === status),
    'data-key': `status-${item.value}`,
    onclick: () => { status = item; render(); }
  }, `${item.label} ${links.filter(item.matches).length}`)));

  byId('tag-filter').replaceChildren(...tags.filter(tag => tag.linkCount > 0).map(tag => element('button', {
    type: 'button',
    class: `tag ${tag.color}`,
    'aria-pressed': String(tag.id === tagId),
    'data-key': `tag-${tag.id}`,
    onclick: () => { tagId = tag.id === tagId ? null : tag.id; render(); }
  }, tag.name)));

  const sortName = sort.label.charAt(0).toLowerCase() + sort.label.slice(1);
  byId('sort').replaceChildren(icon('sort'), `Ordina: ${sortName}`, icon('chevron'));
}

function renderTagPickers() {
  const known = id => (tags.some(tag => tag.id === id) ? id : null);
  createTagId = known(createTagId);

  for (const [button, id] of [[byId('create-tag'), createTagId]]) {
    const tag = tags.find(item => item.id === id);
    button.replaceChildren(
      tagDot(tag?.color ?? ''),
      element('span', { class: 'picker-label' }, tag?.name ?? 'Nessuno'),
      icon('chevron'));
  }
}

function render() {
  const focusedKey = document.activeElement?.dataset.key;
  const visible = visibleLinks();
  const selected = visible.find(link => link.id === selectedId)
    ?? visible[0]
    ?? links.find(link => link.id === selectedId)
    ?? [...links].sort(sort.compare)[0];
  const scale = sparklineScale(links);

  renderFilters();

  byId('links').replaceChildren(...visible.map(link => linkRow(link, {
    selected: link === selected,
    scale,
    onSelect: () => select(link),
    onMenu: button => showMenu(button, linkActions(link))
  })));

  byId('empty').hidden = visible.length > 0;
  byId('reset-filters').hidden = links.length === 0;
  byId('empty-text').textContent = links.length === 0
    ? 'Non hai ancora nessun link. Crea il primo qui sopra.'
    : 'Nessun link corrisponde alla ricerca.';

  detail.hidden = !selected;
  detail.replaceChildren(...(selected ? linkDetail(selected, {
    onCopy: () => copy(selected)
  }) : []));

  restoreFocus(focusedKey);
}

function restoreFocus(key) {
  if (key) {
    document.querySelector(`[data-key="${key}"]`)?.focus({ preventScroll: true });
  }
}

async function refresh() {
  try {
    [links, tags] = await Promise.all([api.getLinks(), api.getTags()]);
  } catch (error) {
    showToast(error.message, true);
    return;
  }

  if (!links.some(link => link.tag?.id === tagId)) {
    tagId = null;
  }

  const focusedKey = document.activeElement?.dataset.key;
  render();
  renderTagPickers();
  restoreFocus(focusedKey);
}

function resetFilters() {
  status = statuses[0];
  tagId = null;
  search = byId('search').value = '';
}

function select(link) {
  selectedId = link.id;
  render();
  if (detail.getBoundingClientRect().top > innerHeight - 100) {
    detail.scrollIntoView();
  }
}

function linkActions(link) {
  return [
    { label: 'Copia link', icon: 'copy', run: () => copy(link) }
  ];
}

function showMenu(button, items) {
  menu.hidePopover();
  menu.replaceChildren(...items.map(item => element('button', {
    type: 'button',
    class: item.className,
    role: item.checked === undefined ? 'menuitem' : 'menuitemradio',
    'aria-checked': item.checked === undefined ? null : String(item.checked),
    onclick: () => { menu.hidePopover(); item.run(); }
  },
    item.dot === undefined ? null : tagDot(item.dot),
    item.icon ? icon(item.icon) : null,
    item.label,
    item.checked ? icon('check') : null)));

  (button.closest('dialog') ?? document.body).append(menu);
  menuButton = button;
  button.setAttribute('aria-expanded', 'true');

  const target = button.getBoundingClientRect();
  menu.style.minWidth = `${Math.max(190, target.width)}px`;
  menu.style.maxHeight = 'none';
  menu.showPopover();

  const spaceBelow = innerHeight - target.bottom - 16;
  const spaceAbove = target.top - 16;
  const below = menu.offsetHeight <= spaceBelow || spaceBelow >= spaceAbove;
  menu.style.maxHeight = `${below ? spaceBelow : spaceAbove}px`;
  menu.style.top = `${below ? target.bottom + 8 : target.top - menu.offsetHeight - 8}px`;

  const alignRight = button.classList.contains('more') || target.left + menu.offsetWidth > innerWidth - 20;
  menu.style.left = `${alignRight ? target.right - menu.offsetWidth : target.left}px`;
  menu.querySelector('button').focus({ preventScroll: true });
}

async function copy(link) {
  try {
    await navigator.clipboard.writeText(`${location.origin}/${link.code}`);
    showToast(`Link /${link.code} copiato`);
  } catch {
    showToast('Il browser non permette di copiare il link.', true);
  }
}

async function submit(container, button, action) {
  showError(container, null);
  if (button) {
    button.disabled = true;
  }
  try {
    await action();
  } catch (error) {
    showError(container, error.message);
  } finally {
    if (button) {
      button.disabled = false;
    }
  }
}

createForm.addEventListener('submit', event => {
  event.preventDefault();
  submit(createForm, event.submitter, async () => {
    const fields = createForm.elements;
    const link = await api.createLink({
      targetUrl: fields.targetUrl.value,
      code: fields.code.value,
      tagId: createTagId
    });
    createForm.reset();
    createTagId = null;
    selectedId = link.id;
    resetFilters();
    await refresh();
    showToast(`Link /${link.code} creato`);
  });
});

byId('reset-filters').addEventListener('click', () => {
  resetFilters();
  render();
  document.querySelector('.link-info').focus({ preventScroll: true });
});

byId('create-tag').addEventListener('click', event => showMenu(event.currentTarget, tagItems(tags, createTagId, id => {
  createTagId = id;
  renderTagPickers();
})));

byId('sort').addEventListener('click', event => showMenu(event.currentTarget, sorts.map(item => ({
  label: item.label,
  checked: item === sort,
  run: () => {
    sort = item;
    localStorage.setItem('sort', item.value);
    render();
  }
}))));

menu.addEventListener('beforetoggle', event => {
  if (event.newState === 'closed') {
    menuButton.setAttribute('aria-expanded', 'false');
  }
});

menu.addEventListener('keydown', event => {
  if (event.key === 'Tab') {
    menu.hidePopover();
    return;
  }

  const step = { ArrowDown: 1, ArrowUp: -1 }[event.key];
  if (step) {
    event.preventDefault();
    const items = [...menu.children];
    items.at((items.indexOf(document.activeElement) + step) % items.length).focus();
  }
});

byId('search').addEventListener('input', event => {
  search = event.target.value;
  render();
});

const shortcutButton = byId('add-shortcut');

shortcutButton.addEventListener('click', async () => {
  try {
    await api.createShortcut();
    shortcutButton.hidden = true;
    showToast('Icona di Piccino aggiunta al desktop');
  } catch (error) {
    showToast(error.message, true);
  }
});

function renderTheme() {
  const dark = document.documentElement.dataset.theme === 'dark';
  const button = byId('theme-toggle');
  button.replaceChildren(icon(dark ? 'sun' : 'moon'), dark ? 'Tema chiaro' : 'Tema scuro');
}

byId('theme-toggle').addEventListener('click', () => {
  const root = document.documentElement;
  root.dataset.theme = root.dataset.theme === 'dark' ? 'light' : 'dark';
  localStorage.setItem('theme', root.dataset.theme);
  renderTheme();
});

document.querySelectorAll('.host').forEach(host => { host.textContent = `${location.host}/`; });
addEventListener('scroll', event => {
  if (event.target !== menu) {
    menu.hidePopover();
  }
}, { passive: true, capture: true });
addEventListener('focus', () => {
  if (!document.querySelector('dialog[open], :popover-open')) {
    refresh();
  }
});

renderTheme();
refresh();
api.canCreateShortcut().then(canCreate => { shortcutButton.hidden = !canCreate; }, () => {});
