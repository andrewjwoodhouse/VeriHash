using System;
using System.Drawing;
using System.Windows.Forms;
using VeriHash.UI;

namespace VeriHash
{
    public partial class SplashScreen : Form
    {
        private readonly System.Windows.Forms.Timer _closeTimer;
        private readonly FluentProgressBar _progressBar;

        public SplashScreen()
        {
            InitializeComponent();

            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            TopMost = true;

            int DpiScale(int px) => (int)Math.Round(px * (DeviceDpi / 96f));

            var palette = Windows11Theme.Current;
            BackColor = palette.CardBackground;
            ClientSize = new Size(DpiScale(440), DpiScale(320));

            Controls.Clear();

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(DpiScale(24), DpiScale(20), DpiScale(24), DpiScale(18)),
                BackColor = Color.Transparent
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            pictureBox1.Dock = DockStyle.Fill;
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.BackColor = Color.Transparent;
            pictureBox1.Margin = new Padding(0, 0, 0, DpiScale(8));

            var lblSubtitle = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.None,
                Text = "File Integrity Monitor",
                Font = Windows11Theme.Subtitle,
                ForeColor = palette.TextPrimary,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, DpiScale(6))
            };

            var badgeVersion = new FluentBadge
            {
                Text = $"v{Globals.APP_VERSION}",
                Tone = FluentBadgeTone.Accent,
                Anchor = AnchorStyles.None,
                Margin = new Padding(0, 0, 0, DpiScale(14))
            };

            _progressBar = new FluentProgressBar
            {
                Size = new Size(DpiScale(260), DpiScale(4)),
                Anchor = AnchorStyles.None,
                IsRunning = true,
                Margin = new Padding(0, 0, 0, DpiScale(12))
            };

            label1.AutoSize = true;
            label1.Anchor = AnchorStyles.None;
            label1.Font = Windows11Theme.Caption;
            label1.ForeColor = palette.TextSecondary;
            label1.BackColor = Color.Transparent;
            label1.Text = "© 2025 Andrew Woodhouse  •  Initializing...";
            label1.Margin = Padding.Empty;

            stack.Controls.Add(pictureBox1, 0, 0);
            stack.Controls.Add(lblSubtitle, 0, 1);
            stack.Controls.Add(badgeVersion, 0, 2);
            stack.Controls.Add(_progressBar, 0, 3);
            stack.Controls.Add(label1, 0, 4);

            Controls.Add(stack);

            Globals.LoadSettings();

            _closeTimer = new System.Windows.Forms.Timer { Interval = 1400 };
            _closeTimer.Tick += (_, _) =>
            {
                _closeTimer.Stop();
                Close();
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Windows11Theme.ApplyWindowChrome(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _closeTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Windows11Theme.Current.CardBorder, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _closeTimer?.Stop();
                _closeTimer?.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
