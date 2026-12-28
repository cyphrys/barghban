(() => {
  // Read only. Returns nothing except outage notices from the chat that is open.
  if (location.pathname.startsWith('/login')) return { state: 'login', uid: '', texts: [] };
  const uid = location.pathname.startsWith('/chat') ? (new URLSearchParams(location.search).get('uid') || '') : '';
  let items = [...document.querySelectorAll('[aria-label="message-item"]')];
  if (!items.length) items = [...document.querySelectorAll('[data-sentry-source-file="BaseBubble.tsx"]')];
  if (!navigator.onLine) items = []; // saved messages without a connection prove nothing
  const top = new Map(items.map(e => [e, e.getBoundingClientRect().top])); items.sort((a, b) => top.get(a) - top.get(b));
  const texts = items.slice(-80).map(e => {
    const parts = [...e.querySelectorAll('[data-sentry-source-file="Text.tsx"]')];
    return (parts.length ? parts.map(p => p.innerText).join('\n') : e.innerText) || '';
  }).filter(t => t.length < 20000 && /مشترک/.test(t) && /قطع\s*برق/.test(t)).slice(-30);
  return { state: items.length ? 'chat' : 'loading', uid: /^\d{1,20}$/.test(uid) ? uid : '', texts };
})()
