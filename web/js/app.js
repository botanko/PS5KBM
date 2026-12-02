import {
  CONTROLS, CONTROL_BY_ID, CONTROL_GROUPS, THEMES, DEFAULT_SETTINGS, STREAM_PRESETS,
  VEHICLE_BUTTON_IDS,
  createDefaultProfile, normalizeProfile, getBinding, bindingTokens, countMapped,
  assignBinding, clearBinding, resetBinding, validateProfile, reservedInputs,
  inputLabel, inputFromCode, inputFromMouseButton, eventToInput, isMouseInput, findInputOwner, inputVkCode,
  chiakiTestVk,
  generateMyInputIni, generateChiakiPlan, exportProfile, importProfile,
  APP_VERSION,
} from './mapping.js?v=1';
import {
  loadProfileLibrary, saveProfileLibrary, getProfileEntry, getActiveProfileEntry,
  addProfileEntry, duplicateProfileEntry, renameProfileEntry, deleteProfileEntry,
  previewProfileName, profileInitials, avatarHue,
} from './profiles.js?v=1';
import { ControllerViewer } from './viewer.js?v=1.1.7';
import { SUPPORT } from './support-config.js?v=1';

const $ = (sel, root = document) => root.querySelector(sel);
const $$ = (sel, root = document) => [...root.querySelectorAll(sel)];

const STORAGE_UI = 'dualsenseStudio.ui.v1';
const TOKEN_KEY = 'dualsenseStudio.token';

const els = {
  workspace: $('#workspace'),
  stageView: $('#stageView'),
  stage: $('#stage'),
  canvasHost: $('#canvasHost'),
  calloutLayer: $('#calloutLayer'),
  connectorLayer: $('#connectorLayer'),
  inspector: $('#inspector'),
  inspectorBody: $('#inspectorBody'),
  setupView: $('#setupView'),
  guideView: $('#guideView'),
  supportView: $('#supportView'),
  testPanel: $('#testPanel'),
  testModeBar: $('#testModeBar'),
  viewerLoader: $('#viewerLoader'),
  viewerError: $('#viewerError'),
  viewerErrorText: $('#viewerErrorText'),
  stageFallback: $('#stageFallback'),
  loaderBar: $('#loaderBar'),
  loaderSub: $('#loaderSub'),
  mapProfileBar: $('#mapProfileBar'),
  profilePickerBtn: $('#profilePickerBtn'),
  profilePickerName: $('#profilePickerName'),
  profilePickerMeta: $('#profilePickerMeta'),
  profilePickerAvatar: $('#profilePickerAvatar'),
  profileMenu: $('#profileMenu'),
  profileMenuList: $('#profileMenuList'),
  profileMenuCount: $('#profileMenuCount'),
  profileMenuManage: $('#profileMenuManage'),
  profileMenuNew: $('#profileMenuNew'),
  profileApplyBtn: $('#profileApplyBtn'),
  profileManageBtn: $('#profileManageBtn'),
  mapDetails: $('#mapDetails'),
  mapDetailsFile: $('#mapDetailsFile'),
  mapDetailsActive: $('#mapDetailsActive'),
  mapDetailsManageBtn: $('#mapDetailsManageBtn'),
  mapDetailsApplyBtn: $('#mapDetailsApplyBtn'),
  mapTopBtn: $('#mapTopBtn'),
  mapScrollHint: $('#mapScrollHint'),
  profilesView: $('#profilesView'),
  profileGrid: $('#profileGrid'),
  newProfileBtn: $('#newProfileBtn'),
  profilesImportBtn: $('#profilesImportBtn'),
  profileDialog: $('#profileDialog'),
  profileDialogTitle: $('#profileDialogTitle'),
  profileDialogDesc: $('#profileDialogDesc'),
  profileDialogField: $('#profileDialogField'),
  profileDisplayInput: $('#profileDisplayInput'),
  profileFileInput: $('#profileFileInput'),
  profileFilePreview: $('#profileFilePreview'),
  profileDialogNotice: $('#profileDialogNotice'),
  profileDialogCancel: $('#profileDialogCancel'),
  profileDialogClose: $('#profileDialogClose'),
  profileDialogConfirm: $('#profileDialogConfirm'),
  setupActiveName: $('#setupActiveName'),
  setupActiveFile: $('#setupActiveFile'),
  modeChip: $('#modeChip'),
  modeChipText: $('#modeChipText'),
  themeLabel: $('#themeLabel'),
  themeBtn: $('#themeBtn'),
  rotateBtn: $('#rotateBtn'),
  labelsBtn: $('#labelsBtn'),
  bridgeStatus: $('#bridgeStatus'),
  bridgeStatusText: $('#bridgeStatusText'),
  toastHost: $('#toastHost'),
  profileSummary: $('#profileSummary'),
  keymapHint: $('#keymapHint'),
  chiakiApplyStatus: $('#chiakiApplyStatus'),
  restoreChiakiBtn: $('#restoreChiakiBtn'),
  launchNote: $('#launchNote'),
  launchBtn: $('#launchBtn'),
  aimSpeed: $('#aimSpeed'),
  maxSpeed: $('#maxSpeed'),
  preciseSensitivity: $('#preciseSensitivity'),
  responseExponent: $('#responseExponent'),
  smoothing: $('#smoothing'),
  deadzone: $('#deadzone'),
  stickFloor: $('#stickFloor'),
  walkStrength: $('#walkStrength'),
  invertY: $('#invertY'),
  aimSpeedOut: $('#aimSpeedOut'),
  maxSpeedOut: $('#maxSpeedOut'),
  preciseSensitivityOut: $('#preciseSensitivityOut'),
  responseExponentOut: $('#responseExponentOut'),
  smoothingOut: $('#smoothingOut'),
  deadzoneOut: $('#deadzoneOut'),
  stickFloorOut: $('#stickFloorOut'),
  walkStrengthOut: $('#walkStrengthOut'),
  preciseKeyLabel: $('#preciseKeyLabel'),
  preciseKeyBtn: $('#preciseKeyBtn'),
  freezeKeyLabel: $('#freezeKeyLabel'),
  freezeKeyBtn: $('#freezeKeyBtn'),
  freezeKeyGuide: $('#freezeKeyGuide'),
  walkKeyLabel: $('#walkKeyLabel'),
  walkKeyBtn: $('#walkKeyBtn'),
  driveKeyLabel: $('#driveKeyLabel'),
  driveKeyBtn: $('#driveKeyBtn'),
  enableKeyLabel: $('#enableKeyLabel'),
  enableKeyBtn: $('#enableKeyBtn'),
  vehicleKeyLabel: $('#vehicleKeyLabel'),
  vehicleKeyBtn: $('#vehicleKeyBtn'),
  vehicleLeftButton: $('#vehicleLeftButton'),
  vehicleRightButton: $('#vehicleRightButton'),
  vehicleExitOnInteract: $('#vehicleExitOnInteract'),
  vehicleBeep: $('#vehicleBeep'),
  tuningSaveState: $('#tuningSaveState'),
  testKey: $('#testKey'),
  testAssigned: $('#testAssigned'),
  testRoute: $('#testRoute'),
  testHeld: $('#testHeld'),
  testDisplay: $('#testDisplay'),
  testSequenceBtn: $('#testSequenceBtn'),
  testResetBtn: $('#testResetBtn'),
  testSendBtn: $('#testSendBtn'),
  testEchoBtn: $('#testEchoBtn'),
  testModeLabel: $('#testModeLabel'),
  testHeading: $('#testHeading'),
  testHint: $('#testHint'),
  testActionLabel: $('#testActionLabel'),
  testTipText: $('#testTipText'),
  testHotkeys: $('#testHotkeys'),
  testHotkeysRow: $('#testHotkeysRow'),
};

/* ---------- inline control artwork ---------- */

const CTRL_ICONS = {
  triangle: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4.5 21 19H3L12 4.5Z" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round"/></svg>`,
  circle: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8.4" fill="none" stroke="currentColor" stroke-width="1.7"/></svg>`,
  cross: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="m5.4 5.4 13.2 13.2M18.6 5.4 5.4 18.6" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>`,
  square: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="4.2" y="4.2" width="15.6" height="15.6" rx="1.2" fill="none" stroke="currentColor" stroke-width="1.7"/></svg>`,
  'dpad-up': `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4 20 12h-5v8H9v-8H4L12 4Z" fill="currentColor" opacity=".9"/></svg>`,
  'dpad-down': `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 20 4 12h5V4h6v8h5l-8 8Z" fill="currentColor" opacity=".9"/></svg>`,
  'dpad-left': `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 12 12 4v5h8v6h-8v5l-8-8Z" fill="currentColor" opacity=".9"/></svg>`,
  'dpad-right': `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20 12 12 20v-5H4V9h8V4l8 8Z" fill="currentColor" opacity=".9"/></svg>`,
  l1: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="2.5" y="7.5" width="19" height="9" rx="4.5" fill="none" stroke="currentColor" stroke-width="1.6"/><text x="12" y="14.3" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="6.5" font-weight="700" fill="currentColor" stroke="none">L1</text></svg>`,
  l2: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 15.5V10a8 8 0 0 1 16 0v5.5c0 1.6-1.3 2.5-2.7 2.5H6.7C5.3 18 4 17.1 4 15.5Z" fill="none" stroke="currentColor" stroke-width="1.6"/><text x="12" y="14.5" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="6.5" font-weight="700" fill="currentColor" stroke="none">L2</text></svg>`,
  r1: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="2.5" y="7.5" width="19" height="9" rx="4.5" fill="none" stroke="currentColor" stroke-width="1.6"/><text x="12" y="14.3" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="6.5" font-weight="700" fill="currentColor" stroke="none">R1</text></svg>`,
  r2: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 15.5V10a8 8 0 0 1 16 0v5.5c0 1.6-1.3 2.5-2.7 2.5H6.7C5.3 18 4 17.1 4 15.5Z" fill="none" stroke="currentColor" stroke-width="1.6"/><text x="12" y="14.5" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="6.5" font-weight="700" fill="currentColor" stroke="none">R2</text></svg>`,
  l3: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8.5" fill="none" stroke="currentColor" stroke-width="1.6"/><text x="12" y="14.5" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="6.5" font-weight="700" fill="currentColor" stroke="none">L3</text></svg>`,
  r3: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8.5" fill="none" stroke="currentColor" stroke-width="1.6"/><text x="12" y="14.5" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="6.5" font-weight="700" fill="currentColor" stroke="none">R3</text></svg>`,
  create: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 5h10M7 9h6M7 15h10M7 19h6" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round"/></svg>`,
  options: `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6h12M6 12h12M6 18h12" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round"/></svg>`,
  ps: `<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8.4" fill="none" stroke="currentColor" stroke-width="1.5"/><text x="12" y="14.7" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="7.4" font-weight="700" fill="currentColor" stroke="none">PS</text></svg>`,
  touchpad: `<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="6.5" width="18" height="11" rx="2.2" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M7 10h10" stroke="currentColor" stroke-width="1.2" opacity=".55"/></svg>`,
};

const STICK_ARROWS = { up: '↑', left: '←', right: '→', down: '↓' };
const STICK_DIRECTION_ORDER = ['up', 'left', 'right', 'down'];
const STICK_ARROW_PATHS = {
  up: 'M12 19V5M7 10l5-5 5 5',
  down: 'M12 5v14M7 14l5 5 5-5',
  left: 'M19 12H5M10 7l-5 5 5 5',
  right: 'M5 12h14M14 7l5 5-5 5',
};
for (const stick of ['l', 'r']) {
  for (const dir of Object.keys(STICK_ARROW_PATHS)) {
    CTRL_ICONS[`${stick}stick-${dir}`] = `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${STICK_ARROW_PATHS[dir]}" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"/><text x="19" y="6.2" text-anchor="middle" font-family="Segoe UI,sans-serif" font-size="5.6" font-weight="700" fill="currentColor" stroke="none">${stick === 'l' ? 'L' : 'R'}</text></svg>`;
  }
}

function stickPressId(stick) {
  return stick === 'left' ? 'l3' : 'r3';
}

function stickDirectionControls(stick) {
  const prefix = stick === 'left' ? 'lstick' : 'rstick';
  return STICK_DIRECTION_ORDER.map(dir => CONTROL_BY_ID[`${prefix}_${dir}`]).filter(Boolean);
}

function controlMeshId(id) {
  const control = CONTROL_BY_ID[id];
  return control?.stick ? stickPressId(control.stick) : id;
}

function stickPadHtml(control) {
  if (!control?.stick) return '';
  const pressControl = CONTROL_BY_ID[stickPressId(control.stick)];
  const captureHere = capturing && capturing.id === selected;
  const keyCell = (item, extraClass = '', center = false) => {
    const b = getBinding(profile, item.id);
    const token = b.primary || b.secondary;
    const listening = captureHere && capturing.id === item.id;
    const current = selected === item.id;
    const classes = ['stick-pad-key', extraClass, current ? 'is-current' : '', listening ? 'is-capturing' : '', token ? '' : 'is-empty'].filter(Boolean).join(' ');
    const label = listening ? '…' : token ? inputLabel(token) : '—';
    const name = center ? `${control.stick === 'left' ? 'Left' : 'Right'} stick click` : item.label;
    return `<button type="button" class="${classes}" data-stick-control="${item.id}" title="${escapeHtml(name)}: ${listening ? 'listening' : token ? escapeHtml(inputLabel(token, true)) : 'not mapped'}. Click to map."><span>${center ? 'Click' : STICK_ARROWS[item.dir]}</span><b>${escapeHtml(label)}</b></button>`;
  };
  const cells = stickDirectionControls(control.stick).map(item => keyCell(item, `is-${item.dir}`)).join('');
  const center = keyCell(pressControl, 'is-press', true);
  return `
    <div class="stick-pad-card" aria-label="${control.stick === 'left' ? 'Left' : 'Right'} stick directions and click">
      <div class="stick-pad-head"><span>${control.stick === 'left' ? 'Left stick' : 'Right stick'}</span><span>Click to map</span></div>
      <div class="stick-pad">${cells}${center}</div>
    </div>`;
}

function wireStickControls() {
  $$('[data-stick-control]', els.inspectorBody).forEach(btn => {
    btn.addEventListener('click', () => {
      const id = btn.dataset.stickControl;
      if (!CONTROL_BY_ID[id]) return;
      if (selected !== id) selectControl(id);
      startCapture(id, 'primary');
    });
  });
}

function controlIcon(id) {
  const key = String(id || '').replace(/_/g, '-');
  return CTRL_ICONS[key] || `<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="7" fill="none" stroke="currentColor" stroke-width="1.7"/></svg>`;
}

/* ---------- state ---------- */

let ui = loadUi();
let library = loadProfileLibrary({
  savedSignature: ui.savedSignature,
  savedPath: ui.savedPath,
  registryApplied: ui.registryApplied,
});
let activeEntry = getActiveProfileEntry(library);
let profile = normalizeProfile(activeEntry?.data || createDefaultProfile());
ui.savedSignature = activeEntry?.savedSignature || '';
ui.savedPath = activeEntry?.savedPath || '';
ui.registryApplied = !!(activeEntry?.registryApplied ?? ui.registryApplied);
/* The bundled gta6.ini ships with MyInput, so a fresh install starts with its
   default profile already written. New profiles still start unsaved. */
