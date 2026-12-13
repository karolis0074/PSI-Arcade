import { useAuth } from '../auth.jsx';
import { initials } from '../format.js';
import { IconCalendar, IconPerson, IconPin } from './Icons.jsx';

const TABS = [
  { key: 'games', href: '#/games', label: 'Žaidimai', icon: IconCalendar },
  { key: 'fields', href: '#/fields', label: 'Aikštelės', icon: IconPin },
  { key: 'profile', href: '#/profile', label: 'Profilis', icon: IconPerson },
];

export default function Layout({ active, minimal, children }) {
  const { user } = useAuth();

  return (
    <div className="app">
      <header className="header">
        <div className="header-inner">
          <a href="#/games" className="brand">
            <img src="/favicon.svg" className="brand-mark" alt="" aria-hidden />
            SportMatch
          </a>
          {!minimal && (
            <nav className="nav">
              {TABS.filter((t) => t.key !== 'profile').map((t) => (
                <a key={t.key} href={t.href} className={active === t.key ? 'active' : ''}>
                  {t.label}
                </a>
              ))}
            </nav>
          )}
          {!minimal && (
            <div className="header-end">
              {user ? (
                <a href="#/profile" className={`account-chip${active === 'profile' ? ' active' : ''}`}>
                  <span className="avatar avatar-sm">{initials(user.username)}</span>
                  <span className="account-name">{user.username}</span>
                </a>
              ) : (
                <a href="#/login" className="btn btn-primary btn-sm">
                  Prisijungti
                </a>
              )}
            </div>
          )}
        </div>
      </header>

      <main className="main">{children}</main>

      {!minimal && (
        <nav className="tabbar" aria-label="Pagrindinė navigacija">
          {TABS.map(({ key, href, label, icon: Icon }) => (
            <a key={key} href={href} className={active === key ? 'active' : ''}>
              <Icon />
              <span>{label}</span>
            </a>
          ))}
        </nav>
      )}
    </div>
  );
}
