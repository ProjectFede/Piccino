import { element, icon } from './dom.js';

const colors = [
  { value: 'blue', label: 'Blue' },
  { value: 'green', label: 'Green' },
  { value: 'purple', label: 'Purple' },
  { value: 'orange', label: 'Orange' },
  { value: 'pink', label: 'Pink' }
];

export const linkCount = count => `${count} ${count === 1 ? 'link' : 'links'}`;

export function unusedColor(tags) {
  return (colors.find(color => !tags.some(tag => tag.color === color.value)) ?? colors[0]).value;
}

export function colorPicker(name, selected, onChange = () => {}) {
  return element('div', { class: 'swatches', role: 'radiogroup', 'aria-label': 'Color' },
    ...colors.map(({ value, label }) => element('label', { class: `swatch ${value}`, title: label },
      element('input', {
        type: 'radio',
        name,
        value,
        checked: value === selected,
        'aria-label': label,
        'data-key': `${name}-${value}`,
        onchange: () => onChange(value)
      }))));
}

export function tagDot(color) {
  return element('span', { class: `dot ${color}` });
}

export function tagItems(tags, chosenId, onChoose, onManage) {
  return [
    { label: 'None', dot: '', checked: chosenId === null, run: () => onChoose(null) },
    ...tags.map(tag => ({
      label: tag.name, dot: tag.color, checked: chosenId === tag.id, run: () => onChoose(tag.id)
    })),
    { label: 'Manage tags', icon: 'edit', className: 'manage', run: onManage }
  ];
}

export function tagRow(tag, { onSave, onDelete }) {
  const name = element('input', {
    class: 'box input',
    value: tag.name,
    maxlength: 30,
    autocomplete: 'off',
    'aria-label': `Name of tag ${tag.name}`,
    'data-key': `tag-name-${tag.id}`,
    onchange: () => onSave({ name: name.value, color: tag.color })
  });
  const remove = element('button', {
    type: 'button',
    class: 'box button delete',
    title: 'Delete',
    'aria-label': `Delete tag ${tag.name}`,
    onclick: () => {
      if (tag.linkCount === 0 || remove.classList.contains('danger')) {
        onDelete();
        return;
      }
      remove.classList.replace('delete', 'danger');
      remove.removeAttribute('aria-label');
      remove.replaceChildren('Confirm');
    }
  }, icon('delete'));

  return element('li', {},
    name,
    colorPicker(`tag-color-${tag.id}`, tag.color, color => onSave({ name: name.value, color })),
    element('span', { class: 'muted' }, linkCount(tag.linkCount)),
    remove);
}
