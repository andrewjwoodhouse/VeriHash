using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;
using VeriHash.UI;

namespace VeriHash
{
    public partial class Form1 : Form
    {
        private System.Timers.Timer? scanTimer;
        private System.Timers.Timer? realtimeDebounceTimer;
        private FileSystemWatcher? fileWatcher;
        private System.Windows.Forms.Timer? countdownTimer;
        private readonly SemaphoreSlim _scanLock = new(1, 1);
        private CancellationTokenSource? _scanCts;

        private Dictionary<string, string> previousHashes = new(StringComparer.OrdinalIgnoreCase);
        private bool _isMonitoring = false;
        private bool _allowExit = false;
        private bool isFirstScan = true;
        private bool _hasLoggedMonitoredFiles = false;
        private int lastFileCount = 0;
        private DateTime? lastScanTime;
        private DateTime? nextScanTime;

        // Win32 API declarations for disabling Close button while scanning
        [DllImport("user32.dll")]
        private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

        [DllImport("user32.dll")]
        private static extern bool EnableMenuItem(IntPtr hMenu, uint uIDEnableItem, uint uEnable);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private const uint SC_CLOSE = 0xF060;
        private const uint MF_BYCOMMAND = 0x00000000;
        private const uint MF_ENABLED = 0x00000000;
        private const uint MF_GRAYED = 0x00000001;

        private NotifyIcon? trayIcon;
        private ContextMenuStrip? trayMenu;
        private ToolStripMenuItem? _trayStatusMenuItem;
        private ToolStripMenuItem? _trayToggleMonitorItem;
        private Icon? _trayIconIdle;
        private Icon? _trayIconMonitoring;
        private Icon? _trayIconAlert;
        private bool _hasUnreadTrayAlert = false;
        private readonly ToolTip _toolTip = new();

        // Header controls
        private TableLayoutPanel _headerPanel = null!;
        private Label _lblAppTitle = null!;
        private FluentBadge _badgeHeaderStatus = null!;
        private FluentButton _btnVerifyFile = null!;
        private FluentButton _btnSettings = null!;
        private FluentButton _btnNotifications = null!;
        private FluentButton _btnOpenLogTop = null!;
        private FluentButton _btnAbout = null!;
        private FluentButton _btnExit = null!;

        // Hero control card
        private FluentCard _heroCard = null!;
        private FluentProgressBar _scanProgressBar = null!;
        private Label _lblHeroTitle = null!;
        private Label _lblHeroSubtitle = null!;
        private FluentButton _btnScanNow = null!;
        private FluentButton bStart = null!;
        private FluentButton bStop = null!;

        // Config bento cards
        private TableLayoutPanel _bentoLayout = null!;
        private FluentCard _profileCard = null!;
        private FluentCard _pathsCard = null!;
        private Label _lblProfileHeader = null!;
        private Label _lblPathsHeader = null!;
        private FluentButton _btnOpenFolder = null!;
        private FluentButton _btnEditPaths = null!;
        private FluentBadge _badgeHashType = null!;
        private Label _lblScanFreqValue = null!;
        private Label _lblOutputFormatValue = null!;
        private Label _lblSubfoldersValue = null!;
        private FluentBadge _badgeNotificationStatus = null!;

        private TextBox txtMonFolder = null!;
        private TextBox txtOutputFile = null!;
        private TextBox txtLogfile = null!;

        // Activity log card
        private FluentCard _activityCard = null!;
        private Label _lblActivityHeader = null!;
        private FluentBadge _badgeLastResult = null!;
        private FluentButton _btnClearActivity = null!;
        private FluentButton _btnExportReport = null!;
        private FluentButton _btnOpenLogBottom = null!;
        private FluentCard _consoleContainer = null!;
        private RichTextBox txtAlert = null!;

        // Footer status bar
        private TableLayoutPanel _footerPanel = null!;
        private Label _lblFooterStatus = null!;
        private Label _lblFooterHint = null!;

        // Track labels that need theme refresh
        private readonly List<Label> _primaryLabels = new();
        private readonly List<Label> _secondaryLabels = new();

        public Form1()
        {
            InitializeComponent();
            DoubleBuffered = true;
            KeyPreview = true;

            BuildModernUI();
            InitializeTrayIcon();
            InitializeCountdownTimer();
            ApplyTheme();

            Windows11Theme.ThemeChanged += OnThemeChanged;
        }

        private void InitializeCountdownTimer()
        {
            countdownTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            countdownTimer.Tick += (_, _) => UpdateCountdownStatus();
        }

        private void UpdateCountdownStatus()
        {
            if (!_isMonitoring)
                return;

            string lastText = lastScanTime.HasValue
                ? $"Last verified at {lastScanTime.Value:HH:mm:ss} ({lastFileCount} files)"
                : "Running initial scan...";

            if (Globals.enableRealtimeWatch)
            {
                _lblFooterStatus.Text = $"{lastText}  •  Real-time watch active";
                return;
            }

            if (scanTimer == null || !scanTimer.Enabled || !nextScanTime.HasValue)
                return;

            var remaining = nextScanTime.Value - DateTime.Now;
            if (remaining < TimeSpan.Zero)
                remaining = TimeSpan.Zero;

            string countdownText = remaining.TotalHours >= 1
                ? $"{(int)remaining.TotalHours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}"
                : $"{remaining.Minutes:D2}:{remaining.Seconds:D2}";

            _lblFooterStatus.Text = $"{lastText}  •  Next scan in {countdownText}";
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
                Invoke(ApplyTheme);
            else
                ApplyTheme();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Windows11Theme.ApplyWindowChrome(this);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Oemcomma)
            {
                OpenSettingsDialog();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F5 && _btnScanNow.Enabled)
            {
                _ = TriggerManualScanAsync();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.Q)
            {
                RequestExit();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        private int DpiScale(int px) => (int)Math.Round(px * (DeviceDpi / 96f));

        private void BuildModernUI()
        {
            SuspendLayout();

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // 1. Top Command Bar
            _headerPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(20), DpiScale(12), DpiScale(20), DpiScale(10))
            };
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _headerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var brandFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            var iconBox = new PictureBox
            {
                Image = Properties.Resources.verihash,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(DpiScale(32), DpiScale(32)),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, DpiScale(10), 0),
                BackColor = Color.Transparent
            };

            _lblAppTitle = CreateLabel("VeriHash", Windows11Theme.Title, isPrimary: true);
            _lblAppTitle.Anchor = AnchorStyles.Left;
            _lblAppTitle.Margin = new Padding(0, 0, DpiScale(12), 0);

            _badgeHeaderStatus = new FluentBadge
            {
                Text = "Idle",
                Tone = FluentBadgeTone.Neutral,
                ShowDot = true,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };
            _badgeHeaderStatus.Click += (_, _) =>
            {
                if (!_isMonitoring && string.Equals(_badgeHeaderStatus.Text, "Setup Required", StringComparison.Ordinal))
                    OpenSettingsDialog();
            };

            brandFlow.Controls.Add(iconBox);
            brandFlow.Controls.Add(_lblAppTitle);
            brandFlow.Controls.Add(_badgeHeaderStatus);

            var navFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            int btnHeight = DpiScale(34);

            _btnVerifyFile = new FluentButton
            {
                Text = "Verify File",
                Variant = FluentButtonVariant.Subtle,
                Margin = new Padding(0, 0, DpiScale(4), 0)
            };
            _btnVerifyFile.FitToText(minHeight: btnHeight);
            _btnVerifyFile.Click += (_, _) => OpenVerifyFileDialog();
            _toolTip.SetToolTip(_btnVerifyFile, "Compute and verify BLAKE3, SHA-3, SHA-2, and SHA-1 checksums for any file");

            _btnSettings = new FluentButton
            {
                Text = "Settings",
                Variant = FluentButtonVariant.Subtle,
                Margin = new Padding(0, 0, DpiScale(4), 0)
            };
            _btnSettings.FitToText(minHeight: btnHeight);
            _btnSettings.Click += (_, _) => OpenSettingsDialog();
            _toolTip.SetToolTip(_btnSettings, "Open Settings (Ctrl+,)");

            _btnNotifications = new FluentButton
            {
                Text = "Notifications",
                Variant = FluentButtonVariant.Subtle,
                Margin = new Padding(0, 0, DpiScale(4), 0)
            };
            _btnNotifications.FitToText(minHeight: btnHeight);
            _btnNotifications.Click += (_, _) => OpenNotificationsDialog();

