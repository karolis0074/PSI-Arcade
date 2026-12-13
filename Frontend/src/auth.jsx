import { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react';
import { accounts, isTokenExpired, setSessionExpiredHandler, stats, setToken, usernameFromToken } from './api.js';
import { useToast } from './components/Toast.jsx';
import { navigate } from './router.js';

const AuthContext = createContext(null);
const KEY = 'sportmatch.user';
const OLD_KEYS = ['sportsmatch.user', 'pavadinimas.user'];
const HEARTBEAT_MS = 60000;

function load() {                         //atkuria useri po refresho
  try {
    const stored = JSON.parse([KEY, ...OLD_KEYS].map((k) => localStorage.getItem(k)).find(Boolean) ?? 'null');
    if (!stored?.token || isTokenExpired(stored.token)) return null;
    const username = usernameFromToken(stored.token) ?? stored.username;
    if (!username) return null;
    setToken(stored.token);
    return { username, token: stored.token };
  } catch {
    return null;
  }
}

function persist(user) {                 // iraso i localStoraga
  try {
    OLD_KEYS.forEach((k) => localStorage.removeItem(k));
    if (user) localStorage.setItem(KEY, JSON.stringify(user));
    else localStorage.removeItem(KEY);
  } catch {
  }
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(load);
  const toast = useToast();
  const userRef = useRef(user);

  const save = useCallback((u) => {            //vienintelis budas issaugoti
    userRef.current = u;
    setToken(u?.token ?? null);
    setUser(u);
    persist(u);
  }, []);

  useEffect(() => {
    setSessionExpiredHandler(() => {         //pasibaigusios sesijos valdymas
      if (!userRef.current) return;
      save(null);
      toast('Sesija baigėsi. Prisijunkite iš naujo.', 'error');
      const current = window.location.hash.replace(/^#/, '') || '/games';
      navigate(`/login?next=${encodeURIComponent(current)}`);
    });
  }, [save, toast]);

  // kol vartotojas prisijunges, periodiskai pranesa backend, kad jis aktyvus
  // (kitaip "Prisijunge dabar" ji pamirstu, jei ilgiau neatlieka jokiu veiksmu)
  useEffect(() => {
    if (!user) return;
    const t = setInterval(() => stats.activeUsers().catch(() => {}), HEARTBEAT_MS);
    return () => clearInterval(t);
  }, [user]);

  const login = useCallback(
    async (username, password) => {
      const res = await accounts.login({ username, password });
      const token = res?.token ?? res?.Token;
      if (!token) throw new Error('Įvyko klaida.');
      save({ username: usernameFromToken(token) ?? username, token });
    },
    [save]
  );

  const register = useCallback(
    async (username, password) => {
      await accounts.register({ username, password });
      await login(username, password);
    },
    [login]
  );

  const logout = useCallback(() => {
    accounts.logout().catch(() => {});
    save(null);
    navigate('/games');
  }, [save]);

  return (
    <AuthContext.Provider value={{ user, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export const useAuth = () => useContext(AuthContext);
