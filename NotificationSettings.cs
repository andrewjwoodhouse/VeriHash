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

            var lblSubtitle = CreateLabel("Control desktop popup alerts and webhook integrations, and test each channel.", Windows11Theme.Body, false);
            lblSubtitle.Margin = Padding.Empty;

            headerPanel.Controls.Add(lblTitle, 0, 0);
            headerPanel.Controls.Add(lblSubtitle, 0, 1);

            // Body
            var bodyLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(24), DpiScale(4), DpiScale(24), DpiScale(12)),
                BackColor = Color.Transparent
            };
            bodyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Card 1: Master Switch
            var masterCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, DpiScale(10)),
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
                "Enable Notifications (Master Switch)",
                "Turns all integrity alerts on or off (applies to both Desktop Notifications and Webhooks)"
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
                Margin = new Padding(0, 0, 0, DpiScale(10)),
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

            var desktopHeader = new TableLayoutPanel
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
            desktopHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            desktopHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            desktopHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var desktopTitleStack = CreateTitleDescStack(
                "Desktop Notifications",
                "Show a Windows 11 desktop popup when files change while VeriHash is minimized or in the tray"
            );

            _swDesktopNotifications = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };
            _swDesktopNotifications.CheckedChanged += (_, _) => UpdateEnabledStates();

            desktopHeader.Controls.Add(desktopTitleStack, 0, 0);
            desktopHeader.Controls.Add(_swDesktopNotifications, 1, 0);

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

            // Card 3: Webhook Settings
            _webhookCard = new FluentCard
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(16))
            };

            var webhookLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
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
            webhookLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));         // Response output

            // Row 0: Webhook enable toggle
            var webhookHeader = new TableLayoutPanel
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
            webhookHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            webhookHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            webhookHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var whTitleStack = CreateTitleDescStack(
                "Webhook Alerts",
                "POST a JSON payload to a custom HTTP/HTTPS endpoint when changes are detected"
            );

            _swWebhook = new FluentToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(DpiScale(12), 0, 0, 0) };
            _swWebhook.CheckedChanged += (_, _) =>
            {
                if (!_isPopulating && _swWebhook.Checked)
                    _webhookVerified = false;
                UpdateEnabledStates();
            };

            webhookHeader.Controls.Add(whTitleStack, 0, 0);
            webhookHeader.Controls.Add(_swWebhook, 1, 0);
            webhookLayout.Controls.Add(webhookHeader, 0, 0);

            // Row 1 & 2: URL
            var lblUrl = CreateLabel("Webhook URL", Windows11Theme.CaptionStrong, true);
            lblUrl.Margin = new Padding(0, DpiScale(2), 0, DpiScale(4));
            webhookLayout.Controls.Add(lblUrl, 0, 1);

            int inputH = Math.Max(DpiScale(34), TextRenderer.MeasureText("Ag", Windows11Theme.Mono).Height + DpiScale(14));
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

            // Row 3 & 4: Payload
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

            // Row 5: Test action + status badge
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

            // Row 6 & 7: Response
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

            bodyLayout.Controls.Add(masterCard, 0, 0);
            bodyLayout.Controls.Add(_desktopCard, 0, 1);
            bodyLayout.Controls.Add(_webhookCard, 0, 2);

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
            rootLayout.Controls.Add(bodyLayout, 0, 1);
            rootLayout.Controls.Add(_footerPanel, 0, 2);

            Controls.Add(rootLayout);
            ResumeLayout(true);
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

                // Treat an already-saved webhook URL as verified until edited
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
        }

        private void UpdateEnabledStates()
        {
            bool masterOn = _swUseNotifications.Checked;

            _desktopCard.Enabled = masterOn;
            bool desktopOn = masterOn && _swDesktopNotifications.Checked;
            _bTestDesktop.Enabled = desktopOn;
            if (!masterOn || !desktopOn)
            {
                _badgeDesktopTest.Text = "Disabled";
                _badgeDesktopTest.Tone = FluentBadgeTone.Neutral;
            }
            else if (_badgeDesktopTest.Text == "Disabled")
            {
                _badgeDesktopTest.Text = "Enabled";
                _badgeDesktopTest.Tone = FluentBadgeTone.Success;
            }

            _webhookCard.Enabled = masterOn;
            bool webhookOn = masterOn && _swWebhook.Checked;
            _txtWebhookURL.Enabled = webhookOn;
            _txtWebhookJSON.Enabled = webhookOn;
            _bTestWebhook.Enabled = webhookOn;

            if (!webhookOn)
            {
                _bOK.Enabled = true;
                _badgeTestStatus.Text = "Disabled";
                _badgeTestStatus.Tone = FluentBadgeTone.Neutral;
            }
            else if (_webhookVerified)
            {
                _bOK.Enabled = true;
                if (_badgeTestStatus.Text == "Disabled" || _badgeTestStatus.Text == "Test required")
                {
                    _badgeTestStatus.Text = "Configured";
                    _badgeTestStatus.Tone = FluentBadgeTone.Success;
                }
            }
            else
            {
                _bOK.Enabled = false;
                _badgeTestStatus.Text = "Test required";
                _badgeTestStatus.Tone = FluentBadgeTone.Warning;
            }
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
            Globals.useNotifications = _swUseNotifications.Checked;
            Globals.useDesktopNotifications = _swDesktopNotifications.Checked;
            Globals.useWebhooks = _swWebhook.Checked;
            Globals.webhookURL = _txtWebhookURL.Text;
            Globals.webhookPayloadTemplate = _txtWebhookJSON.Text;

            Properties.Settings.Default.useNotifications = Globals.useNotifications;
            Properties.Settings.Default.useDesktopNotifications = Globals.useDesktopNotifications;
            Properties.Settings.Default.useWebhooks = Globals.useWebhooks;
            Properties.Settings.Default.webhookUrl = Globals.webhookURL;
            Properties.Settings.Default.webhookPayloadTemplate = Globals.webhookPayloadTemplate;

            Debug.WriteLine($"Notification settings saved. Master={Globals.useNotifications}, Desktop={Globals.useDesktopNotifications}, Webhook={Globals.useWebhooks}");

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
                    .Replace("{files}", "{\"added\":[],\"changed\":[\"verihash-test.txt\"],\"deleted\":[]}");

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

        private void bCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
