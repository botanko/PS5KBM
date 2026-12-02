/* PS5KBM - mapping model, presets and MyInput/chiaki generation.
   No dependencies. All data stays local. */

export const APP_VERSION = '1';

export const CONTROLS = [
  { id: 'triangle', label: 'Triangle', group: 'Face buttons', token: '%Y', side: 'right', order: 1, icon: 'triangle', note: 'Face button' },
  { id: 'circle',   label: 'Circle',   group: 'Face buttons', token: '%B', side: 'right', order: 3, icon: 'circle',   note: 'Face button' },
  { id: 'cross',    label: 'Cross',    group: 'Face buttons', token: '%A', side: 'right', order: 4, icon: 'cross',    note: 'Face button' },
  { id: 'square',   label: 'Square',   group: 'Face buttons', token: '%X', side: 'right', order: 2, icon: 'square',   note: 'Face button' },

  { id: 'dpad_up',    label: 'D-pad up',    group: 'D-pad', token: '%D.Up',    side: 'left', order: 1, icon: 'dpad-up',    note: 'Directional button' },
  { id: 'dpad_left',  label: 'D-pad left',  group: 'D-pad', token: '%D.Left',  side: 'left', order: 2, icon: 'dpad-left',  note: 'Directional button' },
  { id: 'dpad_right', label: 'D-pad right', group: 'D-pad', token: '%D.Right', side: 'left', order: 3, icon: 'dpad-right', note: 'Directional button' },
  { id: 'dpad_down',  label: 'D-pad down',  group: 'D-pad', token: '%D.Down',  side: 'left', order: 4, icon: 'dpad-down',  note: 'Directional button' },

  { id: 'l2', label: 'L2', group: 'Triggers', token: '%LT', side: 'top', order: 0, icon: 'l2', note: 'Analog trigger' },
  { id: 'l1', label: 'L1', group: 'Triggers', token: '%LB', side: 'top', order: 1, icon: 'l1', note: 'Shoulder button' },
  { id: 'r1', label: 'R1', group: 'Triggers', token: '%RB', side: 'top', order: 3, icon: 'r1', note: 'Shoulder button' },
  { id: 'r2', label: 'R2', group: 'Triggers', token: '%RT', side: 'top', order: 4, icon: 'r2', note: 'Analog trigger' },

  { id: 'l3', label: 'L Stick', group: 'Sticks', token: '%L', side: 'bottom', order: 0, icon: 'l3', note: 'Click + directions', stick: 'left' },
  { id: 'lstick_up',    label: 'Left stick up',    group: 'Sticks', token: '%L.Up',    side: 'bottom', order: 0.1, icon: 'lstick-up',    note: 'Left stick direction', stick: 'left',  dir: 'up',    callout: false },
  { id: 'lstick_down',  label: 'Left stick down',  group: 'Sticks', token: '%L.Down',  side: 'bottom', order: 0.2, icon: 'lstick-down',  note: 'Left stick direction', stick: 'left',  dir: 'down',  callout: false },
  { id: 'lstick_left',  label: 'Left stick left',  group: 'Sticks', token: '%L.Left',  side: 'bottom', order: 0.3, icon: 'lstick-left',  note: 'Left stick direction', stick: 'left',  dir: 'left',  callout: false },
  { id: 'lstick_right', label: 'Left stick right', group: 'Sticks', token: '%L.Right', side: 'bottom', order: 0.4, icon: 'lstick-right', note: 'Left stick direction', stick: 'left',  dir: 'right', callout: false },
  { id: 'r3', label: 'R Stick', group: 'Sticks', token: '%R', side: 'bottom', order: 3, icon: 'r3', note: 'Click + directions', stick: 'right' },
  { id: 'rstick_up',    label: 'Right stick up',    group: 'Sticks', token: '%R.Up',    side: 'bottom', order: 3.1, icon: 'rstick-up',    note: 'Right stick direction', stick: 'right', dir: 'up',    callout: false },
  { id: 'rstick_down',  label: 'Right stick down',  group: 'Sticks', token: '%R.Down',  side: 'bottom', order: 3.2, icon: 'rstick-down',  note: 'Right stick direction', stick: 'right', dir: 'down',  callout: false },
  { id: 'rstick_left',  label: 'Right stick left',  group: 'Sticks', token: '%R.Left',  side: 'bottom', order: 3.3, icon: 'rstick-left',  note: 'Right stick direction', stick: 'right', dir: 'left',  callout: false },
  { id: 'rstick_right', label: 'Right stick right', group: 'Sticks', token: '%R.Right', side: 'bottom', order: 3.4, icon: 'rstick-right', note: 'Right stick direction', stick: 'right', dir: 'right', callout: false },

  { id: 'create', label: 'Create', group: 'System', token: '%Back', side: 'left', order: 0, icon: 'create', note: 'System button' },
  { id: 'options', label: 'Options', group: 'System', token: '%Start', side: 'right', order: 0, icon: 'options', note: 'System button' },
  { id: 'ps', label: 'PS', group: 'System', token: '%Guide', side: 'bottom', order: 1, icon: 'ps', note: 'System button' },
  { id: 'touchpad', label: 'Touchpad', group: 'System', token: null, side: 'top', order: 2, icon: 'touchpad', note: 'Handled by chiaki-ng keymap', chiaki: 'touchpad' },
];

export const CONTROL_BY_ID = Object.fromEntries(CONTROLS.map(c => [c.id, c]));
export const CONTROL_GROUPS = ['Face buttons', 'D-pad', 'Triggers', 'Sticks', 'System'];

/* Controller outputs offered for the vehicle-mode mouse buttons. Stick
   directions are excluded: a click should drive a button, not a half-axis. */
export const VEHICLE_BUTTON_IDS = [
  'cross', 'circle', 'square', 'triangle',
  'dpad_up', 'dpad_left', 'dpad_right', 'dpad_down',
  'l1', 'r1', 'l2', 'r2', 'l3', 'r3',
  'create', 'options', 'ps',
];
const VEHICLE_BUTTON_SET = new Set(VEHICLE_BUTTON_IDS);

export const THEMES = [
  { id: 'midnight', name: 'Midnight', body: '#343440', buttons: '#c9c9d4', accent: '#a78bfa' },
  { id: 'classic',  name: 'Classic',  body: '#e7e7ea', buttons: '#f5f5f8', accent: '#8b5cf6' },
  { id: 'nebula',   name: 'Nebula',   body: '#3b2d5c', buttons: '#ded3ff', accent: '#c4b5fd' },
];

/* The plugin maps mouse speed to stick deflection. "Full-stick speed" is the
   mouse speed (counts/s) that reaches a full stick push at 1.00x aim speed.
   The default 4000 is the full-stick reference, so 5.00x aim speed reaches
   full stick at 800 counts/s. Keeping one user-facing gain avoids the old
   trap where raising "max speed" cancelled out raising "sensitivity". */