if (!ui.savedSignature && activeEntry && library.profiles.length === 1 && profile.profileName === 'gta6') {
  ui.savedSignature = profileSignature();
  activeEntry.savedSignature = ui.savedSignature;
  saveProfileLibrary(library);
}
let bridge = { available: false, token: null, health: null, state: null, detected: null, chiakiRunning: false, streamConnected: false };
let viewer = null;
let mode = 'map';
let selected = null;
let hovered = null;
let capturing = null;
let tuningCapture = null;
let toastSeq = 0;
let sequenceRun = 0;
let heldInputs = new Map();
let testMode = 'send';
let testSelected = null;
let testSelectedHotkey = null;
let testSendQueued = false;
let testSendWarningAt = 0;
let testSendLocked = false;
/* Active 3D stick drag: direction is held by the native side until release. */
let stickHold = null;
let triggerHold = null;
let stickApiQueue = Promise.resolve();
/* Briefly owns the violet selection glow after a Test send. */
let testHighlightTimer = 0;
let hotkeyHighlightTimer = 0;
/* The mouseaim plugin probes MyInput's live G.Disable flag and publishes it
   through the desktop bridge. Until that is available, fall back to the state
   the profile implies: !startDisabled. */
let mappingsEnabled = !profile.settings.startDisabled;
let mappingsLive = {
  available: false,
  known: false,
  enabled: mappingsEnabled,
  fresh: false,
  foreground: false,
  configured: false,
  stale: false,
  chiakiRunning: false,
  revision: 0,
  stateTick: 0,
};
/* A toggle sent from Test is shown immediately. The probe confirms it by
   bumping its revision; until then, ignore the old probe value. */
let mappingsPending = null;
let labelRects = new Map();
let saveTimer = 0;
let stateTimer = 0;
let tuningSaveTimer = 0;
let tuningSaveBusy = false;
let tuningSavePending = false;
let profileSwitchBusy = false;
let profileDialogState = { mode: 'new', id: null, fileDirty: false };

/* Editable hotkeys. Only the mapping toggle accepts a mouse button; the
   in-game action hotkeys stay on the keyboard. */
const HOTKEY_FIELDS = {
  preciseInput: { label: 'Precise look', mouse: false },
  freezeInput: { label: 'Freeze camera', mouse: false },
  vehicleToggleInput: { label: 'Vehicle mode', mouse: false, test: false },
  driveToggleInput: { label: 'Drive toggle', mouse: false },
  walkModifierInput: { label: 'Walk modifier', mouse: false },
  enableToggleInput: { label: 'Enable / disable mappings', mouse: true },
};

function loadUi() {
  let saved = {};
  try { saved = JSON.parse(localStorage.getItem(STORAGE_UI) || '{}') || {}; } catch { saved = {}; }
  return {
    paths: {
      myinput: saved.paths?.myinput || '',
      chiaki: saved.paths?.chiaki || '',
      configFolder: saved.paths?.configFolder || '',
    },
    labels: saved.labels !== false,
    autoRotate: !!saved.autoRotate,
    savedSignature: saved.savedSignature || '',
    savedPath: saved.savedPath || '',
    registryApplied: !!saved.registryApplied,
    pluginInstalled: false,
  };
}

/* Keep the active library entry and the runtime copy in lock-step. The
   library is the durable source of truth; `profile` is the working copy. */
function persistProfiles({ touch = false } = {}) {
  if (!library) return;
  const entry = getActiveProfileEntry(library);
  if (!entry) return;
  entry.data = profile;
  if (touch) entry.updatedAt = new Date().toISOString();
  entry.savedSignature = ui.savedSignature || '';
  entry.savedPath = ui.savedPath || '';
  entry.registryApplied = !!ui.registryApplied;
  saveProfileLibrary(library);
}

function saveLocalProfile() {
  persistProfiles({ touch: true });
}

function saveUiLocal() {
  try {
    persistProfiles();
    localStorage.setItem(STORAGE_UI, JSON.stringify(ui));
  } catch (err) { console.warn(err); }
}

function flushPendingProfileWrites() {
  clearTimeout(saveTimer);
  saveLocalProfile();
  saveUiLocal();
}

function scheduleProfileSave() {
  clearTimeout(saveTimer);
  saveTimer = setTimeout(() => {
    saveLocalProfile();
    syncStateToBridge();
  }, 220);
}

function scheduleStateSave() {
  clearTimeout(stateTimer);
  stateTimer = setTimeout(() => {
    saveUiLocal();
    syncStateToBridge();
  }, 350);
}

/* ---------- bridge ---------- */

function bridgeToken() {
  if (bridge.token) return bridge.token;
  const url = new URL(location.href);
  const token = url.searchParams.get('t');
  if (token) {
    sessionStorage.setItem(TOKEN_KEY, token);
    url.searchParams.delete('t');
    history.replaceState(null, '', url.pathname + (url.hash || ''));
    bridge.token = token;
  } else {
    bridge.token = sessionStorage.getItem(TOKEN_KEY) || null;
  }
  return bridge.token;
}

async function api(path, body = null, method = body ? 'POST' : 'GET') {
  const headers = { 'Accept': 'application/json' };
  const token = bridgeToken();
  if (token) headers['X-DST-Token'] = token;
  let payload;
  if (body !== null) {
    headers['Content-Type'] = 'application/json';
    payload = JSON.stringify(body);
  }
  const res = await fetch(path, { method, headers, body: payload, cache: 'no-store' });
  let data = null;
  try { data = await res.json(); } catch { data = null; }
  if (!res.ok || !data || data.ok === false) {
    const message = data?.error || `Local bridge error (${res.status}).`;
    const err = new Error(message);
    err.code = data?.code;
    err.data = data;
    throw err;
  }
  return data;
}

async function initBridge() {
  bridgeToken();
  try {
    const health = await api('/api/health');
    bridge.available = true;
    bridge.health = health;
    setBridgeStatus('ready', 'Local bridge');
    try {
      const state = await api('/api/state');
      applyBridgeState(state);
      detectPaths({ announce: false });
    } catch (err) {
      console.warn('State load failed', err);
    }
    refreshMappingsState();
    startHeartbeat();
  } catch (err) {
    bridge.available = false;
    setBridgeStatus('warn', 'Preview mode');
    console.info('PS5KBM is running in static preview mode.', err.message);
  }
}

function applyBridgeState(state) {
  bridge.state = state;
  bridge.detected = state.detected || null;
  if (state.detected) {
    for (const key of ['myinput', 'chiaki', 'configFolder']) {
      if (typeof state.detected[key]?.path === 'string') ui.paths[key] = state.detected[key].path;
    }
  } else if (state.paths) {
    if (!ui.paths.myinput && state.paths.myinput) ui.paths.myinput = state.paths.myinput;
    if (!ui.paths.chiaki && state.paths.chiaki) ui.paths.chiaki = state.paths.chiaki;
    if (!ui.paths.configFolder && state.paths.configFolder) ui.paths.configFolder = state.paths.configFolder;
  }
  if (state.chiakiApplied !== undefined) ui.registryApplied = !!state.chiakiApplied;
  if (state.backupAvailable !== undefined) {
    els.restoreChiakiBtn.disabled = !state.backupAvailable;
  }
  if (state.chiakiRunning !== undefined) {
    bridge.chiakiRunning = !!state.chiakiRunning;
    updateLaunchChecks();
  }
  if (state.streamConnected !== undefined) {
    bridge.streamConnected = !!state.streamConnected;
    updateLaunchChecks();
  }
  saveUiLocal();
  renderSetup();
  updateTuningSaveState();
}

async function syncStateToBridge() {
  if (!bridge.available) return;
  try {
    const data = await api('/api/state', {
      paths: ui.paths,
      profileName: profile.profileName,
      registryApplied: ui.registryApplied,
    });
    if (data.paths) bridge.state = { ...(bridge.state || {}), ...data };
    if (data.chiakiRunning !== undefined) {
      bridge.chiakiRunning = data.chiakiRunning;
      updateLaunchChecks();
    }
    if (data.streamConnected !== undefined) {
      bridge.streamConnected = !!data.streamConnected;
      updateLaunchChecks();
    }
  } catch (err) {
    console.warn('State sync failed', err);
  }
}

function setBridgeStatus(kind, text) {
  els.bridgeStatus.classList.remove('is-ready', 'is-warn', 'is-error');
  if (kind) els.bridgeStatus.classList.add('is-' + kind);
  els.bridgeStatusText.textContent = text;
  els.bridgeStatus.title = kind === 'ready' ? 'Connected to the local desktop bridge' : 'Native actions are unavailable in preview mode';
}

let heartbeatTimer = 0;
function startHeartbeat() {
  clearInterval(heartbeatTimer);
  const beat = () => {
    if (!bridge.available) return;
    api('/api/heartbeat')
      .then(data => {
        if (data && data.chiakiRunning !== undefined) {
          bridge.chiakiRunning = !!data.chiakiRunning;
          updateLaunchChecks();
        }
        if (data && data.streamConnected !== undefined) {
          bridge.streamConnected = !!data.streamConnected;
          updateLaunchChecks();
        }
      })
      .catch(() => { bridge.available = false; setBridgeStatus('error', 'Bridge lost'); });
  };
  beat();
  heartbeatTimer = setInterval(beat, 10000);
}

/* ---------- toasts ---------- */

function toast(message, type = 'info', duration = 3600) {
  const id = ++toastSeq;
  const el = document.createElement('div');
  el.className = 'toast' + (type !== 'info' ? ' is-' + type : '');
  el.dataset.id = String(id);
  const icon = type === 'success' ? 'i-check' : type === 'error' ? 'i-alert' : type === 'warning' ? 'i-alert' : 'i-info';
  el.innerHTML = `<svg class="icon toast-icon"><use href="#${icon}"/></svg><div>${escapeHtml(message)}</div>`;
  els.toastHost.appendChild(el);
  setTimeout(() => {
    el.classList.add('is-leaving');
    setTimeout(() => el.remove(), 180);
  }, duration);
}

function escapeHtml(value) {
  return String(value).replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
}

/* ---------- profile / UI refresh ---------- */

function profileSignature() {
  return JSON.stringify({
    name: profile.profileName,
    mappings: profile.mappings,
    settings: profile.settings,
    chiaki: profile.chiaki,
  });
}

function isConfigDirty() {
  return ui.savedSignature !== profileSignature();
}

function commitProfile(next, { silent = false } = {}) {
  profile = normalizeProfile(next);
  saveLocalProfile();
  markConfigDirty();
  renderProfile();
  renderCallouts();
  renderInspector();
  renderSetup();
  if (viewer) viewer.setTheme(profile.appearance.theme);
  if (!silent) scheduleProfileSave();
}

function markConfigDirty() {
  ui.savedSignature = ui.savedSignature || '';
  updateLaunchChecks();
}

function saveUiAndState() {
  saveUiLocal();
  scheduleStateToBridge();
}

function scheduleStateToBridge() {
  if (!bridge.available) return;
  clearTimeout(stateTimer);
  stateTimer = setTimeout(syncStateToBridge, 350);
}

/* Camera tuning and hotkey edits are written to the MyInput profile after a
   short pause. MyInput's AutoReload picks the file up as soon as the stream
   regains focus, so the game reflects the change without a manual Save. */
function setTuningSaveState(text, kind = '') {
  if (!els.tuningSaveState) return;
  els.tuningSaveState.textContent = text;
  els.tuningSaveState.className = 'autosave-note' + (kind ? ' is-' + kind : '');
}

function updateTuningSaveState() {
  if (!bridge.available) setTuningSaveState('Preview mode', 'warn');
  else if (!ui.paths.configFolder) setTuningSaveState('Bundled tools missing', 'warn');
  else if (ui.savedPath && ui.savedSignature === profileSignature()) setTuningSaveState(`Saved · ${profile.profileName}.ini`, 'ok');
  else setTuningSaveState('Auto-save ready');
}

function scheduleTuningApply() {
  if (!bridge.available) return;
  clearTimeout(tuningSaveTimer);
  if (!ui.paths.configFolder) {
    setTuningSaveState('Bundled tools missing', 'warn');
    return;
  }
  setTuningSaveState('Saving…', 'saving');
  tuningSaveTimer = setTimeout(runTuningApply, 380);
}

async function runTuningApply() {
  if (!bridge.available) return;
  if (tuningSaveBusy) {
    tuningSavePending = true;
    return;
  }
  tuningSaveBusy = true;
  try {
    const ok = await saveConfig({ quiet: true, auto: true });
    if (ok) setTuningSaveState(`Saved · ${profile.profileName}.ini`, 'ok');
    else if (!ui.paths.configFolder) setTuningSaveState('Bundled tools missing', 'warn');
    else setTuningSaveState('Auto-save failed — re-extract the PS5KBM folder', 'error');
  } catch (err) {
    console.warn('Tuning auto-save failed', err);
    setTuningSaveState('Auto-save failed — re-extract the PS5KBM folder', 'error');
  } finally {
    tuningSaveBusy = false;
    if (tuningSavePending) {
      tuningSavePending = false;
      scheduleTuningApply();
    }
  }
}

/* ---------- stage callouts ---------- */

const calloutEls = new Map();
let calloutColumns = {};

function buildCallouts() {
  calloutColumns = {};
  for (const side of ['top', 'left', 'right', 'bottom']) {
    const col = document.createElement('div');
    col.className = 'callout-col ' + side;
    col.dataset.side = side;
    els.calloutLayer.appendChild(col);
    calloutColumns[side] = col;
  }
  const sorted = [...CONTROLS].sort((a, b) => {
    const sides = ['top', 'left', 'right', 'bottom'];
    return sides.indexOf(a.side) - sides.indexOf(b.side) || a.order - b.order;
  });
  for (const control of sorted) {
    if (control.callout === false) continue;
    const b = getBinding(profile, control.id);
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = control.stick ? 'callout is-stick' : 'callout';
    btn.dataset.id = control.id;
    btn.innerHTML = `
      <span class="callout-icon">${controlIcon(control.id)}</span>
      <span class="callout-copy">
        <span class="callout-name">${escapeHtml(control.label)}</span>
        <span class="callout-sub">${escapeHtml(control.note)}</span>
      </span>
      <span class="callout-key"></span>`;
    btn.addEventListener('click', () => {
      if (testSendLocked) return;
      if (mode !== 'map') setMode('map');
      selectControl(control.id);
    });
    btn.addEventListener('mouseenter', () => {
      if (testSendLocked) return;
      hoverControl(control.id);
      if (viewer) viewer.setHovered(control.id);
    });
    btn.addEventListener('mouseleave', () => {
      if (testSendLocked) return;
      hoverControl(null);
      if (viewer) viewer.setHovered(null);
    });
    btn.addEventListener('focus', () => {
      if (testSendLocked) return;
      hoverControl(control.id);
      if (viewer) viewer.setHovered(control.id);
    });
    btn.addEventListener('blur', () => {
      if (testSendLocked) return;
      hoverControl(null);
      if (viewer) viewer.setHovered(null);
    });
    calloutColumns[control.side].appendChild(btn);
    calloutEls.set(control.id, btn);
  }
  refreshLabelRects();
}

function renderCallouts() {
  for (const control of CONTROLS) {
    const btn = calloutEls.get(control.id);
    if (!btn) continue;
    const b = getBinding(profile, control.id);
    const keyEl = $('.callout-key', btn);
    const primary = b.primary ? inputLabel(b.primary) : '—';
    const secondary = b.secondary ? inputLabel(b.secondary) : null;
    keyEl.classList.toggle('is-empty', !b.primary);
    keyEl.innerHTML = escapeHtml(primary) + (secondary ? `<span class="extra">+1</span>` : '');
    btn.classList.toggle('is-selected', selected === control.id);
    btn.classList.toggle('is-hover', hovered === control.id);
    btn.classList.toggle('is-muted', !!control.unmappable);
    btn.setAttribute('aria-pressed', selected === control.id ? 'true' : 'false');
    btn.setAttribute('aria-label', `${control.label}: ${primary}${secondary ? ', also ' + secondary : ''}. Click to remap.`);
    btn.title = `${control.label} → ${primary}${secondary ? ' / ' + secondary : ''}`;
  }
  updateConnectors();
}

