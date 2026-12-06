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
        private FluentTextBox _txtWebhookJSON = null!;
        private FluentTextBox _txtWebhookResponse = null!;
        private FluentButton _bTestWebhook = null!;
        private FluentBadge _badgeTestStatus = null!;

        private FluentCard _grpcCard = null!;
        private FluentToggleSwitch _swGrpc = null!;
        private FluentTextBox _txtGrpcEndpoint = null!;
        private FluentTextBox _txtGrpcServiceName = null!;
        private FluentTextBox _txtGrpcMethodName = null!;
        private FluentTextBox _txtGrpcAuthToken = null!;
        private FluentTextBox _txtGrpcResponse = null!;
        private FluentButton _bTestGrpc = null!;
        private FluentButton _bViewProto = null!;
        private FluentBadge _badgeGrpcStatus = null!;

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
                RowCount = 8,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            webhookLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));              // Toggle row
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));              // URL label
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));              // URL input
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));              // Payload label
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DpiScale(84))); // Payload input
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));              // Test action row
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));              // Response label
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DpiScale(74))); // Response output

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
            var lblTokens = CreateLabel("Tokens: {timestamp}, {files}", Windows11Theme.Caption, false);
            lblTokens.Anchor = AnchorStyles.Right;

            payloadHeader.Controls.Add(lblPayload, 0, 0);
            payloadHeader.Controls.Add(lblTokens, 1, 0);
            webhookLayout.Controls.Add(payloadHeader, 0, 3);

            _txtWebhookJSON = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                UseMonospace = true,
                Margin = new Padding(0, 0, 0, DpiScale(8))
            };
            webhookLayout.Controls.Add(_txtWebhookJSON, 0, 4);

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
            webhookLayout.Controls.Add(testRow, 0, 5);

            var lblResponse = CreateLabel("Response", Windows11Theme.CaptionStrong, true);
            lblResponse.Margin = new Padding(0, 0, 0, DpiScale(4));
            webhookLayout.Controls.Add(lblResponse, 0, 6);

            _txtWebhookResponse = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                UseMonospace = true,
                PlaceholderText = "Run 'Test Webhook' to verify connectivity and inspect the server response...",
                Margin = Padding.Empty
            };
            webhookLayout.Controls.Add(_txtWebhookResponse, 0, 7);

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
                RowCount = 9,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            grpcLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 8; r++)
                grpcLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grpcLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DpiScale(74))); // gRPC response

            var grpcHeader = CreateToggleHeaderRow(
                "gRPC Alerts (HTTP/2 + Protobuf)",
                "Send structured integrity alert messages over HTTP/2 to a remote gRPC server",
                out _swGrpc
            );
            _swGrpc.CheckedChanged += (_, _) => UpdateEnabledStates();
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
                Margin = new Padding(0, 0, 0, DpiScale(10))
            };
            grpcLayout.Controls.Add(_txtGrpcAuthToken, 0, 5);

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
            grpcLayout.Controls.Add(grpcTestRow, 0, 6);

            var lblGrpcResp = CreateLabel("gRPC Response", Windows11Theme.CaptionStrong, true);
            lblGrpcResp.Margin = new Padding(0, 0, 0, DpiScale(4));
            grpcLayout.Controls.Add(lblGrpcResp, 0, 7);

            _txtGrpcResponse = new FluentTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                UseMonospace = true,
                PlaceholderText = "Run 'Test gRPC' to send a sample Protobuf alert over HTTP/2 and inspect grpc-status...",
                Margin = Padding.Empty
            };
            grpcLayout.Controls.Add(_txtGrpcResponse, 0, 8);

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

                _swGrpc.Checked = Properties.Settings.Default.useGrpc;
                _txtGrpcEndpoint.Text = Properties.Settings.Default.grpcEndpoint ?? string.Empty;
                var (svcName, mthName) = GrpcAlertClient.ParseMethodPath(Properties.Settings.Default.grpcMethodPath);
                _txtGrpcServiceName.Text = svcName;
                _txtGrpcMethodName.Text = mthName;
                _txtGrpcAuthToken.Text = Properties.Settings.Default.grpcAuthToken ?? string.Empty;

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

            _txtWebhookURL.ApplyTheme();
            _txtWebhookJSON.ApplyTheme();
            _txtWebhookResponse.ApplyTheme();
            _txtGrpcEndpoint.ApplyTheme();
            _txtGrpcServiceName.ApplyTheme();
            _txtGrpcMethodName.ApplyTheme();
            _txtGrpcAuthToken.ApplyTheme();
            _txtGrpcResponse.ApplyTheme();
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
                    _badgeTestStatus.Text = "Configured";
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
            _bTestGrpc.Enabled = grpcOn && grpcEndpointValid;
            _bViewProto.Enabled = grpcOn;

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
                _badgeGrpcStatus.Text = "Ready";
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
            Globals.useGrpc = _swGrpc.Checked;
            Globals.grpcEndpoint = grpcEndpoint;
            Globals.grpcMethodPath = grpcMethod;
            Globals.grpcAuthToken = _txtGrpcAuthToken.Text.Trim();

            Properties.Settings.Default.useNotifications = Globals.useNotifications;
            Properties.Settings.Default.useDesktopNotifications = Globals.useDesktopNotifications;
            Properties.Settings.Default.useWebhooks = Globals.useWebhooks;
            Properties.Settings.Default.webhookUrl = Globals.webhookURL;
            Properties.Settings.Default.webhookPayloadTemplate = Globals.webhookPayloadTemplate;
            Properties.Settings.Default.useGrpc = Globals.useGrpc;
            Properties.Settings.Default.grpcEndpoint = Globals.grpcEndpoint;
            Properties.Settings.Default.grpcMethodPath = Globals.grpcMethodPath;
            Properties.Settings.Default.grpcAuthToken = Globals.grpcAuthToken;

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
                string renderedPayload = payload
                    .Replace("{timestamp}", DateTime.UtcNow.ToString("o"))
                    .Replace("{files}", "{\"added\":[],\"changed\":[\"verihash-test.txt\"],\"renamed\":[],\"deleted\":[]}");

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
