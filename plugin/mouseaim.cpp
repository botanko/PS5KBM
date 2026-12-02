/*
 * mouseaim - smooth relative mouse aim for MyInput + chiaki-ng.
 *
 * MyInput's built-in Mouse.* -> %R.* mappings emit short digital stick
 * pulses. That is fine for menus, but it makes camera aim feel stepped.
 * This plugin reads raw mouse deltas itself, turns mouse velocity into a
 * continuous analog stick vector, and exposes that vector through custom
 * MyInput keys (right1/right2, left1/left2, ...). The generated config maps
 * those keys to %R.Left/%R.Right/%R.Up/%R.Down with no fixed strength, so
 * MyInput passes the analog strength through to chiaki.
 *
 * Two custom keys are used per direction because MyInput only samples a
 * custom key's strength on a rising edge. The inactive key is pressed with
 * the new strength first, then the old key is released, so the gamepad
 * never sees an intermediate zero.
 *
 * The plugin also turns the five mouse buttons into custom keys. That lets
 * the profile remove every Mouse.* source from the config, which in turn
 * stops MyInput from registering raw mouse input and fighting this plugin.
 *
 * A small probe mapping (probein -> probeout) lets the desktop app read the
 * live G.Disable state. MyInput exposes no IPC for it, so the plugin pulses a
 * source key while chiaki owns the foreground window. A destination callback
 * only fires when mappings are actually processed, and the result is
 * published through named shared memory for the app.
 *
 * Built for MyInput's plugin ABI (MIT licensed). See MyInputHook.h.
 */

#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <timeapi.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>

#include "MyInputHook.h"

/* ------------------------------------------------------------------ */
/* MyInput ABI                                                         */
/* ------------------------------------------------------------------ */

struct MyInputApi {
    MyInputHook_LogFn Log;
    MyInputHook_PostInDllThreadFn PostInDllThread;
    MyInputHook_RegisterCustomKeyFn RegisterCustomKey;
    MyInputHook_UpdateCustomKeyFn UpdateCustomKey;
    MyInputHook_RegisterCustomVarFn RegisterCustomVar;
    MyInputHook_RegisterConfigCallbackFn RegisterConfigCallback;
    MyInputHook_WaitInitFn WaitInit;
};

static MyInputApi g_api;
static HINSTANCE g_hinst = nullptr;
static LARGE_INTEGER g_qpcFreq;

static double QpcNow() {
    LARGE_INTEGER counter;
    QueryPerformanceCounter(&counter);
    return (double)counter.QuadPart / (double)g_qpcFreq.QuadPart;
}

/* ------------------------------------------------------------------ */
/* Tunables (all touched only on MyInput's DLL thread)                 */
/* ------------------------------------------------------------------ */

struct Settings {
    bool enabled;
    double sensitivity;
    double maxSpeed;
    double exponent;
    double smoothingMs;
    double deadzone;
    double stickFloor;
    double precision;
    bool invertY;
    int precisionKey;
    int freezeKey;
    int vehicleKey;
    bool vehicleExitOnInteract;
    bool vehicleBeep;
    bool debug;
};

static Settings g_settings;

static void ResetSettings() {
    g_settings.enabled = true;
    /* These defaults are tuned for smooth, low-latency camera control:
       5.0 sensitivity, 4000 counts/s full-stick speed, 0.8 curve and a 0.20
       output floor. The floor keeps fine aim just above the game's own
       stick deadzone instead of requiring a large initial push. */
    g_settings.sensitivity = 5.0;
    g_settings.maxSpeed = 4000.0;
    g_settings.exponent = 0.8;
    g_settings.smoothingMs = 4.0;
    g_settings.deadzone = 0.0;
    g_settings.stickFloor = 0.20;
    g_settings.precision = 1.0;
    g_settings.invertY = false;
    g_settings.precisionKey = VK_LMENU;
    g_settings.freezeKey = 'V';
    g_settings.vehicleKey = 'B';
    g_settings.vehicleExitOnInteract = true;
    g_settings.vehicleBeep = false;
    g_settings.debug = false;
}

/* ------------------------------------------------------------------ */
/* Custom keys                                                         */
/* ------------------------------------------------------------------ */

struct DirKeys {
    void *key[2];
    unsigned char downMask;
    double applied;
};

static DirKeys g_xPos; /* right */
static DirKeys g_xNeg; /* left  */
static DirKeys g_yPos; /* up    */
static DirKeys g_yNeg; /* down  */

enum {
    BTN_LMB = 0,
    BTN_RMB = 1,
    BTN_MMB = 2,
    BTN_MB4 = 3,
    BTN_MB5 = 4,
    BTN_COUNT = 5
};

static void *g_buttonKeys[BTN_COUNT];
static void *g_buttonTarget[BTN_COUNT];
static bool g_buttonDown[BTN_COUNT];

/* Vehicle mode. The plugin owns the mode switch because it sees the raw
   mouse buttons; MyInput only receives the resulting custom keys. */
static void *g_vehicleLeftKey = nullptr;
static void *g_vehicleRightKey = nullptr;
static void *g_vehicleExitKey = nullptr;
static bool g_vehicle = false;
static bool g_vehicleKeyDown = false;
static bool g_vehicleExitRequested = false;

/* ------------------------------------------------------------------ */
/* Mapping-state probe shared with the desktop app                     */
/* ------------------------------------------------------------------ */

#define MAPPINGS_STATE_MAGIC 0x5741534Du
#define MAPPINGS_STATE_VERSION 1u

enum MappingsProbeState {
    PROBE_STATE_UNKNOWN = 0,
    PROBE_STATE_ENABLED = 1,
    PROBE_STATE_DISABLED = 2
};

#pragma pack(push, 4)
struct MappingsStateShared {
    unsigned int Magic;
    unsigned int Version;
    unsigned int Size;
    volatile LONG Sequence;
    volatile LONG State;       /* MappingsProbeState */
    volatile LONG Configured;  /* profile contains the probe mapping */
    volatile LONG Foreground;  /* chiaki owns the foreground window */
    volatile LONG Fresh;       /* enabled was confirmed a moment ago */
    volatile LONG Revision;    /* bumped whenever State changes */
    volatile ULONG StateTick;  /* GetTickCount of the last State change */
    volatile ULONG AckTick;    /* GetTickCount of the last probe ack */
    volatile ULONG UpdatedTick;
    unsigned int Pid;
};
#pragma pack(pop)

