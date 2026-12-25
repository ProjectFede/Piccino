import * as api from './api.js';
import { element, icon, showError, showToast } from './dom.js';
import { linkDetail, linkRow, sparklineScale } from './links.js';
import { colorPicker, tagDot, tagItems, tagRow, unusedColor } from './tags.js';

const byId = id => document.getElementById(id);
const createForm = byId('create-form');
const editDialog = byId('edit-dialog');
const editForm = byId('edit-form');
const tagsDialog = byId('tags-dialog');
const tagForm = byId('tag-form');
const deleteDialog = byId('delete-dialog');
const qrDialog = byId('qr-dialog');
const qrImage = byId('qr-image');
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
const checkedIds = new Set();
let status = statuses[0];
let tagId = null;
let search = '';
let sort = sorts.find(item => item.value === localStorage.getItem('sort')) ?? sorts[0];
let createTagId = null;
let editTagId = null;
let openLink = null;
let confirmDelete = null;
let useNewTag = null;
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

  const tagFilter = byId('tag-filter');
  const tagScroll = tagFilter.scrollLeft;
  tagFilter.replaceChildren(...tags.filter(tag => tag.linkCount > 0).map(tag => element('button', {
    type: 'button',
    class: `tag ${tag.color}`,
    'aria-pressed': String(tag.id === tagId),
    'data-key': `tag-${tag.id}`,
    onclick: () => { tagId = tag.id === tagId ? null : tag.id; render(); }
  }, tag.name)));
  tagFilter.scrollLeft = tagScroll;

  const sortName = sort.label.charAt(0).toLowerCase() + sort.label.slice(1);
  byId('sort').replaceChildren(icon('sort'), `Ordina: ${sortName}`, icon('chevron'));
}

function renderBulk(visible) {
  for (const id of checkedIds) {
    if (!visible.some(link => link.id === id)) {
      checkedIds.delete(id);
    }
  }

  byId('bulk').hidden = checkedIds.size === 0;
  byId('bulk-count').textContent = checkedIds.size === 1 ? '1 selezionato' : `${checkedIds.size} selezionati`;
}

function renderTagPickers() {
  const known = id => (tags.some(tag => tag.id === id) ? id : null);
  createTagId = known(createTagId);
  editTagId = known(editTagId);

  for (const [button, id] of [[byId('create-tag'), createTagId], [byId('edit-tag'), editTagId]]) {
    const tag = tags.find(item => item.id === id);
    button.replaceChildren(
      tagDot(tag?.color ?? ''),
      element('span', { class: 'picker-label' }, tag?.name ?? 'Nessuno'),
      icon('chevron'));
  }
}

