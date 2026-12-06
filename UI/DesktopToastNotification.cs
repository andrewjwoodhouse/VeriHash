using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows.Forms;

namespace VeriHash.UI
{
    /// <summary>
    /// Non-focus-stealing Windows 11 Fluent desktop notification toast shown when VeriHash
    /// detects file integrity changes while minimized or running in the system tray.
    /// </summary>
    public sealed class DesktopToastNotification : Form
    {
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        private static DesktopToastNotification? _activeToast;

        private readonly System.Windows.Forms.Timer _dismissTimer;
        private readonly System.Windows.Forms.Timer _fadeTimer;
        private readonly Action _onOpenApp;
        private readonly Color _accentStripeColor;
        private bool _closingWithFade;

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        private DesktopToastNotification(
            string monitoredFolder,
            IReadOnlyList<string> added,
            IReadOnlyList<string> modified,
            IReadOnlyList<string> deleted,
            Action onOpenApp)
        {
            _onOpenApp = onOpenApp;

            var palette = Windows11Theme.Current;
            _accentStripeColor = deleted.Count > 0 ? palette.Danger : palette.Warning;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = palette.CardBackground;
            Opacity = 0.0;

            BuildUI(monitoredFolder, added, modified, deleted);

            _dismissTimer = new System.Windows.Forms.Timer { Interval = 10000 };
            _dismissTimer.Tick += (_, _) => BeginFadeOut();

            _fadeTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _fadeTimer.Tick += OnFadeTick;

            WireHoverPause(this);
        }

        public static void ShowAlert(
            string monitoredFolder,
            IReadOnlyList<string> added,
            IReadOnlyList<string> modified,
            IReadOnlyList<string> deleted,
            Action onOpenApp)
        {
            if (_activeToast != null && !_activeToast.IsDisposed)
            {
                try
                {
                    _activeToast.Close();
                    _activeToast.Dispose();
                }
                catch
                {
                    // Ignore already closing toast
                }
            }

            var toast = new DesktopToastNotification(monitoredFolder, added, modified, deleted, onOpenApp);
            _activeToast = toast;
            toast.PositionBottomRight();
            toast.Show();

            try
            {
                SystemSounds.Exclamation.Play();
            }
            catch
            {
                // Ignore if system audio is disabled
            }
        }

        private int DpiScale(int px) => (int)Math.Round(px * (DeviceDpi / 96f));