export const MOUSE_REFERENCE_SPEED = 4000;

export const DEFAULT_SETTINGS = {
  tuningVersion: 4,
  hotkeyVersion: 2,
  aimSpeed: 5.00,            // tuned default for responsive camera movement
  maxSpeed: MOUSE_REFERENCE_SPEED, // mouse counts/s for a full stick push at 1.00x
  preciseSensitivity: 1.00,  // aim scale while the precision key is held
  responseExponent: 0.80,    // below 1 boosts slow movement
  smoothing: 4,              // velocity smoothing, milliseconds
  deadzone: 0,               // mouse counts/s ignored as drift
  stickFloor: 0.20,          // output floor: keeps fine aim above the game deadzone
  invertY: false,
  preciseInput: 'LAlt',
  freezeInput: 'V',
  vehicleToggleInput: 'B',
  vehicleLeftButton: 'r1',
  vehicleRightButton: 'none',
  vehicleExitOnInteract: true,
  vehicleBeep: false,
  driveToggleInput: 'CapsLock',
  walkModifierInput: 'Z',
  walkStrength: 0.50,
  enableToggleInput: 'MButton',
  startDisabled: true,
  hideCursor: true,
  boundCursor: true,
  autoReload: true,
  movement: { forward: 'W', back: 'S', left: 'A', right: 'D' },
};

export const DEFAULT_CHIAKI = {
  mode: 'clean',            // clean = touchpad only; spares = guide F-key layout
  audioVideo: 'full',       // full = stream normally; controls = audio+video off
  quality: '1080p60',       // applied to both local and remote stream values
  hideCursor: false,        // hide = no pointer over the stream; false keeps a normal cursor (default)
};

export const STREAM_PRESETS = {
  '1080p60': { resolution: '1080p', bitrate: 15000, fps: 60, label: '1080p · 60 fps', short: '1080p60' },
  '720p60':  { resolution: '720p',  bitrate: 8000,  fps: 60, label: '720p · 60 fps',  short: '720p60' },
  '540p60':  { resolution: '540p',  bitrate: 4000,  fps: 60, label: '540p · 60 fps',  short: '540p60' },
};

export const DEFAULT_MAPPINGS = {
  cross:    { primary: 'Space',   secondary: null },
  circle:   { primary: 'C',       secondary: null },
  square:   { primary: 'R',       secondary: null },
  triangle: { primary: 'E',       secondary: 'F' },
  dpad_up:    { primary: '1', secondary: null },
  dpad_left:  { primary: '2', secondary: null },
  dpad_right: { primary: '3', secondary: null },
  dpad_down:  { primary: '4', secondary: null },
  l1: { primary: 'Tab',    secondary: null },
  r1: { primary: 'Q',      secondary: null },
  l2: { primary: 'RButton', secondary: null },
  r2: { primary: 'LButton', secondary: null },
  l3: { primary: 'LShift', secondary: null },
  lstick_up:    { primary: 'W', secondary: null },
  lstick_down:  { primary: 'S', secondary: null },
  lstick_left:  { primary: 'A', secondary: null },
  lstick_right: { primary: 'D', secondary: null },
  r3: { primary: 'G',      secondary: null },
  /* I/J/K/L are spare in the default layout, so the 3D right-stick drag test
     works immediately without routing the mouse-aim key. */
  rstick_up:    { primary: 'I', secondary: null },
  rstick_down:  { primary: 'K', secondary: null },
  rstick_left:  { primary: 'J', secondary: null },
  rstick_right: { primary: 'L', secondary: null },
  create:   { primary: 'F8',     secondary: null },
  options:  { primary: 'Escape', secondary: 'P' },
  ps:       { primary: 'Home',   secondary: null },
  touchpad: { primary: 'M',      secondary: null },
};

export const DEFAULT_PROFILE = {
  schema: 'dualsense-studio/1',
  profileName: 'gta6',
  displayName: 'GTA VI · Story mode',
  mappings: DEFAULT_MAPPINGS,
  settings: DEFAULT_SETTINGS,
  chiaki: DEFAULT_CHIAKI,
  appearance: { theme: 'midnight' },
};

const clone = value => JSON.parse(JSON.stringify(value));

/* Left-stick directions double as the on-foot movement keys and the driving
   gas/brake keys. The Map editor owns those bindings now; the old movement
   settings are kept in sync so existing profiles keep working. */
const MOVEMENT_STICK_IDS = {
  forward: 'lstick_up',
  back: 'lstick_down',
  left: 'lstick_left',
  right: 'lstick_right',
};
const STICK_DIRECTION_IDS = [
  'lstick_up', 'lstick_down', 'lstick_left', 'lstick_right',
  'rstick_up', 'rstick_down', 'rstick_left', 'rstick_right',
];

function syncMovementSettings(profile) {
  for (const [direction, id] of Object.entries(MOVEMENT_STICK_IDS)) {
    const binding = profile.mappings[id] || {};
    profile.settings.movement[direction] = binding.primary || binding.secondary || null;
  }
}

export function createDefaultProfile() {
  return clone(DEFAULT_PROFILE);
}

/* ---------- keyboard / mouse input registry ---------- */

const KEY_TOKENS = {
  Space: 'Space', Escape: 'Escape', Tab: 'Tab', Enter: 'Enter', Backspace: 'Backspace',
  Delete: 'Delete', Insert: 'Insert', Home: 'Home', End: 'End', PageUp: 'PageUp', PageDown: 'PageDown',
  ArrowUp: 'Up', ArrowDown: 'Down', ArrowLeft: 'Left', ArrowRight: 'Right',
  CapsLock: 'CapsLock', NumLock: 'NumLock', ScrollLock: 'ScrollLock', Pause: 'Pause', PrintScreen: 'PrintScreen',
  ContextMenu: 'ContextMenu',
  ShiftLeft: 'LShift', ShiftRight: 'RShift', ControlLeft: 'LControl', ControlRight: 'RControl',
  AltLeft: 'LAlt', AltRight: 'RAlt', MetaLeft: 'LWindows', MetaRight: 'RWindows',
  Semicolon: 'Semicolon', Equal: 'Plus', Minus: 'Minus', Comma: 'Comma', Period: 'Period',
  Slash: 'Slash', Backslash: 'Backslash', Quote: 'Quote', Backquote: 'Backquote',
  BracketLeft: 'OpenBracket', BracketRight: 'CloseBracket',
  NumpadAdd: 'NumpadPlus', NumpadSubtract: 'NumpadMinus', NumpadMultiply: 'NumpadAsterisk',
  NumpadDivide: 'NumpadSlash', NumpadDecimal: 'NumpadPeriod', NumpadEnter: 'NumpadEnter',
  BrowserBack: 'Browser.Back', BrowserForward: 'Browser.Forward', BrowserHome: 'Browser.Home',
  BrowserRefresh: 'Browser.Refresh', BrowserSearch: 'Browser.Search', BrowserFavorites: 'Browser.Favorites',
  MediaPlayPause: 'Media.Play', MediaStop: 'Media.Stop', MediaTrackNext: 'Media.Next', MediaTrackPrev: 'Media.Prev',
  AudioVolumeUp: 'Volume.Up', AudioVolumeDown: 'Volume.Down', AudioVolumeMute: 'Volume.Mute',
};