            _btnOpenLogTop = new FluentButton
            {
                Text = "Log",
                Variant = FluentButtonVariant.Subtle,
                Margin = new Padding(0, 0, DpiScale(4), 0)
            };
            _btnOpenLogTop.FitToText(minHeight: btnHeight);
            _btnOpenLogTop.Click += (_, _) => OpenLogFile();

            _btnAbout = new FluentButton
            {
                Text = "About",
                Variant = FluentButtonVariant.Subtle,
                Margin = new Padding(0, 0, DpiScale(4), 0)
            };
            _btnAbout.FitToText(minHeight: btnHeight);
            _btnAbout.Click += (_, _) => OpenAboutDialog();

            _btnExit = new FluentButton
            {
                Text = "Exit",
                Variant = FluentButtonVariant.Subtle,
                Margin = Padding.Empty
            };
            _btnExit.FitToText(minHeight: btnHeight);
            _btnExit.Click += (_, _) => RequestExit();
            _toolTip.SetToolTip(_btnExit, "Exit VeriHash (Ctrl+Q)");

            navFlow.Controls.AddRange(new Control[]
            {
                _btnVerifyFile, _btnSettings, _btnNotifications, _btnOpenLogTop, _btnAbout, _btnExit
            });

            _headerPanel.Controls.Add(brandFlow, 0, 0);
            _headerPanel.Controls.Add(navFlow, 1, 0);

