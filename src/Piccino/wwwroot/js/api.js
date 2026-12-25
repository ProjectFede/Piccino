async function send(path, method = 'GET', body = null) {
  let response;
  try {
    response = await fetch(`/api${path}`, {
      method,
      body: body && JSON.stringify(body),
      headers: body ? { 'Content-Type': 'application/json' } : {}
    });
  } catch {
    throw new Error('Piccino non risponde. Controlla che sia avviato.');
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    const messages = Object.values(problem.errors ?? {}).flat();
    throw new Error(messages.join(' ') || problem.detail || 'Qualcosa è andato storto. Riprova.');
  }

  return response;
}

const json = async (...request) => (await send(...request)).json();

export const getLinks = () => json('/links');
export const createLink = link => json('/links', 'POST', link);

export const getTags = () => json('/tags');

export const canCreateShortcut = () => json('/shortcut');
export const createShortcut = () => send('/shortcut', 'PUT');