function refreshLabelRects() {
  const stageRect = els.stage.getBoundingClientRect();
  labelRects = new Map();
  for (const [id, el] of calloutEls) {
    const r = el.getBoundingClientRect();
    labelRects.set(id, {
      left: r.left - stageRect.left,
      top: r.top - stageRect.top,
      right: r.right - stageRect.left,
      bottom: r.bottom - stageRect.top,
      width: r.width,
      height: r.height,
    });
  }
  updateConnectors();
}

function buildConnectors() {
  els.connectorLayer.innerHTML = '';
  for (const control of CONTROLS) {
    if (control.callout === false) continue;
    const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
    path.classList.add('connector-line');
    path.dataset.id = control.id;
    const dot = document.createElementNS('http://www.w3.org/2000/svg', 'circle');
    dot.classList.add('connector-dot');
    dot.dataset.id = control.id;
    dot.setAttribute('r', '2.4');
    els.connectorLayer.appendChild(path);
    els.connectorLayer.appendChild(dot);
  }
}

function updateConnectors() {
  if (!viewer || mode !== 'map' || !ui.labels) return;
  const stageRect = els.stage.getBoundingClientRect();
  if (!stageRect.width || !stageRect.height) return;
  els.connectorLayer.setAttribute('viewBox', `0 0 ${stageRect.width} ${stageRect.height}`);
  if (!labelRects.size) return;
  for (const control of CONTROLS) {
    const id = control.id;
    const path = els.connectorLayer.querySelector(`.connector-line[data-id="${id}"]`);
    const dot = els.connectorLayer.querySelector(`.connector-dot[data-id="${id}"]`);
    if (!path || !dot) continue;
    const anchor = viewer.getAnchorScreen(id);
    const label = labelRects.get(id);
    if (!anchor || !label || !anchor.visible) {
      path.style.display = 'none';
      dot.style.display = 'none';
      continue;
    }
    let sx, sy, cx1, cy1, cx2, cy2;
    const side = control.side;
    if (side === 'left') {
      sx = label.right; sy = label.top + label.height / 2;
      cx1 = sx + 34; cy1 = sy; cx2 = anchor.x - 30; cy2 = anchor.y;
    } else if (side === 'right') {
      sx = label.left; sy = label.top + label.height / 2;
      cx1 = sx - 34; cy1 = sy; cx2 = anchor.x + 30; cy2 = anchor.y;
    } else if (side === 'top') {
      sx = label.left + label.width / 2; sy = label.bottom;
      cx1 = sx; cy1 = sy + 26; cx2 = anchor.x; cy2 = anchor.y - 20;
    } else {
      sx = label.left + label.width / 2; sy = label.top;
      cx1 = sx; cy1 = sy - 26; cx2 = anchor.x; cy2 = anchor.y + 20;
    }
    path.setAttribute('d', `M ${sx.toFixed(1)} ${sy.toFixed(1)} C ${cx1.toFixed(1)} ${cy1.toFixed(1)}, ${cx2.toFixed(1)} ${cy2.toFixed(1)}, ${anchor.x.toFixed(1)} ${anchor.y.toFixed(1)}`);
    path.style.display = '';
    dot.style.display = '';
    dot.setAttribute('cx', anchor.x.toFixed(1));
    dot.setAttribute('cy', anchor.y.toFixed(1));
    const active = selected === id || hovered === id;
    const back = anchor.facing < -0.15;
    path.classList.toggle('is-active', active);
    path.classList.toggle('is-back', back && !active);
    dot.classList.toggle('is-active', active);
    dot.classList.toggle('is-back', back && !active);
    dot.setAttribute('r', active ? '3.2' : '2.4');
  }
}

function setLabelsVisible(on) {
  ui.labels = !!on;
  els.calloutLayer.style.visibility = on ? '' : 'hidden';
  els.connectorLayer.style.visibility = on ? '' : 'hidden';
  els.labelsBtn.classList.toggle('is-active', on);
  els.labelsBtn.setAttribute('aria-pressed', on ? 'true' : 'false');
  if (on) {
    refreshLabelRects();
    updateConnectors();
  }
  saveUiLocal();
}

/* ---------- selection & inspector ---------- */

function selectControl(id) {
  selected = id && CONTROL_BY_ID[id] ? id : null;
  if (viewer) viewer.setSelected(selected ? controlMeshId(selected) : null);
  renderCallouts();
  renderInspector();
  updateConnectors();
}

function hoverControl(id) {
  if (hovered === id) return;
  hovered = id;
  for (const [cid, btn] of calloutEls) {
    btn.classList.toggle('is-hover', cid === id && selected !== cid);
  }
  updateConnectors();
}

function renderInspector() {
  if (!selected) {
    els.inspectorBody.innerHTML = `
      <div class="inspector-empty">
        <div class="inspector-empty-icon"><svg class="icon"><use href="#i-sparkle"/></svg></div>
        <div class="inspector-empty-copy">
          <h3>Select a control to remap</h3>
          <p>Click any button or label. Select <b>L Stick</b> or <b>R Stick</b> to map its click and direction keys.</p>
        </div>
        <div class="inspector-empty-actions">
          <button class="btn btn-ghost" id="emptyTestBtn"><svg class="icon"><use href="#i-play"/></svg><span>Test buttons</span></button>
          <button class="btn btn-primary" id="emptyMapBtn"><svg class="icon"><use href="#i-map"/></svg><span>How it works</span></button>
          <button class="link-btn support-inspector-link" id="emptySupportBtn"><svg class="icon inline"><use href="#i-heart"/></svg> Support</button>
        </div>
      </div>`;
    $('#emptyTestBtn')?.addEventListener('click', () => setMode('test'));
    $('#emptyMapBtn')?.addEventListener('click', () => setMode('guide'));
    $('#emptySupportBtn')?.addEventListener('click', () => setMode('support'));
    return;
  }

  const control = CONTROL_BY_ID[selected];
  if (!control) { selected = null; return renderInspector(); }
  const b = getBinding(profile, selected);
  const token = control.token ? `<span class="token">${escapeHtml(control.token)}</span> · ` : '';
  const captureHere = capturing && capturing.id === selected;
  const primaryLabel = captureHere && capturing.slot === 'primary'
    ? 'Listening…'
    : b.primary ? inputLabel(b.primary) : 'Not mapped';
  const secondaryLabel = captureHere && capturing.slot === 'secondary'
    ? 'Listening…'
    : b.secondary ? inputLabel(b.secondary) : 'Add key';

  const bindings = control.unmappable ? `
    <div class="inspector-unmappable">${escapeHtml(control.note)}. The button is still highlighted on the model for reference.</div>` : `
    <div class="inspector-bindings">
      <div class="binding-slot">
        <span class="binding-slot-label">${captureHere ? 'Press a key or mouse button' : 'Keyboard / mouse'}</span>
        <button class="binding-key ${!b.primary ? 'is-empty' : ''} ${captureHere && capturing.slot === 'primary' ? 'is-capturing' : ''}" data-slot="primary">
          <span>${escapeHtml(primaryLabel)}</span><svg class="icon"><use href="#i-chevron"/></svg>
        </button>
      </div>
      <span class="binding-divider">+</span>
      <div class="binding-slot">
        <span class="binding-slot-label">Also</span>
        <button class="binding-key ${!b.secondary ? 'is-empty' : ''} ${captureHere && capturing.slot === 'secondary' ? 'is-capturing' : ''}" data-slot="secondary">
          <span>${escapeHtml(secondaryLabel)}</span><svg class="icon"><use href="#i-chevron"/></svg>
        </button>
      </div>
      ${captureHere ? `<div class="binding-capture-hint">Esc cancels · Backspace clears</div>` : ''}
    </div>`;

  els.inspectorBody.innerHTML = `
    <div class="inspector-selected">
      <div class="inspector-control">
        <div class="inspector-icon">${controlIcon(control.id)}</div>
        <div>
          <div class="inspector-title">${escapeHtml(control.label)}</div>
          <div class="inspector-sub">${token}${escapeHtml(control.note)}</div>
        </div>
      </div>
      ${stickPadHtml(control)}
      ${bindings}
      <div class="inspector-actions">
        ${control.unmappable ? '' : `<button class="btn btn-ghost" data-action="reset"><svg class="icon"><use href="#i-reset"/></svg><span>Reset</span></button>`}
        <button class="icon-btn inspector-close" data-action="close" title="Close" aria-label="Close control editor"><svg class="icon"><use href="#i-close"/></svg></button>
      </div>
    </div>`;

  $$('.binding-key', els.inspectorBody).forEach(btn => {
    btn.addEventListener('click', () => startCapture(selected, btn.dataset.slot));
  });
  $('[data-action="reset"]', els.inspectorBody)?.addEventListener('click', () => {
    commitProfile(resetBinding(profile, selected));
    scheduleTuningApply();
    toast(`${control.label} reset to the GTA VI preset.`, 'success');
  });
  $('[data-action="close"]', els.inspectorBody)?.addEventListener('click', () => selectControl(null));
  wireStickControls();
}

/* ---------- capture ---------- */

function startCapture(id, slot) {
  const control = CONTROL_BY_ID[id];
  if (!control || control.unmappable) return;
  capturing = { id, slot };
  renderInspector();
  toast(`Press any key or mouse button for ${control.label}. Esc cancels, Backspace clears.`, 'info', 3200);
}

function endCapture() {
  capturing = null;
  renderInspector();
}

/* Camera and control hotkeys use their own capture mode so they never touch
   the controller binding map. */
function startTuningCapture(key) {
  const field = HOTKEY_FIELDS[key];
  if (!field) return;
  tuningCapture = key;
  renderTuning();
  toast(`Press a ${field.mouse ? 'key or mouse button' : 'keyboard key'} for ${field.label}. Esc cancels.`, 'info', 3200);
}

function cancelTuningCapture(silent = false) {
  if (!tuningCapture) return;
  tuningCapture = null;
  renderTuning();
  if (!silent) toast('Capture cancelled.', 'info', 1600);
}

function applyTuningToken(token) {
  const key = tuningCapture;
  const field = HOTKEY_FIELDS[key];
  if (!field) return;
  if (!token) {
    toast('That key is not supported by MyInput.', 'warning');
    return;
  }
  if (isMouseInput(token) && !field.mouse) {
    toast(`${field.label} must be a keyboard key.`, 'warning', 2600);
    return;
  }
  const reserved = reservedInputs(profile);
  const pauseFallback = key === 'enableToggleInput' && token === 'Pause';
  if (!pauseFallback && reserved.has(token) && token !== profile.settings[key]) {
    toast(`${inputLabel(token, true)} is already used for “${reserved.get(token)}”.`, 'warning', 4200);
    return;
  }
  const owner = findInputOwner(profile, token);
  if (owner) {
    toast(`${inputLabel(token, true)} is already mapped to ${CONTROL_BY_ID[owner.id]?.label || 'a controller button'}.`, 'warning', 4200);
    return;
  }
  profile.settings[key] = token;
  tuningCapture = null;
  commitProfile(profile);
  scheduleTuningApply();
  toast(`${field.label} → ${inputLabel(token, true)}`, 'success', 2400);
}

function applyCapturedToken(token) {
  if (!capturing) return;
  const { id, slot } = capturing;
  const result = assignBinding(profile, id, slot, token);
  if (result.error) {
    toast(result.error, 'warning', 4200);
    return;
  }
  const moved = result.movedFrom ? CONTROL_BY_ID[result.movedFrom]?.label : null;
  capturing = null;
  commitProfile(result.profile);
  scheduleProfileSave();
  /* Write the MyInput profile immediately, like camera tuning and hotkey
     edits. AutoReload then applies the new bindings when the stream is
     focused, so the game reflects them without a manual Save. */
  scheduleTuningApply();
  const control = CONTROL_BY_ID[id];
  if (moved) toast(`${inputLabel(token, true)} moved from ${moved} to ${control.label}.`, 'warning', 3400);
  else toast(`${control.label} → ${inputLabel(token, true)}`, 'success', 2400);
}

function clearCapturedBinding() {
  if (!capturing) return;
  const { id } = capturing;
  capturing = null;
  commitProfile(clearBinding(profile, id));
  scheduleProfileSave();
  scheduleTuningApply();
  toast(`${CONTROL_BY_ID[id].label} cleared.`, 'info', 2200);
}

function onCaptureKey(e) {
  if (tuningCapture) {
    e.preventDefault();
    e.stopImmediatePropagation();
    if (e.repeat) return;
    if (e.code === 'Escape') { cancelTuningCapture(); return; }
    const token = inputFromCode(e.code);
    if (!token) { toast('That key is not supported by MyInput.', 'warning'); return; }
    applyTuningToken(token);
    return;
  }
  if (!capturing) return;
  e.preventDefault();
  e.stopImmediatePropagation();
  if (e.repeat) return;
  if (e.code === 'Escape') { endCapture(); toast('Capture cancelled.', 'info', 1600); return; }
  if (e.code === 'Backspace' || e.code === 'Delete') { clearCapturedBinding(); return; }
  const token = inputFromCode(e.code);
  if (!token) { toast('That key is not supported by MyInput.', 'warning'); return; }
  applyCapturedToken(token);
}

function onCaptureMouse(e) {
  if (tuningCapture) {
    e.preventDefault();
    e.stopImmediatePropagation();
    const field = HOTKEY_FIELDS[tuningCapture];
    if (!field?.mouse) {
      toast(`${field?.label || 'This hotkey'} must be a keyboard key. Esc cancels.`, 'warning', 2200);
      return;
    }
    const token = inputFromMouseButton(e.button);
    if (!token) { toast('That mouse button is not supported by MyInput.', 'warning'); return; }
    applyTuningToken(token);
    return;
  }
  if (!capturing) return;
  e.preventDefault();
  e.stopImmediatePropagation();
  const token = inputFromMouseButton(e.button);
  if (!token) { toast('That mouse button is not supported by MyInput.', 'warning'); return; }
  applyCapturedToken(token);
}

function onCaptureContext(e) {
  if (capturing || tuningCapture) e.preventDefault();
}

/* ---------- rendering: profile, setup, guide ---------- */

function renderProfile() {
  const mapped = countMapped(profile);
  const meta = `${profile.profileName}.ini · ${mapped} of ${CONTROLS.length} mapped`;
  const initials = profileInitials(profile.displayName);
  if (els.profilePickerName) els.profilePickerName.textContent = profile.displayName || 'Untitled profile';
  if (els.profilePickerMeta) els.profilePickerMeta.textContent = meta;
  if (els.profilePickerAvatar) {
    els.profilePickerAvatar.textContent = initials;
    els.profilePickerAvatar.style.setProperty('--avatar-hue', String(avatarHue(library?.activeId || profile.profileName)));
  }
  if (els.mapDetailsFile) els.mapDetailsFile.textContent = `${profile.profileName}.ini`;
  if (els.mapDetailsActive) els.mapDetailsActive.textContent = profile.displayName || 'Untitled profile';
  if (els.setupActiveName) els.setupActiveName.textContent = profile.displayName || 'Untitled profile';
  if (els.setupActiveFile) els.setupActiveFile.textContent = meta;
  els.themeLabel.textContent = (THEMES.find(t => t.id === profile.appearance.theme) || THEMES[0]).name;
  els.preciseKeyLabel.textContent = inputLabel(profile.settings.preciseInput);
  if (els.freezeKeyLabel) els.freezeKeyLabel.textContent = inputLabel(profile.settings.freezeInput);
  if (els.freezeKeyGuide) els.freezeKeyGuide.textContent = inputLabel(profile.settings.freezeInput);
  els.walkKeyLabel.textContent = inputLabel(profile.settings.walkModifierInput);
  els.driveKeyLabel.textContent = inputLabel(profile.settings.driveToggleInput);
  els.enableKeyLabel.textContent = inputLabel(profile.settings.enableToggleInput);
  if (els.vehicleKeyLabel) els.vehicleKeyLabel.textContent = inputLabel(profile.settings.vehicleToggleInput);
  if (els.vehicleExitOnInteract) els.vehicleExitOnInteract.checked = !!profile.settings.vehicleExitOnInteract;
  if (els.vehicleBeep) els.vehicleBeep.checked = !!profile.settings.vehicleBeep;
  renderVehicleButtons();
  renderTuning();
  renderCallouts();
  renderInspector();
  renderProfileSummary();
  renderProfileMenu();
  updateLaunchChecks();
}