/* Probe state. Everything here is touched on MyInput's DLL thread only. */
static const DWORD PROBE_PULSE_MS = 40;
static const DWORD PROBE_WIDTH_MS = 12;
static const DWORD PROBE_FRESH_MS = 250;
static const DWORD PROBE_GRACE_MS = 350;

static void *g_probeIn = nullptr;
static void *g_probeOut = nullptr;
static HANDLE g_stateMapping = nullptr;
static MappingsStateShared *g_stateView = nullptr;
static bool g_probeConfigured = false;
static bool g_probeAckSeen = false;
static bool g_probePulseActive = false;
static DWORD g_probePulseStart = 0;
static DWORD g_probeLastPulse = 0;
static DWORD g_probeAckTick = 0;
static DWORD g_probeGraceUntil = 0;
static unsigned int g_probeAckCount = 0;
static unsigned int g_probeSeenAckCount = 0;
static unsigned int g_probePulses = 0;
static bool g_probeForeground = false;
static int g_probeState = PROBE_STATE_UNKNOWN;
static int g_publishedState = PROBE_STATE_UNKNOWN;

static void LogLine(const char *text) {
    if (g_api.Log) {
        g_api.Log(text, -1, 'd');
    }
}

static void LogError(const char *text) {
    if (g_api.Log) {
        g_api.Log(text, -1, 'e');
    }
}

static void UpdateKey(void *key, bool down, double strength) {
    if (!key) {
        return;
    }

    MyInputHook_KeyInfo info;
    memset(&info, 0, sizeof(info));
    info.Down = down;
    info.Time = GetTickCount();
    info.Strength = down ? strength : 0.0;

    if (g_settings.debug) {
        char buffer[128];
        sprintf_s(buffer, sizeof(buffer), "mouseaim: key %p down=%d strength=%.3f",
                  key, down ? 1 : 0, info.Strength);
        LogLine(buffer);
    }

    g_api.UpdateCustomKey(key, &info);
}

static void ApplyDir(DirKeys &dir, double strength) {
    const double zeroEpsilon = 0.0005;
    const double changeEpsilon = 0.008;

    if (strength <= zeroEpsilon) {
        if (dir.downMask) {
            for (int i = 0; i < 2; i++) {
                if (dir.downMask & (1u << i)) {
                    UpdateKey(dir.key[i], false, 0.0);
                }
            }
            dir.downMask = 0;
        }
        dir.applied = 0.0;
        return;
    }

    if (strength > 1.0) {
        strength = 1.0;
    }

    if (!dir.downMask) {
        UpdateKey(dir.key[0], true, strength);
        dir.downMask = 1u;
        dir.applied = strength;
        return;
    }

    if (fabs(strength - dir.applied) < changeEpsilon) {
        return;
    }

    int active = (dir.downMask & 1u) ? 0 : 1;
    int next = 1 - active;

    /* Press the new key first, then release the old one. MyInput's axis
       output takes the maximum of the slots, so the gamepad never sees a
       zero between the two reports. */
    UpdateKey(dir.key[next], true, strength);
    dir.downMask |= (unsigned char)(1u << next);
    UpdateKey(dir.key[active], false, 0.0);
    dir.downMask &= (unsigned char)~(1u << active);
    dir.applied = strength;
}

static void ApplyAxis(DirKeys &pos, DirKeys &neg, double value) {
    if (value > 0.0005) {
        ApplyDir(pos, value);
        ApplyDir(neg, 0.0);
    } else if (value < -0.0005) {
        ApplyDir(neg, -value);
        ApplyDir(pos, 0.0);
    } else {
        ApplyDir(pos, 0.0);
        ApplyDir(neg, 0.0);
    }
}

static void ReleaseButtons() {
    for (int i = 0; i < BTN_COUNT; i++) {
        if (g_buttonTarget[i]) {
            UpdateKey(g_buttonTarget[i], false, 0.0);
            g_buttonTarget[i] = nullptr;
        }
        g_buttonDown[i] = false;
    }
}

static void ReleaseAll() {
    ApplyAxis(g_xPos, g_xNeg, 0.0);
    ApplyAxis(g_yPos, g_yNeg, 0.0);
    ReleaseButtons();
}

/* Mouse buttons are remapped while vehicle mode is on. On foot the plugin
   keeps the original lmb/rmb custom keys, so MyInput's on-foot profile is
   unchanged; in a vehicle it drives the vleft/vright keys instead. */
static void *ButtonTarget(int index) {
    if (index == BTN_LMB) {
        return g_vehicle ? g_vehicleLeftKey : g_buttonKeys[BTN_LMB];
    }
    if (index == BTN_RMB) {
        return g_vehicle ? g_vehicleRightKey : g_buttonKeys[BTN_RMB];
    }
    return g_buttonKeys[index];
}

static void UpdateButtons(unsigned int mask) {
    for (int i = 0; i < BTN_COUNT; i++) {
        bool down = (mask & (1u << i)) != 0;
        void *target = down ? ButtonTarget(i) : nullptr;
        if (target != g_buttonTarget[i]) {
            if (g_buttonTarget[i]) {
                UpdateKey(g_buttonTarget[i], false, 0.0);
            }
            if (target) {
                UpdateKey(target, true, 1.0);
            }
            g_buttonTarget[i] = target;
        }
        g_buttonDown[i] = down;
    }
}

static void SetVehicleMode(bool on) {
    if (on == g_vehicle) {
        return;
    }
    g_vehicle = on;
    /* Drop every mouse button so a key held across the switch cannot stay
       stuck in the old mode. The next tick re-presses it if still held. */
    ReleaseButtons();
    if (g_settings.vehicleBeep) {
        Beep(on ? 880 : 520, 45);
    }
    if (g_settings.debug) {
        char buffer[96];
        sprintf_s(buffer, sizeof(buffer), "mouseaim: vehicle mode %s", on ? "on" : "off");
        LogLine(buffer);
    }
}

