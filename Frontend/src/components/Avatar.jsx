import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { accounts, avatarUrl } from '../api.js';
import { initials } from '../format.js';

// visu vartotoju nuotrauku versijos: { "jonas": 1734100000000 }.
// raktai mazosiomis raidemis, nes vartotojo vardai nepriklauso nuo raidziu dydzio
const AvatarContext = createContext({ versions: {}, refresh: () => {} });

export function AvatarProvider({ children }) {
  const [versions, setVersions] = useState({});

  const refresh = useCallback(async () => {
    try {
      const list = await accounts.avatars();
      const next = {};
      for (const { username, version } of list ?? []) next[username.toLowerCase()] = version;
      setVersions(next);
    } catch {
      // be nuotrauku rodomos raides, tai klaidos vartotojui nerodom
    }
  }, []);

  useEffect(() => {
    refresh();
  }, [refresh]);

  return <AvatarContext.Provider value={{ versions, refresh }}>{children}</AvatarContext.Provider>;
}

export const useAvatars = () => useContext(AvatarContext);

// apvali nuotrauka, o jei jos nera (ar nepavyko uzkrauti) - vardo raides
export function Avatar({ username, size = 'sm', className = '' }) {
  const { versions } = useAvatars();
  const version = versions[(username ?? '').toLowerCase()];
  const [failed, setFailed] = useState(null);
  const showImage = version && failed !== version;
  const cls = ['avatar', `avatar-${size}`, className].filter(Boolean).join(' ');

  return (
    <span className={cls}>
      {showImage ? (
        <img src={avatarUrl(username, version)} alt="" onError={() => setFailed(version)} draggable={false} />
      ) : (
        initials(username)
      )}
    </span>
  );
}
