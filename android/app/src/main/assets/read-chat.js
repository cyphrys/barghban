(() => {
  // Read only. Returns nothing except messages about power cuts from the chat that is open.
  if (location.pathname.startsWith('/login')) return { state: 'login', uid: '', count: 0, texts: [] };
  const uid = location.pathname.startsWith('/chat') ? (new URLSearchParams(location.search).get('uid') || '') : '';
  const about = t => { const n = t.normalize('NFKC').replace(/[\u0640\u064B-\u065F\u200B-\u200F\u202A-\u202E\u2060-\u2069\uFEFF]/g, ''); return n.length < 20000 && /قطع|خاموش/.test(n) && /[0-9\u06F0-\u06F9\u0660-\u0669]/.test(n); };
  let items = [...document.querySelectorAll('[aria-label="message-item"]')];
  if (!items.length) items = [...document.querySelectorAll('[data-sentry-source-file="BaseBubble.tsx"]')];
  // Bale renamed its parts: take the smallest blocks that hold a whole notice, never the list of chats.
  if (!items.length && uid) { const all = [...document.querySelectorAll('div')].filter(e => !e.closest('[aria-label="dialog-item"]') && !e.querySelector('[aria-label="dialog-item"]') && /تاریخ/.test(e.innerText || '') && /ساعت/.test(e.innerText || '') && about(e.innerText)); items = all.filter(e => !all.some(x => x !== e && e.contains(x))); }
  if (!navigator.onLine) items = []; // saved messages without a connection prove nothing
  const top = new Map(items.map(e => [e, e.getBoundingClientRect().top])); items.sort((a, b) => top.get(a) - top.get(b));
  const texts = items.slice(-80).map(e => {
    const parts = [...e.querySelectorAll('[data-sentry-source-file="Text.tsx"]')]; const t = parts.map(p => p.innerText).join('\n');
    return (about(t) ? t : e.innerText) || '';
  }).filter(about).slice(-30);
  return { state: items.length ? 'chat' : 'loading', uid: /^\d{1,20}$/.test(uid) ? uid : '', count: items.length, texts };
})()