/* Triangle is mapped to this output-only custom key by the generated ini.
   MyInput calls it only while mappings are active, so the mode never
   changes while the stream is paused or mappings are disabled. */
static void OnVehicleExit(const MyInputHook_KeyInfo *info, void *) {
    if (!info || !info->Down) {
        return;
    }
    if (!g_settings.vehicleExitOnInteract || !g_vehicle) {
        return;
    }
    /* Do not touch custom keys from inside MyInput's own callback. The next
       tick performs the switch on the normal plugin path. */
    g_vehicleExitRequested = true;
}

/* probeout only fires when MyInput actually processes the mapping. Disabled
   mappings and a paused (background) stream never reach this callback. */
static void OnProbeOut(const MyInputHook_KeyInfo *info, void *) {
    if (info && info->Down) {
        g_probeAckCount++;
    }
}

static void ResetProbeTracking() {
    g_probeConfigured = false;
    g_probeAckSeen = false;
    g_probePulseActive = false;
    g_probePulses = 0;
    g_probeAckTick = 0;
    g_probeAckCount = 0;
    g_probeSeenAckCount = 0;
    g_probeForeground = false;
    g_probeState = PROBE_STATE_UNKNOWN;
    g_probeGraceUntil = GetTickCount() + PROBE_GRACE_MS;
}

/* ------------------------------------------------------------------ */
/* Shared input state (control thread -> DLL thread)                   */
/* ------------------------------------------------------------------ */

struct InputState {
    int64_t dx;
    int64_t dy;
    unsigned int buttons;
};

static CRITICAL_SECTION g_inputLock;
static bool g_inputLockReady = false;
static InputState g_input;

static volatile LONG g_tickPosted = 0;
static volatile LONG g_reregister = 0;
static volatile LONG g_stop = 0;
static HANDLE g_stopEvent = nullptr;
static HWND g_rawWindow = nullptr;
static HANDLE g_thread = nullptr;

/* DLL-thread-only state */
static double g_lastTick = 0.0;
static double g_vx = 0.0;
static double g_vy = 0.0;
static int g_resetRequested = 0;
static int g_lastConfigGeneration = 0;
static int g_configGeneration = 0;
static DWORD g_lastDebugLog = 0;
static DWORD g_lastAimLog = 0;

static BOOL CALLBACK FindVisibleOurWindow(HWND window, LPARAM context) {
    DWORD pid = 0;
    GetWindowThreadProcessId(window, &pid);
    if (pid != GetCurrentProcessId() || !IsWindowVisible(window)) {
        return TRUE;
    }

    *reinterpret_cast<bool *>(context) = true;
    return FALSE;
}

static bool IsOurProcessForeground() {
    HWND foreground = GetForegroundWindow();
    if (!foreground) {
        return false;
    }

    DWORD pid = 0;
    GetWindowThreadProcessId(foreground, &pid);
    if (pid == GetCurrentProcessId()) {
        return true;
    }

    /* PS5KBM hosts the chiaki window as a child. In that case the foreground
       window belongs to the PS5KBM process, so accept any visible window of
       ours inside the foreground window's root. When the Stream tab is hidden,
       our child is hidden too and aim stays off. */
    HWND root = GetAncestor(foreground, GA_ROOT);
    if (!root) {
        root = foreground;
    }

    bool found = false;
    EnumChildWindows(root, FindVisibleOurWindow, reinterpret_cast<LPARAM>(&found));
    return found;
}

/* MyInput pauses mappings unless GetForegroundWindow() belongs to its own
   process (Always is off in generated profiles). The probe must use the same
   rule, otherwise a studio window in front would look like a disabled set. */
static bool IsDirectForeground() {
    HWND foreground = GetForegroundWindow();
    if (!foreground) {
        return false;
    }

    DWORD pid = 0;
    GetWindowThreadProcessId(foreground, &pid);
    return pid == GetCurrentProcessId();
}

static bool TickReached(DWORD now, DWORD target) {
    return (LONG)(now - target) >= 0;
}

static void PublishMappingsState(int state, bool fresh) {
    if (!g_stateView) {
        return;
    }

    MappingsStateShared *shared = g_stateView;
    LONG sequence = shared->Sequence;
    InterlockedExchange(&shared->Sequence, sequence + 1);
    MemoryBarrier();

    if (state != g_publishedState) {
        g_publishedState = state;
        InterlockedIncrement(&shared->Revision);
        shared->StateTick = GetTickCount();
    }

    shared->State = state;
    shared->Configured = g_probeConfigured ? 1 : 0;
    shared->Foreground = g_probeForeground ? 1 : 0;
    shared->Fresh = fresh ? 1 : 0;
    shared->AckTick = g_probeAckSeen ? g_probeAckTick : 0;
    shared->UpdatedTick = GetTickCount();
    shared->Pid = GetCurrentProcessId();

    MemoryBarrier();
    InterlockedExchange(&shared->Sequence, sequence + 2);
}

static void CreateMappingsState() {
    wchar_t name[128];
    swprintf_s(name, L"Local\\PS5KBMMappingsState.%lu",
               (unsigned long)GetCurrentProcessId());

    g_stateMapping = CreateFileMappingW(INVALID_HANDLE_VALUE, nullptr, PAGE_READWRITE,
                                        0, (DWORD)sizeof(MappingsStateShared), name);
    if (!g_stateMapping) {
        char buffer[160];
        sprintf_s(buffer, sizeof(buffer),
                  "mouseaim: mapping state creation failed (%lu).",
                  (unsigned long)GetLastError());
        LogError(buffer);
        return;
    }

    g_stateView = (MappingsStateShared *)MapViewOfFile(
        g_stateMapping, FILE_MAP_ALL_ACCESS, 0, 0, sizeof(MappingsStateShared));
    if (!g_stateView) {
        LogError("mouseaim: mapping state view failed.");
        CloseHandle(g_stateMapping);
        g_stateMapping = nullptr;
        return;
    }

    memset(g_stateView, 0, sizeof(MappingsStateShared));
    g_stateView->Magic = MAPPINGS_STATE_MAGIC;
    g_stateView->Version = MAPPINGS_STATE_VERSION;
    g_stateView->Size = (unsigned int)sizeof(MappingsStateShared);
    g_stateView->Pid = GetCurrentProcessId();
    g_publishedState = PROBE_STATE_UNKNOWN;

    LogLine("mouseaim: mapping state shared memory ready.");
}