for (let i = 0; i < 26; i++) KEY_TOKENS['Key' + String.fromCharCode(65 + i)] = String.fromCharCode(65 + i);
for (let i = 0; i <= 9; i++) KEY_TOKENS['Digit' + i] = String(i);
for (let i = 0; i <= 9; i++) KEY_TOKENS['Numpad' + i] = 'Numpad' + i;
for (let i = 1; i <= 24; i++) KEY_TOKENS['F' + i] = 'F' + i;

const TOKEN_INFO = {
  Space: ['Space', 'Space'], Escape: ['Esc', 'Escape'], Tab: ['Tab', 'Tab'], Enter: ['Enter', 'Enter'],
  Backspace: ['Backspace', 'Backspace'], Delete: ['Delete', 'Delete'], Insert: ['Insert', 'Insert'],
  Home: ['Home', 'Home'], End: ['End', 'End'], PageUp: ['PgUp', 'Page Up'], PageDown: ['PgDn', 'Page Down'],
  Up: ['↑', 'Up arrow'], Down: ['↓', 'Down arrow'], Left: ['←', 'Left arrow'], Right: ['→', 'Right arrow'],
  CapsLock: ['Caps', 'Caps Lock'], NumLock: ['Num', 'Num Lock'], ScrollLock: ['ScrLk', 'Scroll Lock'],
  Pause: ['Pause', 'Pause'], PrintScreen: ['PrtSc', 'Print Screen'], ContextMenu: ['Menu', 'Context menu'],
  LShift: ['LShift', 'Left Shift'], RShift: ['RShift', 'Right Shift'], LControl: ['LCtrl', 'Left Ctrl'],
  RControl: ['RCtrl', 'Right Ctrl'], LAlt: ['LAlt', 'Left Alt'], RAlt: ['RAlt', 'Right Alt'],
  LWindows: ['LWin', 'Left Windows'], RWindows: ['RWin', 'Right Windows'],
  Semicolon: [';', 'Semicolon'], Plus: ['+', 'Plus'], Minus: ['-', 'Minus'], Comma: [',', 'Comma'],
  Period: ['.', 'Period'], Slash: ['/', 'Slash'], Backslash: ['\\', 'Backslash'], Quote: ["'", 'Quote'],
  Backquote: ['`', 'Backquote'], OpenBracket: ['[', 'Open bracket'], CloseBracket: [']', 'Close bracket'],
  NumpadPlus: ['Num +', 'Numpad plus'], NumpadMinus: ['Num -', 'Numpad minus'],
  NumpadAsterisk: ['Num *', 'Numpad asterisk'], NumpadSlash: ['Num /', 'Numpad slash'],
  NumpadPeriod: ['Num .', 'Numpad period'], NumpadEnter: ['Num Enter', 'Numpad enter'],
  LButton: ['LMB', 'Left mouse'], RButton: ['RMB', 'Right mouse'], MButton: ['MMB', 'Middle mouse'],
  XButton1: ['MB4', 'Mouse button 4'], XButton2: ['MB5', 'Mouse button 5'],
  None: ['—', 'Not mapped'],
};

export function inputFromCode(code) {
  return KEY_TOKENS[code] || null;
}

export function inputFromMouseButton(button) {
  return ['LButton', 'MButton', 'RButton', 'XButton1', 'XButton2'][button] || null;
}

export function inputLabel(token, long = false) {
  if (!token) return long ? 'Not mapped' : '—';
  const info = TOKEN_INFO[token];
  if (info) return long ? info[1] : info[0];
  if (/^Numpad[0-9]$/.test(token)) return long ? `Numpad ${token.slice(6)}` : token;
  if (/^F([1-9]|1[0-9]|2[0-4])$/.test(token)) return token;
  if (token.startsWith('Browser.')) return long ? 'Browser ' + token.slice(8).toLowerCase() : 'Browser';
  if (token.startsWith('Media.')) return long ? 'Media ' + token.slice(6).toLowerCase() : 'Media';
  if (token.startsWith('Volume.')) return long ? 'Volume ' + token.slice(7).toLowerCase() : 'Vol';
  return token;
}

export function isMouseInput(token) {
  return ['LButton', 'RButton', 'MButton', 'XButton1', 'XButton2'].includes(token);
}

export function isModifierToken(token) {
  return ['LShift', 'RShift', 'LControl', 'RControl', 'LAlt', 'RAlt', 'LWindows', 'RWindows'].includes(token);
}

export function eventToInput(e) {
  if (e.type === 'mousedown') return inputFromMouseButton(e.button);
  return inputFromCode(e.code);
}

/* MyInput key names are exactly the tokens we store for keyboard input. */
export function inputToMyInput(token) {
  return token || '';
}

/* Qt QKeySequence spelling used by chiaki-ng's keymap registry values. */
export function inputToQt(token) {
  if (!token || isMouseInput(token)) return '';
  const map = {
    Escape: 'Esc', Backspace: 'Backspace', Delete: 'Del', Insert: 'Ins', PageUp: 'PgUp', PageDown: 'PgDown',
    Enter: 'Return', LShift: 'Shift', RShift: 'Shift', LControl: 'Ctrl', RControl: 'Ctrl',
    LAlt: 'Alt', RAlt: 'Alt', LWindows: 'Meta', RWindows: 'Meta', Plus: '+', Minus: '-',
    Semicolon: ';', Comma: ',', Period: '.', Slash: '/', Backslash: '\\', Quote: "'",
    Backquote: '`', OpenBracket: '[', CloseBracket: ']', Up: 'Up', Down: 'Down', Left: 'Left', Right: 'Right',
  };
  return map[token] || token;
}

