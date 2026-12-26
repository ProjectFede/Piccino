export function element(tag, properties = {}, ...children) {
  const node = document.createElement(tag);
  for (const [name, value] of Object.entries(properties)) {
    if (name.startsWith('on')) {
      node.addEventListener(name.slice(2), value);
    } else if (value !== null && value !== undefined && value !== false) {
      node.setAttribute(name, value === true ? '' : value);
    }
  }
  node.append(...children.filter(child => child !== null));
  return node;
}

export function icon(name) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('class', 'icon');
  svg.setAttribute('aria-hidden', 'true');
  const use = document.createElementNS('http://www.w3.org/2000/svg', 'use');
  use.setAttribute('href', `#icon-${name}`);
  svg.append(use);
  return svg;
}

export function showError(container, message) {
  const box = container.querySelector('.error');
  box.hidden = !message;
  box.replaceChildren(...(message ? [icon('alert'), element('span', {}, message)] : []));
}

let toastTimer;

export function showToast(message, failed = false) {
  const toast = document.getElementById('toast');
  toast.classList.toggle('failed', failed);
  toast.replaceChildren(icon(failed ? 'alert' : 'check'), message);
  toast.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { toast.hidden = true; }, Math.max(3000, message.length * 80));
}