static void UpdateProbe() {
    DWORD now = GetTickCount();
    bool foreground = IsDirectForeground();

    if (foreground != g_probeForeground) {
        g_probeForeground = foreground;
        g_probePulses = 0;
        if (g_probePulseActive) {
            g_probePulseActive = false;
            UpdateKey(g_probeIn, false, 0.0);
        }
        if (foreground) {
            /* Resync the source key. MyInput ignores updates while paused,
               so a pulse interrupted by focus loss can leave AsyncDown set;
               an explicit release makes the next pulse a fresh press. */
            UpdateKey(g_probeIn, false, 0.0);
            g_probeGraceUntil = now + PROBE_GRACE_MS;
        }
    }

    if (g_probeConfigured && foreground &&
        !g_probePulseActive && (DWORD)(now - g_probeLastPulse) >= PROBE_PULSE_MS) {
        g_probePulseActive = true;
        g_probePulseStart = now;
        g_probeLastPulse = now;
        g_probePulses++;
        UpdateKey(g_probeIn, true, 1.0);
    }

    if (g_probePulseActive && (DWORD)(now - g_probePulseStart) >= PROBE_WIDTH_MS) {
        g_probePulseActive = false;
        UpdateKey(g_probeIn, false, 0.0);
    }

    /* The destination callback runs synchronously inside UpdateKey above, so
       a pulse that MyInput processes is visible right here. */
    if (g_probeAckCount != g_probeSeenAckCount) {
        g_probeSeenAckCount = g_probeAckCount;
        g_probeAckTick = now;
        g_probeAckSeen = true;
    }

    int state = PROBE_STATE_UNKNOWN;
    bool fresh = false;

    if (g_probeConfigured) {
        DWORD ackAge = (DWORD)(now - g_probeAckTick);
        bool ackFresh = g_probeAckSeen && ackAge <= PROBE_FRESH_MS;

        if (foreground) {
            if (ackFresh) {
                state = PROBE_STATE_ENABLED;
                fresh = true;
            } else if (g_probePulses > 0 && TickReached(now, g_probeGraceUntil)) {
                state = PROBE_STATE_DISABLED;
            } else {
                /* Reload or focus transition in progress: keep the previous
                   answer instead of guessing for a few frames. */
                state = g_probeState;
            }
        } else {
            /* Mappings are paused in the background. Publish the last
               confirmed value so the app can still show it. */
            state = g_probeState;
        }
    }

    g_probeState = state;
    PublishMappingsState(state, fresh);
}

static double ClampDouble(double value, double low, double high) {
    if (value < low) {
        return low;
    }
    if (value > high) {
        return high;
    }
    return value;
}