function renderTuning() {
  const s = profile.settings;
  const setRange = (el, value) => { if (document.activeElement !== el) el.value = String(value); };
  setRange(els.aimSpeed, s.aimSpeed);
  setRange(els.maxSpeed, s.maxSpeed);
  setRange(els.preciseSensitivity, s.preciseSensitivity);
  setRange(els.responseExponent, s.responseExponent);
  setRange(els.smoothing, s.smoothing);
  setRange(els.deadzone, s.deadzone);
  setRange(els.stickFloor, s.stickFloor);
  setRange(els.walkStrength, s.walkStrength);
  els.aimSpeedOut.textContent = Number(s.aimSpeed).toFixed(2) + '×';
  els.maxSpeedOut.textContent = String(Math.round(Number(s.maxSpeed))) + ' counts/s';
  els.preciseSensitivityOut.textContent = Number(s.preciseSensitivity).toFixed(2);
  els.responseExponentOut.textContent = Number(s.responseExponent).toFixed(2);
  els.smoothingOut.textContent = Math.round(Number(s.smoothing)) + ' ms';
  els.deadzoneOut.textContent = String(Math.round(Number(s.deadzone)));
  els.stickFloorOut.textContent = Number(s.stickFloor).toFixed(2);
  els.walkStrengthOut.textContent = Number(s.walkStrength).toFixed(2);
  if (els.invertY && document.activeElement !== els.invertY) els.invertY.checked = !!s.invertY;
  const setHotkey = (key, labelEl, btnEl) => {
    if (labelEl) labelEl.textContent = tuningCapture === key ? 'Press…' : inputLabel(s[key]);
    if (btnEl) btnEl.classList.toggle('is-capturing', tuningCapture === key);
  };
  setHotkey('preciseInput', els.preciseKeyLabel, els.preciseKeyBtn);
  setHotkey('freezeInput', els.freezeKeyLabel, els.freezeKeyBtn);
  setHotkey('vehicleToggleInput', els.vehicleKeyLabel, els.vehicleKeyBtn);
  setHotkey('walkModifierInput', els.walkKeyLabel, els.walkKeyBtn);
  setHotkey('driveToggleInput', els.driveKeyLabel, els.driveKeyBtn);
  setHotkey('enableToggleInput', els.enableKeyLabel, els.enableKeyBtn);
  if (els.vehicleExitOnInteract && document.activeElement !== els.vehicleExitOnInteract) {
    els.vehicleExitOnInteract.checked = !!s.vehicleExitOnInteract;
  }
  if (els.vehicleBeep && document.activeElement !== els.vehicleBeep) {
    els.vehicleBeep.checked = !!s.vehicleBeep;
  }
  renderVehicleButtons();
  $$('[data-hotkey]').forEach(el => {
    const key = el.dataset.hotkey;
    const token = key === 'touchpad' ? getBinding(profile, 'touchpad').primary : s[key];
    el.textContent = inputLabel(token);
  });
  $$('.segmented [data-chiaki-audio]').forEach(btn => {
    btn.classList.toggle('is-active', btn.dataset.chiakiAudio === profile.chiaki.audioVideo);
  });
  $$('.segmented [data-keymap-mode]').forEach(btn => {
    btn.classList.toggle('is-active', btn.dataset.keymapMode === profile.chiaki.mode);
  });
  $$('.segmented [data-chiaki-cursor]').forEach(btn => {
    btn.classList.toggle('is-active', (btn.dataset.chiakiCursor === 'hide') === !!profile.chiaki.hideCursor);
  });
  $$('.segmented [data-stream-quality]').forEach(btn => {
    btn.classList.toggle('is-active', btn.dataset.streamQuality === profile.chiaki.quality);
  });
  els.keymapHint.textContent = profile.chiaki.mode === 'clean'
    ? 'Clean keeps only the chiaki-owned PS and Touchpad keys active, so chiaki-ng cannot double-fire keys MyInput already consumes.'
    : 'F-key spares keep chiaki-ng’s L1/L2/R1/R2 and system buttons on F1–F7 and F10–F11; PS and Touchpad always use their profile keys.';
  renderTestHotkeys();
}

/* Vehicle-mode mouse buttons are controller controls, not input tokens:
   the plugin already owns the raw mouse buttons, so the app only picks the
   controller output each one drives while the mode is on. */
function renderVehicleButtons() {
  const options = '<option value="none">None</option>' +
    VEHICLE_BUTTON_IDS
      .map(id => `<option value="${id}">${escapeHtml(CONTROL_BY_ID[id].label)}</option>`)
      .join('');
  for (const [el, key] of [
    [els.vehicleLeftButton, 'vehicleLeftButton'],
    [els.vehicleRightButton, 'vehicleRightButton'],
  ]) {
    if (!el) continue;
    if (!el.dataset.populated) {
      el.innerHTML = options;
      el.dataset.populated = '1';
    }
    const value = profile.settings[key];
    el.value = value === 'none' || CONTROL_BY_ID[value] ? value : 'none';
  }
}

function renderSetup() {
  if (els.setupActiveName) els.setupActiveName.textContent = profile.displayName || 'Untitled profile';  if (els.setupActiveFile) {
    els.setupActiveFile.textContent = `${profile.profileName}.ini · ${countMapped(profile)} of ${CONTROLS.length} mapped`;
  }
  renderTuning();
  renderProfileSummary();
  updateLaunchChecks();
}

function renderProfileSummary() {
  const plan = generateChiakiPlan(profile);
  const touchpad = getBinding(profile, 'touchpad').primary;
  const rows = [
    ['Controls mapped', `${countMapped(profile)} / ${CONTROLS.length}`],
    ['Touchpad key', touchpad ? inputLabel(touchpad, true) : 'Not mapped'],
    ['chiaki keymap', profile.chiaki.mode === 'clean' ? 'Clean (PS + touchpad)' : 'F-key spares'],
    ['Stream', profile.chiaki.audioVideo === 'full' ? 'Audio + video' : 'Controls-only'],
    ['Stream quality', (STREAM_PRESETS[profile.chiaki.quality] || STREAM_PRESETS['1080p60']).label],
    ['Stream cursor', profile.chiaki.hideCursor ? 'Hidden' : 'Visible'],
    ['Aim response', `${Number(profile.settings.aimSpeed).toFixed(2)}× speed · ${Number(profile.settings.responseExponent).toFixed(2)} curve · ${Number(profile.settings.stickFloor).toFixed(2)} floor · ${Math.round(Number(profile.settings.smoothing))} ms smoothing`],
  ];
  els.profileSummary.innerHTML = rows.map(([k, v]) => `<div class="summary-row"><span>${escapeHtml(k)}</span><span>${escapeHtml(v)}</span></div>`).join('');
  els.restoreChiakiBtn.disabled = !(bridge.state?.backupAvailable || ui.registryApplied);
  return plan;
}

function updateLaunchChecks() {
  const detected = bridge.detected || {};
  const checks = {
    myinput: !!(detected.myinput?.exists || (!bridge.available && ui.paths.myinput)),
    plugin: !bridge.available ? true : !!detected.plugin?.current,
    chiaki: !!(detected.chiaki?.exists || (!bridge.available && ui.paths.chiaki)),
    config: !!ui.savedSignature && ui.savedSignature === profileSignature(),
    registry: !!ui.registryApplied,
  };
  for (const row of $$('.check-row')) {
    row.classList.toggle('is-ok', !!checks[row.dataset.check]);
  }
  const running = !!bridge.chiakiRunning;
  els.launchNote.innerHTML = running
    ? '<span class="status-dot" style="background:var(--warning)"></span><span>chiaki-ng is running. Close it before applying or launching.</span>'
    : '<span class="status-dot"></span><span>Close chiaki-ng before launching. It writes its settings back on exit.</span>';
  els.launchBtn.disabled = running;
  els.launchBtn.title = running ? 'Close chiaki-ng first' : '';
}

/* ---------- profile library UI ---------- */

function formatProfileUpdated(iso) {
  const then = new Date(iso).getTime();
  if (!Number.isFinite(then)) return 'Edited recently';
  const diff = Date.now() - then;
  if (diff < 60000) return 'Edited just now';
  if (diff < 3600000) return `Edited ${Math.floor(diff / 60000)}m ago`;
  if (diff < 86400000) return `Edited ${Math.floor(diff / 3600000)}h ago`;
  if (diff < 604800000) return `Edited ${Math.floor(diff / 86400000)}d ago`;
  return `Edited ${new Date(then).toLocaleDateString()}`;
}

function renderProfileMenu() {
  if (!els.profileMenuList || !library) return;
  if (els.profileMenuCount) {
    els.profileMenuCount.textContent = `${library.profiles.length} profile${library.profiles.length === 1 ? '' : 's'}`;
  }
  els.profileMenuList.innerHTML = library.profiles.map(entry => {
    const p = entry.data;
    const active = entry.id === library.activeId;
    const mapped = countMapped(p);
    return `
      <button type="button" role="option" aria-selected="${active}" class="profile-menu-item${active ? ' is-active' : ''}" data-profile-id="${escapeHtml(entry.id)}">
        <span class="profile-avatar is-sm" style="--avatar-hue:${avatarHue(entry.id)}">${escapeHtml(profileInitials(p.displayName))}</span>
        <span class="profile-menu-copy">
          <b>${escapeHtml(p.displayName)}</b>
          <small>${escapeHtml(p.profileName)}.ini · ${mapped} of ${CONTROLS.length} mapped</small>
        </span>
        <span class="profile-menu-check">${active ? '<svg class="icon"><use href="#i-check"/></svg>' : ''}</span>
      </button>`;
  }).join('');
}

function renderProfilesView() {
  if (!els.profileGrid || !library) return;
  const cards = library.profiles.map(entry => {
    const p = entry.data;
    const active = entry.id === library.activeId;
    const mapped = countMapped(p);
    const touchpad = getBinding(p, 'touchpad').primary;
    const deleteDisabled = library.profiles.length <= 1;
    const meta = `${formatProfileUpdated(entry.updatedAt)}${touchpad ? ` · Touchpad ${escapeHtml(inputLabel(touchpad, true))}` : ' · Touchpad not mapped'}`;
    return `
      <article class="profile-card card${active ? ' is-active' : ''}" style="--avatar-hue:${avatarHue(entry.id)}">
        <div class="profile-card-head">
          <span class="profile-avatar is-lg">${escapeHtml(profileInitials(p.displayName))}</span>
          <div class="profile-card-title">
            <h2>${escapeHtml(p.displayName)}</h2>
            <code>${escapeHtml(p.profileName)}.ini</code>
          </div>
          ${active ? '<span class="profile-badge">Active</span>' : ''}
        </div>
        <div class="profile-card-meta">${meta}</div>
        <div class="profile-card-stats">
          <div><b>${mapped}/${CONTROLS.length}</b><span>mapped</span></div>
          <div><b>${Number(p.settings.aimSpeed).toFixed(2)}×</b><span>aim speed</span></div>
          <div><b>${Math.round(Number(p.settings.smoothing))} ms</b><span>smoothing</span></div>
          <div><b>${p.chiaki.mode === 'clean' ? 'Clean' : 'Spares'}</b><span>keymap</span></div>
        </div>
        <div class="profile-card-actions">
          ${active
            ? `<button class="btn btn-primary btn-small" data-profile-action="open" data-profile-id="${escapeHtml(entry.id)}"><svg class="icon"><use href="#i-map"/></svg><span>Open Map</span></button>`
            : `<button class="btn btn-primary btn-small" data-profile-action="activate" data-profile-id="${escapeHtml(entry.id)}"><svg class="icon"><use href="#i-check"/></svg><span>Activate</span></button>`}
          <div class="profile-card-tools">
            <button class="icon-btn" data-profile-action="duplicate" data-profile-id="${escapeHtml(entry.id)}" title="Duplicate profile" aria-label="Duplicate ${escapeHtml(p.displayName)}"><svg class="icon"><use href="#i-copy"/></svg></button>
            <button class="icon-btn" data-profile-action="export" data-profile-id="${escapeHtml(entry.id)}" title="Export JSON" aria-label="Export ${escapeHtml(p.displayName)}"><svg class="icon"><use href="#i-export"/></svg></button>
            <button class="icon-btn" data-profile-action="rename" data-profile-id="${escapeHtml(entry.id)}" title="Rename profile" aria-label="Rename ${escapeHtml(p.displayName)}"><svg class="icon"><use href="#i-pencil"/></svg></button>
            <button class="icon-btn is-danger" data-profile-action="delete" data-profile-id="${escapeHtml(entry.id)}" title="${deleteDisabled ? 'Keep at least one profile' : 'Delete profile'}" aria-label="Delete ${escapeHtml(p.displayName)}" ${deleteDisabled ? 'disabled' : ''}><svg class="icon"><use href="#i-trash"/></svg></button>
          </div>
        </div>
      </article>`;
  });
  cards.push(`
    <button type="button" class="profile-card profile-card-new" data-profile-action="new">
      <span class="profile-new-mark"><svg class="icon"><use href="#i-plus"/></svg></span>
      <b>Create another profile</b>
      <small>Start from the GTA VI defaults, then tune it on the Map tab.</small>
    </button>`);
  els.profileGrid.innerHTML = cards.join('');
}

function setProfileMenuOpen(open) {
  if (!els.profileMenu || !els.profilePickerBtn) return;
  els.profileMenu.hidden = !open;
  els.profilePickerBtn.classList.toggle('is-open', open);
  els.profilePickerBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
  if (open) renderProfileMenu();
}

function closeProfileMenu() {
  setProfileMenuOpen(false);
}

function applyActiveEntry(entry) {
  profile = entry.data;
  selected = null;
  hovered = null;
  if (capturing) endCapture();
  if (tuningCapture) cancelTuningCapture(true);
  if (stickHold) releaseStickHold();
  if (triggerHold) releaseTriggerHold();
  if (viewer) viewer.setSelected(null);
  ui.savedSignature = entry.savedSignature || '';
  ui.savedPath = entry.savedPath || '';
  ui.registryApplied = !!entry.registryApplied;
  mappingsEnabled = !profile.settings.startDisabled;
  saveUiLocal();
  renderProfile();
  renderSetup();
  renderProfilesView();
  updateTuningSaveState();
  if (viewer) viewer.setTheme(profile.appearance.theme);
  syncStateToBridge();
}

