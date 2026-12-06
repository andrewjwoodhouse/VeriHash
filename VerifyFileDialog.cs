using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using VeriHash.UI;

namespace VeriHash
{
    public sealed class VerifyFileDialog : Form
    {
        private CancellationTokenSource? _hashCts;
        private MultiHashResult? _lastResult;

        private FluentTextBox _txtFilePath = null!;
        private Label _lblFileInfo = null!;
        private FluentProgressBar _progressBar = null!;

        private FluentTextBox _txtBlake3 = null!;
        private FluentTextBox _txtSha3_512 = null!;
        private FluentTextBox _txtSha3_256 = null!;
        private FluentTextBox _txtSha512 = null!;
        private FluentTextBox _txtSha384 = null!;
        private FluentTextBox _txtSha256 = null!;
        private FluentTextBox _txtSha1 = null!;

        private FluentButton _btnCopyBlake3 = null!;
        private FluentButton _btnCopySha3_512 = null!;
        private FluentButton _btnCopySha3_256 = null!;
        private FluentButton _btnCopySha512 = null!;
        private FluentButton _btnCopySha384 = null!;
        private FluentButton _btnCopySha256 = null!;
        private FluentButton _btnCopySha1 = null!;

        private FluentTextBox _txtExpectedHash = null!;
        private FluentBadge _badgeVerifyResult = null!;
        private TableLayoutPanel _footerPanel = null!;

        private readonly List<Label> _primaryLabels = new();
        private readonly List<Label> _secondaryLabels = new();

        public VerifyFileDialog()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(780, 720);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Verify File Checksum";
            DoubleBuffered = true;
            AllowDrop = true;

            DragEnter += OnFileDragEnter;
            DragDrop += OnFileDragDrop;

            BuildModernUI();
            ApplyTheme();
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

            var lblTitle = CreateLabel("Verify File Checksum", Windows11Theme.Title, true);
            lblTitle.Margin = new Padding(0, 0, 0, DpiScale(4));

            var lblSubtitle = CreateLabel("Browse or drag & drop any file to compute BLAKE3, SHA-3, SHA-2, and SHA-1 hashes and verify against a known checksum.", Windows11Theme.Body, false);
            lblSubtitle.Margin = Padding.Empty;

            headerPanel.Controls.Add(lblTitle, 0, 0);
            headerPanel.Controls.Add(lblSubtitle, 0, 1);

            // Body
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
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            bodyStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int inputH = Math.Max(DpiScale(34), TextRenderer.MeasureText("Ag", Windows11Theme.Mono).Height + DpiScale(14));

            // Card 1: File Picker
            var fileCard = CreateCard("Target File", out var fileCardLayout);
            fileCard.Margin = new Padding(0, 0, 0, DpiScale(12));

            var pickerRow = new TableLayoutPanel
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
            pickerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            pickerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pickerRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _txtFilePath = new FluentTextBox
            {
                ReadOnly = true,
                UseMonospace = true,
                Height = inputH,
                PlaceholderText = "Drop a file here or click Browse...",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, DpiScale(8), 0)
            };

            var btnBrowse = new FluentButton
            {
                Text = "Browse...",
                Variant = FluentButtonVariant.Primary,
                Margin = Padding.Empty
            };
            btnBrowse.FitToText(minWidth: DpiScale(92), minHeight: inputH);
            btnBrowse.Click += (_, _) => BrowseForFile();

            pickerRow.Controls.Add(_txtFilePath, 0, 0);
            pickerRow.Controls.Add(btnBrowse, 1, 0);

            _lblFileInfo = CreateLabel("No file selected", Windows11Theme.Caption, false);
            _lblFileInfo.Margin = new Padding(0, DpiScale(6), 0, 0);

            _progressBar = new FluentProgressBar
            {
                Dock = DockStyle.Fill,
                Height = DpiScale(4),
                MinimumSize = new Size(0, DpiScale(4)),
                Margin = new Padding(0, DpiScale(8), 0, 0),
                Visible = false,
                IsRunning = false
            };

            fileCardLayout.RowCount = 4;
            fileCardLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fileCardLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fileCardLayout.Controls.Add(pickerRow, 0, 1);
            fileCardLayout.Controls.Add(_lblFileInfo, 0, 2);
            fileCardLayout.Controls.Add(_progressBar, 0, 3);