static void Tick(void *) {
    InterlockedExchange(&g_tickPosted, 0);

    if (g_stop) {
        return;
    }

    DWORD now = GetTickCount();
    double nowSeconds = QpcNow();
    double dt;
    if (g_lastTick == 0.0) {
        dt = 0.004;
    } else {
        dt = nowSeconds - g_lastTick;
    }
    g_lastTick = nowSeconds;

    if (dt < 0.001) {
        dt = 0.001;
    } else if (dt > 0.1) {
        /* The DLL thread was stalled. Do not turn the accumulated delta
           into one huge velocity spike. */
        g_vx = 0.0;
        g_vy = 0.0;
        if (g_inputLockReady) {
            EnterCriticalSection(&g_inputLock);
            g_input.dx = 0;
            g_input.dy = 0;
            LeaveCriticalSection(&g_inputLock);
        }
        dt = 0.004;
    }

    InputState input;
    if (g_inputLockReady) {
        EnterCriticalSection(&g_inputLock);
        input = g_input;
        g_input.dx = 0;
        g_input.dy = 0;
        LeaveCriticalSection(&g_inputLock);
    } else {
        memset(&input, 0, sizeof(input));
    }

    if (g_resetRequested) {
        g_resetRequested = 0;
        g_vx = 0.0;
        g_vy = 0.0;
        g_vehicle = false;
        g_vehicleKeyDown = false;
        g_vehicleExitRequested = false;
        ReleaseAll();
    }

    if (g_configGeneration != g_lastConfigGeneration) {
        g_lastConfigGeneration = g_configGeneration;
        g_vx = 0.0;
        g_vy = 0.0;
        g_vehicle = false;
        g_vehicleKeyDown = false;
        g_vehicleExitRequested = false;
        ReleaseAll();
    }

    /* Runs even when aim is off or the stream is in the background: the app
       still needs the last known enabled/disabled state. */
    UpdateProbe();

    if (g_settings.debug && (DWORD)(now - g_lastDebugLog) >= 1000) {
        g_lastDebugLog = now;
        char buffer[192];
        sprintf_s(buffer, sizeof(buffer),
                  "mouseaim: tick dt=%.1fms dx=%lld dy=%lld fg=%d enabled=%d "
                  "probe=%d state=%d pulses=%u",
                  dt * 1000.0, (long long)input.dx, (long long)input.dy,
                  IsOurProcessForeground() ? 1 : 0, g_settings.enabled ? 1 : 0,
                  g_probeConfigured ? 1 : 0, g_probeState, g_probePulses);
        LogLine(buffer);
    }

    if (!g_settings.enabled || !IsOurProcessForeground()) {
        g_vx = 0.0;
        g_vy = 0.0;
        g_vehicleKeyDown = false;
        g_vehicleExitRequested = false;
        ApplyAxis(g_xPos, g_xNeg, 0.0);
        ApplyAxis(g_yPos, g_yNeg, 0.0);
        UpdateButtons(0);
        return;
    }

    /* Vehicle mode is a plugin-owned toggle: the key is read directly so it
       works no matter which controller key it is also bound to. */
    bool vehicleKeyDown = false;
    if (g_settings.vehicleKey > 0) {
        SHORT vehicleState = GetAsyncKeyState(g_settings.vehicleKey);
        vehicleKeyDown = (vehicleState & 0x8000) != 0;
    }
    if (vehicleKeyDown && !g_vehicleKeyDown) {
        SetVehicleMode(!g_vehicle);
    }
    g_vehicleKeyDown = vehicleKeyDown;

    if (g_vehicleExitRequested) {
        g_vehicleExitRequested = false;
        if (g_settings.vehicleExitOnInteract && g_vehicle) {
            SetVehicleMode(false);
        }
    }

    UpdateButtons(input.buttons);

    /* Hold-to-freeze. While the key is down, discard the accumulated mouse
       delta and center the right stick, so the camera stays exactly where it
       was instead of drifting or being replayed when the key is released.
       Buttons still work; only aim is frozen. */
    bool freezeHeld = false;
    if (g_settings.freezeKey > 0) {
        SHORT freezeState = GetAsyncKeyState(g_settings.freezeKey);
        if (freezeState & 0x8000) {
            freezeHeld = true;
        }
    }
    if (freezeHeld) {
        g_vx = 0.0;
        g_vy = 0.0;
        ApplyAxis(g_xPos, g_xNeg, 0.0);
        ApplyAxis(g_yPos, g_yNeg, 0.0);
        return;
    }

    double instX = (double)input.dx / dt;
    double instY = (double)input.dy / dt;
    instX = ClampDouble(instX, -200000.0, 200000.0);
    instY = ClampDouble(instY, -200000.0, 200000.0);

    double alpha = 1.0;
    if (g_settings.smoothingMs > 0.001) {
        double tau = g_settings.smoothingMs / 1000.0;
        alpha = 1.0 - exp(-dt / tau);
        alpha = ClampDouble(alpha, 0.0, 1.0);
    }

    g_vx += (instX - g_vx) * alpha;
    g_vy += (instY - g_vy) * alpha;

    double speed = sqrt(g_vx * g_vx + g_vy * g_vy);
    double effectiveSpeed = speed;
    if (g_settings.deadzone > 0.0) {
        effectiveSpeed = speed > g_settings.deadzone ? speed - g_settings.deadzone : 0.0;
    }

    double sx = 0.0;
    double sy = 0.0;

    if (effectiveSpeed > 0.0 && speed > 0.0) {
        double maxSpeed = g_settings.maxSpeed;
        if (maxSpeed < 1.0) {
            maxSpeed = 1.0;
        }

        /* Mouse look response shape:
           magnitude = speed / fullSpeed * sensitivity
           out       = floor + (1 - floor) * magnitude^curve
           The floor is an output offset, not an input deadzone, so a slow
           movement still produces a usable stick value. */
        double magnitude = (effectiveSpeed / maxSpeed) * g_settings.sensitivity;
        if (magnitude >= 0.01) {
            double shaped = magnitude;
            if (fabs(g_settings.exponent - 1.0) > 0.001) {
                shaped = pow(magnitude, g_settings.exponent);
            }
            double floor = ClampDouble(g_settings.stickFloor, 0.0, 0.95);
            shaped = floor + (1.0 - floor) * shaped;
            shaped = ClampDouble(shaped, 0.0, 1.0);

            sx = shaped * (g_vx / speed);
            sy = shaped * (-g_vy / speed);

            if (g_settings.invertY) {
                sy = -sy;
            }

            /* Precision is deliberately tied to the configured key only. Mouse
               buttons are game inputs here (RMB is usually aim), so holding RMB
               must not silently cut the camera speed. */
            bool precisionHeld = false;
            if (g_settings.precisionKey > 0) {
                SHORT state = GetAsyncKeyState(g_settings.precisionKey);
                if (state & 0x8000) {
                    precisionHeld = true;
                }
            }

            if (precisionHeld) {
                double factor = ClampDouble(g_settings.precision, 0.01, 1.0);
                sx *= factor;
                sy *= factor;
            }
        } else {
            /* Below the 0.01 magnitude gate: drop the smoothed velocity so
               tiny drift cannot accumulate into a jump. */
            g_vx = 0.0;
            g_vy = 0.0;
        }
    }

    ApplyAxis(g_xPos, g_xNeg, sx);
    ApplyAxis(g_yPos, g_yNeg, sy);

    if (g_settings.debug && (DWORD)(now - g_lastAimLog) >= 1000) {
        g_lastAimLog = now;
        char buffer[192];
        sprintf_s(buffer, sizeof(buffer),
                  "mouseaim: aim vx=%.0f vy=%.0f speed=%.0f stick=%.3f,%.3f buttons=0x%X",
                  g_vx, g_vy, speed, sx, sy, input.buttons);
        LogLine(buffer);
    }
}

/* ------------------------------------------------------------------ */
/* Raw input capture (control thread)                                  */
/* ------------------------------------------------------------------ */

static void AccumulateMouse(const RAWMOUSE &mouse) {
    if (!g_inputLockReady) {
        return;
    }

    EnterCriticalSection(&g_inputLock);

    if ((mouse.usFlags & MOUSE_MOVE_ABSOLUTE) == 0) {
        g_input.dx += mouse.lLastX;
        g_input.dy += mouse.lLastY;

        if (g_input.dx > 2000000) g_input.dx = 2000000;
        if (g_input.dx < -2000000) g_input.dx = -2000000;
        if (g_input.dy > 2000000) g_input.dy = 2000000;
        if (g_input.dy < -2000000) g_input.dy = -2000000;
    }

    if (mouse.usButtonFlags & RI_MOUSE_LEFT_BUTTON_DOWN)   g_input.buttons |= (1u << BTN_LMB);
    if (mouse.usButtonFlags & RI_MOUSE_LEFT_BUTTON_UP)     g_input.buttons &= ~(1u << BTN_LMB);
    if (mouse.usButtonFlags & RI_MOUSE_RIGHT_BUTTON_DOWN)  g_input.buttons |= (1u << BTN_RMB);
    if (mouse.usButtonFlags & RI_MOUSE_RIGHT_BUTTON_UP)    g_input.buttons &= ~(1u << BTN_RMB);
    if (mouse.usButtonFlags & RI_MOUSE_MIDDLE_BUTTON_DOWN) g_input.buttons |= (1u << BTN_MMB);
    if (mouse.usButtonFlags & RI_MOUSE_MIDDLE_BUTTON_UP)   g_input.buttons &= ~(1u << BTN_MMB);
    if (mouse.usButtonFlags & RI_MOUSE_BUTTON_4_DOWN)      g_input.buttons |= (1u << BTN_MB4);
    if (mouse.usButtonFlags & RI_MOUSE_BUTTON_4_UP)        g_input.buttons &= ~(1u << BTN_MB4);
    if (mouse.usButtonFlags & RI_MOUSE_BUTTON_5_DOWN)      g_input.buttons |= (1u << BTN_MB5);
    if (mouse.usButtonFlags & RI_MOUSE_BUTTON_5_UP)        g_input.buttons &= ~(1u << BTN_MB5);

    LeaveCriticalSection(&g_inputLock);
}