async function activateProfile(id, { silent = false } = {}) {
  if (!library) return false;
  const entry = getProfileEntry(library, id);
  if (!entry) return false;
  if (library.activeId === id) {
    closeProfileMenu();
    return true;
  }
  if (profileSwitchBusy) return false;
  profileSwitchBusy = true;
  try {
    flushPendingProfileWrites();
    /* Finish the outgoing profile's queued .ini write before switching so a
       fast slider edit followed by a click cannot land in the wrong file. */
    if (tuningSaveTimer) {
      clearTimeout(tuningSaveTimer);
      tuningSaveTimer = 0;
      await runTuningApply();
    }
    library.activeId = id;
    saveProfileLibrary(library);
    closeProfileMenu();
    applyActiveEntry(entry);
    if (!silent) toast(`Applied “${entry.data.displayName}”.`, 'success', 2800);
    return true;
  } finally {
    profileSwitchBusy = false;
  }
}

function openProfileDialog(mode, id = null) {
  if (!els.profileDialog || !library) return;
  const entry = id ? getProfileEntry(library, id) : null;
  if (mode !== 'new' && !entry) return;
  profileDialogState = { mode, id, fileDirty: mode !== 'new' };
  const deleting = mode === 'delete';
  const renaming = mode === 'rename';

  els.profileDialogTitle.textContent = deleting ? 'Delete profile' : renaming ? 'Rename profile' : 'New profile';
  els.profileDialogDesc.textContent = deleting
    ? 'This removes the profile from this PC. Exported JSON copies are not affected.'
    : renaming
      ? 'The display name appears in the switcher; the file name is used for the MyInput .ini.'
      : 'Start from the built-in GTA VI mappings, then personalise it on the Map tab.';
  els.profileDialogField.hidden = deleting;
  els.profileDialogNotice.hidden = renaming;
  els.profileDialogNotice.classList.toggle('notice-danger', deleting);
  els.profileDialogNotice.classList.toggle('notice-soft', !deleting);
  if (deleting) {
    els.profileDialogNotice.innerHTML = `<svg class="icon"><use href="#i-alert"/></svg><span>Delete <b>${escapeHtml(entry.data.displayName)}</b> (<code>${escapeHtml(entry.data.profileName)}.ini</code>)? You cannot undo this.</span>`;
    els.profileDialogConfirm.textContent = 'Delete profile';
    els.profileDialogConfirm.classList.add('btn-danger');
    els.profileDialogConfirm.classList.remove('btn-primary');
  } else {
    if (!renaming) {
      els.profileDialogNotice.innerHTML = '<svg class="icon"><use href="#i-info"/></svg><span>The GTA VI default is a starting point. Every mapping, hotkey and tuning value can be changed.</span>';
    }
    els.profileDisplayInput.value = renaming ? entry.data.displayName : 'New profile';
    els.profileFileInput.value = renaming ? entry.data.profileName : 'new-profile';
    els.profileFilePreview.textContent = previewProfileName(library, els.profileFileInput.value, renaming ? entry.id : null) + '.ini';
    els.profileDialogConfirm.textContent = renaming ? 'Save changes' : 'Create profile';
    els.profileDialogConfirm.classList.remove('btn-danger');
    els.profileDialogConfirm.classList.add('btn-primary');
  }
  els.profileDialogConfirm.disabled = false;
  els.profileDialog.hidden = false;
  document.body.classList.add('is-modal');
  if (deleting) {
    els.profileDialogConfirm.focus();
  } else {
    els.profileDisplayInput.focus();
    els.profileDisplayInput.select();
  }
}

function closeProfileDialog() {
  if (!els.profileDialog) return;
  els.profileDialog.hidden = true;
  document.body.classList.remove('is-modal');
  profileDialogState = { mode: 'new', id: null, fileDirty: false };
}

function updateProfileDialogPreview() {
  if (!library || els.profileDialogField.hidden) return;
  const source = profileDialogState.fileDirty
    ? els.profileFileInput.value
    : els.profileDisplayInput.value;
  const name = previewProfileName(library, source, profileDialogState.id);
  /* Keep the file field honest: it shows the exact slug that will be written,
     not the display name with spaces and capitals. */
  if (!profileDialogState.fileDirty) els.profileFileInput.value = name;
  els.profileFilePreview.textContent = `${name}.ini`;
  els.profileDialogConfirm.disabled = !els.profileDisplayInput.value.trim() || !els.profileFileInput.value.trim();
}

async function confirmProfileDialog() {
  if (!library) return;
  const { mode, id } = profileDialogState;
  if (mode === 'delete') {
    const entry = getProfileEntry(library, id);
    if (!entry) { closeProfileDialog(); return; }
    const wasActive = library.activeId === id;
    if (!deleteProfileEntry(library, id)) {
      toast('Keep at least one profile in the library.', 'warning', 3200);
      return;
    }
    closeProfileDialog();
    if (wasActive) {
      const next = getActiveProfileEntry(library);
      if (next) applyActiveEntry(next);
    }
    renderProfilesView();
    renderProfileMenu();
    saveUiLocal();
    toast(`Deleted “${entry.data.displayName}”.`, 'info', 3000);
    return;
  }

  const displayName = els.profileDisplayInput.value.trim();
  const fileName = els.profileFileInput.value.trim();
  if (!displayName || !fileName) return;

  if (mode === 'rename') {
    const entry = renameProfileEntry(library, id, { displayName, profileName: fileName });
    if (!entry) return;
    closeProfileDialog();
    if (library.activeId === entry.id) {
      profile = entry.data;
      markConfigDirty();
      renderProfile();
      renderSetup();
      updateTuningSaveState();
    }
    renderProfilesView();
    renderProfileMenu();
    saveUiLocal();
    toast(`Renamed to “${entry.data.displayName}”. Save the profile to write the new .ini name.`, 'success', 4200);
    return;
  }

  const data = createDefaultProfile();
  data.displayName = displayName;
  data.profileName = fileName;
  const entry = addProfileEntry(library, data);
  closeProfileDialog();
  await activateProfile(entry.id, { silent: true });
  renderProfilesView();
  toast(`Created “${entry.data.displayName}”. It is now the active profile.`, 'success', 4000);
}

function scrollToMapDetails() {
  els.mapDetails?.scrollIntoView({ behavior: 'smooth', block: 'start' });
}

function scrollMapToTop() {
  els.workspace.scrollTo({ top: 0, behavior: 'smooth' });
}

async function applyActiveProfile() {
  flushPendingProfileWrites();
  const quiet = bridge.available;
  const ok = await saveConfig({ quiet });
  if (!ok) return;
  updateTuningSaveState();
  if (bridge.available) toast(`Applied “${profile.displayName}” to MyInput.`, 'success', 3200);
}

async function exportProfileEntry(entry) {
  if (!entry) return;
  const content = exportProfile(entry.data);
  const name = `${entry.data.profileName}-dualsense-profile.json`;
  if (bridge.available) {
    try {
      const data = await api('/api/export', { content, suggestedName: name });
      if (!data.canceled) toast(`Exported “${entry.data.displayName}”${data.path ? ' to ' + data.path : ''}.`, 'success', 4000);
      return;
    } catch (err) {
      toast(err.message, 'error');
      return;
    }
  }
  downloadText(name, content, 'application/json');
  toast('Profile JSON downloaded.', 'success');
}

async function handleProfileAction(action, id) {
  if (action === 'new') {
    openProfileDialog('new');
    return;
  }
  const entry = getProfileEntry(library, id);
  if (!entry) return;
  if (action === 'open') {
    setMode('map');
    return;
  }
  if (action === 'activate') {
    await activateProfile(id);
    return;
  }
  if (action === 'duplicate') {
    flushPendingProfileWrites();
    const copy = duplicateProfileEntry(library, id);
    if (!copy) return;
    renderProfilesView();
    renderProfileMenu();
    toast(`Duplicated as “${copy.data.displayName}”.`, 'success', 3400);
    return;
  }
  if (action === 'export') {
    await exportProfileEntry(entry);
    return;
  }
  if (action === 'rename') {
    openProfileDialog('rename', id);
    return;
  }
  if (action === 'delete') {
    if (library.profiles.length <= 1) {
      toast('Keep at least one profile in the library.', 'warning', 3200);
      return;
    }
    openProfileDialog('delete', id);
  }
}

/* ---------- modes ---------- */

function setMode(next, force = false) {
  if (!force && mode === next) return;
  if (!['map', 'profiles', 'test', 'setup', 'guide', 'support'].includes(next)) return;
  if (capturing) endCapture();
  if (tuningCapture) cancelTuningCapture(true);
  if (stickHold) releaseStickHold();
  if (triggerHold) releaseTriggerHold();
  closeProfileMenu();
  mode = next;
  sequenceRun++;
  els.workspace.className = `workspace mode-${mode}`;
  $$('.mode-tab').forEach(tab => {
    const active = tab.dataset.mode === mode;
    tab.classList.toggle('is-active', active);
    if (active) tab.setAttribute('aria-current', 'page');
    else tab.removeAttribute('aria-current');
  });
  const pageMode = mode === 'setup' || mode === 'guide' || mode === 'support' || mode === 'profiles';
  els.stageView.hidden = pageMode;
  els.profilesView.hidden = mode !== 'profiles';
  els.setupView.hidden = mode !== 'setup';
  els.guideView.hidden = mode !== 'guide';
  els.supportView.hidden = mode !== 'support';
  els.testPanel.hidden = mode !== 'test';
  els.testModeBar.hidden = mode !== 'test';
  if (mode !== 'map') els.workspace.scrollTop = 0;
  syncViewerPicking();
  if (mode === 'test') {
    if (selected) selectControl(null);
    resetTestDisplay();
    refreshMappingsState();
    if (viewer) viewer.setActive(true);
    requestAnimationFrame(() => {
      if (!viewer) return;
      viewer.setActive(true);
      viewer.resetView();
    });
  } else if (mode === 'map') {
    els.workspace.scrollTop = 0;
    if (viewer) viewer.setActive(true);
    requestAnimationFrame(() => {
      refreshLabelRects();
      updateConnectors();
    });
  } else {
    if (viewer) viewer.setActive(false);
    const page = mode === 'profiles'
      ? els.profilesView
      : mode === 'setup'
        ? els.setupView
        : mode === 'guide'
          ? els.guideView
          : els.supportView;
    if (mode === 'profiles') renderProfilesView();
    if (page) page.scrollTop = 0;
  }
  els.modeChipText.textContent = mode === 'map'
    ? 'Map mode'
    : mode === 'profiles'
      ? 'Profiles'
      : mode === 'test'
        ? 'Test mode'
        : mode === 'setup'
          ? 'Setup'
          : mode === 'guide'
            ? 'Guide'
            : 'Support';
  updateTuningSaveState();
  renderTestHotkeys();
}

/* ---------- deep links between Guide and Setup ---------- */

const HOTKEY_SETUP_BUTTONS = {
  enableToggleInput: 'enableKeyBtn',
  driveToggleInput: 'driveKeyBtn',
  preciseInput: 'preciseKeyBtn',
  freezeInput: 'freezeKeyBtn',
  vehicleToggleInput: 'vehicleKeyBtn',
  walkModifierInput: 'walkKeyBtn',
};

function pulseOnce(el, cls = 'is-highlight', ms = 1700) {
  if (!el) return;
  el.classList.remove(cls);
  void el.offsetWidth;
  el.classList.add(cls);
  setTimeout(() => el.classList.remove(cls), ms);
}

/* Guide hotkeys navigate to the control that edits them, so the user does
   not have to hunt through the profile details. */
function openHotkeySetting(key) {
  if (key === 'touchpad') {
    if (mode !== 'map') setMode('map');
    selectControl('touchpad');
    return;
  }
  const id = HOTKEY_SETUP_BUTTONS[key];
  const btn = id ? document.getElementById(id) : null;
  if (!btn) return;
  if (mode !== 'map') setMode('map');
  setTimeout(() => {
    btn.scrollIntoView({ behavior: 'smooth', block: 'center' });
    setTimeout(() => {
      pulseOnce(btn);
      try { btn.focus({ preventScroll: true }); } catch { btn.focus(); }
    }, 300);
  }, 60);
}

/* ---------- test modes ---------- */

function testSendToken(control) {
  if (!control || control.unmappable) return null;
  /* chiaki-owned controls (touchpad) have no MyInput token: chiaki-ng
     "sends" the PC key they are bound to, so forwarding that key
     reproduces the press exactly. */
  if (control.chiaki) {
    const key = getBinding(profile, control.id).primary;
    return key && !isMouseInput(key) ? key : null;
  }
  return bindingTokens(profile, control.id)[0] || null;
}

function syncViewerPicking() {
  if (!viewer) return;
  viewer.setPickEnabled(mode === 'map' || (mode === 'test' && testMode === 'send'));
  viewer.setStickDragEnabled(mode === 'test' && testMode === 'send');
  viewer.setTriggerHoldEnabled(mode === 'test' && testMode === 'send');
  viewer.setHoverHighlightEnabled(!(mode === 'test' && testMode === 'send'));
}

function setTestMode(next) {
  if (!['echo', 'send'].includes(next)) return;
  if (stickHold) releaseStickHold();
  if (triggerHold) releaseTriggerHold();
  testMode = next;
  els.testPanel.dataset.mode = next;
  els.testSendBtn.classList.toggle('is-active', next === 'send');
  els.testSendBtn.setAttribute('aria-pressed', next === 'send' ? 'true' : 'false');
  els.testEchoBtn.classList.toggle('is-active', next === 'echo');
  els.testEchoBtn.setAttribute('aria-pressed', next === 'echo' ? 'true' : 'false');
  els.testModeLabel.textContent = next === 'echo' ? 'Key echo' : 'Send a control';
  els.testHeading.textContent = next === 'echo' ? 'Press any key or mouse button' : 'Click a controller button';
  els.testHint.textContent = next === 'echo'
    ? 'Your mapping is translated in real time. Nothing is sent to the console from here.'
    : 'Click a button on the model or a game hotkey below to send it to the PS5 instantly.';
  els.testActionLabel.textContent = next === 'echo' ? 'Play all buttons' : 'Send again';
  els.testTipText.textContent = next === 'echo'
    ? 'Reserved keys show their game action instead of a controller button.'
    : 'Connect to your PS5 from the Setup tab first. Test inputs only reach the console while the stream is connected.';
  resetTestDisplay();
  renderTestHotkeys();
  if (next === 'send') refreshMappingsState();
  syncViewerPicking();
}

/* ---------- viewer ---------- */

function initViewer() {
  try {
    viewer = new ControllerViewer({
      container: els.canvasHost,
      theme: profile.appearance.theme,
      onProgress: (p) => {
        if (p < 0) {
          els.loaderBar.style.width = '36%';
          els.loaderSub.textContent = 'Loading the controller model…';
        } else {
          els.loaderBar.style.width = Math.round(p * 100) + '%';
          els.loaderSub.textContent = `Loading the controller model… ${Math.round(p * 100)}%`;
        }
      },
      onLoadState: (state) => {
        if (state === 'ready') {
          els.viewerLoader.classList.add('is-hidden');
          els.viewerError.hidden = true;
          els.stageFallback.hidden = true;
        }
      },
      onReady: () => {
        els.viewerLoader.classList.add('is-hidden');
        viewer.setTheme(profile.appearance.theme);
        viewer.setSelected(selected);
        viewer.setAutoRotate(ui.autoRotate);
        refreshLabelRects();
        updateConnectors();
        if (new URLSearchParams(location.search).has('capture')) {
          window.__viewer = viewer;
          window.__captureReady = true;
        }
      },
      onError: (message) => {
        els.viewerLoader.classList.add('is-hidden');
        els.viewerErrorText.textContent = message || 'Your browser could not start WebGL. The mapping editor still works.';
        els.viewerError.hidden = false;
        els.stageFallback.hidden = false;
      },
      onHover: (id) => {
        hoverControl(id);
      },
      onPick: (id) => handlePick(id),
      onStickDrag: (info) => onStickDrag(info),
      onTriggerHold: (info) => onTriggerHold(info),
      onRender: () => updateConnectors(),
    });
  } catch (err) {
    console.error(err);
    els.viewerLoader.classList.add('is-hidden');
    els.viewerErrorText.textContent = 'The 3D preview could not start. The mapping editor still works.';
    els.viewerError.hidden = false;
    els.stageFallback.hidden = false;
  }
  viewer?.setAutoRotate(ui.autoRotate);
  els.rotateBtn.classList.toggle('is-active', ui.autoRotate);
  els.rotateBtn.setAttribute('aria-pressed', ui.autoRotate ? 'true' : 'false');
}