/* Windows virtual-key code used by the mouseaim plugin's precision var. */
const VK_CODES = {
  LButton: 0x01, RButton: 0x02, MButton: 0x04, XButton1: 0x05, XButton2: 0x06,
  Backspace: 0x08, Tab: 0x09, Enter: 0x0D, Pause: 0x13, CapsLock: 0x14,
  Escape: 0x1B, Space: 0x20, PageUp: 0x21, PageDown: 0x22, End: 0x23, Home: 0x24,
  Left: 0x25, Up: 0x26, Right: 0x27, Down: 0x28, PrintScreen: 0x2C, Insert: 0x2D, Delete: 0x2E,
  LWindows: 0x5B, RWindows: 0x5C, ContextMenu: 0x5D,
  Numpad0: 0x60, Numpad1: 0x61, Numpad2: 0x62, Numpad3: 0x63, Numpad4: 0x64,
  Numpad5: 0x65, Numpad6: 0x66, Numpad7: 0x67, Numpad8: 0x68, Numpad9: 0x69,
  NumpadAsterisk: 0x6A, NumpadPlus: 0x6B, NumpadMinus: 0x6D, NumpadPeriod: 0x6E, NumpadSlash: 0x6F,
  F1: 0x70, F2: 0x71, F3: 0x72, F4: 0x73, F5: 0x74, F6: 0x75, F7: 0x76, F8: 0x77,
  F9: 0x78, F10: 0x79, F11: 0x7A, F12: 0x7B, F13: 0x7C, F14: 0x7D, F15: 0x7E, F16: 0x7F,
  F17: 0x80, F18: 0x81, F19: 0x82, F20: 0x83, F21: 0x84, F22: 0x85, F23: 0x86, F24: 0x87,
  NumLock: 0x90, ScrollLock: 0x91,
  LShift: 0xA0, RShift: 0xA1, LControl: 0xA2, RControl: 0xA3, LAlt: 0xA4, RAlt: 0xA5,
  Semicolon: 0xBA, Plus: 0xBB, Comma: 0xBC, Minus: 0xBD, Period: 0xBE, Slash: 0xBF, Backquote: 0xC0,
  OpenBracket: 0xDB, Backslash: 0xDC, CloseBracket: 0xDD, Quote: 0xDE,
  BrowserBack: 0xA6, BrowserForward: 0xA7, BrowserRefresh: 0xA8, BrowserHome: 0xAC,
  VolumeMute: 0xAD, VolumeDown: 0xAE, VolumeUp: 0xAF,
  MediaNext: 0xB0, MediaPrev: 0xB1, MediaStop: 0xB2, MediaPlay: 0xB3,
};

for (let i = 0; i < 26; i++) VK_CODES[String.fromCharCode(65 + i)] = 0x41 + i;
for (let i = 0; i <= 9; i++) VK_CODES[String(i)] = 0x30 + i;

export function inputVkCode(token) {
  const code = VK_CODES[token];
  return Number.isFinite(code) ? code : 0;
}

/* Reserved chiaki-ng keymap keys used only by Test -> Send. They are posted
   straight to the stream window, so MyInput never sees them, never enables
   mappings and never starts its cursor-capturing focus transition. F13-F20
   are not on a normal keyboard; the browser/media keys are virtual VKs. */
export const CHIAKI_TEST_KEYS = {
  cross: 'Back', circle: 'Forward', square: 'Refresh', triangle: 'Stop',
  dpad_up: 'F21', dpad_left: 'F22', dpad_right: 'F23', dpad_down: 'F24',
  l2: 'Volume Down', l1: 'Volume Up', r1: 'Media Next', r2: 'Media Previous',
  l3: 'Media Stop', r3: 'Toggle Media Play/Pause',
  create: 'Launch Mail', options: 'Launch Media',
  lstick_up: 'F13', lstick_down: 'F14', lstick_left: 'F15', lstick_right: 'F16',
  rstick_up: 'F17', rstick_down: 'F18', rstick_left: 'F19', rstick_right: 'F20',
};

/* chiaki registry value name for each Test control. PS and Touchpad are not
   here: they stay on profile keys so physical PS/Touchpad keep working. */
export const CHIAKI_TEST_KEYMAP_NAMES = {
  cross: 'cross', circle: 'moon', square: 'box', triangle: 'pyramid',
  dpad_up: 'd-pad_up', dpad_left: 'd-pad_left', dpad_right: 'd-pad_right', dpad_down: 'd-pad_down',
  l2: 'l2', l1: 'l1', r1: 'r1', r2: 'r2', l3: 'l3', r3: 'r3',
  create: 'share', options: 'options',
  lstick_up: 'left_stick_up', lstick_down: 'left_stick_down',
  lstick_left: 'left_stick_left', lstick_right: 'left_stick_right',
  rstick_up: 'right_stick_up', rstick_down: 'right_stick_down',
  rstick_left: 'right_stick_left', rstick_right: 'right_stick_right',
};

export const CHIAKI_SEQUENCE_VKS = {
  Back: 0xA6, Forward: 0xA7, Refresh: 0xA8, Stop: 0xA9,
  Search: 0xAA, Favorites: 0xAB, 'Home Page': 0xAC,
  'Volume Mute': 0xAD, 'Volume Down': 0xAE, 'Volume Up': 0xAF,
  'Media Next': 0xB0, 'Media Previous': 0xB1, 'Media Stop': 0xB2,
  'Toggle Media Play/Pause': 0xB3, 'Launch Mail': 0xB4, 'Launch Media': 0xB5,
};
for (let i = 13; i <= 24; i++) CHIAKI_SEQUENCE_VKS['F' + i] = 0x6F + i;

export function chiakiTestVk(controlId) {
  const sequence = CHIAKI_TEST_KEYS[controlId];
  return (sequence && CHIAKI_SEQUENCE_VKS[sequence]) || 0;
}

/* MyInput tokens that correspond to the virtual keys above. Reserve them so
   the Map editor cannot steal a Test key during normal gameplay. */
export const CHIAKI_RESERVED_INPUTS = [
  ...Object.values(CHIAKI_TEST_KEYS),
  'Browser.Back', 'Browser.Forward', 'Browser.Refresh', 'Browser.Stop',
  'Browser.Search', 'Browser.Favorites', 'Browser.Home',
  'Volume.Mute', 'Volume.Down', 'Volume.Up',
  'Media.Next', 'Media.Prev', 'Media.Stop', 'Media.Play',
];

export function inputToVk(token) {
  const code = inputVkCode(token);
  return '0x' + (code || 0xA4).toString(16).toUpperCase().padStart(2, '0');
}

/* ---------- profile normalisation ---------- */

const KNOWN_INPUTS = new Set([
  ...Object.values(KEY_TOKENS),
  'LButton', 'RButton', 'MButton', 'XButton1', 'XButton2',
]);

export function isKnownInput(token) {
  return !!token && KNOWN_INPUTS.has(token);
}

