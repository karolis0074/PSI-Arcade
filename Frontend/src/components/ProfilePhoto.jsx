import { useEffect, useRef, useState } from 'react';
import { accounts } from '../api.js';
import { canUseCameraStream, cameraErrorMessage, fileToSquareJpeg, isTouchDevice, squareJpeg } from '../photo.js';
import { Avatar, useAvatars } from './Avatar.jsx';
import { Button, Group, Row } from './ui.jsx';
import { IconCamera, IconClose } from './Icons.jsx';
import { useToast } from './Toast.jsx';

// profilio nuotrauka su keitimo meniu: nufotografuoti dabar arba pasirinkti is failu
export default function ProfilePhoto({ username }) {
  const { versions, refresh } = useAvatars();
  const toast = useToast();
  const hasPhoto = Boolean(versions[username.toLowerCase()]);
  const [menuOpen, setMenuOpen] = useState(false);
  const [cameraOpen, setCameraOpen] = useState(false);
  const [preview, setPreview] = useState(null); // { blob, url, fromCamera }
  const [busy, setBusy] = useState(false);
  const fileInput = useRef(null);
  const captureInput = useRef(null);

  // isvalo perziuros adresa, kai jos nebereikia
  useEffect(() => () => preview && URL.revokeObjectURL(preview.url), [preview]);

  function takePhoto() {
    setMenuOpen(false);
    // telefone atidaroma iprasta kameros programele, kompiuteryje - kameros langas cia pat
    if (isTouchDevice() || !canUseCameraStream()) captureInput.current?.click();
    else setCameraOpen(true);
  }

  function chooseFile() {
    setMenuOpen(false);
    fileInput.current?.click();
  }

  async function handleFile(e, fromCamera) {
    const file = e.target.files?.[0];
    e.target.value = '';
    if (!file) return;
    try {
      const blob = await fileToSquareJpeg(file);
      setPreview({ blob, url: URL.createObjectURL(blob), fromCamera });
    } catch (err) {
      toast(err.message, 'error');
    }
  }

  function handleCaptured(blob) {
    setCameraOpen(false);
    setPreview({ blob, url: URL.createObjectURL(blob), fromCamera: true });
  }

  async function save() {
    setBusy(true);
    try {
      await accounts.uploadAvatar(preview.blob);
      await refresh();
      setPreview(null);
      toast('Profilio nuotrauka pakeista', 'success');
    } catch (err) {
      toast(err.message, 'error');
    } finally {
      setBusy(false);
    }
  }

  async function remove() {
    setMenuOpen(false);
    setBusy(true);
    try {
      await accounts.removeAvatar();
      await refresh();
      toast('Profilio nuotrauka pašalinta');
    } catch (err) {
      toast(err.message, 'error');
    } finally {
      setBusy(false);
    }
  }

  function retake() {
    setPreview(null);
    takePhoto();
  }

  return (
    <>
      <button
        type="button"
        className="avatar-edit"
        onClick={() => setMenuOpen((o) => !o)}
        aria-label="Keisti profilio nuotrauką"
        aria-expanded={menuOpen}
        disabled={busy}
      >
        <Avatar username={username} size="lg" />
        <span className="avatar-edit-badge" aria-hidden>
          <IconCamera width={16} height={16} />
        </span>
      </button>

      {menuOpen && (
        <div className="photo-menu">
          <Group>
            <Row label="Fotografuoti" accent onClick={takePhoto} />
            <Row label="Pasirinkti iš failų" accent onClick={chooseFile} />
            {hasPhoto && <Row label="Pašalinti nuotrauką" destructive onClick={remove} />}
          </Group>
        </div>
      )}

      <input ref={fileInput} type="file" accept="image/*" hidden onChange={(e) => handleFile(e, false)} />
      <input ref={captureInput} type="file" accept="image/*" capture="user" hidden onChange={(e) => handleFile(e, true)} />

      {cameraOpen && (
        <CameraDialog
          onCapture={handleCaptured}
          onClose={() => setCameraOpen(false)}
          onFallback={() => {
            setCameraOpen(false);
            fileInput.current?.click();
          }}
        />
      )}

      {preview && (
        <Dialog title="Nauja profilio nuotrauka" onClose={() => !busy && setPreview(null)}>
          <img className="photo-preview" src={preview.url} alt="Naujos nuotraukos peržiūra" />
          <div className="dialog-actions">
            {preview.fromCamera ? (
              <Button variant="secondary" onClick={retake} disabled={busy}>
                Fotografuoti iš naujo
              </Button>
            ) : (
              <Button variant="secondary" onClick={() => setPreview(null)} disabled={busy}>
                Atšaukti
              </Button>
            )}
            <Button onClick={save} loading={busy}>
              Išsaugoti
            </Button>
          </div>
        </Dialog>
      )}
    </>
  );
}

// kameros langas kompiuteryje: gyvas vaizdas ir mygtukas nufotografuoti
function CameraDialog({ onCapture, onClose, onFallback }) {
  const video = useRef(null);
  const [error, setError] = useState(null);
  const [ready, setReady] = useState(false);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    let stream = null;
    let cancelled = false;

    navigator.mediaDevices
      .getUserMedia({ video: { facingMode: 'user', width: { ideal: 1280 }, height: { ideal: 720 } }, audio: false })
      .then((s) => {
        if (cancelled) {
          s.getTracks().forEach((t) => t.stop());
          return;
        }
        stream = s;
        if (video.current) video.current.srcObject = s;
      })
      .catch((err) => !cancelled && setError(cameraErrorMessage(err)));

    // uzdarius langa kamera isjungiama
    return () => {
      cancelled = true;
      stream?.getTracks().forEach((t) => t.stop());
    };
  }, []);

  async function capture() {
    setBusy(true);
    try {
      onCapture(await squareJpeg(video.current));
    } catch (err) {
      setError(err.message);
      setBusy(false);
    }
  }

  return (
    <Dialog title="Fotografuoti" onClose={onClose}>
      {error ? (
        <div className="camera-error">
          <p>{error}</p>
          <Button variant="secondary" onClick={onFallback}>
            Pasirinkti iš failų
          </Button>
        </div>
      ) : (
        <>
          <div className="camera-frame">
            <video ref={video} autoPlay playsInline muted onLoadedMetadata={() => setReady(true)} />
            <span className="camera-circle" aria-hidden />
          </div>
          <div className="dialog-actions">
            <Button variant="secondary" onClick={onClose}>
              Atšaukti
            </Button>
            <Button onClick={capture} disabled={!ready} loading={busy}>
              Fotografuoti
            </Button>
          </div>
        </>
      )}
    </Dialog>
  );
}

function Dialog({ title, onClose, children }) {
  useEffect(() => {
    const onKey = (e) => e.key === 'Escape' && onClose();
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  return (
    <div className="dialog-backdrop" onClick={(e) => e.target === e.currentTarget && onClose()}>
      <div className="dialog" role="dialog" aria-modal="true" aria-label={title}>
        <div className="dialog-head">
          <h2>{title}</h2>
          <button type="button" className="icon-btn" onClick={onClose} aria-label="Uždaryti">
            <IconClose />
          </button>
        </div>
        {children}
      </div>
    </div>
  );
}