function handlePick(id) {
  if (testSendLocked || stickHold) return;
  if (mode === 'test') {
    const control = CONTROL_BY_ID[id];
    if (!control) return;
    if (testMode === 'send') {
      clearTestHighlightTimer();
      clearHotkeyHighlightTimer();
      testSelected = id;
      testSelectedHotkey = null;
      els.testHotkeysRow.querySelectorAll('.test-hotkey-chip.is-selected').forEach(c => c.classList.remove('is-selected'));
      viewer.setSelected(id);
      setTestKey(control.label);
      setTestAssigned(control);
      els.testSequenceBtn.disabled = false;
      els.testSequenceBtn.title = `Send ${control.label} to the PS5 again`;
      sendTestInput();
      return;
    }
    viewer.flash(id, 800);
    showTestControl(control);
    setTestRoute(`<b>${escapeHtml(control.label)}</b> ${control.token ? `· ${escapeHtml(control.token)}` : '· ' + escapeHtml(control.note)}`);
    return;
  }
  selectControl(id);
}

/* ---------- test mode ---------- */

function isTypingTarget(target) {
  if (!target || !(target instanceof Element)) return false;
  return !!target.closest('input, textarea, select, [contenteditable="true"]');
}

function setTestKey(text, { waiting = false, reserved = false } = {}) {
  els.testKey.textContent = text;
  els.testKey.classList.toggle('is-waiting', waiting);
  els.testKey.classList.toggle('is-reserved', reserved);
}

function setTestRoute(html) {
  els.testRoute.innerHTML = html;
}

function setTestAssignedText(spanText, boldHtml) {
  els.testAssigned.hidden = false;
  els.testAssigned.innerHTML = `<span>${escapeHtml(spanText)}</span><b>${boldHtml}</b>`;
}

function setTestAssigned(control) {
  if (!els.testAssigned) return;
  if (!control) {
    els.testAssigned.hidden = true;
    els.testAssigned.textContent = '';
    return;
  }
  const keys = control.unmappable ? [] : bindingTokens(profile, control.id);
  const text = control.unmappable
    ? (control.note || 'Not available')
    : keys.length ? keys.map(k => inputLabel(k, true)).join(' / ') : 'Not mapped';
  setTestAssignedText('Assigned input', escapeHtml(text));
}

function resetTestDisplay() {
  sequenceRun++;
  testSendQueued = false;
  clearTestHighlightTimer();
  clearHotkeyHighlightTimer();
  if (triggerHold) releaseTriggerHold();
  heldInputs.clear();
  renderTestHeld();
  testSelected = null;
  viewer?.setSelected(null);
  testSelectedHotkey = null;
  els.testHotkeysRow.querySelectorAll('.test-hotkey-chip.is-selected').forEach(c => c.classList.remove('is-selected'));
  if (testMode === 'send') {
    setTestKey('Select a control', { waiting: true });
    setTestAssigned(null);
    setTestRoute('Click a controller button or a hotkey chip to send it to the PS5.');
    els.testSequenceBtn.disabled = true;
    els.testSequenceBtn.title = 'Click a button or hotkey first';
    return;
  }
  setTestKey('Waiting for input', { waiting: true });
  setTestAssigned(null);
  setTestRoute('Mapped controls will light up on the model.');
  els.testSequenceBtn.disabled = false;
  els.testSequenceBtn.title = '';
}

function renderTestHeld() {
  els.testHeld.innerHTML = [...heldInputs.entries()]
    .map(([token, id]) => `<span class="mini-key">${escapeHtml(inputLabel(token))} → ${escapeHtml(CONTROL_BY_ID[id]?.label || '?')}</span>`)
    .join('');
}

function showTestControl(control) {
  setTestKey(control.label);
  setTestAssigned(control);
  if (chiakiTestVk(control.id) || control.chiaki || control.id === 'ps') {
    const key = testSendToken(control);
    setTestRoute(key
      ? `<b>${escapeHtml(control.label)}</b> · ${escapeHtml(inputLabel(key, true))} · sent through chiaki-ng`
      : `<b>${escapeHtml(control.label)}</b> · sent through chiaki-ng`);
    return;
  }
  setTestRoute(`<b>${escapeHtml(control.label)}</b> ${control.token ? `· ${escapeHtml(control.token)}` : '· ' + escapeHtml(control.note)}`);
}

function handleTestToken(token, phase = 'down') {
  if (!token) return;
  if (phase === 'up') {
    heldInputs.delete(token);
    renderTestHeld();
    return;
  }
  const reserved = reservedInputs(profile);
  if (reserved.has(token)) {
    setTestKey(inputLabel(token, true), { reserved: true });
    setTestAssigned(null);
    setTestRoute(`Reserved for <b>${escapeHtml(reserved.get(token))}</b> in the game profile.`);
    return;
  }
  const owner = findInputOwner(profile, token);
  if (owner) {
    const control = CONTROL_BY_ID[owner.id];
    heldInputs.set(token, owner.id);
    renderTestHeld();
    viewer?.flash(controlMeshId(owner.id), 900);
    showTestControl(control);
    return;
  }
  setTestKey(inputLabel(token, true));
  setTestAssigned(null);
  setTestRoute('Not mapped to a controller button.');
}

function playTestSequence() {
  if (testMode !== 'echo') return;
  const run = ++sequenceRun;
  heldInputs.clear();
  renderTestHeld();
  const mapped = CONTROLS.filter(c => !c.unmappable && bindingTokens(profile, c.id).length);
  const list = mapped.length ? mapped : CONTROLS;
  (async () => {
    for (const control of list) {
      if (run !== sequenceRun) return;
      viewer?.flash(controlMeshId(control.id), 390);
      setTestKey(control.label);
      setTestAssigned(control);
      const shown = control.token || (control.chiaki ? testSendToken(control) : null) || '';
      setTestRoute(control.unmappable ? 'Not exposed by Remote Play' : `${escapeHtml(shown)}`);
      await new Promise(resolve => setTimeout(resolve, 390));
    }
    if (run !== sequenceRun) return;
    setTestKey('All buttons tested', { waiting: false });
    setTestAssigned(null);
    setTestRoute('Click any control on the model, or press a key to test again.');
  })();
}

/* Re-fetch the stream state so a stream started just now (e.g. from the
   Launch button) passes the guard. Falls back to the cached value if the
   request fails. */
async function refreshStreamState() {
  try {
    const fresh = await api('/api/state');
    if (fresh.chiakiRunning !== undefined) {
      bridge.chiakiRunning = !!fresh.chiakiRunning;
      updateLaunchChecks();
    }
    if (fresh.streamConnected !== undefined) {
      bridge.streamConnected = !!fresh.streamConnected;
      updateLaunchChecks();
    }
  } catch (err) {
  }
}

/* Show a state the app just caused (a sent toggle or a config reload) until
   the probe confirms it. Without this, the pre-change probe value can bounce
   back while the stream hands focus back to the studio. */
function expectMappingsState(enabled, holdMs = 3000) {
  mappingsEnabled = !!enabled;
  if (mappingsLive.available) {
    mappingsPending = {
      revision: mappingsLive.revision,
      until: Date.now() + holdMs,
    };
  } else {
    mappingsPending = null;
  }
  updateMappingState();
}

async function refreshMappingsState() {
  if (!bridge.available) return;
  try {
    const data = await api('/api/mappings-state');
    mappingsLive = {
      available: !!data.available,
      known: !!data.known,
      enabled: !!data.enabled,
      fresh: !!data.fresh,
      foreground: !!data.foreground,
      configured: !!data.configured,
      stale: !!data.stale,
      chiakiRunning: !!data.chiakiRunning,
      revision: Number(data.revision) || 0,
      stateTick: Number(data.stateTick) || 0,
    };

    if (mappingsPending) {
      const confirmed = mappingsLive.known &&
        mappingsLive.revision !== mappingsPending.revision;
      if (confirmed) {
        mappingsPending = null;
        mappingsEnabled = mappingsLive.enabled;
      } else if (Date.now() > mappingsPending.until) {
        mappingsPending = null;
        if (mappingsLive.known) mappingsEnabled = mappingsLive.enabled;
      }
    } else if (mappingsLive.known) {
      mappingsEnabled = mappingsLive.enabled;
    }

    updateMappingState();
  } catch (err) {
  }
}

function stickDirectionControl(stick, dir) {
  return CONTROL_BY_ID[`${stick === 'left' ? 'l' : 'r'}stick_${dir}`] || null;
}

/* Direction changes can arrive faster than the bridge answers. Keep the
   down/up calls in order so the native hold session never gets out of sync. */
function queueStickApi(body) {
  const call = stickApiQueue.then(() => api('/api/send-input', body));
  /* A failed call must not poison the queue for the following release. */
  stickApiQueue = call.catch(() => { });
  return call;
}

function clearTestHighlightTimer() {
  if (!testHighlightTimer) return;
  clearTimeout(testHighlightTimer);
  testHighlightTimer = 0;
}

function scheduleTestHighlightClear(ms = 900) {
  clearTestHighlightTimer();
  testHighlightTimer = setTimeout(() => {
    testHighlightTimer = 0;
    viewer?.setSelected(null);
  }, ms);
}

function clearHotkeyHighlightTimer() {
  if (!hotkeyHighlightTimer) return;
  clearTimeout(hotkeyHighlightTimer);
  hotkeyHighlightTimer = 0;
}

function scheduleHotkeyHighlightClear(ms = 900) {
  clearHotkeyHighlightTimer();
  hotkeyHighlightTimer = setTimeout(() => {
    hotkeyHighlightTimer = 0;
    els.testHotkeysRow.querySelectorAll('.test-hotkey-chip.is-selected')
      .forEach(c => c.classList.remove('is-selected'));
  }, ms);
}

async function releaseStickHold() {
  if (!stickHold) return;
  const held = stickHold;
  stickHold = null;
  els.stage.classList.remove('is-stick-dragging');
  try {
    await queueStickApi({ phase: 'up' });
    setTestRoute(`<b>${escapeHtml(stickDirectionControl(held.stick, held.dir)?.label || 'Stick')}</b> released. Drag the stick again to send another direction.`);
  } catch (err) {
    toast(err.message || 'Could not stop the stick test cleanly.', 'error', 3600);
    setTestRoute('The stick test could not be released cleanly. Try the drag again.');
  }
}

async function releaseTriggerHold() {
  if (!triggerHold) return;
  const held = triggerHold;
  triggerHold = null;
  try {
    await queueStickApi({ phase: 'up' });
    setTestRoute(`<b>${escapeHtml(held.control.label)}</b> released. Hold it again to send more trigger input.`);
    scheduleTestHighlightClear();
  } catch (err) {
    toast(err.message || 'Could not stop the trigger test cleanly.', 'error', 3600);
    setTestRoute('The trigger test could not be released cleanly. Try holding it again.');
  }
}

async function onTriggerHold(info) {
  if (mode !== 'test' || testMode !== 'send') return;
  if (info.phase === 'end') {
    await releaseTriggerHold();
    return;
  }

  const control = info.trigger === 'l2' ? CONTROL_BY_ID.l2
    : info.trigger === 'r2' ? CONTROL_BY_ID.r2 : null;
  if (!control) return;

  try {
    await refreshStreamState();
    if (!bridge.chiakiRunning || !bridge.streamConnected) {
      setTestRoute(bridge.chiakiRunning
        ? 'Connect to your PS5 from the <b>Setup</b> tab first, then hold the trigger.'
        : 'Start the stream from the <b>Setup</b> tab first, then hold the trigger.');
      if (Date.now() - testSendWarningAt > 4000) {
        testSendWarningAt = Date.now();
        toast('Connect to your PS5 first, then hold the trigger.', 'warning', 3600);
      }
      return;
    }

    if (stickHold) await releaseStickHold();
    const vk = chiakiTestVk(control.id);
    if (!vk) throw new Error('That trigger has no reserved test key.');

    triggerHold = { trigger: info.trigger, control, vk };
    const claimed = triggerHold;
    /* A quick pointer-down/up pair is simply a short hold, so no minimum
       press duration is needed here. */
    await queueStickApi({
      phase: 'down',
      input: control.id,
      vk,
      chiakiKey: true,
      controlId: control.id,
    });
    if (triggerHold !== claimed) return;
    setTestKey(control.label);
    setTestAssigned(control);
    setTestRoute(`<b>${escapeHtml(control.label)}</b> held · release to stop.`);
  } catch (err) {
    triggerHold = null;
    toast(err.message || 'Could not send that trigger to the PS5.', 'error', 4200);
    setTestRoute(`<b>${escapeHtml(control.label)}</b> could not be sent. ${escapeHtml(err.message || '')}`);
  }
}

async function onStickDrag(info) {
  if (mode !== 'test' || testMode !== 'send') return;
  if (info.phase === 'end') {
    await releaseStickHold();
    return;
  }

  if (triggerHold) await releaseTriggerHold();
  const stickLabel = info.stick === 'left' ? 'Left stick' : 'Right stick';
  const control = info.dir ? stickDirectionControl(info.stick, info.dir) : null;
  if (!control) {
    if (stickHold) await releaseStickHold();
    setTestKey(stickLabel, { waiting: true });
    setTestAssigned(null);
    setTestRoute(`<b>${escapeHtml(stickLabel)}</b> · drag toward <b>up</b>, <b>down</b>, <b>left</b> or <b>right</b> to send that direction.`);
    return;
  }

  const vk = chiakiTestVk(control.id);
  if (!vk) throw new Error('That stick direction has no reserved test key.');
  let claimed = false;
  try {
    await refreshStreamState();
    if (!bridge.chiakiRunning || !bridge.streamConnected) {
      setTestRoute(bridge.chiakiRunning
        ? 'Connect to your PS5 from the <b>Setup</b> tab first, then drag the stick.'
        : 'Start the stream from the <b>Setup</b> tab first, then drag the stick.');
      if (Date.now() - testSendWarningAt > 4000) {
        testSendWarningAt = Date.now();
        toast('Connect to your PS5 first, then test the sticks.', 'warning', 3600);
      }
      return;
    }
    /* Claim the hold before the async call so a direction change during the
       request is queued as a swap instead of a second fresh hold. */
    stickHold = { stick: info.stick, dir: info.dir, token: control.id, vk };
    claimed = true;
    els.stage.classList.add('is-stick-dragging');
    /* Post the reserved key straight to chiaki-ng. No stream focus change and
       no MyInput cursor capture, so the 3D view keeps the pointer where it is. */
    await queueStickApi({
      phase: 'down',
      input: control.id,
      vk,
      chiakiKey: true,
      controlId: control.id,
    });
    setTestKey(control.label);
    setTestAssigned(control);
    setTestRoute(`<b>${escapeHtml(control.label)}</b> held · drag to another direction or release to stop.`);
  } catch (err) {
    if (claimed) {
      try { await queueStickApi({ phase: 'up' }); } catch { }
    }
    stickHold = null;
    els.stage.classList.remove('is-stick-dragging');
    toast(err.message || 'Could not send that stick direction to the PS5.', 'error', 4200);
    setTestRoute(`<b>${escapeHtml(control.label)}</b> could not be sent. ${escapeHtml(err.message || '')}`);
  }
}

