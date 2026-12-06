using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using VeriHash.UI;

namespace VeriHash
{
    public partial class Settings : Form
    {
        private string? _directoryToCheck;
        private string? _hashOutputFilename;
        private string? _logFilename;
        private readonly AppThemeMode _initialThemeMode;

        private FluentTextBox _txtScanDir = null!;
        private FluentTextBox _txtHashOutputFile = null!;
        private FluentTextBox _txtLogfile = null!;
        private FluentTextBox _txtExcludePatterns = null!;
        private FluentSegmentedControl _segSubfolderDepthMode = null!;
        private FluentTextBox _txtSubfolderDepth = null!;

        private sealed record HashAlgorithmOption(string Value, string Display)
        {
            public override string ToString() => Display;
        }

        private static readonly HashAlgorithmOption[] HashAlgorithmOptions =
        {
            new("BLAKE3", "BLAKE3 (Recommended)  —  Fastest modern hash (256-bit, great for large folders)"),
            new("SHA3-512", "SHA3-512  —  NIST FIPS 202 Keccak (512-bit, maximum security margin)"),
            new("SHA3-256", "SHA3-256  —  NIST FIPS 202 Keccak (256-bit, modern standard)"),
            new("SHA512", "SHA-512  —  FIPS 180-4 (512-bit, fast on 64-bit CPUs)"),
            new("SHA384", "SHA-384  —  FIPS 180-4 / CNSA 2.0 (384-bit, truncated SHA-512)"),
            new("SHA256", "SHA-256  —  FIPS 180-4 (256-bit, universal compatibility)"),
            new("SHA1", "SHA-1  —  Legacy (160-bit, compatibility only)")
        };

        private FluentComboBox _cmbHashType = null!;
        private FluentSegmentedControl _segOutputFormat = null!;
        private FluentSegmentedControl _segMonitoringMode = null!;
        private FluentSegmentedControl _segHashFrequency = null!;
        private FluentSegmentedControl _segThemeMode = null!;

        private FluentToggleSwitch _swIncludeSubdirs = null!;
        private FluentToggleSwitch _swRunAtStartup = null!;
        private FluentToggleSwitch _swAutoStart = null!;
        private FluentToggleSwitch _swTrayMin = null!;
        private FluentToggleSwitch _swCloseToTray = null!;

        private FluentBadge _badgeServiceStatus = null!;
        private FluentButton _btnInstallSyncService = null!;
        private FluentButton _btnStartStopService = null!;
        private FluentButton _btnUninstallService = null!;

        private FluentButton _bOK = null!;
        private FluentButton _bCancel = null!;

        private TableLayoutPanel _footerPanel = null!;
        private readonly List<Label> _primaryLabels = new();
        private readonly List<Label> _secondaryLabels = new();

        public Settings()
        {
            InitializeComponent();
            DoubleBuffered = true;

            Globals.LoadSettings();

            _directoryToCheck = Globals.directoryToCheck;
            _hashOutputFilename = Globals.hashOutputFilename;
            _logFilename = Globals.logFilename;
            _initialThemeMode = Windows11Theme.Mode;

            BuildModernUI();
            PopulateValues();
            ApplyTheme();
            ValidateOKButton();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Windows11Theme.ApplyWindowChrome(this);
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

            // Header
            var headerPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(24), DpiScale(16), DpiScale(24), DpiScale(10)),
                BackColor = Color.Transparent
            };
            headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            headerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            headerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblTitle = CreateLabel("Settings", Windows11Theme.Title, true);
            lblTitle.Margin = new Padding(0, 0, 0, DpiScale(4));

            var lblSubtitle = CreateLabel("Configure monitored folder, hashing parameters, and system tray behavior.", Windows11Theme.Body, false);
            lblSubtitle.Margin = Padding.Empty;

            headerPanel.Controls.Add(lblTitle, 0, 0);
            headerPanel.Controls.Add(lblSubtitle, 0, 1);

