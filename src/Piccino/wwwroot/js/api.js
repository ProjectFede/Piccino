async function send(path, method = 'GET', body = null) {
  let response;
  try {
    response = await fetch(`/api${path}`, {
      method,
      body: body && JSON.stringify(body),
      headers: body ? { 'Content-Type': 'application/json' } : {}
    });
  } catch {
    throw new Error('Piccino is not responding. Check that it is running.');
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    const messages = Object.values(problem.errors ?? {}).flat();
    throw new Error(messages.join(' ') || problem.detail || 'Something went wrong. Try again.');
  }

  return response;
}

const json = async (...request) => (await send(...request)).json();

export const getLinks = () => json('/links');
export const createLink = link => json('/links', 'POST', link);
export const updateLink = (id, link) => json(`/links/${id}`, 'PUT', link);
export const deleteLink = id => send(`/links/${id}`, 'DELETE');
export const deleteLinks = ids => send('/links/delete', 'POST', { ids });
export const changeTag = (ids, tagId) => send('/links/tag', 'PUT', { ids, tagId });
export const getQrCode = async id => (await send(`/links/${id}/qr`)).blob();

export const getTags = () => json('/tags');
export const createTag = tag => json('/tags', 'POST', tag);
export const updateTag = (id, tag) => json(`/tags/${id}`, 'PUT', tag);
export const deleteTag = id => send(`/tags/${id}`, 'DELETE');

export const canCreateShortcut = () => json('/shortcut');
export const createShortcut = () => send('/shortcut', 'PUT');
