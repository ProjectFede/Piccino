import * as api from './api.js';
import { element, icon, showError, showToast } from './dom.js';
import { download, readBookmarks, toPng } from './files.js';
import { groupItems, groupRow } from './groups.js';
import { linkDetail, linkRow, mostUsed, quickLink, sparklineScale, summary } from './links.js';
import { colorPicker, linkCount, tagDot, tagItems, tagRow, unusedColor } from './tags.js';

const byId = id => document.getElementById(id);
const createForm = byId('create-form');
const editDialog = byId('edit-dialog');
const editForm = byId('edit-form');
const tagsDialog = byId('tags-dialog');
const tagForm = byId('tag-form');
const groupsDialog = byId('groups-dialog');
const groupForm = byId('group-form');
const importDialog = byId('import-dialog');
const importForm = byId('import-form');
const summaryDialog = byId('summary-dialog');
const deleteDialog = byId('delete-dialog');
const qrDialog = byId('qr-dialog');
const qrImage = byId('qr-image');
const menu = byId('menu');
const detail = byId('detail');

const statuses = [
  { value: 'all', label: 'All', matches: () => true },
  { value: 'active', label: 'Active', matches: link => link.isActive },
  { value: 'expired', label: 'Expired', matches: link => !link.isActive }
];

const lastExpiry = Number.MAX_SAFE_INTEGER;
const expiryOrder = link => {
  if (!link.isActive) {
    return lastExpiry;
  }
  return link.expiresAt ? Date.parse(link.expiresAt) : lastExpiry - 1;
};
const sorts = [
  { value: 'clicks', label: 'Most clicked', compare: (a, b) => b.clickCount - a.clickCount },
  { value: 'recent', label: 'Most recent', compare: (a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt) },
  { value: 'name', label: 'Name A-Z', compare: (a, b) => a.code.localeCompare(b.code, 'en') },
  { value: 'expiring', label: 'Expiring soon', compare: (a, b) => expiryOrder(a) - expiryOrder(b) }
];

let links = [];
let tags = [];
let groups = [];
let selectedId = null;
const checkedIds = new Set();
let status = statuses[0];
let tagId = null;
let search = '';
let sort = sorts.find(item => item.value === localStorage.getItem('sort')) ?? sorts[0];
let createTagId = null;
let editTagId = null;
let openLink = null;
let confirmAction = null;
let useNewTag = null;
let useNewGroup = null;
let bookmarks = [];
let canAddToDesktop = false;
let startup = { isSupported: false, isEnabled: false };
let menuButton = null;

function visibleLinks() {
  const text = search.trim().toLowerCase();
  return links
    .filter(link =>
      status.matches(link)
      && (tagId === null || link.tag?.id === tagId)
      && [link.code, link.title, link.targetUrl].some(value => value.toLowerCase().includes(text)))
    .sort((a, b) => (text ? searchRank(a, text) - searchRank(b, text) : 0) || sort.compare(a, b));
}

function searchRank(link, text) {
  const code = link.code.toLowerCase();
  if (code === text) {
    return 0;
  }
  return code.startsWith(text) ? 1 : 2;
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
  byId('sort').replaceChildren(icon('sort'), `Sort: ${sortName}`, icon('chevron'));
}

function renderBulk(visible) {
  for (const id of checkedIds) {
    if (!visible.some(link => link.id === id)) {
      checkedIds.delete(id);
    }
  }

  byId('bulk').hidden = checkedIds.size === 0;
  byId('bulk-count').textContent = `${checkedIds.size} selected`;
}

function renderTagPickers() {
  const known = id => (tags.some(tag => tag.id === id) ? id : null);
  createTagId = known(createTagId);
  editTagId = known(editTagId);

  for (const [button, id] of [[byId('create-tag'), createTagId], [byId('edit-tag'), editTagId]]) {
    const tag = tags.find(item => item.id === id);
    button.replaceChildren(
      tagDot(tag?.color ?? ''),
      element('span', { class: 'picker-label' }, tag?.name ?? 'None'),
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
      showToast(`Tag ${tag.name} deleted`);
    })
  })));
  byId('no-tags').hidden = tags.length > 0;
  byId('new-tag-color').replaceChildren(colorPicker('color', unusedColor(tags)));
}