            // 2. Main Content Layout
            var contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(20), DpiScale(2), DpiScale(20), DpiScale(14)),
                BackColor = Color.Transparent
            };
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // 2a. Hero Monitoring Control Card
            _heroCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, DpiScale(12)),
                Padding = new Padding(DpiScale(20), DpiScale(16), DpiScale(20), DpiScale(16))
            };

            var heroOuter = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            heroOuter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            heroOuter.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            heroOuter.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _scanProgressBar = new FluentProgressBar
            {
                Dock = DockStyle.Fill,
                Height = DpiScale(4),
                MinimumSize = new Size(0, DpiScale(4)),
                Margin = new Padding(0, 0, 0, DpiScale(10)),
                Visible = false,
                IsRunning = false
            };

            var heroInner = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            heroInner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            heroInner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            heroInner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var heroTextLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 0, DpiScale(16), 0),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            int subtitleHeight = TextRenderer.MeasureText("Ag", Windows11Theme.Body).Height + DpiScale(4);
            heroTextLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            heroTextLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            heroTextLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, subtitleHeight));

            _lblHeroTitle = CreateLabel("Ready to Monitor", Windows11Theme.Subtitle, isPrimary: true);
            _lblHeroTitle.Margin = new Padding(0, 0, 0, DpiScale(4));

            _lblHeroSubtitle = CreateLabel("Configure a folder and click Start Monitoring to begin integrity checks.", Windows11Theme.Body, isPrimary: false);
            _lblHeroSubtitle.AutoSize = false;
            _lblHeroSubtitle.AutoEllipsis = true;
            _lblHeroSubtitle.Dock = DockStyle.Fill;
            _lblHeroSubtitle.Height = subtitleHeight;
            _lblHeroSubtitle.MinimumSize = new Size(0, subtitleHeight);
            _lblHeroSubtitle.Margin = Padding.Empty;

            heroTextLayout.Controls.Add(_lblHeroTitle, 0, 0);
            heroTextLayout.Controls.Add(_lblHeroSubtitle, 0, 1);

            var heroButtonsPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            int heroBtnHeight = DpiScale(38);

            _btnScanNow = new FluentButton
            {
                Text = "Scan Now",
                Variant = FluentButtonVariant.Secondary,
                HorizontalPadding = DpiScale(14),
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            _btnScanNow.FitToText(minWidth: DpiScale(98), minHeight: heroBtnHeight);
            _btnScanNow.Click += async (_, _) => await TriggerManualScanAsync();
            _toolTip.SetToolTip(_btnScanNow, "Run an immediate integrity check (F5)");

            bStart = new FluentButton
            {
                Text = "Start Monitoring",
                Variant = FluentButtonVariant.Primary,
                HorizontalPadding = DpiScale(16),
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            bStart.FitToText(minWidth: DpiScale(146), minHeight: heroBtnHeight);
            bStart.Click += bStart_Click;

            bStop = new FluentButton
            {
                Text = "Stop",
                Variant = FluentButtonVariant.Danger,
                HorizontalPadding = DpiScale(16),
                Enabled = false,
                Margin = Padding.Empty
            };
            bStop.FitToText(minWidth: DpiScale(82), minHeight: heroBtnHeight);
            bStop.Click += bStop_Click_1;

            heroButtonsPanel.Controls.Add(_btnScanNow);
            heroButtonsPanel.Controls.Add(bStart);
            heroButtonsPanel.Controls.Add(bStop);

            heroInner.Controls.Add(heroTextLayout, 0, 0);
            heroInner.Controls.Add(heroButtonsPanel, 1, 0);

            heroOuter.Controls.Add(_scanProgressBar, 0, 0);
            heroOuter.Controls.Add(heroInner, 0, 1);

            _heroCard.Controls.Add(heroOuter);

            // 2b. Bento Row (Scan Profile + Monitored Paths)
            _bentoLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, DpiScale(12)),
                Padding = Padding.Empty
            };
            _bentoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            _bentoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
            _bentoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Left Card: Scan Profile
            _profileCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, DpiScale(6), 0),
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(14))
            };

            var profileOuter = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            profileOuter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            profileOuter.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            profileOuter.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _lblProfileHeader = CreateLabel("Scan Profile", Windows11Theme.BodyStrong, isPrimary: true);
            _lblProfileHeader.Margin = new Padding(0, 0, 0, DpiScale(8));

            var profileGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 5,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            profileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            profileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 5; r++)
                profileGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _badgeHashType = new FluentBadge
            {
                Text = "SHA512",
                Tone = FluentBadgeTone.Accent,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, DpiScale(2), 0, DpiScale(2))
            };

            _lblScanFreqValue = CreateLabel("Every 10 min (600s)", Windows11Theme.BodyStrong, isPrimary: true);
            _lblScanFreqValue.Anchor = AnchorStyles.Left;
            _lblScanFreqValue.Margin = new Padding(0, DpiScale(4), 0, DpiScale(4));

            _lblOutputFormatValue = CreateLabel("JSON", Windows11Theme.BodyStrong, isPrimary: true);
            _lblOutputFormatValue.Anchor = AnchorStyles.Left;
            _lblOutputFormatValue.Margin = new Padding(0, DpiScale(4), 0, DpiScale(4));

            _lblSubfoldersValue = CreateLabel("Top-level only", Windows11Theme.BodyStrong, isPrimary: true);
            _lblSubfoldersValue.Anchor = AnchorStyles.Left;
            _lblSubfoldersValue.Margin = new Padding(0, DpiScale(4), 0, DpiScale(4));

            _badgeNotificationStatus = new FluentBadge
            {
                Text = "Disabled",
                Tone = FluentBadgeTone.Neutral,
                ShowDot = true,
                Anchor = AnchorStyles.Left,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, DpiScale(2), 0, DpiScale(2))
            };
            _badgeNotificationStatus.Click += (_, _) => OpenNotificationsDialog();
            _toolTip.SetToolTip(_badgeNotificationStatus, "Click to configure notifications & webhooks");

            AddMetricRow(profileGrid, 0, "Hash Algorithm", _badgeHashType);
            AddMetricRow(profileGrid, 1, "Monitoring Mode", _lblScanFreqValue);
            AddMetricRow(profileGrid, 2, "Output Format", _lblOutputFormatValue);
            AddMetricRow(profileGrid, 3, "Scan Scope", _lblSubfoldersValue);
            AddMetricRow(profileGrid, 4, "Notifications", _badgeNotificationStatus);

            profileOuter.Controls.Add(_lblProfileHeader, 0, 0);
            profileOuter.Controls.Add(profileGrid, 0, 1);
            _profileCard.Controls.Add(profileOuter);

            // Right Card: Monitored Paths
            _pathsCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(DpiScale(6), 0, 0, 0),
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(14))
            };

            var pathsOuter = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            pathsOuter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            pathsOuter.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pathsOuter.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var pathsHeaderRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, DpiScale(8)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            pathsHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            pathsHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathsHeaderRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _lblPathsHeader = CreateLabel("Monitored Paths", Windows11Theme.BodyStrong, isPrimary: true);
            _lblPathsHeader.Anchor = AnchorStyles.Left;

            var pathsActionsFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            _btnOpenFolder = new FluentButton
            {
                Text = "Open Folder",
                Variant = FluentButtonVariant.Subtle,
                Font = Windows11Theme.CaptionStrong,
                HorizontalPadding = DpiScale(10),
                VerticalPadding = DpiScale(4),
                Margin = new Padding(0, 0, DpiScale(4), 0)
            };
            _btnOpenFolder.FitToText(minHeight: DpiScale(26));
            _btnOpenFolder.Click += (_, _) => OpenMonitoredFolder();

            _btnEditPaths = new FluentButton
            {
                Text = "Change...",
                Variant = FluentButtonVariant.Subtle,
                Font = Windows11Theme.CaptionStrong,
                HorizontalPadding = DpiScale(10),
                VerticalPadding = DpiScale(4),
                Margin = Padding.Empty
            };
            _btnEditPaths.FitToText(minHeight: DpiScale(26));
            _btnEditPaths.Click += (_, _) => OpenSettingsDialog();

            pathsActionsFlow.Controls.Add(_btnOpenFolder);
            pathsActionsFlow.Controls.Add(_btnEditPaths);

            pathsHeaderRow.Controls.Add(_lblPathsHeader, 0, 0);
            pathsHeaderRow.Controls.Add(pathsActionsFlow, 1, 0);

            var pathsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            pathsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 3; r++)
                pathsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            txtMonFolder = CreateReadOnlyPathBox();
            txtOutputFile = CreateReadOnlyPathBox();
            txtLogfile = CreateReadOnlyPathBox();

            AddPathRow(pathsGrid, 0, "Folder", txtMonFolder);
            AddPathRow(pathsGrid, 1, "Hash Output", txtOutputFile);
            AddPathRow(pathsGrid, 2, "Log File", txtLogfile);

            pathsOuter.Controls.Add(pathsHeaderRow, 0, 0);
            pathsOuter.Controls.Add(pathsGrid, 0, 1);
            _pathsCard.Controls.Add(pathsOuter);

            _bentoLayout.Controls.Add(_profileCard, 0, 0);
            _bentoLayout.Controls.Add(_pathsCard, 1, 0);

            // 2c. Activity & Alerts Card
            _activityCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(16))
            };

            var activityLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            activityLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            activityLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            activityLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var activityHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, DpiScale(10)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            activityHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            activityHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            activityHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var activityTitleFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            _lblActivityHeader = CreateLabel("Activity & Alerts", Windows11Theme.BodyStrong, isPrimary: true);
            _lblActivityHeader.Anchor = AnchorStyles.Left;
            _lblActivityHeader.Margin = new Padding(0, 0, DpiScale(10), 0);

            _badgeLastResult = new FluentBadge
            {
                Text = "Waiting for scan",
                Tone = FluentBadgeTone.Neutral,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };

            activityTitleFlow.Controls.Add(_lblActivityHeader);
            activityTitleFlow.Controls.Add(_badgeLastResult);

            var activityActions = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            int smallBtnHeight = DpiScale(28);
            _btnClearActivity = new FluentButton
            {
                Text = "Clear View",
                Variant = FluentButtonVariant.Subtle,
                Font = Windows11Theme.CaptionStrong,
                HorizontalPadding = DpiScale(10),
                VerticalPadding = DpiScale(4),
                Margin = new Padding(0, 0, DpiScale(6), 0)
            };
            _btnClearActivity.FitToText(minHeight: smallBtnHeight);
            _btnClearActivity.Click += (_, _) =>
            {
                txtAlert.Clear();
                AppendConsoleLine("Activity view cleared.", ConsoleLevel.Muted);
            };

            _btnExportReport = new FluentButton
            {
                Text = "Export Report",
                Variant = FluentButtonVariant.Subtle,
                Font = Windows11Theme.CaptionStrong,
                HorizontalPadding = DpiScale(10),
                VerticalPadding = DpiScale(4),
                Margin = new Padding(0, 0, DpiScale(6), 0)
            };
            _btnExportReport.FitToText(minHeight: smallBtnHeight);
            _btnExportReport.Click += (_, _) => ExportActivityReport();

            _btnOpenLogBottom = new FluentButton
            {
                Text = "Open Log File",
                Variant = FluentButtonVariant.Secondary,
                Font = Windows11Theme.CaptionStrong,
                HorizontalPadding = DpiScale(12),
                VerticalPadding = DpiScale(4),
                Margin = Padding.Empty
            };
            _btnOpenLogBottom.FitToText(minHeight: smallBtnHeight);
            _btnOpenLogBottom.Click += (_, _) => OpenLogFile();

            activityActions.Controls.Add(_btnClearActivity);
            activityActions.Controls.Add(_btnExportReport);
            activityActions.Controls.Add(_btnOpenLogBottom);

            activityHeader.Controls.Add(activityTitleFlow, 0, 0);
            activityHeader.Controls.Add(activityActions, 1, 0);

            _consoleContainer = new FluentCard
            {
                Dock = DockStyle.Fill,
                CornerRadius = 6,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(12), DpiScale(10), DpiScale(12), DpiScale(10))
            };

            txtAlert = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                Font = Windows11Theme.Mono,
                DetectUrls = false,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            _consoleContainer.Controls.Add(txtAlert);

            activityLayout.Controls.Add(activityHeader, 0, 0);
            activityLayout.Controls.Add(_consoleContainer, 0, 1);
            _activityCard.Controls.Add(activityLayout);

            contentLayout.Controls.Add(_heroCard, 0, 0);
            contentLayout.Controls.Add(_bentoLayout, 0, 1);
            contentLayout.Controls.Add(_activityCard, 0, 2);

            // 3. Bottom Status Footer
            _footerPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(20), DpiScale(6), DpiScale(20), DpiScale(6))
            };
            _footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _footerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _footerPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(Windows11Theme.Current.SubtleDivider, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
            };

            _lblFooterStatus = CreateLabel("Idle", Windows11Theme.Caption, isPrimary: false);
            _lblFooterStatus.Anchor = AnchorStyles.Left;
            _lblFooterStatus.Margin = Padding.Empty;

            _lblFooterHint = CreateLabel($"VeriHash v{Globals.APP_VERSION}  •  Tray mode enabled", Windows11Theme.Caption, isPrimary: false);
            _lblFooterHint.Anchor = AnchorStyles.Right;
            _lblFooterHint.Margin = new Padding(DpiScale(12), 0, 0, 0);

            _footerPanel.Controls.Add(_lblFooterStatus, 0, 0);
            _footerPanel.Controls.Add(_lblFooterHint, 1, 0);

            rootLayout.Controls.Add(_headerPanel, 0, 0);
            rootLayout.Controls.Add(contentLayout, 0, 1);
            rootLayout.Controls.Add(_footerPanel, 0, 2);

            Controls.Add(rootLayout);

            ResumeLayout(true);
        }

        private Label CreateLabel(string text, Font font, bool isPrimary)
        {
            var lbl = new Label
            {
                AutoSize = true,
                Text = text,
                Font = font,
                BackColor = Color.Transparent
            };
            if (isPrimary)
                _primaryLabels.Add(lbl);
            else
                _secondaryLabels.Add(lbl);
            return lbl;
        }

        private void AddMetricRow(TableLayoutPanel grid, int row, string caption, Control valueControl)
        {
            var lbl = CreateLabel(caption, Windows11Theme.Caption, isPrimary: false);
            lbl.Anchor = AnchorStyles.Left;
            lbl.Margin = new Padding(0, DpiScale(5), DpiScale(16), DpiScale(5));
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(valueControl, 1, row);
        }

        private void AddPathRow(TableLayoutPanel grid, int row, string caption, TextBox box)
        {
            var lbl = CreateLabel(caption, Windows11Theme.Caption, isPrimary: false);
            lbl.Anchor = AnchorStyles.Left;
            lbl.Margin = new Padding(0, DpiScale(7), DpiScale(14), DpiScale(7));
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(box, 1, row);
        }

        private TextBox CreateReadOnlyPathBox()
        {
            return new TextBox
            {
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                Font = Windows11Theme.MonoSmall,
                Dock = DockStyle.Fill,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                TabStop = false,
                Margin = new Padding(0, DpiScale(7), 0, DpiScale(7))
            };
        }

        private void ApplyTheme()
        {
            var palette = Windows11Theme.Current;

            Windows11Theme.ApplyWindowChrome(this);

            BackColor = palette.WindowBackground;
            _headerPanel.BackColor = palette.WindowBackground;
            _footerPanel.BackColor = palette.FooterBackground;

            foreach (var lbl in _primaryLabels)
                lbl.ForeColor = palette.TextPrimary;

            foreach (var lbl in _secondaryLabels)
                lbl.ForeColor = palette.TextSecondary;

            foreach (var tb in new[] { txtMonFolder, txtOutputFile, txtLogfile })
            {
                tb.BackColor = palette.CardBackground;
                tb.ForeColor = palette.TextPrimary;
            }

            _consoleContainer.CustomFillColor = palette.ConsoleBackground;
            _consoleContainer.CustomBorderColor = palette.ConsoleBorder;
            txtAlert.BackColor = palette.ConsoleBackground;
            txtAlert.ForeColor = palette.ConsoleText;

            if (trayMenu != null)
                trayMenu.Renderer = new FluentToolStripRenderer();

            Invalidate(true);
        }

        private enum ScanTrigger
        {
            Initial,
            Scheduled,
            Realtime,
            Manual
        }

        private enum ConsoleLevel
        {
            Info,
            Success,
            Warning,
            Error,
            Muted
        }

        private void AppendMonitoredFolderSummary(string directory, int fileCount)
        {
            AppendConsoleLine($"Monitored folder: {directory} ({fileCount:N0} file(s))", ConsoleLevel.Info);
        }

        private void AppendConsoleLine(string message, ConsoleLevel level = ConsoleLevel.Info)
        {
            if (IsDisposed || txtAlert.IsDisposed) return;

            var palette = Windows11Theme.Current;
            Color msgColor = level switch
            {
                ConsoleLevel.Success => palette.ConsoleSuccess,
                ConsoleLevel.Warning => palette.ConsoleWarning,
                ConsoleLevel.Error => palette.ConsoleError,
                ConsoleLevel.Muted => palette.ConsoleTimestamp,
                _ => palette.ConsoleText
            };

            txtAlert.SelectionStart = txtAlert.TextLength;
            txtAlert.SelectionLength = 0;

            txtAlert.SelectionColor = palette.ConsoleTimestamp;
            txtAlert.AppendText($"[{DateTime.Now:HH:mm:ss}] ");

            txtAlert.SelectionColor = msgColor;
            txtAlert.AppendText(message + Environment.NewLine);

            txtAlert.SelectionStart = txtAlert.TextLength;
            txtAlert.ScrollToCaret();
        }

        private static string FormatFrequency(int seconds)
        {
            return seconds switch
            {
                900 => "Every 15 min",
                3600 => "Every 1 hour",
                21600 => "Every 6 hours",
                86400 => "Every 24 hours",
                < 60 => $"Every {seconds} sec",
                < 3600 => $"Every {seconds / 60} min",
                _ => $"Every {seconds / 3600} hours"
            };
        }

        private void RefreshConfigurationDisplay()
        {
            bool hasConfig = !string.IsNullOrWhiteSpace(Globals.directoryToCheck) &&
                             !string.IsNullOrWhiteSpace(Globals.hashOutputFilename);

            txtMonFolder.Text = string.IsNullOrWhiteSpace(Globals.directoryToCheck) ? "Not configured" : Globals.directoryToCheck;
            txtOutputFile.Text = string.IsNullOrWhiteSpace(Globals.hashOutputFilename) ? "Not configured" : Globals.hashOutputFilename;
            txtLogfile.Text = string.IsNullOrWhiteSpace(Globals.logFilename) ? "Not configured" : Globals.logFilename;

            _toolTip.SetToolTip(txtMonFolder, txtMonFolder.Text);
            _toolTip.SetToolTip(txtOutputFile, txtOutputFile.Text);
            _toolTip.SetToolTip(txtLogfile, txtLogfile.Text);

            _btnOpenFolder.Enabled = !string.IsNullOrWhiteSpace(Globals.directoryToCheck) && Directory.Exists(Globals.directoryToCheck);

            _badgeHashType.Text = GenerateHash.FormatAlgorithmDisplayName(Globals.HASHTYPE);
            _lblScanFreqValue.Text = Globals.enableRealtimeWatch
                ? "Real-time Watch"
                : $"Scheduled ({FormatFrequency(Globals.HashFrequency)})";
            _lblOutputFormatValue.Text = string.IsNullOrWhiteSpace(Globals.hashOutputFormat) ? "JSON" : Globals.hashOutputFormat;
            _lblSubfoldersValue.Text = GenerateHash.FormatSubfolderScope(Globals.includeSubdirectories, Globals.subfolderDepth);

            bool desktopReady = Globals.useNotifications && Globals.useDesktopNotifications;
            bool webhookReady = Globals.useNotifications && Globals.useWebhooks && !string.IsNullOrWhiteSpace(Globals.webhookURL);
            bool grpcReady = Globals.useNotifications && Globals.useGrpc && !string.IsNullOrWhiteSpace(Globals.grpcEndpoint);

            var activeChannels = new List<string>();
            if (desktopReady) activeChannels.Add("Desktop");
            if (webhookReady) activeChannels.Add("Webhook");
            if (grpcReady) activeChannels.Add("gRPC");

            if (activeChannels.Count == 0)
            {
                _badgeNotificationStatus.Text = "Disabled";
                _badgeNotificationStatus.Tone = FluentBadgeTone.Neutral;
            }
            else if (activeChannels.Count == 1)
            {
                _badgeNotificationStatus.Text = activeChannels[0] == "Desktop" ? "Desktop Alerts" : $"{activeChannels[0]} Only";
                _badgeNotificationStatus.Tone = activeChannels[0] == "Desktop" ? FluentBadgeTone.Accent : FluentBadgeTone.Success;
            }
            else
            {
                _badgeNotificationStatus.Text = string.Join(" + ", activeChannels);
                _badgeNotificationStatus.Tone = FluentBadgeTone.Success;
            }

            _btnScanNow.Enabled = hasConfig;

            if (!_isMonitoring)
            {
                bStart.Enabled = hasConfig;
                if (!hasConfig)
                {
                    _badgeHeaderStatus.Text = "Setup Required";
                    _badgeHeaderStatus.Tone = FluentBadgeTone.Warning;
                    _badgeHeaderStatus.Cursor = Cursors.Hand;
                    _toolTip.SetToolTip(_badgeHeaderStatus, "Click to open Settings and configure VeriHash");
                    _lblHeroTitle.Text = "Configuration Required";
                    _lblHeroSubtitle.Text = "Open Settings to choose a folder to monitor, hash output file, and log file.";
                }
                else
                {
                    string modeSummary = Globals.enableRealtimeWatch
                        ? "Mode: Real-time Watch"
                        : $"Mode: Scheduled ({FormatFrequency(Globals.HashFrequency)})";

                    _badgeHeaderStatus.Text = "Idle";
                    _badgeHeaderStatus.Tone = FluentBadgeTone.Neutral;
                    _badgeHeaderStatus.Cursor = Cursors.Default;
                    _toolTip.SetToolTip(_badgeHeaderStatus, string.Empty);
                    _lblHeroTitle.Text = "Ready to Monitor";
                    _lblHeroSubtitle.Text = lastScanTime.HasValue
                        ? $"Last scan at {lastScanTime.Value:HH:mm:ss}  •  {lastFileCount} file(s) checked  •  {modeSummary}"
                        : $"Ready to scan with {GenerateHash.FormatAlgorithmDisplayName(Globals.HASHTYPE)}  •  {modeSummary}";
                }
            }

            _toolTip.SetToolTip(_lblHeroSubtitle, _lblHeroSubtitle.Text);

            string trayMode = (Globals.minimizeToTray || Globals.closeToTray)
                ? "Tray mode enabled"
                : "Standard window mode";
            _lblFooterHint.Text = $"VeriHash v{Globals.APP_VERSION}  •  {trayMode}";

            UpdateTrayStatus();
            UpdateTrayIconVisibility();
            SetCloseButtonEnabled(!_isMonitoring || Globals.closeToTray);
        }

        private void OpenSettingsDialog()
        {
            string? oldDir = Globals.directoryToCheck;
            bool oldSubdirs = Globals.includeSubdirectories;
            int oldDepth = Globals.subfolderDepth;
            string oldHash = Globals.HASHTYPE;

            using var settingsForm = new Settings();
            if (settingsForm.ShowDialog(this) == DialogResult.OK)
            {
                // Reset baseline if the monitored target, subfolder scope, or algorithm changed
                if (!string.Equals(oldDir, Globals.directoryToCheck, StringComparison.OrdinalIgnoreCase) ||
                    oldSubdirs != Globals.includeSubdirectories ||
                    oldDepth != Globals.subfolderDepth ||
                    !string.Equals(oldHash, Globals.HASHTYPE, StringComparison.OrdinalIgnoreCase))
                {
                    previousHashes.Clear();
                    isFirstScan = true;
                    _hasLoggedMonitoredFiles = false;
                }
            }

            RefreshConfigurationDisplay();

            if (scanTimer != null && !scanTimer.Enabled)
            {
                scanTimer.Interval = Math.Max(1, Globals.HashFrequency) * 1000;
            }
        }

        private void OpenNotificationsDialog()
        {
            using var notificationSettingsForm = new NotificationSettings();
            notificationSettingsForm.ShowDialog(this);
            RefreshConfigurationDisplay();
        }

        private void OpenAboutDialog()
        {
            using var aboutBox = new AboutBox();
            aboutBox.ShowDialog(this);
        }

        private void OpenVerifyFileDialog()
        {
            using var verifyDialog = new VerifyFileDialog();
            verifyDialog.ShowDialog(this);
        }

        private void ExportActivityReport()
        {
            if (string.IsNullOrWhiteSpace(txtAlert.Text))
            {
                MessageBox.Show("There is no activity to export yet.", "Export Report", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = "Export Activity Report",
                Filter = "Text Report (*.txt)|*.txt|All files (*.*)|*.*",
                FileName = $"VeriHash_Report_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"VeriHash Activity Report — Generated {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"Monitored Folder: {Globals.directoryToCheck}");
                sb.AppendLine($"Hash Algorithm:   {Globals.HASHTYPE}");
                sb.AppendLine($"Scan Scope:       {GenerateHash.FormatSubfolderScope(Globals.includeSubdirectories, Globals.subfolderDepth)}");
                sb.AppendLine($"Exclude Patterns: {Globals.excludePatterns}");
                sb.AppendLine(new string('-', 72));
                sb.AppendLine(txtAlert.Text);

                File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                AppendConsoleLine($"Activity report exported to {dialog.FileName}", ConsoleLevel.Success);
            }
        }

        private bool StartRealtimeWatcher()
        {
            StopRealtimeWatcher();

            if (!Globals.enableRealtimeWatch ||
                string.IsNullOrWhiteSpace(Globals.directoryToCheck) ||
                !Directory.Exists(Globals.directoryToCheck))
                return false;

            try
            {
                realtimeDebounceTimer = new System.Timers.Timer(1500) { AutoReset = false };
                realtimeDebounceTimer.Elapsed += (_, _) =>
                {
                    _ = ScanAndWriteAsync(GetActiveScanToken(), ScanTrigger.Realtime);
                };

                fileWatcher = new FileSystemWatcher(Globals.directoryToCheck)
                {
                    IncludeSubdirectories = Globals.includeSubdirectories,
                    InternalBufferSize = 65536,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
                };

                FileSystemEventHandler onFsChange = (_, args) => OnFileSystemEvent(args.FullPath);
                RenamedEventHandler onFsRename = (_, args) => OnFileSystemEvent(args.FullPath);

                fileWatcher.Created += onFsChange;
                fileWatcher.Changed += onFsChange;
                fileWatcher.Deleted += onFsChange;
                fileWatcher.Renamed += onFsRename;
                fileWatcher.Error += (_, errArgs) =>
                {
                    string errMsg = errArgs.GetException()?.Message ?? "Unknown FileSystemWatcher error";
                    Globals.Log($"Real-time watcher warning: {errMsg}. Running fallback verification scan.");
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(() => AppendConsoleLine($"Real-time watcher warning ({errMsg}) — running verification scan.", ConsoleLevel.Warning));
                    }
                    _ = ScanAndWriteAsync(GetActiveScanToken(), ScanTrigger.Realtime);
                };
                fileWatcher.EnableRaisingEvents = true;

                AppendConsoleLine("Real-time watch active (1.5s debounce).", ConsoleLevel.Muted);
                return true;
            }
            catch (Exception ex)
            {
                Globals.Log($"Failed to start real-time watcher: {ex.Message}");
                AppendConsoleLine($"Real-time watcher unavailable: {ex.Message}", ConsoleLevel.Warning);
                return false;
            }
        }

        private void OnFileSystemEvent(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(Globals.directoryToCheck)) return;
            var patterns = GenerateHash.ParseExcludePatterns(Globals.excludePatterns);
            string rel = Path.GetRelativePath(Globals.directoryToCheck, fullPath);
            if (!GenerateHash.IsWithinSubfolderDepth(rel, Globals.includeSubdirectories, Globals.subfolderDepth))
                return;
            if (GenerateHash.IsExcluded(rel, patterns))
                return;

            if (realtimeDebounceTimer != null)
            {
                realtimeDebounceTimer.Stop();
                realtimeDebounceTimer.Start();
            }
        }

        private void StopRealtimeWatcher()
        {
            if (fileWatcher != null)
            {
                fileWatcher.EnableRaisingEvents = false;
                fileWatcher.Dispose();
                fileWatcher = null;
            }
            if (realtimeDebounceTimer != null)
            {
                realtimeDebounceTimer.Stop();
                realtimeDebounceTimer.Dispose();
                realtimeDebounceTimer = null;
            }
        }

        private void OpenMonitoredFolder()
        {
            if (!string.IsNullOrWhiteSpace(Globals.directoryToCheck) && Directory.Exists(Globals.directoryToCheck))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{Globals.directoryToCheck}\"",
                    UseShellExecute = true
                });
            }
            else
            {
                MessageBox.Show("Monitored folder not found.", "Open Folder", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OpenLogFile()
        {
            if (!string.IsNullOrWhiteSpace(Globals.logFilename) && File.Exists(Globals.logFilename))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "notepad.exe",
                    Arguments = $"\"{Globals.logFilename}\"",
                    UseShellExecute = true
                });
            }
            else
            {
                MessageBox.Show("Log file not found.", "Log", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private CancellationToken GetActiveScanToken()
        {
            var cts = _scanCts;
            if (cts == null)
                return CancellationToken.None;
            try
            {
                return cts.IsCancellationRequested ? CancellationToken.None : cts.Token;
            }
            catch (ObjectDisposedException)
            {
                return CancellationToken.None;
            }
        }

        private async Task TriggerManualScanAsync()
        {
            if (string.IsNullOrWhiteSpace(Globals.directoryToCheck) || string.IsNullOrWhiteSpace(Globals.hashOutputFilename))
                return;

            _btnScanNow.Enabled = false;
            bool wasBarVisible = _scanProgressBar.Visible;
            if (!wasBarVisible)
            {
                _scanProgressBar.Visible = true;
                _scanProgressBar.IsRunning = true;
            }

            try
            {
                await ScanAndWriteAsync(GetActiveScanToken(), ScanTrigger.Manual);
            }
            catch (OperationCanceledException)
            {
                // Ignore if canceled while running
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnScanNow.Enabled = true;
                    if (!wasBarVisible && !_isMonitoring)
                    {
                        _scanProgressBar.Visible = false;
                        _scanProgressBar.IsRunning = false;
                    }
                }
            }
        }

        private void bStart_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Globals.directoryToCheck) || string.IsNullOrWhiteSpace(Globals.hashOutputFilename))
            {
                MessageBox.Show(
                    "Please specify directory to scan, hash output file, log file and hash algorithm from Settings.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            if (!Directory.Exists(Globals.directoryToCheck))
            {
                MessageBox.Show(
                    $"The monitored folder does not exist:\n{Globals.directoryToCheck}",
                    "Folder Not Found",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            _scanCts?.Cancel();
            _scanCts?.Dispose();
            _scanCts = new CancellationTokenSource();
            _hasLoggedMonitoredFiles = false;

            if (Globals.enableRealtimeWatch)
            {
                scanTimer?.Stop();
                countdownTimer?.Stop();
                nextScanTime = null;
                if (!StartRealtimeWatcher())
                {
                    MessageBox.Show(
                        "Unable to start the Windows real-time filesystem watcher for this folder. Switch Monitoring Mode to 'Scheduled Scans' in Settings to monitor this location.",
                        "Real-time Watch Unavailable",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                    return;
                }
            }
            else
            {
                StopRealtimeWatcher();
                int intervalSec = Math.Max(1, Globals.HashFrequency);
                if (scanTimer == null)
                {
                    scanTimer = new System.Timers.Timer(intervalSec * 1000);
                    scanTimer.Elapsed += ScanTimer_Elapsed;
                    scanTimer.AutoReset = true;
                }
                else
                {
                    scanTimer.Interval = intervalSec * 1000;
                }

                nextScanTime = DateTime.Now.AddSeconds(intervalSec);
                scanTimer.Start();
                countdownTimer?.Start();
            }

            _isMonitoring = true;

            bStart.Variant = FluentButtonVariant.Success;
            bStart.Text = "Monitoring";
            bStart.Enabled = false;
            bStop.Enabled = true;
            _btnSettings.Enabled = false;
            _btnEditPaths.Enabled = false;
            _scanProgressBar.Visible = true;
            _scanProgressBar.IsRunning = true;

            _badgeHeaderStatus.Text = "Monitoring";
            _badgeHeaderStatus.Tone = FluentBadgeTone.Success;
            _lblHeroTitle.Text = Globals.enableRealtimeWatch ? "Real-time Watch Active" : "Monitoring Active";
            _lblHeroSubtitle.Text = Globals.enableRealtimeWatch
                ? $"Watching {Globals.directoryToCheck}  •  Real-time Watch"
                : $"Scanning {Globals.directoryToCheck}  •  {FormatFrequency(Globals.HashFrequency)}";
            _toolTip.SetToolTip(_lblHeroSubtitle, _lblHeroSubtitle.Text);
            _lblFooterStatus.Text = "Running initial scan...";

            SetCloseButtonEnabled(Globals.closeToTray);

            _hasUnreadTrayAlert = false;
            UpdateTrayStatus();
            UpdateTrayIconVisibility();

            _ = ScanAndWriteAsync(_scanCts.Token, ScanTrigger.Initial);
        }

        private void ScanTimer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            nextScanTime = DateTime.Now.AddSeconds(Math.Max(1, Globals.HashFrequency));
            var ct = GetActiveScanToken();
            _ = ScanAndWriteAsync(ct, ScanTrigger.Scheduled);
        }

        private async Task ScanAndWriteAsync(CancellationToken ct, ScanTrigger trigger)
        {
            bool lockAcquired = false;
            try
            {
                // Prevent overlapping scans when a large folder takes longer than the timer interval
                lockAcquired = await _scanLock.WaitAsync(0, ct).ConfigureAwait(false);
                if (!lockAcquired)
                {
                    Globals.Log("Skipped scheduled scan because a previous scan is still in progress.");
                    return;
                }

                string? directory = Globals.directoryToCheck;
                string? outputFile = Globals.hashOutputFilename;
                string hashType = string.IsNullOrWhiteSpace(Globals.HASHTYPE) ? "BLAKE3" : Globals.HASHTYPE;
                string outputFormat = string.IsNullOrWhiteSpace(Globals.hashOutputFormat) ? "JSON" : Globals.hashOutputFormat;
                bool includeSubdirs = Globals.includeSubdirectories;
                int subfolderDepth = Globals.subfolderDepth;

                if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
                {
                    LogError("Directory to check is not specified or does not exist.");
                    return;
                }

                var sw = Stopwatch.StartNew();

                // Single-pass hash calculation + atomic file export
                var (currentHashes, scanErrors, excludedCount) = await Task.Run(() =>
                {
                    var result = GenerateHash.ScanDirectory(directory, hashType, includeSubdirs, Globals.excludePatterns, ct, subfolderDepth);
                    ct.ThrowIfCancellationRequested();

                    if (!string.IsNullOrWhiteSpace(outputFile))
                    {
                        GenerateHash.WriteHashesWithTimestamp(
                            result.Hashes,
                            directory,
                            outputFile,
                            hashType,
                            outputFormat,
                            DateTime.Now
                        );
                    }
                    else
                    {
                        LogError("Hash output filename is not specified.");
                    }

                    return result;
                }, ct).ConfigureAwait(false);

                sw.Stop();
                int fileCount = currentHashes.Count;

                // Separate added, modified, renamed (same hash, new path), and deleted files
                var diff = GenerateHash.DiffHashes(previousHashes, currentHashes, directory);
                var addedFiles = diff.Added;
                var modifiedFiles = diff.Modified;
                var renamedFiles = diff.Renamed;
                var deletedFiles = diff.Deleted;
                int totalChanges = diff.TotalChanges;

                // Ignore trailing filesystem metadata events that caused no actual hash changes
                if (!isFirstScan && trigger == ScanTrigger.Realtime && totalChanges == 0 && scanErrors.Count == 0)
                {
                    return;
                }

                previousHashes = currentHashes;
                Globals.AddedFiles = addedFiles;
                Globals.ChangedFiles = modifiedFiles;
                Globals.RenamedFiles = renamedFiles;
                Globals.DeletedFiles = deletedFiles;

                lastFileCount = fileCount;
                lastScanTime = DateTime.Now;

                // Reset scheduled timer after a real-time scan so a scheduled tick does not immediately fire 1s later
                if (trigger == ScanTrigger.Realtime && scanTimer != null && scanTimer.Enabled)
                {
                    scanTimer.Stop();
                    scanTimer.Start();
                    nextScanTime = DateTime.Now.AddSeconds(Math.Max(1, Globals.HashFrequency));
                }

                bool captureBaseline = isFirstScan;
                if (isFirstScan)
                    isFirstScan = false;

                bool showMonitoredSummary = captureBaseline || !_hasLoggedMonitoredFiles;
                _hasLoggedMonitoredFiles = true;

                if (captureBaseline || totalChanges > 0 || trigger == ScanTrigger.Manual)
                {
                    LogError($"Scan completed in {sw.ElapsedMilliseconds}ms. Files processed: {fileCount}");
                }

                // Send webhook and/or gRPC alerts concurrently if enabled and changes were detected after baseline
                (bool Sent, string StatusMessage)? webhookResult = null;
                GrpcAlertResult? grpcResult = null;
                if (!captureBaseline && totalChanges > 0 && Globals.useNotifications)
                {
                    Task<(bool Sent, string StatusMessage)>? webhookTask =
                        (Globals.useWebhooks && !string.IsNullOrWhiteSpace(Globals.webhookURL))
                            ? Globals.SendWebhookAlertAsync(addedFiles, modifiedFiles, renamedFiles, deletedFiles, ct)
                            : null;

                    Task<GrpcAlertResult>? grpcTask =
                        (Globals.useGrpc && !string.IsNullOrWhiteSpace(Globals.grpcEndpoint))
                            ? Globals.SendGrpcAlertAsync(directory, hashType, addedFiles, modifiedFiles, renamedFiles, deletedFiles, ct)
                            : null;

                    if (webhookTask != null && grpcTask != null)
                    {
                        await Task.WhenAll(webhookTask, grpcTask).ConfigureAwait(false);
                        webhookResult = webhookTask.Result;
                        grpcResult = grpcTask.Result;
                    }
                    else if (webhookTask != null)
                    {
                        webhookResult = await webhookTask.ConfigureAwait(false);
                    }
                    else if (grpcTask != null)
                    {
                        grpcResult = await grpcTask.ConfigureAwait(false);
                    }
                }

                if (IsDisposed || !IsHandleCreated) return;

                Invoke(() =>
                {
                    if (IsDisposed) return;

                    const int maxConsoleWarnings = 10;
                    int shownWarnings = Math.Min(scanErrors.Count, maxConsoleWarnings);
                    for (int i = 0; i < shownWarnings; i++)
                        AppendConsoleLine($"Warning: {scanErrors[i]}", ConsoleLevel.Error);
                    if (scanErrors.Count > maxConsoleWarnings)
                        AppendConsoleLine($"…and {scanErrors.Count - maxConsoleWarnings:N0} more warning(s).", ConsoleLevel.Muted);

                    if (showMonitoredSummary)
                    {
                        AppendMonitoredFolderSummary(directory, fileCount);
                    }

                    if (captureBaseline)
                    {
                        string exclText = excludedCount > 0 ? $", {excludedCount} excluded" : string.Empty;
                        string msg = $"Baseline captured — {fileCount} file(s) indexed with {hashType} ({sw.ElapsedMilliseconds}ms{exclText}).";
                        AppendConsoleLine(msg, ConsoleLevel.Success);
                        _badgeLastResult.Text = $"{fileCount} files indexed";
                        _badgeLastResult.Tone = FluentBadgeTone.Success;
                        LogError(msg);
                    }
                    else if (totalChanges > 0)
                    {
                        const int maxLoggedEntriesPerCategory = 20;
                        static string FormatBoundedCategory(string label, IReadOnlyList<string> items)
                        {
                            if (items.Count <= maxLoggedEntriesPerCategory)
                                return $"{label} ({items.Count}): {string.Join(", ", items)}";
                            int extra = items.Count - maxLoggedEntriesPerCategory;
                            return $"{label} ({items.Count:N0}): {string.Join(", ", items.Take(maxLoggedEntriesPerCategory))} (+{extra:N0} more)";
                        }

                        var summaryLines = new StringBuilder();
                        if (addedFiles.Count > 0)
                        {
                            string line = FormatBoundedCategory("Added", addedFiles);
                            AppendConsoleLine(line, ConsoleLevel.Warning);
                            summaryLines.AppendLine(line);
                        }
                        if (modifiedFiles.Count > 0)
                        {
                            string line = FormatBoundedCategory("Modified", modifiedFiles);
                            AppendConsoleLine(line, ConsoleLevel.Warning);
                            summaryLines.AppendLine(line);
                        }
                        if (renamedFiles.Count > 0)
                        {
                            var renamedStrings = renamedFiles.Take(maxLoggedEntriesPerCategory + 1)
                                .Select(r => $"{r.From} -> {r.To}")
                                .ToList();
                            string line = renamedFiles.Count <= maxLoggedEntriesPerCategory
                                ? $"Renamed ({renamedFiles.Count}): {string.Join(", ", renamedStrings)}"
                                : $"Renamed ({renamedFiles.Count:N0}): {string.Join(", ", renamedStrings.Take(maxLoggedEntriesPerCategory))} (+{renamedFiles.Count - maxLoggedEntriesPerCategory:N0} more)";
                            AppendConsoleLine(line, ConsoleLevel.Warning);
                            summaryLines.AppendLine(line);
                        }
                        if (deletedFiles.Count > 0)
                        {
                            string line = FormatBoundedCategory("Deleted", deletedFiles);
                            AppendConsoleLine(line, ConsoleLevel.Error);
                            summaryLines.AppendLine(line);
                        }

                        if (webhookResult.HasValue)
                        {
                            AppendConsoleLine(
                                webhookResult.Value.StatusMessage,
                                webhookResult.Value.Sent ? ConsoleLevel.Success : ConsoleLevel.Error
                            );
                        }

                        if (grpcResult != null)
                        {
                            AppendConsoleLine(
                                grpcResult.Summary,
                                grpcResult.Success ? ConsoleLevel.Success : ConsoleLevel.Error
                            );
                        }

                        _badgeLastResult.Text = $"{totalChanges} change(s) detected";
                        _badgeLastResult.Tone = FluentBadgeTone.Danger;
                        LogError(summaryLines.ToString().TrimEnd());

                        // Show a clear desktop notification when enabled and the app is minimized or hidden in the system tray
                        bool isMinimizedOrInTray = !Visible || WindowState == FormWindowState.Minimized;
                        if (isMinimizedOrInTray)
                        {
                            _hasUnreadTrayAlert = true;
                            UpdateTrayStatus();
                        }
                        if (isMinimizedOrInTray && Globals.useNotifications && Globals.useDesktopNotifications)
                        {
                            try
                            {
                                DesktopToastNotification.ShowAlert(
                                    directory,
                                    addedFiles,
                                    modifiedFiles,
                                    renamedFiles,
                                    deletedFiles,
                                    RestoreFromTray
                                );
                            }
                            catch (Exception toastEx)
                            {
                                LogError($"Desktop notification error: {toastEx.Message}");
                            }

                            if (trayIcon != null && trayIcon.Visible)
                            {
                                var previewNames = addedFiles
                                    .Concat(modifiedFiles)
                                    .Concat(renamedFiles.Select(r => $"{r.From} -> {r.To}"))
                                    .Concat(deletedFiles)
                                    .Take(3)
                                    .ToList();

                                var counts = new List<string>();
                                if (addedFiles.Count > 0) counts.Add($"{addedFiles.Count} added");
                                if (modifiedFiles.Count > 0) counts.Add($"{modifiedFiles.Count} modified");
                                if (renamedFiles.Count > 0) counts.Add($"{renamedFiles.Count} renamed");
                                if (deletedFiles.Count > 0) counts.Add($"{deletedFiles.Count} deleted");

                                string tipBody = string.Join(", ", counts) +
                                    (previewNames.Count > 0 ? $"\n{string.Join(", ", previewNames)}" : string.Empty);
                                if (tipBody.Length > 240)
                                    tipBody = tipBody[..237].TrimEnd(' ', ',') + "...";

                                trayIcon.ShowBalloonTip(
                                    6000,
                                    "VeriHash Integrity Alert",
                                    tipBody,
                                    deletedFiles.Count > 0 ? ToolTipIcon.Error : ToolTipIcon.Warning
                                );
                            }
                        }
                    }
                    else if (trigger == ScanTrigger.Manual || trigger == ScanTrigger.Initial)
                    {
                        string msg = $"All {fileCount} file(s) verified — no changes detected ({sw.ElapsedMilliseconds}ms).";
                        AppendConsoleLine(msg, ConsoleLevel.Info);
                        _badgeLastResult.Text = "All files verified";
                        _badgeLastResult.Tone = FluentBadgeTone.Success;
                        LogError(msg);
                    }

                    string modeText = Globals.enableRealtimeWatch
                        ? "Real-time Watch"
                        : $"Interval: {FormatFrequency(Globals.HashFrequency)}";
                    _lblHeroSubtitle.Text = $"Last scan at {lastScanTime.Value:HH:mm:ss}  •  {fileCount} file(s) tracked  •  {modeText}";
                    _toolTip.SetToolTip(_lblHeroSubtitle, _lblHeroSubtitle.Text);

                    if (_isMonitoring)
                        UpdateCountdownStatus();
                    else
                        _lblFooterStatus.Text = $"Last scan completed at {lastScanTime.Value:HH:mm:ss} ({fileCount} files)";
                });
            }
            catch (OperationCanceledException)
            {
                // Scan canceled cleanly on Stop or exit
            }
            catch (Exception ex)
            {
                LogError($"Scan error: {ex.Message}");
                if (!IsDisposed && IsHandleCreated)
                {
                    Invoke(() =>
                    {
                        AppendConsoleLine($"Scan error: {ex.Message}", ConsoleLevel.Error);
                    });
                }
            }
            finally
            {
                if (lockAcquired)
                    _scanLock.Release();
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            bStop.Enabled = false;

            if (string.IsNullOrWhiteSpace(Globals.hashOutputFilename) || string.IsNullOrWhiteSpace(Globals.directoryToCheck))
            {
                bStart.Enabled = false;
                using var settingsForm = new Settings();
                settingsForm.ShowDialog(this);
            }

            RefreshConfigurationDisplay();

            // Restore prior baseline from existing hash snapshot so offline changes are detected
            var restoredBaseline = GenerateHash.LoadBaselineFromSnapshot(
                Globals.hashOutputFilename,
                Globals.directoryToCheck,
                Globals.HASHTYPE
            );

            if (restoredBaseline != null && restoredBaseline.Count > 0)
            {
                previousHashes = restoredBaseline;
                isFirstScan = false;
                lastFileCount = restoredBaseline.Count;
                AppendConsoleLine(
                    $"Restored previous baseline ({restoredBaseline.Count} file(s)) from snapshot. Ready to detect offline changes.",
                    ConsoleLevel.Success
                );
            }
            else
            {
                AppendConsoleLine("VeriHash initialized and ready.", ConsoleLevel.Muted);
            }

            if (Globals.autoStartMonitoring &&
                !string.IsNullOrWhiteSpace(Globals.directoryToCheck) &&
                !string.IsNullOrWhiteSpace(Globals.hashOutputFilename) &&
                Directory.Exists(Globals.directoryToCheck))
            {
                bStart_Click(this, EventArgs.Empty);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Globals.startMinimizedArg && trayIcon != null)
            {
                Globals.startMinimizedArg = false;
                HideToTray();
            }
            else
            {
                UpdateTrayIconVisibility();
            }
        }

        private void bStop_Click_1(object? sender, EventArgs e)
        {
            _isMonitoring = false;
            scanTimer?.Stop();
            StopRealtimeWatcher();
            countdownTimer?.Stop();
            nextScanTime = null;
            var oldCts = Interlocked.Exchange(ref _scanCts, null);
            if (oldCts != null)
            {
                try { oldCts.Cancel(); } catch (ObjectDisposedException) { }
                oldCts.Dispose();
            }

            bStart.Variant = FluentButtonVariant.Primary;
            bStart.Text = "Start Monitoring";
            bStart.Enabled = !string.IsNullOrWhiteSpace(Globals.directoryToCheck) && !string.IsNullOrWhiteSpace(Globals.hashOutputFilename);
            bStop.Enabled = false;
            _btnSettings.Enabled = true;
            _btnEditPaths.Enabled = true;
            _scanProgressBar.Visible = false;
            _scanProgressBar.IsRunning = false;

            SetCloseButtonEnabled(true);

            _badgeHeaderStatus.Text = "Idle";
            _badgeHeaderStatus.Tone = FluentBadgeTone.Neutral;
            _lblHeroTitle.Text = "Ready to Monitor";
            _lblHeroSubtitle.Text = lastScanTime.HasValue
                ? $"Monitoring stopped  •  Last scan at {lastScanTime.Value:HH:mm:ss} ({lastFileCount} files)"
                : "Monitoring stopped.";
            _toolTip.SetToolTip(_lblHeroSubtitle, _lblHeroSubtitle.Text);
            _badgeLastResult.Text = "Stopped";
            _badgeLastResult.Tone = FluentBadgeTone.Neutral;
            _lblFooterStatus.Text = "Idle";

            AppendConsoleLine("Monitoring stopped by user.", ConsoleLevel.Muted);
            LogError("Scan Stopped");

            _hasUnreadTrayAlert = false;
            UpdateTrayStatus();
            UpdateTrayIconVisibility();
        }

        public static void LogError(string message)
        {
            Globals.Log(message);
        }

        private void SetCloseButtonEnabled(bool enabled)
        {
            if (!IsHandleCreated) return;
            IntPtr hMenu = GetSystemMenu(Handle, false);
            EnableMenuItem(hMenu, SC_CLOSE, MF_BYCOMMAND | (enabled ? MF_ENABLED : MF_GRAYED));
        }

        private void RequestExit()
        {
            if (_isMonitoring)
            {
                string prompt = "File integrity monitoring is currently active.\n\nAre you sure you want to stop monitoring and exit VeriHash?";
                DialogResult result = Visible
                    ? MessageBox.Show(this, prompt, "Exit VeriHash", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
                    : MessageBox.Show(prompt, "Exit VeriHash", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

                if (result != DialogResult.Yes)
                    return;
            }

            _allowExit = true;
            _scanCts?.Cancel();
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
                trayIcon = null;
            }
            Application.Exit();
        }

        private Icon CreateBadgedTrayIcon(Color? dotColor)
        {
            const int size = 32;
            using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

                if (Properties.Resources.verihash != null)
                {
                    g.DrawImage(Properties.Resources.verihash, new Rectangle(0, 0, size, size));
                }
                else if (Icon != null)
                {
                    g.DrawIcon(Icon, new Rectangle(0, 0, size, size));
                }

                if (dotColor.HasValue)
                {
                    // High-contrast status badge in bottom-right corner visible on both dark & light taskbars
                    var outerRect = new RectangleF(16.5f, 16.5f, 15f, 15f);
                    var innerRect = new RectangleF(19f, 19f, 10f, 10f);
                    using var ringBrush = new SolidBrush(Color.FromArgb(245, 22, 22, 22));
                    using var dotBrush = new SolidBrush(dotColor.Value);
                    g.FillEllipse(ringBrush, outerRect);
                    g.FillEllipse(dotBrush, innerRect);
                }
            }

            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using var tempIcon = Icon.FromHandle(hIcon);
                return (Icon)tempIcon.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        private void InitializeTrayIcon()
        {
            _trayIconIdle = CreateBadgedTrayIcon(null);
            _trayIconMonitoring = CreateBadgedTrayIcon(Color.FromArgb(22, 198, 12)); // Bright emerald green active dot
            _trayIconAlert = CreateBadgedTrayIcon(Color.FromArgb(232, 17, 35));      // Bright crimson alert dot

            trayMenu = new ContextMenuStrip
            {
                Renderer = new FluentToolStripRenderer(),
                Font = Windows11Theme.Body,
                ShowImageMargin = false
            };

            _trayStatusMenuItem = new ToolStripMenuItem("○ Status: Idle")
            {
                Enabled = false,
                Font = Windows11Theme.BodyStrong
            };
            trayMenu.Items.Add(_trayStatusMenuItem);
            trayMenu.Items.Add(new ToolStripSeparator());

            trayMenu.Items.Add("Show VeriHash", null, (_, _) => RestoreFromTray());

            _trayToggleMonitorItem = new ToolStripMenuItem("Start Monitoring", null, (_, _) =>
            {
                if (_isMonitoring)
                    bStop_Click_1(this, EventArgs.Empty);
                else
                    bStart_Click(this, EventArgs.Empty);
            });
            trayMenu.Items.Add(_trayToggleMonitorItem);

            trayMenu.Items.Add("Scan Now", null, (_, _) => _ = TriggerManualScanAsync());
            trayMenu.Items.Add("Open Log...", null, (_, _) => OpenLogFile());

            trayMenu.Items.Add("Clear Log", null, (_, _) =>
            {
                var result = MessageBox.Show("Are you sure you want to clear the log file?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.Yes)
                {
                    Globals.ClearLog();
                    MessageBox.Show("Log file cleared.", "Log", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            });

            trayMenu.Items.Add(new ToolStripSeparator());

            trayMenu.Items.Add("Exit", null, (_, _) => RequestExit());

            trayIcon = new NotifyIcon
            {
                Icon = _trayIconIdle ?? Icon,
                Visible = false,
                Text = "VeriHash — Idle",
                ContextMenuStrip = trayMenu
            };

            trayIcon.DoubleClick += (_, _) => RestoreFromTray();
            trayIcon.BalloonTipClicked += (_, _) => RestoreFromTray();
            UpdateTrayStatus();
        }

        private void UpdateTrayStatus()
        {
            if (trayIcon != null)
            {
                if (_hasUnreadTrayAlert)
                    trayIcon.Icon = _trayIconAlert ?? Icon;
                else if (_isMonitoring)
                    trayIcon.Icon = _trayIconMonitoring ?? Icon;
                else
                    trayIcon.Icon = _trayIconIdle ?? Icon;

                string modeShort = Globals.enableRealtimeWatch
                    ? "Real-time Watch"
                    : FormatFrequency(Globals.HashFrequency);

                string tooltip = _hasUnreadTrayAlert
                    ? $"VeriHash — Alert! Changes detected ({modeShort})"
                    : _isMonitoring
                        ? $"VeriHash — Monitoring ({modeShort})"
                        : "VeriHash — Idle";

                // NotifyIcon.Text enforces a hard 63-character maximum
                trayIcon.Text = tooltip.Length > 63 ? tooltip[..60] + "..." : tooltip;
            }

            if (_trayStatusMenuItem != null)
            {
                if (_hasUnreadTrayAlert)
                {
                    _trayStatusMenuItem.Text = "● Alert — File changes detected";
                }
                else if (_isMonitoring)
                {
                    _trayStatusMenuItem.Text = Globals.enableRealtimeWatch
                        ? "● Monitoring (Real-time Watch)"
                        : $"● Monitoring (Scheduled · {FormatFrequency(Globals.HashFrequency)})";
                }
                else
                {
                    _trayStatusMenuItem.Text = "○ Status: Idle";
                }
            }

            if (_trayToggleMonitorItem != null)
            {
                _trayToggleMonitorItem.Text = _isMonitoring ? "Stop Monitoring" : "Start Monitoring";
            }
        }

        private void UpdateTrayIconVisibility()
        {
            if (trayIcon == null) return;
            bool trayModeEnabled = Globals.minimizeToTray || Globals.closeToTray;
            trayIcon.Visible = trayModeEnabled || _isMonitoring || !Visible;
        }

        private void HideToTray()
        {
            Hide();
            if (trayIcon != null)
                trayIcon.Visible = true;
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            BringToFront();
            Activate();
            if (_hasUnreadTrayAlert)
            {
                _hasUnreadTrayAlert = false;
                UpdateTrayStatus();
            }
            UpdateTrayIconVisibility();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (_hasUnreadTrayAlert)
            {
                _hasUnreadTrayAlert = false;
                UpdateTrayStatus();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowExit && Globals.closeToTray && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
            }
            else
            {
                Windows11Theme.ThemeChanged -= OnThemeChanged;
                scanTimer?.Stop();
                scanTimer?.Dispose();
                StopRealtimeWatcher();
                countdownTimer?.Stop();
                countdownTimer?.Dispose();
                _scanCts?.Cancel();
                _scanCts?.Dispose();
                _scanLock.Dispose();
                if (trayIcon != null)
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                    trayIcon = null;
                }
                _trayIconIdle?.Dispose();
                _trayIconMonitoring?.Dispose();
                _trayIconAlert?.Dispose();
                _trayIconIdle = null;
                _trayIconMonitoring = null;
                _trayIconAlert = null;
                base.OnFormClosing(e);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (trayIcon == null) return;
            if (Globals.minimizeToTray && WindowState == FormWindowState.Minimized)
            {
                HideToTray();
            }
            else if (WindowState == FormWindowState.Normal)
            {
                UpdateTrayIconVisibility();
            }
        }
    }
}
