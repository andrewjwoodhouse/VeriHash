using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Net.Http;
using System.Text;
using System.Windows.Forms;
using VeriHash.UI;

namespace VeriHash
{
    public partial class NotificationSettings : Form
    {
        private FluentToggleSwitch _swUseNotifications = null!;

        private FluentCard _desktopCard = null!;
        private FluentToggleSwitch _swDesktopNotifications = null!;
        private FluentButton _bTestDesktop = null!;
        private FluentBadge _badgeDesktopTest = null!;

        private FluentCard _webhookCard = null!;
        private FluentToggleSwitch _swWebhook = null!;
        private FluentTextBox _txtWebhookURL = null!;
        private ComboBox _cbWebhookPreset = null!;
        private ComboBox _cbWebhookMaxFiles = null!;
        private FluentTextBox _txtWebhookJSON = null!;

        private sealed record IntChoiceOption(int Value, string Display)
        {
            public override string ToString() => Display;
        }

        private static readonly IntChoiceOption[] WebhookMaxFileOptions =
        {
            new(25, "25 files (Compact — best for Discord / Slack / Teams)"),
            new(50, "50 files (Recommended — safe default)"),
            new(100, "100 files"),
            new(250, "250 files"),
            new(500, "500 files (SIEM / custom webhooks)"),
            new(0, "Unlimited (Send all files — may exceed chat limits)")
        };

        private static readonly IntChoiceOption[] GrpcBatchSizeOptions =
        {
            new(250, "250 files per batch"),
            new(500, "500 files per batch (Recommended)"),
            new(1000, "1,000 files per batch"),
            new(2500, "2,500 files per batch"),
            new(0, "No batching (Send all files in a single RPC)")
        };
        private FluentTextBox _txtWebhookResponse = null!;
        private FluentButton _bTestWebhook = null!;
        private FluentBadge _badgeTestStatus = null!;

        private sealed record WebhookPreset(string Name, string Template)
        {
            public override string ToString() => Name;
        }

        private static readonly WebhookPreset[] WebhookPresets =
        {
            new("Select a payload template...", string.Empty),
            new("Default (Generic JSON)",
@"{
  ""timestamp"": ""{timestamp}"",
  ""directory"": ""{directory}"",
  ""summary"": ""{summary}"",
  ""files"": {files}
}"),
            new("PagerDuty (Change Event v2)",
@"{
  ""routing_key"": ""YOUR_PAGERDUTY_INTEGRATION_KEY"",
  ""payload"": {
    ""summary"": ""VeriHash integrity change detected: {summary}"",
    ""source"": ""{directory}"",
    ""timestamp"": ""{timestamp}"",
    ""custom_details"": {files}
  }
}"),
            new("Microsoft Teams (Adaptive Card)",
@"{
  ""type"": ""message"",
  ""attachments"": [
    {
      ""contentType"": ""application/vnd.microsoft.card.adaptive"",
      ""content"": {
        ""$schema"": ""http://adaptivecards.io/schemas/adaptive-card.json"",
        ""type"": ""AdaptiveCard"",
        ""version"": ""1.4"",
        ""body"": [
          {
            ""type"": ""TextBlock"",
            ""size"": ""Medium"",
            ""weight"": ""Bolder"",
            ""text"": ""VeriHash Integrity Alert""
          },
          {
            ""type"": ""TextBlock"",
            ""text"": ""{summary}"",
            ""wrap"": true
          },
          {
            ""type"": ""FactSet"",
            ""facts"": [
              { ""title"": ""Folder"", ""value"": ""{directory}"" },
              { ""title"": ""Timestamp"", ""value"": ""{timestamp}"" }
            ]
          }
        ]
      }
    }
  ]
}"),
            new("Slack (Incoming Webhook)",
@"{
  ""text"": ""*VeriHash Integrity Alert*\nFolder: `{directory}`\n{summary}\nTime: {timestamp}""
}"),
            new("Discord (Webhook Embed)",
@"{
  ""username"": ""VeriHash"",
  ""embeds"": [
    {
      ""title"": ""VeriHash Integrity Alert"",
      ""description"": ""{summary}"",
      ""color"": 15158332,
      ""fields"": [
        { ""name"": ""Monitored Folder"", ""value"": ""{directory}"", ""inline"": false },
        { ""name"": ""Timestamp"", ""value"": ""{timestamp}"", ""inline"": false }
      ]
    }
  ]
}"),
            new("Splunk HEC / SIEM Event",
@"{
  ""sourcetype"": ""verihash:fim"",
  ""event"": {
    ""timestamp"": ""{timestamp}"",
    ""directory"": ""{directory}"",
    ""summary"": ""{summary}"",
    ""files"": {files}
  }
}")
        };

        private FluentCard _grpcCard = null!;
        private FluentToggleSwitch _swGrpc = null!;
        private FluentTextBox _txtGrpcEndpoint = null!;
        private FluentTextBox _txtGrpcServiceName = null!;
        private FluentTextBox _txtGrpcMethodName = null!;
        private FluentTextBox _txtGrpcAuthToken = null!;
        private ComboBox _cbGrpcBatchSize = null!;
        private FluentTextBox _txtGrpcResponse = null!;
        private FluentButton _bTestGrpc = null!;
        private FluentButton _bViewProto = null!;
        private FluentInfoIconButton _bGrpcHelp = null!;
        private FluentBadge _badgeGrpcStatus = null!;
        private readonly ToolTip _toolTip = new();

        private FluentButton _bOK = null!;
        private FluentButton _bCancel = null!;
        private TableLayoutPanel _footerPanel = null!;

        private bool _webhookVerified;
        private bool _isPopulating;

        private readonly List<Label> _primaryLabels = new();
        private readonly List<Label> _secondaryLabels = new();

