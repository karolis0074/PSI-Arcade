import { useCallback, useEffect, useState } from 'react';
import { games as gamesApi } from '../api.js';
import { useAuth } from '../auth.jsx';
import {
  AUTO_COMPLETE_HOURS,
  effectiveStatus,
  fieldTypeLabel,
  fmtLong,
  fmtTime,
  gameTypeLabel,
  isCoordinates,
  mapUrl,
  parseDate,
  sameUser,
  surfaceLabel,
} from '../format.js';
import { useFields } from '../useFields.js';
import { Avatar, useAvatars } from '../components/Avatar.jsx';
import GameChat from '../components/GameChat.jsx';
import { Button, Capacity, EmptyState, ErrorNote, Group, Row, Spinner, StatusPill } from '../components/ui.jsx';
import { IconChevronLeft, IconClock } from '../components/Icons.jsx';
import { useToast } from '../components/Toast.jsx';
import { navigate } from '../router.js';

const REFRESH_MS = 20000;

export default function GameDetailPage({ id }) {
  const { user } = useAuth();
  const { byId } = useFields();
  const toast = useToast();
  const { refresh: refreshAvatars } = useAvatars();
  const [game, setGame] = useState(null);
  const [error, setError] = useState(null);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [membershipBusy, setMembershipBusy] = useState(false);
  const [kickTarget, setKickTarget] = useState(null);
  const [kicking, setKicking] = useState(false);
  const [lifecycleBusy, setLifecycleBusy] = useState(false);
  const [confirmEnd, setConfirmEnd] = useState(false);

  const load = useCallback(async () => {
    try {
      setGame(await gamesApi.get(id));
      setError(null);
    } catch (err) {
      setError(err);
    }
  }, [id]);

  // statusas keiciasi ir be vartotojo veiksmu (prasideda, baigiasi, kas nors prisijungia)
  useEffect(() => {
    load();
    const t = setInterval(() => !document.hidden && load(), REFRESH_MS);
    return () => clearInterval(t);
  }, [load]);

  // kad matytusi naujai prisijungusiu zaideju nuotraukos
  useEffect(() => {
    refreshAvatars();
  }, [refreshAvatars]);

  // seimininko veiksmai: patvirtinti (uzdaryti naujiems zaidejams) arba baigti vykstanti zaidima
  async function handleLifecycle(action) {
    setLifecycleBusy(true);
    try {
      const updated = await gamesApi[action](id);
      if (updated) setGame(updated);
      else await load();
      toast(action === 'confirm' ? 'Žaidimas patvirtintas' : 'Žaidimas baigtas', 'success');
    } catch (err) {
      toast(err.message, 'error');
      load();
    } finally {
      setLifecycleBusy(false);
      setConfirmEnd(false);
    }
  }

  async function handleDelete() {
    setDeleting(true);
    try {
      await gamesApi.remove(id);
      toast('Žaidimas ištrintas');
      navigate('/games');
    } catch (err) {
      toast(err.message, 'error');
      setDeleting(false);
    }
  }

  async function handleMembership(action) {
    if (!user) {
      navigate(`/login?next=/games/${id}`);
      return;
    }
    setMembershipBusy(true);
    try {
      const updated = await gamesApi[action](id);
      if (updated) setGame(updated);
      else await load();
      toast(action === 'join' ? 'Prisijungėte prie žaidimo' : 'Išėjote iš žaidimo', 'success');
    } catch (err) {
      toast(err.message, 'error');
      load();
    } finally {
      setMembershipBusy(false);
    }
  }

  async function handleKick(username) {
    setKicking(true);
    try {
      const updated = await gamesApi.kick(id, username);
      if (updated) setGame(updated);
      else await load();
      toast('Žaidėjas išmestas iš žaidimo', 'success');
    } catch (err) {
      toast(err.message, 'error');
      load();
    } finally {
      setKicking(false);
      setKickTarget(null);
    }
  }

  const back = (
    <a href="#/games" className="back-link">
      <IconChevronLeft /> Žaidimai
    </a>
  );

  if (error?.status === 404)
    return (
      <div className="page">
        {back}
        <EmptyState title="Žaidimas nerastas" text="Galbūt jis buvo ištrintas." />
      </div>
    );

  if (!game)
    return (
      <div className="page">
        {back}
        <ErrorNote error={error} onRetry={load} />
        {!error && <Spinner />}
      </div>
    );

  const field = byId.get(game.footballFieldId) ?? game.footballField ?? null;
  const start = parseDate(game.startTime);
  const players = game.joinedUsernames ?? [];
  const host = game.createdByUsername || null;
  const isHost = Boolean(user && host && sameUser(host, user.username));
  const joined = Boolean(user && players.some((u) => sameUser(u, user.username)));
  const status = effectiveStatus(game);
  const started = status === 'InProgress' || status === 'Completed';
  const confirmed = status === 'Confirmed';
  const full = players.length >= game.maxPlayers;
  const map = mapUrl(field);

  return (
    <div className="page page-narrow">
      {back}

      <div className="detail-hero">
        <StatusPill status={status} />
        <h1 className="large-title">{field?.name ?? `Aikštelė #${game.footballFieldId}`}</h1>
        <p className="subtitle detail-when">
          <IconClock /> {fmtLong(start)}, {fmtTime(start)}
        </p>
      </div>

      <div className="panel">
        <Capacity joined={players.length} max={game.maxPlayers} />
      </div>

      {!started && (
        <div className="membership">
          {isHost ? (
            confirmed ? (
              <p className="membership-note">
                Žaidimas patvirtintas – nauji žaidėjai prisijungti nebegali. Jei kas nors išeis, jis vėl atsidarys.
              </p>
            ) : (
              <>
                <Button size="lg" block loading={lifecycleBusy} onClick={() => handleLifecycle('confirm')}>
                  Patvirtinti žaidimą
                </Button>
                <p className="membership-note">Patvirtinus žaidimas uždaromas naujiems žaidėjams.</p>
              </>
            )
          ) : joined ? (
            <Button variant="secondary" size="lg" block loading={membershipBusy} onClick={() => handleMembership('leave')}>
              Išeiti iš žaidimo
            </Button>
          ) : (
            <Button
              size="lg"
              block
              loading={membershipBusy}
              disabled={full || confirmed}
              onClick={() => handleMembership('join')}
            >
              {confirmed ? 'Žaidimas patvirtintas' : full ? 'Vietų nebėra' : 'Prisijungti prie žaidimo'}
            </Button>
          )}
        </div>
      )}

      {status === 'InProgress' && (
        <div className="membership">
          {isHost ? (
            confirmEnd ? (
              <div className="confirm">
                <p>Baigti žaidimą? Jis bus pažymėtas kaip baigtas, o aikštelė atsilaisvins kitiems.</p>
                <div className="confirm-actions">
                  <Button variant="secondary" onClick={() => setConfirmEnd(false)}>
                    Atšaukti
                  </Button>
                  <Button loading={lifecycleBusy} onClick={() => handleLifecycle('end')}>
                    Baigti
                  </Button>
                </div>
              </div>
            ) : (
              <>
                <Button size="lg" block onClick={() => setConfirmEnd(true)}>
                  Baigti žaidimą
                </Button>
                <p className="membership-note">
                  Jei nebaigsite, žaidimas baigsis automatiškai {AUTO_COMPLETE_HOURS} val. po pradžios.
                </p>
              </>
            )
          ) : (
            <p className="membership-note">Žaidimas vyksta dabar.</p>
          )}
        </div>
      )}

      {status === 'Completed' && (
        <div className="membership">
          <p className="membership-note">Žaidimas baigtas.</p>
        </div>
      )}

      <Group title="Informacija">
        <Row label="Organizatorius" value={host ?? '—'} />
        <Row label="Data" value={fmtLong(start)} />
        <Row label="Pradžia" value={fmtTime(start)} />
        <Row label="Maks. žaidėjų" value={game.maxPlayers} />
      </Group>

      <Group title="Aikštelė">
        {field ? (
          <>
            <Row label="Sporto šaka" value={gameTypeLabel(field.gameType)} />
            <Row label="Dydis" value={fieldTypeLabel(field.fieldType)} />
            {field.surface && <Row label="Danga" value={surfaceLabel(field.surface)} />}
            <Row label="Miestas" value={field.city} />
            {!isCoordinates(field.address) && <Row label="Adresas" value={field.address} />}
            {map && <Row label="Rodyti žemėlapyje" href={map} accent />}
          </>
        ) : (
          <Row label="Aikštelės ID" value={game.footballFieldId} />
        )}
      </Group>

      <Group title={`Dalyviai · ${players.length}`}>
        {players.length === 0 ? (
          <div className="row">
            <span className="muted">Dar niekas neprisijungė.</span>
          </div>
        ) : (
          players.map((u) => (
            <div className="row" key={u}>
              <Avatar username={u} />
              <span className="row-label">{u}</span>
              {sameUser(u, host) && <span className="row-value">Šeimininkas</span>}
              {user && sameUser(u, user.username) && !sameUser(u, host) && <span className="row-value">Jūs</span>}
              {isHost && !started && !sameUser(u, host) &&
                (kickTarget === u ? (
                  <span className="row-actions">
                    <button type="button" className="link" onClick={() => setKickTarget(null)}>
                      Atšaukti
                    </button>
                    <button type="button" className="link link-danger" disabled={kicking} onClick={() => handleKick(u)}>
                      Patvirtinti
                    </button>
                  </span>
                ) : (
                  <button type="button" className="link link-danger" onClick={() => setKickTarget(u)}>
                    Išmesti
                  </button>
                ))}
            </div>
          ))
        )}
      </Group>

      {isHost && (
        <div className="danger-zone">
          {confirmDelete ? (
            <div className="confirm">
              <p>Ištrinti šį žaidimą? Šio veiksmo atšaukti negalima.</p>
              <div className="confirm-actions">
                <Button variant="secondary" onClick={() => setConfirmDelete(false)}>
                  Atšaukti
                </Button>
                <Button variant="danger" loading={deleting} onClick={handleDelete}>
                  Ištrinti
                </Button>
              </div>
            </div>
          ) : (
            <Button variant="plain-danger" block onClick={() => setConfirmDelete(true)}>
              Ištrinti žaidimą
            </Button>
          )}
        </div>
      )}

      {/* pokalbi mato tik zaidimo dalyviai (backend tai irgi tikrina) */}
      {joined && <GameChat key={game.id} gameId={game.id} onAccessLost={load} />}
    </div>
  );
}
