using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace DualSenseStudio
{
    internal sealed class StudioForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(11, 13, 16);
        private static readonly Color Bar = Color.FromArgb(13, 15, 20);
        private static readonly Color PanelBg = Color.FromArgb(17, 19, 25);
        private static readonly Color TextMain = Color.FromArgb(243, 244, 248);
        private static readonly Color TextMuted = Color.FromArgb(148, 154, 168);
        private static readonly Color Accent = Color.FromArgb(124, 92, 255);
        private static readonly Color AccentSoft = Color.FromArgb(167, 139, 250);
        private static readonly Color Green = Color.FromArgb(94, 214, 154);
        private static readonly Color Amber = Color.FromArgb(240, 190, 100);

        private readonly StudioApp app;
        private readonly WebView2 webView;
        private Panel webViewFallback;
        private readonly Panel mapperPanel;
        private readonly Panel streamPanel;
        private readonly Panel streamHostPanel;
        private readonly Panel streamEmptyPanel;
        private readonly ChiakiWindowHost chiaki;
        private readonly Timer attachTimer;
        private readonly Timer heartbeatTimer;
        private readonly Timer mappingsTimer;
        private readonly StreamWarningOverlay mappingsWarning;
        private readonly StreamStopButton stopStreamButton;
        private readonly StreamActionButton popOutButton;
        private readonly StreamActionButton bringToFrontButton;
        private readonly Label statusLabel;
        private readonly NavButton mapperTab;
        private readonly NavButton streamTab;
        private readonly Button launchButton;
        private readonly Button attachButton;
        private readonly Label streamStatus;

        private int attachPid;
        private DateTime attachStartedAt;
        private bool attachWaitingLong;
        private bool closing;
        private bool streamFocusWasVisible;
        private string mappingsWarningKey;

        public StudioForm(StudioApp app)
        {
            this.app = app;
            Text = "PS5KBM";
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }
            BackColor = Bg;
            ForeColor = TextMain;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1360, 900);
            MinimumSize = new Size(1020, 700);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            KeyPreview = true;
            DoubleBuffered = true;
            ApplyStartupSize();

            var topBar = new Panel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 54;
            topBar.BackColor = Bar;
            topBar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(30, 34, 44)))
                    e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
            };
            Controls.Add(topBar);

            statusLabel = new Label();
            statusLabel.AutoSize = false;
            statusLabel.Width = 190;
            statusLabel.Height = 54;
            statusLabel.Dock = DockStyle.Right;
            statusLabel.TextAlign = ContentAlignment.MiddleRight;
            statusLabel.Font = new Font("Segoe UI Semibold", 9F);
            statusLabel.ForeColor = Green;
            statusLabel.Padding = new Padding(0, 0, 18, 0);
            statusLabel.Text = "\u25CF  Ready";
            topBar.Controls.Add(statusLabel);

            var tabs = new FlowLayoutPanel();
            tabs.Dock = DockStyle.Right;
            tabs.Width = 216;
            tabs.FlowDirection = FlowDirection.LeftToRight;
            tabs.WrapContents = false;
            tabs.Padding = new Padding(0, 8, 0, 0);
            tabs.BackColor = Bar;
            topBar.Controls.Add(tabs);

            mapperTab = new NavButton("Mapper");
            mapperTab.Active = true;
            mapperTab.Click += delegate { SwitchTab(false); };
            tabs.Controls.Add(mapperTab);

            streamTab = new NavButton("Stream");
            streamTab.Click += delegate { SwitchTab(true); };
            tabs.Controls.Add(streamTab);

            var brand = new Panel();
            brand.Dock = DockStyle.Fill;
            brand.BackColor = Bar;
            brand.Padding = new Padding(18, 0, 0, 0);
            topBar.Controls.Add(brand);

            var title = new Label();
            title.AutoSize = true;
            title.Text = "PS5KBM";
            title.Font = new Font("Segoe UI Semibold", 12F);
            title.ForeColor = TextMain;
            title.Location = new Point(18, 9);
            brand.Controls.Add(title);

            var sub = new Label();
            sub.AutoSize = true;
            sub.Text = "PS5 Games  \u00B7  PS5 Remote Play  \u00B7  keyboard + mouse";
            sub.Font = new Font("Segoe UI", 8.5F);
            sub.ForeColor = TextMuted;
            sub.Location = new Point(20, 34);
            brand.Controls.Add(sub);

            var content = new BufferedPanel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Bg;
            Controls.Add(content);
            content.BringToFront();

            mapperPanel = new BufferedPanel();
            mapperPanel.Dock = DockStyle.Fill;
            mapperPanel.BackColor = Bg;
            content.Controls.Add(mapperPanel);

            webView = new WebView2();
            webView.Dock = DockStyle.Fill;
            webView.DefaultBackgroundColor = Bg;
            mapperPanel.Controls.Add(webView);

            streamPanel = new BufferedPanel();
            streamPanel.Dock = DockStyle.Fill;
            streamPanel.BackColor = Color.Black;
            streamPanel.Visible = false;
            content.Controls.Add(streamPanel);

            streamHostPanel = new BufferedPanel();
            streamHostPanel.Dock = DockStyle.Fill;
            streamHostPanel.BackColor = Color.Black;
            streamHostPanel.Visible = false;
            streamPanel.Controls.Add(streamHostPanel);

            streamEmptyPanel = BuildEmptyState(out launchButton, out attachButton, out streamStatus);
            streamEmptyPanel.Dock = DockStyle.Fill;
            streamPanel.Controls.Add(streamEmptyPanel);
            streamEmptyPanel.BringToFront();

            stopStreamButton = new StreamStopButton();
            stopStreamButton.Visible = false;
            stopStreamButton.Click += delegate { StopStream(); };
            streamPanel.Controls.Add(stopStreamButton);

            popOutButton = new StreamActionButton("Pop out chiaki", "Pop out chiaki",
                "Move the stream into a normal desktop window.");
            popOutButton.Visible = false;
            popOutButton.Click += delegate { TogglePopOut(); };
            streamPanel.Controls.Add(popOutButton);

            bringToFrontButton = new StreamActionButton("Bring to front", "Bring chiaki to front",
                "Focus the popped-out chiaki window.");
            bringToFrontButton.Visible = false;
            bringToFrontButton.Click += delegate { chiaki.BringToFront(); };
            streamPanel.Controls.Add(bringToFrontButton);

            mappingsWarning = new StreamWarningOverlay();
            streamPanel.Controls.Add(mappingsWarning);
            mappingsWarning.BringToFront();

            // Keep the stream above the mapper: WebView2's composition surface
            // can outlive a hidden parent and bleed through chiaki's edge.
            streamPanel.BringToFront();

            chiaki = new ChiakiWindowHost();
            chiaki.Exited += ChiakiExited;

            attachTimer = new Timer();
            attachTimer.Interval = 40;
            attachTimer.Tick += AttachTimerTick;

            heartbeatTimer = new Timer();
            heartbeatTimer.Interval = 15000;
            heartbeatTimer.Tick += delegate { app.KeepAlive(); };

            mappingsTimer = new Timer();
            mappingsTimer.Interval = 400;
            mappingsTimer.Tick += delegate { RefreshMappingsWarning(); };

            launchButton.Click += delegate { LaunchStream(); };
            attachButton.Click += delegate { AttachExisting(); };

            Resize += delegate
            {
                if (chiaki.IsAttached && streamPanel.Visible) chiaki.FitToHost();
                if (mappingsWarning.Visible) PositionMappingsWarning();
                if (stopStreamButton.Visible) PositionStopStreamButton();
            };
            Shown += delegate
            {
                InitializeWebView();
                heartbeatTimer.Start();
                mappingsTimer.Start();
                app.StreamRequested += AppStreamRequested;
                app.ActivateRequested += AppActivateRequested;
                app.StreamFocusRequested += AppStreamFocusRequested;
                app.StreamFocusReleaseRequested += AppStreamFocusReleaseRequested;
            };
            FormClosing += StudioFormClosing;

            app.QuitRequested += AppQuitRequested;
        }

        /* chiaki-ng's embedded toolbar lays out at roughly 1270 DIPs
           (close, Steam shortcut, PSN refresh, manual host and the settings
           cog). Grow the initial window enough to keep the cog visible at
           125% Windows scaling while staying on-screen. */
        private void ApplyStartupSize()
        {
            float scale = 1F;
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                    scale = Math.Max(1F, g.DpiX / 96F);
            }
            catch { }

            int width = Math.Max(1360, (int)Math.Ceiling(1300F * scale));
            int height = Math.Max(900, (int)Math.Ceiling(760F * scale));

            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            width = Math.Min(width, area.Width - 24);
            height = Math.Min(height, area.Height - 24);

            ClientSize = new Size(
                Math.Max(MinimumSize.Width, width),
                Math.Max(MinimumSize.Height, height));
        }

        private Panel BuildEmptyState(out Button launch, out Button attach, out Label status)
        {
            var outer = new BufferedPanel();
            outer.BackColor = Bg;

            var center = new TableLayoutPanel();
            center.Dock = DockStyle.Fill;
            center.ColumnCount = 1;
            center.RowCount = 1;
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            center.BackColor = Bg;
            outer.Controls.Add(center);

            var card = new BufferedPanel();
            card.Width = 620;
            card.Height = 360;
            card.BackColor = PanelBg;
            card.Anchor = AnchorStyles.None;
            card.Padding = new Padding(36, 30, 36, 30);
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(44, 48, 62)))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            center.Controls.Add(card, 0, 0);

            var eyebrow = new Label();
            eyebrow.AutoSize = true;
            eyebrow.Text = "REMOTE PLAY";
            eyebrow.Font = new Font("Segoe UI Semibold", 8.5F);
            eyebrow.ForeColor = AccentSoft;
            eyebrow.Location = new Point(38, 34);
            card.Controls.Add(eyebrow);

            var heading = new Label();
            heading.AutoSize = false;
            heading.Text = "Connect && Play your PS5 here.";
            heading.Font = new Font("Segoe UI Semibold", 21F);
            heading.ForeColor = TextMain;
            heading.Location = new Point(36, 56);
            heading.Size = new Size(548, 44);
            card.Controls.Add(heading);

            var body = new Label();
            body.AutoSize = true;
            body.MaximumSize = new Size(540, 0);
            body.Text = "Launch chiaki";
            body.Font = new Font("Segoe UI", 10F);
            body.ForeColor = TextMuted;
            body.Location = new Point(39, 108);
            card.Controls.Add(body);

            var note = new Label();
            note.AutoSize = true;
            note.MaximumSize = new Size(540, 0);
            note.Text = "chiaki is embedded in this window. Use Stop chiaki at the bottom-right to disconnect.";
            note.Font = new Font("Segoe UI", 8.5F);
            note.ForeColor = Color.FromArgb(112, 118, 134);
            note.Location = new Point(39, body.Bottom + 12);
            card.Controls.Add(note);

            launch = MakeButton("Launch chiaki", true);
            launch.Location = new Point(38, note.Bottom + 22);
            launch.Size = new Size(168, 42);
            card.Controls.Add(launch);

            attach = MakeButton("Attach to chiaki", false);
            attach.Location = new Point(218, launch.Top);
            attach.Size = new Size(168, 42);
            card.Controls.Add(attach);

            status = new Label();
            status.AutoSize = true;
            status.MaximumSize = new Size(540, 0);
            status.Text = "chiaki is not running.";
            status.Font = new Font("Segoe UI", 8.5F);
            status.ForeColor = TextMuted;
            status.Location = new Point(39, launch.Bottom + 18);
            card.Controls.Add(status);

            card.Height = Math.Max(360, status.Bottom + 30);
            return outer;
        }

        private static Button MakeButton(string text, bool primary)
        {
            var button = new Button();
            button.Text = text;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(60, 66, 82);
            button.BackColor = primary ? Accent : Color.FromArgb(25, 28, 36);
            button.ForeColor = primary ? Color.White : TextMain;
            button.Font = new Font("Segoe UI Semibold", 9.5F);
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            return button;
        }

        private async void InitializeWebView()
        {
            ClearWebViewFallback();

            if (!WebView2Bootstrap.IsRuntimeAvailable())
            {
                ShowWebViewMissing();
                return;
            }

            webView.Visible = true;
            try
            {
                string runtime = StudioApp.FindWebView2RuntimeFolder();
                string userData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DualSenseStudio",
                    "WebView2");
                Directory.CreateDirectory(userData);

                CoreWebView2Environment environment =
                    await CoreWebView2Environment.CreateAsync(runtime, userData, null);
                await webView.EnsureCoreWebView2Async(environment);

                CoreWebView2 core = webView.CoreWebView2;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.IsZoomControlEnabled = false;
                core.Settings.AreBrowserAcceleratorKeysEnabled = false;
                core.Settings.IsSwipeNavigationEnabled = false;
                core.Settings.IsGeneralAutofillEnabled = false;
                core.Settings.IsPasswordAutosaveEnabled = false;
                core.Settings.AreHostObjectsAllowed = false;

                core.NavigationStarting += delegate(object sender, CoreWebView2NavigationStartingEventArgs e)
                {
                    if (!IsAppUrl(e.Uri))
                    {
                        e.Cancel = true;
                        OpenExternal(e.Uri);
                    }
                };
                core.NewWindowRequested += delegate(object sender, CoreWebView2NewWindowRequestedEventArgs e)
                {
                    e.Handled = true;
                    OpenExternal(e.Uri);
                };
                core.ProcessFailed += delegate(object sender, CoreWebView2ProcessFailedEventArgs e)
                {
                    StudioApp.Log("WebView2 process failed: " + e.ProcessFailedKind);
                    SetStatus("Mapper stopped", Color.FromArgb(240, 120, 120));
                };
                core.WindowCloseRequested += delegate
                {
                    try
                    {
                        if (!IsDisposed && IsHandleCreated)
                            BeginInvoke(new Action(Close));
                    }
                    catch { }
                };

                webView.NavigationCompleted += delegate(object sender, CoreWebView2NavigationCompletedEventArgs e)
                {
                    if (e.IsSuccess) SetStatus("Ready", Green);
                    else SetStatus("Mapper failed to load", Color.FromArgb(240, 120, 120));
                };

                string url = app.Url;
                url += (url.IndexOf('?') >= 0 ? "&" : "?") + "embed=1";
                webView.Source = new Uri(url);
                SetStatus("Ready", Green);
            }
            catch (Exception ex)
            {
                StudioApp.Log("WebView init: " + ex);
                ShowWebViewFailure();
            }
        }

        private bool IsAppUrl(string uri)
        {
            if (string.IsNullOrEmpty(uri)) return true;
            if (uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase)) return true;
            try
            {
                var parsed = new Uri(uri);
                return parsed.Host == "127.0.0.1" && parsed.Port == app.Port;
            }
            catch { return false; }
        }

        private static void OpenExternal(string uri)
        {
            if (string.IsNullOrEmpty(uri)) return;
            try
            {
                var psi = new ProcessStartInfo(uri);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        private void ClearWebViewFallback()
        {
            if (webViewFallback != null)
            {
                mapperPanel.Controls.Remove(webViewFallback);
                webViewFallback.Dispose();
                webViewFallback = null;
            }
            if (!webView.IsDisposed) webView.Visible = true;
        }

        private void ShowWebViewMissing()
        {
            ShowWebViewPanel(
                "WEBVIEW2 RUNTIME",
                "Install WebView2 to use the mapper",
                "PS5KBM uses the Microsoft Edge WebView2 Runtime to draw its interface. It is already installed on most Windows 10 and 11 PCs. Streaming still works without it.",
                "Download WebView2", delegate { WebView2Bootstrap.OpenRuntimeDownload(); },
                "Check again", delegate { BeginInvoke(new Action(InitializeWebView)); },
                "Open mapper in browser", delegate { StudioApp.LaunchBrowser(app.Url); },
                "After installing, click Check again.");
            SetStatus("WebView2 required", Amber);
        }

        private void ShowWebViewFailure()
        {
            ShowWebViewPanel(
                "MAPPER",
                "The mapper could not start",
                "WebView2 is installed but did not initialize. Restart PS5KBM, or open the mapper in your browser. Details were written to studio.log.",
                "Try again", delegate { BeginInvoke(new Action(InitializeWebView)); },
                "Open mapper in browser", delegate { StudioApp.LaunchBrowser(app.Url); },
                null, null,
                null);
            SetStatus("Mapper unavailable", Color.FromArgb(240, 120, 120));
        }

        private void ShowWebViewPanel(
            string eyebrowText, string headingText, string bodyText,
            string primaryText, EventHandler primaryClick,
            string secondaryText, EventHandler secondaryClick,
            string tertiaryText, EventHandler tertiaryClick,
            string statusText)
        {
            ClearWebViewFallback();
            webView.Visible = false;

            var outer = new BufferedPanel();
            outer.Dock = DockStyle.Fill;
            outer.BackColor = Bg;

            var center = new TableLayoutPanel();
            center.Dock = DockStyle.Fill;
            center.ColumnCount = 1;
            center.RowCount = 1;
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            center.BackColor = Bg;
            outer.Controls.Add(center);

            var card = new BufferedPanel();
            card.Width = 680;
            card.BackColor = PanelBg;
            card.Anchor = AnchorStyles.None;
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(44, 48, 62)))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            center.Controls.Add(card, 0, 0);

            var eyebrow = new Label();
            eyebrow.AutoSize = true;
            eyebrow.Text = eyebrowText;
            eyebrow.Font = new Font("Segoe UI Semibold", 8.5F);
            eyebrow.ForeColor = AccentSoft;
            eyebrow.Location = new Point(38, 34);
            card.Controls.Add(eyebrow);

            var heading = new Label();
            heading.AutoSize = false;
            heading.Text = headingText;
            heading.Font = new Font("Segoe UI Semibold", 19F);
            heading.ForeColor = TextMain;
            heading.Location = new Point(36, 56);
            heading.Size = new Size(604, 40);
            card.Controls.Add(heading);

            var body = new Label();
            body.AutoSize = true;
            body.MaximumSize = new Size(604, 0);
            body.Text = bodyText;
            body.Font = new Font("Segoe UI", 10F);
            body.ForeColor = TextMuted;
            body.Location = new Point(39, 110);
            card.Controls.Add(body);

            int buttonTop = body.Bottom + 24;
            int x = 38;

            var primary = MakeButton(primaryText, true);
            primary.Location = new Point(x, buttonTop);
            primary.Size = new Size(190, 42);
            if (primaryClick != null) primary.Click += primaryClick;
            card.Controls.Add(primary);

            if (secondaryText != null)
            {
                var secondary = MakeButton(secondaryText, false);
                secondary.Location = new Point(x + 202, buttonTop);
                secondary.Size = new Size(190, 42);
                if (secondaryClick != null) secondary.Click += secondaryClick;
                card.Controls.Add(secondary);
            }

            if (tertiaryText != null)
            {
                var tertiary = MakeButton(tertiaryText, false);
                tertiary.Location = new Point(x + 404, buttonTop);
                tertiary.Size = new Size(200, 42);
                if (tertiaryClick != null) tertiary.Click += tertiaryClick;
                card.Controls.Add(tertiary);
            }

            int bottom = buttonTop + 42;
            if (!string.IsNullOrEmpty(statusText))
            {
                var status = new Label();
                status.AutoSize = true;
                status.MaximumSize = new Size(604, 0);
                status.Text = statusText;
                status.Font = new Font("Segoe UI", 8.5F);
                status.ForeColor = Color.FromArgb(112, 118, 134);
                status.Location = new Point(39, bottom + 16);
                card.Controls.Add(status);
                bottom = status.Bottom;
            }

            card.Height = Math.Max(320, bottom + 30);
            mapperPanel.Controls.Add(outer);
            outer.BringToFront();
            webViewFallback = outer;
        }

        private void AppQuitRequested()
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(new Action(Close));
            }
            catch { }
        }

        private void AppStreamRequested(int pid)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(delegate
                    {
                        SwitchTab(true);
                        StartAttach(pid);
                    }));
                }
            }
            catch { }
        }

        private void AppActivateRequested()
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(new Action(ActivateStudio));
            }
            catch { }
        }

        private void AppStreamFocusRequested()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                Invoke(new Action(AppStreamFocusRequested));
                return;
            }
            if (chiaki.IsPoppedOut)
            {
                // A popped-out stream is already visible on the desktop; only
                // borrow foreground focus for the send.
                streamFocusWasVisible = streamPanel.Visible;
                chiaki.ShowForInput();
                chiaki.FocusStream();
                return;
            }
            if (!chiaki.IsAttached) return;

            streamFocusWasVisible = streamPanel.Visible;
            if (!streamFocusWasVisible)
            {
                // Reveal the stream panel behind the mapper so the chiaki
                // child is visible enough to take focus. The mapper stays on
                // top, so this does not flash the game over the web UI.
                streamHostPanel.Visible = true;
                streamPanel.Visible = true;
                streamPanel.SendToBack();
                mapperPanel.BringToFront();
            }
            chiaki.ShowForInput();
            chiaki.FocusStream();
        }

        private void AppStreamFocusReleaseRequested()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                Invoke(new Action(AppStreamFocusReleaseRequested));
                return;
            }

            bool restoreMapper = !streamFocusWasVisible && mapperPanel.Visible;
            streamFocusWasVisible = false;
            if (chiaki.IsPoppedOut)
            {
                // Leave the popped-out stream visible; just hand focus back to
                // the web UI so Test mode remains usable.
                if (restoreMapper) FocusMapperAfterInput();
                return;
            }
            if (!chiaki.IsAttached) return;

            if (restoreMapper)
            {
                chiaki.HideAfterInput();
                streamPanel.Visible = false;
                mapperPanel.BringToFront();
                FocusMapperAfterInput();
            }
        }

        private void FocusMapperAfterInput()
        {
            if (webViewFallback == null)
            {
                webView.Visible = true;
                webView.Focus();
            }
            else
            {
                webViewFallback.Focus();
            }
        }

        public void ActivateStudio()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Activate();
            BringToFront();
            TopMost = true;
            TopMost = false;
        }

        private void SwitchTab(bool stream)
        {
            if (stream)
            {
                // Hide the WebView2 explicitly; its composition surface is not
                // always removed when the containing panel is hidden.
                webView.Visible = false;
                mapperPanel.Visible = false;
                streamPanel.Visible = true;
                streamPanel.BringToFront();
                mapperTab.Active = false;
                streamTab.Active = true;
                if (chiaki.IsWindowAvailable)
                {
                    streamEmptyPanel.Visible = false;
                    streamHostPanel.Visible = chiaki.IsAttached;
                    if (chiaki.IsAttached)
                    {
                        chiaki.SetVisible(true);
                        chiaki.FitToHost();
                        chiaki.FocusStream();
                        RefreshMappingsWarning();
                    }
                    ShowStopStreamButton(true);
                }
                else
                {
                    streamHostPanel.Visible = false;
                    streamEmptyPanel.Visible = true;
                    streamEmptyPanel.BringToFront();
                    mappingsWarning.Visible = false;
                    ShowStopStreamButton(false);
                    if (!attachTimer.Enabled && StudioApp.IsChiakiRunning())
                        StartAttach(0);
                }
            }
            else
            {
                if (chiaki.IsAttached) chiaki.SetVisible(false);
                mappingsWarning.Visible = false;
                ShowStopStreamButton(false);
                streamPanel.Visible = false;
                mapperPanel.Visible = true;
                mapperPanel.BringToFront();
                webView.Visible = webViewFallback == null;
                mapperTab.Active = true;
                streamTab.Active = false;
                if (webViewFallback == null) webView.Focus();
            }
        }

        private void LaunchStream()
        {
            if (closing) return;
            SwitchTab(true);
            launchButton.Enabled = false;
            attachButton.Enabled = false;
            streamStatus.Text = "Launching chiaki and MyInput\u2026";
            streamStatus.ForeColor = Amber;
            SetStatus("Launching\u2026", Amber);

            try
            {
                app.LaunchFromSettings();
                StartAttach(0);
            }
            catch (ApiException ex)
            {
                launchButton.Enabled = true;
                attachButton.Enabled = true;
                streamStatus.Text = ex.Message;
                streamStatus.ForeColor = Color.FromArgb(240, 120, 120);
                SetStatus("Launch failed", Color.FromArgb(240, 120, 120));
            }
            catch (Exception ex)
            {
                StudioApp.Log("Launch: " + ex);
                launchButton.Enabled = true;
                attachButton.Enabled = true;
                streamStatus.Text = "Could not start the stream. Check the Setup paths and try again.";
                streamStatus.ForeColor = Color.FromArgb(240, 120, 120);
                SetStatus("Launch failed", Color.FromArgb(240, 120, 120));
            }
        }

        private void AttachExisting()
        {
            Process process = StudioApp.FindChiakiProcess();
            if (process == null)
            {
                streamStatus.Text = "chiaki is not running. Launch it first, or open it yourself and try again.";
                streamStatus.ForeColor = Amber;
                SetStatus("chiaki not running", Amber);
                return;
            }

            try { process.Dispose(); }
            catch { }
            StartAttach(0);
        }

        private void StartAttach(int pid)
        {
            attachPid = pid;
            attachStartedAt = DateTime.UtcNow;
            attachWaitingLong = false;
            launchButton.Enabled = false;
            attachButton.Enabled = false;
            streamStatus.Text = pid > 0
                ? "Waiting for the chiaki window\u2026"
                : "Waiting for chiaki to start\u2026";
            streamStatus.ForeColor = Amber;
            SetStatus("Attaching\u2026", Amber);
            attachTimer.Start();
        }

        private void AttachTimerTick(object sender, EventArgs e)
        {
            Process process = StudioApp.FindChiakiProcess();

            if (process != null)
            {
                attachPid = process.Id;
                bool attached = chiaki.TryAttach(process, streamHostPanel);
                if (attached)
                {
                    attachTimer.Stop();
                    streamEmptyPanel.Visible = false;
                    streamHostPanel.Visible = true;
                    chiaki.SetVisible(true);
                    chiaki.FitToHost();
                    chiaki.FocusStream();
                    ShowStopStreamButton(true);
                    launchButton.Enabled = true;
                    attachButton.Enabled = true;
                    streamStatus.Text = "Streaming from " + process.ProcessName + ".";
                    streamStatus.ForeColor = Green;
                    SetStatus("Chiaki is running", Green);
                    RefreshMappingsWarning();
                    return;
                }

                try { process.Dispose(); }
                catch { }

                // The window is not embeddable yet: chiaki starts at 1x1 and
                // grows to its saved geometry, and a visible small window can
                // linger while it initializes. Keep polling.
                if (!attachWaitingLong && (DateTime.UtcNow - attachStartedAt).TotalSeconds > 20)
                {
                    attachWaitingLong = true;
                    streamStatus.Text = "Still waiting for the chiaki window\u2026";
                    streamStatus.ForeColor = Amber;
                }
                return;
            }

            if (attachPid > 0)
            {
                // chiaki ran but exited before a usable window appeared.
                StopAttach("chiaki did not open a window. Launch it again when you are ready.");
                return;
            }

            // chiaki never appeared at all (MyInput failed to start it).
            if ((DateTime.UtcNow - attachStartedAt).TotalSeconds > 180)
                StopAttach("chiaki did not start. Launch it again when you are ready.");
        }

        private void StopAttach(string message)
        {
            attachTimer.Stop();
            ShowStopStreamButton(false);
            launchButton.Enabled = true;
            attachButton.Enabled = true;
            if (!StudioApp.IsChiakiRunning())
                app.RestoreChiakiAfterEmbedding();
            streamStatus.Text = message;
            streamStatus.ForeColor = Color.FromArgb(240, 120, 120);
            SetStatus("Not attached", Color.FromArgb(240, 120, 120));
        }

        private void ChiakiExited(object sender, EventArgs e)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (closing) return;
                        mappingsWarning.Visible = false;
                        ShowStopStreamButton(false);
                        streamHostPanel.Visible = false;
                        streamEmptyPanel.Visible = true;
                        streamEmptyPanel.BringToFront();
                        streamStatus.Text = "chiaki exited. Launch it again when you are ready.";
                        streamStatus.ForeColor = TextMuted;
                        SetStatus("Ready", Green);
                        launchButton.Enabled = true;
                        attachButton.Enabled = true;
                        app.RestoreChiakiAfterEmbedding();
                    }));
                }
            }
            catch { }
        }

        private void ShowStopStreamButton(bool show)
        {
            stopStreamButton.Visible = show;
            popOutButton.Visible = show && chiaki.IsWindowAvailable;
            bringToFrontButton.Visible = show && chiaki.IsPoppedOut;
            if (!show) return;

            bool popped = chiaki.IsPoppedOut;
            popOutButton.Text = popped ? "Dock chiaki" : "Pop out chiaki";
            popOutButton.AccessibleName = popOutButton.Text;
            popOutButton.AccessibleDescription = popped
                ? "Embed the popped-out chiaki window back into the PS5KBM window."
                : "Move the stream into a normal desktop window.";
            popOutButton.Enabled = chiaki.IsWindowAvailable;
            bringToFrontButton.Enabled = popped;

            PositionStopStreamButton();
            stopStreamButton.BringToFront();
            popOutButton.BringToFront();
            bringToFrontButton.BringToFront();
            if (mappingsWarning.Visible) mappingsWarning.BringToFront();
        }

        private void PositionStopStreamButton()
        {
            int width = streamPanel.ClientSize.Width;
            int height = streamPanel.ClientSize.Height;
            if (width <= 0 || height <= 0) return;

            int right = width - 18;
            int left = Math.Max(12, right - stopStreamButton.Width);
            int bottom = Math.Max(12, height - stopStreamButton.Height - 18);
            stopStreamButton.Left = left;
            stopStreamButton.Top = bottom;
            popOutButton.Left = Math.Max(12, right - popOutButton.Width);
            popOutButton.Top = Math.Max(12, bottom - popOutButton.Height - 8);
            bringToFrontButton.Left = Math.Max(12, right - bringToFrontButton.Width);
            bringToFrontButton.Top = Math.Max(12, popOutButton.Top - bringToFrontButton.Height - 8);
        }

        private void TogglePopOut()
        {
            if (closing) return;
            bool wasPopped = chiaki.IsPoppedOut;
            bool ok = wasPopped ? chiaki.DockBack() : chiaki.PopOut();
            if (ok && !wasPopped)
            {
                /* DockBack re-parents the window, but the host panel was hidden
                   while it was popped out. Reveal it again or chiaki becomes
                   an invisible child and the stream view looks blank. */
                streamPanel.Visible = true;
                streamEmptyPanel.Visible = false;
                streamHostPanel.Visible = true;
                streamHostPanel.BringToFront();
                chiaki.FitToHost();
                chiaki.FocusStream();
            }
            ShowStopStreamButton(chiaki.IsWindowAvailable);
            if (!ok)
            {
                SetStatus(wasPopped
                    ? "Could not dock chiaki back into the PS5KBM window."
                    : "Could not pop chiaki out.", Color.FromArgb(240, 138, 138));
                return;
            }
            SetStatus(wasPopped ? "chiaki docked" : "chiaki popped out", Green);
        }

        private void StopStream()
        {
            if (closing) return;
            if (!chiaki.IsWindowAvailable)
            {
                ShowStopStreamButton(false);
                return;
            }

            using (var dialog = new StopStreamDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    if (chiaki.IsWindowAvailable) chiaki.FocusStream();
                    return;
                }
            }

            attachTimer.Stop();
            mappingsWarning.Visible = false;
            ShowStopStreamButton(false);

            int pid = 0;
            try
            {
                if (chiaki.Process != null) pid = chiaki.Process.Id;
            }
            catch { }

            // Detach before killing so chiaki cannot flash its window or a
            // modal disconnect prompt while the process exits.
            chiaki.Detach(false);
            if (app.LaunchedChiakiByApp)
            {
                app.CloseLaunchedProcesses();
            }
            else if (pid > 0)
            {
                try
                {
                    using (Process process = Process.GetProcessById(pid))
                    {
                        if (!process.HasExited)
                        {
                            process.Kill();
                            try { process.WaitForExit(1500); }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            app.RestoreChiakiAfterEmbedding();

            bool closed = !IsProcessRunning(pid);
            streamHostPanel.Visible = false;
            streamEmptyPanel.Visible = true;
            streamEmptyPanel.BringToFront();
            launchButton.Enabled = true;
            attachButton.Enabled = true;
            attachPid = 0;
            attachWaitingLong = false;
            streamStatus.Text = closed
                ? "Stream stopped. Launch again when you are ready."
                : "The stream was closed, but chiaki is still running. Close it from the taskbar.";
            streamStatus.ForeColor = closed ? TextMuted : Color.FromArgb(240, 120, 120);
            SetStatus(closed ? "Ready" : "Stream not closed", closed ? Green : Color.FromArgb(240, 120, 120));
        }

        private static bool IsProcessRunning(int pid)
        {
            if (pid <= 0) return false;
            try
            {
                using (Process process = Process.GetProcessById(pid))
                    return !process.HasExited;
            }
            catch { return false; }
        }

        private void RefreshMappingsWarning()
        {
            if (closing || IsDisposed) return;

            bool show = false;
            if (chiaki.IsAttached && streamPanel.Visible && streamHostPanel.Visible)
            {
                try
                {
                    var state = app.ReadMappingsState();
                    show = StateBool(state, "available") &&
                           StateBool(state, "known") &&
                           !StateBool(state, "enabled");
                }
                catch { show = false; }
            }

            if (!show)
            {
                if (mappingsWarning.Visible) mappingsWarning.Visible = false;
                return;
            }

            string keyLabel = app.GetEnableToggleLabel();
            if (!string.IsNullOrEmpty(keyLabel) && keyLabel != mappingsWarningKey)
            {
                mappingsWarningKey = keyLabel;
                mappingsWarning.KeyLabel = keyLabel;
            }

            PositionMappingsWarning();
            if (!mappingsWarning.Visible)
            {
                mappingsWarning.Visible = true;
                mappingsWarning.BringToFront();
            }
        }

        private void PositionMappingsWarning()
        {
            int available = streamPanel.ClientSize.Width;
            if (available <= 0) return;

            int width = Math.Min(mappingsWarning.PreferredWidth, Math.Max(240, available - 32));
            mappingsWarning.Width = width;
            mappingsWarning.Left = Math.Max(8, (available - width) / 2);
            mappingsWarning.Top = 10;
        }

        private static bool StateBool(Dictionary<string, object> state, string key)
        {
            object value;
            return state != null &&
                   state.TryGetValue(key, out value) &&
                   value is bool &&
                   (bool)value;
        }

        private void SetStatus(string text, Color color)
        {
            statusLabel.Text = "\u25CF  " + text;
            statusLabel.ForeColor = color;
        }

        private void StudioFormClosing(object sender, FormClosingEventArgs e)
        {
            if (closing) return;
            closing = true;
            attachTimer.Stop();
            heartbeatTimer.Stop();
            mappingsTimer.Stop();

            try { app.StreamRequested -= AppStreamRequested; }
            catch { }
            try { app.ActivateRequested -= AppActivateRequested; }
            catch { }
            try { app.StreamFocusRequested -= AppStreamFocusRequested; }
            catch { }
            try { app.StreamFocusReleaseRequested -= AppStreamFocusReleaseRequested; }
            catch { }
            try { app.QuitRequested -= AppQuitRequested; }
            catch { }

            if (chiaki.IsAttached)
            {
                // For a chiaki process we launched, keep its window hidden
                // while it is terminated. Restoring/showing it here makes its
                // "Disconnect Session" dialog flash on the desktop during app
                // shutdown. An externally launched chiaki is restored normally.
                chiaki.Detach(true, !app.LaunchedChiakiByApp);
            }
            app.CloseLaunchedProcesses();
            app.RestoreChiakiAfterEmbedding();
            app.Stop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { webView.Dispose(); }
                catch { }
                try { chiaki.Dispose(); }
                catch { }
                try { attachTimer.Dispose(); }
                catch { }
                try { heartbeatTimer.Dispose(); }
                catch { }
                try { mappingsTimer.Dispose(); }
                catch { }
            }
            base.Dispose(disposing);
        }

        private sealed class StreamWarningOverlay : Control
        {
            private const int WS_EX_LAYERED = 0x00080000;
            private const int WS_EX_TRANSPARENT = 0x00000020;
            private const int LWA_ALPHA = 0x00000002;

            [DllImport("user32.dll", SetLastError = true)]
            private static extern bool SetLayeredWindowAttributes(
                IntPtr hwnd, uint colorKey, byte alpha, int flags);

            private readonly Font headingFont;
            private readonly Font bodyFont;
            private readonly Font bodyStrongFont;
            private readonly Font iconFont;
            private string keyLabel = "Pause";
            private int cachedWidth = -1;
            private string cachedKey;

            public StreamWarningOverlay()
            {
                headingFont = new Font("Segoe UI Semibold", 9.5F);
                bodyFont = new Font("Segoe UI", 9F);
                bodyStrongFont = new Font("Segoe UI Semibold", 9F);
                iconFont = new Font("Segoe UI Semibold", 10.5F);

                SetStyle(ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                Height = 52;
                Visible = false;
            }

            public string KeyLabel
            {
                get { return keyLabel; }
                set
                {
                    if (string.IsNullOrEmpty(value) || keyLabel == value) return;
                    keyLabel = value;
                    cachedWidth = -1;
                    Invalidate();
                }
            }

            public int PreferredWidth
            {
                get
                {
                    if (cachedWidth > 0 && cachedKey == keyLabel) return cachedWidth;

                    int heading = Measure("Mappings disabled", headingFont);
                    int body = Measure("Press ", bodyFont) +
                               Measure(keyLabel, bodyStrongFont) +
                               Measure(" to turn keyboard & mouse back on.", bodyFont);

                    cachedWidth = Math.Max(280, 14 + 20 + 12 + Math.Max(heading, body) + 18);
                    cachedKey = keyLabel;
                    return cachedWidth;
                }
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT;
                    return cp;
                }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                try { SetLayeredWindowAttributes(Handle, 0, 232, LWA_ALPHA); }
                catch { }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = RoundedRect(bounds, 12))
                {
                    using (var fill = new SolidBrush(Color.FromArgb(26, 24, 24)))
                        g.FillPath(fill, path);
                    using (var border = new Pen(Color.FromArgb(150, 118, 56), 1F))
                        g.DrawPath(border, path);
                }

                int iconSize = 20;
                int iconX = 14;
                int iconY = (Height - iconSize) / 2;
                using (var circle = new SolidBrush(Amber))
                    g.FillEllipse(circle, iconX, iconY, iconSize, iconSize);
                TextRenderer.DrawText(g, "!", iconFont,
                    new Rectangle(iconX, iconY, iconSize, iconSize),
                    Color.FromArgb(28, 24, 16),
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding);

                int textX = iconX + iconSize + 12;
                TextRenderer.DrawText(g, "Mappings disabled", headingFont,
                    new Point(textX, 9), Amber,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

                int x = textX;
                int bodyTop = 27;
                x += DrawSegment(g, "Press ", bodyFont,
                    Color.FromArgb(180, 186, 200), x, bodyTop);
                x += DrawSegment(g, keyLabel, bodyStrongFont, TextMain, x, bodyTop);
                DrawSegment(g, " to turn keyboard & mouse back on.", bodyFont,
                    Color.FromArgb(180, 186, 200), x, bodyTop);
            }

            private static int DrawSegment(
                Graphics g, string text, Font font, Color color, int x, int y)
            {
                TextRenderer.DrawText(g, text, font, new Point(x, y), color,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                return Measure(text, font);
            }

            private static int Measure(string text, Font font)
            {
                return TextRenderer.MeasureText(text, font,
                    new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            }

            private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
            {
                int diameter = radius * 2;
                var path = new GraphicsPath();
                path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter,
                    diameter, diameter, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - diameter,
                    diameter, diameter, 90, 90);
                path.CloseFigure();
                return path;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    headingFont.Dispose();
                    bodyFont.Dispose();
                    bodyStrongFont.Dispose();
                    iconFont.Dispose();
                }
                base.Dispose(disposing);
            }
        }

        private abstract class StreamPillButton : Button
        {
            protected bool hover;
            protected bool pressed;

            protected StreamPillButton()
            {
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                Font = new Font("Segoe UI Semibold", 9.5F);
                Cursor = Cursors.Hand;
                TabStop = true;
                UseVisualStyleBackColor = false;
                SetStyle(ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw |
                    ControlStyles.Selectable, true);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                hover = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                UpdateRegion();
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                UpdateRegion();
            }

            private void UpdateRegion()
            {
                if (Width <= 0 || Height <= 0) return;
                GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width, Height), 10);
                Region old = Region;
                try { Region = new Region(path); }
                finally { path.Dispose(); }
                if (old != null) old.Dispose();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                hover = false;
                pressed = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                pressed = true;
                Invalidate();
                base.OnMouseDown(e);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                pressed = false;
                Invalidate();
                base.OnMouseUp(e);
            }

            protected override void OnGotFocus(EventArgs e)
            {
                Invalidate();
                base.OnGotFocus(e);
            }

            protected override void OnLostFocus(EventArgs e)
            {
                Invalidate();
                base.OnLostFocus(e);
            }

            protected void DrawPill(Graphics g, Color fill, Color border)
            {
                var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = RoundedRect(bounds, 10))
                {
                    using (var brush = new SolidBrush(fill))
                        g.FillPath(brush, path);
                    using (var pen = new Pen(border, 1F))
                        g.DrawPath(pen, path);
                }

                if (Focused)
                {
                    var focus = new Rectangle(3, 3, Width - 7, Height - 7);
                    using (GraphicsPath path = RoundedRect(focus, 8))
                    using (var pen = new Pen(Color.FromArgb(167, 139, 250), 1F))
                        g.DrawPath(pen, path);
                }
            }

            protected static GraphicsPath RoundedRect(Rectangle bounds, int radius)
            {
                int diameter = radius * 2;
                var path = new GraphicsPath();
                path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter,
                    diameter, diameter, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - diameter,
                    diameter, diameter, 90, 90);
                path.CloseFigure();
                return path;
            }
        }

        private sealed class StreamStopButton : StreamPillButton
        {
            public StreamStopButton()
                : this("Stop chiaki", "Stop chiaki",
                       "Stop chiaki and disconnect from the PlayStation 5.")
            {
            }

            public StreamStopButton(string text, string accessibleName, string description)
            {
                Text = text;
                Size = new Size(148, 38);
                BackColor = Color.FromArgb(30, 20, 24);
                ForeColor = Color.FromArgb(240, 218, 222);
                AccessibleName = accessibleName;
                AccessibleDescription = description;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color fill = pressed
                    ? Color.FromArgb(74, 26, 33)
                    : hover ? Color.FromArgb(58, 23, 29) : Color.FromArgb(30, 20, 24);
                Color border = hover || pressed
                    ? Color.FromArgb(238, 88, 106)
                    : Color.FromArgb(118, 70, 80);
                DrawPill(g, fill, border);

                int iconSize = 10;
                int iconX = 16;
                int iconY = (Height - iconSize) / 2;
                using (var brush = new SolidBrush(hover
                    ? Color.FromArgb(255, 92, 110)
                    : Color.FromArgb(214, 66, 84)))
                    g.FillRectangle(brush, iconX, iconY, iconSize, iconSize);

                var textRect = new Rectangle(iconX + iconSize + 9, 0,
                    Width - iconX - iconSize - 9 - 12, Height);
                TextRenderer.DrawText(g, Text, Font, textRect,
                    hover ? Color.White : Color.FromArgb(240, 218, 222),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }

        private sealed class StreamActionButton : StreamPillButton
        {
            private const int IconSize = 14;
            private const int LeftPad = 14;
            private const int IconGap = 10;
            private const int RightPad = 16;

            public StreamActionButton(string text, string accessibleName, string description)
            {
                Height = 38;
                BackColor = Color.FromArgb(20, 23, 32);
                ForeColor = Color.FromArgb(226, 230, 242);
                AccessibleName = accessibleName;
                AccessibleDescription = description;
                Text = text;
            }

            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                UpdateWidth();
            }

            private void UpdateWidth()
            {
                var measured = TextRenderer.MeasureText(Text, Font, new Size(800, 64),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                Width = Math.Max(148, LeftPad + IconSize + IconGap + measured.Width + RightPad + 4);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color fill = pressed
                    ? Color.FromArgb(38, 43, 66)
                    : hover ? Color.FromArgb(30, 34, 52) : Color.FromArgb(20, 23, 32);
                Color border = hover || pressed
                    ? Color.FromArgb(167, 139, 250)
                    : Color.FromArgb(86, 80, 126);
                DrawPill(g, fill, border);

                int iconX = LeftPad;
                int iconY = (Height - IconSize) / 2;
                Color iconColor = hover || pressed
                    ? Color.FromArgb(214, 200, 255)
                    : Color.FromArgb(167, 139, 250);
                using (var pen = new Pen(iconColor, 1.4F))
                {
                    g.DrawRectangle(pen, iconX, iconY + 3, IconSize - 5, IconSize - 5);
                    g.DrawLine(pen, iconX + 4, iconY + 9, iconX + IconSize - 1, iconY);
                    g.DrawLine(pen, iconX + 8, iconY, iconX + IconSize - 1, iconY);
                    g.DrawLine(pen, iconX + IconSize - 1, iconY, iconX + IconSize - 1, iconY + 5);
                }

                var textRect = new Rectangle(LeftPad + IconSize + IconGap, 0,
                    Width - LeftPad - IconSize - IconGap - RightPad, Height);
                TextRenderer.DrawText(g, Text, Font, textRect,
                    hover ? Color.White : Color.FromArgb(226, 230, 242),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }

        private sealed class StopStreamDialog : Form
        {
            private const int WM_NCHITTEST = 0x0084;
            private const int HTCAPTION = 2;
            private const int CS_DROPSHADOW = 0x00020000;

            private readonly Font eyebrowFont;
            private readonly Font titleFont;
            private readonly Font bodyFont;
            private readonly Font noteFont;
            private readonly StopDialogButton keepButton;
            private readonly StopDialogButton stopButton;
            private float uiScale = 1F;

            public StopStreamDialog()
            {
                Text = "Stop chiaki";
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                ControlBox = false;
                MinimizeBox = false;
                MaximizeBox = false;
                KeyPreview = true;
                BackColor = Color.FromArgb(16, 16, 23);
                ForeColor = TextMain;
                AutoScaleMode = AutoScaleMode.None;
                DoubleBuffered = true;
                AccessibleName = "Stop chiaki confirmation";
                SetStyle(ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw, true);

                eyebrowFont = new Font("Segoe UI Semibold", 8F);
                titleFont = new Font("Segoe UI Semibold", 16F);
                bodyFont = new Font("Segoe UI", 9.5F);
                noteFont = new Font("Segoe UI", 8.5F);

                stopButton = new StopDialogButton("Stop chiaki", true);
                stopButton.DialogResult = DialogResult.OK;
                stopButton.TabIndex = 1;
                Controls.Add(stopButton);

                keepButton = new StopDialogButton("Keep running", false);
                keepButton.DialogResult = DialogResult.Cancel;
                keepButton.TabIndex = 0;
                Controls.Add(keepButton);

                CancelButton = keepButton;
                AcceptButton = keepButton;
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ClassStyle |= CS_DROPSHADOW;
                    return cp;
                }
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                // Let the borderless dialog be dragged anywhere outside its buttons.
                if (m.Msg == WM_NCHITTEST && m.Result == (IntPtr)1)
                    m.Result = (IntPtr)HTCAPTION;
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                keepButton.Focus();
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                UpdateRegion();
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);

                using (Graphics g = CreateGraphics())
                    uiScale = g.DpiX / 96F;

                ClientSize = new Size(Px(480, uiScale), Px(242, uiScale));
                stopButton.Size = new Size(Px(124, uiScale), Px(36, uiScale));
                keepButton.Size = new Size(Px(112, uiScale), Px(36, uiScale));

                int pad = Px(24, uiScale);
                int top = Px(182, uiScale);
                stopButton.Location = new Point(ClientSize.Width - pad - stopButton.Width, top);
                keepButton.Location = new Point(
                    stopButton.Left - Px(10, uiScale) - keepButton.Width, top);

                UpdateRegion();
            }

            private void UpdateRegion()
            {
                if (Width <= 0 || Height <= 0) return;
                GraphicsPath path = RoundedRect(
                    new Rectangle(0, 0, Width, Height), Px(14, uiScale));
                Region old = Region;
                try { Region = new Region(path); }
                finally { path.Dispose(); }
                if (old != null) old.Dispose();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float scale = uiScale;
                int pad = Px(24, scale);
                int iconSize = Px(42, scale);
                int iconX = pad;
                int iconY = Px(26, scale);
                int textX = iconX + iconSize + Px(14, scale);
                int textWidth = Width - textX - pad;

                g.Clear(BackColor);
                using (var wash = new LinearGradientBrush(
                    new Rectangle(0, 0, Width, Px(124, scale)),
                    Color.FromArgb(30, 26, 46), BackColor, 90F))
                    g.FillRectangle(wash, 0, 0, Width, Px(124, scale));

                using (var accent = new LinearGradientBrush(
                    new Rectangle(0, 0, Width, Px(3, scale)),
                    Color.Transparent, Color.Transparent, 0F))
                {
                    accent.InterpolationColors = new ColorBlend
                    {
                        Colors = new[]
                        {
                            Color.FromArgb(0, 167, 139, 250),
                            Color.FromArgb(190, 167, 139, 250),
                            Color.FromArgb(190, 129, 104, 220),
                            Color.FromArgb(0, 129, 104, 220)
                        },
                        Positions = new[] { 0F, 0.22F, 0.78F, 1F }
                    };
                    g.FillRectangle(accent, 0, 0, Width, Px(2, scale));
                }

                var borderBounds = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = RoundedRect(borderBounds, Px(14, scale)))
                {
                    using (var pen = new Pen(Color.FromArgb(62, 54, 86), 1F))
                        g.DrawPath(pen, path);
                }

                var iconRect = new Rectangle(iconX, iconY, iconSize, iconSize);
                using (GraphicsPath path = RoundedRect(iconRect, Px(11, scale)))
                {
                    using (var brush = new SolidBrush(Color.FromArgb(46, 20, 27)))
                        g.FillPath(brush, path);
                    using (var pen = new Pen(Color.FromArgb(160, 68, 84), 1F))
                        g.DrawPath(pen, path);
                }

                int stopSize = Px(12, scale);
                using (var brush = new SolidBrush(Color.FromArgb(230, 72, 90)))
                    g.FillRectangle(brush,
                        iconX + (iconSize - stopSize) / 2,
                        iconY + (iconSize - stopSize) / 2,
                        stopSize, stopSize);

                TextRenderer.DrawText(g, "CHIAKI CONTROL", eyebrowFont,
                    new Point(textX, Px(19, scale)), AccentSoft,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

                TextRenderer.DrawText(g, "Stop chiaki?", titleFont,
                    new Rectangle(textX, Px(34, scale), textWidth, Px(32, scale)),
                    TextMain, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis);

                TextRenderer.DrawText(g,
                    "This disconnects from your PS5. chiaki will close, and the keyboard and mouse mapping will stop.",
                    bodyFont, new Rectangle(textX, Px(74, scale), textWidth, Px(54, scale)),
                    Color.FromArgb(176, 181, 196),
                    TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);

                TextRenderer.DrawText(g,
                    "You can launch chiki again whenever you are ready.",
                    noteFont, new Rectangle(textX, Px(134, scale), textWidth, Px(16, scale)),
                    Color.FromArgb(124, 130, 146),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis);

                using (var pen = new Pen(Color.FromArgb(38, 40, 52), 1F))
                    g.DrawLine(pen, pad, Px(164, scale), Width - pad, Px(164, scale));
            }

            private static int Px(int value, float scale)
            {
                return (int)Math.Round(value * scale);
            }

            private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
            {
                int diameter = radius * 2;
                var path = new GraphicsPath();
                path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter,
                    diameter, diameter, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - diameter,
                    diameter, diameter, 90, 90);
                path.CloseFigure();
                return path;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    eyebrowFont.Dispose();
                    titleFont.Dispose();
                    bodyFont.Dispose();
                    noteFont.Dispose();
                }
                base.Dispose(disposing);
            }
        }

        private sealed class StopDialogButton : Button
        {
            private readonly bool danger;
            private bool hover;
            private bool pressed;

            public StopDialogButton(string text, bool danger)
            {
                this.danger = danger;
                Text = text;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                BackColor = danger ? Color.FromArgb(96, 30, 40) : Color.FromArgb(25, 27, 35);
                ForeColor = danger ? Color.FromArgb(255, 224, 228) : TextMain;
                Font = new Font("Segoe UI Semibold", 9.5F);
                Cursor = Cursors.Hand;
                TabStop = true;
                UseVisualStyleBackColor = false;
                SetStyle(ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw |
                    ControlStyles.Selectable, true);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                UpdateRegion();
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                UpdateRegion();
            }

            private void UpdateRegion()
            {
                if (Width <= 0 || Height <= 0) return;
                GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width, Height), 9);
                Region old = Region;
                try { Region = new Region(path); }
                finally { path.Dispose(); }
                if (old != null) old.Dispose();
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                hover = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                hover = false;
                pressed = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                pressed = true;
                Invalidate();
                base.OnMouseDown(e);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                pressed = false;
                Invalidate();
                base.OnMouseUp(e);
            }

            protected override void OnGotFocus(EventArgs e)
            {
                Invalidate();
                base.OnGotFocus(e);
            }

            protected override void OnLostFocus(EventArgs e)
            {
                Invalidate();
                base.OnLostFocus(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color fill;
                Color border;
                Color text;
                if (danger)
                {
                    fill = pressed ? Color.FromArgb(78, 24, 33)
                        : hover ? Color.FromArgb(130, 37, 50) : Color.FromArgb(96, 30, 40);
                    border = hover || pressed
                        ? Color.FromArgb(244, 96, 114) : Color.FromArgb(186, 62, 80);
                    text = Color.FromArgb(255, 232, 235);
                }
                else
                {
                    fill = pressed ? Color.FromArgb(20, 22, 29)
                        : hover ? Color.FromArgb(33, 36, 46) : Color.FromArgb(25, 27, 35);
                    border = hover || pressed
                        ? Color.FromArgb(92, 98, 120) : Color.FromArgb(56, 60, 75);
                    text = TextMain;
                }

                var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = RoundedRect(bounds, 9))
                {
                    using (var brush = new SolidBrush(fill))
                        g.FillPath(brush, path);
                    using (var pen = new Pen(border, 1F))
                        g.DrawPath(pen, path);
                }

                if (Focused)
                {
                    var focus = new Rectangle(3, 3, Width - 7, Height - 7);
                    using (GraphicsPath path = RoundedRect(focus, 7))
                    using (var pen = new Pen(Color.FromArgb(167, 139, 250), 1F))
                        g.DrawPath(pen, path);
                }

                if (danger)
                {
                    float scale = g.DpiX / 96F;
                    int stopSize = (int)Math.Round(9 * scale);
                    int stopX = (int)Math.Round(15 * scale);
                    int stopY = (Height - stopSize) / 2;
                    using (var brush = new SolidBrush(hover
                        ? Color.FromArgb(255, 112, 128)
                        : Color.FromArgb(238, 92, 108)))
                        g.FillRectangle(brush, stopX, stopY, stopSize, stopSize);

                    var textRect = new Rectangle(
                        stopX + stopSize + (int)Math.Round(8 * scale), 0,
                        Width - stopX - stopSize - (int)Math.Round(24 * scale), Height);
                    TextRenderer.DrawText(g, Text, Font, textRect, text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPadding);
                }
            }

            private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
            {
                int diameter = radius * 2;
                var path = new GraphicsPath();
                path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter,
                    diameter, diameter, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - diameter,
                    diameter, diameter, 90, 90);
                path.CloseFigure();
                return path;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) Font.Dispose();
                base.Dispose(disposing);
            }
        }

        private sealed class BufferedPanel : Panel
        {
            public BufferedPanel()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw, true);
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.Style |= 0x02000000; // WS_CLIPCHILDREN
                    return cp;
                }
            }
        }

        private sealed class NavButton : Button
        {
            private bool active;
            private bool hover;

            public NavButton(string text)
            {
                Text = text;
                Width = 100;
                Height = 38;
                Margin = new Padding(2, 0, 2, 0);
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                FlatAppearance.MouseOverBackColor = Color.Transparent;
                FlatAppearance.MouseDownBackColor = Color.Transparent;
                BackColor = Color.Transparent;
                ForeColor = TextMuted;
                Font = new Font("Segoe UI Semibold", 9.5F);
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            public bool Active
            {
                get { return active; }
                set
                {
                    if (active == value) return;
                    active = value;
                    Invalidate();
                }
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                hover = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                hover = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Bar);

                if (active)
                {
                    using (var brush = new SolidBrush(Color.FromArgb(30, 34, 48)))
                        g.FillRectangle(brush, 2, 4, Width - 4, Height - 8);
                }
                else if (hover)
                {
                    using (var brush = new SolidBrush(Color.FromArgb(22, 25, 33)))
                        g.FillRectangle(brush, 2, 4, Width - 4, Height - 8);
                }

                Color color = active ? TextMain : (hover ? Color.FromArgb(210, 214, 224) : TextMuted);
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                if (active)
                {
                    using (var pen = new Pen(Accent, 2F))
                        g.DrawLine(pen, 12, Height - 3, Width - 12, Height - 3);
                }
            }
        }
    }
}
