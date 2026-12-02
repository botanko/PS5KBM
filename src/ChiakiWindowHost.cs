using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DualSenseStudio
{
    /// <summary>
    /// Hosts the unmodified chiaki-ng Qt window inside a WinForms panel.
    /// The native frame is kept and offset outside the panel, preserving Qt's
    /// frame metrics without the QML content shift caused by stripping it.
    /// </summary>
    internal sealed class ChiakiWindowHost : IDisposable
    {
        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;
        private const uint GA_PARENT = 1;
        private const int WS_CHILD = 0x40000000;
        private const int WS_CLIPSIBLINGS = 0x04000000;
        private const int WS_MAXIMIZE = 0x01000000;
        private const int WS_MINIMIZE = 0x20000000;
        /* Min/max are window *state* bits. A window carrying them is treated
           as minimized/maximized and ignores MoveWindow/SetWindowPos
           repositioning, so the host must never let them survive a
           reparent: they turn the stream into a ghost pinned at the screen
           corner (or a 0x0 child in the panel). */
        private const int WS_STATE_MASK = WS_MINIMIZE | WS_MAXIMIZE;
        private const int SW_HIDE = 0;
        private const int SW_SHOW = 5;
        private const int SW_MINIMIZE = 6;
        private const int SW_RESTORE = 9;
        private const int SW_MAXIMIZE = 3;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lp);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr h, StringBuilder sb, int n);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr h);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr h);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr h);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr h);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern IntPtr GetParent(IntPtr h);

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr h, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr SetParent(IntPtr child, IntPtr parent);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr h, int idx);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr h, int idx, int value);

        [DllImport("user32.dll")]
        private static extern bool MoveWindow(IntPtr h, int x, int y, int w, int height, bool repaint);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr h, int cmd);

        [DllImport("user32.dll")]
        private static extern IntPtr SetFocus(IntPtr h);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr h);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);

        [DllImport("user32.dll")]
        private static extern bool AdjustWindowRectEx(ref RECT r, int style, bool menu, int exstyle);

        private delegate bool EnumWindowsProc(IntPtr h, IntPtr lp);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        // A hosted chiaki window is a WS_CHILD, so EnumWindows no longer sees
        // it. The bridge needs the handle to post PS/Touchpad key messages
        // even while the stream is behind the mapper.
        private static readonly object HostedLock = new object();
        private static IntPtr hostedWindow;
        private static int hostedPid;

        private readonly Timer monitor;
        /* One-shot timer that runs the re-expose nudge shortly after a
           reparent. chiaki's Vulkan/libplacebo renderer only presents new
           frames once the window re-exposes, and a bare reparent leaves
           Qt's exposed state stale, so the video freezes on the last frame
           until a full minimize->restore cycle runs. */
        private readonly Timer reExposeTimer;
        private IntPtr reExposeTarget;
        private int reExposePhase;
        private IntPtr hwnd;
        private Control host;
        private Process process;
        private IntPtr originalParent;
        private int originalStyle;
        private int originalExStyle;
        private RECT originalRect;
        private bool originalMaximized;
        private bool attached;
        private bool poppedOut;
        private RECT poppedRect;
        private bool visible = true;
        private bool exitRaised;
        private IntPtr pendingWindow;
        private RECT pendingRect;
        private DateTime pendingSince;

        // chiaki's QQuickWindow is created at 1x1 and grows to its saved
        // geometry while the QML scene initializes. Reparenting it in the
        // middle of that phase crashes Qt6Quick, so a window only becomes
        // attachable once it has a real size and has stopped moving.
        private const int MinAttachWidth = 100;
        private const int MinAttachHeight = 100;
        private const int StabilizeMilliseconds = 750;

        public ChiakiWindowHost()
        {
            monitor = new Timer();
            monitor.Interval = 400;
            monitor.Tick += MonitorTick;

            reExposeTimer = new Timer();
            reExposeTimer.Tick += ReExposeTick;
        }

        public event EventHandler Exited;

        public bool IsAttached
        {
            get { return attached && hwnd != IntPtr.Zero && IsWindow(hwnd); }
        }

        /// <summary>
        /// True while the chiaki window exists in either docking state. Used
        /// for focus handoff and Stop so popped-out windows behave the same.
        /// </summary>
        public bool IsWindowAvailable
        {
            get { return (attached || poppedOut) && hwnd != IntPtr.Zero && IsWindow(hwnd); }
        }

        public bool IsPoppedOut
        {
            get { return poppedOut && hwnd != IntPtr.Zero && IsWindow(hwnd); }
        }

        public IntPtr WindowHandle
        {
            get { return hwnd; }
        }

        public Process Process
        {
            get { return process; }
        }

        public bool TryAttach(Process chiakiProcess, Control hostPanel)
        {
            if (chiakiProcess == null || hostPanel == null) return false;
            try
            {
                if (chiakiProcess.HasExited) return false;
            }
            catch { return false; }

            IntPtr found = FindMainWindow(chiakiProcess.Id);
            if (found == IntPtr.Zero)
            {
                pendingWindow = IntPtr.Zero;
                return false;
            }

            RECT rect;
            GetWindowRect(found, out rect);
            if (rect.Right - rect.Left < MinAttachWidth ||
                rect.Bottom - rect.Top < MinAttachHeight)
            {
                // Still in chiaki's 1x1 startup phase; leave it alone.
                pendingWindow = IntPtr.Zero;
                return false;
            }

            DateTime now = DateTime.UtcNow;
            if (pendingWindow != found || !RectEquals(rect, pendingRect))
            {
                pendingWindow = found;
                pendingRect = rect;
                pendingSince = now;
                return false;
            }
            if ((now - pendingSince).TotalMilliseconds < StabilizeMilliseconds)
                return false;

            bool ok = AttachHandle(found, chiakiProcess, hostPanel);
            if (ok)
            {
                pendingWindow = IntPtr.Zero;
                pendingRect = new RECT();
            }
            return ok;
        }

        public bool AttachHandle(IntPtr window, Process chiakiProcess, Control hostPanel)
        {
            if (window == IntPtr.Zero || hostPanel == null) return false;
            if (attached && hwnd == window && host == hostPanel) return true;

            if (attached) Detach(false);
            poppedOut = false;

            process = chiakiProcess;
            host = hostPanel;
            hwnd = window;
            exitRaised = false;

            originalParent = GetParent(hwnd);

            // chiaki may start hidden or minimized; restore to a normal
            // window first so the geometry and style we save are the real
            // top-level ones. Min/max state is tracked via originalMaximized,
            // never via the style bits, so a later PopOut/DockBack cannot
            // resurrect a ghost window that ignores repositioning.
            if (IsIconic(hwnd))
                ShowWindow(hwnd, SW_RESTORE);

            originalStyle = GetWindowLong(hwnd, GWL_STYLE) & ~WS_STATE_MASK;
            originalExStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            originalMaximized = IsZoomed(hwnd);
            GetWindowRect(hwnd, out originalRect);

            // Hide before reparenting so an already-visible chiaki cannot flash
            // over the studio. A self-launched chiaki is already hidden.
            ShowWindow(hwnd, SW_HIDE);

            if (originalMaximized)
            {
                ShowWindow(hwnd, SW_RESTORE);
                GetWindowRect(hwnd, out originalRect);
            }

            ApplyChildStyles();
            SetParent(hwnd, host.Handle);
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                SWP_FRAMECHANGED | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
            /* A reparented window keeps its old screen position as a child
               offset, so the size-match shortcut in FitToHost must not
               apply: force the move back to the panel origin. */
            FitToHost(true);
            ShowWindow(hwnd, SW_SHOW);
            SetFocus(hwnd);

            attached = true;
            poppedOut = false;
            visible = true;
            PublishHostedWindow();
            monitor.Start();
            return true;
        }

        /// <summary>
        /// Returns the hosted child window for this process, even though it is
        /// no longer a top-level window.
        /// </summary>
        public static IntPtr FindHostedWindow(int pid)
        {
            lock (HostedLock)
            {
                if (hostedWindow == IntPtr.Zero || hostedPid != pid) return IntPtr.Zero;
                if (!IsWindow(hostedWindow)) return IntPtr.Zero;
                return hostedWindow;
            }
        }

        private static void ClearHostedWindow(IntPtr window)
        {
            lock (HostedLock)
            {
                if (hostedWindow == window)
                {
                    hostedWindow = IntPtr.Zero;
                    hostedPid = 0;
                }
            }
        }

        private void PublishHostedWindow()
        {
            lock (HostedLock)
            {
                hostedWindow = hwnd;
                hostedPid = process != null ? process.Id : 0;
            }
        }

        public void SetVisible(bool show)
        {
            visible = show;
            /* A popped-out stream stays on top of the desktop even when the
               PS5KBM window is not active. */
            if (poppedOut || !IsAttached) return;
            if (show)
            {
                ClearWindowStates();
                FitToHost(true);
                ShowWindow(hwnd, SW_SHOW);
                SetFocus(hwnd);
            }
            else
            {
                ShowWindow(hwnd, SW_HIDE);
            }
        }

        /// <summary>
        /// Temporarily makes the chiaki child visible without changing the
        /// logical Stream-tab state. Call HideAfterInput when the send is done.
        /// </summary>
        public void ShowForInput()
        {
            if (!IsWindowAvailable) return;
            ShowWindow(hwnd, SW_SHOW);
        }

        public void HideAfterInput()
        {
            if (poppedOut || !IsWindowAvailable || visible) return;
            ShowWindow(hwnd, SW_HIDE);
        }

        public void FocusStream()
        {
            if (!IsWindowAvailable) return;

            uint currentThread = GetCurrentThreadId();
            uint targetThread;
            GetWindowThreadProcessId(hwnd, out targetThread);

            IntPtr foreground = GetForegroundWindow();
            uint foregroundThread = 0;
            if (foreground != IntPtr.Zero)
                GetWindowThreadProcessId(foreground, out foregroundThread);

            bool attachForeground = foregroundThread != 0
                && foregroundThread != currentThread
                && foregroundThread != targetThread
                && AttachThreadInput(currentThread, foregroundThread, true);
            bool attachTarget = targetThread != 0
                && targetThread != currentThread
                && AttachThreadInput(currentThread, targetThread, true);

            try
            {
                SetForegroundWindow(hwnd);
                SetFocus(hwnd);
            }
            finally
            {
                if (attachTarget) AttachThreadInput(currentThread, targetThread, false);
                if (attachForeground) AttachThreadInput(currentThread, foregroundThread, false);
            }
        }

        /// <summary>
        /// Turn the embedded child back into a normal top-level window without
        /// losing the process or the handle used by Test sends.
        /// </summary>
        public bool PopOut()
        {
            if (!IsAttached || host == null) return false;
            try
            {
                ShowWindow(hwnd, SW_HIDE);
                SetParent(hwnd, originalParent);
                SetWindowLong(hwnd, GWL_STYLE, originalStyle & ~WS_STATE_MASK);
                SetWindowLong(hwnd, GWL_EXSTYLE, originalExStyle);
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_FRAMECHANGED | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
                /* The window can carry the minimized state (chiaki may start
                   that way, and Qt re-asserts it when reparented). A
                   minimized window ignores MoveWindow and stays a ghost at
                   the screen corner, so restore it before positioning. */
                ShowWindow(hwnd, SW_RESTORE);
                if (originalMaximized)
                {
                    ShowWindow(hwnd, SW_MAXIMIZE);
                    GetWindowRect(hwnd, out poppedRect);
                }
                else
                {
                    poppedRect = originalRect;
                    int px, py, pw, ph;
                    ComputeRestoreRect(out px, out py, out pw, out ph);
                    poppedRect.Left = px;
                    poppedRect.Top = py;
                    poppedRect.Right = px + pw;
                    poppedRect.Bottom = py + ph;
                    MoveWindow(hwnd, px, py, pw, ph, true);
                    ShowWindow(hwnd, SW_SHOW);
                }
            }
            catch { return false; }

            attached = false;
            poppedOut = true;
            visible = true;
            PublishHostedWindow();
            FocusStream();
            /* The reparent can leave Qt's exposed state stale, freezing the
               video on the last frame; the deferred nudge forces a full
               surface recreate and re-asserts the position below. */
            ScheduleReExpose();
            return true;
        }

        /// <summary>
        /// Re-embed a popped-out window. The current top-level geometry becomes
        /// the geometry restored by the next PopOut.
        /// </summary>
        public bool DockBack()
        {
            if (!poppedOut || hwnd == IntPtr.Zero || !IsWindow(hwnd) || host == null) return false;
            try
            {
                /* The popped-out window can be minimized (Qt re-asserts the
                   state on reparent). Un-minimize before saving geometry so
                   the next PopOut restores a real window, and before
                   re-embedding: a minimized window ignores MoveWindow, so
                   the fitted child would stay a 0x0 ghost in the panel. */
                if (IsIconic(hwnd))
                    ShowWindow(hwnd, SW_RESTORE);

                originalParent = GetParent(hwnd);
                originalStyle = GetWindowLong(hwnd, GWL_STYLE) & ~WS_STATE_MASK;
                originalExStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                originalMaximized = IsZoomed(hwnd);
                if (originalMaximized)
                {
                    ShowWindow(hwnd, SW_RESTORE);
                    GetWindowRect(hwnd, out originalRect);
                }
                else
                {
                    GetWindowRect(hwnd, out originalRect);
                }

                ShowWindow(hwnd, SW_HIDE);
                poppedOut = false;
                attached = true;
                visible = true;
                ApplyChildStyles();
                /* Belt and braces: drop any min/max state bits re-added by
                   Qt so the reparented child is in a normal state. */
                ClearWindowStates();
                SetParent(hwnd, host.Handle);
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_FRAMECHANGED | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
                /* The popped-out window's screen position survives the
                   reparent as a child offset; a same-size window would pass
                   FitToHost's size check, so force the move to the origin. */
                FitToHost(true);
                ShowWindow(hwnd, SW_SHOW);
                SetFocus(hwnd);
            }
            catch
            {
                attached = false;
                poppedOut = true;
                PublishHostedWindow();
                return false;
            }

            PublishHostedWindow();
            monitor.Start();
            /* Same as PopOut: the reparent can leave the video renderer
               stuck on the last frame until the window re-exposes. */
            ScheduleReExpose();
            return true;
        }

        public void BringToFront()
        {
            if (!poppedOut) return;
            /* SW_SHOW does not un-minimize a window; a stuck (minimized)
               popped window would stay a ghost, so restore it first and
               re-assert the position, since SW_RESTORE returns the window
               to its (possibly stale) cached restore rect. */
            if (IsIconic(hwnd))
                ShowWindow(hwnd, SW_RESTORE);
            if (!originalMaximized)
            {
                MoveWindow(hwnd, poppedRect.Left, poppedRect.Top,
                    poppedRect.Right - poppedRect.Left,
                    poppedRect.Bottom - poppedRect.Top, true);
            }
            ShowWindow(hwnd, SW_SHOW);
            FocusStream();
        }

        public void FitToHost(bool force = false)
        {
            if (!IsAttached || host == null) return;
            int width = host.ClientSize.Width;
            int height = host.ClientSize.Height;
            if (width <= 0 || height <= 0) return;

            int style = GetWindowLong(hwnd, GWL_STYLE) & ~WS_CHILD;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            RECT r = new RECT();
            r.Left = 0;
            r.Top = 0;
            r.Right = width;
            r.Bottom = height;
            AdjustWindowRectEx(ref r, style, false, exStyle);

            int targetWidth = r.Right - r.Left;
            int targetHeight = r.Bottom - r.Top;
            RECT current;
            if (!force && GetWindowRect(hwnd, out current) &&
                current.Right - current.Left == targetWidth &&
                current.Bottom - current.Top == targetHeight)
            {
                return;
            }

            MoveWindow(hwnd, r.Left, r.Top, targetWidth, targetHeight, true);
        }

        public void Detach(bool restoreWindow, bool showWindow = true)
        {
            monitor.Stop();
            if (hwnd == IntPtr.Zero)
            {
                attached = false;
                return;
            }

            try
            {
                if (restoreWindow && IsWindow(hwnd))
                {
                    ShowWindow(hwnd, SW_HIDE);
                    SetParent(hwnd, originalParent);
                    SetWindowLong(hwnd, GWL_STYLE, originalStyle & ~WS_STATE_MASK);
                    SetWindowLong(hwnd, GWL_EXSTYLE, originalExStyle);
                    SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                        SWP_FRAMECHANGED | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
                    /* A minimized window ignores MoveWindow; restore it first. */
                    ShowWindow(hwnd, SW_RESTORE);
                    int rx, ry, rw, rh;
                    ComputeRestoreRect(out rx, out ry, out rw, out rh);
                    MoveWindow(hwnd, rx, ry, rw, rh, true);
                    if (showWindow)
                        ShowWindow(hwnd, originalMaximized ? SW_MAXIMIZE : SW_SHOW);
                    /* The restored window may still hold Qt's stale exposed
                       state; nudge it so the video resumes presenting. */
                    if (showWindow)
                        ScheduleReExpose();
                }
            }
            catch { }

            ClearHostedWindow(hwnd);

            attached = false;
            poppedOut = false;
            hwnd = IntPtr.Zero;
            host = null;
            Process oldProcess = process;
            process = null;
            try { if (oldProcess != null) oldProcess.Dispose(); }
            catch { }
        }

        private void ApplyChildStyles()
        {
            int style = GetWindowLong(hwnd, GWL_STYLE);
            style = (style | WS_CHILD | WS_CLIPSIBLINGS) & ~WS_STATE_MASK;
            SetWindowLong(hwnd, GWL_STYLE, style);
        }

        /// <summary>
        /// Clears the min/max state bits (and any iconic state) so the window
        /// is in a normal state. Minimized windows ignore repositioning and
        /// Qt can re-assert the state after a reparent, so the host clears it
        /// whenever it takes ownership of the window geometry.
        /// </summary>
        private void ClearWindowStates()
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            if (IsIconic(hwnd))
                ShowWindow(hwnd, SW_RESTORE);
            int style = GetWindowLong(hwnd, GWL_STYLE);
            if ((style & WS_STATE_MASK) != 0)
                SetWindowLong(hwnd, GWL_STYLE, style & ~WS_STATE_MASK);
        }

        /// <summary>
        /// Schedules the re-expose nudge (minimize -> restore) for the hosted
        /// window. chiaki renders video through a Vulkan/libplacebo
        /// swapchain that is (re)built when the window re-exposes; a bare
        /// reparent at the same size gives Qt no expose event, so the
        /// renderer stops presenting and the stream stays frozen on the last
        /// frame until a full minimize/restore cycle runs.
        /// </summary>
        private void ScheduleReExpose()
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            if (reExposeTarget == hwnd) return; // nudge already in flight
            reExposeTarget = hwnd;
            reExposePhase = 0;
            reExposeTimer.Interval = 300;
            reExposeTimer.Stop();
            reExposeTimer.Start();
        }

        private void ReExposeTick(object sender, EventArgs e)
        {
            reExposeTimer.Stop();
            IntPtr w = reExposeTarget;
            if (w == IntPtr.Zero || !IsWindow(w))
            {
                reExposeTarget = IntPtr.Zero;
                return;
            }

            if (reExposePhase == 0)
            {
                // Phase 1: drop the surface (window becomes unexposed).
                reExposePhase = 1;
                ShowWindow(w, SW_MINIMIZE);
                reExposeTimer.Interval = 250;
                reExposeTimer.Start();
                return;
            }

            // Phase 2: recreate the surface at the intended geometry.
            reExposePhase = 0;
            reExposeTarget = IntPtr.Zero;
            ShowWindow(w, SW_RESTORE);
            if (IsIconic(w))
                ShowWindow(w, SW_RESTORE);
            int style = GetWindowLong(w, GWL_STYLE);
            if ((style & WS_STATE_MASK) != 0)
                SetWindowLong(w, GWL_STYLE, style & ~WS_STATE_MASK);

            if (w != hwnd || !IsWindow(hwnd))
                return; // window was recreated or detached in the meantime

            if (poppedOut)
            {
                // SW_RESTORE returns the cached restore rect, which can be
                // stale (e.g. (0,0) where chiaki launched hidden), so move
                // the window back to where the pop-out placed it.
                MoveWindow(w, poppedRect.Left, poppedRect.Top,
                    poppedRect.Right - poppedRect.Left,
                    poppedRect.Bottom - poppedRect.Top, true);
                if (originalMaximized)
                    ShowWindow(w, SW_MAXIMIZE);
                ShowWindow(w, SW_SHOW);
                FocusStream();
            }
            else if (attached && host != null)
            {
                FitToHost(true);
                if (visible)
                    ShowWindow(w, SW_SHOW);
            }
        }

        /// <summary>
        /// The top-level geometry a pop-out/detach restores to. The saved rect
        /// can be degenerate (a minimized ghost, e.g. 199x34 at
        /// -32000,-32000); in that case a sane default window is centered on
        /// the primary work area instead.
        /// </summary>
        private void ComputeRestoreRect(out int x, out int y, out int w, out int h)
        {
            x = originalRect.Left;
            y = originalRect.Top;
            w = originalRect.Right - originalRect.Left;
            h = originalRect.Bottom - originalRect.Top;
            if (w < 640 || h < 400 || x < -10000 || y < -10000)
            {
                Rectangle wa = SystemInformation.WorkingArea;
                w = 1280;
                h = 720;
                x = wa.Left + (wa.Width - w) / 2;
                y = wa.Top + (wa.Height - h) / 2;
            }
        }

        private void MonitorTick(object sender, EventArgs e)
        {
            if (hwnd == IntPtr.Zero)
            {
                monitor.Stop();
                return;
            }

            if (process != null)
            {
                try
                {
                    if (process.HasExited)
                    {
                        RaiseExited();
                        return;
                    }
                }
                catch { }
            }

            if (poppedOut)
            {
                // Do not re-parent a deliberately popped-out window. Only
                // track process exit and Qt's occasional window recreation.
                if (!IsWindow(hwnd))
                {
                    if (process == null) { RaiseExited(); return; }
                    IntPtr replacement = FindMainWindow(process.Id);
                    if (replacement == IntPtr.Zero) { RaiseExited(); return; }
                    hwnd = replacement;
                    PublishHostedWindow();
                    ShowWindow(hwnd, SW_SHOW);
                    FocusStream();
                }
                else if (IsIconic(hwnd) || (GetWindowLong(hwnd, GWL_STYLE) & WS_MINIMIZE) != 0)
                {
                    /* Qt can re-assert the minimized state at any time after
                       a reparent (and the re-expose nudge itself leaves the
                       window minimized for a moment). A minimized window
                       ignores repositioning, drops the video surface, and
                       stays a ghost pinned off-screen, so restore it to the
                       pop-out position immediately and keep it there. */
                    ShowWindow(hwnd, SW_RESTORE);
                    MoveWindow(hwnd, poppedRect.Left, poppedRect.Top,
                        poppedRect.Right - poppedRect.Left,
                        poppedRect.Bottom - poppedRect.Top, true);
                    if (originalMaximized)
                        ShowWindow(hwnd, SW_MAXIMIZE);
                }
                return;
            }

            if (!IsWindow(hwnd))
            {
                // Qt may recreate its window during a fullscreen transition.
                if (process == null) { RaiseExited(); return; }
                IntPtr replacement = FindMainWindow(process.Id);
                if (replacement == IntPtr.Zero) { RaiseExited(); return; }
                AttachHandle(replacement, process, host);
                return;
            }

            if (host == null)
            {
                monitor.Stop();
                return;
            }

            // chiaki keeps WS_POPUP alongside WS_CHILD, so GetParent is
            // unreliable. GetAncestor reports the real host and prevents a
            // reattach loop.
            IntPtr parent = GetAncestor(hwnd, GA_PARENT);
            int style = GetWindowLong(hwnd, GWL_STYLE);
            // A minimized child is invisible to MoveWindow: the stream would
            // stay a 0x0 ghost at the panel corner. Qt can re-add the min/max
            // state after a reparent, so clear it before re-fitting.
            if ((style & WS_STATE_MASK) != 0 || IsIconic(hwnd))
            {
                ClearWindowStates();
                style = GetWindowLong(hwnd, GWL_STYLE);
            }
            if (parent != host.Handle || (style & WS_CHILD) == 0)
            {
                ApplyChildStyles();
                SetParent(hwnd, host.Handle);
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_FRAMECHANGED | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
                FitToHost(true);
                if (visible) ShowWindow(hwnd, SW_SHOW);
                else ShowWindow(hwnd, SW_HIDE);
                return;
            }

            // If we attached an untitled helper window before the real one
            // was ready (chiaki starts at 1x1), migrate to the titled main
            // window as soon as it exists.
            if (process != null)
            {
                StringBuilder title = new StringBuilder(256);
                GetWindowText(hwnd, title, title.Capacity);
                if (title.ToString().IndexOf("chiaki", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    IntPtr real = FindMainWindow(process.Id, true, true);
                    if (real == IntPtr.Zero) real = FindMainWindow(process.Id, false, true);
                    if (real != IntPtr.Zero && real != hwnd)
                    {
                        AttachHandle(real, process, host);
                        return;
                    }
                }
            }

            if (visible)
            {
                RECT cr;
                GetClientRect(hwnd, out cr);
                if (Math.Abs(cr.Right - host.ClientSize.Width) > 2 ||
                    Math.Abs(cr.Bottom - host.ClientSize.Height) > 2)
                {
                    FitToHost();
                }
            }
        }

        private void RaiseExited()
        {
            if (exitRaised) return;
            exitRaised = true;
            monitor.Stop();
            ClearHostedWindow(hwnd);
            attached = false;
            poppedOut = false;
            hwnd = IntPtr.Zero;
            host = null;
            Process oldProcess = process;
            process = null;
            try { if (oldProcess != null) oldProcess.Dispose(); }
            catch { }
            EventHandler handler = Exited;
            if (handler != null)
            {
                try { handler(this, EventArgs.Empty); }
                catch { }
            }
        }

        public static IntPtr FindMainWindow(int pid)
        {
            // Visible first; fall back to hidden windows when chiaki was
            // launched hidden by MyInput. In each pass a window titled
            // "chiaki" (the real main window) always beats untitled Qt
            // helpers, so a small main window is never lost to an observer.
            IntPtr found = FindMainWindow(pid, true, true);
            if (found == IntPtr.Zero) found = FindMainWindow(pid, true, false);
            if (found == IntPtr.Zero) found = FindMainWindow(pid, false, true);
            if (found == IntPtr.Zero) found = FindMainWindow(pid, false, false);
            return found;
        }

        private static IntPtr FindMainWindow(int pid, bool requireVisible, bool requireTitle)
        {
            IntPtr best = IntPtr.Zero;
            long bestScore = long.MinValue;

            EnumWindows(delegate(IntPtr h, IntPtr lp)
            {
                uint windowPid;
                GetWindowThreadProcessId(h, out windowPid);
                if (windowPid != (uint)pid) return true;
                if (requireVisible && !IsWindowVisible(h)) return true;

                StringBuilder cls = new StringBuilder(256);
                GetClassName(h, cls, cls.Capacity);
                string className = cls.ToString();
                if (!className.StartsWith("Qt", StringComparison.Ordinal)) return true;

                // Only Qt QWindow classes can be the stream window.
                if (className.IndexOf("QWindow", StringComparison.Ordinal) < 0) return true;

                // Qt's theme/screen observer windows share the QWindow class
                // suffix and can be larger than the real window; they are
                // never the stream.
                if (className.IndexOf("Observer", StringComparison.Ordinal) >= 0) return true;

                if (requireTitle)
                {
                    StringBuilder title = new StringBuilder(256);
                    GetWindowText(h, title, title.Capacity);
                    if (title.ToString().IndexOf("chiaki", StringComparison.OrdinalIgnoreCase) < 0)
                        return true;
                }

                RECT r;
                GetWindowRect(h, out r);
                int width = r.Right - r.Left;
                int height = r.Bottom - r.Top;

                // chiaki starts at 1x1 and grows to its saved geometry within
                // a second; reject only degenerate windows. The host resizes
                // whatever it attaches, so a small main window is still valid.
                if (width < 4 || height < 4) return true;

                long score = (long)width * height;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = h;
                }
                return true;
            }, IntPtr.Zero);

            return best;
        }

        private static bool RectEquals(RECT a, RECT b)
        {
            return a.Left == b.Left && a.Top == b.Top &&
                   a.Right == b.Right && a.Bottom == b.Bottom;
        }

        public void Dispose()
        {
            try { reExposeTimer.Stop(); }
            catch { }
            try { reExposeTimer.Dispose(); }
            catch { }
            try { monitor.Stop(); }
            catch { }
            try { monitor.Dispose(); }
            catch { }
            Detach(false);
        }
    }
}