static LRESULT CALLBACK RawWndProc(HWND window, UINT message, WPARAM wparam, LPARAM lparam) {
    if (message == WM_INPUT) {
        RAWINPUT raw;
        UINT size = sizeof(raw);
        UINT result = GetRawInputData((HRAWINPUT)lparam, RID_INPUT, &raw, &size, sizeof(RAWINPUTHEADER));
        if (result != (UINT)-1 && result != 0 && raw.header.dwType == RIM_TYPEMOUSE) {
            AccumulateMouse(raw.data.mouse);
        }
        return 0;
    }

    return DefWindowProcW(window, message, wparam, lparam);
}

static void RegisterRawMouse() {
    if (!g_rawWindow) {
        return;
    }

    RAWINPUTDEVICE device;
    memset(&device, 0, sizeof(device));
    device.usUsagePage = 0x01; /* HID_USAGE_PAGE_GENERIC */
    device.usUsage = 0x02;     /* HID_USAGE_GENERIC_MOUSE */
    device.dwFlags = RIDEV_INPUTSINK;
    device.hwndTarget = g_rawWindow;

    if (!RegisterRawInputDevices(&device, 1, sizeof(device))) {
        char buffer[160];
        sprintf_s(buffer, sizeof(buffer),
                  "mouseaim: RegisterRawInputDevices failed (%lu).", (unsigned long)GetLastError());
        LogError(buffer);
    } else {
        LogLine("mouseaim: raw mouse registered.");
    }
}

static DWORD WINAPI ControlThread(LPVOID) {
    LogLine("mouseaim: control thread started.");

    if (g_api.WaitInit) {
        g_api.WaitInit();
    }

    LogLine("mouseaim: init wait finished.");

    CreateMappingsState();

    /* Let the config finish loading before the first raw-input registration. */
    Sleep(100);

    InitializeCriticalSection(&g_inputLock);
    g_inputLockReady = true;

    WNDCLASSEXW windowClass;
    memset(&windowClass, 0, sizeof(windowClass));
    windowClass.cbSize = sizeof(windowClass);
    windowClass.lpfnWndProc = RawWndProc;
    windowClass.hInstance = g_hinst;
    windowClass.lpszClassName = L"MouseAimRawInputWindow";
    RegisterClassExW(&windowClass);

    g_rawWindow = CreateWindowExW(0, windowClass.lpszClassName, L"", 0,
                                  0, 0, 0, 0, HWND_MESSAGE, nullptr, g_hinst, nullptr);
    if (!g_rawWindow) {
        char buffer[160];
        sprintf_s(buffer, sizeof(buffer),
                  "mouseaim: raw input window creation failed (%lu).", (unsigned long)GetLastError());
        LogError(buffer);
        return 0;
    }

    RegisterRawMouse();

    g_stopEvent = CreateEventW(nullptr, TRUE, FALSE, nullptr);
    if (!g_stopEvent) {
        LogError("mouseaim: stop event creation failed.");
        return 0;
    }

    timeBeginPeriod(1);

    double lastPost = QpcNow();
    while (!g_stop) {
        DWORD wait = MsgWaitForMultipleObjects(1, &g_stopEvent, FALSE, 1, QS_ALLINPUT);
        if (wait == WAIT_OBJECT_0) {
            break;
        }

        if (wait == WAIT_OBJECT_0 + 1) {
            MSG message;
            while (PeekMessageW(&message, nullptr, 0, 0, PM_REMOVE)) {
                TranslateMessage(&message);
                DispatchMessageW(&message);
            }
        }

        if (InterlockedCompareExchange(&g_reregister, 0, 0) != 0) {
            InterlockedExchange(&g_reregister, 0);
            RegisterRawMouse();
        }

        double nowSeconds = QpcNow();
        if (nowSeconds - lastPost >= 0.004) {
            if (InterlockedCompareExchange(&g_tickPosted, 1, 0) == 0) {
                lastPost = nowSeconds;
                g_api.PostInDllThread(Tick, nullptr);
            } else if (nowSeconds - lastPost > 0.25) {
                /* The DLL thread has not picked up a tick for a long time.
                   Clear the latch so we can try again instead of stalling. */
                InterlockedExchange(&g_tickPosted, 0);
                lastPost = nowSeconds;
            }
        }
    }

    timeEndPeriod(1);

    if (g_rawWindow) {
        DestroyWindow(g_rawWindow);
        g_rawWindow = nullptr;
    }

    if (g_inputLockReady) {
        DeleteCriticalSection(&g_inputLock);
        g_inputLockReady = false;
    }

    return 0;
}

/* ------------------------------------------------------------------ */
/* Config vars                                                         */
/* ------------------------------------------------------------------ */

enum VarId {
    VAR_ENABLED = 1,
    VAR_SENSITIVITY,
    VAR_MAXSPEED,
    VAR_EXPONENT,
    VAR_SMOOTHING,
    VAR_DEADZONE,
    VAR_STICKFLOOR,
    VAR_PRECISION,
    VAR_INVERTY,
    VAR_PRECISIONKEY,
    VAR_FREEZEKEY,
    VAR_VEHICLEKEY,
    VAR_VEHICLEEXIT,
    VAR_VEHICLEBEEP,
    VAR_DEBUG,
    VAR_PROBEVERSION
};

static bool ParseBool(const char *value) {
    return _stricmp(value, "true") == 0 ||
           _stricmp(value, "yes") == 0 ||
           _stricmp(value, "on") == 0 ||
           _stricmp(value, "1") == 0;
}

