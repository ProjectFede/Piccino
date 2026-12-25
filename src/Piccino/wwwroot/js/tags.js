import { element } from './dom.js';

export function tagDot(color) {
  return element('span', { class: `dot ${color}` });
}

export function tagItems(tags, chosenId, onChoose) {
  return [
    { label: 'Nessuno', dot: '', checked: chosenId === null, run: () => onChoose(null) },
    ...tags.map(tag => ({
      label: tag.name, dot: tag.color, checked: chosenId === tag.id, run: () => onChoose(tag.id)
    }))
  ];
}