/* A MyInput send briefly focuses the stream; MyInput then recenters the OS
   pointer, which WebView2 delivers to the 3D canvas as a mouse jump. Freeze
   the model and hide the cursor over the stage until the send finishes. */
function setTestSendLocked(locked) {
  testSendLocked = !!locked;
  els.stage.classList.toggle('is-send-locked', testSendLocked);
  viewer?.setPointersSuspended(testSendLocked);
}

async function sendTestInput() {
  if (stickHold || triggerHold) return;
  if (testMode !== 'send') {
    playTestSequence();
    return;
  }
  const hotkey = testSelectedHotkey;
  const control = hotkey ? null : (testSelected ? CONTROL_BY_ID[testSelected] : null);
  const token = hotkey ? profile.settings[hotkey] : testSendToken(control);
  if (!hotkey && !control) {
    toast('Select a controller button or hotkey first.', 'warning', 2400);
    return;
  }
  if (hotkey && !token) {
    toast('That hotkey has no key assigned.', 'warning', 2400);
    return;
  }
  if (!bridge.available) {
    toast('Sending to the PS5 needs the PS5KBM desktop app.', 'warning', 3200);
    return;
  }
  /* Every controller button uses chiaki-ng's keymap with a reserved virtual
     key, so Test mode never enables mappings or moves the OS pointer. Only
     profile hotkeys still travel through MyInput. */
  const chiakiKey = !hotkey;
  const vk = chiakiKey
    ? (chiakiTestVk(control.id) || inputVkCode(token))
    : inputVkCode(token);
  if (!chiakiKey) setTestSendLocked(true);
  const btn = els.testSequenceBtn;
  if (btn.dataset.busy === '1') {
    /* Keep rapid clicks in order: the newest selection is sent as soon as
       the in-flight send finishes. */
    testSendQueued = true;
    return;
  }
  btn.dataset.busy = '1';
  /* Keep the button visually stable while sending; the busy flag queues rapid
     clicks instead of dimming and re-brightening the button on every model click. */
  try {
    await refreshStreamState();
    if (!bridge.chiakiRunning || !bridge.streamConnected) {
      setTestRoute(bridge.chiakiRunning
        ? 'Connect to your PS5 first, open the <b>Setup</b> tab and connect to your console. Test inputs only reach it while the stream is connected.'
        : 'Connect to your PS5 first, open the <b>Setup</b> tab and start the stream.');
      if (Date.now() - testSendWarningAt > 4000) {
        testSendWarningAt = Date.now();
        toast('Connect to your PS5 first, then send test inputs.', 'warning', 3600);
      }
      return;
    }
    if (hotkey) await refreshMappingsState();
    /* Hotkeys still need the focused MyInput path and its freeze key. Chiaki
       sends use the reserved keymap entry and leave the cursor alone. */
    const body = {
      input: token || control.id,
      vk,
      chiakiKey,
    };
    if (chiakiKey) body.controlId = control.id;
    else {
      body.freezeVk = inputVkCode(profile.settings.freezeInput);
      /* Hold the stream until the probe confirms a hotkey-driven toggle. */
      body.awaitMappings = hotkey === 'enableToggleInput';
    }
    const data = await api('/api/send-input', body);
    if (hotkey) {
      const field = HOTKEY_FIELDS[hotkey];
      const chip = els.testHotkeysRow.querySelector(`[data-hotkey-send="${hotkey}"]`);
      setTestKey(field.label, { reserved: true });
      setTestAssignedText('Game hotkey', escapeHtml(inputLabel(token, true)));
      setTestRoute(`Sent <b>${escapeHtml(inputLabel(token, true))}</b> (${escapeHtml(field.label)}) to the PS5 through MyInput.`);
      if (chip) {
        chip.classList.add('is-sent');
        setTimeout(() => chip.classList.remove('is-sent'), 700);
      }
      if (hotkey === 'enableToggleInput') {
        if (data?.mappingsKnown) {
          mappingsEnabled = !!data.mappingsEnabled;
          mappingsPending = null;
          updateMappingState();
        } else {
          expectMappingsState(!mappingsEnabled);
        }
        setTestRoute(`Sent <b>${escapeHtml(inputLabel(token, true))}</b> · mappings are now <b>${mappingsEnabled ? 'enabled' : 'disabled'}</b>.`);
        setTimeout(refreshMappingsState, 250);
        setTimeout(refreshMappingsState, 800);
        setTimeout(refreshMappingsState, 1600);
      }
    } else {
      const shown = token ? inputLabel(token, true) : 'reserved chiaki test key';
      setTestRoute(`Sent <b>${escapeHtml(shown)}</b> to the PS5 as <b>${escapeHtml(control.label)}</b> through chiaki-ng.`);
      scheduleTestHighlightClear();
    }
  } catch (err) {
    if (!hotkey) scheduleTestHighlightClear();
    toast(err.message || 'Could not send that input to the PS5.', 'error', 5200);
  } finally {
    if (!chiakiKey) setTestSendLocked(false);
    delete btn.dataset.busy;
    if (mode === 'test' && testMode === 'send') {
      const canSend =
        (testSelectedHotkey && profile.settings[testSelectedHotkey]) ||
        (testSelected && !!CONTROL_BY_ID[testSelected]);
      btn.disabled = !canSend;
      if (testSendQueued && canSend) {
        testSendQueued = false;
        sendTestInput();
      } else {
        testSendQueued = false;
      }
    } else {
      testSendQueued = false;
      if (mode === 'test' && testMode === 'echo') {
        btn.disabled = false;
        btn.title = '';
      }
    }
  }
}

/* ---------- game hotkeys (Test tab, select mode) ---------- */

function updateTestTip() {
  if (mode !== 'test' || testMode !== 'send') return;
  if (bridge.available && !bridge.streamConnected) {
    els.testTipText.textContent = bridge.chiakiRunning
      ? 'Connect to your PS5 from the Setup tab. Test inputs only reach the console while the stream is connected.'
      : 'Connect to your PS5 first by starting the stream from the Setup tab.';
    return;
  }
  els.testTipText.textContent =
    'Controller buttons and stick drags are sent through chiaki-ng with reserved test keys. ' +
    'Mappings are never enabled or disabled by Test mode; game hotkeys still use MyInput.';
}

function updateMappingState() {
  updateTestTip();
}

function renderTestHotkeys() {
  const active = mode === 'test' && testMode === 'send';
  els.testHotkeys.hidden = !active;
  updateMappingState();
  if (!active) return;
  const s = profile.settings;
  els.testHotkeysRow.innerHTML = Object.entries(HOTKEY_FIELDS)
    .filter(([key, field]) => s[key] && field.test !== false)
    .map(([key, field]) =>
      `<button type="button" class="test-hotkey-chip" data-hotkey-send="${key}"` +
      ` title="Send ${escapeHtml(field.label)} (${escapeHtml(inputLabel(s[key], true))}) to the PS5">` +
      `<kbd>${escapeHtml(inputLabel(s[key]))}</kbd><span>${escapeHtml(field.label)}</span></button>`)
    .join('');
  if (testSelectedHotkey) {
    const sel = els.testHotkeysRow.querySelector(`[data-hotkey-send="${testSelectedHotkey}"]`);
    sel?.classList.add('is-selected');
  }
}

function selectTestHotkey(key) {
  const field = HOTKEY_FIELDS[key];
  const token = profile.settings[key];
  if (!field || !token) return;
  clearTestHighlightTimer();
  clearHotkeyHighlightTimer();
  testSelected = null;
  viewer?.setSelected(null);
  testSelectedHotkey = key;
  els.testHotkeysRow.querySelectorAll('.test-hotkey-chip').forEach(c =>
    c.classList.toggle('is-selected', c.dataset.hotkeySend === key));
  scheduleHotkeyHighlightClear();
  setTestKey(field.label, { reserved: true });
  setTestAssignedText('Game hotkey', escapeHtml(inputLabel(token, true)));
  els.testSequenceBtn.disabled = false;
  els.testSequenceBtn.title = `Send ${field.label} to the PS5 again`;
  sendTestInput();
}

function onTestKeyDown(e) {
  if (mode !== 'test' || testMode !== 'echo' || capturing || isTypingTarget(e.target)) return;
  if (e.repeat) return;
  const token = inputFromCode(e.code);
  if (!token) return;
  e.preventDefault();
  handleTestToken(token, 'down');
}

function onTestKeyUp(e) {
  if (mode !== 'test') return;
  const token = inputFromCode(e.code);
  if (token) handleTestToken(token, 'up');
}

function onTestMouseDown(e) {
  if (mode !== 'test' || testMode !== 'echo' || capturing) return;
  if (e.target.closest?.('button, input, a, select, textarea, .test-panel')) return;
  const token = inputFromMouseButton(e.button);
  if (!token) return;
  handleTestToken(token, 'down');
}

function onTestMouseUp(e) {
  if (mode !== 'test') return;
  const token = inputFromMouseButton(e.button);
  if (token) handleTestToken(token, 'up');
}

/* ---------- native actions ---------- */

async function ensurePluginInstalled(quiet = false) {
  if (!bridge.available || !ui.paths.myinput) return true;
  /* Do not trust the cached ui.pluginInstalled flag: it survives app updates
     and would keep an older mouseaim DLL (without the live-state probe) in
     place. Ask the native side, which compares the installed bytes. */
  if (bridge.detected?.plugin?.current) return true;
  try {
    const data = await api('/api/install-plugin', {
      myinput: ui.paths.myinput,
      configFolder: ui.paths.configFolder,
    });
    ui.pluginInstalled = true;
    if (bridge.detected) {
      bridge.detected.plugin = {
        exists: true,
        current: true,
        path: data.pluginDir || '',
        message: 'mouseaim plugin installed',
      };
    }
    updateLaunchChecks();
    return true;
  } catch (err) {
    if (!quiet) toast('Could not install the mouseaim plugin: ' + err.message, 'error', 6500);
    else console.warn('Plugin check failed', err);
    return false;
  }
}

async function saveConfig({ quiet = false, auto = false } = {}) {
  const validation = validateProfile(profile);
  if (!validation.ok) {
    if (!auto) toast(validation.errors[0], 'error', 5000);
    return false;
  }
  if (!bridge.available) {
    if (auto) return false;
    downloadText(`${profile.profileName}.ini`, generateMyInputIni(profile), 'text/plain');
    ui.savedSignature = profileSignature();
    ui.savedPath = `${profile.profileName}.ini`;
    saveUiLocal();
    updateLaunchChecks();
    if (!quiet) toast('Profile downloaded. Native file saving is available in the desktop app.', 'success', 4200);
    return true;
  }
  if (!ui.paths.configFolder) {
    if (auto) return false;
    toast('The bundled MyInput folder was not found. Re-extract the complete PS5KBM folder.', 'warning', 5200);
    setMode('setup');
    return false;
  }
  const pluginReady = await ensurePluginInstalled(auto);
  if (!pluginReady) return false;
  try {
    const data = await api('/api/save-config', {
      folder: ui.paths.configFolder,
      name: profile.profileName,
      content: generateMyInputIni(profile),
    });
    ui.savedSignature = profileSignature();
    ui.savedPath = data.path || `${ui.paths.configFolder}\\${profile.profileName}.ini`;
    saveUiLocal();
    updateLaunchChecks();
    scheduleStateToBridge();
    /* A rewritten config makes MyInput reload (AutoReload) and fall back to
       the profile's startDisabled value, so the tracked state starts over. */
    if (profile.settings.autoReload) {
      expectMappingsState(!profile.settings.startDisabled);
      setTimeout(refreshMappingsState, 700);
    }
    if (!quiet) {
      toast(`Saved ${data.path || profile.profileName + '.ini'}${data.backup ? ' · previous file backed up' : ''}.`, 'success', 4200);
    }
    return true;
  } catch (err) {
    if (auto) console.warn('Auto-save failed', err);
    else toast(err.message, 'error', 5200);
    return false;
  }
}

async function applyChiakiSettings({ quiet = false } = {}) {
  if (!bridge.available) {
    toast('The native chiaki settings bridge is only available in the desktop app.', 'warning');
    return false;
  }
  const validation = validateProfile(profile);
  if (!validation.ok) {
    toast(validation.errors[0], 'error', 5000);
    return false;
  }
  const plan = generateChiakiPlan(profile);
  try {
    const data = await api('/api/chiaki', { settings: plan.settings, keymap: plan.keymap });
    ui.registryApplied = true;
    bridge.state = { ...(bridge.state || {}), backupAvailable: data.backupAvailable !== false };
    saveUiLocal();
    renderSetup();
    if (!quiet) {
      toast('chiaki-ng settings applied. Start chiaki after closing it.', 'success', 4200);
    }
    return true;
  } catch (err) {
    if (err.code === 'chiaki_running') {
      toast('Close chiaki-ng before applying settings. It overwrites registry values on exit.', 'warning', 5200);
    } else {
      toast(err.message, 'error', 5200);
    }
    return false;
  }
}

async function launchGame() {
  const validation = validateProfile(profile);
  if (!validation.ok) { toast(validation.errors[0], 'error', 5000); return; }
  if (!bridge.available) {
    toast('Launching is only available in the desktop app. Download the .exe from the project page.', 'warning', 4600);
    return;
  }
  if (!ui.paths.myinput || !ui.paths.chiaki) {
    toast('The bundled Chiaki-ng or MyInput files were not found. Re-extract the complete PS5KBM folder.', 'warning', 5200);
    setMode('setup');
    return;
  }
  const saved = await saveConfig({ quiet: true });
  if (!saved) return;
  await syncStateToBridge();
  const applied = await applyChiakiSettings({ quiet: true });
  if (!applied) return;
  const original = els.launchBtn.innerHTML;
  els.launchBtn.disabled = true;
  els.launchBtn.innerHTML = '<span class="loader-dot"></span><span>Launching…</span>';
  try {
    const data = await api('/api/launch', {
      myinput: ui.paths.myinput,
      chiaki: ui.paths.chiaki,
      profileName: profile.profileName,
    });
    /* A fresh MyInput instance reads the just-saved config, so the tracked
       state goes back to the profile's startDisabled value. */
    expectMappingsState(!profile.settings.startDisabled);
    setTimeout(refreshMappingsState, 1500);
    toast('MyInput and chiaki-ng launched. Press your enable key in-game.', 'success', 5200);
    if (data.warning) toast(data.warning, 'warning', 5200);
  } catch (err) {
    if (err.code === 'chiaki_running') toast('Close chiaki-ng before launching.', 'warning', 5200);
    else toast(err.message, 'error', 5200);
  } finally {
    els.launchBtn.disabled = false;
    els.launchBtn.innerHTML = original;
  }
}

async function detectPaths({ announce = true } = {}) {
  if (!bridge.available) {
    if (announce) toast('Auto-detect needs the desktop app.', 'warning');
    return;
  }
  try {
    const data = await api('/api/detect', { paths: ui.paths });
    if (data.detected) {
      bridge.detected = data.detected;
      ui.pluginInstalled = !!data.detected.plugin?.current;
      for (const key of ['myinput', 'chiaki', 'configFolder']) {
        if (data.detected[key] && typeof data.detected[key].path === 'string') {
          ui.paths[key] = data.detected[key].path;
        }
      }
    }
    if (data.chiakiRunning !== undefined) bridge.chiakiRunning = !!data.chiakiRunning;
    saveUiLocal();
    renderSetup();
    scheduleStateToBridge();
    if (announce) {
      const found = ['myinput', 'chiaki', 'configFolder'].filter(k => bridge.detected?.[k]?.exists).length;
      toast(found === 3
        ? 'Bundled tools are ready.'
        : 'Bundled tools were not found. Re-extract the complete PS5KBM folder.',
        found === 3 ? 'success' : 'warning', 5200);
    }
  } catch (err) {
    if (announce) toast(err.message, 'error');
  }
}

