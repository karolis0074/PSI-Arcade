import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { games as gamesApi } from '../api.js';
import { useAuth } from '../auth.jsx';
import { effectiveStatus, isParticipant, parseDate, statusKey } from '../format.js';
import { useFields } from '../useFields.js';
import GameCard from '../components/GameCard.jsx';
import StatsStrip from '../components/StatsStrip.jsx';
import { Button, EmptyState, ErrorNote, Segmented, Spinner } from '../components/ui.jsx';
import { IconCalendar, IconPlus } from '../components/Icons.jsx';
import { navigate } from '../router.js';

const REFRESH_MS = 15000;

const OPTIONS = [
  { value: 'recommended', label: 'Rekomenduojami' },
  { value: 'mine', label: 'Mano' },
];

// ar zaidimas dar neprasidejo
const isUpcoming = (g, now) => parseDate(g.startTime) > now && statusKey(g.status) !== 'Completed';

// ar zaidimas dar nesibaige (buses arba vykstantis dabar)
const isActive = (g, now) => effectiveStatus(g, now) !== 'Completed';

// bando gauti vartotojo vieta; jei nesutinka ar nepavyksta - grazina null
function getLocation() {
  return new Promise((resolve) => {
    if (!navigator.geolocation) return resolve(null);
    navigator.geolocation.getCurrentPosition(
      (p) => resolve({ lat: p.coords.latitude, lng: p.coords.longitude }),
      () => resolve(null),
      { timeout: 10000, maximumAge: 300000 }
    );
  });
}

export default function GamesPage() {
  const { user } = useAuth();
  const { byId } = useFields();
  const [list, setList] = useState(null);
  const [recommended, setRecommended] = useState(null);
  const [error, setError] = useState(null);
  const [filter, setFilter] = useState('recommended');
  const location = useRef(undefined); // undefined - dar neklausta, null - vietos nera

  const loadGames = useCallback(async () => {
    try {
      const data = await gamesApi.getAll();
      setList(Array.isArray(data) ? data : []);
      setError(null);
    } catch (err) {
      setError(err);
    }
  }, []);

  const loadRecommended = useCallback(async () => {
    if (location.current === undefined) location.current = await getLocation();
    try {
      const data = await gamesApi.recommended(location.current ?? {});
      setRecommended(Array.isArray(data) ? data : []);
      setError(null);
    } catch (err) {
      setError(err);
    }
  }, []);

  const load = useCallback(() => Promise.all([loadGames(), loadRecommended()]), [loadGames, loadRecommended]);

  useEffect(() => {
    load();
    const t = setInterval(load, REFRESH_MS);
    return () => clearInterval(t);
  }, [load]);

  const upcomingCount = useMemo(() => {
    if (!list) return null;
    const now = Date.now();
    return list.filter((g) => isUpcoming(g, now)).length;
  }, [list]);

  const mine = useMemo(() => {
    if (!list) return null;
    const now = Date.now();
    return list
      // vykstantys zaidimai irgi rodomi, kad seimininkas galetu juos baigti
      .filter((g) => isActive(g, now) && isParticipant(g, user?.username))
      .sort((a, b) => parseDate(a.startTime) - parseDate(b.startTime));
  }, [list, user]);

  const isRecommended = filter === 'recommended';
  const games = isRecommended ? recommended?.map((r) => r.game) : mine;

  return (
    <div className="page">
      <div className="page-head">
        <div>
          <h1 className="large-title">Žaidimai</h1>
          <p className="subtitle">Raskite žaidimą netoliese arba sukurkite savo.</p>
        </div>
        <Button onClick={() => navigate('/fields')}>
          <IconPlus width={18} height={18} strokeWidth={2.2} /> Naujas žaidimas
        </Button>
      </div>

      <StatsStrip upcoming={upcomingCount} />

      <div className="toolbar">
        <Segmented options={OPTIONS} value={filter} onChange={setFilter} label="Filtras" />
        {games && <span className="muted small">{games.length} žaid.</span>}
      </div>

      <ErrorNote error={error} onRetry={load} />

      {!games && !error && <Spinner />}

      {games?.length === 0 && (
        <EmptyState
          icon={<IconCalendar width={40} height={40} strokeWidth={1.4} />}
          title={isRecommended ? 'Rekomendacijų nėra' : 'Jūs dar nedalyvaujate žaidimuose'}
          text={
            isRecommended
              ? 'Šiuo metu nėra būsimų žaidimų su laisvomis vietomis, kuriuose dar nedalyvaujate.'
              : 'Prisijunkite prie rekomenduojamo žaidimo arba sukurkite savo.'
          }
          action={
            <a href="#/fields" className="btn btn-primary">
              Sukurti žaidimą
            </a>
          }
        />
      )}

      {games?.length > 0 && (
        <div className="card-list">
          {games.map((g) => (
            <GameCard key={g.id} game={g} field={byId.get(g.footballFieldId)} />
          ))}
        </div>
      )}
    </div>
  );
}
