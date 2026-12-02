using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("PS5KBM")]
[assembly: AssemblyDescription("Local 3D DualSense mapping studio for PS5 Games on Remote Play")]
[assembly: AssemblyProduct("PS5KBM")]
[assembly: AssemblyCompany("Botanko Gaming")]
[assembly: AssemblyCopyright("Free community utility. Not affiliated with Sony or Rockstar Games.")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace DualSenseStudio
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\DualSenseStudio.Singleton", out createdNew))
            {
                if (!createdNew)
                {
                    ActivateRunningInstance();
                    return;
                }

                try
                {
                    if (!WebView2Bootstrap.Initialize())
                    {
                        MessageBox.Show(
                            "PS5KBM could not prepare its interface files.\r\n\r\n" +
                            "Make sure your Windows user profile is writable, then restart the app.",
                            "PS5KBM",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }

                    RunStudio();
                }
                catch (Exception ex)
                {
                    StudioApp.Log("Startup: " + ex);
                    MessageBox.Show(
                        "PS5KBM could not start.\r\n\r\n" +
                        "Details were written to studio.log in your LocalAppData folder.",
                        "PS5KBM",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    try { mutex.ReleaseMutex(); }
                    catch { }
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RunStudio()
        {
            using (var app = new StudioApp())
            {
                app.Start();
                using (var form = new StudioForm(app))
                {
                    Application.Run(form);
                }
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            StudioApp.Log("UI thread: " + e.Exception);
            MessageBox.Show(
                "PS5KBM hit an unexpected error and needs to close.\r\n\r\n" +
                "Details were written to studio.log in your LocalAppData folder.",
                "PS5KBM",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Environment.Exit(1);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            StudioApp.Log("Unhandled: " + e.ExceptionObject);
        }

        private static void ActivateRunningInstance()
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                try
                {
                    using (EventWaitHandle handle = EventWaitHandle.OpenExisting(StudioApp.ActivateEventName))
                    {
                        handle.Set();
                        return;
                    }
                }
                catch (WaitHandleCannotBeOpenedException) { }
                catch { }

                Thread.Sleep(250);
            }

            OpenRunningInstanceBrowser();
        }

        private static void OpenRunningInstanceBrowser()
        {
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DualSenseStudio",
                "session.json");

            for (int attempt = 0; attempt < 6; attempt++)
            {
                try
                {
                    if (File.Exists(path))
                    {
                        string text = File.ReadAllText(path, Encoding.UTF8);
                        var data = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>;
                        object rawUrl;
                        string url = null;
                        if (data != null && data.TryGetValue("url", out rawUrl))
                            url = rawUrl as string;

                        if (url != null && url.StartsWith("http://127.0.0.1:", StringComparison.OrdinalIgnoreCase))
                        {
                            if (StudioApp.LaunchBrowser(url))
                                return;
                        }
                    }
                }
                catch { }
                Thread.Sleep(500);
            }

            MessageBox.Show(
                "PS5KBM is already running.\r\n\r\n" +
                "Close the existing studio window, or wait for it to exit, then try again.",
                "PS5KBM",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    internal sealed class Request
    {
        public string Method;
        public string Target;
        public string Version;
        public string Path;
        public string Query;
        public Dictionary<string, string> Headers;
        public byte[] Body;
    }

    internal sealed class ApiException : Exception
    {
        public readonly int Status;
        public readonly string Code;

        public ApiException(int status, string code, string message)
            : base(message)
        {
            Status = status;
            Code = code;
        }
    }

    internal sealed class PathStatus
    {
        public readonly string Path;
        public readonly bool Exists;
        public readonly string Message;

        public PathStatus(string path, bool exists, string message)
        {
            Path = path;
            Exists = exists;
            Message = message;
        }

        public Dictionary<string, object> ToDictionary()
        {
            var d = new Dictionary<string, object>();
            d["path"] = Path ?? "";
            d["exists"] = Exists;
            d["message"] = Message ?? "";
            return d;
        }
    }

    internal sealed class AppSettings
    {
        public Dictionary<string, string> Paths { get; set; }
        public bool ChiakiApplied { get; set; }
        public string LastProfile { get; set; }

        public AppSettings()
        {
            Paths = new Dictionary<string, string>();
            LastProfile = "gta6";
        }
    }

    internal sealed class RegValueBackup
    {
        public int Kind { get; set; }
        public string Value { get; set; }
    }

    internal sealed class RegKeyBackup
    {
        public bool Existed { get; set; }
        public List<string> Names { get; set; }
        public Dictionary<string, RegValueBackup> Values { get; set; }

        public RegKeyBackup()
        {
            Names = new List<string>();
            Values = new Dictionary<string, RegValueBackup>();
        }
    }

    internal sealed class ChiakiBackup
    {
        public string CreatedAt { get; set; }
        public RegKeyBackup Settings { get; set; }
        public RegKeyBackup Keymap { get; set; }

        public ChiakiBackup()
        {
            Settings = new RegKeyBackup();
            Keymap = new RegKeyBackup();
        }
    }

    internal sealed class EmbedBackup
    {
        public bool Existed { get; set; }
        public Dictionary<string, RegValueBackup> Values { get; set; }

        public EmbedBackup()
        {
            Values = new Dictionary<string, RegValueBackup>();
        }
    }

    internal sealed class StudioApp : IDisposable
    {
        public const string ActivateEventName = @"Local\DualSenseStudio.Activate";

        private const string AppName = "PS5KBM";
        private const string AppVersion = "1";
        private const int MaxBody = 8 * 1024 * 1024;
        private const int HeartbeatTimeoutSeconds = 150;

        private const string Csp =
            "default-src 'self'; script-src 'self' 'unsafe-inline'; " +
            "style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; " +
            "font-src 'self' data:; connect-src 'self' blob:; worker-src 'self' blob:; " +
            "object-src 'none'; base-uri 'none'; frame-ancestors 'none'; frame-src https://github.com; form-action 'none'";

        private static readonly string[] PathKeys = { "myinput", "chiaki", "configFolder" };
        private static readonly string[] SettingNames = { "keyboard_enabled", "mouse_touch_enabled", "audio_video_disabled", "hide_cursor" };
        private static readonly string[] KeymapNames =
        {
            "touchpad", "cross", "moon", "box", "pyramid",
            "d-pad_up", "d-pad_left", "d-pad_right", "d-pad_down",
            "dpad_up", "dpad_left", "dpad_right", "dpad_down", // legacy, cleared
            "l2", "l1", "r1", "r2", "l3", "r3", "options", "share", "ps",
            "left_stick_up", "left_stick_down", "left_stick_left", "left_stick_right",
            "right_stick_up", "right_stick_down", "right_stick_left", "right_stick_right",
        };

        /* Test -> Send uses reserved virtual keys so chiaki-ng sees a real
           controller button while MyInput, mappings and cursor capture stay
           untouched. PS/Touchpad are absent: they stay on profile keys. */
        private static readonly Dictionary<string, string> ChiakiTestRegistryNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "cross", "cross" }, { "circle", "moon" }, { "square", "box" }, { "triangle", "pyramid" },
                { "dpad_up", "d-pad_up" }, { "dpad_left", "d-pad_left" },
                { "dpad_right", "d-pad_right" }, { "dpad_down", "d-pad_down" },
                { "l2", "l2" }, { "l1", "l1" }, { "r1", "r1" }, { "r2", "r2" },
                { "l3", "l3" }, { "r3", "r3" }, { "create", "share" }, { "options", "options" },
                { "lstick_up", "left_stick_up" }, { "lstick_down", "left_stick_down" },
                { "lstick_left", "left_stick_left" }, { "lstick_right", "left_stick_right" },
                { "rstick_up", "right_stick_up" }, { "rstick_down", "right_stick_down" },
                { "rstick_left", "right_stick_left" }, { "rstick_right", "right_stick_right" },
            };

        private static readonly Dictionary<string, string> ChiakiTestSequences =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "cross", "Back" }, { "circle", "Forward" }, { "square", "Refresh" }, { "triangle", "Stop" },
                { "dpad_up", "F21" }, { "dpad_left", "F22" },
                { "dpad_right", "F23" }, { "dpad_down", "F24" },
                { "l2", "Volume Down" }, { "l1", "Volume Up" }, { "r1", "Media Next" }, { "r2", "Media Previous" },
                { "l3", "Media Stop" }, { "r3", "Toggle Media Play/Pause" },
                { "create", "Launch Mail" }, { "options", "Launch Media" },
                { "lstick_up", "F13" }, { "lstick_down", "F14" },
                { "lstick_left", "F15" }, { "lstick_right", "F16" },
                { "rstick_up", "F17" }, { "rstick_down", "F18" },
                { "rstick_left", "F19" }, { "rstick_right", "F20" },
            };

        /* chiaki-ng's built-in keys, used until Apply Chiaki writes the
           reserved test keys above. */
        private static readonly Dictionary<string, string> ChiakiTestDefaultSequences =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "cross", "Return" }, { "circle", "Backspace" }, { "square", "Backslash" }, { "triangle", "C" },
                { "dpad_up", "Up" }, { "dpad_left", "Left" }, { "dpad_right", "Right" }, { "dpad_down", "Down" },
                { "l2", "1" }, { "l1", "2" }, { "r1", "3" }, { "r2", "4" },
                { "l3", "5" }, { "r3", "6" }, { "create", "F" }, { "options", "O" },
                { "lstick_up", "Ins" }, { "lstick_down", "Del" },
                { "lstick_left", "[" }, { "lstick_right", "]" },
                { "rstick_up", "PgUp" }, { "rstick_down", "PgDown" },
                { "rstick_left", "-" }, { "rstick_right", "=" },
            };
        private static readonly string[] EmbedValueNames = { "window_type", "geometry", "stream_geometry" };

        private readonly JavaScriptSerializer json;
        private readonly object jsonLock = new object();
        private readonly object settingsLock = new object();
        private readonly object registryLock = new object();
        private readonly object detectLock = new object();
        private readonly object mappingsStateLock = new object();
        private readonly object toggleLabelLock = new object();
        private readonly Semaphore connectionGate = new Semaphore(32, 32);
        private readonly ManualResetEventSlim stopEvent = new ManualResetEventSlim(false);

        private readonly string dataDir;
        private readonly string settingsPath;
        private readonly string backupPath;
        private readonly string sessionPath;
        private readonly string embedBackupPath;
        private readonly string token;
        private readonly TcpListener listener;
        private readonly int port;
        private readonly string webRoot;
        private readonly EventWaitHandle activateEvent;

        private AppSettings settings;
        private Dictionary<string, object> detectCache;
        private DateTime detectCacheAt = DateTime.MinValue;
        private DateTime startedAt;
        private DateTime lastHeartbeat;
        private volatile bool stopping;
        private bool started;
        private int launchedMyInputPid;
        private volatile bool launchedChiakiByApp;
        private static volatile bool injectedHookByApp;
        private IntPtr mappingsStateMap = IntPtr.Zero;
        private IntPtr mappingsStateView = IntPtr.Zero;
        private int mappingsStatePid;
        private string toggleLabelPath;
        private DateTime toggleLabelWrite;
        private string toggleLabelValue;

        public event Action<int> StreamRequested;
        public event Action ActivateRequested;
        public event Action StreamFocusRequested;
        public event Action StreamFocusReleaseRequested;
        public event Action QuitRequested;

        public StudioApp()
        {
            json = new JavaScriptSerializer();
            json.MaxJsonLength = MaxBody;
            json.RecursionLimit = 64;

            dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DualSenseStudio");
            Directory.CreateDirectory(dataDir);

            settingsPath = Path.Combine(dataDir, "settings.json");
            backupPath = Path.Combine(dataDir, "chiaki-backup.json");
            sessionPath = Path.Combine(dataDir, "session.json");
            embedBackupPath = Path.Combine(dataDir, "chiaki-embed.json");

            try
            {
                activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
            }
            catch
            {
                activateEvent = null;
            }

            settings = LoadSettings();
            SeedChiakiDefaults();
            token = NewToken();
            webRoot = PrepareWebRoot();

            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            port = ((IPEndPoint)listener.LocalEndpoint).Port;

            startedAt = DateTime.UtcNow;
            lastHeartbeat = startedAt;
            WriteSession();
        }

        public string Url
        {
            get { return BuildUrl(); }
        }

        public int Port
        {
            get { return port; }
        }

        public bool LaunchedChiakiByApp
        {
            get { return launchedChiakiByApp; }
        }

        public void Start()
        {
            if (started) return;
            started = true;

            var accept = new Thread(AcceptLoop);
            accept.IsBackground = true;
            accept.Name = "dualsense-http";
            accept.Start();

            var watchdog = new Thread(WatchdogLoop);
            watchdog.IsBackground = true;
            watchdog.Name = "dualsense-watchdog";
            watchdog.Start();

            if (activateEvent != null)
            {
                var activate = new Thread(ActivateLoop);
                activate.IsBackground = true;
                activate.Name = "dualsense-activate";
                activate.Start();
            }
        }

        private void ActivateLoop()
        {
            while (!stopping)
            {
                try
                {
                    if (activateEvent.WaitOne(500))
                        RaiseActivateRequested();
                }
                catch (ObjectDisposedException) { return; }
                catch { return; }
            }
        }

        public void Stop()
        {
            RequestStop();
            DeleteSession();
        }

        public void KeepAlive()
        {
            lastHeartbeat = DateTime.UtcNow;
        }

        private void RaiseStreamRequested(int pid)
        {
            Action<int> handler = StreamRequested;
            if (handler == null) return;
            try { handler(pid); }
            catch { }
        }

        private void RaiseActivateRequested()
        {
            Action handler = ActivateRequested;
            if (handler == null) return;
            try { handler(); }
            catch { }
        }

        private void RaiseStreamFocusRequested()
        {
            Action handler = StreamFocusRequested;
            if (handler == null) return;
            try { handler(); }
            catch { }
        }

        private void RaiseStreamFocusReleaseRequested()
        {
            Action handler = StreamFocusReleaseRequested;
            if (handler == null) return;
            try { handler(); }
            catch { }
        }

        private void RaiseQuitRequested()
        {
            Action handler = QuitRequested;
            if (handler == null) return;
            try { handler(); }
            catch { }
        }

        public void Dispose()
        {
            RequestStop();
            try { stopEvent.Dispose(); }
            catch { }
            try { connectionGate.Dispose(); }
            catch { }
            try { if (activateEvent != null) activateEvent.Dispose(); }
            catch { }
        }

        public static bool LaunchBrowser(string url)
        {
            string edge = FindEdge();
            if (!string.IsNullOrEmpty(edge))
            {
                try
                {
                    var psi = new ProcessStartInfo();
                    psi.FileName = edge;
                    psi.Arguments = "--app=\"" + url + "\" --window-size=1440,900 --no-first-run";
                    psi.WorkingDirectory = Path.GetDirectoryName(edge);
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                    return true;
                }
                catch { }
            }

            try
            {
                var psi = new ProcessStartInfo(url);
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private string BuildUrl()
        {
            return "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture) + "/?t=" + token;
        }

        private static string FindEdge()
        {
            var candidates = new List<string>();
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            if (!string.IsNullOrEmpty(pf86)) candidates.Add(Path.Combine(pf86, "Microsoft", "Edge", "Application", "msedge.exe"));
            if (!string.IsNullOrEmpty(pf64)) candidates.Add(Path.Combine(pf64, "Microsoft", "Edge", "Application", "msedge.exe"));
            if (!string.IsNullOrEmpty(local)) candidates.Add(Path.Combine(local, "Microsoft", "Edge", "Application", "msedge.exe"));

            foreach (string c in candidates)
                if (File.Exists(c)) return c;

            string[] keys =
            {
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe",
                @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe"
            };

            foreach (string key in keys)
            {
                try
                {
                    object value = Registry.GetValue(key, "", null);
                    string path = value as string;
                    if (!string.IsNullOrEmpty(path))
                    {
                        path = path.Trim().Trim('"');
                        if (File.Exists(path)) return path;
                    }
                }
                catch { }
            }

            return null;
        }

        private void AcceptLoop()
        {
            while (!stopping)
            {
                TcpClient client = null;
                try
                {
                    client = listener.AcceptTcpClient();
                }
                catch (SocketException)
                {
                    if (!stopping) Thread.Sleep(50);
                    continue;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (InvalidOperationException)
                {
                    break;
                }

                bool accepted;
                try { accepted = connectionGate.WaitOne(0); }
                catch (ObjectDisposedException) { break; }

                if (!accepted)
                {
                    try { client.Close(); }
                    catch { }
                    continue;
                }

                ThreadPool.QueueUserWorkItem(HandleClient, client);
            }
        }

        private void WatchdogLoop()
        {
            while (!stopping)
            {
                try
                {
                    if (stopEvent.Wait(5000)) return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                double idle = (DateTime.UtcNow - lastHeartbeat).TotalSeconds;
                if (idle > HeartbeatTimeoutSeconds)
                {
                    Log("Heartbeat timeout; shutting down.");
                    RaiseQuitRequested();
                    RequestStop();
                    return;
                }
            }
        }

        private void RequestStop()
        {
            if (stopping) return;
            stopping = true;
            try { stopEvent.Set(); }
            catch { }
            try { if (activateEvent != null) activateEvent.Set(); }
            catch { }
            try { listener.Stop(); }
            catch { }
            CloseMappingsState();
        }

        private void HandleClient(object state)
        {
            var client = (TcpClient)state;
            try
            {
                client.NoDelay = true;
                client.ReceiveTimeout = 15000;
                client.SendTimeout = 15000;

                using (client)
                using (NetworkStream stream = client.GetStream())
                {
                    Request req = ReadRequest(stream);
                    if (req == null) return;

                    if (!IsHostAllowed(req))
                    {
                        SendText(stream, 403, "Forbidden", "Invalid Host header.");
                        return;
                    }

                    if (req.Path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase))
                    {
                        SendEmpty(stream, 204);
                        return;
                    }

                    if (req.Path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                    {
                        HandleApi(req, stream);
                        return;
                    }

                    HandleStatic(req, stream);
                }
            }
            catch (IOException) { }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                Log("Client error: " + ex.Message);
            }
            finally
            {
                try { connectionGate.Release(); }
                catch { }
            }
        }

        private static Request ReadRequest(NetworkStream stream)
        {
            var buffer = new MemoryStream();
            var chunk = new byte[4096];
            int headerEnd = -1;

            while (buffer.Length < 32768)
            {
                int read = stream.Read(chunk, 0, chunk.Length);
                if (read <= 0) return null;
                buffer.Write(chunk, 0, read);
                headerEnd = FindHeaderEnd(buffer.GetBuffer(), (int)buffer.Length);
                if (headerEnd >= 0) break;
            }

            if (headerEnd < 0) return null;

            string headerText = Encoding.UTF8.GetString(buffer.GetBuffer(), 0, headerEnd);
            string[] lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length == 0) return null;

            string[] parts = lines[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3) return null;

            var req = new Request();
            req.Method = parts[0].ToUpperInvariant();
            req.Target = parts[1];
            req.Version = parts[2];
            req.Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string name = line.Substring(0, colon).Trim();
                string value = line.Substring(colon + 1).Trim();
                req.Headers[name] = value;
            }

            int queryAt = req.Target.IndexOf('?');
            string rawPath = queryAt >= 0 ? req.Target.Substring(0, queryAt) : req.Target;
            req.Query = queryAt >= 0 ? req.Target.Substring(queryAt + 1) : "";

            if (!rawPath.StartsWith("/", StringComparison.Ordinal)) return null;

            try
            {
                req.Path = Uri.UnescapeDataString(rawPath);
            }
            catch
            {
                return null;
            }

            int length = 0;
            string contentLength;
            if (req.Headers.TryGetValue("Content-Length", out contentLength))
            {
                if (!int.TryParse(contentLength, NumberStyles.Integer, CultureInfo.InvariantCulture, out length))
                    return null;
                if (length < 0 || length > MaxBody)
                    return null;
            }

            if (req.Headers.ContainsKey("Transfer-Encoding"))
                return null;

            req.Body = new byte[length];
            int already = (int)buffer.Length - (headerEnd + 4);
            if (already > length) already = length;
            if (already > 0)
                Buffer.BlockCopy(buffer.GetBuffer(), headerEnd + 4, req.Body, 0, already);

            int offset = already;
            while (offset < length)
            {
                int read = stream.Read(req.Body, offset, length - offset);
                if (read <= 0) return null;
                offset += read;
            }

            return req;
        }

        private static int FindHeaderEnd(byte[] data, int length)
        {
            for (int i = 0; i <= length - 4; i++)
            {
                if (data[i] == 13 && data[i + 1] == 10 && data[i + 2] == 13 && data[i + 3] == 10)
                    return i;
            }
            return -1;
        }

        private bool IsHostAllowed(Request req)
        {
            string host;
            if (!req.Headers.TryGetValue("Host", out host)) return false;
            string expected = "127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
            return string.Equals(host, expected, StringComparison.OrdinalIgnoreCase);
        }

        private bool HasValidToken(Request req)
        {
            string header;
            if (req.Headers.TryGetValue("X-DST-Token", out header) && FixedEquals(header, token))
                return true;

            string cookie;
            if (req.Headers.TryGetValue("Cookie", out cookie))
            {
                foreach (string raw in cookie.Split(';'))
                {
                    string part = raw.Trim();
                    if (part.StartsWith("dst_session=", StringComparison.Ordinal))
                    {
                        if (FixedEquals(part.Substring(12), token)) return true;
                    }
                }
            }

            return false;
        }

        private bool HasValidQueryToken(Request req)
        {
            string t = GetQueryValue(req.Query, "t");
            return t != null && FixedEquals(t, token);
        }

        private bool IsSameOrigin(Request req)
        {
            string origin;
            if (req.Headers.TryGetValue("Origin", out origin) && !string.IsNullOrEmpty(origin))
            {
                string expected = "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
                if (!string.Equals(origin, expected, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            string site;
            if (req.Headers.TryGetValue("Sec-Fetch-Site", out site) && !string.IsNullOrEmpty(site))
            {
                if (!string.Equals(site, "same-origin", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(site, "none", StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        private static bool FixedEquals(string a, string b)
        {
            if (a == null || b == null) return false;
            byte[] left = Encoding.UTF8.GetBytes(a);
            byte[] right = Encoding.UTF8.GetBytes(b);
            if (left.Length != right.Length) return false;

            int diff = 0;
            for (int i = 0; i < left.Length; i++) diff |= left[i] ^ right[i];
            return diff == 0;
        }

        private static string GetQueryValue(string query, string name)
        {
            if (string.IsNullOrEmpty(query)) return null;
            foreach (string pair in query.Split('&'))
            {
                if (pair.Length == 0) continue;
                int eq = pair.IndexOf('=');
                string key = eq >= 0 ? pair.Substring(0, eq) : pair;
                if (!string.Equals(Uri.UnescapeDataString(key), name, StringComparison.Ordinal)) continue;
                string value = eq >= 0 ? pair.Substring(eq + 1) : "";
                return Uri.UnescapeDataString(value.Replace("+", " "));
            }
            return null;
        }

        private static string NewToken()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private void HandleApi(Request req, NetworkStream stream)
        {
            try
            {
                if (!IsSameOrigin(req))
                {
                    SendJson(stream, 403, Error("forbidden", "Cross-origin request blocked."));
                    return;
                }

                if (!HasValidToken(req))
                {
                    SendJson(stream, 401, Error("unauthorized", "Missing or invalid session token. Relaunch PS5KBM."));
                    return;
                }

                string path = req.Path.ToLowerInvariant();

                if (path == "/api/health")
                {
                    RequireMethod(req, "GET");
                    var health = new Dictionary<string, object>();
                    health["ok"] = true;
                    health["app"] = AppName;
                    health["version"] = AppVersion;
                    health["port"] = port;
                    health["pid"] = Process.GetCurrentProcess().Id;
                    health["uptime"] = (int)(DateTime.UtcNow - startedAt).TotalSeconds;
                    SendJson(stream, 200, health);
                    return;
                }

                if (path == "/api/heartbeat")
                {
                    RequireMethod(req, "GET");
                    lastHeartbeat = DateTime.UtcNow;
                    var beat = new Dictionary<string, object>();
                    beat["ok"] = true;
                    beat["uptime"] = (int)(DateTime.UtcNow - startedAt).TotalSeconds;
                    beat["chiakiRunning"] = IsChiakiRunning();
                    beat["streamConnected"] = IsChiakiStreamConnected();
                    beat["myinputRunning"] = IsMyInputRunning();
                    SendJson(stream, 200, beat);
                    return;
                }

                if (path == "/api/state")
                {
                    if (req.Method == "GET")
                    {
                        SendJson(stream, 200, BuildState());
                        return;
                    }
                    if (req.Method == "POST")
                    {
                        SendJson(stream, 200, UpdateState(req));
                        return;
                    }
                    throw new ApiException(405, "method_not_allowed", "Use GET or POST for /api/state.");
                }

                if (path == "/api/mappings-state")
                {
                    RequireMethod(req, "GET");
                    SendJson(stream, 200, ReadMappingsState());
                    return;
                }

                if (path == "/api/detect")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, DetectEndpoint(req));
                    return;
                }

                if (path == "/api/browse")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, Browse(req));
                    return;
                }

                if (path == "/api/save-config")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, SaveConfig(req));
                    return;
                }

                if (path == "/api/install-plugin")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, InstallPlugin(req));
                    return;
                }

                if (path == "/api/chiaki")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, ApplyChiaki(req));
                    return;
                }

                if (path == "/api/chiaki-restore")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, RestoreChiaki(req));
                    return;
                }

                if (path == "/api/launch")
                {
                    RequireMethod(req, "POST");
                    var launch = LaunchGame(req);
                    SendJson(stream, 200, launch);
                    RaiseStreamRequested(0);
                    return;
                }

                if (path == "/api/send-input")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, SendTestInput(req));
                    return;
                }

                if (path == "/api/export")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, ExportProfile(req));
                    return;
                }

                if (path == "/api/import")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, ImportProfile(req));
                    return;
                }

                if (path == "/api/open")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, OpenPath(req));
                    return;
                }

                if (path == "/api/quit")
                {
                    RequireMethod(req, "POST");
                    SendJson(stream, 200, Ok());
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        Thread.Sleep(250);
                        RaiseQuitRequested();
                        RequestStop();
                    });
                    return;
                }

                SendJson(stream, 404, Error("not_found", "Unknown local bridge endpoint."));
            }
            catch (ApiException ex)
            {
                SendJson(stream, ex.Status, Error(ex.Code, ex.Message));
            }
            catch (Exception ex)
            {
                Log("API " + req.Path + ": " + ex);
                SendJson(stream, 500, Error("internal_error", "The local bridge hit an unexpected error: " + ex.Message));
            }
        }

        private static void RequireMethod(Request req, string method)
        {
            if (!string.Equals(req.Method, method, StringComparison.OrdinalIgnoreCase))
                throw new ApiException(405, "method_not_allowed", "Use " + method + " for this endpoint.");
        }

        private Dictionary<string, object> BuildState()
        {
            var state = new Dictionary<string, object>();
            state["ok"] = true;
            state["version"] = AppVersion;
            state["paths"] = PathsDictionary(settings.Paths);
            state["detected"] = DetectAll(settings.Paths, false);
            state["chiakiApplied"] = settings.ChiakiApplied;
            state["backupAvailable"] = File.Exists(backupPath);
            state["chiakiRunning"] = IsChiakiRunning();
            state["streamConnected"] = IsChiakiStreamConnected();
            state["myinputRunning"] = IsMyInputRunning();
            state["dataFolder"] = dataDir;
            return state;
        }

        private const uint MappingsStateMagic = 0x5741534Du;
        private const uint MappingsStateVersion = 1u;
        private const uint FILE_MAP_READ = 0x0004u;

        /* The mouseaim plugin publishes MyInput's live G.Disable state here.
           It is the only way to see toggles made with the physical hotkey or
           Pause, because MyInput has no IPC for that flag. */
        internal Dictionary<string, object> ReadMappingsState()
        {
            var result = new Dictionary<string, object>();
            result["ok"] = true;

            Process chiaki = FindChiakiProcess();
            if (chiaki == null)
            {
                CloseMappingsState();
                result["available"] = false;
                result["known"] = false;
                result["enabled"] = false;
                result["fresh"] = false;
                result["foreground"] = false;
                result["configured"] = false;
                result["stale"] = false;
                result["revision"] = 0;
                result["stateTick"] = 0;
                result["ageMs"] = 0;
                result["chiakiRunning"] = false;
                return result;
            }

            int pid;
            try { pid = chiaki.Id; }
            finally { chiaki.Dispose(); }

            lock (mappingsStateLock)
            {
                if (mappingsStateView == IntPtr.Zero || mappingsStatePid != pid)
                {
                    CloseMappingsStateLocked();
                    OpenMappingsStateLocked(pid);
                }

                result["chiakiRunning"] = true;
                result["pid"] = pid;

                if (mappingsStateView == IntPtr.Zero)
                {
                    result["available"] = false;
                    result["known"] = false;
                    result["enabled"] = false;
                    result["fresh"] = false;
                    result["foreground"] = false;
                    result["configured"] = false;
                    result["stale"] = false;
                    result["revision"] = 0;
                    result["stateTick"] = 0;
                    result["ageMs"] = 0;
                    return result;
                }

                var snapshot = new MappingsStateNative();
                bool valid = false;
                int sequenceOffset = (int)Marshal.OffsetOf(typeof(MappingsStateNative), "Sequence");
                for (int attempt = 0; attempt < 8 && !valid; attempt++)
                {
                    int before = Marshal.ReadInt32(mappingsStateView, sequenceOffset);
                    if ((before & 1) != 0)
                    {
                        Thread.Sleep(1);
                        continue;
                    }

                    Thread.MemoryBarrier();
                    snapshot = (MappingsStateNative)Marshal.PtrToStructure(
                        mappingsStateView, typeof(MappingsStateNative));
                    Thread.MemoryBarrier();

                    int after = Marshal.ReadInt32(mappingsStateView, sequenceOffset);
                    valid = before == after && (after & 1) == 0;
                }

                if (!valid ||
                    snapshot.Magic != MappingsStateMagic ||
                    snapshot.Version != MappingsStateVersion ||
                    snapshot.Size != (uint)Marshal.SizeOf(typeof(MappingsStateNative)))
                {
                    result["available"] = false;
                    result["known"] = false;
                    result["enabled"] = false;
                    result["fresh"] = false;
                    result["foreground"] = false;
                    result["configured"] = false;
                    result["stale"] = false;
                    result["revision"] = 0;
                    result["stateTick"] = 0;
                    result["ageMs"] = 0;
                    return result;
                }

                uint now = unchecked((uint)Environment.TickCount);
                uint age = now - snapshot.UpdatedTick;
                bool stale = age > 2000;
                bool configured = snapshot.Configured != 0;

                result["available"] = true;
                result["known"] = configured && snapshot.State != 0 && !stale;
                result["enabled"] = snapshot.State == 1;
                result["fresh"] = snapshot.Fresh != 0 && !stale;
                result["foreground"] = snapshot.Foreground != 0;
                result["configured"] = configured;
                result["stale"] = stale;
                result["revision"] = snapshot.Revision;
                result["stateTick"] = snapshot.StateTick;
                result["ageMs"] = age;
                return result;
            }
        }

        private void OpenMappingsStateLocked(int pid)
        {
            string name = "Local\\PS5KBMMappingsState." +
                pid.ToString(CultureInfo.InvariantCulture);
            IntPtr map = OpenFileMapping(FILE_MAP_READ, false, name);
            mappingsStatePid = pid;
            if (map == IntPtr.Zero) return;

            IntPtr view = MapViewOfFile(map, FILE_MAP_READ, 0, 0,
                (UIntPtr)(uint)Marshal.SizeOf(typeof(MappingsStateNative)));
            if (view == IntPtr.Zero)
            {
                CloseHandle(map);
                return;
            }

            mappingsStateMap = map;
            mappingsStateView = view;
        }

        private void CloseMappingsStateLocked()
        {
            if (mappingsStateView != IntPtr.Zero)
            {
                UnmapViewOfFile(mappingsStateView);
                mappingsStateView = IntPtr.Zero;
            }
            if (mappingsStateMap != IntPtr.Zero)
            {
                CloseHandle(mappingsStateMap);
                mappingsStateMap = IntPtr.Zero;
            }
            mappingsStatePid = 0;
        }

        private void CloseMappingsState()
        {
            lock (mappingsStateLock)
            {
                CloseMappingsStateLocked();
            }
        }

        /* The stream warning needs the same key the running profile uses
           for ToggleDisable. Read it from the generated ini so it follows any
           reassignment made in Setup, and cache it until the file changes. */
        internal string GetEnableToggleLabel()
        {
            try
            {
                string myinput = "";
                if (settings.Paths != null)
                    settings.Paths.TryGetValue("myinput", out myinput);
                myinput = CleanPath(myinput ?? "");
                if (myinput.Length == 0) return "Pause";

                string profile = string.IsNullOrEmpty(settings.LastProfile)
                    ? "gta6"
                    : settings.LastProfile;
                string configPath = FindConfigFile(Path.GetDirectoryName(myinput), profile);
                if (configPath == null) return "Pause";

                DateTime write = File.GetLastWriteTimeUtc(configPath);
                lock (toggleLabelLock)
                {
                    if (toggleLabelValue != null &&
                        toggleLabelPath == configPath &&
                        toggleLabelWrite == write)
                    {
                        return toggleLabelValue;
                    }
                }

                string label = ReadToggleLabel(configPath);
                lock (toggleLabelLock)
                {
                    toggleLabelPath = configPath;
                    toggleLabelWrite = write;
                    toggleLabelValue = label;
                }
                return label;
            }
            catch
            {
                return "Pause";
            }
        }

        private static string ReadToggleLabel(string configPath)
        {
            string preferred = null;
            string pause = null;

            try
            {
                foreach (string raw in File.ReadAllLines(configPath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';' || line[0] == '[')
                        continue;

                    int hash = line.IndexOf('#');
                    if (hash >= 0) line = line.Substring(0, hash).Trim();

                    int colon = line.IndexOf(':');
                    if (colon <= 0) continue;

                    string key = line.Substring(0, colon).Trim();
                    if (key.Length == 0) continue;

                    bool toggle = false;
                    string[] actions = line.Substring(colon + 1)
                        .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string action in actions)
                    {
                        if (action.Equals("ToggleDisable", StringComparison.OrdinalIgnoreCase))
                        {
                            toggle = true;
                            break;
                        }
                    }
                    if (!toggle) continue;

                    if (key.Equals("Pause", StringComparison.OrdinalIgnoreCase))
                        pause = key;
                    else if (preferred == null)
                        preferred = key;
                }
            }
            catch { }

            return FriendlyHotkey(preferred ?? pause ?? "Pause");
        }

        private static string FriendlyHotkey(string token)
        {
            switch (token)
            {
                case "LButton": return "left mouse button (LMB)";
                case "MButton": return "middle mouse button (MMB)";
                case "RButton": return "right mouse button (RMB)";
                case "XButton1": return "mouse button 4 (MB4)";
                case "XButton2": return "mouse button 5 (MB5)";
                case "Escape": return "Esc";
                case "Space": return "Space";
                case "Tab": return "Tab";
                case "Enter": return "Enter";
                case "Backspace": return "Backspace";
                case "Delete": return "Delete";
                case "Insert": return "Insert";
                case "Home": return "Home";
                case "End": return "End";
                case "PageUp": return "Page Up";
                case "PageDown": return "Page Down";
                case "Up": return "Up arrow";
                case "Down": return "Down arrow";
                case "Left": return "Left arrow";
                case "Right": return "Right arrow";
                case "CapsLock": return "Caps Lock";
                case "NumLock": return "Num Lock";
                case "ScrollLock": return "Scroll Lock";
                case "Pause": return "Pause";
                case "PrintScreen": return "Print Screen";
                case "ContextMenu": return "Menu key";
                case "LShift": return "Left Shift";
                case "RShift": return "Right Shift";
                case "LControl": return "Left Ctrl";
                case "RControl": return "Right Ctrl";
                case "LAlt": return "Left Alt";
                case "RAlt": return "Right Alt";
                case "LWindows": return "Left Windows key";
                case "RWindows": return "Right Windows key";
            }

            if (token.StartsWith("Numpad", StringComparison.Ordinal) && token.Length == 7)
                return "Numpad " + token.Substring(6);
            if (token.StartsWith("Browser.", StringComparison.Ordinal))
                return "Browser " + token.Substring(8);
            if (token.StartsWith("Media.", StringComparison.Ordinal))
                return "Media " + token.Substring(6);
            if (token.StartsWith("Volume.", StringComparison.Ordinal))
                return "Volume " + token.Substring(7);
            return token;
        }

        private Dictionary<string, object> UpdateState(Request req)
        {
            var body = ParseBody(req);
            bool changed = false;

            var paths = GetObject(body, "paths");
            if (paths != null)
            {
                var next = ReadPaths(paths);
                if (!PathsEqual(settings.Paths, next))
                {
                    settings.Paths = next;
                    InvalidateDetect();
                    changed = true;
                }
            }

            object applied;
            if (body.TryGetValue("registryApplied", out applied))
            {
                bool nextApplied = ToBool(applied, settings.ChiakiApplied);
                if (nextApplied != settings.ChiakiApplied)
                {
                    settings.ChiakiApplied = nextApplied;
                    changed = true;
                }
            }

            string profileName;
            if (TryGetString(body, "profileName", out profileName))
            {
                string clean = CleanShort(profileName, 80);
                if (!string.Equals(clean, settings.LastProfile, StringComparison.Ordinal))
                {
                    settings.LastProfile = clean;
                    changed = true;
                }
            }

            if (changed) SaveSettings();

            var result = new Dictionary<string, object>();
            result["ok"] = true;
            result["paths"] = PathsDictionary(settings.Paths);
            result["chiakiRunning"] = IsChiakiRunning();
            result["myinputRunning"] = IsMyInputRunning();
            result["backupAvailable"] = File.Exists(backupPath);
            result["chiakiApplied"] = settings.ChiakiApplied;
            return result;
        }

        private Dictionary<string, object> DetectEndpoint(Request req)
        {
            var body = ParseBody(req);
            var hints = settings.Paths;
            var sent = GetObject(body, "paths");
            if (sent != null) hints = ReadPaths(sent);

            var result = new Dictionary<string, object>();
            result["ok"] = true;
            result["detected"] = DetectAll(hints, true);
            result["chiakiRunning"] = IsChiakiRunning();
            result["myinputRunning"] = IsMyInputRunning();
            return result;
        }

        private Dictionary<string, object> ParseBody(Request req)
        {
            if (req.Body == null || req.Body.Length == 0)
                return new Dictionary<string, object>();

            string text = Encoding.UTF8.GetString(req.Body);
            object raw;
            try
            {
                raw = JsonDeserializeObject(text);
            }
            catch
            {
                throw new ApiException(400, "invalid_json", "The request body is not valid JSON.");
            }

            var dict = raw as Dictionary<string, object>;
            if (dict == null)
                throw new ApiException(400, "invalid_json", "The request body must be a JSON object.");
            return dict;
        }

        private static Dictionary<string, string> ReadPaths(Dictionary<string, object> source)
        {
            var result = new Dictionary<string, string>();
            foreach (string key in PathKeys)
            {
                string value;
                result[key] = TryGetString(source, key, out value) ? CleanPath(value) : "";
            }
            return result;
        }

        private static Dictionary<string, string> PathsDictionary(Dictionary<string, string> source)
        {
            var result = new Dictionary<string, string>();
            foreach (string key in PathKeys)
            {
                string value = "";
                if (source != null) source.TryGetValue(key, out value);
                result[key] = value ?? "";
            }
            return result;
        }

        private static bool PathsEqual(Dictionary<string, string> a, Dictionary<string, string> b)
        {
            foreach (string key in PathKeys)
            {
                string left = "";
                string right = "";
                if (a != null) a.TryGetValue(key, out left);
                if (b != null) b.TryGetValue(key, out right);
                if (!string.Equals(left ?? "", right ?? "", StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }

        private static string CleanPath(string value)
        {
            if (value == null) return "";
            value = value.Trim().Trim('"');
            if (value.Length > 512) return "";
            foreach (char c in value)
            {
                if (char.IsControl(c)) return "";
            }
            return value;
        }

        private static string CleanShort(string value, int max)
        {
            if (value == null) return "";
            value = value.Trim();
            if (value.Length > max) value = value.Substring(0, max);
            var sb = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (!char.IsControl(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        private static Dictionary<string, object> GetObject(Dictionary<string, object> parent, string key)
        {
            object value;
            if (parent != null && parent.TryGetValue(key, out value))
                return value as Dictionary<string, object>;
            return null;
        }

        private static bool TryGetString(Dictionary<string, object> parent, string key, out string result)
        {
            result = null;
            object value;
            if (parent == null || !parent.TryGetValue(key, out value) || value == null)
                return false;
            result = value as string;
            return result != null;
        }

        private static string GetString(Dictionary<string, object> parent, string key, string fallback)
        {
            string value;
            return TryGetString(parent, key, out value) ? value : fallback;
        }

        private static int GetInt(Dictionary<string, object> parent, string key, int fallback)
        {
            object value;
            if (parent == null || !parent.TryGetValue(key, out value) || value == null)
                return fallback;

            if (value is bool) return ((bool)value) ? 1 : 0;
            if (value is int) return (int)value;
            if (value is long) return (int)(long)value;
            if (value is decimal) return (int)(decimal)value;
            if (value is double) return (int)(double)value;

            string text = value as string;
            int parsed;
            if (text != null && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                return parsed;
            return fallback;
        }

        private static bool ToBool(object value, bool fallback)
        {
            if (value == null) return fallback;
            if (value is bool) return (bool)value;
            if (value is int) return (int)value != 0;
            if (value is long) return (long)value != 0;
            if (value is decimal) return (decimal)value != 0;
            if (value is double) return (double)value != 0;
            string text = value as string;
            bool parsed;
            if (text != null && bool.TryParse(text, out parsed)) return parsed;
            return fallback;
        }

        private static Dictionary<string, object> Ok()
        {
            var d = new Dictionary<string, object>();
            d["ok"] = true;
            return d;
        }

        private static Dictionary<string, object> Canceled()
        {
            var d = new Dictionary<string, object>();
            d["ok"] = true;
            d["canceled"] = true;
            return d;
        }

        private static Dictionary<string, object> Error(string code, string message)
        {
            var d = new Dictionary<string, object>();
            d["ok"] = false;
            d["error"] = message;
            d["code"] = code;
            return d;
        }

        private string JsonSerialize(object value)
        {
            lock (jsonLock) return json.Serialize(value);
        }

        private T JsonDeserialize<T>(string text)
        {
            lock (jsonLock) return json.Deserialize<T>(text);
        }

        private object JsonDeserializeObject(string text)
        {
            lock (jsonLock) return json.DeserializeObject(text);
        }

        /* ---------- detection ---------- */

        private Dictionary<string, object> DetectAll(Dictionary<string, string> hints, bool force)
        {
            lock (detectLock)
            {
                if (!force && detectCache != null &&
                    (DateTime.UtcNow - detectCacheAt).TotalSeconds < 2.0)
                    return detectCache;

                PathStatus myinput = DetectFile(hints, "myinput", FileCandidates("myinput_inject.exe"));
                PathStatus chiaki = DetectFile(hints, "chiaki", FileCandidates("chiaki.exe"));
                PathStatus config = DetectConfigFolder(myinput.Path);

                var result = new Dictionary<string, object>();
                result["myinput"] = myinput.ToDictionary();
                result["chiaki"] = chiaki.ToDictionary();
                result["configFolder"] = config.ToDictionary();
                result["plugin"] = DetectPlugin(myinput.Path, config.Path);

                detectCache = result;
                detectCacheAt = DateTime.UtcNow;
                return result;
            }
        }

        private void InvalidateDetect()
        {
            lock (detectLock)
            {
                detectCache = null;
                detectCacheAt = DateTime.MinValue;
            }
        }

        private static PathStatus DetectFile(Dictionary<string, string> hints, string key, List<string> candidates)
        {
            // Prefer the tools beside PS5KBM.exe. A stale path left in older
            // settings must never win over the portable bundle.
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            foreach (string candidate in candidates)
            {
                if (IsInsideDirectory(candidate, baseDir) && File.Exists(candidate))
                    return new PathStatus(candidate, true, "Found " + Path.GetFileName(candidate));
            }

            string hint = "";
            if (hints != null) hints.TryGetValue(key, out hint);

            if (!string.IsNullOrEmpty(hint))
            {
                string path = CleanPath(hint);
                if (path.Length > 0)
                {
                    try
                    {
                        if (File.Exists(path))
                            return new PathStatus(Path.GetFullPath(path), true, "Found " + Path.GetFileName(path));
                        if (Directory.Exists(path))
                        {
                            string inner = FindInFolder(path, key == "myinput" ? "myinput_inject.exe" : "chiaki.exe");
                            if (inner != null)
                                return new PathStatus(inner, true, "Found " + Path.GetFileName(inner));
                        }
                    }
                    catch { }
                    // The saved path is stale. Fall through to the remaining
                    // candidates instead of blocking detection on it.
                }
            }

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                    return new PathStatus(candidate, true, "Found " + Path.GetFileName(candidate));
            }

            return new PathStatus("", false, "Bundled tool not found - re-extract the complete PS5KBM folder");
        }

        private static bool IsInsideDirectory(string path, string dir)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(dir)) return false;
            try
            {
                string full = Path.GetFullPath(path);
                string root = Path.GetFullPath(dir);
                if (!root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
                    root += Path.DirectorySeparatorChar;
                return full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static PathStatus DetectConfigFolder(string myinputPath)
        {
            // Keep the profile beside the MyInput copy that will actually run.
            // This prevents a stale config-folder hint from writing gta6.ini
            // into an old install while the bundled MyInput reads another one.
            var candidates = new List<string>();
            if (!string.IsNullOrEmpty(myinputPath))
            {
                string dir = Path.GetDirectoryName(myinputPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    AddFullPath(candidates, Path.Combine(dir, "Configs"));
                    AddFullPath(candidates, Path.Combine(dir, "..", "Configs"));
                    AddFullPath(candidates, Path.Combine(dir, "..", "..", "Configs"));
                }
            }

            foreach (string candidate in candidates)
            {
                if (Directory.Exists(candidate))
                    return new PathStatus(candidate, true, "Configs folder found");
            }

            if (candidates.Count > 0)
                return new PathStatus(candidates[0], false, "Configs folder missing - it will be created");

            // With no detected MyInput there is no portable Configs folder to
            // use. Report the missing bundle instead of creating a stray one.
            return new PathStatus("", false, "Bundled MyInput folder not found - re-extract the complete PS5KBM folder");
        }

        private static void AddFullPath(List<string> list, string path)
        {
            try
            {
                string full = Path.GetFullPath(path);
                if (!list.Contains(full, StringComparer.OrdinalIgnoreCase))
                    list.Add(full);
            }
            catch { }
        }

        /* ---------- mouseaim plugin ---------- */

        private static readonly object pluginResourceLock = new object();
        private static byte[] pluginX64Bytes;
        private static byte[] pluginX86Bytes;
        private static byte[] pluginDefBytes;

        private static byte[] PluginResource(string name)
        {
            lock (pluginResourceLock)
            {
                if (name == "mouseaim_x64.dll" && pluginX64Bytes != null) return pluginX64Bytes;
                if (name == "mouseaim_x86.dll" && pluginX86Bytes != null) return pluginX86Bytes;
                if (name == "mouseaim.def" && pluginDefBytes != null) return pluginDefBytes;

                Assembly assembly = Assembly.GetExecutingAssembly();
                Stream stream = assembly.GetManifestResourceStream(name);
                if (stream == null)
                {
                    foreach (string resourceName in assembly.GetManifestResourceNames())
                    {
                        if (resourceName.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                            resourceName.EndsWith("." + name, StringComparison.OrdinalIgnoreCase))
                        {
                            stream = assembly.GetManifestResourceStream(resourceName);
                            break;
                        }
                    }
                }
                if (stream == null)
                    throw new InvalidOperationException("Embedded plugin resource not found: " + name);

                using (stream)
                using (var memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    byte[] bytes = memory.ToArray();
                    if (name == "mouseaim_x64.dll") pluginX64Bytes = bytes;
                    else if (name == "mouseaim_x86.dll") pluginX86Bytes = bytes;
                    else if (name == "mouseaim.def") pluginDefBytes = bytes;
                    return bytes;
                }
            }
        }

        private static string FindMyInputRoot(string myinput, string configFolder)
        {
            if (!string.IsNullOrEmpty(configFolder))
            {
                try
                {
                    string full = Path.GetFullPath(configFolder).TrimEnd(
                        Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(Path.GetFileName(full), "Configs", StringComparison.OrdinalIgnoreCase))
                        return Path.GetDirectoryName(full);
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(myinput))
            {
                try
                {
                    string full = Path.GetFullPath(myinput);
                    string dir = Path.GetDirectoryName(full);
                    if (string.IsNullOrEmpty(dir)) return null;
                    string name = Path.GetFileName(dir);
                    if (string.Equals(name, "x64", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "Win32", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "x86", StringComparison.OrdinalIgnoreCase))
                    {
                        return Path.GetDirectoryName(dir);
                    }
                    return dir;
                }
                catch { }
            }

            return null;
        }

        private Dictionary<string, object> DetectPlugin(string myinput, string configFolder)
        {
            var result = new Dictionary<string, object>();
            string root = FindMyInputRoot(myinput, configFolder);
            if (root == null)
            {
                result["exists"] = false;
                result["current"] = false;
                result["path"] = "";
                result["message"] = "Set the MyInput path to install the plugin";
                return result;
            }

            string pluginDir = Path.Combine(root, "plugins", "mouseaim");
            string x64Path = Path.Combine(pluginDir, "x64", "mouseaim_hook.dll");
            string x86Path = Path.Combine(pluginDir, "Win32", "mouseaim_hook.dll");
            string defPath = Path.Combine(pluginDir, "mouseaim.def");
            bool exists = File.Exists(x64Path) && File.Exists(x86Path) && File.Exists(defPath);
            bool current = false;
            if (exists)
            {
                try
                {
                    current = FileEqualsBytes(x64Path, PluginResource("mouseaim_x64.dll")) &&
                              FileEqualsBytes(x86Path, PluginResource("mouseaim_x86.dll")) &&
                              FileEqualsBytes(defPath, PluginResource("mouseaim.def"));
                }
                catch { }
            }

            result["exists"] = exists;
            result["current"] = current;
            result["path"] = pluginDir;
            result["message"] = current ? "mouseaim plugin installed"
                : exists ? "mouseaim plugin needs an update"
                : "mouseaim plugin not installed";
            return result;
        }

        private static bool FileEqualsBytes(string path, byte[] expected)
        {
            try
            {
                if (!File.Exists(path)) return false;
                if (new FileInfo(path).Length != expected.Length) return false;
                byte[] actual = File.ReadAllBytes(path);
                if (actual.Length != expected.Length) return false;
                for (int i = 0; i < actual.Length; i++)
                {
                    if (actual[i] != expected[i]) return false;
                }
                return true;
            }
            catch { return false; }
        }

        private static string FindInFolder(string dir, string exeName)
        {
            string[] checks =
            {
                Path.Combine(dir, exeName),
                Path.Combine(dir, "x64", exeName),
                Path.Combine(dir, "bin", exeName),
                Path.Combine(dir, "MyInput_Windows", exeName),
                Path.Combine(dir, "MyInput_Windows", "x64", exeName),
                Path.Combine(dir, "chiaki-ng-Win", exeName),
                Path.Combine(dir, "chiaki-ng", exeName),
                Path.Combine(dir, "runtime", exeName),
                Path.Combine(dir, "runtime", "x64", exeName),
                Path.Combine(dir, "runtime", "MyInput_Windows", exeName),
                Path.Combine(dir, "runtime", "MyInput_Windows", "x64", exeName),
                Path.Combine(dir, "runtime", "chiaki-ng-Win", exeName),
                Path.Combine(dir, "runtime", "chiaki-ng", exeName)
            };

            foreach (string candidate in checks)
            {
                try
                {
                    if (File.Exists(candidate)) return Path.GetFullPath(candidate);
                }
                catch { }
            }
            return null;
        }

        private static List<string> FileCandidates(string exeName)
        {
            var list = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Action<string> add = delegate(string raw)
            {
                if (string.IsNullOrEmpty(raw)) return;
                try
                {
                    string full = Path.GetFullPath(raw);
                    if (seen.Add(full)) list.Add(full);
                }
                catch { }
            };

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string dir = baseDir;

            // The portable bundle keeps the tools beside the exe. Check those
            // exact layouts first so a bundled copy always wins over stale or
            // unrelated paths elsewhere on the machine.
            add(Path.Combine(baseDir, "MyInput_Windows", "x64", exeName));
            add(Path.Combine(baseDir, "MyInput_Windows", exeName));
            add(Path.Combine(baseDir, "chiaki-ng-Win", exeName));
            add(Path.Combine(baseDir, "chiaki-ng", exeName));
            add(Path.Combine(baseDir, "runtime", "MyInput_Windows", "x64", exeName));
            add(Path.Combine(baseDir, "runtime", "MyInput_Windows", exeName));
            add(Path.Combine(baseDir, "runtime", "chiaki-ng-Win", exeName));
            add(Path.Combine(baseDir, "runtime", "chiaki-ng", exeName));
            add(Path.Combine(baseDir, "runtime", exeName));
            add(Path.Combine(baseDir, "runtime", "x64", exeName));
            add(Path.Combine(baseDir, exeName));
            add(Path.Combine(baseDir, "x64", exeName));

            for (int i = 0; i < 6 && !string.IsNullOrEmpty(dir); i++)
            {
                add(Path.Combine(dir, exeName));
                add(Path.Combine(dir, "x64", exeName));
                add(Path.Combine(dir, "bin", exeName));
                add(Path.Combine(dir, "MyInput_Windows", exeName));
                add(Path.Combine(dir, "MyInput_Windows", "x64", exeName));
                add(Path.Combine(dir, "chiaki-ng-Win", exeName));
                add(Path.Combine(dir, "chiaki-ng", exeName));
                dir = Path.GetDirectoryName(dir);
            }

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            if (!string.IsNullOrEmpty(home))
            {
                add(Path.Combine(home, "MyInput_Windows", "x64", exeName));
                add(Path.Combine(home, "MyInput_Windows", exeName));
                add(Path.Combine(home, "MyInput", "x64", exeName));
                add(Path.Combine(home, "chiaki-ng-Win", exeName));
                add(Path.Combine(home, "chiaki-ng", exeName));
                add(Path.Combine(home, "Desktop", "MyInput_Windows", "x64", exeName));
                add(Path.Combine(home, "Desktop", "chiaki-ng-Win", exeName));
            }
            if (!string.IsNullOrEmpty(local))
            {
                add(Path.Combine(local, "MyInput", "x64", exeName));
                add(Path.Combine(local, "Programs", "MyInput", "x64", exeName));
                add(Path.Combine(local, "chiaki-ng", exeName));
                add(Path.Combine(local, "Programs", "chiaki-ng", exeName));
            }
            if (!string.IsNullOrEmpty(roaming))
            {
                add(Path.Combine(roaming, "MyInput", "x64", exeName));
            }
            if (!string.IsNullOrEmpty(pf))
            {
                add(Path.Combine(pf, "MyInput", "x64", exeName));
                add(Path.Combine(pf, "chiaki-ng", exeName));
            }
            if (!string.IsNullOrEmpty(pf86))
            {
                add(Path.Combine(pf86, "chiaki-ng", exeName));
            }

            add(@"C:\MyInput_Windows\x64\" + exeName);
            add(@"C:\chiaki-ng\" + exeName);

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string part in pathEnv.Split(';'))
            {
                if (!string.IsNullOrWhiteSpace(part))
                    add(Path.Combine(part.Trim(), exeName));
            }

            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (!string.IsNullOrEmpty(desktop) && Directory.Exists(desktop))
                {
                    int count = 0;
                    foreach (string sub in Directory.EnumerateDirectories(desktop))
                    {
                        if (++count > 250) break;
                        add(Path.Combine(sub, exeName));
                        add(Path.Combine(sub, "x64", exeName));
                        add(Path.Combine(sub, "MyInput_Windows", "x64", exeName));
                        add(Path.Combine(sub, "chiaki-ng-Win", exeName));
                        add(Path.Combine(sub, "chiaki-ng", exeName));
                    }
                }
            }
            catch { }

            AddAppPath(add, exeName);

            if (!AnyExists(list))
                AddUninstallLocations(add, exeName);

            return list;
        }

        private static bool AnyExists(List<string> list)
        {
            foreach (string path in list)
            {
                if (File.Exists(path)) return true;
            }
            return false;
        }

        private static void AddAppPath(Action<string> add, string exeName)
        {
            string[] keys =
            {
                @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exeName,
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exeName,
                @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\" + exeName
            };

            foreach (string key in keys)
            {
                try
                {
                    object value = Registry.GetValue(key, "", null);
                    string path = value as string;
                    if (!string.IsNullOrEmpty(path))
                    {
                        path = path.Trim().Trim('"');
                        add(path);
                        try { add(Path.Combine(Path.GetDirectoryName(path), exeName)); }
                        catch { }
                    }
                }
                catch { }
            }
        }

        private static void AddUninstallLocations(Action<string> add, string exeName)
        {
            string needle = exeName == "chiaki.exe" ? "chiaki" : "myinput";
            RegistryView[] views = Environment.Is64BitOperatingSystem
                ? new[] { RegistryView.Registry64, RegistryView.Registry32 }
                : new[] { RegistryView.Default };

            foreach (RegistryView view in views)
            {
                foreach (RegistryHive hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
                {
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey uninstall = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                        {
                            if (uninstall == null) continue;
                            int count = 0;
                            foreach (string name in uninstall.GetSubKeyNames())
                            {
                                if (++count > 500) break;
                                try
                                {
                                    using (RegistryKey sub = uninstall.OpenSubKey(name))
                                    {
                                        if (sub == null) continue;
                                        string display = sub.GetValue("DisplayName") as string;
                                        if (display == null || display.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0) continue;
                                        string location = sub.GetValue("InstallLocation") as string;
                                        if (string.IsNullOrEmpty(location)) continue;
                                        location = location.Trim().Trim('"');
                                        add(Path.Combine(location, exeName));
                                        add(Path.Combine(location, "bin", exeName));
                                        add(Path.Combine(location, "x64", exeName));
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
        }

        /* ---------- settings ---------- */

        private AppSettings LoadSettings()
        {
            var result = new AppSettings();
            try
            {
                if (File.Exists(settingsPath))
                {
                    string text = File.ReadAllText(settingsPath, Encoding.UTF8);
                    AppSettings loaded = JsonDeserialize<AppSettings>(text);
                    if (loaded != null) result = loaded;
                }
            }
            catch (Exception ex)
            {
                Log("Settings load: " + ex.Message);
            }

            if (result.Paths == null)
                result.Paths = new Dictionary<string, string>();
            foreach (string key in PathKeys)
            {
                if (!result.Paths.ContainsKey(key))
                    result.Paths[key] = "";
            }
            if (result.LastProfile == null)
                result.LastProfile = "gta6";
            return result;
        }

        private void SaveSettings()
        {
            lock (settingsLock)
            {
                WriteJsonAtomic(settingsPath, JsonSerialize(settings));
            }
        }

        private static void WriteJsonAtomic(string path, string text)
        {
            string tmp = path + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(tmp, text, new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(tmp, path, null, true);
                    }
                    catch
                    {
                        File.Copy(tmp, path, true);
                        File.Delete(tmp);
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); }
                catch { }
                throw;
            }
        }

        /* ---------- chiaki registry ---------- */

        /* On a fresh install the chiaki-ng registry is empty, so chiaki falls
           back to its compiled-in defaults: mouse touchpad enabled, keyboard
           disabled and the stream pointer hidden. Seed the values the PS5KBM
           stack depends on at app startup so a bundled chiaki launch starts
           with the mouse touchpad off and a visible cursor even before the
           user's first Apply settings or launch. Values chiaki or the user
           already wrote are left untouched, and the seed is skipped while
           chiaki runs so it cannot fight a process that would rewrite the key
           on exit. */
        private void SeedChiakiDefaults()
        {
            if (IsChiakiRunning()) return;

            try
            {
                using (RegistryKey baseKey = OpenCurrentUser())
                {
                    using (RegistryKey sk = baseKey.CreateSubKey(@"Software\Chiaki\Chiaki\settings"))
                    {
                        if (sk == null) return;
                        if (sk.GetValue("mouse_touch_enabled") == null)
                            sk.SetValue("mouse_touch_enabled", 0, RegistryValueKind.DWord);
                        if (sk.GetValue("keyboard_enabled") == null)
                            sk.SetValue("keyboard_enabled", 1, RegistryValueKind.DWord);
                        if (sk.GetValue("hide_cursor") == null)
                            sk.SetValue("hide_cursor", 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Could not seed chiaki-ng defaults: " + ex.Message);
            }
        }

        private Dictionary<string, object> ApplyChiaki(Request req)
        {
            if (IsChiakiRunning())
                throw new ApiException(409, "chiaki_running", "Close chiaki-ng before applying settings - it writes its settings back on exit.");

            var body = ParseBody(req);
            var settingsObj = GetObject(body, "settings");
            var keymapObj = GetObject(body, "keymap");
            if (settingsObj == null) settingsObj = new Dictionary<string, object>();
            if (keymapObj == null) keymapObj = new Dictionary<string, object>();

            int keyboard = GetInt(settingsObj, "keyboard_enabled", 1);
            int mouseTouch = GetInt(settingsObj, "mouse_touch_enabled", 0);
            int audioVideo = GetInt(settingsObj, "audio_video_disabled", 3);
            /* Older web bundles do not send this; 0 keeps the pointer
               visible, matching the PS5KBM default. */
            int hideCursor = GetInt(settingsObj, "hide_cursor", 0);
            string resolution = GetString(settingsObj, "resolution_local_ps5", "");
            int bitrate = GetInt(settingsObj, "bitrate_local_ps5", 0);
            int fps = GetInt(settingsObj, "fps_local_ps5", 0);
            string windowType = GetString(settingsObj, "window_type", "");

            if (keyboard != 0 && keyboard != 1)
                throw new ApiException(400, "invalid_settings", "keyboard_enabled must be 0 or 1.");
            if (mouseTouch != 0 && mouseTouch != 1)
                throw new ApiException(400, "invalid_settings", "mouse_touch_enabled must be 0 or 1.");
            if (audioVideo < 0 || audioVideo > 3)
                throw new ApiException(400, "invalid_settings", "audio_video_disabled must be between 0 and 3.");
            if (hideCursor != 0 && hideCursor != 1)
                throw new ApiException(400, "invalid_settings", "hide_cursor must be 0 or 1.");

            if (!string.IsNullOrEmpty(resolution))
            {
                string normalized = null;
                foreach (string allowed in new[] { "360p", "540p", "720p", "1080p", "1440p", "2160p" })
                {
                    if (string.Equals(allowed, resolution, StringComparison.OrdinalIgnoreCase))
                    {
                        normalized = allowed;
                        break;
                    }
                }
                if (normalized == null)
                    throw new ApiException(400, "invalid_settings", "Unsupported stream resolution.");
                resolution = normalized;
            }
            if (bitrate != 0 && (bitrate < 500 || bitrate > 100000))
                throw new ApiException(400, "invalid_settings", "Stream bitrate must be between 500 and 100000 kbps.");
            if (fps != 0 && fps != 30 && fps != 60 && fps != 120)
                throw new ApiException(400, "invalid_settings", "Stream frame rate must be 30, 60 or 120 fps.");

            var keymap = new Dictionary<string, string>();
            foreach (string name in KeymapNames)
                keymap[name] = CleanKeySequence(GetString(keymapObj, name, ""));
            /* Always reserve the Test-tab keys, even when an older web bundle
               did not include them in the plan. */
            foreach (var pair in ChiakiTestRegistryNames)
            {
                string testSequence;
                if (ChiakiTestSequences.TryGetValue(pair.Key, out testSequence))
                    keymap[pair.Value] = testSequence;
            }

            lock (registryLock)
            {
                EnsureChiakiBackup();

                using (RegistryKey baseKey = OpenCurrentUser())
                {
                    using (RegistryKey sk = baseKey.CreateSubKey(@"Software\Chiaki\Chiaki\settings"))
                    {
                        if (sk == null)
                            throw new ApiException(500, "registry_failed", "Could not open the chiaki-ng settings registry key.");
                        sk.SetValue("keyboard_enabled", keyboard, RegistryValueKind.DWord);
                        sk.SetValue("mouse_touch_enabled", mouseTouch, RegistryValueKind.DWord);
                        sk.SetValue("audio_video_disabled", audioVideo, RegistryValueKind.DWord);
                        sk.SetValue("hide_cursor", hideCursor, RegistryValueKind.DWord);

                        if (!string.IsNullOrEmpty(resolution))
                        {
                            sk.SetValue("resolution_local_ps5", resolution, RegistryValueKind.String);
                            sk.SetValue("resolution_remote_ps5", resolution, RegistryValueKind.String);
                        }
                        if (bitrate > 0)
                        {
                            sk.SetValue("bitrate_local_ps5", bitrate, RegistryValueKind.DWord);
                            sk.SetValue("bitrate_remote_ps5", bitrate, RegistryValueKind.DWord);
                        }
                        if (fps > 0)
                        {
                            sk.SetValue("fps_local_ps5", fps, RegistryValueKind.DWord);
                            sk.SetValue("fps_remote_ps5", fps, RegistryValueKind.DWord);
                        }
                        if (!string.IsNullOrEmpty(windowType))
                            sk.SetValue("window_type", windowType, RegistryValueKind.String);
                    }

                    using (RegistryKey km = baseKey.CreateSubKey(@"Software\Chiaki\Chiaki\keymap"))
                    {
                        if (km == null)
                            throw new ApiException(500, "registry_failed", "Could not open the chiaki-ng keymap registry key.");
                        foreach (var pair in keymap)
                            km.SetValue(pair.Key, pair.Value, RegistryValueKind.String);
                    }
                }
            }

            settings.ChiakiApplied = true;
            SaveSettings();

            var applied = new Dictionary<string, object>();
            applied["keyboard_enabled"] = keyboard;
            applied["mouse_touch_enabled"] = mouseTouch;
            applied["audio_video_disabled"] = audioVideo;
            applied["hide_cursor"] = hideCursor;
            if (!string.IsNullOrEmpty(resolution)) applied["resolution"] = resolution;
            if (bitrate > 0) applied["bitrate"] = bitrate;
            if (fps > 0) applied["fps"] = fps;

            var result = new Dictionary<string, object>();
            result["ok"] = true;
            result["backupAvailable"] = File.Exists(backupPath);
            result["applied"] = applied;
            return result;
        }

        private Dictionary<string, object> RestoreChiaki(Request req)
        {
            if (IsChiakiRunning())
                throw new ApiException(409, "chiaki_running", "Close chiaki-ng before restoring settings.");

            if (!File.Exists(backupPath))
                throw new ApiException(404, "no_backup", "No chiaki-ng backup is available.");

            ChiakiBackup backup;
            try
            {
                backup = JsonDeserialize<ChiakiBackup>(File.ReadAllText(backupPath, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                throw new ApiException(500, "backup_invalid", "The chiaki-ng backup could not be read: " + ex.Message);
            }

            if (backup == null || backup.Settings == null || backup.Keymap == null)
                throw new ApiException(500, "backup_invalid", "The chiaki-ng backup is incomplete.");

            lock (registryLock)
            {
                using (RegistryKey baseKey = OpenCurrentUser())
                {
                    RestoreKey(baseKey, @"Software\Chiaki\Chiaki\settings", backup.Settings);
                    RestoreKey(baseKey, @"Software\Chiaki\Chiaki\keymap", backup.Keymap);
                }
            }

            try { File.Delete(backupPath); }
            catch { }

            settings.ChiakiApplied = false;
            SaveSettings();

            var result = Ok();
            result["restored"] = true;
            return result;
        }

        private void EnsureChiakiBackup()
        {
            if (File.Exists(backupPath)) return;

            var backup = new ChiakiBackup();
            backup.CreatedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            using (RegistryKey baseKey = OpenCurrentUser())
            {
                backup.Settings = BackupKey(baseKey, @"Software\Chiaki\Chiaki\settings");
                backup.Keymap = BackupKey(baseKey, @"Software\Chiaki\Chiaki\keymap");
            }

            WriteJsonAtomic(backupPath, JsonSerialize(backup));
        }

        private static RegKeyBackup BackupKey(RegistryKey baseKey, string path)
        {
            var result = new RegKeyBackup();
            using (RegistryKey key = baseKey.OpenSubKey(path, false))
            {
                if (key == null)
                {
                    result.Existed = false;
                    return result;
                }

                result.Existed = true;
                foreach (string name in key.GetValueNames())
                {
                    result.Names.Add(name);
                    try
                    {
                        RegistryValueKind kind = key.GetValueKind(name);
                        object value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        string encoded;
                        if (!TryEncodeValue(value, kind, out encoded)) continue;
                        var item = new RegValueBackup();
                        item.Kind = (int)kind;
                        item.Value = encoded;
                        result.Values[name] = item;
                    }
                    catch { }
                }
            }
            return result;
        }

        private static bool TryEncodeValue(object value, RegistryValueKind kind, out string encoded)
        {
            encoded = null;
            if (value == null) return false;

            switch (kind)
            {
                case RegistryValueKind.String:
                case RegistryValueKind.ExpandString:
                    encoded = value as string;
                    return encoded != null;
                case RegistryValueKind.DWord:
                    try
                    {
                        encoded = Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                        return true;
                    }
                    catch { return false; }
                case RegistryValueKind.QWord:
                    try
                    {
                        encoded = Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                        return true;
                    }
                    catch { return false; }
                case RegistryValueKind.Binary:
                    var bytes = value as byte[];
                    if (bytes == null) return false;
                    encoded = Convert.ToBase64String(bytes);
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryDecodeValue(RegValueBackup item, out object value)
        {
            value = null;
            if (item == null || item.Value == null) return false;

            RegistryValueKind kind = (RegistryValueKind)item.Kind;
            try
            {
                switch (kind)
                {
                    case RegistryValueKind.String:
                    case RegistryValueKind.ExpandString:
                        value = item.Value;
                        return true;
                    case RegistryValueKind.DWord:
                        value = int.Parse(item.Value, CultureInfo.InvariantCulture);
                        return true;
                    case RegistryValueKind.QWord:
                        value = long.Parse(item.Value, CultureInfo.InvariantCulture);
                        return true;
                    case RegistryValueKind.Binary:
                        value = Convert.FromBase64String(item.Value);
                        return true;
                }
            }
            catch { }
            return false;
        }

        private static void RestoreKey(RegistryKey baseKey, string path, RegKeyBackup backup)
        {
            if (backup == null) return;

            if (!backup.Existed)
            {
                try { baseKey.DeleteSubKeyTree(path, false); }
                catch { }
                return;
            }

            using (RegistryKey key = baseKey.CreateSubKey(path))
            {
                if (key == null) return;

                var before = new HashSet<string>(
                    backup.Names ?? new List<string>(),
                    StringComparer.OrdinalIgnoreCase);

                foreach (string name in key.GetValueNames())
                {
                    if (!before.Contains(name))
                    {
                        try { key.DeleteValue(name, false); }
                        catch { }
                    }
                }

                if (backup.Values != null)
                {
                    foreach (var pair in backup.Values)
                    {
                        object value;
                        if (!TryDecodeValue(pair.Value, out value)) continue;
                        try { key.SetValue(pair.Key, value, (RegistryValueKind)pair.Value.Kind); }
                        catch { }
                    }
                }
            }
        }

        private static RegistryKey OpenCurrentUser()
        {
            if (Environment.Is64BitOperatingSystem)
                return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
            return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
        }

        private static string CleanKeySequence(string value)
        {
            if (value == null) return "";
            value = value.Trim();
            if (value.Length > 64)
                throw new ApiException(400, "invalid_keymap", "A chiaki keymap value is too long.");
            foreach (char c in value)
            {
                if (char.IsControl(c))
                    throw new ApiException(400, "invalid_keymap", "A chiaki keymap value contains control characters.");
            }
            return value;
        }

        public static bool IsChiakiRunning()
        {
            return ProcessExists("chiaki") || ProcessExists("chiaki-ng");
        }

        private static readonly object streamConnectedLock = new object();
        private static DateTime streamConnectedCheckedAt = DateTime.MinValue;
        private static bool streamConnectedCached;

        /* A chiaki process can stay open long after the PS5 connection dies.
           The control channel logs a heartbeat every five seconds while the
           console is actually talking to chiaki, so a recent heartbeat in the
           active session log is proof that test input can reach the PS5. */
        private const int StreamHeartbeatTimeoutSeconds = 12;

        public static bool IsChiakiStreamConnected()
        {
            if (!IsChiakiRunning()) return false;

            lock (streamConnectedLock)
            {
                DateTime now = DateTime.UtcNow;
                if ((now - streamConnectedCheckedAt).TotalSeconds < 1)
                    return streamConnectedCached;

                streamConnectedCheckedAt = now;
                streamConnectedCached = DetectChiakiStreamConnection();
                return streamConnectedCached;
            }
        }

        private static bool DetectChiakiStreamConnection()
        {
            string logPath = FindLatestChiakiSessionLog();
            if (logPath == null) return false;

            try
            {
                const int tailBytes = 128 * 1024;
                using (var file = new FileStream(logPath, FileMode.Open, FileAccess.Read,
                           FileShare.ReadWrite | FileShare.Delete))
                {
                    long start = Math.Max(0, file.Length - tailBytes);
                    file.Seek(start, SeekOrigin.Begin);
                    using (var reader = new StreamReader(file, Encoding.UTF8))
                    {
                        DateTime lastSeen = DateTime.MinValue;
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            if (line.IndexOf("Ctrl received Heartbeat, sending reply",
                                    StringComparison.Ordinal) < 0 &&
                                line.IndexOf("StreamConnection successfully received streaminfo",
                                    StringComparison.Ordinal) < 0)
                                continue;

                            DateTime stamp;
                            if (TryParseChiakiLogTime(line, out stamp) && stamp > lastSeen)
                                lastSeen = stamp;
                        }

                        return lastSeen != DateTime.MinValue &&
                               (DateTime.Now - lastSeen).TotalSeconds <= StreamHeartbeatTimeoutSeconds;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool TryParseChiakiLogTime(string line, out DateTime stamp)
        {
            stamp = DateTime.MinValue;
            if (line == null || line.Length < 21 || line[0] != '[') return false;
            return DateTime.TryParseExact(
                line.Substring(1, 19), "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out stamp);
        }

        private static string FindLatestChiakiSessionLog()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (appData.Length == 0) return null;

            string[] dirs =
            {
                Path.Combine(appData, "Chiaki", "Chiaki", "log"),
                Path.Combine(appData, "Chiaki", "chiaki-ng", "log"),
                Path.Combine(appData, "chiaki-ng", "chiaki-ng", "log"),
                Path.Combine(appData, "chiaki-ng", "log")
            };

            string newest = null;
            DateTime newestTime = DateTime.MinValue;
            foreach (string dir in dirs)
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (string file in Directory.GetFiles(dir, "chiaki_session_*.log"))
                    {
                        DateTime written = File.GetLastWriteTime(file);
                        if (written > newestTime)
                        {
                            newestTime = written;
                            newest = file;
                        }
                    }
                }
                catch { }
            }

            return newest;
        }

        public static Process FindChiakiProcess()
        {
            var candidates = new List<Process>();
            foreach (string name in new[] { "chiaki", "chiaki-ng" })
            {
                try { candidates.AddRange(Process.GetProcessesByName(name)); }
                catch { }
            }

            Process chosen = null;
            foreach (Process process in candidates)
            {
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        chosen = process;
                        break;
                    }
                }
                catch { }
            }

            if (chosen == null && candidates.Count > 0)
                chosen = candidates[0];

            foreach (Process process in candidates)
            {
                if (ReferenceEquals(process, chosen)) continue;
                try { process.Dispose(); }
                catch { }
            }

            return chosen;
        }

        public static string FindWebView2RuntimeFolder()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] roots =
            {
                Path.Combine(baseDir, "runtime", "WebView2"),
                Path.Combine(baseDir, "runtime"),
                Path.Combine(baseDir, "WebView2")
            };

            foreach (string root in roots)
            {
                try
                {
                    if (File.Exists(Path.Combine(root, "msedgewebview2.exe")))
                        return root;
                    if (!Directory.Exists(root)) continue;

                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        if (File.Exists(Path.Combine(dir, "msedgewebview2.exe")))
                            return dir;
                    }
                }
                catch { }
            }

            return null;
        }

        /* ---------- chiaki embedding ---------- */

        private void PrepareChiakiForEmbedding()
        {
            lock (registryLock)
            {
                try
                {
                    using (RegistryKey baseKey = OpenCurrentUser())
                    using (RegistryKey key = baseKey.CreateSubKey(@"Software\Chiaki\Chiaki\settings"))
                    {
                        if (key == null) return;

                        if (!File.Exists(embedBackupPath))
                        {
                            var backup = new EmbedBackup();
                            backup.Existed = true;
                            foreach (string name in EmbedValueNames)
                            {
                                object raw = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                                if (raw == null) continue;

                                RegistryValueKind kind = key.GetValueKind(name);
                                string encoded;
                                if (!TryEncodeValue(raw, kind, out encoded)) continue;

                                var item = new RegValueBackup();
                                item.Kind = (int)kind;
                                item.Value = encoded;
                                backup.Values[name] = item;
                            }
                            WriteJsonAtomic(embedBackupPath, JsonSerialize(backup));
                        }

                        key.SetValue("window_type", "Adjust Manually", RegistryValueKind.String);
                    }
                }
                catch (Exception ex)
                {
                    Log("Chiaki embed prepare: " + ex.Message);
                }
            }
        }

        public void RestoreChiakiAfterEmbedding()
        {
            lock (registryLock)
            {
                try
                {
                    if (!File.Exists(embedBackupPath)) return;

                    EmbedBackup backup = null;
                    try { backup = JsonDeserialize<EmbedBackup>(File.ReadAllText(embedBackupPath, Encoding.UTF8)); }
                    catch { }

                    if (backup != null && backup.Existed)
                    {
                        using (RegistryKey baseKey = OpenCurrentUser())
                        using (RegistryKey key = baseKey.CreateSubKey(@"Software\Chiaki\Chiaki\settings"))
                        {
                            if (key != null)
                            {
                                foreach (string name in EmbedValueNames)
                                {
                                    RegValueBackup item = null;
                                    if (backup.Values != null) backup.Values.TryGetValue(name, out item);

                                    if (item != null)
                                    {
                                        object value;
                                        if (TryDecodeValue(item, out value))
                                            key.SetValue(name, value, (RegistryValueKind)item.Kind);
                                    }
                                    else
                                    {
                                        try { key.DeleteValue(name, false); }
                                        catch { }
                                    }
                                }
                            }
                        }
                    }

                    try { File.Delete(embedBackupPath); }
                    catch { }
                }
                catch (Exception ex)
                {
                    Log("Chiaki embed restore: " + ex.Message);
                }
                finally
                {
                    launchedChiakiByApp = false;
                    launchedMyInputPid = 0;
                }
            }
        }

        public void CloseLaunchedProcesses()
        {
            if (!launchedChiakiByApp) return;
            int myinputPid = launchedMyInputPid;

            Process chiaki = FindChiakiProcess();
            if (chiaki != null)
            {
                try
                {
                    if (!chiaki.HasExited)
                    {
                        // This process belongs to the app, and its window is
                        // already hidden. Asking it to close would open the
                        // modal "Disconnect Session" dialog (or sleep the
                        // console), so terminate it without a visible dialog.
                        chiaki.Kill();
                        try { chiaki.WaitForExit(1000); }
                        catch { }
                    }
                }
                catch { }
                finally
                {
                    try { chiaki.Dispose(); }
                    catch { }
                }
            }

            if (myinputPid > 0)
            {
                try
                {
                    using (Process myinput = Process.GetProcessById(myinputPid))
                    {
                        if (!myinput.HasExited)
                            myinput.Kill();
                    }
                }
                catch { }
            }

            launchedChiakiByApp = false;
            launchedMyInputPid = 0;
        }

        private static bool IsMyInputRunning()
        {
            // myinput_inject exits as soon as the hook is inside the game, so
            // a running injector is only useful during startup. The reliable
            // signal is myinput_hook.dll loaded in the chiaki process.
            if (ProcessExists("myinput_inject"))
                return true;
            if (!IsChiakiRunning())
            {
                injectedHookByApp = false;
                return false;
            }

            bool? loaded = ProcessHasModule("chiaki", "myinput_hook");
            if (!loaded.HasValue) loaded = ProcessHasModule("chiaki-ng", "myinput_hook");
            if (loaded.HasValue) return loaded.Value;

            // Module inspection can be blocked (elevated game); trust the
            // launch we performed ourselves in that case.
            return injectedHookByApp;
        }

        private static bool? ProcessHasModule(string processName, string moduleName)
        {
            Process[] processes;
            try { processes = Process.GetProcessesByName(processName); }
            catch { return null; }
            if (processes.Length == 0) return null;

            bool inspected = false;
            try
            {
                foreach (Process process in processes)
                {
                    try
                    {
                        foreach (ProcessModule module in process.Modules)
                        {
                            inspected = true;
                            string name = module.ModuleName ?? "";
                            if (name.IndexOf(moduleName, StringComparison.OrdinalIgnoreCase) >= 0)
                                return true;
                        }
                    }
                    catch { }
                }
            }
            finally
            {
                foreach (Process process in processes)
                {
                    try { process.Dispose(); }
                    catch { }
                }
            }
            return inspected ? false : (bool?)null;
        }

        private static bool ProcessExists(string name)
        {
            try
            {
                Process[] processes = Process.GetProcessesByName(name);
                bool found = processes.Length > 0;
                foreach (Process process in processes)
                {
                    try { process.Dispose(); }
                    catch { }
                }
                return found;
            }
            catch
            {
                return false;
            }
        }

        /* ---------- native actions ---------- */

        private Dictionary<string, object> Browse(Request req)
        {
            var body = ParseBody(req);
            string kind = GetString(body, "kind", "file");
            string target = GetString(body, "target", "");
            string initial = CleanPath(GetString(body, "initial", ""));

            string path;
            if (string.Equals(kind, "folder", StringComparison.OrdinalIgnoreCase))
            {
                path = RunFolderDialog("Choose the MyInput Configs folder", initial);
            }
            else
            {
                if (target != "myinput" && target != "chiaki")
                    throw new ApiException(400, "invalid_target", "Unknown browse target.");

                string filter = target == "myinput"
                    ? "myinput_inject.exe|myinput_inject.exe|Executables (*.exe)|*.exe|All files (*.*)|*.*"
                    : "chiaki.exe|chiaki.exe|Executables (*.exe)|*.exe|All files (*.*)|*.*";
                string title = target == "myinput" ? "Choose myinput_inject.exe" : "Choose chiaki.exe";
                path = RunOpenDialog(title, filter, initial);
            }

            if (path == null) return Canceled();

            var result = Ok();
            result["path"] = path;
            result["canceled"] = false;
            return result;
        }

        private Dictionary<string, object> SaveConfig(Request req)
        {
            var body = ParseBody(req);
            string folder = CleanPath(GetString(body, "folder", ""));
            string name = SanitizeConfigName(GetString(body, "name", ""));
            string content = GetString(body, "content", null);

            if (content == null)
                throw new ApiException(400, "invalid_content", "Missing config content.");
            if (content.Length > 2 * 1024 * 1024)
                throw new ApiException(413, "too_large", "The config is too large.");
            if (folder.Length == 0)
                throw new ApiException(400, "invalid_folder", "The bundled MyInput Configs folder was not found. Re-extract the complete PS5KBM folder.");

            string fullFolder;
            try { fullFolder = Path.GetFullPath(folder); }
            catch { throw new ApiException(400, "invalid_folder", "The Configs folder path is not valid."); }

            if (File.Exists(fullFolder))
                throw new ApiException(400, "invalid_folder", "The Configs path points to a file.");

            try { Directory.CreateDirectory(fullFolder); }
            catch (Exception ex)
            {
                throw new ApiException(500, "save_failed", "Could not create the Configs folder: " + ex.Message);
            }

            string target = Path.Combine(fullFolder, name + ".ini");
            string temp = target + ".tmp-" + Guid.NewGuid().ToString("N");
            bool existed = File.Exists(target);

            try
            {
                File.WriteAllText(temp, content, new UTF8Encoding(false));
                if (existed)
                {
                    string backup = target + ".bak";
                    try
                    {
                        File.Replace(temp, target, backup, true);
                    }
                    catch
                    {
                        File.Copy(target, backup, true);
                        File.Copy(temp, target, true);
                        File.Delete(temp);
                    }
                }
                else
                {
                    File.Move(temp, target);
                }
            }
            catch (Exception ex)
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch { }
                throw new ApiException(500, "save_failed", "Could not save the config: " + ex.Message);
            }

            var result = Ok();
            result["path"] = target;
            result["backup"] = existed;
            return result;
        }

        private Dictionary<string, object> InstallPlugin(Request req)
        {
            var body = ParseBody(req);
            string myinput = CleanPath(GetString(body, "myinput", ""));
            string configFolder = CleanPath(GetString(body, "configFolder", ""));
            return InstallMouseaimPluginCore(myinput, configFolder);
        }

        private void EnsureMouseaimPlugin(string myinput, string configFolder)
        {
            InstallMouseaimPluginCore(myinput, configFolder);
        }

        private Dictionary<string, object> InstallMouseaimPluginCore(string myinput, string configFolder)
        {
            string root = FindMyInputRoot(myinput, configFolder);
            if (root == null)
                throw new ApiException(400, "myinput_missing", "The bundled MyInput folder was not found. Re-extract the complete PS5KBM folder.");

            byte[] x64 = PluginResource("mouseaim_x64.dll");
            byte[] x86 = PluginResource("mouseaim_x86.dll");
            byte[] def = PluginResource("mouseaim.def");

            string pluginDir = Path.Combine(root, "plugins", "mouseaim");
            string x64Path = Path.Combine(pluginDir, "x64", "mouseaim_hook.dll");
            string x86Path = Path.Combine(pluginDir, "Win32", "mouseaim_hook.dll");
            string defPath = Path.Combine(pluginDir, "mouseaim.def");

            bool current = FileEqualsBytes(x64Path, x64) &&
                           FileEqualsBytes(x86Path, x86) &&
                           FileEqualsBytes(defPath, def);

            if (!current)
            {
                if (IsMyInputRunning() || IsChiakiRunning())
                    throw new ApiException(409, "myinput_running", "Close MyInput and chiaki-ng before updating the mouseaim plugin.");

                try
                {
                    Directory.CreateDirectory(Path.Combine(pluginDir, "x64"));
                    Directory.CreateDirectory(Path.Combine(pluginDir, "Win32"));
                    File.WriteAllBytes(x64Path, x64);
                    File.WriteAllBytes(x86Path, x86);
                    File.WriteAllBytes(defPath, def);
                }
                catch (Exception ex)
                {
                    throw new ApiException(500, "plugin_install_failed", "Could not install the mouseaim plugin: " + ex.Message);
                }

                InvalidateDetect();
            }

            var result = Ok();
            result["pluginDir"] = pluginDir;
            result["updated"] = !current;
            result["x64"] = x64Path;
            result["x86"] = x86Path;
            result["definition"] = defPath;
            return result;
        }

        private Dictionary<string, object> ExportProfile(Request req)
        {
            var body = ParseBody(req);
            string content = GetString(body, "content", null);
            if (content == null)
                throw new ApiException(400, "invalid_content", "Missing profile content.");
            if (content.Length > 2 * 1024 * 1024)
                throw new ApiException(413, "too_large", "The profile is too large.");

            string suggested = SafeFileName(GetString(body, "suggestedName", ""), "dualsense-profile.json");
            string path = RunSaveDialog(
                "Export DualSense profile",
                "JSON profile (*.json)|*.json|All files (*.*)|*.*",
                suggested);
            if (path == null) return Canceled();

            try { File.WriteAllText(path, content, new UTF8Encoding(false)); }
            catch (Exception ex)
            {
                throw new ApiException(500, "export_failed", "Could not write the profile: " + ex.Message);
            }

            var result = Ok();
            result["path"] = path;
            result["canceled"] = false;
            return result;
        }

        private Dictionary<string, object> ImportProfile(Request req)
        {
            string path = RunOpenDialog(
                "Import DualSense profile",
                "JSON profile (*.json)|*.json|All files (*.*)|*.*",
                null);
            if (path == null) return Canceled();

            try
            {
                var info = new FileInfo(path);
                if (info.Length > 2 * 1024 * 1024)
                    throw new ApiException(413, "too_large", "That profile is too large.");

                string content = File.ReadAllText(path, Encoding.UTF8);
                var result = Ok();
                result["content"] = content;
                result["path"] = path;
                result["canceled"] = false;
                return result;
            }
            catch (ApiException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ApiException(500, "import_failed", "Could not read the profile: " + ex.Message);
            }
        }

        public Dictionary<string, object> LaunchFromSettings()
        {
            EnsureDetectedPaths();

            string myinput = "";
            string chiaki = "";
            string profileName = settings.LastProfile;

            if (settings.Paths != null)
            {
                settings.Paths.TryGetValue("myinput", out myinput);
                settings.Paths.TryGetValue("chiaki", out chiaki);
            }

            myinput = CleanPath(myinput ?? "");
            chiaki = CleanPath(chiaki ?? "");

            if (myinput.Length == 0 || !File.Exists(myinput))
                throw new ApiException(400, "myinput_missing", "The bundled MyInput folder was not found. Re-extract the complete PS5KBM folder.");
            if (chiaki.Length == 0 || !File.Exists(chiaki))
                throw new ApiException(400, "chiaki_missing", "The bundled chiaki-ng folder was not found. Re-extract the complete PS5KBM folder.");

            return LaunchCore(myinput, chiaki, profileName);
        }

        /* Resolve the portable bundle paths once before a native launch. The browser UI already syncs detected paths, but the native
           launch button must work on a fresh install with no saved paths. */
        private void EnsureDetectedPaths()
        {
            if (settings.Paths == null) settings.Paths = new Dictionary<string, string>();

            Dictionary<string, object> detected = DetectAll(settings.Paths, true);
            bool changed = false;

            foreach (string key in PathKeys)
            {
                object raw;
                if (!detected.TryGetValue(key, out raw)) continue;

                var status = raw as Dictionary<string, object>;
                if (status == null) continue;

                object existsValue;
                if (!status.TryGetValue("exists", out existsValue) || !ToBool(existsValue, false))
                    continue;

                object pathValue;
                if (!status.TryGetValue("path", out pathValue)) continue;

                string path = CleanPath(Convert.ToString(pathValue, CultureInfo.InvariantCulture) ?? "");
                if (path.Length == 0) continue;

                string current;
                settings.Paths.TryGetValue(key, out current);
                if (!string.Equals(CleanPath(current ?? ""), path, StringComparison.OrdinalIgnoreCase))
                {
                    settings.Paths[key] = path;
                    changed = true;
                }
            }

            if (changed)
            {
                InvalidateDetect();
                SaveSettings();
            }
        }

        private Dictionary<string, object> LaunchGame(Request req)
        {
            var body = ParseBody(req);
            string myinput = CleanPath(GetString(body, "myinput", ""));
            string chiaki = CleanPath(GetString(body, "chiaki", ""));
            string profileName = SanitizeConfigName(GetString(body, "profileName", settings.LastProfile));

            return LaunchCore(myinput, chiaki, profileName);
        }

        private Dictionary<string, object> LaunchCore(string myinput, string chiaki, string profileName)
        {
            profileName = SanitizeConfigName(profileName);

            if (myinput.Length == 0 || !File.Exists(myinput))
                throw new ApiException(400, "myinput_missing", "The bundled MyInput folder was not found. Re-extract the complete PS5KBM folder.");
            if (chiaki.Length == 0 || !File.Exists(chiaki))
                throw new ApiException(400, "chiaki_missing", "The bundled chiaki-ng folder was not found. Re-extract the complete PS5KBM folder.");
            if (IsChiakiRunning())
                throw new ApiException(409, "chiaki_running", "Close chiaki-ng before launching.");
            if (IsMyInputRunning())
                throw new ApiException(409, "myinput_running", "MyInput is already running. Close it before launching.");

            string myDir = Path.GetDirectoryName(myinput);
            string configPath = FindConfigFile(myDir, profileName);
            if (configPath == null)
                throw new ApiException(400, "config_missing", "The MyInput profile was not found. Open Setup and press Apply & launch once to regenerate it.");

            EnsureMouseaimPlugin(myinput, null);
            PrepareChiakiForEmbedding();

            var psi = new ProcessStartInfo();
            psi.FileName = myinput;
            psi.WorkingDirectory = myDir;
            psi.Arguments = "-c \"" + profileName + "\" \"" + chiaki + "\"";
            psi.UseShellExecute = true;

            // ShellExecute with SW_HIDE is required: MyInput copies its
            // STARTUPINFO into chiaki's CreateProcess, so chiaki starts hidden
            // without a flash. The attach timer reparents it afterwards.
            psi.WindowStyle = ProcessWindowStyle.Hidden;

            Process process;
            try
            {
                process = Process.Start(psi);
            }
            catch (Exception ex)
            {
                RestoreChiakiAfterEmbedding();
                throw new ApiException(500, "launch_failed", "Could not start MyInput: " + ex.Message);
            }

            int pid = 0;
            try { if (process != null) pid = process.Id; }
            catch { }

            launchedChiakiByApp = true;
            launchedMyInputPid = pid;
            injectedHookByApp = true;

            // Do not block the UI. The attach timer finds the hidden window as
            // soon as it exists; a background check still records an injector
            // that dies immediately.
            if (process != null)
            {
                int checkPid = pid;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        Thread.Sleep(700);
                        if (process.HasExited && process.ExitCode != 0)
                        {
                            Log("MyInput exited immediately (code " +
                                process.ExitCode.ToString(CultureInfo.InvariantCulture) + ").");
                            if (!IsChiakiRunning()) RestoreChiakiAfterEmbedding();
                        }
                    }
                    catch { }
                });
            }

            settings.LastProfile = profileName;
            SaveSettings();

            var result = Ok();
            result["pid"] = pid;
            result["configPath"] = configPath;
            return result;
        }

        /* One drag at a time: the 3D stick sends phase=down to press a key and
           phase=up to release it. The stream stays focused between the two so
           MyInput keeps the direction held for the whole gesture. */
        private sealed class TestHold
        {
            public bool Chiaki;
            public int Pid;
            public int Vk;
            public int FreezeVk;
            public POINT Cursor;
            public bool HasCursor;
        }

        private static TestHold _testHold;
        private static readonly object _testHoldLock = new object();

        private void ReleaseTestHold()
        {
            TestHold hold;
            lock (_testHoldLock)
            {
                hold = _testHold;
                _testHold = null;
            }
            if (hold == null) return;
            /* Chiaki-direct holds never focus the stream or capture the cursor,
               so release is just a posted key-up and leaves the pointer alone. */
            if (hold.Chiaki)
            {
                if (hold.Vk > 0) SendChiakiKeyboardUp(hold.Pid, hold.Vk);
                return;
            }
            if (hold.Vk > 0) SendKeyboardInput(hold.Vk, true);
            Thread.Sleep(60);
            /* Restore the pointer before focus returns to WebView2, otherwise
               the 3D view sees MyInput's cursor recenter as a mouse jump. */
            if (hold.HasCursor) SetCursorPos(hold.Cursor.x, hold.Cursor.y);
            RaiseStreamFocusReleaseRequested();
            if (hold.FreezeVk > 0) SendKeyboardInput(hold.FreezeVk, true);
            if (hold.HasCursor) SetCursorPos(hold.Cursor.x, hold.Cursor.y);
        }

        /* Only Test hotkeys (which still travel through MyInput) need a
           mapping-state snapshot. Controller-button sends use chiaki-ng and
           never enable mappings. */
        private void PrepareTestMappings(
            bool awaitMappings,
            out bool beforeKnown, out bool beforeEnabled, out int beforeRevision)
        {
            beforeKnown = false;
            beforeEnabled = false;
            beforeRevision = 0;
            if (!awaitMappings) return;

            var before = ReadMappingsState();
            beforeKnown = MappingStateBool(before, "known");
            beforeEnabled = MappingStateBool(before, "enabled");
            beforeRevision = GetInt(before, "revision", 0);
        }

        private Dictionary<string, object> SendTestInput(Request req)
        {
            var body = ParseBody(req);
            string phase = GetString(body, "phase", "press").Trim().ToLowerInvariant();
            if (phase == "up")
            {
                ReleaseTestHold();
                return Ok();
            }
            bool holdDown = phase == "down";

            string input = GetString(body, "input", "").Trim();
            int vk = GetInt(body, "vk", 0);
            int freezeVk = GetInt(body, "freezeVk", 0);
            if (freezeVk < 0 || freezeVk > 0xFF) freezeVk = 0;

            bool awaitMappings = false;
            object awaitValue;
            if (body.TryGetValue("awaitMappings", out awaitValue))
                awaitMappings = ToBool(awaitValue, false);

            bool chiakiKey = false;
            object chiakiKeyValue;
            if (body.TryGetValue("chiakiKey", out chiakiKeyValue))
                chiakiKey = ToBool(chiakiKeyValue, false);
            string controlId = GetString(body, "controlId", "").Trim().ToLowerInvariant();
            /* Older stick-drag clients sent stickDir instead of controlId. */
            if (string.IsNullOrEmpty(controlId))
                controlId = GetString(body, "stickDir", "").Trim().ToLowerInvariant();

            if (input.Length == 0 || vk <= 0 || vk > 0xFF)
                throw new ApiException(400, "invalid_input", "That control has no input that can be sent to the PS5.");
            if (!IsChiakiRunning())
                throw new ApiException(409, "chiaki_not_running", "Start chiaki from the Setup tab before sending input.");
            if (!IsChiakiStreamConnected())
                throw new ApiException(409, "chiaki_not_connected", "Connect to your PS5 in the stream view before sending input.");
            /* PS and Touchpad are translated by chiaki-ng's own keymap, so
               they arrive even when MyInput is paused behind the mapper. */
            if (!chiakiKey && !IsMyInputRunning())
                throw new ApiException(409, "myinput_not_running", "MyInput is not running. Launch chiaki from the Setup tab first.");

            Process chiaki = FindChiakiProcess();
            if (chiaki == null)
                throw new ApiException(409, "chiaki_not_running", "Start the PS5 stream before sending input.");

            int pid;
            try { pid = chiaki.Id; }
            finally { chiaki.Dispose(); }

            int chiakiVk = chiakiKey ? ResolveChiakiTestVk(vk, controlId) : vk;

            if (holdDown)
            {
                TestHold active;
                lock (_testHoldLock) active = _testHold;
                /* A stale hold from the other path must not be left hanging. */
                if (active != null && active.Chiaki != chiakiKey)
                {
                    ReleaseTestHold();
                    active = null;
                }
                if (active != null)
                {
                    /* Direction changed mid-drag. Chiaki holds never change
                       focus, so swapping is just a key-up / key-down pair. */
                    if (active.Vk != chiakiVk)
                    {
                        if (active.Chiaki)
                        {
                            SendChiakiKeyboardUp(active.Pid, active.Vk);
                            SendChiakiKeyboardDown(active.Pid, chiakiVk);
                        }
                        else
                        {
                            SendKeyboardInput(active.Vk, true);
                            Thread.Sleep(35);
                            if (IsMouseToken(input)) SendMouseToken(input);
                            else SendKeyboardInput(chiakiVk, false);
                        }
                        lock (_testHoldLock) active.Vk = chiakiVk;
                    }
                    var switched = Ok();
                    switched["input"] = input;
                    switched["held"] = true;
                    return switched;
                }
            }

            if (chiakiKey)
            {
                if (holdDown)
                {
                    SendChiakiKeyboardDown(pid, chiakiVk);
                    lock (_testHoldLock)
                    {
                        _testHold = new TestHold
                        {
                            Chiaki = true,
                            Pid = pid,
                            Vk = chiakiVk,
                        };
                    }
                    var holdResult = Ok();
                    holdResult["input"] = input;
                    holdResult["path"] = "chiaki";
                    holdResult["held"] = true;
                    return holdResult;
                }

                SendChiakiKeyboardToken(pid, chiakiVk);

                var keyResult = Ok();
                keyResult["input"] = input;
                keyResult["path"] = "chiaki";
                return keyResult;
            }

            POINT cursorBefore;
            bool hasCursorBefore = GetCursorPos(out cursorBefore);
            bool mappingsKnown = false;
            bool mappingsEnabled = false;
            int mappingsRevision = 0;
            bool holdCommitted = false;

            // While the stream has focus and the mapping set is enabled,
            // MyInput's hidden-cursor capture recenters the pointer on the
            // stream window. That teleport looks like a large mouse swipe, so
            // hold the profile's camera-freeze key across the whole send: the
            // mouseaim plugin discards pointer deltas while it is held.
            if (freezeVk > 0) SendKeyboardInput(freezeVk, false);

            try
            {
                // The Test tab covers the stream, so MyInput is inactive while
                // the user is looking at the controller. Reveal the stream
                // behind the mapper, focus it for the send, then restore the
                // previous view.
                RaiseStreamFocusRequested();
                try
                {
                    if (!WaitForForeground(pid, 800))
                        throw new ApiException(409, "stream_focus",
                            "The PS5 stream could not take focus. Click the game once, then try again.");

                    // Give MyInput a moment to receive the foreground change and
                    // enable its hooks before the synthetic input arrives.
                    Thread.Sleep(90);

                    bool beforeKnown, beforeEnabled;
                    int beforeRevision;
                    PrepareTestMappings(awaitMappings,
                        out beforeKnown, out beforeEnabled, out beforeRevision);

                    if (IsMouseToken(input)) SendMouseToken(input);
                    else if (holdDown) SendKeyboardInput(vk, false);
                    else SendKeyboardToken(vk);

                    if (awaitMappings)
                    {
                        /* The probe keeps reporting the last successful state
                           for a short while after mappings stop answering. A
                           disable sent from the Test tab therefore needs the
                           stream held for a moment longer, or the UI falls
                           back to the pre-toggle state. */
                        mappingsKnown = WaitForMappingsChange(
                            beforeRevision, beforeKnown, beforeEnabled, 800,
                            out mappingsEnabled);
                        mappingsRevision = GetInt(ReadMappingsState(), "revision", beforeRevision);
                    }
                    else
                    {
                        // Let MyInput translate the input before the stream goes
                        // back behind the mapper.
                        Thread.Sleep(140);
                    }

                    if (holdDown)
                    {
                        lock (_testHoldLock)
                        {
                            _testHold = new TestHold
                            {
                                Vk = vk,
                                FreezeVk = freezeVk,
                                Cursor = cursorBefore,
                                HasCursor = hasCursorBefore,
                            };
                        }
                        holdCommitted = true;
                    }
                }
                finally
                {
                    /* Put the pointer back before the WebView2 window takes
                       focus again. MyInput recenters the cursor to the stream
                       window while it has focus; if we wait for the final
                       restore below, the 3D view sees the pointer jump to the
                       middle of the model as soon as focus returns. A held
                       stick keeps both until phase=up. */
                    if (!holdCommitted)
                    {
                        if (hasCursorBefore) SetCursorPos(cursorBefore.x, cursorBefore.y);
                        RaiseStreamFocusReleaseRequested();
                    }
                }

                // Keep the freeze held for a few more aim ticks so the plugin
                // drops any pointer delta left over from the recentering.
                if (freezeVk > 0 && !holdCommitted) Thread.Sleep(120);
            }
            finally
            {
                if (freezeVk > 0 && !holdCommitted) SendKeyboardInput(freezeVk, true);
            }

            // MyInput restores the pointer when its capture ends; make sure
            // the pointer ends where the user left it even if the capture
            // teardown never ran.
            if (hasCursorBefore && !holdCommitted) SetCursorPos(cursorBefore.x, cursorBefore.y);

            var result = Ok();
            result["input"] = input;
            if (holdDown) result["held"] = true;
            if (awaitMappings)
            {
                result["mappingsKnown"] = mappingsKnown;
                result["mappingsEnabled"] = mappingsEnabled;
                result["mappingsRevision"] = mappingsRevision;
            }
            return result;
        }

        private static bool MappingStateBool(Dictionary<string, object> state, string key)
        {
            object value;
            return state != null &&
                   state.TryGetValue(key, out value) &&
                   ToBool(value, false);
        }

        private bool WaitForMappingsKnown(int timeoutMs, out bool enabled)
        {
            enabled = false;
            int waited = 0;
            while (waited <= timeoutMs)
            {
                var state = ReadMappingsState();
                if (MappingStateBool(state, "known"))
                {
                    enabled = MappingStateBool(state, "enabled");
                    return true;
                }

                Thread.Sleep(25);
                waited += 25;
            }
            return false;
        }

        private bool WaitForMappingsChange(int beforeRevision, bool beforeKnown,
            bool beforeEnabled, int timeoutMs, out bool enabled)
        {
            enabled = beforeEnabled;
            int waited = 0;
            while (waited <= timeoutMs)
            {
                var state = ReadMappingsState();
                bool known = MappingStateBool(state, "known");
                if (known)
                {
                    bool current = MappingStateBool(state, "enabled");
                    int revision = GetInt(state, "revision", 0);
                    enabled = current;
                    if ((beforeKnown && current != beforeEnabled) ||
                        (!beforeKnown && revision != beforeRevision))
                    {
                        return true;
                    }
                }

                Thread.Sleep(20);
                waited += 20;
            }

            var final = ReadMappingsState();
            if (MappingStateBool(final, "known"))
                enabled = MappingStateBool(final, "enabled");
            return MappingStateBool(final, "known");
        }

        private static bool WaitForForeground(int pid, int timeoutMs)
        {
            int waited = 0;
            while (waited <= timeoutMs)
            {
                uint foregroundPid;
                GetWindowThreadProcessId(GetForegroundWindow(), out foregroundPid);
                if ((int)foregroundPid == pid) return true;
                Thread.Sleep(25);
                waited += 25;
            }
            return false;
        }

        private static bool IsMouseToken(string input)
        {
            switch (input)
            {
                case "LButton":
                case "RButton":
                case "MButton":
                case "XButton1":
                case "XButton2":
                    return true;
                default:
                    return false;
            }
        }

        private static void SendMouseToken(string input)
        {
            uint down;
            uint up;
            uint data = 0;
            switch (input)
            {
                case "LButton": down = MOUSEEVENTF_LEFTDOWN; up = MOUSEEVENTF_LEFTUP; break;
                case "RButton": down = MOUSEEVENTF_RIGHTDOWN; up = MOUSEEVENTF_RIGHTUP; break;
                case "MButton": down = MOUSEEVENTF_MIDDLEDOWN; up = MOUSEEVENTF_MIDDLEUP; break;
                case "XButton1": down = MOUSEEVENTF_XDOWN; up = MOUSEEVENTF_XUP; data = 1; break;
                case "XButton2": down = MOUSEEVENTF_XDOWN; up = MOUSEEVENTF_XUP; data = 2; break;
                default: return;
            }

            SendMouseInput(down, data);
            Thread.Sleep(70);
            SendMouseInput(up, data);
        }

        private static void SendMouseInput(uint flags, uint data)
        {
            var input = new INPUT();
            input.type = INPUT_MOUSE;
            input.U.mi = new MOUSEINPUT
            {
                dx = 0,
                dy = 0,
                mouseData = data,
                dwFlags = flags,
                time = 0,
                dwExtraInfo = IntPtr.Zero,
            };
            SendInputChecked(new[] { input });
        }

        private static void SendKeyboardToken(int vk)
        {
            SendKeyboardInput(vk, false);
            Thread.Sleep(70);
            SendKeyboardInput(vk, true);
        }

        /* chiaki-ng turns its own keymap entries into controller buttons inside
           the Qt event loop. A child window hosted by the studio is never the
           foreground window, so SendInput never reaches it and MyInput stays
           paused. Posting the key straight to the stream window bypasses both
           gates: Qt translates it exactly like a physical key, and the
           low-level hook never sees it (no duplicate MyInput press). */
        private static IntPtr FindChiakiKeyWindow(int pid)
        {
            IntPtr hwnd = ChiakiWindowHost.FindHostedWindow(pid);
            if (hwnd == IntPtr.Zero)
                hwnd = ChiakiWindowHost.FindMainWindow(pid);
            if (hwnd == IntPtr.Zero)
                throw new ApiException(409, "stream_window",
                    "The PS5 stream window was not found. Start the stream from the Setup tab and try again.");
            return hwnd;
        }

        private static bool IsExtendedVirtualKey(int vk)
        {
            /* Arrow keys and the browser/media VKs need KF_EXTENDED in the
               WM_KEYDOWN lParam. Without it Qt can map them to the wrong key
               (numpad/navigation), which is why only D-pad sends failed. */
            if (vk == 0x21 || vk == 0x22 || vk == 0x23 || vk == 0x24 || // PgUp/PgDn/End/Home
                vk == 0x25 || vk == 0x26 || vk == 0x27 || vk == 0x28 || // arrows
                vk == 0x2C || vk == 0x2D || vk == 0x2E ||               // Print/Ins/Del
                vk == 0x5B || vk == 0x5C || vk == 0x5D ||               // Win/Menu
                vk == 0x6F || vk == 0x90 || vk == 0x91 ||               // Num/, NumLock, Scroll
                vk == 0xA2 || vk == 0xA3 || vk == 0xA4 || vk == 0xA5)   // RCtrl/RCtrl/RAlt/RAlt
                return true;
            return vk >= 0xA6 && vk <= 0xB7; // browser / volume / media / launch
        }

        private static void PostChiakiKey(int pid, int vk, bool up)
        {
            IntPtr hwnd = FindChiakiKeyWindow(pid);
            uint scan = MapVirtualKey((uint)vk, 0);
            int param = 1 | ((int)scan << 16);
            if (IsExtendedVirtualKey(vk)) param |= unchecked((int)0x01000000);
            if (up) param |= (1 << 30) | unchecked((int)0x80000000);

            uint message = up ? WM_KEYUP : WM_KEYDOWN;
            if (!PostMessage(hwnd, message, (IntPtr)vk, (IntPtr)param))
                throw new ApiException(500, "send_failed",
                    up ? "Windows did not accept the key release for the PS5 stream."
                       : "Windows did not accept the key message for the PS5 stream.");
        }

        private static void SendChiakiKeyboardDown(int pid, int vk)
        {
            PostChiakiKey(pid, vk, false);
        }

        private static void SendChiakiKeyboardUp(int pid, int vk)
        {
            PostChiakiKey(pid, vk, true);
        }

        private static void SendChiakiKeyboardToken(int pid, int vk)
        {
            SendChiakiKeyboardDown(pid, vk);
            Thread.Sleep(70);
            SendChiakiKeyboardUp(pid, vk);
        }

        /* Older installs never had Test keymap entries, so use chiaki-ng's
           built-in keys until Apply Chiaki writes the reserved ones. The live
           registry value also preserves the spare-button F-key layout. */
        private static int ResolveChiakiTestVk(int requestedVk, string controlId)
        {
            string registryName;
            string defaultSequence;
            if (string.IsNullOrEmpty(controlId) ||
                !ChiakiTestRegistryNames.TryGetValue(controlId, out registryName) ||
                !ChiakiTestDefaultSequences.TryGetValue(controlId, out defaultSequence))
                return requestedVk;

            string configured = null;
            try
            {
                using (RegistryKey baseKey = OpenCurrentUser())
                using (RegistryKey key = baseKey.OpenSubKey(@"Software\Chiaki\Chiaki\keymap", false))
                {
                    if (key != null) configured = key.GetValue(registryName, null) as string;
                }
            }
            catch { }

            int vk = 0;
            if (!string.IsNullOrEmpty(configured))
                ChiakiSequenceToVk(configured.Trim(), out vk);
            if (vk <= 0)
                ChiakiSequenceToVk(defaultSequence, out vk);
            return vk > 0 ? vk : requestedVk;
        }

        private static readonly Dictionary<string, int> ChiakiSequenceVks = BuildChiakiSequenceVks();

        private static Dictionary<string, int> BuildChiakiSequenceVks()
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "Esc", 0x1B }, { "Return", 0x0D }, { "Enter", 0x0D }, { "Backspace", 0x08 },
                { "Tab", 0x09 }, { "Space", 0x20 }, { "Ins", 0x2D }, { "Insert", 0x2D },
                { "Del", 0x2E }, { "Delete", 0x2E }, { "Home", 0x24 }, { "End", 0x23 },
                { "PgUp", 0x21 }, { "PageUp", 0x21 }, { "PgDown", 0x22 }, { "PageDown", 0x22 },
                { "Left", 0x25 }, { "Up", 0x26 }, { "Right", 0x27 }, { "Down", 0x28 },
                { "[", 0xDB }, { "]", 0xDD }, { "=", 0xBB }, { "-", 0xBD },
                { "\\", 0xDC }, { "Backslash", 0xDC }, { "/", 0xBF }, { ",", 0xBC }, { ".", 0xBE },
                { ";", 0xBA }, { "'", 0xDE }, { "`", 0xC0 },
                { "Back", 0xA6 }, { "Forward", 0xA7 }, { "Refresh", 0xA8 }, { "Stop", 0xA9 },
                { "Search", 0xAA }, { "Favorites", 0xAB }, { "Home Page", 0xAC },
                { "Volume Mute", 0xAD }, { "Volume Down", 0xAE }, { "Volume Up", 0xAF },
                { "Media Next", 0xB0 }, { "Media Previous", 0xB1 }, { "Media Stop", 0xB2 },
                { "Toggle Media Play/Pause", 0xB3 }, { "Launch Mail", 0xB4 }, { "Launch Media", 0xB5 },
            };
            for (int i = 1; i <= 24; i++) map["F" + i.ToString(CultureInfo.InvariantCulture)] = 0x6F + i;
            for (char c = 'A'; c <= 'Z'; c++) map[c.ToString()] = 0x41 + (c - 'A');
            for (char c = '0'; c <= '9'; c++) map[c.ToString()] = 0x30 + (c - '0');
            return map;
        }

        private static void ChiakiSequenceToVk(string sequence, out int vk)
        {
            vk = 0;
            if (string.IsNullOrEmpty(sequence)) return;
            string value = sequence.Trim();
            if (value.Length > 1 && value[0] == 'F')
            {
                int function;
                if (int.TryParse(value.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out function) &&
                    function >= 1 && function <= 24)
                    vk = 0x6F + function;
            }
            if (vk == 0)
            {
                int parsed;
                if (ChiakiSequenceVks.TryGetValue(value, out parsed)) vk = parsed;
            }
        }

        private static void SendKeyboardInput(int vk, bool up)
        {
            var input = new INPUT();
            input.type = INPUT_KEYBOARD;
            input.U.ki = new KEYBDINPUT
            {
                wVk = (ushort)vk,
                wScan = 0,
                dwFlags = up ? KEYEVENTF_KEYUP : 0,
                time = 0,
                dwExtraInfo = IntPtr.Zero,
            };
            SendInputChecked(new[] { input });
        }

        private static void SendInputChecked(INPUT[] inputs)
        {
            uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            if (sent != inputs.Length)
            {
                int error = Marshal.GetLastWin32Error();
                throw new ApiException(500, "send_failed",
                    "Windows blocked the input (error " + error.ToString(CultureInfo.InvariantCulture) + "). Try focusing the stream first.");
            }
        }

        private Dictionary<string, object> OpenPath(Request req)
        {
            var body = ParseBody(req);
            string path = CleanPath(GetString(body, "path", ""));
            if (path == "data") path = dataDir;

            if (path.Length == 0)
                throw new ApiException(400, "invalid_path", "Missing path.");
            if (!File.Exists(path) && !Directory.Exists(path))
                throw new ApiException(404, "not_found", "That path does not exist.");

            try
            {
                var psi = new ProcessStartInfo(path);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                throw new ApiException(500, "open_failed", "Could not open the path: " + ex.Message);
            }

            return Ok();
        }

        private static string FindConfigFile(string myDir, string name)
        {
            if (string.IsNullOrEmpty(myDir)) return null;
            string[] candidates =
            {
                Path.Combine(myDir, "Configs", name + ".ini"),
                Path.Combine(myDir, "..", "Configs", name + ".ini"),
                Path.Combine(myDir, "..", "..", "Configs", name + ".ini")
            };

            foreach (string candidate in candidates)
            {
                try
                {
                    string full = Path.GetFullPath(candidate);
                    if (File.Exists(full)) return full;
                }
                catch { }
            }
            return null;
        }

        private static string SanitizeConfigName(string name)
        {
            if (name == null) name = "";
            name = name.Trim();
            if (name.EndsWith(".ini", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(0, name.Length - 4).Trim();

            if (name.Length == 0 || name.Length > 80)
                throw new ApiException(400, "invalid_name", "Profile name must be 1-80 characters.");
            if (name == "." || name == "..")
                throw new ApiException(400, "invalid_name", "That profile name is not valid.");

            foreach (char c in Path.GetInvalidFileNameChars())
            {
                if (name.IndexOf(c) >= 0)
                    throw new ApiException(400, "invalid_name", "Profile name contains a character that cannot be used in a file name.");
            }
            if (name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0 || name.IndexOf(':') >= 0)
                throw new ApiException(400, "invalid_name", "Profile name cannot contain path separators.");
            if (name.EndsWith(".", StringComparison.Ordinal) || name.EndsWith(" ", StringComparison.Ordinal))
                throw new ApiException(400, "invalid_name", "Profile name cannot end with a dot or space.");

            string upper = name.ToUpperInvariant();
            string[] reserved =
            {
                "CON", "PRN", "AUX", "NUL",
                "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
                "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
            };
            if (reserved.Contains(upper))
                throw new ApiException(400, "invalid_name", "That profile name is reserved by Windows.");

            return name;
        }

        private static string SafeFileName(string value, string fallback)
        {
            string name = CleanShort(value, 120);
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            name = name.Trim().Trim('.');
            return name.Length == 0 ? fallback : name;
        }

        private static string RunDialog(Func<IWin32Window, string> action, string failure)
        {
            string result = null;
            Exception error = null;

            var thread = new Thread(delegate()
            {
                Form owner = null;
                System.Windows.Forms.Timer timer = null;
                try
                {
                    /* The app has no main window. Give the common dialogs a
                       topmost owner so they open above the browser/app window
                       instead of behind it. The owner is a 1x1 transparent
                       form that exists only while the picker is open. */
                    owner = new Form();
                    owner.Text = "PS5KBM";
                    owner.FormBorderStyle = FormBorderStyle.None;
                    owner.ShowInTaskbar = false;
                    owner.StartPosition = FormStartPosition.CenterScreen;
                    owner.Size = new Size(1, 1);
                    owner.Opacity = 0.01;
                    owner.TopMost = true;
                    owner.Show();
                    owner.Activate();

                    /* Showing a dialog from a background HTTP thread does not
                       automatically make it foreground. A short timer raises
                       the dialog above the browser and focuses it. */
                    timer = new System.Windows.Forms.Timer();
                    timer.Interval = 120;
                    int attempts = 0;
                    timer.Tick += delegate(object sender, EventArgs e)
                    {
                        attempts++;
                        BringDialogToFront(owner);
                        if (attempts >= 6)
                        {
                            timer.Stop();
                            timer.Dispose();
                        }
                    };
                    timer.Start();

                    result = action(owner);
                }
                catch (Exception ex) { error = ex; }
                finally
                {
                    if (timer != null)
                    {
                        try { timer.Stop(); }
                        catch { }
                        try { timer.Dispose(); }
                        catch { }
                    }
                    if (owner != null)
                    {
                        try { owner.Close(); }
                        catch { }
                        try { owner.Dispose(); }
                        catch { }
                    }
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            if (!thread.Join(TimeSpan.FromMinutes(10)))
                throw new ApiException(500, "dialog_timeout", "The file picker timed out.");
            if (error != null)
                throw new ApiException(500, "dialog_failed", failure + " " + error.Message);

            return result;
        }

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [DllImport("user32.dll")]
        private static extern IntPtr GetLastActivePopup(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint count, INPUT[] inputs, int size);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT pt);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenFileMapping(uint desiredAccess, bool inheritHandle, string name);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr MapViewOfFile(IntPtr fileMapping, uint desiredAccess,
            uint offsetHigh, uint offsetLow, UIntPtr numberOfBytesToMap);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool UnmapViewOfFile(IntPtr baseAddress);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [StructLayout(LayoutKind.Sequential)]
        private struct MappingsStateNative
        {
            public uint Magic;
            public uint Version;
            public uint Size;
            public int Sequence;
            public int State;
            public int Configured;
            public int Foreground;
            public int Fresh;
            public int Revision;
            public uint StateTick;
            public uint AckTick;
            public uint UpdatedTick;
            public uint Pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        private const uint INPUT_MOUSE = 0;
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        private const uint MOUSEEVENTF_XDOWN = 0x0080;
        private const uint MOUSEEVENTF_XUP = 0x0100;
        private const uint WM_KEYDOWN = 0x0100;
        private const uint WM_KEYUP = 0x0101;

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public INPUTUNION U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        private static IntPtr FindDialogWindow()
        {
            IntPtr found = IntPtr.Zero;
            uint currentPid = (uint)Process.GetCurrentProcess().Id;
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid != currentPid || !IsWindowVisible(hWnd)) return true;
                var className = new StringBuilder(64);
                GetClassName(hWnd, className, className.Capacity);
                if (className.ToString() == "#32770")
                {
                    found = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private static void BringDialogToFront(Form owner)
        {
            try
            {
                IntPtr popup = GetLastActivePopup(owner.Handle);
                if (popup == IntPtr.Zero || popup == owner.Handle)
                    popup = FindDialogWindow();
                if (popup == IntPtr.Zero) return;

                /* Keep the picker above every normal window, then focus it.
                   AttachThreadInput bypasses the foreground lock that would
                   otherwise ignore a SetForegroundWindow call from the HTTP
                   worker thread. */
                SetWindowPos(popup, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);

                uint processId;
                uint foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), out processId);
                uint currentThread = GetCurrentThreadId();
                bool attached = false;
                if (foregroundThread != 0 && foregroundThread != currentThread)
                    attached = AttachThreadInput(currentThread, foregroundThread, true);

                SetForegroundWindow(popup);
                BringWindowToTop(popup);

                if (attached)
                    AttachThreadInput(currentThread, foregroundThread, false);
            }
            catch { }
        }

        private static string RunOpenDialog(string title, string filter, string initial)
        {
            return RunDialog(delegate(IWin32Window owner)
            {
                using (var dialog = new OpenFileDialog())
                {
                    dialog.Title = title;
                    dialog.Filter = filter;
                    dialog.CheckFileExists = true;
                    dialog.Multiselect = false;
                    dialog.RestoreDirectory = true;
                    ApplyInitialFile(dialog, initial);
                    return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
                }
            }, "Could not open the file picker.");
        }

        private static string RunSaveDialog(string title, string filter, string suggested)
        {
            return RunDialog(delegate(IWin32Window owner)
            {
                using (var dialog = new SaveFileDialog())
                {
                    dialog.Title = title;
                    dialog.Filter = filter;
                    dialog.AddExtension = true;
                    dialog.DefaultExt = "json";
                    dialog.OverwritePrompt = true;
                    dialog.RestoreDirectory = true;
                    dialog.FileName = suggested;
                    try
                    {
                        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                        if (!string.IsNullOrEmpty(desktop) && Directory.Exists(desktop))
                            dialog.InitialDirectory = desktop;
                    }
                    catch { }
                    return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
                }
            }, "Could not open the save dialog.");
        }

        private static string RunFolderDialog(string title, string initial)
        {
            return RunDialog(delegate(IWin32Window owner)
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    dialog.Description = title;
                    dialog.ShowNewFolderButton = true;
                    try
                    {
                        if (!string.IsNullOrEmpty(initial))
                        {
                            if (Directory.Exists(initial))
                            {
                                dialog.SelectedPath = initial;
                            }
                            else
                            {
                                string parent = Path.GetDirectoryName(initial);
                                if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                                    dialog.SelectedPath = parent;
                            }
                        }
                    }
                    catch { }
                    return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.SelectedPath : null;
                }
            }, "Could not open the folder picker.");
        }

        private static void ApplyInitialFile(OpenFileDialog dialog, string initial)
        {
            try
            {
                if (string.IsNullOrEmpty(initial)) return;
                if (Directory.Exists(initial))
                {
                    dialog.InitialDirectory = initial;
                    return;
                }
                if (File.Exists(initial))
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(initial);
                    dialog.FileName = Path.GetFileName(initial);
                    return;
                }
                string dir = Path.GetDirectoryName(initial);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    dialog.InitialDirectory = dir;
                    dialog.FileName = Path.GetFileName(initial);
                }
            }
            catch { }
        }

        /* ---------- static files ---------- */

        private void HandleStatic(Request req, NetworkStream stream)
        {
            bool isDocument = req.Path == "/" || req.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase);
            bool hasQuery = HasValidQueryToken(req);
            bool hasAuth = hasQuery || HasValidToken(req);

            if (isDocument && !hasAuth)
            {
                SendHtml(stream, 401, UnauthorizedPage(), req.Method == "HEAD", false);
                return;
            }

            string rel = req.Path;
            if (rel.Length == 0 || rel == "/") rel = "/index.html";
            rel = rel.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);

            if (rel.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                SendText(stream, 400, "Bad Request", "Invalid path.");
                return;
            }

            string rootFull = Path.GetFullPath(webRoot);
            string full;
            try
            {
                full = Path.GetFullPath(Path.Combine(rootFull, rel));
            }
            catch
            {
                SendText(stream, 400, "Bad Request", "Invalid path.");
                return;
            }

            if (!full.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(full, rootFull, StringComparison.OrdinalIgnoreCase))
            {
                SendText(stream, 403, "Forbidden", "Invalid path.");
                return;
            }

            if (Directory.Exists(full)) full = Path.Combine(full, "index.html");
            if (!File.Exists(full))
            {
                SendText(stream, 404, "Not Found", "File not found.");
                return;
            }

            byte[] body;
            try
            {
                body = File.ReadAllBytes(full);
            }
            catch (Exception ex)
            {
                SendText(stream, 500, "Internal Server Error", "Could not read the file: " + ex.Message);
                return;
            }

            var headers = new Dictionary<string, string>();
            headers["Cache-Control"] = isDocument ? "no-store" : "no-cache";
            if (isDocument) headers["Content-Security-Policy"] = Csp;
            if (hasQuery)
                headers["Set-Cookie"] = "dst_session=" + token + "; HttpOnly; SameSite=Strict; Path=/; Max-Age=86400";

            Send(stream, 200, "OK", MimeType(full), body, req.Method == "HEAD", headers);
        }

        private static string MimeType(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".html":
                case ".htm": return "text/html; charset=utf-8";
                case ".css": return "text/css; charset=utf-8";
                case ".js":
                case ".mjs": return "text/javascript; charset=utf-8";
                case ".json": return "application/json; charset=utf-8";
                case ".glb": return "model/gltf-binary";
                case ".gltf": return "model/gltf+json";
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".svg": return "image/svg+xml";
                case ".ico": return "image/x-icon";
                case ".woff": return "font/woff";
                case ".woff2": return "font/woff2";
                case ".wasm": return "application/wasm";
                case ".map": return "application/json; charset=utf-8";
                default: return "application/octet-stream";
            }
        }

        private static void Send(NetworkStream stream, int status, string reason, string contentType, byte[] body, bool head, Dictionary<string, string> extra)
        {
            if (body == null) body = new byte[0];

            var sb = new StringBuilder();
            sb.Append("HTTP/1.1 ").Append(status.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(reason).Append("\r\n");
            sb.Append("Date: ").Append(DateTime.UtcNow.ToString("r", CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("Server: DualSenseStudio\r\n");
            if (contentType != null)
                sb.Append("Content-Type: ").Append(contentType).Append("\r\n");
            sb.Append("Content-Length: ").Append(body.Length.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("Connection: close\r\n");
            sb.Append("X-Content-Type-Options: nosniff\r\n");
            sb.Append("X-Frame-Options: DENY\r\n");
            sb.Append("Referrer-Policy: no-referrer\r\n");

            if (extra != null)
            {
                foreach (var pair in extra)
                    sb.Append(pair.Key).Append(": ").Append(pair.Value).Append("\r\n");
            }

            sb.Append("\r\n");
            byte[] header = Encoding.ASCII.GetBytes(sb.ToString());
            stream.Write(header, 0, header.Length);
            if (!head && body.Length > 0)
                stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        private void SendJson(NetworkStream stream, int status, object value)
        {
            byte[] body = Encoding.UTF8.GetBytes(JsonSerialize(value));
            var headers = new Dictionary<string, string>();
            headers["Cache-Control"] = "no-store";
            Send(stream, status, Reason(status), "application/json; charset=utf-8", body, false, headers);
        }

        private static void SendText(NetworkStream stream, int status, string reason, string text)
        {
            byte[] body = Encoding.UTF8.GetBytes(text ?? "");
            Send(stream, status, reason, "text/plain; charset=utf-8", body, false, null);
        }

        private static void SendHtml(NetworkStream stream, int status, string html, bool head, bool setCookie)
        {
            byte[] body = Encoding.UTF8.GetBytes(html ?? "");
            var headers = new Dictionary<string, string>();
            headers["Cache-Control"] = "no-store";
            headers["Content-Security-Policy"] = Csp;
            Send(stream, status, Reason(status), "text/html; charset=utf-8", body, head, headers);
        }

        private static void SendEmpty(NetworkStream stream, int status)
        {
            Send(stream, status, Reason(status), null, new byte[0], false, null);
        }

        private static string Reason(int status)
        {
            switch (status)
            {
                case 200: return "OK";
                case 204: return "No Content";
                case 400: return "Bad Request";
                case 401: return "Unauthorized";
                case 403: return "Forbidden";
                case 404: return "Not Found";
                case 405: return "Method Not Allowed";
                case 409: return "Conflict";
                case 413: return "Payload Too Large";
                case 500: return "Internal Server Error";
                default: return "OK";
            }
        }

        private static string UnauthorizedPage()
        {
            return "<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">" +
                   "<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
                   "<title>PS5KBM</title><style>" +
                   "body{margin:0;min-height:100vh;display:grid;place-items:center;background:#0c0c12;color:#e9e9f2;" +
                   "font:15px/1.6 'Segoe UI',system-ui,sans-serif}" +
                   "main{max-width:440px;padding:38px 42px;border:1px solid #2a2a3a;border-radius:20px;background:#14141e;" +
                   "box-shadow:0 24px 70px rgba(0,0,0,.5)}h1{margin:0 0 10px;font-size:20px;letter-spacing:-.02em}" +
                   "p{margin:0;color:#a9a9bd}a{color:#b9a2ff}</style></head><body><main>" +
                   "<h1>PS5KBM</h1>" +
                   "<p>This local studio is locked. Open it from the PS5KBM launcher so the session token can be issued.</p>" +
                   "</main></body></html>";
        }

        /* ---------- embedded web UI ---------- */

        private static string PrepareWebRoot()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string baseDir = Path.Combine(local, "DualSenseStudio");
            Directory.CreateDirectory(baseDir);

            Assembly assembly = Assembly.GetExecutingAssembly();
            Stream resource = assembly.GetManifestResourceStream("web.zip");
            if (resource == null)
            {
                foreach (string name in assembly.GetManifestResourceNames())
                {
                    if (name.EndsWith("web.zip", StringComparison.OrdinalIgnoreCase))
                    {
                        resource = assembly.GetManifestResourceStream(name);
                        break;
                    }
                }
            }

            if (resource == null)
            {
                string dev = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "web");
                if (Directory.Exists(dev) && File.Exists(Path.Combine(dev, "index.html")))
                    return dev;
                throw new InvalidOperationException("The embedded web UI is missing from this build.");
            }

            byte[] zipBytes;
            using (resource)
            using (var memory = new MemoryStream())
            {
                resource.CopyTo(memory);
                zipBytes = memory.ToArray();
            }

            string hash = ShortHash(zipBytes);
            string target = Path.Combine(baseDir, "web-" + AppVersion.Replace('.', '_') + "-" + hash);
            string marker = Path.Combine(target, ".ready");
            if (File.Exists(marker) && File.Exists(Path.Combine(target, "index.html")))
            {
                CleanOldWebFolders(baseDir, target);
                return target;
            }

            string temp = Path.Combine(baseDir, "web-tmp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);

            try
            {
                using (var memory = new MemoryStream(zipBytes))
                using (var archive = new ZipArchive(memory, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        if (entry.FullName.EndsWith("/", StringComparison.Ordinal)) continue;
                        string rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        string dest = Path.GetFullPath(Path.Combine(temp, rel));
                        string tempFull = Path.GetFullPath(temp);
                        if (!dest.StartsWith(tempFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                            continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        entry.ExtractToFile(dest, true);
                    }
                }

                File.WriteAllText(Path.Combine(temp, ".ready"), AppVersion, new UTF8Encoding(false));

                if (Directory.Exists(target))
                {
                    try { Directory.Delete(target, true); }
                    catch { }
                }

                try
                {
                    Directory.Move(temp, target);
                }
                catch
                {
                    if (File.Exists(Path.Combine(target, "index.html")))
                    {
                        try { Directory.Delete(temp, true); }
                        catch { }
                    }
                    else
                    {
                        throw;
                    }
                }

                CleanOldWebFolders(baseDir, target);
                return target;
            }
            catch
            {
                try { Directory.Delete(temp, true); }
                catch { }
                throw;
            }
        }

        private static string ShortHash(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                var sb = new StringBuilder(12);
                for (int i = 0; i < 6; i++)
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        private static void CleanOldWebFolders(string baseDir, string keep)
        {
            try
            {
                foreach (string dir in Directory.GetDirectories(baseDir, "web-*"))
                {
                    if (string.Equals(dir, keep, StringComparison.OrdinalIgnoreCase)) continue;
                    if (Path.GetFileName(dir).StartsWith("web-tmp-", StringComparison.OrdinalIgnoreCase)) continue;
                    try { Directory.Delete(dir, true); }
                    catch { }
                }
            }
            catch { }
        }

        /* ---------- session / log ---------- */

        private void WriteSession()
        {
            var session = new Dictionary<string, object>();
            session["pid"] = Process.GetCurrentProcess().Id;
            session["port"] = port;
            session["url"] = BuildUrl();
            session["startedAt"] = startedAt.ToString("o", CultureInfo.InvariantCulture);

            try { WriteJsonAtomic(sessionPath, JsonSerialize(session)); }
            catch (Exception ex) { Log("Session write: " + ex.Message); }
        }

        private void DeleteSession()
        {
            try
            {
                if (File.Exists(sessionPath)) File.Delete(sessionPath);
            }
            catch { }
        }

        internal static void Log(string message)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DualSenseStudio");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "studio.log");

                var info = new FileInfo(path);
                if (info.Exists && info.Length > 1024 * 1024)
                {
                    try { File.Delete(path); }
                    catch { }
                }

                File.AppendAllText(
                    path,
                    DateTime.Now.ToString("s", CultureInfo.InvariantCulture) + " " + message + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
