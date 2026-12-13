import { useCallback, useEffect, useState } from 'react';
import { games as gamesApi } from '../api.js';
import { useAuth } from '../auth.jsx';
import {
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

  const load = useCallback(async () => {
    try {
      setGame(await gamesApi.get(id));
      setError(null);
    } catch (err) {
      setError(err);
    }
  }, [id]);

  useEffect(() => {
    load();
  }, [load]);

  // kad matytusi naujai prisijungusiu zaideju nuotraukos
  useEffect(() => {
    refreshAvatars();
  }, [refreshAvatars]);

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
  const started = start <= new Date();
  const full = players.length >= game.maxPlayers;
  const map = mapUrl(field);

  return (
    <div className="page page-narrow">
      {back}

      <div className="detail-hero">
        <StatusPill status={game.status} />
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
            <Button variant="secondary" size="lg" block disabled>
              Šeimininkas negali išeiti iš žaidimo
            </Button>
          ) : joined ? (
            <Button variant="secondary" size="lg" block loading={membershipBusy} onClick={() => handleMembership('leave')}>
              Išeiti iš žaidimo
            </Button>
          ) : (
            <Button size="lg" block loading={membershipBusy} disabled={full} onClick={() => handleMembership('join')}>
              {full ? 'Vietų nebėra' : 'Prisijungti prie žaidimo'}
            </Button>
          )}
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