static double ParseDouble(const char *value, double fallback) {
    char *end = nullptr;
    double parsed = strtod(value, &end);
    if (end == value) {
        return fallback;
    }
    return parsed;
}

static int ParseInt(const char *value, int fallback) {
    char *end = nullptr;
    long parsed = strtol(value, &end, 0);
    if (end == value) {
        return fallback;
    }
    return (int)parsed;
}

static void OnVar(const char *value, void *data) {
    int id = (int)(intptr_t)data;

    switch (id) {
    case VAR_ENABLED:
        g_settings.enabled = ParseBool(value);
        break;
    case VAR_SENSITIVITY:
        g_settings.sensitivity = ClampDouble(ParseDouble(value, 5.0), 0.01, 10.0);
        break;
    case VAR_MAXSPEED:
        g_settings.maxSpeed = ClampDouble(ParseDouble(value, 4000.0), 50.0, 50000.0);
        break;
    case VAR_EXPONENT:
        g_settings.exponent = ClampDouble(ParseDouble(value, 0.8), 0.25, 3.0);
        break;
    case VAR_SMOOTHING:
        g_settings.smoothingMs = ClampDouble(ParseDouble(value, 4.0), 0.0, 60.0);
        break;
    case VAR_DEADZONE:
        g_settings.deadzone = ClampDouble(ParseDouble(value, 0.0), 0.0, 1000.0);
        break;
    case VAR_STICKFLOOR:
        g_settings.stickFloor = ClampDouble(ParseDouble(value, 0.20), 0.0, 0.95);
        break;
    case VAR_PRECISION:
        g_settings.precision = ClampDouble(ParseDouble(value, 1.0), 0.01, 1.0);
        break;
    case VAR_INVERTY:
        g_settings.invertY = ParseBool(value);
        break;
    case VAR_PRECISIONKEY:
        g_settings.precisionKey = ParseInt(value, VK_LMENU);
        if (g_settings.precisionKey < 0 || g_settings.precisionKey > 255) {
            g_settings.precisionKey = 0;
        }
        break;
    case VAR_FREEZEKEY:
        g_settings.freezeKey = ParseInt(value, 'V');
        if (g_settings.freezeKey < 0 || g_settings.freezeKey > 255) {
            g_settings.freezeKey = 0;
        }
        break;
    case VAR_VEHICLEKEY:
        g_settings.vehicleKey = ParseInt(value, 'B');
        if (g_settings.vehicleKey < 0 || g_settings.vehicleKey > 255) {
            g_settings.vehicleKey = 0;
        }
        break;
    case VAR_VEHICLEEXIT:
        g_settings.vehicleExitOnInteract = ParseBool(value);
        break;
    case VAR_VEHICLEBEEP:
        g_settings.vehicleBeep = ParseBool(value);
        break;
    case VAR_DEBUG:
        g_settings.debug = ParseBool(value);
        break;
    case VAR_PROBEVERSION:
        g_probeConfigured = ParseInt(value, 0) >= 1;
        break;
    default:
        break;
    }
}

static void LogSettings() {
    char buffer[480];
    sprintf_s(buffer, sizeof(buffer),
              "mouseaim: enabled=%d sensitivity=%.2f maxspeed=%.0f exponent=%.2f "
              "smoothing=%.1fms deadzone=%.0f floor=%.2f precision=%.2f invertY=%d "
              "precisionKey=0x%02X freezeKey=0x%02X vehicleKey=0x%02X "
              "vehicleExit=%d vehicleBeep=%d debug=%d probe=%d",
              g_settings.enabled ? 1 : 0,
              g_settings.sensitivity,
              g_settings.maxSpeed,
              g_settings.exponent,
              g_settings.smoothingMs,
              g_settings.deadzone,
              g_settings.stickFloor,
              g_settings.precision,
              g_settings.invertY ? 1 : 0,
              g_settings.precisionKey,
              g_settings.freezeKey,
              g_settings.vehicleKey,
              g_settings.vehicleExitOnInteract ? 1 : 0,
              g_settings.vehicleBeep ? 1 : 0,
              g_settings.debug ? 1 : 0,
              g_probeConfigured ? 1 : 0);
    LogLine(buffer);
}

static void OnConfig(bool after, void *) {
    if (!after) {
        ResetSettings();
        ResetProbeTracking();
        g_resetRequested = 1;
        return;
    }

    g_configGeneration++;
    g_resetRequested = 1;
    InterlockedExchange(&g_reregister, 1);
    LogSettings();
}

/* ------------------------------------------------------------------ */
/* Plugin entry point                                                  */
/* ------------------------------------------------------------------ */

static bool LoadApi() {
    HMODULE module = GetModuleHandleW(L"myinput_hook.dll");
    if (!module) {
        OutputDebugStringW(L"mouseaim: myinput_hook.dll is not loaded.\n");
        return false;
    }

    memset(&g_api, 0, sizeof(g_api));
    g_api.Log = (MyInputHook_LogFn)GetProcAddress(module, "MyInputHook_Log");
    g_api.PostInDllThread = (MyInputHook_PostInDllThreadFn)GetProcAddress(module, "MyInputHook_PostInDllThread");
    g_api.RegisterCustomKey = (MyInputHook_RegisterCustomKeyFn)GetProcAddress(module, "MyInputHook_RegisterCustomKey");
    g_api.UpdateCustomKey = (MyInputHook_UpdateCustomKeyFn)GetProcAddress(module, "MyInputHook_UpdateCustomKey");
    g_api.RegisterCustomVar = (MyInputHook_RegisterCustomVarFn)GetProcAddress(module, "MyInputHook_RegisterCustomVar");
    g_api.RegisterConfigCallback = (MyInputHook_RegisterConfigCallbackFn)GetProcAddress(module, "MyInputHook_RegisterConfigCallback");
    g_api.WaitInit = (MyInputHook_WaitInitFn)GetProcAddress(module, "MyInputHook_WaitInit");

    if (!g_api.Log || !g_api.PostInDllThread || !g_api.RegisterCustomKey ||
        !g_api.UpdateCustomKey || !g_api.RegisterCustomVar ||
        !g_api.RegisterConfigCallback || !g_api.WaitInit) {
        OutputDebugStringW(L"mouseaim: required MyInputHook exports are missing.\n");
        return false;
    }

    return true;
}

