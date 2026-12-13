import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import { games as gamesApi } from '../api.js';
import { useAuth } from '../auth.jsx';
import { fmtTime, parseDate, sameUser } from '../format.js';
import { Avatar } from './Avatar.jsx';
import { IconChat, IconClose, IconSend } from './Icons.jsx';

const POLL_OPEN_MS = 3000;
const POLL_CLOSED_MS = 12000;
const MAX_LENGTH = 500;

const readKey = (gameId, username) => `sportmatch.chat.${gameId}.${username.toLowerCase()}`;

function loadLastRead(key) {
  try {
    return Number(localStorage.getItem(key)) || 0;
  } catch {
    return 0;
  }
}

// mazas zaidimo pokalbis: plaukiojantis mygtukas apacioje desineje, paspaudus atsidaro langas.
// zinutes atsinaujina kas kelias sekundes (polling), atsiunciamos tik naujos
export default function GameChat({ gameId, onAccessLost }) {
  const { user } = useAuth();
  const key = readKey(gameId, user.username);
  const [open, setOpen] = useState(false);
  const [messages, setMessages] = useState([]);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState(null);
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);
  const [lastRead, setLastRead] = useState(() => loadLastRead(key));
  const lastId = useRef(0);
  const listRef = useRef(null);
  const inputRef = useRef(null);
  const stickToBottom = useRef(true);

  const addMessages = useCallback((incoming) => {
    if (!incoming?.length) return;
    setMessages((prev) => {
      const known = new Set(prev.map((m) => m.id));
      const fresh = incoming.filter((m) => !known.has(m.id));
      if (!fresh.length) return prev;
      return [...prev, ...fresh].sort((a, b) => a.id - b.id);
    });
    lastId.current = Math.max(lastId.current, ...incoming.map((m) => m.id));
  }, []);

  const poll = useCallback(async () => {
    try {
      addMessages(await gamesApi.messages(gameId, lastId.current));
      setError(null);
    } catch (err) {
      // 403: vartotojas iseme arba buvo ismestas, tada puslapis atnaujina zaidima ir pokalbis dingsta
      if (err.status === 403 || err.status === 404) onAccessLost?.();
      else if (!err.sessionExpired) setError('Nepavyko atnaujinti pokalbio.');
    } finally {
      setLoaded(true);
    }
  }, [gameId, addMessages, onAccessLost]);

  // kai langas atidarytas, tikrinama dazniau; kai kortele pasleptas - netikrinama
  useEffect(() => {
    poll();
    const t = setInterval(() => {
      if (!document.hidden) poll();
    }, open ? POLL_OPEN_MS : POLL_CLOSED_MS);
    return () => clearInterval(t);
  }, [poll, open]);

  // atidarius langa zinutes pazymimos perskaitytomis
  useEffect(() => {
    if (!open || !messages.length) return;
    const newest = messages[messages.length - 1].id;
    if (newest <= lastRead) return;
    setLastRead(newest);
    try {
      localStorage.setItem(key, String(newest));
    } catch {
      // be localStorage tik nesimato, kas perskaityta
    }
  }, [open, messages, lastRead, key]);

  // naujos zinutes nuslenka i apacia, nebent vartotojas skaito senesnes
  useLayoutEffect(() => {
    const el = listRef.current;
    if (open && el && stickToBottom.current) el.scrollTop = el.scrollHeight;
  }, [open, messages]);

  useEffect(() => {
    if (!open) return;
    stickToBottom.current = true;
    inputRef.current?.focus();
    const onKey = (e) => e.key === 'Escape' && setOpen(false);
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open]);

  function handleScroll() {
    const el = listRef.current;
    stickToBottom.current = el.scrollHeight - el.scrollTop - el.clientHeight < 40;
  }

  async function send(e) {
    e.preventDefault();
    const value = text.trim();
    if (!value || sending) return;
    setSending(true);
    try {
      const message = await gamesApi.sendMessage(gameId, value);
      stickToBottom.current = true;
      addMessages([message]);
      setText('');
      setError(null);
    } catch (err) {
      if (err.status === 403) onAccessLost?.();
      setError(err.message);
    } finally {
      setSending(false);
      inputRef.current?.focus();
    }
  }

  const unread = messages.filter((m) => m.id > lastRead && !sameUser(m.username, user.username)).length;

  return (
    <>
      {!open && (
        <button type="button" className="chat-fab" onClick={() => setOpen(true)} aria-label="Atidaryti žaidimo pokalbį">
          <IconChat />
          {unread > 0 && <span className="chat-badge">{unread > 99 ? '99+' : unread}</span>}
        </button>
      )}

      {open && (
        <section className="chat-panel" aria-label="Žaidimo pokalbis">
          <header className="chat-head">
            <div>
              <h2>Žaidimo pokalbis</h2>
              <p>Mato tik žaidimo dalyviai</p>
            </div>
            <button type="button" className="icon-btn" onClick={() => setOpen(false)} aria-label="Uždaryti pokalbį">
              <IconClose />
            </button>
          </header>

          <div className="chat-list" ref={listRef} onScroll={handleScroll} aria-live="polite">
            {!loaded ? (
              <div className="chat-empty">
                <span className="spinner" />
              </div>
            ) : messages.length === 0 ? (
              <div className="chat-empty">
                <p>Žinučių dar nėra.</p>
                <p className="small">Parašykite pirmą, pvz. „Kas atneš kamuolį?“</p>
              </div>
            ) : (
              messages.map((m, i) => {
                const mine = sameUser(m.username, user.username);
                const prev = messages[i - 1];
                const next = messages[i + 1];
                const startsGroup = !prev || !sameUser(prev.username, m.username);
                const endsGroup = !next || !sameUser(next.username, m.username);
                return (
                  <div key={m.id} className={`chat-msg${mine ? ' mine' : ''}${startsGroup ? ' first' : ''}`}>
                    {!mine && (
                      <span className="chat-avatar">{endsGroup && <Avatar username={m.username} />}</span>
                    )}
                    <div className="chat-bubble-wrap">
                      {!mine && startsGroup && <span className="chat-name">{m.username}</span>}
                      <div className="chat-bubble">{m.text}</div>
                      {endsGroup && <span className="chat-time">{fmtTime(parseDate(m.sentAt))}</span>}
                    </div>
                  </div>
                );
              })
            )}
          </div>

          {error && <div className="chat-error">{error}</div>}

          <form className="chat-form" onSubmit={send}>
            <input
              ref={inputRef}
              value={text}
              onChange={(e) => setText(e.target.value)}
              placeholder="Rašykite žinutę…"
              maxLength={MAX_LENGTH}
              aria-label="Žinutė"
              autoComplete="off"
            />
            <button type="submit" className="chat-send" disabled={!text.trim() || sending} aria-label="Siųsti">
              <IconSend />
            </button>
          </form>
        </section>
      )}
    </>
  );
}
