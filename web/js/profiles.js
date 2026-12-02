/* PS5KBM - profile library.
   Keeps every saved setup in one local library so the Map page can switch
   profiles instantly. Storage is intentionally plain localStorage; nothing
   leaves the machine. */

import { createDefaultProfile, normalizeProfile } from './mapping.js?v=1';

export const STORAGE_PROFILES = 'dualsenseStudio.profiles.v1';
const STORAGE_LEGACY_PROFILE = 'dualsenseStudio.profile.v1';
const LIBRARY_VERSION = 1;

function nowIso() {
  return new Date().toISOString();
}

function makeId() {
  try {
    if (globalThis.crypto?.randomUUID) return globalThis.crypto.randomUUID();
  } catch { /* fall through */ }
  return 'profile-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 8);
}

/* File names are deliberately conservative: they become the MyInput .ini name
   and are passed to myinput_inject.exe -c, so keep them ASCII and simple. */
export function slugifyProfileName(value) {
  const cleaned = String(value || '')
    .normalize('NFKD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 48)
    .replace(/-+$/g, '');
  return cleaned || 'profile';
}

function uniqueNameIn(profiles, desired, excludeId = null) {
  const base = slugifyProfileName(desired);
  const used = new Set(
    profiles
      .filter(entry => entry.id !== excludeId)
      .map(entry => String(entry.data?.profileName || '').toLowerCase()),
  );
  if (!used.has(base)) return base;
  const stem = base.slice(0, 43).replace(/-+$/g, '') || 'profile';
  let n = 2;
  while (used.has(`${stem}-${n}`)) n += 1;
  return `${stem}-${n}`;
}

export function previewProfileName(library, desired, excludeId = null) {
  return uniqueNameIn(library?.profiles || [], desired, excludeId);
}

function normalizeEntry(raw) {
  if (!raw || typeof raw !== 'object') return null;
  const data = normalizeProfile(raw.data || raw.profile || null);
  const createdAt = typeof raw.createdAt === 'string' ? raw.createdAt : nowIso();
  return {
    id: typeof raw.id === 'string' && raw.id ? raw.id : makeId(),
    createdAt,
    updatedAt: typeof raw.updatedAt === 'string' ? raw.updatedAt : createdAt,
    savedSignature: typeof raw.savedSignature === 'string' ? raw.savedSignature : '',
    savedPath: typeof raw.savedPath === 'string' ? raw.savedPath : '',
    registryApplied: !!raw.registryApplied,
    data,
  };
}

function buildLibrary(raw) {
  const profiles = [];
  const seenIds = new Set();
  const source = Array.isArray(raw?.profiles) ? raw.profiles : [];
  for (const item of source) {
    const entry = normalizeEntry(item);
    if (!entry) continue;
    if (seenIds.has(entry.id)) entry.id = makeId();
    seenIds.add(entry.id);
    entry.data.profileName = uniqueNameIn(profiles, entry.data.profileName || entry.data.displayName);
    profiles.push(entry);
  }
  if (!profiles.length) {
    const entry = normalizeEntry({ data: createDefaultProfile() });
    profiles.push(entry);
  }
  let activeId = typeof raw?.activeId === 'string' ? raw.activeId : '';
  if (!profiles.some(entry => entry.id === activeId)) activeId = profiles[0].id;
  return { version: LIBRARY_VERSION, activeId, profiles };
}

export function saveProfileLibrary(library) {
  try {
    localStorage.setItem(STORAGE_PROFILES, JSON.stringify(library));
    return true;
  } catch (err) {
    console.warn('Profile library save failed', err);
    return false;
  }
}

/* First run: migrate the old single-profile key instead of resetting the
   user's mappings. If there is no legacy profile, seed exactly one GTA VI
   default profile. */
export function loadProfileLibrary({ savedSignature = '', savedPath = '', registryApplied = false } = {}) {
  try {
    const raw = localStorage.getItem(STORAGE_PROFILES);
    if (raw) return buildLibrary(JSON.parse(raw));
  } catch (err) {
    console.warn('Profile library load failed', err);
  }

  let legacyData = null;
  try {
    const legacy = localStorage.getItem(STORAGE_LEGACY_PROFILE);
    if (legacy) legacyData = normalizeProfile(JSON.parse(legacy));
  } catch (err) {
    console.warn('Legacy profile migration failed', err);
  }

  const entry = normalizeEntry({
    data: legacyData || createDefaultProfile(),
    savedSignature,
    savedPath,
    registryApplied,
  });
  const library = { version: LIBRARY_VERSION, activeId: entry.id, profiles: [entry] };
  saveProfileLibrary(library);
  return library;
}

export function getProfileEntry(library, id) {
  return library?.profiles?.find(entry => entry.id === id) || null;
}

export function getActiveProfileEntry(library) {
  return getProfileEntry(library, library?.activeId) || library?.profiles?.[0] || null;
}

export function setActiveProfile(library, id) {
  if (!getProfileEntry(library, id)) return false;
  library.activeId = id;
  saveProfileLibrary(library);
  return true;
}

export function addProfileEntry(library, data, { displayName = '', profileName = '', activate = false } = {}) {
  const next = normalizeProfile(data);
  const cleanDisplay = String(displayName || '').trim();
  if (cleanDisplay) next.displayName = cleanDisplay.slice(0, 80);
  const wantedName = String(profileName || '').trim();
  next.profileName = uniqueNameIn(library.profiles, wantedName || next.profileName || next.displayName);
  const entry = normalizeEntry({ data: next });
  entry.data.profileName = uniqueNameIn(library.profiles, next.profileName);
  library.profiles.push(entry);
  if (activate) library.activeId = entry.id;
  saveProfileLibrary(library);
  return entry;
}

export function duplicateProfileEntry(library, id) {
  const source = getProfileEntry(library, id);
  if (!source) return null;
  const copy = JSON.parse(JSON.stringify(source.data));
  copy.displayName = `${source.data.displayName} · Copy`.slice(0, 80);
  copy.profileName = `${source.data.profileName}-copy`;
  return addProfileEntry(library, copy);
}

export function renameProfileEntry(library, id, { displayName, profileName }) {
  const entry = getProfileEntry(library, id);
  if (!entry) return null;
  const cleanDisplay = String(displayName || '').trim().slice(0, 80);
  if (!cleanDisplay) return null;
  entry.data.displayName = cleanDisplay;
  entry.data.profileName = uniqueNameIn(library.profiles, profileName || cleanDisplay, id);
  entry.updatedAt = nowIso();
  saveProfileLibrary(library);
  return entry;
}

export function deleteProfileEntry(library, id) {
  const index = library.profiles.findIndex(entry => entry.id === id);
  if (index < 0 || library.profiles.length <= 1) return false;
  library.profiles.splice(index, 1);
  if (library.activeId === id) {
    const next = library.profiles[Math.min(index, library.profiles.length - 1)];
    library.activeId = next.id;
  }
  saveProfileLibrary(library);
  return true;
}

export function profileInitials(name) {
  const words = String(name || '').trim().split(/\s+/).filter(Boolean);
  const letters = words.slice(0, 2).map(word => word[0]).join('');
  return (letters || 'P').toUpperCase();
}

/* Stable per-profile accent hue so cards and avatars stay recognisable. */
export function avatarHue(id) {
  let hash = 0;
  for (const ch of String(id || '')) hash = ((hash * 31) + ch.charCodeAt(0)) >>> 0;
  return (hash * 47) % 360;
}