function renderTags() {
  byId('tag-list').replaceChildren(...tags.map(tag => tagRow(tag, {
    onSave: value => submit(tagsDialog, null, async () => {
      await api.updateTag(tag.id, value);
      await refresh();
    }),
    onDelete: () => submit(tagsDialog, null, async () => {
      await api.deleteTag(tag.id);
      await refresh();
      showToast(`Tag ${tag.name} eliminato`);
    })
  })));
  byId('no-tags').hidden = tags.length > 0;
  byId('new-tag-color').replaceChildren(colorPicker('color', unusedColor(tags)));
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
  renderBulk(visible);

  byId('links').replaceChildren(...visible.map(link => linkRow(link, {
    selected: link === selected,
    checked: checkedIds.has(link.id),
    scale,
    onSelect: () => select(link),
    onCheck: checked => {
      if (checked) {
        checkedIds.add(link.id);
      } else {
        checkedIds.delete(link.id);
      }
      render();
    },
    onMenu: button => showMenu(button, linkActions(link))
  })));

  byId('empty').hidden = visible.length > 0;
  byId('reset-filters').hidden = links.length === 0;
  byId('empty-text').textContent = links.length === 0
    ? 'Non hai ancora nessun link. Crea il primo qui sopra.'
    : 'Nessun link corrisponde alla ricerca.';

  const detailScroll = detail.querySelector('.detail-body')?.scrollTop ?? 0;
  detail.hidden = !selected;
  detail.replaceChildren(...(selected ? linkDetail(selected, {
    onCopy: () => copy(selected),
    onEdit: () => showEdit(selected),
    onQr: () => showQr(selected),
    onDelete: () => showDelete(selected),
    onToggleLimit: () => toggle(selected, 'clickLimit', 'Limite di clic rimosso'),
    onToggleExpiry: () => toggle(selected, 'expiresAt', 'Scadenza rimossa')
  }) : []));
  if (selected) {
    detail.querySelector('.detail-body').scrollTop = detailScroll;
  }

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
  renderTags();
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
    { label: 'Copia link', icon: 'copy', run: () => copy(link) },
    { label: 'Modifica', icon: 'edit', run: () => showEdit(link) },
    { label: 'Mostra QR', icon: 'qr', run: () => showQr(link) },
    { label: 'Elimina', icon: 'delete', className: 'delete', run: () => showDelete(link) }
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

function localDateTime(value) {
  const date = new Date(value);
  return new Date(date - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function showEdit(link, focus = 'targetUrl') {
  openLink = link;
  byId('edit-title').textContent = `Modifica /${link.code}`;
  byId('edit-submit').textContent = 'Salva';
  openEditDialog(link, focus);
}

function showSave(targetUrl, title) {
  openLink = null;
  byId('edit-title').textContent = 'Salva in Piccino';
  byId('edit-submit').textContent = 'Crea link';
  openEditDialog({ targetUrl, title, code: '' }, 'code');
}

function openEditDialog(link, focus) {
  editTagId = link.tag?.id ?? null;
  const fields = editForm.elements;
  fields.targetUrl.value = link.targetUrl;
  fields.code.value = link.code;
  fields.title.value = link.title;
  fields.clickLimit.value = link.clickLimit ?? '';
  fields.expiresAt.value = link.expiresAt ? localDateTime(link.expiresAt) : '';
  renderTagPickers();
  showError(editForm, null);
  editDialog.showModal();
  fields[focus].focus();
}

function showTags(onCreated = null) {
  useNewTag = onCreated;
  showError(tagsDialog, null);
  tagForm.reset();
  renderTags();
  tagsDialog.showModal();
  tagForm.elements.name.focus();
}

async function showQr(link) {
  byId('qr-title').textContent = `QR code di /${link.code}`;
  qrImage.alt = `QR code di ${link.targetUrl}`;
  qrImage.hidden = true;
  showError(qrDialog, null);
  qrDialog.showModal();

  try {
    const image = await api.getQrCode(link.id);
    URL.revokeObjectURL(qrImage.src);
    qrImage.src = URL.createObjectURL(image);
    qrImage.hidden = false;
  } catch (error) {
    showError(qrDialog, error.message);
  }
}

function askDelete({ title, text, button, run }) {
  confirmDelete = run;
  byId('delete-title').textContent = title;
  byId('delete-text').textContent = text;
  byId('delete-confirm').textContent = button;
  showError(deleteDialog, null);
  deleteDialog.showModal();
}

function showDelete(link) {
  askDelete({
    title: `Eliminare /${link.code}?`,
    text: 'Il link e i suoi clic verranno eliminati per sempre.',
    button: 'Elimina',
    run: async () => {
      await api.deleteLink(link.id);
      deleteDialog.close();
      await refresh();
      showToast(`Link /${link.code} eliminato`);
    }
  });
}

async function runBulk(action, message) {
  try {
    await action();
    checkedIds.clear();
    await refresh();
    showToast(message);
  } catch (error) {
    await refresh();
    showToast(error.message, true);
  }
}

function showBulkDelete() {
  const ids = [...checkedIds];
  const one = ids.length === 1;
  askDelete({
    title: `Eliminare ${ids.length} link?`,
    text: one
      ? 'Il link e i suoi clic verranno eliminati per sempre.'
      : 'I link e i loro clic verranno eliminati per sempre.',
    button: `Elimina ${ids.length} link`,
    run: () => {
      deleteDialog.close();
      return runBulk(() => api.deleteLinks(ids), `${ids.length} link ${one ? 'eliminato' : 'eliminati'}`);
    }
  });
}

function changeCheckedTag(id) {
  const ids = [...checkedIds];
  return runBulk(() => api.changeTag(ids, id), `Tag cambiato a ${ids.length} link`);
}

async function toggle(link, field, message) {
  if (link[field] === null) {
    showEdit(link, field);
    return;
  }

  try {
    await api.updateLink(link.id, { ...link, tagId: link.tag?.id, [field]: null });
    await refresh();
    showToast(message);
  } catch (error) {
    showToast(error.message, true);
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

editForm.addEventListener('submit', event => {
  event.preventDefault();
  submit(editForm, event.submitter, async () => {
    const fields = editForm.elements;
    if (fields.clickLimit.validity.badInput || fields.clickLimit.validity.stepMismatch) {
      throw new Error('Il limite di clic deve essere un numero intero.');
    }
    if (fields.expiresAt.validity.badInput) {
      throw new Error('Completa la data e l’ora di scadenza.');
    }

    const values = {
      targetUrl: fields.targetUrl.value,
      code: fields.code.value,
      title: fields.title.value,
      tagId: editTagId,
      clickLimit: fields.clickLimit.value ? Number(fields.clickLimit.value) : null,
      expiresAt: fields.expiresAt.value ? new Date(fields.expiresAt.value).toISOString() : null
    };
    const link = openLink ? await api.updateLink(openLink.id, values) : await api.createLink(values);
    selectedId = link.id;
    editDialog.close();
    if (!openLink) {
      resetFilters();
    }
    await refresh();
    showToast(`Link /${link.code} ${openLink ? 'salvato' : 'creato'}`);
  });
});

tagForm.addEventListener('submit', event => {
  event.preventDefault();
  submit(tagsDialog, event.submitter, async () => {
    const { name, color } = tagForm.elements;
    const tag = await api.createTag({ name: name.value, color: color.value });
    tagForm.reset();
    await refresh();
    if (useNewTag) {
      tagsDialog.close();
      await useNewTag(tag.id);
      return;
    }
    name.focus();
  });
});

byId('delete-confirm').addEventListener('click', event => {
  submit(deleteDialog, event.currentTarget, confirmDelete);
});

byId('reset-filters').addEventListener('click', () => {
  resetFilters();
  render();
  document.querySelector('.link-info').focus({ preventScroll: true });
});

byId('bulk-all').addEventListener('click', () => {
  visibleLinks().forEach(link => checkedIds.add(link.id));
  render();
});

byId('bulk-tag').addEventListener('click', event =>
  showMenu(event.currentTarget, tagItems(tags, undefined, changeCheckedTag, () => showTags(changeCheckedTag))));

byId('bulk-delete').addEventListener('click', showBulkDelete);

byId('bulk-cancel').addEventListener('click', () => {
  checkedIds.clear();
  render();
});

function chooseCreateTag(id) {
  createTagId = id;
  renderTagPickers();
}

function chooseEditTag(id) {
  editTagId = id;
  renderTagPickers();
}

byId('create-tag').addEventListener('click', event =>
  showMenu(event.currentTarget, tagItems(tags, createTagId, chooseCreateTag, () => showTags(chooseCreateTag))));

byId('edit-tag').addEventListener('click', event =>
  showMenu(event.currentTarget, tagItems(tags, editTagId, chooseEditTag, () => showTags(chooseEditTag))));

byId('manage-tags').addEventListener('click', () => showTags());

byId('tag-filter').addEventListener('wheel', event => {
  const row = event.currentTarget;
  if (event.deltaY && row.scrollWidth > row.clientWidth) {
    event.preventDefault();
    row.scrollLeft += event.deltaY;
  }
}, { passive: false });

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

document.querySelectorAll('[data-close]').forEach(button =>
  button.addEventListener('click', () => button.closest('dialog').close()));

byId('search').addEventListener('input', event => {
  search = event.target.value;
  render();
});

const bookmarkDialog = byId('bookmark-dialog');
const saveBookmark = byId('save-bookmark');
saveBookmark.href = `javascript:void open('${location.origin}/%23url='+encodeURIComponent(location.href)+'&title='+encodeURIComponent(document.title),'_blank','noopener')`;
saveBookmark.addEventListener('click', event => {
  event.preventDefault();
  showError(bookmarkDialog, 'Qui non basta premerlo: trascinalo sulla barra dei preferiti.');
});
byId('show-bookmark').addEventListener('click', () => {
  showError(bookmarkDialog, null);
  bookmarkDialog.showModal();
});

function openSharedPage() {
  const page = new URLSearchParams(location.hash.slice(1));
  if (!page.has('url')) {
    return;
  }

  history.replaceState(null, '', location.pathname);
  if (/^https?:\/\//i.test(page.get('url')) && URL.canParse(page.get('url'))) {
    showSave(page.get('url'), (page.get('title') ?? '').trim().slice(0, 200));
  } else {
    showToast('Si possono salvare solo indirizzi http e https', true);
  }
}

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
refresh().then(openSharedPage);
addEventListener('hashchange', openSharedPage);
api.canCreateShortcut().then(canCreate => { shortcutButton.hidden = !canCreate; }, () => {});
