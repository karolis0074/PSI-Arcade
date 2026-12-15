const BASE = '/api';

let token = null;
let onSessionExpired = () => {};

// issaugo jwt tokena, kuri pridesim prie uzklausu
export function setToken(value) {
  token = value || null;
}

// nustato funkcija, kuri kvieciama kai sesija baigiasi
export function setSessionExpiredHandler(fn) {
  onSessionExpired = fn;
}

// istraukia jwt tokeno duomenis (payload)
function decodeToken(value) {
  return JSON.parse(atob(value.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
}

// grazina vartotojo varda is jwt tokeno (taip kaip jis issaugotas backend)
export function usernameFromToken(value) {
  try {
    const payload = decodeToken(value);
    return (
      payload.unique_name ??
      payload.name ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ??
      null
    );
  } catch {
    return null;
  }
}

// patikrina ar jwt tokeno galiojimo laikas (exp) jau praejo
export function isTokenExpired(value) {
  if (!value) return true;
  try {
    const payload = decodeToken(value);
    return typeof payload.exp === 'number' && payload.exp * 1000 <= Date.now();
  } catch {
    return true;
  }
}

const SESSION_EXPIRED = 'Sesija baigėsi. Prisijunkite iš naujo.';

const BACKEND_MESSAGES = {
  'StartTime must be in the future': 'Žaidimo pradžia turi būti ateityje.',
  'MaxPlayers must be greater than 0': 'Žaidėjų skaičius turi būti didesnis už 0.',
  'Football field not found': 'Aikštelė nerasta.',
  'Sport field not found': 'Aikštelė nerasta.',
  'Game not found': 'Žaidimas nerastas.',
  'Game has already started': 'Žaidimas jau prasidėjo.',
  'User already joined this game': 'Jūs jau dalyvaujate šiame žaidime.',
  'Game is full': 'Žaidimas pilnas.',
  'User is not in this game': 'Jūs nedalyvaujate šiame žaidime.',
  'Host cannot leave the game': 'Šeimininkas negali išeiti iš savo žaidimo.',
  'Host cannot be kicked': 'Šeimininko išmesti negalima.',
  'Invalid location': 'Neteisinga vieta.',
  'Both lat and lng are required': 'Neteisinga vieta.',
  'Image is empty': 'Nuotrauka tuščia.',
  'Image is too large': 'Nuotrauka per didelė.',
  'File is not a JPEG, PNG or WebP image': 'Šis failas nėra nuotrauka.',
  'Only players of this game can use its chat': 'Pokalbį mato tik žaidimo dalyviai.',
  'Message must be 1-500 characters long': 'Žinutė turi būti 1–500 simbolių.',
  'Game is already confirmed': 'Žaidimas jau patvirtintas – naujų žaidėjų nebepriima.',
  'The field is already taken at this time': 'Aikštelė tuo metu jau užimta kito žaidimo.',
  'Game is not in progress': 'Žaidimas šiuo metu nevyksta.',
  'Game has already started or is already confirmed': 'Žaidimas jau prasidėjo arba jau patvirtintas.',
  'Only the host can end the game': 'Žaidimą baigti gali tik šeimininkas.',
};

// isvercia backend pranesimus su kintama dalimi (pvz. aikstes talpa)
function translateDynamic(text) {
  const capacity = text.match(/^MaxPlayers cannot exceed the field capacity \((\d+)\)$/);
  if (capacity) return `Žaidėjų skaičius negali viršyti aikštelės talpos (${capacity[1]}).`;
  return null;
}

// klaida su http statusu ir pranesimu vartotojui
export class ApiError extends Error {
  constructor(status, data, message, sessionExpired = false) {
    super(message ?? describeError(status, data));
    this.status = status;
    this.data = data;
    this.sessionExpired = sessionExpired;
  }
}

// pavercia backend atsakyma i suprantama klaidos teksta
function describeError(status, data) {
  if (typeof data === 'string' && data.trim()) {
    const text = data.trim();
    return BACKEND_MESSAGES[text] ?? translateDynamic(text) ?? 'Įvyko klaida.';
  }
  if (data && typeof data === 'object' && data.errors) return 'Neteisingi duomenys.';
  switch (status) {
    case 400: return 'Neteisingi duomenys.';
    case 401: return 'Neteisingas vartotojo vardas arba slaptažodis.';
    case 403: return 'Neturite teisės atlikti šio veiksmo.';
    case 404: return 'Nerasta.';
    case 409: return 'Toks vartotojas jau egzistuoja.';
    default: return 'Įvyko klaida.';
  }
}

// isvalo tokena, pranesa apie pasibaigusia sesija ir grazina klaida
function sessionExpired() {
  setToken(null);
  onSessionExpired();
  return new ApiError(401, null, SESSION_EXPIRED, true);
}

// pagrindine funkcija: siuncia uzklausa i backend ir grazina atsakymo duomenis
// form: FormData (pvz. nuotraukai), tada Content-Type nustato pats narsykle
async function request(path, { method = 'GET', body, form, query, auth = false, messages = {} } = {}) {
  if (auth && isTokenExpired(token)) throw sessionExpired();

  let url = BASE + path;
  if (query) {
    const params = new URLSearchParams();
    for (const [k, v] of Object.entries(query)) {
      if (v !== undefined && v !== null && v !== '') params.set(k, v);
    }
    const qs = params.toString();
    if (qs) url += '?' + qs;
  }

  let res;
  try {
    res = await fetch(url, {
      method,
      headers: {
        ...(body ? { 'Content-Type': 'application/json' } : {}),
        ...(auth ? { Authorization: `Bearer ${token}` } : {}),
      },
      body: form ?? (body ? JSON.stringify(body) : undefined),
    });
  } catch {
    throw new ApiError(0, null);
  }

  const text = await res.text();
  let data = null;
  if (text) {
    try { data = JSON.parse(text); } catch { data = text; }
  }
  if (!res.ok && (res.status === 502 || res.status === 504 || (res.status === 500 && !text))) {
    throw new ApiError(0, null);
  }
  if (res.status === 401 && auth && (res.headers.get('WWW-Authenticate') ?? '').includes('invalid_token')) {
    throw sessionExpired();
  }
  if (!res.ok) throw new ApiError(res.status, data, messages[res.status]);
  return data;
}

// paskyros endpointai (/accounts)
export const accounts = {
  // sukuria nauja paskyra
  register: ({ username, password }) =>
    request('/accounts', { method: 'POST', body: { username, password } }),
  // prisijungia ir grazina jwt tokena
  login: ({ username, password }) =>
    request('/accounts/login', { method: 'POST', body: { username, password } }),
  // atsijungia, kad vartotojas nebebutu skaiciuojamas kaip prisijunges
  logout: () => request('/accounts/logout', { method: 'POST', auth: true }),
  // pakeicia slaptazodi, reikia senojo slaptazodzio
  changePassword: ({ oldPassword, newPassword }) =>
    request('/accounts/me/password', {
      method: 'PUT',
      body: { oldPassword, newPassword },
      auth: true,
      messages: { 401: 'Neteisingas dabartinis slaptažodis.' },
    }),
  // istrina prisijungusio vartotojo paskyra
  remove: () => request('/accounts/me', { method: 'DELETE', auth: true }),
  // kurie vartotojai turi profilio nuotrauka ir jos versija
  avatars: () => request('/accounts/avatars'),
  // ikelia nauja profilio nuotrauka (Blob)
  uploadAvatar: (blob) => {
    const form = new FormData();
    form.append('file', blob, 'avatar.jpg');
    return request('/accounts/me/avatar', { method: 'PUT', form, auth: true });
  },
  // pasalina profilio nuotrauka
  removeAvatar: () => request('/accounts/me/avatar', { method: 'DELETE', auth: true }),
};

// nuotraukos adresas <img> zymei, versija leidzia narsyklei ja laikyti kesuoje
export function avatarUrl(username, version) {
  return `${BASE}/accounts/${encodeURIComponent(username)}/avatar?v=${version}`;
}

// zaidimu endpointai (/games)
export const games = {
  // grazina visus zaidimus
  getAll: () => request('/games'),
  // grazina viena zaidima pagal id
  get: (id) => request(`/games/${id}`),
  // grazina statistika: zaidimu skaicius, vidutinis zaideju skaicius, populiariausia aikstele
  statistics: () => request('/games/statistics'),
  // sukuria nauja zaidima, kurejas tampa seimininku ir automatiskai prisijungia
  create: ({ footballFieldId, startTime, maxPlayers }) =>
    request('/games', {
      method: 'POST',
      body: { footballFieldId, startTime, maxPlayers },
      auth: true,
    }),
  // istrina zaidima, gali tik seimininkas
  remove: (id) =>
    request(`/games/${id}`, {
      method: 'DELETE',
      auth: true,
      messages: { 403: 'Žaidimą gali ištrinti tik jo šeimininkas.' },
    }),
  // prisijungia prie zaidimo
  join: (id) => request(`/games/${id}/players`, { method: 'POST', auth: true }),
  // iseina is zaidimo, seimininkas iseiti negali
  leave: (id) => request(`/games/${id}/players/me`, { method: 'DELETE', auth: true }),
  // rekomenduojami zaidimai pagal bala, atstumas skaiciuojamas jei duota vieta
  recommended: ({ lat, lng } = {}) => request('/games/recommended', { query: { lat, lng }, auth: true }),
  // ismeta zaideja is zaidimo, gali tik seimininkas
  kick: (id, username) =>
    request(`/games/${id}/players/${encodeURIComponent(username)}`, {
      method: 'DELETE',
      auth: true,
      messages: { 403: 'Išmesti žaidėjus gali tik šeimininkas.' },
    }),
  // zaidimo pokalbio zinutes, after = paskutines jau turimos zinutes id
  messages: (id, after = 0) => request(`/games/${id}/messages`, { query: { after: after || undefined }, auth: true }),
  // issiuncia zinute i zaidimo pokalbi
  sendMessage: (id, text) => request(`/games/${id}/messages`, { method: 'POST', body: { text }, auth: true }),
  // seimininkas uzdaro zaidima naujiems zaidejams
  confirm: (id) =>
    request(`/games/${id}/confirm`, {
      method: 'POST',
      auth: true,
      messages: { 403: 'Patvirtinti žaidimą gali tik šeimininkas.' },
    }),
  // seimininkas baigia vykstanti zaidima
  end: (id) =>
    request(`/games/${id}/end`, {
      method: 'POST',
      auth: true,
      messages: { 403: 'Baigti žaidimą gali tik šeimininkas.' },
    }),
};

// gyva statistika (/stats)
export const stats = {
  // grazina kiek vartotoju dabar prisijungusiu
  activeUsers: () => request('/stats/active-users', { auth: true }),
};

// aikstelu endpointai (/sportfields)
export const sportFields = {
  // grazina visas aiksteles
  getAll: () => request('/sportfields'),
  // grazina viena aikstele pagal id
  get: (id) => request(`/sportfields/${id}`),
  // iesko aikstelu pagal miesta, sporto saka ir dydi
  search: ({ city, gameType, fieldType }) =>
    request('/sportfields', { query: { city, gameType, fieldType } }),
};