        private void BuildUI(
            string monitoredFolder,
            IReadOnlyList<string> added,
            IReadOnlyList<string> modified,
            IReadOnlyList<string> deleted)
        {
            var palette = Windows11Theme.Current;
            int toastWidth = DpiScale(400);
            Width = toastWidth;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MaximumSize = new Size(toastWidth, 0),
                MinimumSize = new Size(toastWidth, 0),
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(14), DpiScale(14)),
                Margin = Padding.Empty,
                BackColor = Color.Transparent
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 5; r++)
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Row 0: Header (Icon + Title + Time + Close button)
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, DpiScale(8)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var iconBox = new PictureBox
            {
                Image = Properties.Resources.verihash,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(DpiScale(24), DpiScale(24)),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, DpiScale(10), 0),
                BackColor = Color.Transparent
            };

            var titleStack = new TableLayoutPanel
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
            titleStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            titleStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            titleStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblTitle = new Label
            {
                AutoSize = true,
                Text = "VeriHash Integrity Alert",
                Font = Windows11Theme.BodyStrong,
                ForeColor = palette.TextPrimary,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };

            string folderName = string.IsNullOrWhiteSpace(monitoredFolder)
                ? "Monitored folder"
                : Path.GetFileName(monitoredFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrWhiteSpace(folderName))
                folderName = monitoredFolder;

            var lblMeta = new Label
            {
                AutoSize = true,
                Text = $"{folderName}  •  {DateTime.Now:HH:mm:ss}",
                Font = Windows11Theme.Caption,
                ForeColor = palette.TextSecondary,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };

            titleStack.Controls.Add(lblTitle, 0, 0);
            titleStack.Controls.Add(lblMeta, 0, 1);

            var btnClose = new FluentButton
            {
                Text = "✕",
                Variant = FluentButtonVariant.Subtle,
                Font = Windows11Theme.CaptionStrong,
                HorizontalPadding = DpiScale(8),
                VerticalPadding = DpiScale(3),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Margin = Padding.Empty
            };
            btnClose.FitToText(minWidth: DpiScale(28), minHeight: DpiScale(26));
            btnClose.Click += (_, _) => Close();

            header.Controls.Add(iconBox, 0, 0);
            header.Controls.Add(titleStack, 1, 0);
            header.Controls.Add(btnClose, 2, 0);

            // Row 1: Count Badges
            var badgesFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                Margin = new Padding(0, 0, 0, DpiScale(8)),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            if (added.Count > 0)
            {
                badgesFlow.Controls.Add(new FluentBadge
                {
                    Text = $"+{added.Count} Added",
                    Tone = FluentBadgeTone.Accent,
                    ShowDot = true,
                    Margin = new Padding(0, 0, DpiScale(6), DpiScale(4))
                });
            }
            if (modified.Count > 0)
            {
                badgesFlow.Controls.Add(new FluentBadge
                {
                    Text = $"{modified.Count} Modified",
                    Tone = FluentBadgeTone.Warning,
                    ShowDot = true,
                    Margin = new Padding(0, 0, DpiScale(6), DpiScale(4))
                });
            }
            if (deleted.Count > 0)
            {
                badgesFlow.Controls.Add(new FluentBadge
                {
                    Text = $"{deleted.Count} Deleted",
                    Tone = FluentBadgeTone.Danger,
                    ShowDot = true,
                    Margin = new Padding(0, 0, DpiScale(6), DpiScale(4))
                });
            }

            // Row 2: Changed file preview list
            var previewLines = new List<string>();
            foreach (var f in added.Take(3)) previewLines.Add($"• Added: {f}");
            foreach (var f in modified.Take(3)) previewLines.Add($"• Modified: {f}");
            foreach (var f in deleted.Take(3)) previewLines.Add($"• Deleted: {f}");

            int totalChanges = added.Count + modified.Count + deleted.Count;
            const int maxLines = 4;
            if (previewLines.Count > maxLines)
            {
                previewLines = previewLines.Take(maxLines).ToList();
            }
            int remaining = totalChanges - previewLines.Count;
            if (remaining > 0)
            {
                previewLines.Add($"…and {remaining} more file(s)");
            }

            var lblFiles = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(toastWidth - DpiScale(36), 0),
                Text = string.Join(Environment.NewLine, previewLines),
                Font = Windows11Theme.MonoSmall,
                ForeColor = palette.TextPrimary,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, DpiScale(12))
            };

            // Row 3: Action buttons
            var actions = new FlowLayoutPanel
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

            int btnH = DpiScale(32);
            var btnOpen = new FluentButton
            {
                Text = "Open VeriHash",
                Variant = FluentButtonVariant.Primary,
                HorizontalPadding = DpiScale(14),
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };
            btnOpen.FitToText(minHeight: btnH);
            btnOpen.Click += (_, _) =>
            {
                Close();
                _onOpenApp();
            };

            var btnDismiss = new FluentButton
            {
                Text = "Dismiss",
                Variant = FluentButtonVariant.Secondary,
                HorizontalPadding = DpiScale(14),
                Margin = Padding.Empty
            };
            btnDismiss.FitToText(minHeight: btnH);
            btnDismiss.Click += (_, _) => Close();

            actions.Controls.Add(btnOpen);
            actions.Controls.Add(btnDismiss);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(badgesFlow, 0, 1);
            root.Controls.Add(lblFiles, 0, 2);
            root.Controls.Add(actions, 0, 3);

            Controls.Add(root);
            PerformLayout();

            int computedHeight = root.GetPreferredSize(new Size(toastWidth, 0)).Height;
            ClientSize = new Size(toastWidth, Math.Max(DpiScale(150), computedHeight));

            // Allow clicking anywhere on text/icon to open VeriHash
            void OpenOnClick(object? s, EventArgs e)
            {
                Close();
                _onOpenApp();
            }
            iconBox.Click += OpenOnClick;
            lblTitle.Click += OpenOnClick;
            lblMeta.Click += OpenOnClick;
            lblFiles.Click += OpenOnClick;
            iconBox.Cursor = Cursors.Hand;
            lblTitle.Cursor = Cursors.Hand;
            lblFiles.Cursor = Cursors.Hand;
        }

        private void WireHoverPause(Control control)
        {
            control.MouseEnter += (_, _) =>
            {
                _closingWithFade = false;
                Opacity = 1.0;
                _dismissTimer.Stop();
            };
            control.MouseLeave += (_, _) =>
            {
                if (!ClientRectangle.Contains(PointToClient(Cursor.Position)))
                {
                    _dismissTimer.Interval = 4000;
                    _dismissTimer.Start();
                }
            };
            foreach (Control child in control.Controls)
                WireHoverPause(child);
        }

        private void PositionBottomRight()
        {
            var workArea = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(this);
            int margin = DpiScale(16);
            Location = new Point(
                workArea.Right - Width - margin,
                workArea.Bottom - Height - margin
            );
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Windows11Theme.ApplyWindowChrome(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            PositionBottomRight();
            _closingWithFade = false;
            _fadeTimer.Start();
            _dismissTimer.Start();
        }

        private void BeginFadeOut()
        {
            _dismissTimer.Stop();
            _closingWithFade = true;
            _fadeTimer.Start();
        }

        private void OnFadeTick(object? sender, EventArgs e)
        {
            if (!_closingWithFade)
            {
                if (Opacity < 1.0)
                    Opacity = Math.Min(1.0, Opacity + 0.14);
                else
                    _fadeTimer.Stop();
            }
            else
            {
                if (Opacity > 0.05)
                    Opacity = Math.Max(0.0, Opacity - 0.10);
                else
                {
                    _fadeTimer.Stop();
                    Close();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var palette = Windows11Theme.Current;

            // Left semantic alert accent bar
            int stripeW = DpiScale(5);
            using (var stripeBrush = new SolidBrush(_accentStripeColor))
            {
                g.FillRectangle(stripeBrush, 0, 0, stripeW, Height);
            }

            // Crisp border
            using var borderPen = new Pen(palette.CardBorder, 1f);
            g.DrawRectangle(borderPen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (ReferenceEquals(_activeToast, this))
                _activeToast = null;
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dismissTimer.Stop();
                _dismissTimer.Dispose();
                _fadeTimer.Stop();
                _fadeTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