        public NotificationSettings()
        {
            InitializeComponent();
            DoubleBuffered = true;

            BuildModernUI();
            PopulateValues();
            ApplyTheme();
            UpdateEnabledStates();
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

            var lblTitle = CreateLabel("Notification Settings", Windows11Theme.Title, true);
            lblTitle.Margin = new Padding(0, 0, 0, DpiScale(4));

            var lblSubtitle = CreateLabel("Control desktop popup alerts, HTTP webhooks, and gRPC endpoints, and test each channel.", Windows11Theme.Body, false);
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
            for (int r = 0; r < 4; r++)
                bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int inputH = Math.Max(DpiScale(34), TextRenderer.MeasureText("Ag", Windows11Theme.Mono).Height + DpiScale(14));

            // Card 1: Master Switch
            var masterCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, DpiScale(12)),
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(14))
            };

            var masterGrid = new TableLayoutPanel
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
            masterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            masterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            masterGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var masterText = CreateTitleDescStack(
                "Enable Notifications",
                "Turns all integrity alerts on or off (applies to Desktop Notifications, Webhooks, and gRPC)"
            );

            _swUseNotifications = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };
            _swUseNotifications.CheckedChanged += (_, _) => UpdateEnabledStates();

            masterGrid.Controls.Add(masterText, 0, 0);
            masterGrid.Controls.Add(_swUseNotifications, 1, 0);
            masterCard.Controls.Add(masterGrid);

            // Card 2: Desktop Notifications
            _desktopCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, DpiScale(12)),
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(14))
            };

            var desktopLayout = new TableLayoutPanel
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
            desktopLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            desktopLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            desktopLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var desktopHeader = CreateToggleHeaderRow(
                "Desktop Notifications",
                "Show a Windows 11 desktop popup when files change while VeriHash is minimized or in the tray",
                out _swDesktopNotifications
            );
            _swDesktopNotifications.CheckedChanged += (_, _) => UpdateEnabledStates();

            var desktopTestRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            _bTestDesktop = new FluentButton
            {
                Text = "Test Desktop Notification",
                Variant = FluentButtonVariant.Secondary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, DpiScale(10), 0)
            };
            _bTestDesktop.FitToText(minHeight: DpiScale(32));
            _bTestDesktop.Click += bTestDesktop_Click;

            _badgeDesktopTest = new FluentBadge
            {
                Text = "Ready",
                Tone = FluentBadgeTone.Neutral,
                ShowDot = true,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };

            desktopTestRow.Controls.Add(_bTestDesktop);
            desktopTestRow.Controls.Add(_badgeDesktopTest);

            desktopLayout.Controls.Add(desktopHeader, 0, 0);
            desktopLayout.Controls.Add(desktopTestRow, 0, 1);
            _desktopCard.Controls.Add(desktopLayout);

            // Card 3: Webhook Alerts
            _webhookCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, DpiScale(12)),
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(16))
            };

            var webhookLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 10,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            webhookLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 0: Toggle row
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 1: URL label
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 2: URL input
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 3: Preset picker row
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 4: Max files cap row
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 5: Payload label
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DpiScale(124))); // 6: Payload input
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 7: Test action row
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // 8: Response label
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DpiScale(74))); // 9: Response output

            var webhookHeader = CreateToggleHeaderRow(
                "Webhook Alerts",
                "POST a JSON payload to a custom HTTP/HTTPS endpoint when changes are detected",
                out _swWebhook
            );
            _swWebhook.CheckedChanged += (_, _) =>
            {
                if (!_isPopulating && _swWebhook.Checked)
                    _webhookVerified = false;
                UpdateEnabledStates();
            };
            webhookLayout.Controls.Add(webhookHeader, 0, 0);

            var lblUrl = CreateLabel("Webhook URL", Windows11Theme.CaptionStrong, true);
            lblUrl.Margin = new Padding(0, DpiScale(2), 0, DpiScale(4));
            webhookLayout.Controls.Add(lblUrl, 0, 1);

            _txtWebhookURL = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Height = inputH,
                UseMonospace = true,
                PlaceholderText = "https://hooks.example.com/verihash",
                Margin = new Padding(0, 0, 0, DpiScale(8))
            };
            _txtWebhookURL.TextChanged += (_, _) =>
            {
                if (!_isPopulating && _swUseNotifications.Checked && _swWebhook.Checked)
                {
                    _webhookVerified = false;
                    UpdateEnabledStates();
                }
            };
            webhookLayout.Controls.Add(_txtWebhookURL, 0, 2);

            // Row 3: Common payload preset dropdown
            var presetRow = new TableLayoutPanel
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
            presetRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            presetRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            presetRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblPreset = CreateLabel("Payload Preset", Windows11Theme.CaptionStrong, true);
            lblPreset.Anchor = AnchorStyles.Left;
            lblPreset.Margin = new Padding(0, DpiScale(4), DpiScale(12), DpiScale(4));

            _cbWebhookPreset = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Windows11Theme.Body,
                Margin = Padding.Empty
            };
            _cbWebhookPreset.Items.AddRange(WebhookPresets);
            _cbWebhookPreset.SelectedIndex = 0;
            _cbWebhookPreset.SelectedIndexChanged += (_, _) =>
            {
                if (_isPopulating) return;
                if (_cbWebhookPreset.SelectedItem is WebhookPreset preset && !string.IsNullOrEmpty(preset.Template))
                {
                    _txtWebhookJSON.Text = preset.Template;
                }
            };

            presetRow.Controls.Add(lblPreset, 0, 0);
            presetRow.Controls.Add(_cbWebhookPreset, 1, 0);
            webhookLayout.Controls.Add(presetRow, 0, 3);

            // Row 4: Max files cap dropdown to prevent oversized webhook payloads
            var maxFilesRow = new TableLayoutPanel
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
            maxFilesRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            maxFilesRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            maxFilesRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblMaxFiles = CreateLabel("Max Files in Payload", Windows11Theme.CaptionStrong, true);
            lblMaxFiles.Anchor = AnchorStyles.Left;
            lblMaxFiles.Margin = new Padding(0, DpiScale(4), DpiScale(12), DpiScale(4));

            _cbWebhookMaxFiles = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Windows11Theme.Body,
                Margin = Padding.Empty
            };
            _cbWebhookMaxFiles.Items.AddRange(WebhookMaxFileOptions);
            _toolTip.SetToolTip(
                _cbWebhookMaxFiles,
                "Limits how many filenames are included in {files} during large change bursts. {summary} is always capped under 900 characters for Discord, PagerDuty, Slack, and Teams compatibility."
            );

            maxFilesRow.Controls.Add(lblMaxFiles, 0, 0);
            maxFilesRow.Controls.Add(_cbWebhookMaxFiles, 1, 0);
            webhookLayout.Controls.Add(maxFilesRow, 0, 4);

            var payloadHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, DpiScale(4)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            payloadHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            payloadHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            payloadHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblPayload = CreateLabel("JSON Payload Template", Windows11Theme.CaptionStrong, true);
            lblPayload.Anchor = AnchorStyles.Left;
            var lblTokens = CreateLabel("Tokens: {timestamp}, {directory}, {summary}, {files}", Windows11Theme.Caption, false);
            lblTokens.Anchor = AnchorStyles.Right;

            payloadHeader.Controls.Add(lblPayload, 0, 0);
            payloadHeader.Controls.Add(lblTokens, 1, 0);
            webhookLayout.Controls.Add(payloadHeader, 0, 5);

            _txtWebhookJSON = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                UseMonospace = true,
                Margin = new Padding(0, 0, 0, DpiScale(8))
            };
            webhookLayout.Controls.Add(_txtWebhookJSON, 0, 6);

            var testRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0, 0, 0, DpiScale(8)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            _bTestWebhook = new FluentButton
            {
                Text = "Test Webhook",
                Variant = FluentButtonVariant.Secondary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, DpiScale(10), 0)
            };
            _bTestWebhook.FitToText(minWidth: DpiScale(120), minHeight: DpiScale(32));
            _bTestWebhook.Click += bTestWebhook_Click;

            _badgeTestStatus = new FluentBadge
            {
                Text = "Disabled",
                Tone = FluentBadgeTone.Neutral,
                ShowDot = true,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };

            testRow.Controls.Add(_bTestWebhook);
            testRow.Controls.Add(_badgeTestStatus);
            webhookLayout.Controls.Add(testRow, 0, 7);

            var lblResponse = CreateLabel("Response", Windows11Theme.CaptionStrong, true);
            lblResponse.Margin = new Padding(0, 0, 0, DpiScale(4));
            webhookLayout.Controls.Add(lblResponse, 0, 8);

            _txtWebhookResponse = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                UseMonospace = true,
                PlaceholderText = "Run 'Test Webhook' to verify connectivity and inspect the server response...",
                Margin = Padding.Empty
            };
            webhookLayout.Controls.Add(_txtWebhookResponse, 0, 9);

            _webhookCard.Controls.Add(webhookLayout);

            // Card 4: gRPC Alerts
            _grpcCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(16))
            };

            var grpcLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 10,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            grpcLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 9; r++)
                grpcLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grpcLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DpiScale(74))); // gRPC response

            var grpcHeader = new TableLayoutPanel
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
            grpcHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            grpcHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grpcHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var grpcTitleStack = CreateTitleDescStack(
                "gRPC Alerts (HTTP/2 + Protobuf)",
                "Send structured integrity alert messages over HTTP/2 to a remote gRPC server"
            );

            var grpcHeaderControls = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(DpiScale(12), 0, 0, 0),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            int helpSize = DpiScale(28);
            _bGrpcHelp = new FluentInfoIconButton
            {
                Size = new Size(helpSize, helpSize),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            _bGrpcHelp.Click += (_, _) => ShowGrpcHelpDialog();
            _toolTip.SetToolTip(_bGrpcHelp, "How to configure gRPC notifications");

            _swGrpc = new FluentToggleSwitch
            {
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };
            _swGrpc.CheckedChanged += (_, _) => UpdateEnabledStates();

            grpcHeaderControls.Controls.Add(_bGrpcHelp);
            grpcHeaderControls.Controls.Add(_swGrpc);

            grpcHeader.Controls.Add(grpcTitleStack, 0, 0);
            grpcHeader.Controls.Add(grpcHeaderControls, 1, 0);
            grpcLayout.Controls.Add(grpcHeader, 0, 0);

            var lblGrpcEndpoint = CreateLabel("gRPC Server Endpoint", Windows11Theme.CaptionStrong, true);
            lblGrpcEndpoint.Margin = new Padding(0, DpiScale(2), 0, DpiScale(4));
            grpcLayout.Controls.Add(lblGrpcEndpoint, 0, 1);

            _txtGrpcEndpoint = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Height = inputH,
                UseMonospace = true,
                PlaceholderText = "https://alerts.example.com:5001  (or http://localhost:5000 for h2c)",
                Margin = new Padding(0, 0, 0, DpiScale(8))
            };
            _txtGrpcEndpoint.TextChanged += (_, _) =>
            {
                if (!_isPopulating)
                    UpdateEnabledStates();
            };
            grpcLayout.Controls.Add(_txtGrpcEndpoint, 0, 2);

            // Row 3: Editable Package.Service and RPC Method side-by-side
            var grpcContractGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2,
                Margin = new Padding(0, 0, 0, DpiScale(8)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            grpcContractGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            grpcContractGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            grpcContractGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grpcContractGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblGrpcService = CreateLabel("Package & Service Name", Windows11Theme.CaptionStrong, true);
            lblGrpcService.Margin = new Padding(0, 0, DpiScale(8), DpiScale(4));
            var lblGrpcMethod = CreateLabel("RPC Method Name", Windows11Theme.CaptionStrong, true);
            lblGrpcMethod.Margin = new Padding(0, 0, 0, DpiScale(4));

            _txtGrpcServiceName = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Height = inputH,
                UseMonospace = true,
                PlaceholderText = GrpcAlertClient.DefaultServiceName,
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };

            _txtGrpcMethodName = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Height = inputH,
                UseMonospace = true,
                PlaceholderText = GrpcAlertClient.DefaultMethodName,
                Margin = Padding.Empty
            };

            grpcContractGrid.Controls.Add(lblGrpcService, 0, 0);
            grpcContractGrid.Controls.Add(lblGrpcMethod, 1, 0);
            grpcContractGrid.Controls.Add(_txtGrpcServiceName, 0, 1);
            grpcContractGrid.Controls.Add(_txtGrpcMethodName, 1, 1);
            grpcLayout.Controls.Add(grpcContractGrid, 0, 3);

            var lblGrpcToken = CreateLabel("Bearer Token (Optional)", Windows11Theme.CaptionStrong, true);
            lblGrpcToken.Margin = new Padding(0, 0, 0, DpiScale(4));
            grpcLayout.Controls.Add(lblGrpcToken, 0, 4);

            _txtGrpcAuthToken = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Height = inputH,
                UseMonospace = true,
                UseSystemPasswordChar = true,
                PlaceholderText = "Optional Authorization: Bearer <token> metadata header",
                Margin = new Padding(0, 0, 0, DpiScale(8))
            };
            grpcLayout.Controls.Add(_txtGrpcAuthToken, 0, 5);

            // Row 6: Automatic gRPC batching for large change sets
            var grpcBatchRow = new TableLayoutPanel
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
            grpcBatchRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grpcBatchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            grpcBatchRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblGrpcBatch = CreateLabel("Large Alert Batching", Windows11Theme.CaptionStrong, true);
            lblGrpcBatch.Anchor = AnchorStyles.Left;
            lblGrpcBatch.Margin = new Padding(0, DpiScale(4), DpiScale(12), DpiScale(4));

            _cbGrpcBatchSize = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Windows11Theme.Body,
                Margin = Padding.Empty
            };
            _cbGrpcBatchSize.Items.AddRange(GrpcBatchSizeOptions);
            _toolTip.SetToolTip(
                _cbGrpcBatchSize,
                "Automatically splits large file-change alerts into sequential gRPC batches with shared batch_id, batch_index, batch_total, and total_changes fields."
            );

            grpcBatchRow.Controls.Add(lblGrpcBatch, 0, 0);
            grpcBatchRow.Controls.Add(_cbGrpcBatchSize, 1, 0);
            grpcLayout.Controls.Add(grpcBatchRow, 0, 6);

            var grpcTestRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0, 0, 0, DpiScale(8)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            _bTestGrpc = new FluentButton
            {
                Text = "Test gRPC",
                Variant = FluentButtonVariant.Secondary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            _bTestGrpc.FitToText(minWidth: DpiScale(104), minHeight: DpiScale(32));
            _bTestGrpc.Click += bTestGrpc_Click;

            _bViewProto = new FluentButton
            {
                Text = "View / Export Schema...",
                Variant = FluentButtonVariant.Subtle,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, DpiScale(10), 0)
            };
            _bViewProto.FitToText(minHeight: DpiScale(32));
            _bViewProto.Click += bViewProto_Click;

            _badgeGrpcStatus = new FluentBadge
            {
                Text = "Disabled",
                Tone = FluentBadgeTone.Neutral,
                ShowDot = true,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };

            grpcTestRow.Controls.Add(_bTestGrpc);
            grpcTestRow.Controls.Add(_bViewProto);
            grpcTestRow.Controls.Add(_badgeGrpcStatus);
            grpcLayout.Controls.Add(grpcTestRow, 0, 7);

            var lblGrpcResp = CreateLabel("gRPC Response", Windows11Theme.CaptionStrong, true);
            lblGrpcResp.Margin = new Padding(0, 0, 0, DpiScale(4));
            grpcLayout.Controls.Add(lblGrpcResp, 0, 8);

            _txtGrpcResponse = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                UseMonospace = true,
                PlaceholderText = "Run 'Test gRPC' to send a sample Protobuf alert over HTTP/2 and inspect grpc-status...",
                Margin = Padding.Empty
            };
            grpcLayout.Controls.Add(_txtGrpcResponse, 0, 9);

            _grpcCard.Controls.Add(grpcLayout);

            bodyStack.Controls.Add(masterCard, 0, 0);
            bodyStack.Controls.Add(_desktopCard, 0, 1);
            bodyStack.Controls.Add(_webhookCard, 0, 2);
            bodyStack.Controls.Add(_grpcCard, 0, 3);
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

        private TableLayoutPanel CreateToggleHeaderRow(string title, string description, out FluentToggleSwitch toggle)
        {
            var header = new TableLayoutPanel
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
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var titleStack = CreateTitleDescStack(title, description);
            toggle = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };

            header.Controls.Add(titleStack, 0, 0);
            header.Controls.Add(toggle, 1, 0);
            return header;
        }

        private TableLayoutPanel CreateTitleDescStack(string title, string description)
        {
            var stack = new TableLayoutPanel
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
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblTitle = CreateLabel(title, Windows11Theme.BodyStrong, true);
            lblTitle.Margin = new Padding(0, 0, 0, DpiScale(2));
            var lblDesc = CreateLabel(description, Windows11Theme.Caption, false);
            lblDesc.Margin = Padding.Empty;

            stack.Controls.Add(lblTitle, 0, 0);
            stack.Controls.Add(lblDesc, 0, 1);
            return stack;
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

        private void PopulateValues()
        {
            _isPopulating = true;
            try
            {
                _swUseNotifications.Checked = Properties.Settings.Default.useNotifications;
                _swDesktopNotifications.Checked = Properties.Settings.Default.useDesktopNotifications;

                _swWebhook.Checked = Properties.Settings.Default.useWebhooks;
                _txtWebhookURL.Text = Properties.Settings.Default.webhookUrl ?? string.Empty;
                _txtWebhookJSON.Text = string.IsNullOrWhiteSpace(Properties.Settings.Default.webhookPayloadTemplate)
                    ? Globals.webhookPayloadTemplate
                    : Properties.Settings.Default.webhookPayloadTemplate;
                SelectIntOption(_cbWebhookMaxFiles, WebhookMaxFileOptions, Properties.Settings.Default.webhookMaxFiles, Globals.DefaultWebhookMaxFiles);

                _swGrpc.Checked = Properties.Settings.Default.useGrpc;
                _txtGrpcEndpoint.Text = Properties.Settings.Default.grpcEndpoint ?? string.Empty;
                var (svcName, mthName) = GrpcAlertClient.ParseMethodPath(Properties.Settings.Default.grpcMethodPath);
                _txtGrpcServiceName.Text = svcName;
                _txtGrpcMethodName.Text = mthName;
                _txtGrpcAuthToken.Text = Properties.Settings.Default.grpcAuthToken ?? string.Empty;
                SelectIntOption(_cbGrpcBatchSize, GrpcBatchSizeOptions, Properties.Settings.Default.grpcMaxFilesPerBatch, GrpcAlertClient.DefaultMaxFilesPerBatch);

                _webhookVerified = _swWebhook.Checked && !string.IsNullOrWhiteSpace(_txtWebhookURL.Text);
            }
            finally
            {
                _isPopulating = false;
            }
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

            _cbWebhookPreset.BackColor = palette.InputBackground;
            _cbWebhookPreset.ForeColor = palette.TextPrimary;
            _cbWebhookMaxFiles.BackColor = palette.InputBackground;
            _cbWebhookMaxFiles.ForeColor = palette.TextPrimary;
            _cbGrpcBatchSize.BackColor = palette.InputBackground;
            _cbGrpcBatchSize.ForeColor = palette.TextPrimary;

            _txtWebhookURL.ApplyTheme();
            _txtWebhookJSON.ApplyTheme();
            _txtWebhookResponse.ApplyTheme();
            _txtGrpcEndpoint.ApplyTheme();
            _txtGrpcServiceName.ApplyTheme();
            _txtGrpcMethodName.ApplyTheme();
            _txtGrpcAuthToken.ApplyTheme();
            _txtGrpcResponse.ApplyTheme();
        }

        private static void SelectIntOption(ComboBox cb, IntChoiceOption[] options, int savedValue, int fallbackValue)
        {
            int idx = Array.FindIndex(options, o => o.Value == savedValue);
            if (idx < 0)
                idx = Array.FindIndex(options, o => o.Value == fallbackValue);
            cb.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private static bool IsValidHttpEndpoint(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
                   !string.IsNullOrWhiteSpace(uri.Host);
        }

        private void UpdateEnabledStates()
        {
            bool masterOn = _swUseNotifications.Checked;

            // Desktop card
            _desktopCard.Enabled = masterOn;
            bool desktopOn = masterOn && _swDesktopNotifications.Checked;
            _bTestDesktop.Enabled = desktopOn;
            if (!desktopOn)
            {
                _badgeDesktopTest.Text = "Disabled";
                _badgeDesktopTest.Tone = FluentBadgeTone.Neutral;
            }
            else if (_badgeDesktopTest.Text == "Disabled" || _badgeDesktopTest.Text == "Ready")
            {
                _badgeDesktopTest.Text = "Enabled";
                _badgeDesktopTest.Tone = FluentBadgeTone.Success;
            }

            // Webhook card
            _webhookCard.Enabled = masterOn;
            bool webhookOn = masterOn && _swWebhook.Checked;
            _txtWebhookURL.Enabled = webhookOn;
            _cbWebhookPreset.Enabled = webhookOn;
            _cbWebhookMaxFiles.Enabled = webhookOn;
            _txtWebhookJSON.Enabled = webhookOn;
            _bTestWebhook.Enabled = webhookOn;

            if (!webhookOn)
            {
                _badgeTestStatus.Text = "Disabled";
                _badgeTestStatus.Tone = FluentBadgeTone.Neutral;
            }
            else if (_webhookVerified)
            {
                if (_badgeTestStatus.Text == "Disabled" || _badgeTestStatus.Text == "Test required")
                {
                    _badgeTestStatus.Text = "Enabled";
                    _badgeTestStatus.Tone = FluentBadgeTone.Success;
                }
            }
            else
            {
                _badgeTestStatus.Text = "Test required";
                _badgeTestStatus.Tone = FluentBadgeTone.Warning;
            }

            // gRPC card
            _grpcCard.Enabled = masterOn;
            bool grpcOn = masterOn && _swGrpc.Checked;
            bool grpcEndpointValid = IsValidHttpEndpoint(_txtGrpcEndpoint.Text);
            _txtGrpcEndpoint.Enabled = grpcOn;
            _txtGrpcServiceName.Enabled = grpcOn;
            _txtGrpcMethodName.Enabled = grpcOn;
            _txtGrpcAuthToken.Enabled = grpcOn;
            _cbGrpcBatchSize.Enabled = grpcOn;
            _bTestGrpc.Enabled = grpcOn && grpcEndpointValid;
            _bViewProto.Enabled = grpcOn;
            _bGrpcHelp.Enabled = masterOn;

            if (!grpcOn)
            {
                _badgeGrpcStatus.Text = "Disabled";
                _badgeGrpcStatus.Tone = FluentBadgeTone.Neutral;
            }
            else if (string.IsNullOrWhiteSpace(_txtGrpcEndpoint.Text))
            {
                _badgeGrpcStatus.Text = "Endpoint required";
                _badgeGrpcStatus.Tone = FluentBadgeTone.Warning;
            }
            else if (!grpcEndpointValid)
            {
                _badgeGrpcStatus.Text = "Invalid endpoint";
                _badgeGrpcStatus.Tone = FluentBadgeTone.Danger;
            }
            else if (_badgeGrpcStatus.Text == "Disabled" ||
                     _badgeGrpcStatus.Text == "Endpoint required" ||
                     _badgeGrpcStatus.Text == "Invalid endpoint")
            {
                _badgeGrpcStatus.Text = "Enabled";
                _badgeGrpcStatus.Tone = FluentBadgeTone.Success;
            }

            _bOK.Enabled = !webhookOn || _webhookVerified;
        }

        private void bTestDesktop_Click(object? sender, EventArgs e)
        {
            string sampleFolder = string.IsNullOrWhiteSpace(Globals.directoryToCheck)
                ? "Monitored Folder (Test)"
                : Globals.directoryToCheck;

            DesktopToastNotification.ShowAlert(
                sampleFolder,
                added: new[] { "new-file.txt" },
                modified: new[] { "sample-document.docx" },
                renamed: new[] { new RenamedFile("old-name.txt", "new-name.txt") },
                deleted: Array.Empty<string>(),
                onOpenApp: () =>
                {
                    if (!IsDisposed)
                        Activate();
                }
            );

            _badgeDesktopTest.Text = "Test notification displayed";
            _badgeDesktopTest.Tone = FluentBadgeTone.Accent;
        }

        private void bOK_Click(object? sender, EventArgs e)
        {
            bool grpcEnabled = _swUseNotifications.Checked && _swGrpc.Checked;
            string grpcEndpoint = _txtGrpcEndpoint.Text.Trim();
            if (grpcEnabled &&
                (string.IsNullOrWhiteSpace(grpcEndpoint) ||
                 !Uri.TryCreate(grpcEndpoint, UriKind.Absolute, out var grpcUri) ||
                 (grpcUri.Scheme != Uri.UriSchemeHttp && grpcUri.Scheme != Uri.UriSchemeHttps)))
            {
                MessageBox.Show(
                    "Please enter a valid http:// or https:// gRPC Server Endpoint before saving (or disable gRPC Alerts).",
                    "Invalid gRPC Endpoint",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            string grpcMethod = GrpcAlertClient.BuildMethodPath(_txtGrpcServiceName.Text, _txtGrpcMethodName.Text);

            Globals.useNotifications = _swUseNotifications.Checked;
            Globals.useDesktopNotifications = _swDesktopNotifications.Checked;
            Globals.useWebhooks = _swWebhook.Checked;
            Globals.webhookURL = _txtWebhookURL.Text;
            Globals.webhookPayloadTemplate = _txtWebhookJSON.Text;
            Globals.webhookMaxFiles = (_cbWebhookMaxFiles.SelectedItem as IntChoiceOption)?.Value ?? Globals.DefaultWebhookMaxFiles;
            Globals.useGrpc = _swGrpc.Checked;
            Globals.grpcEndpoint = grpcEndpoint;
            Globals.grpcMethodPath = grpcMethod;
            Globals.grpcAuthToken = _txtGrpcAuthToken.Text.Trim();
            Globals.grpcMaxFilesPerBatch = (_cbGrpcBatchSize.SelectedItem as IntChoiceOption)?.Value ?? GrpcAlertClient.DefaultMaxFilesPerBatch;

            Properties.Settings.Default.useNotifications = Globals.useNotifications;
            Properties.Settings.Default.useDesktopNotifications = Globals.useDesktopNotifications;
            Properties.Settings.Default.useWebhooks = Globals.useWebhooks;
            Properties.Settings.Default.webhookUrl = Globals.webhookURL;
            Properties.Settings.Default.webhookPayloadTemplate = Globals.webhookPayloadTemplate;
            Properties.Settings.Default.webhookMaxFiles = Globals.webhookMaxFiles;
            Properties.Settings.Default.useGrpc = Globals.useGrpc;
            Properties.Settings.Default.grpcEndpoint = Globals.grpcEndpoint;
            Properties.Settings.Default.grpcMethodPath = Globals.grpcMethodPath;
            Properties.Settings.Default.grpcAuthToken = Globals.grpcAuthToken;
            Properties.Settings.Default.grpcMaxFilesPerBatch = Globals.grpcMaxFilesPerBatch;

            Debug.WriteLine($"Notification settings saved. Master={Globals.useNotifications}, Desktop={Globals.useDesktopNotifications}, Webhook={Globals.useWebhooks}, gRPC={Globals.useGrpc}");

            Properties.Settings.Default.Save();

            DialogResult = DialogResult.OK;
            Close();
        }

        private async void bTestWebhook_Click(object? sender, EventArgs e)
        {
            string url = _txtWebhookURL.Text.Trim();
            string payload = _txtWebhookJSON.Text;

            if (string.IsNullOrWhiteSpace(url) ||
                !Uri.TryCreate(url, UriKind.Absolute, out var parsedUri) ||
                (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
            {
                _badgeTestStatus.Text = "Invalid URL";
                _badgeTestStatus.Tone = FluentBadgeTone.Danger;
                _txtWebhookResponse.Text = "Please enter a valid http:// or https:// webhook URL before testing.";
                _webhookVerified = false;
                _bOK.Enabled = false;
                return;
            }

            _bTestWebhook.Enabled = false;
            _badgeTestStatus.Text = "Testing...";
            _badgeTestStatus.Tone = FluentBadgeTone.Accent;
            _txtWebhookResponse.Text = "Sending test POST request...";

            try
            {
                int previewMaxFiles = (_cbWebhookMaxFiles.SelectedItem as IntChoiceOption)?.Value ?? Globals.DefaultWebhookMaxFiles;
                string renderedPayload = Globals.RenderWebhookPayload(
                    payload,
                    Globals.directoryToCheck ?? "C:\\MonitoredFolder",
                    added: Array.Empty<string>(),
                    changed: new[] { "verihash-test.txt" },
                    renamed: Array.Empty<RenamedFile>(),
                    deleted: Array.Empty<string>(),
                    maxFilesOverride: previewMaxFiles
                );

                using var content = new StringContent(renderedPayload, Encoding.UTF8, "application/json");
                using var response = await Globals.SharedHttpClient.PostAsync(parsedUri, content);
                string body = await response.Content.ReadAsStringAsync();

                _txtWebhookResponse.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}{Environment.NewLine}{body}";

                if (response.IsSuccessStatusCode)
                {
                    _webhookVerified = true;
                    _badgeTestStatus.Text = $"Success ({(int)response.StatusCode})";
                    _badgeTestStatus.Tone = FluentBadgeTone.Success;
                    _bOK.Enabled = true;
                }
                else
                {
                    _webhookVerified = false;
                    _badgeTestStatus.Text = $"Failed ({(int)response.StatusCode})";
                    _badgeTestStatus.Tone = FluentBadgeTone.Danger;
                    _bOK.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                _txtWebhookResponse.Text = ex.Message;
                _webhookVerified = false;
                _badgeTestStatus.Text = "Connection failed";
                _badgeTestStatus.Tone = FluentBadgeTone.Danger;
                _bOK.Enabled = false;
            }
            finally
            {
                _bTestWebhook.Enabled = _swUseNotifications.Checked && _swWebhook.Checked;
            }
        }

        private void ShowGrpcHelpDialog()
        {
            var palette = Windows11Theme.Current;

            using var dlg = new Form
            {
                Text = "How to Configure gRPC Notifications",
                AutoScaleDimensions = new SizeF(96F, 96F),
                AutoScaleMode = AutoScaleMode.Dpi,
                ClientSize = new Size(DpiScale(580), DpiScale(440)),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = palette.WindowBackground
            };
            dlg.HandleCreated += (_, _) => Windows11Theme.ApplyWindowChrome(dlg);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Header
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(DpiScale(22), DpiScale(16), DpiScale(22), DpiScale(8)),
                Margin = Padding.Empty,
                BackColor = Color.Transparent
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            header.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "New to gRPC? Setup Guide",
                Font = Windows11Theme.Title,
                ForeColor = palette.TextPrimary,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, DpiScale(4))
            }, 0, 0);

            header.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "A quick overview of gRPC notifications and how to connect VeriHash to your server.",
                Font = Windows11Theme.Body,
                ForeColor = palette.TextSecondary,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            }, 0, 1);

            // Body
            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(DpiScale(22), DpiScale(6), DpiScale(22), DpiScale(12)),
                BackColor = Color.Transparent
            };

            var infoCard = new FluentCard
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                CustomFillColor = palette.AccentSubtleFill,
                CustomBorderColor = palette.CardBorder,
                CornerRadius = 8,
                Padding = new Padding(DpiScale(16), DpiScale(14), DpiScale(16), DpiScale(14))
            };
            infoCard.Paint += (_, pe) =>
            {
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var barRect = new RectangleF(1f, 10f, DpiScale(3), infoCard.Height - 20f);
                using var barPath = Windows11Theme.CreateRoundedRectPath(barRect, DpiScale(2));
                using var barBrush = new SolidBrush(palette.Accent);
                pe.Graphics.FillPath(barBrush, barPath);
            };

            var infoGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(4), 0, 0, 0),
                BackColor = Color.Transparent
            };
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var infoIcon = new Panel
            {
                Size = new Size(DpiScale(22), DpiScale(22)),
                Margin = new Padding(0, DpiScale(1), DpiScale(12), 0),
                BackColor = Color.Transparent
            };
            infoIcon.Paint += (_, pe) =>
            {
                var g = pe.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var circle = new RectangleF(1f, 1f, infoIcon.Width - 2.5f, infoIcon.Height - 2.5f);
                using var fillBrush = new SolidBrush(palette.Accent);
                g.FillEllipse(fillBrush, circle);
                TextRenderer.DrawText(
                    g,
                    "i",
                    Windows11Theme.CaptionStrong,
                    infoIcon.ClientRectangle,
                    palette.AccentText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                );
            };

            var textStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 6,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            textStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 6; r++)
                textStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int maxW = DpiScale(450);

            Label MakeInfoLine(string text, Font font, Color color, int bottomSpace) => new()
            {
                AutoSize = true,
                MaximumSize = new Size(maxW, 0),
                Text = text,
                Font = font,
                ForeColor = color,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, DpiScale(bottomSpace))
            };

            textStack.Controls.Add(MakeInfoLine("What is gRPC?", Windows11Theme.BodyStrong, palette.TextPrimary, 4), 0, 0);
            textStack.Controls.Add(MakeInfoLine(
                "gRPC is a fast, structured way for VeriHash to send file-change alerts directly to another application or monitoring server over HTTP/2 — similar to a webhook, but using a compact binary message format (Protobuf) instead of JSON.",
                Windows11Theme.Body, palette.TextSecondary, 10), 0, 1);
            textStack.Controls.Add(MakeInfoLine(
                "1. Server Endpoint — Enter the address of your receiving gRPC server (for example, https://alerts.company.com:5001 for encrypted TLS, or http://localhost:5000 for local testing).",
                Windows11Theme.Body, palette.TextPrimary, 6), 0, 2);
            textStack.Controls.Add(MakeInfoLine(
                "2. Service & Method Names — Keep Package & Service Name (verihash.v1.AlertService) and RPC Method Name (SendFileAlert) at their defaults unless your server uses custom names.",
                Windows11Theme.Body, palette.TextPrimary, 6), 0, 3);
            textStack.Controls.Add(MakeInfoLine(
                "3. Share the Schema — Click 'View / Export Schema...' to copy or save the .proto file so your developer or server knows the exact alert fields VeriHash sends.",
                Windows11Theme.Body, palette.TextPrimary, 6), 0, 4);
            textStack.Controls.Add(MakeInfoLine(
                "4. Authenticate & Test — If your server requires a token, paste it in Bearer Token, then click 'Test gRPC'. A status of 'OK (gRPC 0)' confirms the connection works.",
                Windows11Theme.Body, palette.TextPrimary, 0), 0, 5);

            infoGrid.Controls.Add(infoIcon, 0, 0);
            infoGrid.Controls.Add(textStack, 1, 0);
            infoCard.Controls.Add(infoGrid);
            bodyWrap.Controls.Add(infoCard);

            // Footer
            int btnH = DpiScale(34);
            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, btnH + DpiScale(24)),
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(22), DpiScale(12), DpiScale(22), DpiScale(12)),
                BackColor = palette.FooterBackground
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            footer.Paint += (_, pe) =>
            {
                using var pen = new Pen(Windows11Theme.Current.SubtleDivider, 1f);
                pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            var btnSchema = new FluentButton
            {
                Text = "View / Export Schema...",
                Variant = FluentButtonVariant.Secondary,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };
            btnSchema.FitToText(minHeight: btnH);
            btnSchema.Click += (_, _) =>
            {
                string proto = GrpcAlertClient.GenerateProtoDefinition(_txtGrpcServiceName.Text, _txtGrpcMethodName.Text);
                ShowProtoSchemaDialog(proto);
            };

            var btnClose = new FluentButton
            {
                Text = "Close",
                Variant = FluentButtonVariant.Primary,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty
            };
            btnClose.FitToText(minWidth: DpiScale(88), minHeight: btnH);
            btnClose.Click += (_, _) => dlg.Close();

            footer.Controls.Add(btnSchema, 0, 0);
            footer.Controls.Add(btnClose, 1, 0);

            dlg.AcceptButton = btnClose;
            dlg.CancelButton = btnClose;

            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(bodyWrap, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            dlg.Controls.Add(layout);

            dlg.ShowDialog(this);
        }

        private void bViewProto_Click(object? sender, EventArgs e)
        {
            string protoContent = GrpcAlertClient.GenerateProtoDefinition(_txtGrpcServiceName.Text, _txtGrpcMethodName.Text);
            ShowProtoSchemaDialog(protoContent);
        }

        private void ShowProtoSchemaDialog(string protoContent)
        {
            var palette = Windows11Theme.Current;

            using var dlg = new Form
            {
                Text = "gRPC Protobuf Schema",
                AutoScaleDimensions = new SizeF(96F, 96F),
                AutoScaleMode = AutoScaleMode.Dpi,
                ClientSize = new Size(DpiScale(600), DpiScale(520)),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = palette.WindowBackground
            };
            dlg.HandleCreated += (_, _) => Windows11Theme.ApplyWindowChrome(dlg);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Header
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(DpiScale(20), DpiScale(14), DpiScale(20), DpiScale(8)),
                Margin = Padding.Empty,
                BackColor = Color.Transparent
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            header.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "gRPC Message Schema (.proto)",
                Font = Windows11Theme.Subtitle,
                ForeColor = palette.TextPrimary,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, DpiScale(4))
            }, 0, 0);

            header.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "Use this Protobuf v3 contract to implement or generate your receiving gRPC AlertService.",
                Font = Windows11Theme.Caption,
                ForeColor = palette.TextSecondary,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            }, 0, 1);

            // Body code box
            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(DpiScale(20), DpiScale(4), DpiScale(20), DpiScale(12)),
                BackColor = Color.Transparent
            };

            var protoBox = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                UseMonospace = true,
                Text = protoContent
            };
            protoBox.ApplyTheme();
            bodyWrap.Controls.Add(protoBox);

            // Footer
            int btnH = DpiScale(34);
            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, btnH + DpiScale(24)),
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(20), DpiScale(12), DpiScale(20), DpiScale(12)),
                BackColor = palette.FooterBackground
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            footer.Paint += (_, pe) =>
            {
                using var pen = new Pen(Windows11Theme.Current.SubtleDivider, 1f);
                pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            var leftBtns = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            var btnCopy = new FluentButton
            {
                Text = "Copy .proto",
                Variant = FluentButtonVariant.Secondary,
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            btnCopy.FitToText(minHeight: btnH);
            btnCopy.Click += async (_, _) =>
            {
                Clipboard.SetText(protoContent);
                btnCopy.Text = "Copied!";
                await System.Threading.Tasks.Task.Delay(1200);
                if (!btnCopy.IsDisposed) btnCopy.Text = "Copy .proto";
            };

            var btnExport = new FluentButton
            {
                Text = "Save .proto File...",
                Variant = FluentButtonVariant.Secondary,
                Margin = Padding.Empty
            };
            btnExport.FitToText(minHeight: btnH);
            btnExport.Click += (_, _) =>
            {
                using var sfd = new SaveFileDialog
                {
                    Title = "Save gRPC Protobuf Schema",
                    Filter = "Protobuf files (*.proto)|*.proto|All files (*.*)|*.*",
                    FileName = "verihash_alerts.proto"
                };
                if (sfd.ShowDialog(dlg) == DialogResult.OK)
                {
                    System.IO.File.WriteAllText(sfd.FileName, protoContent, Encoding.UTF8);
                }
            };

            leftBtns.Controls.Add(btnCopy);
            leftBtns.Controls.Add(btnExport);

            var btnClose = new FluentButton
            {
                Text = "Close",
                Variant = FluentButtonVariant.Primary,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty
            };
            btnClose.FitToText(minWidth: DpiScale(88), minHeight: btnH);
            btnClose.Click += (_, _) => dlg.Close();

            footer.Controls.Add(leftBtns, 0, 0);
            footer.Controls.Add(btnClose, 1, 0);

            dlg.AcceptButton = btnClose;
            dlg.CancelButton = btnClose;

            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(bodyWrap, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            dlg.Controls.Add(layout);

            dlg.ShowDialog(this);
        }

        private async void bTestGrpc_Click(object? sender, EventArgs e)
        {
            string endpoint = _txtGrpcEndpoint.Text.Trim();
            string methodPath = GrpcAlertClient.BuildMethodPath(_txtGrpcServiceName.Text, _txtGrpcMethodName.Text);
            string token = _txtGrpcAuthToken.Text.Trim();

            if (string.IsNullOrWhiteSpace(endpoint) ||
                !Uri.TryCreate(endpoint, UriKind.Absolute, out var parsedUri) ||
                (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
            {
                _badgeGrpcStatus.Text = "Invalid endpoint";
                _badgeGrpcStatus.Tone = FluentBadgeTone.Danger;
                _txtGrpcResponse.Text = "Please enter a valid http:// or https:// gRPC endpoint URL before testing.";
                return;
            }

            _bTestGrpc.Enabled = false;
            _badgeGrpcStatus.Text = "Testing...";
            _badgeGrpcStatus.Tone = FluentBadgeTone.Accent;
            _txtGrpcResponse.Text = $"Sending Protobuf FileAlertRequest over HTTP/2 to {endpoint}{methodPath}...";

            try
            {
                var result = await GrpcAlertClient.SendAlertAsync(
                    endpointUrl: endpoint,
                    methodPath: methodPath,
                    bearerToken: token,
                    directory: Globals.directoryToCheck ?? "C:\\MonitoredFolder",
                    algorithm: Globals.HASHTYPE,
                    added: new[] { "verihash-test.txt" },
                    modified: Array.Empty<string>(),
                    renamed: Array.Empty<RenamedFile>(),
                    deleted: Array.Empty<string>(),
                    isTest: true
                );

                var sb = new StringBuilder();
                sb.AppendLine($"grpc-status: {GrpcAlertClient.FormatGrpcStatus(result.GrpcStatus)}");
                if (!string.IsNullOrEmpty(result.GrpcMessage))
                    sb.AppendLine($"grpc-message: {result.GrpcMessage}");
                if (!string.IsNullOrEmpty(result.ServerMessage))
                    sb.AppendLine($"server-message: {result.ServerMessage}");
                if (result.Success)
                    sb.AppendLine($"accepted: {result.Accepted}");

                _txtGrpcResponse.Text = sb.ToString().TrimEnd();

                if (result.Success)
                {
                    _badgeGrpcStatus.Text = "OK (gRPC 0)";
                    _badgeGrpcStatus.Tone = FluentBadgeTone.Success;
                }
                else
                {
                    _badgeGrpcStatus.Text = GrpcAlertClient.FormatGrpcStatus(result.GrpcStatus);
                    _badgeGrpcStatus.Tone = FluentBadgeTone.Danger;
                }
            }
            finally
            {
                if (!IsDisposed)
                    _bTestGrpc.Enabled = _swUseNotifications.Checked && _swGrpc.Checked && IsValidHttpEndpoint(_txtGrpcEndpoint.Text);
            }
        }

        private void bCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
