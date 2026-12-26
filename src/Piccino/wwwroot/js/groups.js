import { element, icon } from './dom.js';
import { linkCount } from './tags.js';

export function groupItems(groups, onChoose, onManage) {
  return [
    ...groups.map(group => ({
      label: `/${group.name} (${group.linkIds.length})`, icon: 'group', run: () => onChoose(group)
    })),
    { label: 'Manage groups', icon: 'edit', className: 'manage', run: onManage }
  ];
}

export function groupRow(group, links, { onSave, onDelete }) {
  const name = element('input', {
    class: 'box input',
    value: group.name,
    maxlength: 30,
    autocomplete: 'off',
    autocapitalize: 'none',
    spellcheck: 'false',
    'aria-label': `Name of group ${group.name}`,
    'data-key': `group-name-${group.id}`,
    onchange: () => onSave({ name: name.value, linkIds: group.linkIds })
  });

  return element('li', {},
    name,
    element('span', { class: 'muted' }, linkCount(group.linkIds.length)),
    element('button', {
      type: 'button',
      class: 'box button delete',
      title: 'Delete',
      'aria-label': `Delete group ${group.name}`,
      onclick: onDelete
    }, icon('delete')),
    element('div', { class: 'chips' }, ...links
      .filter(link => group.linkIds.includes(link.id))
      .map(link => element('button', {
        type: 'button',
        class: `tag ${link.tag?.color ?? ''}`,
        title: `Remove /${link.code} from the group`,
        'aria-label': `Remove /${link.code} from the group`,
        onclick: () => onSave({ name: group.name, linkIds: group.linkIds.filter(id => id !== link.id) })
      }, `/${link.code}`, icon('close')))));
}