export function sanitizeProfileName(name) {
  const cleaned = String(name || 'gta6').trim().replace(/[\\/:*?"<>|]+/g, '').replace(/\s+/g, '-');
  return cleaned.slice(0, 48) || 'gta6';
}

export function normalizeProfile(raw) {
  const profile = createDefaultProfile();
  if (!raw || typeof raw !== 'object') return profile;

  if (typeof raw.profileName === 'string') profile.profileName = sanitizeProfileName(raw.profileName);
  if (typeof raw.displayName === 'string' && raw.displayName.trim()) profile.displayName = raw.displayName.trim().slice(0, 80);

  if (raw.mappings && typeof raw.mappings === 'object') {
    for (const control of CONTROLS) {
      const source = raw.mappings[control.id];
      if (!source) continue;
      const next = { primary: null, secondary: null };
      for (const slot of ['primary', 'secondary']) {
        const token = source[slot];
        if (typeof token === 'string' && isKnownInput(token)) next[slot] = token;
      }
      if (control.unmappable) { next.primary = null; next.secondary = null; }
      profile.mappings[control.id] = next;
    }
  }

  if (raw.settings && typeof raw.settings === 'object') {
    const s = raw.settings;
    const numberIn = (value, min, max, fallback) => {
      const n = Number(value);
      return Number.isFinite(n) && n >= min && n <= max ? n : fallback;
    };
    /* Profiles from the old two-slider model (lookSensitivity + maxSpeed)
       are reset to the new tuned defaults once. The old pair let one slider
       cancel the other, so preserving its apparent gain is not useful.
       Tuning v4 moves to the current response: a 0.20 output floor, no input
       deadzone, and 4000 counts/s full-stick speed. The old 3/1000/4 curve
       could not produce the current low-speed feel. */
    const hasAimSpeed = s.aimSpeed !== undefined && s.aimSpeed !== null && Number.isFinite(Number(s.aimSpeed));
    const tuningVersion = Number(s.tuningVersion) || 0;
    if (hasAimSpeed) {
      if (tuningVersion < 4) {
        profile.settings.aimSpeed = DEFAULT_SETTINGS.aimSpeed;
        profile.settings.maxSpeed = DEFAULT_SETTINGS.maxSpeed;
        profile.settings.responseExponent = DEFAULT_SETTINGS.responseExponent;
        profile.settings.smoothing = DEFAULT_SETTINGS.smoothing;
        profile.settings.deadzone = DEFAULT_SETTINGS.deadzone;
        profile.settings.stickFloor = DEFAULT_SETTINGS.stickFloor;
        profile.settings.preciseSensitivity = DEFAULT_SETTINGS.preciseSensitivity;
      } else {
        profile.settings.aimSpeed = numberIn(s.aimSpeed, 0.1, 10, profile.settings.aimSpeed);
        profile.settings.preciseSensitivity = numberIn(s.preciseSensitivity, 0.01, 1, profile.settings.preciseSensitivity);
        profile.settings.responseExponent = numberIn(s.responseExponent, 0.25, 3, profile.settings.responseExponent);
        profile.settings.maxSpeed = numberIn(s.maxSpeed, 50, 50000, profile.settings.maxSpeed);
        profile.settings.smoothing = numberIn(s.smoothing, 0, 60, profile.settings.smoothing);
        profile.settings.deadzone = numberIn(s.deadzone, 0, 1000, profile.settings.deadzone);
        profile.settings.stickFloor = numberIn(s.stickFloor, 0, 0.95, profile.settings.stickFloor);
      }
    }
    profile.settings.tuningVersion = 4;
    if (typeof s.invertY === 'boolean') profile.settings.invertY = s.invertY;
    profile.settings.walkStrength = numberIn(s.walkStrength, 0.05, 1, profile.settings.walkStrength);
    for (const key of ['preciseInput', 'freezeInput', 'vehicleToggleInput', 'driveToggleInput', 'walkModifierInput']) {
      if (isKnownInput(s[key]) && !isMouseInput(s[key])) profile.settings[key] = s[key];
    }
    /* Vehicle mouse-button remaps are controller control ids, not input
       tokens. "none" is the safe default for right click. */
    for (const key of ['vehicleLeftButton', 'vehicleRightButton']) {
      const value = s[key];
      if (value === 'none' || (typeof value === 'string' && VEHICLE_BUTTON_SET.has(value))) {
        profile.settings[key] = value;
      }
    }
    for (const key of ['vehicleExitOnInteract', 'vehicleBeep']) {
      if (typeof s[key] === 'boolean') profile.settings[key] = s[key];
    }
    /* The enable/disable hotkey is allowed to be a mouse button so the
       default can stay on middle mouse on every keyboard layout. */
    if (isKnownInput(s.enableToggleInput)) profile.settings.enableToggleInput = s.enableToggleInput;
    for (const key of ['startDisabled', 'hideCursor', 'boundCursor', 'autoReload']) {
      if (typeof s[key] === 'boolean') profile.settings[key] = s[key];
    }
    if (s.movement && typeof s.movement === 'object') {
      for (const key of ['forward', 'back', 'left', 'right']) {
        if (isKnownInput(s.movement[key]) && !isMouseInput(s.movement[key])) profile.settings.movement[key] = s.movement[key];
      }
    }

    /* One-time hotkey migration: the old default toggled mappings with
       LCtrl while R3 sat on middle mouse. Move R3 to a free keyboard key so
       middle mouse can become the universal enable/disable hotkey. */
    const hotkeyVersion = Number(s.hotkeyVersion) || 0;
    if (hotkeyVersion < 2) {
      if (!s.enableToggleInput || s.enableToggleInput === 'LControl') {
        profile.settings.enableToggleInput = DEFAULT_SETTINGS.enableToggleInput;
      }
      if (profile.settings.enableToggleInput === 'MButton' && profile.mappings.r3?.primary === 'MButton') {
        const taken = new Set();
        for (const control of CONTROLS) {
          const b = profile.mappings[control.id];
          if (!b) continue;
          if (b.primary) taken.add(b.primary);
          if (b.secondary) taken.add(b.secondary);
        }
        const fallback = ['G', 'H', 'J', 'K', 'N', 'X', 'Y'].find(token => !taken.has(token));
        profile.mappings.r3.primary = fallback || null;
      }
    }
    profile.settings.hotkeyVersion = 2;
  }

  /* Older profiles stored movement keys only in settings.movement. Copy them
     into the new stick-direction bindings the first time so the Map editor
     shows the keys that were already in use. */
  const rawMappings = raw.mappings && typeof raw.mappings === 'object' ? raw.mappings : null;
  const hasStickBindings = !!rawMappings && STICK_DIRECTION_IDS.some(id => rawMappings[id]);
  if (!hasStickBindings) {
    for (const [direction, id] of Object.entries(MOVEMENT_STICK_IDS)) {
      const token = profile.settings.movement[direction];
      profile.mappings[id] = { primary: isKnownInput(token) ? token : null, secondary: null };
    }
  }
  /* Profiles saved before the I/J/K/L defaults have empty right-stick
     bindings. Fill only free slots so a user's deliberate choices and other
     controls keep their keys. */
  for (const [id, token] of Object.entries({
    rstick_up: 'I', rstick_down: 'K', rstick_left: 'J', rstick_right: 'L',
  })) {
    const binding = profile.mappings[id];
    if (!binding || binding.primary) continue;
    const taken = CONTROLS.some(control => {
      if (control.id === id) return false;
      const other = profile.mappings[control.id];
      return !!other && (other.primary === token || other.secondary === token);
    });
    if (!taken) binding.primary = token;
  }
  syncMovementSettings(profile);

  if (raw.chiaki && typeof raw.chiaki === 'object') {
    if (['clean', 'spares'].includes(raw.chiaki.mode)) profile.chiaki.mode = raw.chiaki.mode;
    if (['controls', 'full'].includes(raw.chiaki.audioVideo)) profile.chiaki.audioVideo = raw.chiaki.audioVideo;
    if (STREAM_PRESETS[raw.chiaki.quality]) profile.chiaki.quality = raw.chiaki.quality;
    if (typeof raw.chiaki.hideCursor === 'boolean') profile.chiaki.hideCursor = raw.chiaki.hideCursor;
  }

  if (raw.appearance && ['midnight', 'classic', 'nebula'].includes(raw.appearance.theme)) {
    profile.appearance.theme = raw.appearance.theme;
  }

  return profile;
}

/* ---------- mapping helpers ---------- */

export function getBinding(profile, id) {
  return profile.mappings[id] || { primary: null, secondary: null };
}

export function bindingTokens(profile, id) {
  const b = getBinding(profile, id);
  return [b.primary, b.secondary].filter(Boolean);
}

export function countMapped(profile) {
  return CONTROLS.filter(c => !c.unmappable && bindingTokens(profile, c.id).length > 0).length;
}

export function findInputOwner(profile, token, exceptId = null) {
  if (!token) return null;
  for (const control of CONTROLS) {
    if (control.id === exceptId || control.unmappable) continue;
    const b = getBinding(profile, control.id);
    if (b.primary === token) return { id: control.id, slot: 'primary' };
    if (b.secondary === token) return { id: control.id, slot: 'secondary' };
  }
  return null;
}

export function reservedInputs(profile) {
  const s = profile.settings;
  const map = new Map();
  map.set(s.walkModifierInput, 'Walk modifier');
  map.set(s.driveToggleInput, 'Drive mode toggle');
  map.set(s.vehicleToggleInput, 'Vehicle mode toggle');
  map.set(s.preciseInput, 'Precise look');
  map.set(s.freezeInput, 'Freeze camera');
  map.set(s.enableToggleInput, 'Enable/disable mappings');
  map.set('Pause', 'Enable/disable mappings');
  for (const token of CHIAKI_RESERVED_INPUTS) map.set(token, 'Chiaki Test mode');
  return map;
}

export function assignBinding(profile, id, slot, token) {
  const next = clone(profile);
  const control = CONTROL_BY_ID[id];
  if (!control) return { profile, error: 'Unknown control.' };
  if (control.unmappable) return { profile, error: control.note + '.' };
  if (!['primary', 'secondary'].includes(slot)) return { profile, error: 'Unknown binding slot.' };
  if (token && !isKnownInput(token)) return { profile, error: 'That input is not supported by MyInput.' };
  if (token && control.id === 'touchpad' && isMouseInput(token)) {
    return { profile, error: 'The touchpad key is handled by chiaki-ng and must be a keyboard key.' };
  }
  if (token) {
    const reserved = reservedInputs(profile);
    if (reserved.has(token)) {
      return { profile, error: `${inputLabel(token, true)} is already used for “${reserved.get(token)}”.` };
    }
  }

  const mapping = next.mappings[id] || { primary: null, secondary: null };
  const otherSlot = slot === 'primary' ? 'secondary' : 'primary';
  if (token && mapping[otherSlot] === token) mapping[otherSlot] = null;

  let movedFrom = null;
  if (token) {
    const owner = findInputOwner(next, token, id);
    if (owner) {
      next.mappings[owner.id][owner.slot] = null;
      movedFrom = owner.id;
    }
  }
  mapping[slot] = token || null;
  next.mappings[id] = mapping;
  syncMovementSettings(next);
  return { profile: next, movedFrom, error: null };
}

export function clearBinding(profile, id) {
  const next = clone(profile);
  if (next.mappings[id]) next.mappings[id] = { primary: null, secondary: null };
  syncMovementSettings(next);
  return next;
}

export function resetBinding(profile, id) {
  const next = clone(profile);
  if (DEFAULT_MAPPINGS[id]) next.mappings[id] = clone(DEFAULT_MAPPINGS[id]);
  syncMovementSettings(next);
  return next;
}

export function validateProfile(profile) {
  const errors = [];
  const warnings = [];
  const seen = new Map();
  for (const control of CONTROLS) {
    if (control.unmappable) continue;
    const b = getBinding(profile, control.id);
    if (b.primary && b.secondary && b.primary === b.secondary) {
      errors.push(`${control.label}: the same key is assigned twice.`);
    }
    for (const slot of ['primary', 'secondary']) {
      const token = b[slot];
      if (!token) continue;
      if (seen.has(token)) {
        errors.push(`${inputLabel(token, true)} is assigned to both ${CONTROL_BY_ID[seen.get(token)].label} and ${control.label}.`);
      } else {
        seen.set(token, control.id);
      }
    }
    if (!b.primary && !b.secondary) warnings.push(`${control.label} is not mapped.`);
  }

  const reserved = reservedInputs(profile);
  for (const [token, reason] of seen) {
    if (reserved.has(token)) errors.push(`${inputLabel(token, true)} conflicts with “${reserved.get(token)}”.`);
  }

  const touchpad = getBinding(profile, 'touchpad');
  if (touchpad.primary && isMouseInput(touchpad.primary)) {
    errors.push('Touchpad must use a keyboard key (chiaki-ng cannot map a mouse button to it).');
  }

  if (!/^[A-Za-z0-9._-]+$/.test(profile.profileName)) {
    errors.push('Profile name may only contain letters, numbers, dots, dashes and underscores.');
  }
  const settingKeys = [
    ['preciseInput', 'Precise look'],
    ['freezeInput', 'Freeze camera'],
    ['vehicleToggleInput', 'Vehicle mode toggle'],
    ['driveToggleInput', 'Drive mode toggle'],
    ['walkModifierInput', 'Walk modifier'],
    ['enableToggleInput', 'Enable/disable mappings'],
  ];
  for (let i = 0; i < settingKeys.length; i++) {
    for (let j = i + 1; j < settingKeys.length; j++) {
      if (profile.settings[settingKeys[i][0]] === profile.settings[settingKeys[j][0]]) {
        errors.push(`${settingKeys[i][1]} and ${settingKeys[j][1]} cannot use the same key.`);
      }
    }
  }
  if (profile.settings.smoothing > 12) warnings.push('Smoothing above 12 ms adds noticeable camera lag.');
  if (profile.settings.aimSpeed < 0.30) warnings.push('An aim speed below 0.30 will feel very slow.');
  if (profile.settings.aimSpeed > 8.00) warnings.push('An aim speed above 8.00 may feel twitchy; lower the in-game sensitivity if needed.');
  if (profile.settings.responseExponent > 1.6) warnings.push('A response curve above 1.6 makes fast flicks feel inconsistent.');
  if (profile.settings.responseExponent < 0.55) warnings.push('A response curve below 0.55 can make slow aim jumpy.');
  if (profile.settings.maxSpeed < 200) warnings.push('A full-stick speed below 200 makes the camera reach full deflection very early.');
  if (profile.settings.maxSpeed > 4000) warnings.push('A full-stick speed above 4000 needs very large mouse movements to reach full deflection.');

  return { ok: errors.length === 0, errors, warnings };
}

/* ---------- config generation ---------- */

function formatNumber(value, digits = 2) {
  const n = Number(value);
  if (!Number.isFinite(n)) return '0';
  let text = n.toFixed(digits);
  if (text.indexOf('.') >= 0) {
    text = text.replace(/0+$/, '').replace(/\.$/, '');
  }
  return text;
}

export function generateMyInputIni(profile) {
  const p = normalizeProfile(profile);
  const s = p.settings;
  const lines = [];
  const used = new Set();
  const skipped = [];

  const add = (input, output, extra = '', { allowDuplicate = false } = {}) => {
    if (!input) return;
    if (used.has(input) && !allowDuplicate) {
      skipped.push(input);
      return;
    }
    used.add(input);
    lines.push(`${input} : ${output}${extra ? ' ' + extra : ''}`);
  };

  lines.push('##############################################################################################################');
  lines.push('# PS5 Games / PS5 Remote Play profile - generated by PS5KBM');
  lines.push('# MyInput: https://github.com/thisismypassport/myinput');
  lines.push('# chiaki-ng: https://github.com/chiaki-ng/chiaki-ng');
  lines.push('# Camera aim uses the mouseaim plugin installed beside MyInput.');
  lines.push('#');
  lines.push('# Mappings ' + (s.startDisabled ? 'start disabled. Press the enable/disable key in-game to activate them.' : 'start enabled. Press the enable/disable key to turn them off.'));
  lines.push('##############################################################################################################');
  lines.push('');
  lines.push('!Device1 = X360');
  if (s.hideCursor) lines.push('!HideCursor = True');
  if (s.boundCursor) lines.push('!BoundCursor = True');
  if (s.startDisabled) lines.push('!Disable = True');
  if (s.autoReload) lines.push('!AutoReload = True');
  lines.push('');

  lines.push('# ---- mouseaim plugin (continuous analog camera) ----');
  lines.push('# The plugin reads raw mouse deltas and drives the right stick through');
  lines.push('# custom keys. It replaces MyInput\'s stepped Mouse.* pulses.');
  lines.push('!mouseaim/enabled = true');
  lines.push(`!mouseaim/sensitivity = ${formatNumber(s.aimSpeed)}`);
  lines.push(`!mouseaim/maxspeed = ${formatNumber(s.maxSpeed, 0)}`);
  lines.push(`!mouseaim/exponent = ${formatNumber(s.responseExponent)}`);
  lines.push(`!mouseaim/smoothing = ${formatNumber(s.smoothing, 0)}`);
  lines.push(`!mouseaim/deadzone = ${formatNumber(s.deadzone, 0)}`);
  lines.push(`!mouseaim/floor = ${formatNumber(s.stickFloor)}`);
  lines.push(`!mouseaim/precision = ${formatNumber(s.preciseSensitivity)}`);
  lines.push(`!mouseaim/inverty = ${s.invertY ? 'true' : 'false'}`);
  lines.push(`!mouseaim/precisionkey = ${inputToVk(s.preciseInput)}`);
  lines.push(`!mouseaim/freezekey = ${inputToVk(s.freezeInput)}`);
  lines.push(`!mouseaim/vehiclekey = ${inputToVk(s.vehicleToggleInput)}`);
  lines.push(`!mouseaim/vehicleexit = ${s.vehicleExitOnInteract ? 'true' : 'false'}`);
  lines.push(`!mouseaim/vehiclebeep = ${s.vehicleBeep ? 'true' : 'false'}`);
  lines.push('!mouseaim/debug = false');
  /* Tells the plugin this profile supports the mapping-state probe below. */
  lines.push('!mouseaim/probeversion = 1');
  lines.push('');
  lines.push('# ---- Mouse look -> right stick (analog) ----');
  for (const [name, token] of [['right', 'R.Right'], ['left', 'R.Left'], ['up', 'R.Up'], ['down', 'R.Down']]) {
    lines.push(`mouseaim/${name}1 : %${token}`);
    lines.push(`mouseaim/${name}2 : %${token}`);
  }
  lines.push('');
  lines.push('# ---- Live mapping state probe (no controller output) ----');
  lines.push('# The plugin pulses probein while chiaki owns the foreground window.');
  lines.push('# probeout only fires when MyInput processes mappings, so the app can');
  lines.push('# tell enabled from disabled, including physical hotkey toggles.');
  lines.push('mouseaim/probein : mouseaim/probeout');
  lines.push('');
  lines.push('# ---- Mouse buttons -> controller buttons (mouseaim plugin) ----');
  let mouseLines = 0;
  for (const [token, name] of [['LButton', 'lmb'], ['RButton', 'rmb'], ['MButton', 'mmb'], ['XButton1', 'mb4'], ['XButton2', 'mb5']]) {
    const owner = findInputOwner(p, token);
    if (!owner) continue;
    const control = CONTROL_BY_ID[owner.id];
    if (!control || !control.token) continue;
    lines.push(`mouseaim/${name} : ${control.token}`);
    mouseLines++;
  }
  if (!mouseLines) lines.push('# No controller controls are assigned to mouse buttons.');
  lines.push('');

  lines.push('# ---- Vehicle mode (mouseaim plugin) ----');
  const vehicleToken = id => id === 'none' ? 'None' : (CONTROL_BY_ID[id]?.token || 'None');
  lines.push(`mouseaim/vleft : ${vehicleToken(s.vehicleLeftButton)}`);
  lines.push(`mouseaim/vright : ${vehicleToken(s.vehicleRightButton)}`);
  lines.push('# While vehicle mode is on, LMB/RMB drive the two outputs above.');
  lines.push('');

  lines.push('# ---- Movement (on foot) ----');
  const keyboardInputs = id => {
    const b = getBinding(p, id);
    return ['primary', 'secondary'].map(slot => b[slot]).filter(input => input && !isMouseInput(input));
  };
  for (const [id, token] of [
    ['lstick_up', '%L.Up'],
    ['lstick_down', '%L.Down'],
    ['lstick_left', '%L.Left'],
    ['lstick_right', '%L.Right'],
  ]) {
    const condition = id === 'lstick_up' || id === 'lstick_down' ? `?^~${s.driveToggleInput}` : '';
    for (const input of keyboardInputs(id)) add(input, token, condition);
  }
  add(s.walkModifierInput, '%Mod.L', `~ ${formatNumber(s.walkStrength)}`);
  lines.push('');
  lines.push(`# ---- Driving (${inputLabel(s.driveToggleInput, true)} toggled on) ----`);
  for (const [id, token] of [['lstick_up', '%RT'], ['lstick_down', '%LT']]) {
    for (const input of keyboardInputs(id)) add(input, token, `?^${s.driveToggleInput}`, { allowDuplicate: true });
  }
  add(s.driveToggleInput, 'None');
  lines.push('');

  lines.push('# ---- Right stick directional keys ----');
  let rightStickLines = 0;
  for (const id of ['rstick_up', 'rstick_down', 'rstick_left', 'rstick_right']) {
    const control = CONTROL_BY_ID[id];
    for (const input of keyboardInputs(id)) {
      add(input, control.token);
      rightStickLines++;
    }
  }
  if (!rightStickLines) lines.push('# No keyboard right-stick keys. Mouse aim stays available.');
  lines.push('');

  lines.push('# ---- Controller buttons ----');
  const order = ['cross', 'circle', 'square', 'triangle', 'dpad_up', 'dpad_left', 'dpad_right', 'dpad_down', 'l1', 'r1', 'l2', 'r2', 'l3', 'r3', 'create', 'options', 'ps'];
  for (const id of order) {
    const control = CONTROL_BY_ID[id];
    const b = getBinding(p, id);
    for (const slot of ['primary', 'secondary']) {
      if (!b[slot]) continue;
      /* Mouse buttons are emitted through the mouseaim plugin above. If they
         were also written here, MyInput would grab raw mouse input too. */
      if (isMouseInput(b[slot])) continue;
      add(b[slot], control.token);
    }
  }
  lines.push('');
  lines.push('# ---- Vehicle mode exit (mouseaim plugin) ----');
  const triangleInputs = keyboardInputs('triangle');
  if (s.vehicleExitOnInteract && triangleInputs.length) {
    for (const input of triangleInputs) {
      add(input, 'mouseaim/vehicleexit', '', { allowDuplicate: true });
    }
  } else if (s.vehicleExitOnInteract) {
    lines.push('# Triangle has no keyboard binding; automatic exit is unavailable.');
  } else {
    lines.push('# Automatic exit on Triangle is off.');
  }
  lines.push('');

  lines.push('# ---- Enable / disable the whole mapping set ----');
  lines.push('[ general');
  add(s.enableToggleInput, 'ToggleDisable');
  if (s.enableToggleInput !== 'Pause') add('Pause', 'ToggleDisable', '!Forward');
  lines.push(']');
  lines.push('');
  lines.push('# Touchpad is not a MyInput token. It is mapped through chiaki-ng (keymap/touchpad).');
  if (skipped.length) {
    lines.push(`# Duplicate inputs skipped: ${[...new Set(skipped)].map(inputLabel).join(', ')}`);
  }
  lines.push('');
  return lines.join('\r\n');
}

export function generateChiakiPlan(profile) {
  const p = normalizeProfile(profile);
  const touchpad = getBinding(p, 'touchpad').primary;
  const ps = getBinding(p, 'ps').primary;
  const keymap = {};
  const entries = [
    'touchpad', 'l2', 'l1', 'r1', 'r2', 'l3', 'r3', 'options', 'share', 'pyramid', 'ps',
    'left_stick_up', 'left_stick_down', 'left_stick_left', 'left_stick_right',
    'right_stick_up', 'right_stick_down', 'right_stick_left', 'right_stick_right',
  ];
  for (const entry of entries) keymap[entry] = '';

  /* Reserved virtual keys for every Test -> Send controller button. They
     bypass MyInput entirely, so Test mode never enables mappings or captures
     the cursor. */
  for (const [id, sequence] of Object.entries(CHIAKI_TEST_KEYS)) {
    keymap[CHIAKI_TEST_KEYMAP_NAMES[id]] = sequence;
  }
  /* Spare-button mode keeps its physical F-key layout for gameplay; Test
     sends reuse those same entries instead of the reserved virtual keys. */
  if (p.chiaki.mode === 'spares') {
    keymap.l2 = 'F1';
    keymap.l1 = 'F2';
    keymap.r1 = 'F3';
    keymap.r2 = 'F4';
    keymap.l3 = 'F5';
    keymap.r3 = 'F6';
    keymap.options = 'F7';
    keymap.share = 'F10';
    keymap.pyramid = 'F11';
  }
  /* PS and Touchpad stay on profile keys: those entries are also how the
     physical PS/Touchpad keys reach chiaki-ng during normal gameplay. */
  keymap.touchpad = inputToQt(touchpad);
  keymap.ps = inputToQt(ps);

  const quality = STREAM_PRESETS[p.chiaki.quality] || STREAM_PRESETS['1080p60'];

  return {
    settings: {
      keyboard_enabled: 1,
      mouse_touch_enabled: 0,
      audio_video_disabled: p.chiaki.audioVideo === 'full' ? 0 : 3,
      /* The bundled chiaki build has no UI for this (its settings dialog
         predates the option), so the profile owns the value: 1 keeps the
         pointer hidden over the stream, 0 shows a normal cursor (default). */
      hide_cursor: p.chiaki.hideCursor ? 1 : 0,
      resolution_local_ps5: quality.resolution,
      resolution_remote_ps5: quality.resolution,
      bitrate_local_ps5: quality.bitrate,
      bitrate_remote_ps5: quality.bitrate,
      fps_local_ps5: quality.fps,
      fps_remote_ps5: quality.fps,
      window_type: 'Selected Resolution',
    },
    keymap,
    notes: p.chiaki.mode === 'clean'
      ? 'Clean keymap: touchpad, PS and reserved virtual Test keys only, so chiaki-ng cannot double-fire your MyInput keys.'
      : 'F-key keymap: spare buttons stay on F1-F7 and F10-F11; other buttons use reserved virtual Test keys.',
  };
}

export function exportProfile(profile) {
  const p = normalizeProfile(profile);
  return JSON.stringify({
    ...p,
    appVersion: APP_VERSION,
    exportedAt: new Date().toISOString(),
  }, null, 2);
}

export function importProfile(text) {
  let raw;
  try { raw = JSON.parse(text); }
  catch { throw new Error('That file is not valid JSON.'); }
  if (!raw || typeof raw !== 'object') throw new Error('That file does not contain a profile.');
  if (raw.schema && !String(raw.schema).startsWith('dualsense-studio/')) {
    throw new Error('Unsupported profile format.');
  }
  return normalizeProfile(raw);
}

export function mappingRows(profile) {
  const rows = [];
  for (const group of CONTROL_GROUPS) {
    for (const control of CONTROLS.filter(c => c.group === group)) {
      const b = getBinding(profile, control.id);
      rows.push({
        id: control.id,
        label: control.label,
        group,
        token: control.token,
        note: control.note,
        primary: b.primary,
        secondary: b.secondary,
        unmappable: !!control.unmappable,
      });
    }
  }
  return rows;
}