async function restoreChiakiSettings() {
  if (!bridge.available) { toast('Restore needs the desktop app.', 'warning'); return; }
  try {
    await api('/api/chiaki-restore', {});
    ui.registryApplied = false;
    bridge.state = { ...(bridge.state || {}), backupAvailable: false };
    saveUiLocal();
    renderSetup();
    toast('chiaki-ng registry values restored from the backup.', 'success', 4200);
  } catch (err) {
    toast(err.message, 'error', 5200);
  }
}

async function importProfileFromText(text, source = '') {
  try {
    flushPendingProfileWrites();
    const imported = importProfile(text);
    const entry = addProfileEntry(library, imported);
    await activateProfile(entry.id, { silent: true });
    renderProfilesView();
    toast(`Imported “${entry.data.displayName}”${source ? ' from ' + source : ''} and made it active.`, 'success', 4800);
  } catch (err) {
    toast(err.message, 'error', 5000);
  }
}

async function importProfileAction() {
  if (bridge.available) {
    try {
      const data = await api('/api/import', {});
      if (data.canceled || !data.content) return;
      importProfileFromText(data.content, data.path || '');
      return;
    } catch (err) {
      toast(err.message, 'error');
      return;
    }
  }
  const input = document.createElement('input');
  input.type = 'file';
  input.accept = '.json,application/json';
  input.addEventListener('change', () => {
    const file = input.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => importProfileFromText(String(reader.result || ''), file.name);
    reader.onerror = () => toast('Could not read that file.', 'error');
    reader.readAsText(file);
  });
  input.click();
}

function downloadText(filename, text, mime = 'text/plain') {
  const blob = new Blob([text], { type: mime + ';charset=utf-8' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1500);
}

function applySupportConfig() {
  $$('[data-support]').forEach(el => {
    const value = SUPPORT[el.dataset.support];
    if (!value) return;
    if (el.tagName === 'A') el.setAttribute('href', value);
    else el.textContent = value;
  });
  const upiQr = $('#upiQr');
  if (upiQr && SUPPORT.upiId) upiQr.alt = 'UPI QR code for ' + SUPPORT.upiId;
  const githubCard = $('#githubSponsorCard');
  if (githubCard && SUPPORT.githubSponsorsCard && githubCard.getAttribute('src') !== SUPPORT.githubSponsorsCard) {
    githubCard.src = SUPPORT.githubSponsorsCard;
  }
}

async function copyUpiId() {
  const id = ($('#upiId')?.textContent || SUPPORT.upiId || '').trim();
  try {
    if (navigator.clipboard && window.isSecureContext) {
      await navigator.clipboard.writeText(id);
    } else {
      const area = document.createElement('textarea');
      area.value = id;
      area.setAttribute('readonly', '');
      area.style.position = 'fixed';
      area.style.opacity = '0';
      document.body.appendChild(area);
      area.select();
      document.execCommand('copy');
      area.remove();
    }
    toast('UPI ID copied.', 'success', 2200);
  } catch {
    toast('Could not copy. Select the UPI ID and press Ctrl+C.', 'warning', 4200);
  }
}

/* ---------- event wiring ---------- */

function wireProfileEvents() {
  els.profilePickerBtn?.addEventListener('click', event => {
    event.stopPropagation();
    setProfileMenuOpen(els.profileMenu.hidden);
  });

  els.profileMenuList?.addEventListener('click', event => {
    const item = event.target.closest('[data-profile-id]');
    if (!item) return;
    activateProfile(item.dataset.profileId);
  });

  const openManage = () => {
    closeProfileMenu();
    setMode('profiles');
  };
  els.profileMenuManage?.addEventListener('click', openManage);
  els.profileManageBtn?.addEventListener('click', openManage);
  els.mapDetailsManageBtn?.addEventListener('click', openManage);
  els.profileMenuNew?.addEventListener('click', () => {
    closeProfileMenu();
    openProfileDialog('new');
  });
  els.profileApplyBtn?.addEventListener('click', applyActiveProfile);
  els.mapDetailsApplyBtn?.addEventListener('click', applyActiveProfile);
  els.mapScrollHint?.addEventListener('click', scrollToMapDetails);
  els.mapTopBtn?.addEventListener('click', scrollMapToTop);

  els.profileGrid?.addEventListener('click', event => {
    const btn = event.target.closest('[data-profile-action]');
    if (!btn) return;
    event.preventDefault();
    handleProfileAction(btn.dataset.profileAction, btn.dataset.profileId);
  });

  els.profileDialogClose?.addEventListener('click', closeProfileDialog);
  els.profileDialogCancel?.addEventListener('click', closeProfileDialog);
  els.profileDialogConfirm?.addEventListener('click', confirmProfileDialog);
  els.profileDialog?.addEventListener('click', event => {
    if (event.target === els.profileDialog) closeProfileDialog();
  });
  els.profileDisplayInput?.addEventListener('input', updateProfileDialogPreview);
  els.profileFileInput?.addEventListener('input', () => {
    profileDialogState.fileDirty = true;
    updateProfileDialogPreview();
  });
  for (const input of [els.profileDisplayInput, els.profileFileInput]) {
    input?.addEventListener('keydown', event => {
      if (event.key === 'Enter') {
        event.preventDefault();
        confirmProfileDialog();
      }
    });
  }

  document.addEventListener('click', event => {
    if (els.profileMenu?.hidden) return;
    if (event.target.closest('.profile-switcher')) return;
    closeProfileMenu();
  });

  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    if (els.profileDialog && !els.profileDialog.hidden) {
      closeProfileDialog();
      return;
    }
    if (els.profileMenu && !els.profileMenu.hidden) closeProfileMenu();
  });
}

function wireEvents() {
  $$('.mode-tab').forEach(tab => tab.addEventListener('click', () => setMode(tab.dataset.mode)));
  $$('[data-open-profiles]').forEach(el => el.addEventListener('click', () => setMode('profiles')));

  $$('[data-hotkey]').forEach(el => {
    const key = el.dataset.hotkey;
    el.classList.add('is-jump');
    el.setAttribute('role', 'button');
    el.setAttribute('tabindex', '0');
    el.title = 'Open this hotkey setting';
    const open = () => openHotkeySetting(key);
    el.addEventListener('click', open);
    el.addEventListener('keydown', (event) => {
      if (event.key === 'Enter' || event.key === ' ') {
        event.preventDefault();
        open();
      }
    });
  });

  els.profilesImportBtn?.addEventListener('click', importProfileAction);
  els.newProfileBtn?.addEventListener('click', () => openProfileDialog('new'));
  $('#saveIniBtn')?.addEventListener('click', () => saveConfig());
  $('#applyChiakiBtn')?.addEventListener('click', () => applyChiakiSettings());
  els.restoreChiakiBtn?.addEventListener('click', restoreChiakiSettings);
  els.launchBtn?.addEventListener('click', launchGame);
  $('#copyUpiBtn')?.addEventListener('click', copyUpiId);

  wireProfileEvents();

  $$('.segmented [data-chiaki-audio]').forEach(btn => btn.addEventListener('click', () => {
    profile.chiaki.audioVideo = btn.dataset.chiakiAudio;
    ui.registryApplied = false;
    commitProfile(profile);
    toast(profile.chiaki.audioVideo === 'full' ? 'Full stream selected. Re-apply chiaki settings.' : 'Controls-only mode selected. Re-apply chiaki settings.', 'info', 2600);
  }));
  $$('.segmented [data-keymap-mode]').forEach(btn => btn.addEventListener('click', () => {
    profile.chiaki.mode = btn.dataset.keymapMode;
    ui.registryApplied = false;
    commitProfile(profile);
    toast('Keymap mode updated. Re-apply chiaki settings.', 'info', 2600);
  }));
  $$('.segmented [data-stream-quality]').forEach(btn => btn.addEventListener('click', () => {
    profile.chiaki.quality = btn.dataset.streamQuality;
    ui.registryApplied = false;
    commitProfile(profile);
    toast('Stream quality updated. Re-apply chiaki settings.', 'info', 2600);
  }));
  $$('.segmented [data-chiaki-cursor]').forEach(btn => btn.addEventListener('click', () => {
    profile.chiaki.hideCursor = btn.dataset.chiakiCursor === 'hide';
    ui.registryApplied = false;
    commitProfile(profile);
    toast(profile.chiaki.hideCursor ? 'Stream cursor hidden. Re-apply chiaki settings.' : 'Stream cursor visible. Re-apply chiaki settings.', 'info', 2600);
  }));

  const tuning = [
    ['aimSpeed', els.aimSpeed],
    ['maxSpeed', els.maxSpeed],
    ['preciseSensitivity', els.preciseSensitivity],
    ['responseExponent', els.responseExponent],
    ['smoothing', els.smoothing],
    ['deadzone', els.deadzone],
    ['stickFloor', els.stickFloor],
    ['walkStrength', els.walkStrength],
  ];
  for (const [key, input] of tuning) {
    input.addEventListener('input', () => {
      profile.settings[key] = Number(input.value);
      saveLocalProfile();
      renderTuning();
      renderProfileSummary();
      updateLaunchChecks();
      scheduleProfileSave();
      scheduleTuningApply();
    });
  }
  els.invertY?.addEventListener('change', () => {
    profile.settings.invertY = !!els.invertY.checked;
    saveLocalProfile();
    renderProfileSummary();
    updateLaunchChecks();
    scheduleProfileSave();
    scheduleTuningApply();
  });
  const toggleHotkey = (key) => {
    if (tuningCapture === key) { cancelTuningCapture(); return; }
    if (tuningCapture) cancelTuningCapture(true);
    startTuningCapture(key);
  };
  for (const [key, btn] of [
    ['preciseInput', els.preciseKeyBtn],
    ['freezeInput', els.freezeKeyBtn],
    ['vehicleToggleInput', els.vehicleKeyBtn],
    ['driveToggleInput', els.driveKeyBtn],
    ['walkModifierInput', els.walkKeyBtn],
    ['enableToggleInput', els.enableKeyBtn],
  ]) {
    btn?.addEventListener('click', () => toggleHotkey(key));
  }
  for (const [el, key] of [
    [els.vehicleLeftButton, 'vehicleLeftButton'],
    [els.vehicleRightButton, 'vehicleRightButton'],
  ]) {
    el?.addEventListener('change', () => {
      const value = el.value === 'none' ? 'none' : el.value;
      profile.settings[key] = value;
      commitProfile(profile);
      scheduleTuningApply();
      const side = key === 'vehicleLeftButton' ? 'Left' : 'Right';
      toast(`${side} click in vehicle → ${value === 'none' ? 'None' : CONTROL_BY_ID[value].label}.`, 'success', 2400);
    });
  }
  for (const [el, key, label] of [
    [els.vehicleExitOnInteract, 'vehicleExitOnInteract', 'Automatic vehicle exit'],
    [els.vehicleBeep, 'vehicleBeep', 'Vehicle mode beep'],
  ]) {
    el?.addEventListener('change', () => {
      profile.settings[key] = !!el.checked;
      commitProfile(profile);
      scheduleTuningApply();
      toast(`${label} ${el.checked ? 'enabled' : 'disabled'}.`, 'info', 2000);
    });
  }
  $('#resetTuningBtn').addEventListener('click', () => {
    for (const key of ['aimSpeed', 'maxSpeed', 'preciseSensitivity', 'responseExponent', 'smoothing', 'deadzone', 'stickFloor', 'invertY', 'walkStrength']) {
      profile.settings[key] = DEFAULT_SETTINGS[key];
    }
    commitProfile(profile);
    scheduleTuningApply();
    toast('Camera tuning reset.', 'success', 2000);
  });

  els.labelsBtn.addEventListener('click', () => setLabelsVisible(!ui.labels));
  els.rotateBtn.addEventListener('click', () => {
    ui.autoRotate = !ui.autoRotate;
    viewer?.setAutoRotate(ui.autoRotate);
    els.rotateBtn.classList.toggle('is-active', ui.autoRotate);
    els.rotateBtn.setAttribute('aria-pressed', ui.autoRotate ? 'true' : 'false');
    saveUiLocal();
  });
  els.themeBtn.addEventListener('click', () => {
    const idx = THEMES.findIndex(t => t.id === profile.appearance.theme);
    const next = THEMES[(idx + 1) % THEMES.length];
    profile.appearance.theme = next.id;
    saveLocalProfile();
    viewer?.setTheme(next.id);
    els.themeLabel.textContent = next.name;
    toast(`Controller theme: ${next.name}`, 'info', 1600);
  });
  $('#frontViewBtn').addEventListener('click', () => viewer?.setView('front'));
  $('#backViewBtn').addEventListener('click', () => viewer?.setView('back'));
  $('#resetViewBtn').addEventListener('click', () => viewer?.resetView());
  $('#retryViewerBtn').addEventListener('click', () => location.reload());

  els.testSequenceBtn.addEventListener('click', sendTestInput);
  els.testResetBtn.addEventListener('click', resetTestDisplay);
  els.testSendBtn.addEventListener('click', () => setTestMode('send'));
  els.testEchoBtn.addEventListener('click', () => setTestMode('echo'));
  els.testHotkeysRow.addEventListener('click', (e) => {
    const chip = e.target.closest?.('[data-hotkey-send]');
    if (chip) selectTestHotkey(chip.dataset.hotkeySend);
  });
  window.addEventListener('keydown', onCaptureKey, true);
  window.addEventListener('mousedown', onCaptureMouse, true);
  window.addEventListener('contextmenu', onCaptureContext, true);
  window.addEventListener('keydown', onGlobalKeyDown);
  window.addEventListener('keyup', onTestKeyUp);
  window.addEventListener('mousedown', onTestMouseDown);
  window.addEventListener('mouseup', onTestMouseUp);
  window.addEventListener('blur', () => {
    heldInputs.clear();
    renderTestHeld();
    if (stickHold) releaseStickHold();
    if (triggerHold) releaseTriggerHold();
  });
  window.addEventListener('resize', () => {
    requestAnimationFrame(() => { refreshLabelRects(); updateConnectors(); });
  });
  els.stage.addEventListener('contextmenu', (e) => { if (mode === 'test') e.preventDefault(); });
}

function onGlobalKeyDown(e) {
  if (capturing || tuningCapture) return;
  if (isTypingTarget(e.target)) return;
  if (e.key === 'Escape' && selected && mode === 'map') {
    selectControl(null);
    return;
  }
  if (mode === 'test') {
    if (e.key === 'Escape') { resetTestDisplay(); return; }
    onTestKeyDown(e);
  }
}

/* ---------- boot ---------- */

function boot() {
  bridgeToken();
  buildCallouts();
  buildConnectors();
  setLabelsVisible(ui.labels);
  applySupportConfig();
  wireEvents();
  renderProfile();
  renderSetup();
  renderProfilesView();
  initViewer();
  setMode('map', true);
  initBridge();
  updateTuningSaveState();
  /* The probe only runs while the stream is focused, so this refreshes the
     last confirmed state whenever the Test panel is visible. */
  setInterval(() => {
    if (bridge.available && mode === 'test' && testMode === 'send') {
      refreshMappingsState();
    }
  }, 1500);
  // Keep local state in sync even when the bridge is not reachable.
  window.addEventListener('beforeunload', () => {
    saveLocalProfile();
    saveUiLocal();
  });
}

boot();
