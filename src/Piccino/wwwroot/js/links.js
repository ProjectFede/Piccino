import { element, icon } from './dom.js';

const chartDays = 30;
const newLinkDays = 7;
const sparklineDays = 12;
const dayFormat = new Intl.DateTimeFormat('it', { day: 'numeric', month: 'long' });
const shortDayFormat = new Intl.DateTimeFormat('it', { day: 'numeric', month: 'short' });
const longDayFormat = new Intl.DateTimeFormat('it', { weekday: 'long', day: 'numeric', month: 'long' });
const weekdayFormat = new Intl.DateTimeFormat('it', { weekday: 'short' });
const dateTimeFormat = new Intl.DateTimeFormat('it', {
  day: 'numeric', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit'
});

const shortUrl = url => url.replace(/^https?:\/\/(www\.)?/i, '').replace(/\/$/, '');
const clicks = count => `${count.toLocaleString('it')} clic`;
const sum = days => days.reduce((total, day) => total + day.count, 0);
const isPastExpiry = link => link.expiresAt !== null && new Date(link.expiresAt) <= new Date();

function dateKey(date) {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

function lastDays(link, length) {
  const counts = new Map(link.dailyClicks.map(day => [day.date, day.count]));
  const today = new Date();
  return Array.from({ length }, (_, index) => {
    const date = new Date(today.getFullYear(), today.getMonth(), today.getDate() - length + 1 + index);
    return { date, count: counts.get(dateKey(date)) ?? 0 };
  });
}

function names(link) {
  const url = shortUrl(link.targetUrl);
  const domain = new URL(link.targetUrl).hostname.replace(/^www\./, '');
  return link.title.toLowerCase().replace(/^www\./, '') === domain
    ? { title: url, url: null }
    : { title: link.title, url };
}

export function sparklineScale(links) {
  return Math.max(1, ...links.flatMap(link => lastDays(link, sparklineDays).map(day => day.count)));
}

function sparkline(link, scale) {
  const days = lastDays(link, sparklineDays);
  return element('div', {
    class: 'sparkline',
    role: 'img',
    'aria-label': `${clicks(sum(days))} negli ultimi ${days.length} giorni`
  }, ...days.map(day => {
    const bar = element('span');
    bar.style.height = `${(day.count / scale) * 100}%`;
    return bar;
  }));
}

function chart(link) {
  const age = (Date.now() - new Date(link.createdAt)) / 86400000;
  const isNew = age < newLinkDays;
  const days = lastDays(link, isNew ? newLinkDays : chartDays);
  const total = sum(days);
  const highest = Math.max(1, ...days.map(day => day.count));
  const peak = days.findLastIndex(day => day.count === highest);
  const today = days.length - 1;

  const label = element('span');
  const value = element('span');
  const show = (text, count) => {
    label.textContent = text;
    value.textContent = clicks(count);
  };
  const showTotal = () => show(`Ultimi ${days.length} giorni`, total);
  showTotal();

  const columns = days.map((day, index) => {
    const name = index === today ? 'oggi' : isNew ? weekdayFormat.format(day.date) : shortDayFormat.format(day.date);
    const hasName = isNew || index === today || (index % 10 === 0);
    const hasCount = day.count > 0 && (isNew || index === peak);
    const bar = element('span', { class: 'bar' });
    bar.style.height = `${(day.count / highest) * 100}%`;
    return element('div', {
      class: day.count ? 'day' : 'day zero',
      onpointerenter: () => show(index === today ? 'Oggi' : longDayFormat.format(day.date), day.count)
    },
      element('div', { class: 'plot' }, hasCount ? element('span', { class: 'count' }, String(day.count)) : null, bar),
      element('span', { class: 'day-name' }, hasName ? name : ''));
  });

  return element('div', {},
    element('div', { class: 'chart-head' }, label, value),
    total === 0
      ? element('p', { class: 'chart-empty muted' }, 'Ancora nessun clic in questo periodo')
      : element('div', {
        class: `chart${isNew ? ' week' : ''}`,
        role: 'img',
        'aria-label': `${clicks(total)} negli ultimi ${days.length} giorni. ${days
          .filter(day => day.count)
          .map(day => `${dayFormat.format(day.date)}: ${day.count}`)
          .join(', ')}`,
        onpointerleave: showTotal
      }, ...columns));
}

function codeLink(link, selected) {
  const color = link.tag?.color ?? (selected ? 'accent' : '');
  return element('a', {
    class: `code ${color}`,
    href: `/${link.code}`,
    target: '_blank',
    rel: 'noreferrer',
    title: `Apri /${link.code}`,
    'data-key': `code-${link.id}`
  }, `/${link.code}`);
}

function tagPill(link) {
  return link.tag && element('span', { class: `tag ${link.tag.color}` }, link.tag.name);
}

export function linkRow(link, { selected, checked, scale, onSelect, onCheck, onMenu }) {
  const { title, url } = names(link);
  const reason = isPastExpiry(link)
    ? `scadenza ${dayFormat.format(new Date(link.expiresAt))}`
    : `${link.clickCount} clic su ${link.clickLimit}`;

  return element('li', { class: `box link${selected ? ' selected' : ''}${link.isActive ? '' : ' expired'}` },
    element('input', {
      type: 'checkbox',
      class: 'check',
      checked,
      'aria-label': `Seleziona /${link.code}`,
      'data-key': `check-${link.id}`,
      onchange: event => onCheck(event.currentTarget.checked)
    }),
    element('div', { class: 'link-code' }, codeLink(link, selected)),
    element('button', {
      type: 'button',
      class: 'link-info',
      'aria-pressed': String(selected),
      'data-key': `select-${link.id}`,
      onclick: onSelect
    },
      element('span', { class: 'title-line' },
        element('span', { class: 'title' }, title),
        link.isActive ? null : element('span', { class: 'status' }, isPastExpiry(link) ? 'Scaduto' : 'Esaurito')),
      link.isActive && !url
        ? null
        : element('span', { class: 'url' }, link.isActive ? url : `Non si apre più: ${reason}`)),
    element('div', { class: 'link-tag' }, tagPill(link)),
    ...(link.clickCount
      ? [sparkline(link, scale), element('span', { class: 'clicks' }, clicks(link.clickCount))]
      : [element('span', { class: 'never' }, 'Mai aperto')]),
    element('button', {
      type: 'button',
      class: 'more',
      'aria-label': `Azioni per /${link.code}`,
      'aria-haspopup': 'menu',
      'aria-expanded': 'false',
      'data-key': `menu-${link.id}`,
      onclick: event => onMenu(event.currentTarget)
    }, icon('more')));
}

function setting(label, description, active, onToggle, key) {
  return element('div', { class: 'setting' },
    element('div', {}, element('span', {}, label), element('span', { class: 'muted' }, description)),
    element('button', {
      type: 'button',
      class: 'switch',
      role: 'switch',
      'aria-checked': String(active),
      'aria-label': label,
      'data-key': key,
      onclick: onToggle
    }));
}

export function linkDetail(link, { onCopy, onEdit, onQr, onDelete, onToggleLimit, onToggleExpiry }) {
  const { title, url } = names(link);
  const hasLimit = link.clickLimit !== null;
  const hasExpiry = link.expiresAt !== null;
  const expiry = hasExpiry && dateTimeFormat.format(new Date(link.expiresAt));

  let progress = null;
  if (hasLimit) {
    const bar = element('span');
    bar.style.width = `${Math.min(100, (link.clickCount / link.clickLimit) * 100)}%`;
    progress = element('div', { class: 'progress', 'aria-hidden': 'true' }, bar);
  }

  const body = [
    element('div', { class: 'detail-top' }, codeLink(link, true), tagPill(link)),
    link.isActive ? null : element('p', { class: 'notice' }, icon('alert'), element('span', {},
      isPastExpiry(link)
        ? 'Scaduto: togli la scadenza per riattivarlo'
        : 'Esaurito: togli il limite per riattivarlo')),
    element('div', {},
      element('h2', { class: url ? null : 'url' }, title),
      url ? element('p', { class: 'muted url' }, url) : null),
    chart(link),
    element('div', {},
      setting('Limite di clic',
        hasLimit ? `${link.clickCount} su ${link.clickLimit} usati` : 'Nessun limite',
        hasLimit, onToggleLimit, 'toggle-limit'),
      progress),
    setting('Scadenza',
      hasExpiry ? expiry : 'Non scade',
      hasExpiry, onToggleExpiry, 'toggle-expiry')
  ].filter(Boolean);

  return [
    element('div', { class: 'detail-body' }, ...body),
    element('div', { class: 'detail-actions' },
      element('button', { type: 'button', class: 'box button accent', 'data-key': 'copy', onclick: onCopy }, icon('copy'), 'Copia'),
      element('button', { type: 'button', class: 'box button', 'data-key': 'edit', onclick: onEdit }, icon('edit'), 'Modifica'),
      element('button', {
        type: 'button', class: 'box button', 'aria-label': 'Mostra QR', title: 'Mostra QR', 'data-key': 'qr', onclick: onQr
      }, icon('qr')),
      element('button', {
        type: 'button', class: 'box button delete', 'aria-label': 'Elimina', title: 'Elimina', 'data-key': 'delete', onclick: onDelete
      }, icon('delete')))
  ];
}