            // Scrollable Body
            var bodyScroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(DpiScale(24), DpiScale(4), DpiScale(24), DpiScale(12)),
                BackColor = Color.Transparent
            };

            var bodyStack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 4,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            bodyStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Card 1: Locations
            var pathsCard = CreateSectionCard("Locations", out var pathsBody);
            pathsCard.Margin = new Padding(0, 0, 0, DpiScale(12));

            var pathsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            pathsTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            pathsTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int r = 0; r < 3; r++)
                pathsTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _txtScanDir = CreatePathInput("Select a folder to monitor...");
            var bSelectDir = CreateBrowseButton(bSelectDir_Click);
            AddPathPickerRow(pathsTable, 0, "Scan Directory", _txtScanDir, bSelectDir);

            _txtHashOutputFile = CreatePathInput("Select hash output file...");
            var bHashOutputFile = CreateBrowseButton(bHashOutputFile_Click);
            AddPathPickerRow(pathsTable, 1, "Hash Output File", _txtHashOutputFile, bHashOutputFile);

            _txtLogfile = CreatePathInput("Select log file...");
            var bLogfile = CreateBrowseButton(bLogfile_Click);
            AddPathPickerRow(pathsTable, 2, "Log File", _txtLogfile, bLogfile);

            pathsBody.Controls.Add(pathsTable, 0, 1);

            var subdirRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, DpiScale(6), 0, 0),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            subdirRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            subdirRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            subdirRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _swIncludeSubdirs = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };
            _swIncludeSubdirs.CheckedChanged += (_, _) => UpdateSubfolderDepthState();
            AddToggleRow(subdirRow, 0, "Include Subfolders", "Recursively hash and monitor files inside nested subdirectories", _swIncludeSubdirs);

            int depthInputH = Math.Max(DpiScale(34), TextRenderer.MeasureText("Ag", Windows11Theme.BodyStrong).Height + DpiScale(14));
            var depthRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, DpiScale(6), 0, 0),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            depthRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            depthRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            depthRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            depthRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            depthRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblSubfolderDepth = CreateLabel("Subfolder Depth", Windows11Theme.Caption, false);
            lblSubfolderDepth.Anchor = AnchorStyles.Left;
            lblSubfolderDepth.Margin = new Padding(0, DpiScale(6), DpiScale(14), DpiScale(6));

            _segSubfolderDepthMode = new FluentSegmentedControl
            {
                Dock = DockStyle.Fill,
                Height = depthInputH,
                Margin = new Padding(0, DpiScale(2), DpiScale(10), DpiScale(2))
            };
            _segSubfolderDepthMode.SetOptions(new[]
            {
                new SegmentedOption("All", "All Subfolders"),
                new SegmentedOption("Custom", "Custom Depth")
            });
            _segSubfolderDepthMode.SelectedIndexChanged += (_, _) =>
            {
                if (string.Equals(_segSubfolderDepthMode.SelectedValue, "Custom", StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(_txtSubfolderDepth.Text))
                {
                    _txtSubfolderDepth.Text = "2";
                }
                UpdateSubfolderDepthState();
            };

            _txtSubfolderDepth = new FluentTextBox
            {
                UseMonospace = true,
                Width = DpiScale(76),
                Height = depthInputH,
                PlaceholderText = "e.g. 2",
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, DpiScale(2), DpiScale(6), DpiScale(2))
            };
            _txtSubfolderDepth.InnerTextBox.MaxLength = 3;
            _txtSubfolderDepth.InnerTextBox.KeyPress += (_, ke) =>
            {
                if (!char.IsControl(ke.KeyChar) && !char.IsDigit(ke.KeyChar))
                    ke.Handled = true;
            };

            var lblDepthUnits = CreateLabel("level(s)", Windows11Theme.Caption, false);
            lblDepthUnits.Anchor = AnchorStyles.Left;
            lblDepthUnits.Margin = new Padding(0, DpiScale(6), 0, DpiScale(6));

            depthRow.Controls.Add(lblSubfolderDepth, 0, 0);
            depthRow.Controls.Add(_segSubfolderDepthMode, 1, 0);
            depthRow.Controls.Add(_txtSubfolderDepth, 2, 0);
            depthRow.Controls.Add(lblDepthUnits, 3, 0);

            var excludePanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, DpiScale(8), 0, 0),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            excludePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            excludePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            excludePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblExclude = CreateLabel("Exclude Patterns (comma-separated wildcards or folder names)", Windows11Theme.Caption, false);
            lblExclude.Margin = new Padding(0, 0, 0, DpiScale(4));

            int exclHeight = Math.Max(DpiScale(34), TextRenderer.MeasureText("Ag", Windows11Theme.Mono).Height + DpiScale(14));
            _txtExcludePatterns = new FluentTextBox
            {
                UseMonospace = true,
                Height = exclHeight,
                PlaceholderText = "*.tmp, ~$*, Thumbs.db, desktop.ini, .git",
                Dock = DockStyle.Fill,
                Margin = Padding.Empty
            };

            excludePanel.Controls.Add(lblExclude, 0, 0);
            excludePanel.Controls.Add(_txtExcludePatterns, 0, 1);

            pathsBody.RowCount = 5;
            pathsBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pathsBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pathsBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pathsBody.Controls.Add(subdirRow, 0, 2);
            pathsBody.Controls.Add(depthRow, 0, 3);
            pathsBody.Controls.Add(excludePanel, 0, 4);

            // Card 2: Hashing & Schedule
            var hashCard = CreateSectionCard("Hashing & Schedule", out var hashBody);
            hashCard.Margin = new Padding(0, 0, 0, DpiScale(12));

            var hashTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 4,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            hashTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            hashTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 4; r++)
                hashTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int segHeight = Math.Max(DpiScale(36), TextRenderer.MeasureText("Ag", Windows11Theme.BodyStrong).Height + DpiScale(16));

            _cmbHashType = new FluentComboBox
            {
                Font = Windows11Theme.Body,
                Height = segHeight,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, DpiScale(4), 0, DpiScale(4))
            };
            foreach (var opt in HashAlgorithmOptions)
                _cmbHashType.Items.Add(opt);
            _cmbHashType.SelectedIndexChanged += (_, _) => ValidateOKButton();

            _segOutputFormat = new FluentSegmentedControl { Dock = DockStyle.Fill, Height = segHeight, Margin = new Padding(0, DpiScale(4), 0, DpiScale(4)) };
            _segOutputFormat.SetOptions(new[]
            {
                new SegmentedOption("Plaintext", "Plaintext"),
                new SegmentedOption("CSV", "CSV"),
                new SegmentedOption("JSON", "JSON")
            });
            _segOutputFormat.SelectedIndexChanged += (_, _) => ValidateOKButton();

            _segMonitoringMode = new FluentSegmentedControl { Dock = DockStyle.Fill, Height = segHeight, Margin = new Padding(0, DpiScale(4), 0, DpiScale(4)) };
            _segMonitoringMode.SetOptions(new[]
            {
                new SegmentedOption("Scheduled", "Scheduled Scans"),
                new SegmentedOption("Realtime", "Real-time Watch")
            });
            _segMonitoringMode.SelectedIndexChanged += (_, _) => UpdateScheduleState();

            _segHashFrequency = new FluentSegmentedControl { Dock = DockStyle.Fill, Height = segHeight, Margin = new Padding(0, DpiScale(4), 0, DpiScale(4)) };
            _segHashFrequency.SetOptions(new[]
            {
                new SegmentedOption("900", "15 min"),
                new SegmentedOption("3600", "1 hour"),
                new SegmentedOption("21600", "6 hours"),
                new SegmentedOption("86400", "24 hours")
            });
            _segHashFrequency.SelectedIndexChanged += (_, _) => ValidateOKButton();

            AddOptionRow(hashTable, 0, "Hash Algorithm", _cmbHashType);
            AddOptionRow(hashTable, 1, "Output Format", _segOutputFormat);
            AddOptionRow(hashTable, 2, "Monitoring Mode", _segMonitoringMode);
            AddOptionRow(hashTable, 3, "Scan Frequency", _segHashFrequency);

            hashBody.Controls.Add(hashTable, 0, 1);

            var guidanceCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                UseSecondarySurface = true,
                CornerRadius = 6,
                Margin = new Padding(0, DpiScale(8), 0, 0),
                Padding = new Padding(DpiScale(12), DpiScale(10), DpiScale(12), DpiScale(10))
            };

            var guidanceStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            guidanceStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            guidanceStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            guidanceStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            guidanceStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int maxInfoWidth = DpiScale(580);
            var lblHashTip = CreateLabel(
                "Recommended Algorithm: BLAKE3 is the default for fast, modern cryptographic file integrity monitoring. Choose SHA3-256 / SHA3-512 or SHA-256 / SHA-512 if your environment requires NIST FIPS compliance.",
                Windows11Theme.Caption,
                false
            );
            lblHashTip.MaximumSize = new Size(maxInfoWidth, 0);
            lblHashTip.Margin = new Padding(0, 0, 0, DpiScale(4));

            var lblRealtimeTip = CreateLabel(
                "Real-time Watch: Detects changes within ~1.5s using Windows FileSystemWatcher with minimal idle CPU/disk usage. Best for local NTFS folders; not recommended for network shares (SMB/NAS), cloud-synced folders, or very busy directories with heavy bursts of edits where OS events can be missed.",
                Windows11Theme.Caption,
                false
            );
            lblRealtimeTip.MaximumSize = new Size(maxInfoWidth, 0);
            lblRealtimeTip.Margin = new Padding(0, 0, 0, DpiScale(4));

            var lblScheduledTip = CreateLabel(
                "Scheduled Scans: Reliably hashes the folder on a fixed interval. Recommended for network drives, cloud-synced folders, or high-churn directories.",
                Windows11Theme.Caption,
                false
            );
            lblScheduledTip.MaximumSize = new Size(maxInfoWidth, 0);
            lblScheduledTip.Margin = Padding.Empty;

            guidanceStack.Controls.Add(lblHashTip, 0, 0);
            guidanceStack.Controls.Add(lblRealtimeTip, 0, 1);
            guidanceStack.Controls.Add(lblScheduledTip, 0, 2);
            guidanceCard.Controls.Add(guidanceStack);

            hashBody.RowCount = 3;
            hashBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            hashBody.Controls.Add(guidanceCard, 0, 2);

            // Card 3: Appearance, Startup & System Tray
            var trayCard = CreateSectionCard("Appearance, Startup & System Tray", out var trayBody);
            trayCard.Margin = new Padding(0, 0, 0, DpiScale(12));

            var themeTable = new TableLayoutPanel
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
            themeTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            themeTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            themeTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _segThemeMode = new FluentSegmentedControl { Dock = DockStyle.Fill, Height = segHeight, Margin = new Padding(0, DpiScale(2), 0, DpiScale(2)) };
            _segThemeMode.SetOptions(new[]
            {
                new SegmentedOption("System", "System"),
                new SegmentedOption("Light", "Light"),
                new SegmentedOption("Dark", "Dark")
            });
            _segThemeMode.SelectedIndexChanged += (_, _) =>
            {
                if (Enum.TryParse<AppThemeMode>(_segThemeMode.SelectedValue, true, out var mode))
                {
                    Windows11Theme.Mode = mode;
                    Windows11Theme.ApplyWindowChrome(this);
                    ApplyTheme();
                    Invalidate(true);
                }
            };
            AddOptionRow(themeTable, 0, "App Theme", _segThemeMode);

            var trayTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 4,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            trayTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            trayTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int r = 0; r < 4; r++)
                trayTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _swRunAtStartup = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };
            _swAutoStart = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };
            _swTrayMin = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };
            _swCloseToTray = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };

            AddToggleRow(trayTable, 0, "Start with Windows", "Launch VeriHash minimized to the tray when you sign in to Windows", _swRunAtStartup);
            AddToggleRow(trayTable, 1, "Auto-start Monitoring", "Begin integrity monitoring automatically on launch", _swAutoStart);
            AddToggleRow(trayTable, 2, "Minimize to Tray", "Hide VeriHash in the notification area when minimized", _swTrayMin);
            AddToggleRow(trayTable, 3, "Close to Tray", "Keep running in the background when the window is closed", _swCloseToTray);

            trayBody.RowCount = 3;
            trayBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            trayBody.Controls.Add(themeTable, 0, 1);
            trayBody.Controls.Add(trayTable, 0, 2);

            // Card 4: Windows Service (Server Mode)
            var serviceCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(16))
            };

            var serviceLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            serviceLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            serviceLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            serviceLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            serviceLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var serviceHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, DpiScale(6)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            serviceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            serviceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            serviceHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblServiceTitle = CreateLabel("Windows Service (Server Mode)", Windows11Theme.BodyStrong, true);
            lblServiceTitle.Anchor = AnchorStyles.Left;

            _badgeServiceStatus = new FluentBadge
            {
                Text = "Not Installed",
                Tone = FluentBadgeTone.Neutral,
                ShowDot = true,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty
            };

            serviceHeader.Controls.Add(lblServiceTitle, 0, 0);
            serviceHeader.Controls.Add(_badgeServiceStatus, 1, 0);

            var lblServiceDesc = CreateLabel(
                $"Run VeriHash headlessly in the background on Windows Server (no user sign-in required). Syncs your current Settings and Webhook/gRPC alerts to {ServiceConfig.DefaultConfigPath}. Desktop popups are disabled in service mode.",
                Windows11Theme.Caption,
                false
            );
            lblServiceDesc.MaximumSize = new Size(maxInfoWidth, 0);
            lblServiceDesc.Margin = new Padding(0, 0, 0, DpiScale(10));

            var serviceButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            int svcBtnH = DpiScale(32);
            _btnInstallSyncService = new FluentButton
            {
                Text = "Install & Start Service",
                Variant = FluentButtonVariant.Primary,
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            _btnInstallSyncService.FitToText(minHeight: svcBtnH);
            _btnInstallSyncService.Click += async (_, _) => await InstallOrSyncServiceAsync();

            _btnStartStopService = new FluentButton
            {
                Text = "Start Service",
                Variant = FluentButtonVariant.Secondary,
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            _btnStartStopService.FitToText(minHeight: svcBtnH);
            _btnStartStopService.Click += async (_, _) => await ToggleStartStopServiceAsync();

            _btnUninstallService = new FluentButton
            {
                Text = "Uninstall",
                Variant = FluentButtonVariant.Secondary,
                Margin = Padding.Empty
            };
            _btnUninstallService.FitToText(minHeight: svcBtnH);
            _btnUninstallService.Click += async (_, _) => await UninstallServiceAsync();

            serviceButtons.Controls.Add(_btnInstallSyncService);
            serviceButtons.Controls.Add(_btnStartStopService);
            serviceButtons.Controls.Add(_btnUninstallService);

            serviceLayout.Controls.Add(serviceHeader, 0, 0);
            serviceLayout.Controls.Add(lblServiceDesc, 0, 1);
            serviceLayout.Controls.Add(serviceButtons, 0, 2);
            serviceCard.Controls.Add(serviceLayout);

            bodyStack.Controls.Add(pathsCard, 0, 0);
            bodyStack.Controls.Add(hashCard, 0, 1);
            bodyStack.Controls.Add(trayCard, 0, 2);
            bodyStack.Controls.Add(serviceCard, 0, 3);
            bodyScroll.Controls.Add(bodyStack);

            // Sticky Bottom Action Bar
            int footerBtnH = DpiScale(36);
            _footerPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, footerBtnH + DpiScale(24)),
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(24), DpiScale(12), DpiScale(24), DpiScale(12))
            };
            _footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _footerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _footerPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(Windows11Theme.Current.SubtleDivider, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
            };

            var footerButtons = new FlowLayoutPanel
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

            _bCancel = new FluentButton
            {
                Text = "Cancel",
                Variant = FluentButtonVariant.Secondary,
                Margin = new Padding(0, 0, DpiScale(10), 0)
            };
            _bCancel.FitToText(minWidth: DpiScale(92), minHeight: footerBtnH);
            _bCancel.Click += bCancel_Click;

            _bOK = new FluentButton
            {
                Text = "OK",
                Variant = FluentButtonVariant.Primary,
                Margin = Padding.Empty
            };
            _bOK.FitToText(minWidth: DpiScale(104), minHeight: footerBtnH);
            _bOK.Click += bOK_Click;

            footerButtons.Controls.Add(_bCancel);
            footerButtons.Controls.Add(_bOK);
            _footerPanel.Controls.Add(footerButtons, 1, 0);

            AcceptButton = _bOK;
            CancelButton = _bCancel;

            rootLayout.Controls.Add(headerPanel, 0, 0);
            rootLayout.Controls.Add(bodyScroll, 0, 1);
            rootLayout.Controls.Add(_footerPanel, 0, 2);

            Controls.Add(rootLayout);
            ResumeLayout(true);
        }

        private FluentCard CreateSectionCard(string sectionTitle, out TableLayoutPanel outerTable)
        {
            var card = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(14))
            };

            outerTable = new TableLayoutPanel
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
            outerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            outerTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            outerTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblSection = CreateLabel(sectionTitle, Windows11Theme.BodyStrong, true);
            lblSection.Margin = new Padding(0, 0, 0, DpiScale(10));
            outerTable.Controls.Add(lblSection, 0, 0);

            card.Controls.Add(outerTable);
            return card;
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
            if (isPrimary) _primaryLabels.Add(lbl);
            else _secondaryLabels.Add(lbl);
            return lbl;
        }

        private FluentTextBox CreatePathInput(string placeholder)
        {
            int h = Math.Max(DpiScale(34), TextRenderer.MeasureText("Ag", Windows11Theme.Mono).Height + DpiScale(14));
            return new FluentTextBox
            {
                ReadOnly = true,
                UseMonospace = true,
                PlaceholderText = placeholder,
                Height = h,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, DpiScale(4), DpiScale(8), DpiScale(4))
            };
        }

        private FluentButton CreateBrowseButton(EventHandler onClick)
        {
            var btn = new FluentButton
            {
                Text = "Browse...",
                Variant = FluentButtonVariant.Secondary,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, DpiScale(4), 0, DpiScale(4))
            };
            btn.FitToText(minWidth: DpiScale(88), minHeight: DpiScale(34));
            btn.Click += onClick;
            return btn;
        }

        private void AddPathPickerRow(TableLayoutPanel grid, int row, string title, FluentTextBox input, FluentButton browseBtn)
        {
            var lbl = CreateLabel(title, Windows11Theme.Body, true);
            lbl.Anchor = AnchorStyles.Left;
            lbl.Margin = new Padding(0, DpiScale(6), DpiScale(16), DpiScale(6));
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(input, 1, row);
            grid.Controls.Add(browseBtn, 2, row);
        }

        private void AddOptionRow(TableLayoutPanel grid, int row, string title, Control control)
        {
            var lbl = CreateLabel(title, Windows11Theme.Body, true);
            lbl.Anchor = AnchorStyles.Left;
            lbl.Margin = new Padding(0, DpiScale(6), DpiScale(18), DpiScale(6));
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(control, 1, row);
        }

        private void AddToggleRow(TableLayoutPanel grid, int row, string title, string description, FluentToggleSwitch toggle)
        {
            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, DpiScale(4), 0, DpiScale(4)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblTitle = CreateLabel(title, Windows11Theme.Body, true);
            lblTitle.Margin = new Padding(0, 0, 0, DpiScale(2));

            var lblDesc = CreateLabel(description, Windows11Theme.Caption, false);
            lblDesc.Margin = Padding.Empty;

            stack.Controls.Add(lblTitle, 0, 0);
            stack.Controls.Add(lblDesc, 0, 1);

            grid.Controls.Add(stack, 0, row);
            grid.Controls.Add(toggle, 1, row);
        }

        private void PopulateValues()
        {
            _txtScanDir.Text = _directoryToCheck ?? string.Empty;
            _txtHashOutputFile.Text = _hashOutputFilename ?? string.Empty;
            _txtLogfile.Text = _logFilename ?? string.Empty;

            string normalizedAlg = GenerateHash.NormalizeAlgorithmId(Globals.HASHTYPE);
            int algIndex = Array.FindIndex(HashAlgorithmOptions, o => string.Equals(o.Value, normalizedAlg, StringComparison.OrdinalIgnoreCase));
            _cmbHashType.SelectedIndex = algIndex >= 0 ? algIndex : 0;
            _segOutputFormat.SelectedValue = string.IsNullOrWhiteSpace(Globals.hashOutputFormat) ? "JSON" : Globals.hashOutputFormat;
            _segHashFrequency.SelectedValue = Globals.HashFrequency.ToString();
            if (_segHashFrequency.SelectedIndex == -1)
            {
                _segHashFrequency.SelectedValue = Globals.HashFrequency <= 900 ? "900"
                    : Globals.HashFrequency <= 3600 ? "3600"
                    : Globals.HashFrequency <= 21600 ? "21600"
                    : "86400";
            }

            _segThemeMode.SelectedValue = Windows11Theme.Mode.ToString();
            _swIncludeSubdirs.Checked = Globals.includeSubdirectories;
            if (Globals.subfolderDepth > 0)
            {
                _segSubfolderDepthMode.SelectedValue = "Custom";
                _txtSubfolderDepth.Text = Globals.subfolderDepth.ToString();
            }
            else
            {
                _segSubfolderDepthMode.SelectedValue = "All";
                _txtSubfolderDepth.Text = string.Empty;
            }
            _txtExcludePatterns.Text = Globals.excludePatterns;
            _segMonitoringMode.SelectedValue = Globals.enableRealtimeWatch ? "Realtime" : "Scheduled";
            _swRunAtStartup.Checked = Globals.IsRunAtWindowsStartupEnabled();
            _swAutoStart.Checked = Globals.autoStartMonitoring;
            _swTrayMin.Checked = Globals.minimizeToTray;
            _swCloseToTray.Checked = Globals.closeToTray;

            UpdateSubfolderDepthState();
            UpdateScheduleState();
            RefreshServiceStatusUI();
        }

        private void RefreshServiceStatusUI()
        {
            var state = WindowsServiceHost.QueryState();
            int svcBtnH = DpiScale(32);

            switch (state)
            {
                case WindowsServiceState.Running:
                    _badgeServiceStatus.Text = "Running";
                    _badgeServiceStatus.Tone = FluentBadgeTone.Success;
                    _btnInstallSyncService.Text = "Sync Config & Restart";
                    _btnInstallSyncService.Variant = FluentButtonVariant.Secondary;
                    _btnStartStopService.Text = "Stop Service";
                    _btnStartStopService.Enabled = true;
                    _btnUninstallService.Enabled = true;
                    break;

                case WindowsServiceState.Stopped:
                    _badgeServiceStatus.Text = "Stopped";
                    _badgeServiceStatus.Tone = FluentBadgeTone.Warning;
                    _btnInstallSyncService.Text = "Sync Config & Start";
                    _btnInstallSyncService.Variant = FluentButtonVariant.Primary;
                    _btnStartStopService.Text = "Start Service";
                    _btnStartStopService.Enabled = true;
                    _btnUninstallService.Enabled = true;
                    break;

                case WindowsServiceState.StartPending:
                case WindowsServiceState.StopPending:
                    _badgeServiceStatus.Text = state == WindowsServiceState.StartPending ? "Starting..." : "Stopping...";
                    _badgeServiceStatus.Tone = FluentBadgeTone.Accent;
                    _btnStartStopService.Enabled = false;
                    _btnUninstallService.Enabled = false;
                    break;

                default:
                    _badgeServiceStatus.Text = "Not Installed";
                    _badgeServiceStatus.Tone = FluentBadgeTone.Neutral;
                    _btnInstallSyncService.Text = "Install & Start Service";
                    _btnInstallSyncService.Variant = FluentButtonVariant.Primary;
                    _btnStartStopService.Text = "Start Service";
                    _btnStartStopService.Enabled = false;
                    _btnUninstallService.Enabled = false;
                    break;
            }

            _btnInstallSyncService.FitToText(minHeight: svcBtnH);
            _btnStartStopService.FitToText(minHeight: svcBtnH);
            _btnUninstallService.FitToText(minHeight: svcBtnH);
        }

        private void SetServiceButtonsBusy(bool busy, string? statusText = null)
        {
            _btnInstallSyncService.Enabled = !busy;
            _btnStartStopService.Enabled = !busy;
            _btnUninstallService.Enabled = !busy;
            if (busy && !string.IsNullOrEmpty(statusText))
            {
                _badgeServiceStatus.Text = statusText;
                _badgeServiceStatus.Tone = FluentBadgeTone.Accent;
            }
        }

        private async System.Threading.Tasks.Task InstallOrSyncServiceAsync()
        {
            if (string.IsNullOrWhiteSpace(_directoryToCheck) ||
                string.IsNullOrWhiteSpace(_hashOutputFilename) ||
                string.IsNullOrWhiteSpace(_logFilename))
            {
                MessageBox.Show(
                    this,
                    "Please configure Scan Directory, Hash Output File, and Log File above before installing or syncing the Windows Service.",
                    "Incomplete Configuration",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            int depth = 0;
            if (_swIncludeSubdirs.Checked && string.Equals(_segSubfolderDepthMode.SelectedValue, "Custom", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(_txtSubfolderDepth.Text.Trim(), out depth) || depth < 1 || depth > 999)
                {
                    MessageBox.Show(
                        this,
                        "Please enter a valid subfolder depth between 1 and 999 before installing the Windows Service.",
                        "Invalid Subfolder Depth",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    return;
                }
            }

            // Build service configuration snapshot combining current form values + persisted notification settings
            var cfg = ServiceConfig.FromGlobals();
            cfg.DirectoryToCheck = _directoryToCheck;
            cfg.HashOutputFilename = _hashOutputFilename;
            cfg.HashOutputFormat = _segOutputFormat.SelectedValue ?? "JSON";
            cfg.LogFilename = _logFilename;
            cfg.HashType = (_cmbHashType.SelectedItem as HashAlgorithmOption)?.Value ?? "BLAKE3";
            cfg.IncludeSubdirectories = _swIncludeSubdirs.Checked;
            cfg.SubfolderDepth = depth;
            cfg.ExcludePatterns = _txtExcludePatterns.Text.Trim();
            cfg.EnableRealtimeWatch = string.Equals(_segMonitoringMode.SelectedValue, "Realtime", StringComparison.OrdinalIgnoreCase);
            cfg.HashFrequencySeconds = int.Parse(_segHashFrequency.SelectedValue ?? "3600");

            string tempCfgPath = Path.Combine(Path.GetTempPath(), $"verihash-svc-{Guid.NewGuid():N}.json");
            string resultFile = Path.Combine(Path.GetTempPath(), $"verihash-svc-res-{Guid.NewGuid():N}.txt");

            try
            {
                cfg.SaveToFile(tempCfgPath);
                SetServiceButtonsBusy(true, "Applying...");

                string args = $"--install-service --from-config \"{tempCfgPath}\" --config \"{ServiceConfig.DefaultConfigPath}\" --start --result-file \"{resultFile}\"";
                var (ok, fallbackMsg) = await System.Threading.Tasks.Task.Run(() => WindowsServiceHost.RunElevatedSelfCommand(args));
                string detail = File.Exists(resultFile) ? File.ReadAllText(resultFile).Trim() : fallbackMsg;

                if (!IsDisposed)
                {
                    RefreshServiceStatusUI();
                    MessageBox.Show(
                        this,
                        string.IsNullOrWhiteSpace(detail) ? fallbackMsg : detail,
                        ok ? "Windows Service" : "Windows Service Error",
                        MessageBoxButtons.OK,
                        ok ? MessageBoxIcon.Information : MessageBoxIcon.Error
                    );
                }
            }
            finally
            {
                try { if (File.Exists(tempCfgPath)) File.Delete(tempCfgPath); } catch { }
                try { if (File.Exists(resultFile)) File.Delete(resultFile); } catch { }
                if (!IsDisposed)
                {
                    _btnInstallSyncService.Enabled = true;
                    RefreshServiceStatusUI();
                }
            }
        }

        private async System.Threading.Tasks.Task ToggleStartStopServiceAsync()
        {
            bool currentlyRunning = WindowsServiceHost.QueryState() == WindowsServiceState.Running;
            string verbFlag = currentlyRunning ? "--stop-service" : "--start-service";
            string resultFile = Path.Combine(Path.GetTempPath(), $"verihash-svc-res-{Guid.NewGuid():N}.txt");

            try
            {
                SetServiceButtonsBusy(true, currentlyRunning ? "Stopping..." : "Starting...");
                var (ok, fallbackMsg) = await System.Threading.Tasks.Task.Run(
                    () => WindowsServiceHost.RunElevatedSelfCommand($"{verbFlag} --result-file \"{resultFile}\"")
                );
                string detail = File.Exists(resultFile) ? File.ReadAllText(resultFile).Trim() : fallbackMsg;

                if (!IsDisposed)
                {
                    RefreshServiceStatusUI();
                    if (!ok)
                    {
                        MessageBox.Show(
                            this,
                            string.IsNullOrWhiteSpace(detail) ? fallbackMsg : detail,
                            "Windows Service Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error
                        );
                    }
                }
            }
            finally
            {
                try { if (File.Exists(resultFile)) File.Delete(resultFile); } catch { }
                if (!IsDisposed)
                {
                    _btnInstallSyncService.Enabled = true;
                    RefreshServiceStatusUI();
                }
            }
        }

        private async System.Threading.Tasks.Task UninstallServiceAsync()
        {
            var confirm = MessageBox.Show(
                this,
                "Are you sure you want to stop and uninstall the VeriHash Windows Service?\n\nYour desktop settings and log files will not be deleted.",
                "Uninstall Windows Service",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2
            );
            if (confirm != DialogResult.Yes)
                return;

            string resultFile = Path.Combine(Path.GetTempPath(), $"verihash-svc-res-{Guid.NewGuid():N}.txt");
            try
            {
                SetServiceButtonsBusy(true, "Removing...");
                var (ok, fallbackMsg) = await System.Threading.Tasks.Task.Run(
                    () => WindowsServiceHost.RunElevatedSelfCommand($"--uninstall-service --result-file \"{resultFile}\"")
                );
                string detail = File.Exists(resultFile) ? File.ReadAllText(resultFile).Trim() : fallbackMsg;

                if (!IsDisposed)
                {
                    RefreshServiceStatusUI();
                    MessageBox.Show(
                        this,
                        string.IsNullOrWhiteSpace(detail) ? fallbackMsg : detail,
                        ok ? "Windows Service" : "Windows Service Error",
                        MessageBoxButtons.OK,
                        ok ? MessageBoxIcon.Information : MessageBoxIcon.Error
                    );
                }
            }
            finally
            {
                try { if (File.Exists(resultFile)) File.Delete(resultFile); } catch { }
                if (!IsDisposed)
                {
                    _btnInstallSyncService.Enabled = true;
                    RefreshServiceStatusUI();
                }
            }
        }

        private void UpdateSubfolderDepthState()
        {
            bool includeSubdirs = _swIncludeSubdirs.Checked;
            bool customDepth = includeSubdirs && string.Equals(_segSubfolderDepthMode.SelectedValue, "Custom", StringComparison.OrdinalIgnoreCase);

            _segSubfolderDepthMode.Enabled = includeSubdirs;
            _segSubfolderDepthMode.Cursor = includeSubdirs ? Cursors.Hand : Cursors.Default;
            _segSubfolderDepthMode.Invalidate();

            _txtSubfolderDepth.Enabled = customDepth;
            _txtSubfolderDepth.ApplyTheme();
        }

        private void UpdateScheduleState()
        {
            bool isRealtime = string.Equals(_segMonitoringMode.SelectedValue, "Realtime", StringComparison.OrdinalIgnoreCase);
            _segHashFrequency.Enabled = !isRealtime;
            _segHashFrequency.Cursor = isRealtime ? Cursors.Default : Cursors.Hand;
            _segHashFrequency.Invalidate();
        }

        private void ApplyTheme()
        {
            var palette = Windows11Theme.Current;
            BackColor = palette.WindowBackground;
            _footerPanel.BackColor = palette.FooterBackground;

            foreach (var lbl in _primaryLabels)
                lbl.ForeColor = palette.TextPrimary;
            foreach (var lbl in _secondaryLabels)
                lbl.ForeColor = palette.TextSecondary;

            _txtScanDir.ApplyTheme();
            _txtHashOutputFile.ApplyTheme();
            _txtLogfile.ApplyTheme();
            _txtSubfolderDepth.ApplyTheme();
            _txtExcludePatterns.ApplyTheme();
            _cmbHashType.ApplyTheme();
        }

        private void bSelectDir_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select folder to monitor",
                UseDescriptionForTitle = true,
                SelectedPath = _directoryToCheck ?? string.Empty
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _directoryToCheck = dialog.SelectedPath;
                _txtScanDir.Text = _directoryToCheck;
                ValidateOKButton();
            }
        }

        private void bHashOutputFile_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*",
                Title = "Select Hash Output File",
                FileName = _hashOutputFilename ?? string.Empty
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _hashOutputFilename = dialog.FileName;
                _txtHashOutputFile.Text = _hashOutputFilename;
                ValidateOKButton();
            }
        }

        private void bLogfile_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Log files (*.log)|*.log|Text files (*.txt)|*.txt|All files (*.*)|*.*",
                Title = "Select Log File",
                FileName = _logFilename ?? string.Empty
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _logFilename = dialog.FileName;
                _txtLogfile.Text = _logFilename;
                ValidateOKButton();
            }
        }

        private void ValidateOKButton()
        {
            _bOK.Enabled =
                _cmbHashType.SelectedItem != null &&
                _segHashFrequency.SelectedIndex != -1 &&
                _segOutputFormat.SelectedIndex != -1;
        }

        private void bOK_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_directoryToCheck) ||
                string.IsNullOrWhiteSpace(_hashOutputFilename) ||
                string.IsNullOrWhiteSpace(_logFilename))
            {
                MessageBox.Show(
                    "Please select a Scan Directory, Hash Output File, and Log File before saving.",
                    "Incomplete Settings",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            string normalizedScanDir = Path.GetFullPath(_directoryToCheck).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string normalizedOutputDir = Path.GetFullPath(Path.GetDirectoryName(_hashOutputFilename) ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            bool outputInsideScanDir = string.Equals(normalizedOutputDir, normalizedScanDir, StringComparison.OrdinalIgnoreCase) ||
                (_swIncludeSubdirs.Checked && normalizedOutputDir.StartsWith(normalizedScanDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

            if (outputInsideScanDir)
            {
                MessageBox.Show(
                    "The hash output file cannot be saved inside the monitored directory.",
                    "Invalid Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            string normalizedLogDir = Path.GetFullPath(Path.GetDirectoryName(_logFilename) ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            bool logInsideScanDir = string.Equals(normalizedLogDir, normalizedScanDir, StringComparison.OrdinalIgnoreCase) ||
                (_swIncludeSubdirs.Checked && normalizedLogDir.StartsWith(normalizedScanDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

            if (logInsideScanDir)
            {
                MessageBox.Show(
                    "The log file cannot be saved inside the monitored directory (otherwise logging would trigger continuous change alerts).",
                    "Invalid Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            int parsedSubfolderDepth = 0;
            bool isCustomDepth = string.Equals(_segSubfolderDepthMode.SelectedValue, "Custom", StringComparison.OrdinalIgnoreCase);
            if (_swIncludeSubdirs.Checked && isCustomDepth)
            {
                if (!int.TryParse(_txtSubfolderDepth.Text.Trim(), out parsedSubfolderDepth) || parsedSubfolderDepth < 1 || parsedSubfolderDepth > 999)
                {
                    MessageBox.Show(
                        "Please enter a valid subfolder depth between 1 and 999 (or switch Subfolder Depth to 'All Subfolders').",
                        "Invalid Subfolder Depth",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    return;
                }
            }
            else if (isCustomDepth && int.TryParse(_txtSubfolderDepth.Text.Trim(), out int rememberedDepth) && rememberedDepth >= 1 && rememberedDepth <= 999)
            {
                parsedSubfolderDepth = rememberedDepth;
            }

            Globals.directoryToCheck = _directoryToCheck;
            Globals.hashOutputFilename = _hashOutputFilename;
            Globals.logFilename = _logFilename;
            Globals.HASHTYPE = (_cmbHashType.SelectedItem as HashAlgorithmOption)?.Value ?? "BLAKE3";
            Globals.hashOutputFormat = _segOutputFormat.SelectedValue ?? "JSON";
            Globals.HashFrequency = int.Parse(_segHashFrequency.SelectedValue ?? "3600");
            Globals.includeSubdirectories = _swIncludeSubdirs.Checked;
            Globals.subfolderDepth = parsedSubfolderDepth;
            Globals.excludePatterns = _txtExcludePatterns.Text.Trim();
            Globals.enableRealtimeWatch = string.Equals(_segMonitoringMode.SelectedValue, "Realtime", StringComparison.OrdinalIgnoreCase);
            Globals.autoStartMonitoring = _swAutoStart.Checked;
            Globals.minimizeToTray = _swTrayMin.Checked;
            Globals.closeToTray = _swCloseToTray.Checked;

            Globals.SetRunAtWindowsStartup(_swRunAtStartup.Checked);
            Globals.SaveSettings();

            DialogResult = DialogResult.OK;
            Close();
        }

        private void bCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK && Windows11Theme.Mode != _initialThemeMode)
            {
                Windows11Theme.Mode = _initialThemeMode;
            }
            base.OnFormClosing(e);
        }
    }
}