static void RegisterKeys() {
    g_xPos.key[0] = g_api.RegisterCustomKey("right1", nullptr, nullptr);
    g_xPos.key[1] = g_api.RegisterCustomKey("right2", nullptr, nullptr);
    g_xNeg.key[0] = g_api.RegisterCustomKey("left1", nullptr, nullptr);
    g_xNeg.key[1] = g_api.RegisterCustomKey("left2", nullptr, nullptr);
    g_yPos.key[0] = g_api.RegisterCustomKey("up1", nullptr, nullptr);
    g_yPos.key[1] = g_api.RegisterCustomKey("up2", nullptr, nullptr);
    g_yNeg.key[0] = g_api.RegisterCustomKey("down1", nullptr, nullptr);
    g_yNeg.key[1] = g_api.RegisterCustomKey("down2", nullptr, nullptr);

    g_buttonKeys[BTN_LMB] = g_api.RegisterCustomKey("lmb", nullptr, nullptr);
    g_buttonKeys[BTN_RMB] = g_api.RegisterCustomKey("rmb", nullptr, nullptr);
    g_buttonKeys[BTN_MMB] = g_api.RegisterCustomKey("mmb", nullptr, nullptr);
    g_buttonKeys[BTN_MB4] = g_api.RegisterCustomKey("mb4", nullptr, nullptr);
    g_buttonKeys[BTN_MB5] = g_api.RegisterCustomKey("mb5", nullptr, nullptr);

    g_vehicleLeftKey = g_api.RegisterCustomKey("vleft", nullptr, nullptr);
    g_vehicleRightKey = g_api.RegisterCustomKey("vright", nullptr, nullptr);
    g_vehicleExitKey = g_api.RegisterCustomKey("vehicleexit", OnVehicleExit, nullptr);

    g_probeIn = g_api.RegisterCustomKey("probein", nullptr, nullptr);
    g_probeOut = g_api.RegisterCustomKey("probeout", OnProbeOut, nullptr);

    char buffer[768];
    sprintf_s(buffer, sizeof(buffer),
              "mouseaim: handles right=%p,%p left=%p,%p up=%p,%p down=%p,%p "
              "lmb=%p rmb=%p mmb=%p mb4=%p mb5=%p vleft=%p vright=%p "
              "vehicleexit=%p probe=%p,%p",
              g_xPos.key[0], g_xPos.key[1], g_xNeg.key[0], g_xNeg.key[1],
              g_yPos.key[0], g_yPos.key[1], g_yNeg.key[0], g_yNeg.key[1],
              g_buttonKeys[BTN_LMB], g_buttonKeys[BTN_RMB], g_buttonKeys[BTN_MMB],
              g_buttonKeys[BTN_MB4], g_buttonKeys[BTN_MB5],
              g_vehicleLeftKey, g_vehicleRightKey, g_vehicleExitKey,
              g_probeIn, g_probeOut);
    LogLine(buffer);
}

static void RegisterVars() {
    g_api.RegisterCustomVar("enabled", OnVar, (void *)(intptr_t)VAR_ENABLED);
    g_api.RegisterCustomVar("sensitivity", OnVar, (void *)(intptr_t)VAR_SENSITIVITY);
    g_api.RegisterCustomVar("maxspeed", OnVar, (void *)(intptr_t)VAR_MAXSPEED);
    g_api.RegisterCustomVar("exponent", OnVar, (void *)(intptr_t)VAR_EXPONENT);
    g_api.RegisterCustomVar("smoothing", OnVar, (void *)(intptr_t)VAR_SMOOTHING);
    g_api.RegisterCustomVar("deadzone", OnVar, (void *)(intptr_t)VAR_DEADZONE);
    g_api.RegisterCustomVar("floor", OnVar, (void *)(intptr_t)VAR_STICKFLOOR);
    g_api.RegisterCustomVar("precision", OnVar, (void *)(intptr_t)VAR_PRECISION);
    g_api.RegisterCustomVar("inverty", OnVar, (void *)(intptr_t)VAR_INVERTY);
    g_api.RegisterCustomVar("precisionkey", OnVar, (void *)(intptr_t)VAR_PRECISIONKEY);
    g_api.RegisterCustomVar("freezekey", OnVar, (void *)(intptr_t)VAR_FREEZEKEY);
    g_api.RegisterCustomVar("vehiclekey", OnVar, (void *)(intptr_t)VAR_VEHICLEKEY);
    g_api.RegisterCustomVar("vehicleexit", OnVar, (void *)(intptr_t)VAR_VEHICLEEXIT);
    g_api.RegisterCustomVar("vehiclebeep", OnVar, (void *)(intptr_t)VAR_VEHICLEBEEP);
    g_api.RegisterCustomVar("debug", OnVar, (void *)(intptr_t)VAR_DEBUG);
    g_api.RegisterCustomVar("probeversion", OnVar, (void *)(intptr_t)VAR_PROBEVERSION);
}

BOOL APIENTRY DllMain(HMODULE module, DWORD reason, LPVOID) {
    if (reason == DLL_PROCESS_ATTACH) {
        g_hinst = module;
        DisableThreadLibraryCalls(module);
        QueryPerformanceFrequency(&g_qpcFreq);
        ResetSettings();

        if (!LoadApi()) {
            return FALSE;
        }

        RegisterKeys();
        RegisterVars();
        g_api.RegisterConfigCallback(OnConfig, nullptr);

        g_thread = CreateThread(nullptr, 0, ControlThread, nullptr, 0, nullptr);
        if (!g_thread) {
            LogError("mouseaim: control thread creation failed.");
            return FALSE;
        }

        LogLine("mouseaim: plugin loaded.");
    } else if (reason == DLL_PROCESS_DETACH) {
        g_stop = 1;
        if (g_stopEvent) {
            SetEvent(g_stopEvent);
        }
        if (g_thread) {
            WaitForSingleObject(g_thread, 150);
        }
        if (g_stateView) {
            UnmapViewOfFile(g_stateView);
            g_stateView = nullptr;
        }
        if (g_stateMapping) {
            CloseHandle(g_stateMapping);
            g_stateMapping = nullptr;
        }
    }

    return TRUE;
}
