// profilio nuotraukos paruosimas narsykleje: iskerpamas vidurinis kvadratas ir sumazinamas,
// todel i serveri keliauja ~30 KB jpeg, o ne keliu MB nuotrauka is telefono

export const AVATAR_SIZE = 320;

// source: <img> arba <video> elementas
export function squareJpeg(source, size = AVATAR_SIZE) {
  const w = source.videoWidth || source.naturalWidth || source.width;
  const h = source.videoHeight || source.naturalHeight || source.height;
  if (!w || !h) return Promise.reject(new Error('Nepavyko nuskaityti nuotraukos.'));

  const side = Math.min(w, h);
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d');
  ctx.imageSmoothingQuality = 'high';
  ctx.drawImage(source, (w - side) / 2, (h - side) / 2, side, side, 0, 0, size, size);

  return new Promise((resolve, reject) =>
    canvas.toBlob(
      (blob) => (blob ? resolve(blob) : reject(new Error('Nepavyko paruošti nuotraukos.'))),
      'image/jpeg',
      0.85
    )
  );
}

// failas is <input type="file"> -> sumazintas jpeg
export function fileToSquareJpeg(file) {
  if (!file.type.startsWith('image/')) return Promise.reject(new Error('Pasirinkite nuotrauką.'));
  const url = URL.createObjectURL(file);
  return new Promise((resolve, reject) => {
    const img = new Image();
    img.onload = () => squareJpeg(img).then(resolve, reject).finally(() => URL.revokeObjectURL(url));
    img.onerror = () => {
      URL.revokeObjectURL(url);
      reject(new Error('Šio failo atidaryti nepavyko. Pasirinkite JPG ar PNG nuotrauką.'));
    };
    img.src = url;
  });
}

// ar galima rodyti kameros vaizda narsykleje (reikia https arba localhost)
export function canUseCameraStream() {
  return Boolean(window.isSecureContext && navigator.mediaDevices?.getUserMedia);
}

// telefone geriau atidaryti iprasta kameros programele
export function isTouchDevice() {
  return window.matchMedia?.('(pointer: coarse)').matches ?? false;
}

export function cameraErrorMessage(err) {
  switch (err?.name) {
    case 'NotAllowedError':
    case 'SecurityError':
      return 'Kamera neleista. Leiskite ją naršyklės nustatymuose arba pasirinkite nuotrauką iš failų.';
    case 'NotFoundError':
    case 'OverconstrainedError':
      return 'Kamera nerasta.';
    case 'NotReadableError':
      return 'Kamerą jau naudoja kita programa.';
    default:
      return 'Nepavyko įjungti kameros.';
  }
}