            // Card 2: Computed Hashes
            var hashesCard = CreateCard("Computed Checksums", out var hashesCardLayout);
            hashesCard.Margin = new Padding(0, 0, 0, DpiScale(12));

            var hashGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 7,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            hashGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            hashGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            hashGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int r = 0; r < 7; r++)
                hashGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _txtBlake3 = CreateHashOutputBox(inputH);
            _txtSha3_512 = CreateHashOutputBox(inputH);
            _txtSha3_256 = CreateHashOutputBox(inputH);
            _txtSha512 = CreateHashOutputBox(inputH);
            _txtSha384 = CreateHashOutputBox(inputH);
            _txtSha256 = CreateHashOutputBox(inputH);
            _txtSha1 = CreateHashOutputBox(inputH);

            _btnCopyBlake3 = CreateCopyButton(_txtBlake3, inputH);
            _btnCopySha3_512 = CreateCopyButton(_txtSha3_512, inputH);
            _btnCopySha3_256 = CreateCopyButton(_txtSha3_256, inputH);
            _btnCopySha512 = CreateCopyButton(_txtSha512, inputH);
            _btnCopySha384 = CreateCopyButton(_txtSha384, inputH);
            _btnCopySha256 = CreateCopyButton(_txtSha256, inputH);
            _btnCopySha1 = CreateCopyButton(_txtSha1, inputH);

            AddHashRow(hashGrid, 0, "BLAKE3", _txtBlake3, _btnCopyBlake3);
            AddHashRow(hashGrid, 1, "SHA3-512", _txtSha3_512, _btnCopySha3_512);
            AddHashRow(hashGrid, 2, "SHA3-256", _txtSha3_256, _btnCopySha3_256);
            AddHashRow(hashGrid, 3, "SHA-512", _txtSha512, _btnCopySha512);
            AddHashRow(hashGrid, 4, "SHA-384", _txtSha384, _btnCopySha384);
            AddHashRow(hashGrid, 5, "SHA-256", _txtSha256, _btnCopySha256);
            AddHashRow(hashGrid, 6, "SHA-1", _txtSha1, _btnCopySha1);

            hashesCardLayout.Controls.Add(hashGrid, 0, 1);

            // Card 3: Compare with Expected Checksum
            var compareCard = CreateCard("Compare with Expected Checksum", out var compareCardLayout);
            compareCard.Margin = Padding.Empty;

            _txtExpectedHash = new FluentTextBox
            {
                UseMonospace = true,
                Height = inputH,
                PlaceholderText = "Paste an expected BLAKE3, SHA-3, SHA-2, or SHA-1 checksum to verify...",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, DpiScale(10))
            };
            _txtExpectedHash.TextChanged += (_, _) => UpdateVerificationBadge();

            var verifyStatusFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };

            _badgeVerifyResult = new FluentBadge
            {
                Text = "Waiting for file and expected checksum",
                Tone = FluentBadgeTone.Neutral,
                ShowDot = true,
                Margin = Padding.Empty
            };

            verifyStatusFlow.Controls.Add(_badgeVerifyResult);

            compareCardLayout.RowCount = 3;
            compareCardLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            compareCardLayout.Controls.Add(_txtExpectedHash, 0, 1);
            compareCardLayout.Controls.Add(verifyStatusFlow, 0, 2);

            bodyStack.Controls.Add(fileCard, 0, 0);
            bodyStack.Controls.Add(hashesCard, 0, 1);
            bodyStack.Controls.Add(compareCard, 0, 2);
            bodyScroll.Controls.Add(bodyStack);

            // Footer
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

            var btnClose = new FluentButton
            {
                Text = "Close",
                Variant = FluentButtonVariant.Secondary,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty
            };
            btnClose.FitToText(minWidth: DpiScale(92), minHeight: footerBtnH);
            btnClose.Click += (_, _) => Close();
            _footerPanel.Controls.Add(btnClose, 1, 0);

            CancelButton = btnClose;

            rootLayout.Controls.Add(headerPanel, 0, 0);
            rootLayout.Controls.Add(bodyScroll, 0, 1);
            rootLayout.Controls.Add(_footerPanel, 0, 2);

            Controls.Add(rootLayout);
            ResumeLayout(true);
        }

        private FluentCard CreateCard(string title, out TableLayoutPanel inner)
        {
            var card = new FluentCard
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(DpiScale(18), DpiScale(14), DpiScale(18), DpiScale(14))
            };

            inner = new TableLayoutPanel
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
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lbl = CreateLabel(title, Windows11Theme.BodyStrong, true);
            lbl.Margin = new Padding(0, 0, 0, DpiScale(10));
            inner.Controls.Add(lbl, 0, 0);

            card.Controls.Add(inner);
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

        private FluentTextBox CreateHashOutputBox(int height)
        {
            return new FluentTextBox
            {
                ReadOnly = true,
                UseMonospace = true,
                Height = height,
                PlaceholderText = "—",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, DpiScale(4), DpiScale(8), DpiScale(4))
            };
        }

        private FluentButton CreateCopyButton(FluentTextBox source, int height)
        {
            var btn = new FluentButton
            {
                Text = "Copy",
                Variant = FluentButtonVariant.Secondary,
                Enabled = false,
                Margin = new Padding(0, DpiScale(4), 0, DpiScale(4))
            };
            btn.FitToText(minWidth: DpiScale(74), minHeight: height);
            btn.Click += async (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(source.Text)) return;
                Clipboard.SetText(source.Text);
                btn.Text = "Copied";
                await Task.Delay(1200);
                if (!btn.IsDisposed)
                    btn.Text = "Copy";
            };
            return btn;
        }

        private void AddHashRow(TableLayoutPanel grid, int row, string label, FluentTextBox box, FluentButton copyBtn)
        {
            var lbl = CreateLabel(label, Windows11Theme.CaptionStrong, true);
            lbl.Anchor = AnchorStyles.Left;
            lbl.Margin = new Padding(0, DpiScale(6), DpiScale(14), DpiScale(6));
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(box, 1, row);
            grid.Controls.Add(copyBtn, 2, row);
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

            _txtFilePath.ApplyTheme();
            _txtBlake3.ApplyTheme();
            _txtSha3_512.ApplyTheme();
            _txtSha3_256.ApplyTheme();
            _txtSha512.ApplyTheme();
            _txtSha384.ApplyTheme();
            _txtSha256.ApplyTheme();
            _txtSha1.ApplyTheme();
            _txtExpectedHash.ApplyTheme();
        }

        private void OnFileDragEnter(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                e.Effect = DragDropEffects.Copy;
        }

        private void OnFileDragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0 && File.Exists(files[0]))
            {
                _ = HashFileAsync(files[0]);
            }
        }

        private void BrowseForFile()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Select a file to hash and verify",
                Filter = "All files (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _ = HashFileAsync(dialog.FileName);
            }
        }

        private async Task HashFileAsync(string filePath)
        {
            _hashCts?.Cancel();
            _hashCts?.Dispose();
            _hashCts = new CancellationTokenSource();
            var ct = _hashCts.Token;

            _lastResult = null;
            _txtFilePath.Text = filePath;
            _lblFileInfo.Text = "Computing BLAKE3, SHA-3, SHA-2, and SHA-1 checksums...";
            _txtBlake3.Text = string.Empty;
            _txtSha3_512.Text = string.Empty;
            _txtSha3_256.Text = string.Empty;
            _txtSha512.Text = string.Empty;
            _txtSha384.Text = string.Empty;
            _txtSha256.Text = string.Empty;
            _txtSha1.Text = string.Empty;
            _btnCopyBlake3.Enabled = false;
            _btnCopySha3_512.Enabled = false;
            _btnCopySha3_256.Enabled = false;
            _btnCopySha512.Enabled = false;
            _btnCopySha384.Enabled = false;
            _btnCopySha256.Enabled = false;
            _btnCopySha1.Enabled = false;
            _progressBar.Visible = true;
            _progressBar.IsRunning = true;
            UpdateVerificationBadge();

            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var result = await GenerateHash.ComputeAllHashesAsync(filePath, ct);
                sw.Stop();

                if (IsDisposed || ct.IsCancellationRequested) return;

                _lastResult = result;
                _txtBlake3.Text = result.Blake3;
                _txtSha3_512.Text = result.Sha3_512;
                _txtSha3_256.Text = result.Sha3_256;
                _txtSha512.Text = result.Sha512;
                _txtSha384.Text = result.Sha384;
                _txtSha256.Text = result.Sha256;
                _txtSha1.Text = result.Sha1;
                _btnCopyBlake3.Enabled = true;
                _btnCopySha3_512.Enabled = true;
                _btnCopySha3_256.Enabled = true;
                _btnCopySha512.Enabled = true;
                _btnCopySha384.Enabled = true;
                _btnCopySha256.Enabled = true;
                _btnCopySha1.Enabled = true;
                _lblFileInfo.Text = $"{Path.GetFileName(filePath)}  •  {FormatSize(result.FileSizeBytes)}  •  Computed in {sw.ElapsedMilliseconds}ms";
                UpdateVerificationBadge();
            }
            catch (OperationCanceledException)
            {
                // Replaced by a newer selection
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    _lblFileInfo.Text = $"Error: {ex.Message}";
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    _progressBar.Visible = false;
                    _progressBar.IsRunning = false;
                }
            }
        }

        private void UpdateVerificationBadge()
        {
            string expected = (_txtExpectedHash.Text ?? string.Empty).Trim().Replace(" ", string.Empty).Replace("-", string.Empty);

            if (_lastResult == null)
            {
                _badgeVerifyResult.Text = "Select or drop a file to compute hashes";
                _badgeVerifyResult.Tone = FluentBadgeTone.Neutral;
                return;
            }

            if (string.IsNullOrEmpty(expected))
            {
                _badgeVerifyResult.Text = "Paste an expected checksum above to verify";
                _badgeVerifyResult.Tone = FluentBadgeTone.Neutral;
                return;
            }

            if (string.Equals(expected, _lastResult.Blake3, StringComparison.OrdinalIgnoreCase))
            {
                _badgeVerifyResult.Text = "Verified — BLAKE3 Match";
                _badgeVerifyResult.Tone = FluentBadgeTone.Success;
            }
            else if (string.Equals(expected, _lastResult.Sha3_512, StringComparison.OrdinalIgnoreCase))
            {
                _badgeVerifyResult.Text = "Verified — SHA3-512 Match";
                _badgeVerifyResult.Tone = FluentBadgeTone.Success;
            }
            else if (string.Equals(expected, _lastResult.Sha3_256, StringComparison.OrdinalIgnoreCase))
            {
                _badgeVerifyResult.Text = "Verified — SHA3-256 Match";
                _badgeVerifyResult.Tone = FluentBadgeTone.Success;
            }
            else if (string.Equals(expected, _lastResult.Sha512, StringComparison.OrdinalIgnoreCase))
            {
                _badgeVerifyResult.Text = "Verified — SHA-512 Match";
                _badgeVerifyResult.Tone = FluentBadgeTone.Success;
            }
            else if (string.Equals(expected, _lastResult.Sha384, StringComparison.OrdinalIgnoreCase))
            {
                _badgeVerifyResult.Text = "Verified — SHA-384 Match";
                _badgeVerifyResult.Tone = FluentBadgeTone.Success;
            }
            else if (string.Equals(expected, _lastResult.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                _badgeVerifyResult.Text = "Verified — SHA-256 Match";
                _badgeVerifyResult.Tone = FluentBadgeTone.Success;
            }
            else if (string.Equals(expected, _lastResult.Sha1, StringComparison.OrdinalIgnoreCase))
            {
                _badgeVerifyResult.Text = "Verified — SHA-1 Match";
                _badgeVerifyResult.Tone = FluentBadgeTone.Success;
            }
            else
            {
                _badgeVerifyResult.Text = "Checksum Mismatch — File does not match expected hash";
                _badgeVerifyResult.Tone = FluentBadgeTone.Danger;
            }
        }

        private static string FormatSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int idx = 0;
            while (size >= 1024 && idx < units.Length - 1)
            {
                size /= 1024;
                idx++;
            }
            return idx == 0 ? $"{bytes:N0} B" : $"{size:0.##} {units[idx]}";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hashCts?.Cancel();
                _hashCts?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