function renderMostUsed() {
  const used = mostUsed(links, 8);
  byId('most-used').hidden = used.length === 0;
  byId('most-used').replaceChildren(element('strong', {}, 'Most used'), ...used.map(quickLink));
}

function renderGroups() {
  byId('group-list').replaceChildren(...groups.map(group => groupRow(group, links, {
    onSave: value => submit(groupsDialog, null, async () => {
      await api.updateGroup(group.id, value);
      await refresh();
    }),
    onDelete: () => submit(groupsDialog, null, async () => {
      await api.deleteGroup(group.id);
      await refresh();
      showToast(`Group /${group.name} deleted`);
    })
  })));
  byId('no-groups').hidden = groups.length > 0;
}

function render() {
  const focusedKey = document.activeElement?.dataset.key;
  const visible = visibleLinks();
  const selected = visible.find(link => link.id === selectedId)
    ?? visible[0]
    ?? links.find(link => link.id === selectedId)
    ?? [...links].sort(sort.compare)[0];
  const scale = sparklineScale(links);

  renderMostUsed();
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
    ? 'You don\'t have any links yet. Create the first one above.'
    : 'No links match your search.';

  const detailScroll = detail.querySelector('.detail-body')?.scrollTop ?? 0;
  detail.hidden = !selected;
  detail.replaceChildren(...(selected ? linkDetail(selected, {
    onCopy: () => copy(selected),
    onEdit: () => showEdit(selected),
    onQr: () => showQr(selected),
    onDelete: () => showDelete(selected),
    onToggleLimit: () => toggle(selected, 'clickLimit', 'Click limit removed'),
    onToggleExpiry: () => toggle(selected, 'expiresAt', 'Expiry date removed')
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
    [links, tags, groups] = await Promise.all([api.getLinks(), api.getTags(), api.getGroups()]);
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
  renderGroups();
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
    { label: 'Copy link', icon: 'copy', run: () => copy(link) },
    { label: 'Edit', icon: 'edit', run: () => showEdit(link) },
    { label: 'Show QR code', icon: 'qr', run: () => showQr(link) },
    { label: 'Add to group', icon: 'group', run: () => chooseGroup(menuButton, [link.id]) },
    { label: 'Delete', icon: 'delete', className: 'delete', run: () => showDelete(link) }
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
    showToast(`Link /${link.code} copied`);
  } catch {
    showToast('Your browser doesn\'t allow copying the link.', true);
  }
}

function localDateTime(value) {
  const date = new Date(value);
  return new Date(date - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function showEdit(link, focus = 'targetUrl') {
  openLink = link;
  byId('edit-title').textContent = `Edit /${link.code}`;
  byId('edit-submit').textContent = 'Save';
  openEditDialog(link, focus);
}

function showSave({ targetUrl = '', title = '', code = '' }) {
  openLink = null;
  byId('edit-title').textContent = code ? `Create /${code}` : 'Save to Piccino';
  byId('edit-submit').textContent = 'Create link';
  openEditDialog({ targetUrl, title, code }, code ? 'targetUrl' : 'code');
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

function showGroups(onCreated = null) {
  useNewGroup = onCreated;
  showError(groupsDialog, null);
  groupForm.reset();
  renderGroups();
  groupsDialog.showModal();
  groupForm.elements.name.focus();
}

async function addToGroup(group, ids) {
  await api.updateGroup(group.id, { name: group.name, linkIds: [...new Set([...group.linkIds, ...ids])] });
  checkedIds.clear();
  await refresh();
  showToast(`${linkCount(ids.length)} added to /${group.name}`);
}

function chooseGroup(button, ids) {
  showMenu(button, groupItems(groups,
    group => addToGroup(group, ids).catch(error => showToast(error.message, true)),
    () => showGroups(group => addToGroup(group, ids))));
}

async function openGroup(id) {
  try {
    const { opened, skipped } = await api.openGroup(id);
    await refresh();
    showToast(`${linkCount(opened)} opened${skipped ? `, ${skipped} skipped` : ''}`, opened === 0);
  } catch (error) {
    showToast(error.message, true);
  }
}

function showSummary() {
  const { totals, used, unused } = summary(links, link => {
    summaryDialog.close();
    resetFilters();
    select(link);
  });
  byId('summary-totals').replaceChildren(...totals);
  byId('summary-used').replaceChildren(...used);
  byId('summary-unused').replaceChildren(...unused);
  summaryDialog.showModal();
}

function showImport() {
  bookmarks = [];
  importForm.hidden = true;
  importDialog.querySelector('.steps').hidden = false;
  showError(importDialog, null);
  importDialog.showModal();
}

function renderImport() {
  const boxes = [...byId('import-list').querySelectorAll('input')];
  const chosen = boxes.filter(box => box.checked).length;
  byId('import-count').textContent = `${chosen} of ${boxes.length} selected`;
  byId('import-all').checked = chosen === boxes.length;
  byId('import-submit').textContent = `Import ${linkCount(chosen)}`;
  byId('import-submit').disabled = chosen === 0;
}

async function readFile(input) {
  const [file] = input.files;
  const text = file ? await file.text() : null;
  input.value = '';
  return text;
}

async function saveBackup() {
  try {
    const today = new Date();
    const date = new Date(today - today.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
    download(await api.getBackup(), `piccino-${date}.json`);
  } catch (error) {
    showToast(error.message, true);
  }
}

async function restoreBackup(text) {
  try {
    const { added, skipped } = await api.restoreBackup(JSON.parse(text));
    resetFilters();
    await refresh();
    showToast(`${linkCount(added)} restored${skipped ? `, ${skipped} already there` : ''}`);
  } catch (error) {
    const invalid = error instanceof SyntaxError || error.status === 400;
    showToast(invalid ? 'This file is not a Piccino backup.' : error.message, true);
  }
}

async function addToDesktop() {
  try {
    await api.createShortcut();
    canAddToDesktop = false;
    showToast('Piccino icon added to the desktop');
  } catch (error) {
    showToast(error.message, true);
  }
}

async function toggleStartup() {
  try {
    await api.startWithWindows(!startup.isEnabled);
    startup = await api.getStartup();
    showToast(startup.isEnabled
      ? 'On: when you turn on your PC, Piccino starts by itself and short names work right away'
      : 'Off: when you turn on your PC, open Piccino yourself to use short names');
  } catch (error) {
    showToast(error.message, true);
  }
}

async function showQr(link) {
  openLink = link;
  byId('qr-title').textContent = `QR code for /${link.code}`;
  qrImage.alt = `QR code for ${link.targetUrl}`;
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

function askToConfirm({ title, text, button, run }) {
  confirmAction = run;
  byId('delete-title').textContent = title;
  byId('delete-text').textContent = text;
  byId('delete-confirm').textContent = button;
  showError(deleteDialog, null);
  deleteDialog.showModal();
}

function showDelete(link) {
  askToConfirm({
    title: `Delete /${link.code}?`,
    text: 'The link and its clicks will be permanently deleted.',
    button: 'Delete',
    run: async () => {
      await api.deleteLink(link.id);
      deleteDialog.close();
      await refresh();
      showToast(`Link /${link.code} deleted`);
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
  const count = linkCount(ids.length);
  askToConfirm({
    title: `Delete ${count}?`,
    text: ids.length === 1
      ? 'The link and its clicks will be permanently deleted.'
      : 'The links and their clicks will be permanently deleted.',
    button: `Delete ${count}`,
    run: () => {
      deleteDialog.close();
      return runBulk(() => api.deleteLinks(ids), `${count} deleted`);
    }
  });
}

function changeCheckedTag(id) {
  const ids = [...checkedIds];
  return runBulk(() => api.changeTag(ids, id), `Tag changed on ${linkCount(ids.length)}`);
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
    showToast(`Link /${link.code} created`);
  });
});

editForm.addEventListener('submit', event => {
  event.preventDefault();
  submit(editForm, event.submitter, async () => {
    const fields = editForm.elements;
    if (fields.clickLimit.validity.badInput || fields.clickLimit.validity.stepMismatch) {
      throw new Error('The click limit must be a whole number.');
    }
    if (fields.expiresAt.validity.badInput) {
      throw new Error('Complete the expiry date and time.');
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
    showToast(`Link /${link.code} ${openLink ? 'saved' : 'created'}`);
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

groupForm.addEventListener('submit', event => {
  event.preventDefault();
  submit(groupsDialog, event.submitter, async () => {
    const { name } = groupForm.elements;
    const group = await api.createGroup({ name: name.value, linkIds: [] });
    groupForm.reset();
    await refresh();
    if (useNewGroup) {
      groupsDialog.close();
      await useNewGroup(group);
      return;
    }
    name.focus();
  });
});

importForm.addEventListener('submit', event => {
  event.preventDefault();
  submit(importDialog, event.submitter, async () => {
    const boxes = [...byId('import-list').querySelectorAll('input')];
    const { added, skipped } = await api.importLinks(bookmarks.filter((_, index) => boxes[index].checked));
    importDialog.close();
    resetFilters();
    await refresh();
    showToast(`${linkCount(added)} imported${skipped ? `, ${skipped} already there` : ''}`);
  });
});

importForm.addEventListener('change', event => {
  if (event.target === byId('import-all')) {
    byId('import-list').querySelectorAll('input').forEach(box => { box.checked = event.target.checked; });
  }
  renderImport();
});

byId('choose-bookmarks').addEventListener('click', () => byId('bookmarks-file').click());

byId('bookmarks-file').addEventListener('change', async event => {
  const text = await readFile(event.target);
  if (text === null) {
    return;
  }

  const saved = new Set(links.map(link => link.targetUrl));
  const found = readBookmarks(text);
  bookmarks = found.filter(bookmark => !saved.has(bookmark.targetUrl));
  importForm.hidden = bookmarks.length === 0;
  importDialog.querySelector('.steps').hidden = bookmarks.length > 0;
  showError(importDialog, bookmarks.length
    ? null
    : found.length ? 'You have already saved all these bookmarks.' : 'There are no bookmarks in this file.');
  byId('import-list').replaceChildren(...bookmarks.map(({ title, targetUrl }) => element('li', {},
    element('label', { class: 'choice' },
      element('input', { type: 'checkbox', class: 'check' }),
      element('span', {}, element('strong', {}, title || targetUrl), element('span', { class: 'muted' }, targetUrl))))));
  renderImport();
});

byId('backup-file').addEventListener('change', async event => {
  const text = await readFile(event.target);
  if (text !== null) {
    await restoreBackup(text);
  }
});

byId('qr-download').addEventListener('click', () => submit(qrDialog, null, async () =>
  download(await toPng(qrImage), `piccino-${openLink.code}.png`)));

byId('paste-url').addEventListener('click', async () => {
  const field = createForm.elements.targetUrl;
  try {
    field.value = (await navigator.clipboard.readText()).trim();
  } catch {
    showToast('Your browser doesn\'t allow pasting here. Press Ctrl + V.', true);
  }
  field.focus();
});

byId('open-groups').addEventListener('click', event =>
  showMenu(event.currentTarget, groupItems(groups, group => openGroup(group.id), () => showGroups())));

byId('open-tools').addEventListener('click', event => showMenu(event.currentTarget, [
  { label: 'Summary', icon: 'chart', run: showSummary },
  { label: 'Import bookmarks', icon: 'bookmark', run: showImport },
  { label: 'Save a backup', icon: 'download', run: saveBackup },
  { label: 'Restore a backup', icon: 'upload', run: () => byId('backup-file').click() },
  ...(canAddToDesktop ? [{ label: 'Add to desktop', icon: 'desktop', run: addToDesktop }] : []),
  ...(startup.isSupported
    ? [{ label: 'Start with Windows', icon: 'windows', checked: startup.isEnabled, run: toggleStartup }]
    : [])
]));

byId('delete-confirm').addEventListener('click', event => {
  submit(deleteDialog, event.currentTarget, confirmAction);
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

byId('bulk-group').addEventListener('click', event => chooseGroup(event.currentTarget, [...checkedIds]));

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
  selectedId = null;
  render();
});

document.addEventListener('keydown', event => {
  const { target, key } = event;
  const row = target.closest('.link-info');
  if (!row && target !== document.body && target !== byId('search')) {
    return;
  }

  const visible = visibleLinks();
  const step = { ArrowDown: 1, ArrowUp: -1 }[key];
  if (visible.length === 0 || (!step && key !== 'Enter') || document.querySelector('dialog[open], :popover-open')) {
    return;
  }

  event.preventDefault();
  const rows = [...document.querySelectorAll('.link')];
  const index = Math.max(0, rows.findIndex(item => (row ? item.contains(row) : item.classList.contains('selected'))));
  if (key === 'Enter') {
    if (!event.repeat) {
      rows[index].querySelector('.code').click();
    }
    return;
  }

  const next = visible[Math.min(visible.length - 1, Math.max(0, index + step))];
  selectedId = next.id;
  render();
  if (row) {
    restoreFocus(`select-${next.id}`);
  }
  document.querySelector('.link.selected').scrollIntoView({ block: 'nearest' });
});

const bookmarkDialog = byId('bookmark-dialog');
const saveBookmark = byId('save-bookmark');
saveBookmark.href = `javascript:void open('${location.origin}/%23url='+encodeURIComponent(location.href)+'&title='+encodeURIComponent(document.title),'_blank','noopener')`;
saveBookmark.addEventListener('click', event => {
  event.preventDefault();
  showError(bookmarkDialog, 'Clicking it here isn\'t enough: drag it onto the bookmarks bar.');
});
byId('show-bookmark').addEventListener('click', () => {
  showError(bookmarkDialog, null);
  bookmarkDialog.showModal();
});

function openSharedPage() {
  const page = new URLSearchParams(location.hash.slice(1));
  if (!page.has('url') && !page.has('new') && !page.has('group')) {
    return;
  }

  history.replaceState(null, '', location.pathname);
  document.querySelector('dialog[open]')?.close();
  if (page.has('group')) {
    openGroup(Number(page.get('group')));
    return;
  }
  if (page.has('new')) {
    showSave({ code: page.get('new').slice(0, 30) });
    return;
  }
  if (/^https?:\/\//i.test(page.get('url')) && URL.canParse(page.get('url'))) {
    showSave({ targetUrl: page.get('url'), title: (page.get('title') ?? '').trim().slice(0, 200) });
  } else {
    showToast('Only http and https addresses can be saved', true);
  }
}

byId('turn-off').addEventListener('click', () => askToConfirm({
  title: 'Turn off Piccino?',
  text: 'Short names will stop working until you open it again.',
  button: 'Turn off',
  run: async () => {
    await api.turnOff();
    byId('delete-title').textContent = 'Piccino is off';
    byId('delete-text').textContent = 'You can close this window.';
    deleteDialog.querySelector('.actions').hidden = true;
    window.close();
  }
}));

function renderTheme() {
  const dark = document.documentElement.dataset.theme === 'dark';
  const button = byId('theme-toggle');
  button.replaceChildren(icon(dark ? 'sun' : 'moon'));
  button.title = button.ariaLabel = dark ? 'Light theme' : 'Dark theme';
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
if (!matchMedia('(pointer: coarse)').matches) {
  byId('search').focus();
}
refresh().then(openSharedPage);
addEventListener('hashchange', openSharedPage);
api.canCreateShortcut().then(canCreate => { canAddToDesktop = canCreate; }, () => {});
api.getStartup().then(value => { startup = value; }, () => {});
