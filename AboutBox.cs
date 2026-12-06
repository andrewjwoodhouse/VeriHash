using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using VeriHash.UI;

namespace VeriHash
{
    public partial class AboutBox : Form
    {
        private readonly WebView2 _webView;
        private readonly Panel _footerPanel;
        private readonly FluentButton _btnClose;

        public AboutBox()
        {
            InitializeComponent();
            DoubleBuffered = true;

            var palette = Windows11Theme.Current;
            BackColor = palette.WindowBackground;

            _footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                Padding = new Padding(20, 12, 20, 12),
                BackColor = palette.FooterBackground
            };
            _footerPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(Windows11Theme.Current.SubtleDivider, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
            };

            _btnClose = new FluentButton
            {
                Text = "Close",
                Variant = FluentButtonVariant.Primary,
                Size = new Size(96, 34),
                Dock = DockStyle.Right
            };
            _btnClose.Click += (_, _) => Close();
            _footerPanel.Controls.Add(_btnClose);

            AcceptButton = _btnClose;
            CancelButton = _btnClose;

            _webView = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = palette.WindowBackground
            };

            Controls.Add(_webView);
            Controls.Add(_footerPanel);

            string htmlContent = BuildAboutHtml(palette);

            _webView.CoreWebView2InitializationCompleted += (_, args) =>
            {
                if (args.IsSuccess && _webView.CoreWebView2 != null)
                {
                    _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                    _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                    _webView.NavigateToString(htmlContent);
                }
            };
            _ = InitializeWebViewAsync();
        }

        private async Task InitializeWebViewAsync()
        {
            try
            {
                string userDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VeriHash",
                    "WebView2"
                );
                var env = await CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder);
                if (!IsDisposed && !_webView.IsDisposed)
                {
                    await _webView.EnsureCoreWebView2Async(env);
                }
            }
            catch (Exception ex)
            {
                Globals.Log($"AboutBox WebView2 initialization failed: {ex.Message}");
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Windows11Theme.ApplyWindowChrome(this);
        }

        private static string GetLogoDataUri()
        {
            try
            {
                using var ms = new MemoryStream();
                Properties.Resources.verihash.Save(ms, ImageFormat.Png);
                return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        private static string BuildAboutHtml(ThemePalette p)
        {
            string logoUri = GetLogoDataUri();
            string logoImg = string.IsNullOrEmpty(logoUri)
                ? string.Empty
                : $"<img src=\"{logoUri}\" alt=\"VeriHash Logo\" class=\"logo\" />";

            return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
<meta charset=""utf-8"" />
<title>About VeriHash</title>
<style>
  :root {{
    --bg: {ToHex(p.WindowBackground)};
    --card: {ToHex(p.CardBackground)};
    --border: {ToHex(p.CardBorder)};
    --text: {ToHex(p.TextPrimary)};
    --muted: {ToHex(p.TextSecondary)};
    --accent: {ToHex(p.Accent)};
    --accent-bg: {ToHex(p.AccentSubtleFill)};
  }}
  * {{ box-sizing: border-box; }}
  body {{
    margin: 0;
    padding: 22px 24px;
    background: var(--bg);
    color: var(--text);
    font-family: 'Segoe UI Variable Text', 'Segoe UI', system-ui, sans-serif;
    font-size: 13.5px;
    line-height: 1.5;
    user-select: none;
  }}
  .hero {{
    display: flex;
    align-items: center;
    gap: 18px;
    background: var(--card);
    border: 1px solid var(--border);
    border-radius: 10px;
    padding: 18px 20px;
    margin-bottom: 14px;
  }}
  .logo {{
    width: 64px;
    height: 64px;
    object-fit: contain;
    border-radius: 10px;
    background: #ffffff;
    padding: 4px;
  }}
  .title-row {{
    display: flex;
    align-items: center;
    gap: 10px;
  }}
  h1 {{
    margin: 0;
    font-family: 'Segoe UI Variable Display', 'Segoe UI', sans-serif;
    font-size: 20px;
    font-weight: 600;
  }}
  .badge {{
    display: inline-block;
    padding: 2px 10px;
    border-radius: 999px;
    font-size: 11.5px;
    font-weight: 600;
    background: var(--accent-bg);
    color: var(--accent);
  }}
  .tagline {{
    margin: 4px 0 0 0;
    color: var(--muted);
    font-size: 13px;
  }}
  .card {{
    background: var(--card);
    border: 1px solid var(--border);
    border-radius: 10px;
    padding: 16px 20px;
    margin-bottom: 12px;
  }}
  h2 {{
    margin: 0 0 8px 0;
    font-size: 13.5px;
    font-weight: 600;
    color: var(--text);
  }}
  ul {{
    margin: 0;
    padding-left: 18px;
    color: var(--muted);
  }}
  li {{
    margin-bottom: 5px;
  }}
  li:last-child {{
    margin-bottom: 0;
  }}
  .footer {{
    text-align: center;
    color: var(--muted);
    font-size: 12px;
    margin-top: 14px;
  }}
</style>
</head>
<body>
  <div class=""hero"">
    {logoImg}
    <div>
      <div class=""title-row"">
        <h1>{Globals.APP_NAME}</h1>
        <span class=""badge"">v{Globals.APP_VERSION}</span>
      </div>
      <p class=""tagline"">Cryptographic file integrity monitoring &amp; real-time change alerts for Windows 11.</p>
    </div>
  </div>

  <div class=""card"">
    <h2>Key Features</h2>
    <ul>
      <li>Monitor selected directories on a customizable schedule using SHA-1, SHA-256, or SHA-512</li>
      <li>Export hash snapshots in JSON, CSV, or Plaintext formats</li>
      <li>Detect modified and deleted files with live activity console and persistent logs</li>
      <li>Send automated JSON webhook alerts and run quietly in the Windows system tray</li>
    </ul>
  </div>

  <div class=""card"">
    <h2>Quick Start</h2>
    <ul>
      <li>Open <strong>Settings</strong> to choose your monitored folder, hash output file, and log file</li>
      <li>Configure optional webhook delivery in <strong>Notifications</strong></li>
      <li>Click <strong>Start Monitoring</strong> to capture a baseline and track ongoing changes</li>
    </ul>
  </div>

  <div class=""footer"">
    &copy; 2025 Andrew Woodhouse &nbsp;&bull;&nbsp; Licensed under the MIT License
  </div>
</body>
</html>";
        }
    }
}
