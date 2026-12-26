export function download(blob, name) {
  const link = document.createElement('a');
  link.href = URL.createObjectURL(blob);
  link.download = name;
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}

export async function toPng(image, size = 1024) {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = size;
  const context = canvas.getContext('2d');
  context.imageSmoothingEnabled = false;
  context.fillStyle = '#ffffff';
  context.fillRect(0, 0, size, size);
  context.drawImage(image, 0, 0, size, size);
  return new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
}

export function readBookmarks(html) {
  const page = new DOMParser().parseFromString(html, 'text/html');
  const bookmarks = new Map();
  for (const link of page.querySelectorAll('a[href]')) {
    const url = link.getAttribute('href').trim();
    if (/^https?:\/\//i.test(url) && URL.canParse(url) && url.length <= 2048 && !bookmarks.has(url)) {
      bookmarks.set(url, { targetUrl: url, title: link.textContent.trim().slice(0, 200) });
    }
  }
  return [...bookmarks.values()];
}
