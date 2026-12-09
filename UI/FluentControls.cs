using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace VeriHash.UI
{
    public enum FluentButtonVariant
    {
        Secondary,
        Primary,
        Success,
        Danger,
        Subtle
    }

    public enum FluentBadgeTone
    {
        Neutral,
        Accent,
        Success,
        Warning,
        Danger
    }

    /// <summary>
    /// Windows 11 elevated rounded card container.
    /// </summary>
    public class FluentCard : Panel
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CornerRadius { get; set; } = 8;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UseSecondarySurface { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? CustomFillColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? CustomBorderColor { get; set; }

        public FluentCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Padding = new Padding(16);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Handled cleanly in OnPaint to avoid shared double-buffer artifacts
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var palette = Windows11Theme.Current;
            var fill = CustomFillColor ?? (UseSecondarySurface ? palette.CardBackgroundSecondary : palette.CardBackground);
            var border = CustomBorderColor ?? palette.CardBorder;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = Windows11Theme.CreateRoundedRectPath(rect, CornerRadius);
            using var brush = new SolidBrush(fill);
            using var pen = new Pen(border, 1f);

            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
    }

    /// <summary>
    /// Windows 11 Fluent rounded button with hover, pressed, disabled, and semantic variants.
    /// </summary>
    public class FluentButton : Button
    {
        private bool _isHovered;
        private bool _isPressed;
        private FluentButtonVariant _variant = FluentButtonVariant.Secondary;

        [DefaultValue(FluentButtonVariant.Secondary)]
        public FluentButtonVariant Variant
        {
            get => _variant;
            set
            {
                _variant = value;
                Invalidate();
            }
        }

        [DefaultValue(5)]
        public int CornerRadius { get; set; } = 5;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int HorizontalPadding { get; set; } = 14;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int VerticalPadding { get; set; } = 7;

        public FluentButton()
        {
            SetStyle(ControlStyles.Opaque, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = Windows11Theme.BodyStrong;
            BackColor = Color.Transparent;
            MinimumSize = new Size(0, 30);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var textSize = TextRenderer.MeasureText(Text ?? string.Empty, Font);
            int w = textSize.Width + HorizontalPadding * 2;
            int h = Math.Max(30, textSize.Height + VerticalPadding * 2);
            return new Size(Math.Max(MinimumSize.Width, w), Math.Max(MinimumSize.Height, h));
        }

        public void FitToText(int minWidth = 0, int minHeight = 32)
        {
            var pref = GetPreferredSize(Size.Empty);
            Size = new Size(Math.Max(minWidth, pref.Width), Math.Max(minHeight, pref.Height));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            _isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _isPressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Handled cleanly in OnPaint (ButtonBase sets Opaque which skips OnPaintBackground)
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var palette = Windows11Theme.Current;
            Color fill;
            Color border;
            Color text;

            if (!Enabled)
            {
                fill = _variant == FluentButtonVariant.Subtle ? Color.Transparent : palette.ControlFillDisabled;
                border = _variant == FluentButtonVariant.Subtle ? Color.Transparent : palette.SubtleDivider;
                text = palette.TextDisabled;
            }
            else
            {
                switch (_variant)
                {
                    case FluentButtonVariant.Primary:
                        fill = _isPressed ? palette.AccentPressed : _isHovered ? palette.AccentHover : palette.Accent;
                        border = fill;
                        text = palette.AccentText;
                        break;
                    case FluentButtonVariant.Success:
                        fill = _isPressed ? palette.Success : _isHovered ? palette.SuccessHover : palette.Success;
                        border = fill;
                        text = palette.IsDark ? Color.FromArgb(10, 26, 12) : Color.White;
                        break;
                    case FluentButtonVariant.Danger:
                        fill = _isPressed ? palette.DangerPressed : _isHovered ? palette.DangerHover : palette.Danger;
                        border = fill;
                        text = Color.White;
                        break;
                    case FluentButtonVariant.Subtle:
                        fill = _isPressed ? palette.SubtlePressed : _isHovered ? palette.SubtleHover : Color.Transparent;
                        border = Color.Transparent;
                        text = palette.TextPrimary;
                        break;
                    default:
                        fill = _isPressed ? palette.ControlFillPressed : _isHovered ? palette.ControlFillHover : palette.ControlFill;
                        border = palette.ControlBorder;
                        text = palette.TextPrimary;
                        break;
                }
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = Windows11Theme.CreateRoundedRectPath(rect, CornerRadius);

            if (fill != Color.Transparent)
            {
                using var fillBrush = new SolidBrush(fill);
                g.FillPath(fillBrush, path);
            }

            if (border != Color.Transparent)
            {
                using var borderPen = new Pen(border, 1f);
                g.DrawPath(borderPen, path);
            }

            if (Focused && ShowFocusCues && Enabled)
            {
                var focusRect = RectangleF.Inflate(rect, -2f, -2f);
                using var focusPath = Windows11Theme.CreateRoundedRectPath(focusRect, Math.Max(2, CornerRadius - 1));
                using var focusPen = new Pen(palette.Accent, 1.5f);
                g.DrawPath(focusPen, focusPath);
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            );
        }

        internal static Color ResolveParentSurfaceColor(Control control)
        {
            var current = control.Parent;
            while (current != null)
            {
                if (current is FluentCard card)
                {
                    if (card.CustomFillColor.HasValue)
                        return card.CustomFillColor.Value;
                    return card.UseSecondarySurface
                        ? Windows11Theme.Current.CardBackgroundSecondary
                        : Windows11Theme.Current.CardBackground;
                }
                if (current.BackColor.A == 255)
                    return current.BackColor;
                current = current.Parent;
            }
            return Windows11Theme.Current.WindowBackground;
        }
    }

    /// <summary>
    /// Compact circular Windows 11 Fluent info/help icon button.
    /// </summary>
    public class FluentInfoIconButton : Control
    {
        private bool _isHovered;
        private bool _isPressed;

        public FluentInfoIconButton()
        {
            SetStyle(ControlStyles.Opaque, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(28, 28);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            Font = Windows11Theme.CaptionStrong;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            _isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _isPressed = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _isPressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var palette = Windows11Theme.Current;

            if (Enabled && (_isHovered || _isPressed))
            {
                var hoverRect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using var hoverBrush = new SolidBrush(_isPressed ? palette.SubtlePressed : palette.SubtleHover);
                g.FillEllipse(hoverBrush, hoverRect);
            }

            float pad = Math.Max(4f, Width * 0.16f);
            var ringRect = new RectangleF(pad, pad, Width - pad * 2f, Height - pad * 2f);
            Color fg = !Enabled
                ? palette.TextDisabled
                : (_isHovered || _isPressed ? palette.Accent : palette.TextSecondary);

            using (var pen = new Pen(fg, 1.4f))
            {
                g.DrawEllipse(pen, ringRect);
            }

            TextRenderer.DrawText(
                g,
                "i",
                Font,
                Rectangle.Round(ringRect),
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            );
        }
    }

    /// <summary>
    /// Windows 11 pill toggle switch control.
    /// </summary>
    public class FluentToggleSwitch : Control
    {
        private bool _checked;
        private bool _isHovered;

        public event EventHandler? CheckedChanged;

        [DefaultValue(false)]
        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    CheckedChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public FluentToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(44, 22);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled)
            {
                Focus();
                Checked = !Checked;
            }
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                Checked = !Checked;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var palette = Windows11Theme.Current;
            var trackRect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float radius = trackRect.Height / 2f;

            using var trackPath = Windows11Theme.CreateRoundedRectPath(trackRect, radius);

            if (!Enabled)
            {
                using var fillBrush = new SolidBrush(palette.ControlFillDisabled);
                using var borderPen = new Pen(palette.SubtleDivider, 1f);
                g.FillPath(fillBrush, trackPath);
                g.DrawPath(borderPen, trackPath);
            }
            else if (_checked)
            {
                var fill = _isHovered ? palette.AccentHover : palette.Accent;
                using var fillBrush = new SolidBrush(fill);
                g.FillPath(fillBrush, trackPath);
            }
            else
            {
                var fill = _isHovered ? palette.ControlFillHover : palette.ControlFill;
                using var fillBrush = new SolidBrush(fill);
                using var borderPen = new Pen(palette.TextSecondary, 1.2f);
                g.FillPath(fillBrush, trackPath);
                g.DrawPath(borderPen, trackPath);
            }

            float knobDiameter = trackRect.Height - 6f;
            float knobY = trackRect.Y + 3f;
            float knobX = _checked
                ? trackRect.Right - knobDiameter - 3f
                : trackRect.X + 3f;

            Color knobColor;
            if (!Enabled)
                knobColor = palette.TextDisabled;
            else if (_checked)
                knobColor = palette.AccentText;
            else
                knobColor = palette.TextSecondary;

            using var knobBrush = new SolidBrush(knobColor);
            g.FillEllipse(knobBrush, knobX, knobY, knobDiameter, knobDiameter);
        }
    }

    /// <summary>
    /// Rounded pill badge with optional status dot.
    /// </summary>
    public class FluentBadge : Control
    {
        private FluentBadgeTone _tone = FluentBadgeTone.Neutral;
        private bool _showDot;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentBadgeTone Tone
        {
            get => _tone;
            set { _tone = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ShowDot
        {
            get => _showDot;
            set { _showDot = value; UpdateAutoWidth(); Invalidate(); }
        }

        [AllowNull]
        public override string Text
        {
            get => base.Text;
            set
            {
                base.Text = value ?? string.Empty;
                UpdateAutoWidth();
                Invalidate();
            }
        }

        public FluentBadge()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Font = Windows11Theme.CaptionStrong;
            BackColor = Color.Transparent;
            UpdateAutoSize();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var textSize = TextRenderer.MeasureText(Text ?? string.Empty, Font);
            int dotWidth = _showDot ? 14 : 0;
            int w = Math.Max(52, textSize.Width + 22 + dotWidth);
            int h = Math.Max(24, textSize.Height + 8);
            return new Size(w, h);
        }

        private void UpdateAutoSize()
        {
            Size = GetPreferredSize(Size.Empty);
        }

        private void UpdateAutoWidth()
        {
            UpdateAutoSize();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateAutoSize();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var palette = Windows11Theme.Current;
            (Color bg, Color fg, Color dot) = _tone switch
            {
                FluentBadgeTone.Accent => (palette.AccentSubtleFill, palette.Accent, palette.Accent),
                FluentBadgeTone.Success => (palette.SuccessSubtleFill, palette.SuccessText, palette.Success),
                FluentBadgeTone.Warning => (palette.WarningSubtleFill, palette.Warning, palette.Warning),
                FluentBadgeTone.Danger => (palette.DangerSubtleFill, palette.DangerText, palette.Danger),
                _ => (palette.ControlFillHover, palette.TextSecondary, palette.TextSecondary)
            };

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = Windows11Theme.CreateRoundedRectPath(rect, rect.Height / 2f);
            using var bgBrush = new SolidBrush(bg);
            g.FillPath(bgBrush, path);

            int textLeft = 10;
            if (_showDot)
            {
                using var dotBrush = new SolidBrush(dot);
                g.FillEllipse(dotBrush, 10f, (Height - 7f) / 2f, 7f, 7f);
                textLeft = 22;
            }

            var textRect = new Rectangle(textLeft, 0, Width - textLeft - 8, Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis
            );
        }
    }

    /// <summary>
    /// Windows 11 rounded text input with bottom accent focus underline.
    /// </summary>
    public class FluentTextBox : UserControl
    {
        private readonly TextBox _inner;
        private bool _focused;

        public TextBox InnerTextBox => _inner;

        [AllowNull]
        public override string Text
        {
            get => _inner.Text;
            set => _inner.Text = value ?? string.Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Multiline
        {
            get => _inner.Multiline;
            set
            {
                _inner.Multiline = value;
                _inner.ScrollBars = value ? ScrollBars.Vertical : ScrollBars.None;
                AdjustLayout();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ReadOnly
        {
            get => _inner.ReadOnly;
            set
            {
                _inner.ReadOnly = value;
                ApplyTheme();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PlaceholderText
        {
            get => _inner.PlaceholderText;
            set => _inner.PlaceholderText = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UseSystemPasswordChar
        {
            get => _inner.UseSystemPasswordChar;
            set => _inner.UseSystemPasswordChar = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UseMonospace
        {
            get => _useMonospace;
            set
            {
                _useMonospace = value;
                _inner.Font = value ? Windows11Theme.Mono : Windows11Theme.Body;
            }
        }
        private bool _useMonospace;

        public new event EventHandler? TextChanged
        {
            add => _inner.TextChanged += value;
            remove => _inner.TextChanged -= value;
        }

        public FluentTextBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Windows11Theme.Body
            };
            _inner.GotFocus += (_, _) => { _focused = true; Invalidate(); };
            _inner.LostFocus += (_, _) => { _focused = false; Invalidate(); };

            Controls.Add(_inner);
            Height = 34;
            Padding = new Padding(10, 7, 10, 7);
            ApplyTheme();
            AdjustLayout();
        }

        public void ApplyTheme()
        {
            var palette = Windows11Theme.Current;
            var fill = !Enabled || ReadOnly ? palette.CardBackgroundSecondary : palette.InputBackground;
            _inner.BackColor = fill;
            _inner.ForeColor = Enabled ? palette.TextPrimary : palette.TextDisabled;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            _inner.Enabled = Enabled;
            ApplyTheme();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            AdjustLayout();
        }

        private void AdjustLayout()
        {
            if (_inner.Multiline)
            {
                _inner.Location = new Point(10, 8);
                _inner.Size = new Size(Math.Max(10, Width - 20), Math.Max(16, Height - 16));
            }
            else
            {
                int y = Math.Max(4, (Height - _inner.PreferredHeight) / 2);
                _inner.Location = new Point(10, y);
                _inner.Size = new Size(Math.Max(10, Width - 20), _inner.PreferredHeight);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var palette = Windows11Theme.Current;
            var fill = !Enabled || ReadOnly ? palette.CardBackgroundSecondary : palette.InputBackground;
            var border = _focused && Enabled ? palette.Accent : palette.InputBorder;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = Windows11Theme.CreateRoundedRectPath(rect, 5f);
            using var fillBrush = new SolidBrush(fill);
            using var borderPen = new Pen(border, 1f);

            g.FillPath(fillBrush, path);
            g.DrawPath(borderPen, path);

            // Signature Windows 11 bottom accent line when focused
            if (_focused && Enabled && !ReadOnly)
            {
                using var accentPen = new Pen(palette.Accent, 2f);
                g.DrawLine(accentPen, 4f, Height - 1.5f, Width - 4f, Height - 1.5f);
            }
            else if (Enabled && !ReadOnly)
            {
                using var subtlePen = new Pen(palette.TextSecondary, 1f);
                g.DrawLine(subtlePen, 4f, Height - 1f, Width - 4f, Height - 1f);
            }
        }
    }

    public sealed class SegmentedOption
    {
        public string Value { get; }
        public string Label { get; }

        public SegmentedOption(string value, string? label = null)
        {
            Value = value;
            Label = label ?? value;
        }
    }

    /// <summary>
    /// Modern Windows 11 segmented pill selector (replaces legacy ListBox for fixed choices).
    /// </summary>
    public class FluentSegmentedControl : Control
    {
        private readonly List<SegmentedOption> _options = new();
        private int _selectedIndex = -1;
        private int _hoveredIndex = -1;

        public event EventHandler? SelectedIndexChanged;

        public IReadOnlyList<SegmentedOption> Options => _options;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (value >= -1 && value < _options.Count && _selectedIndex != value)
                {
                    _selectedIndex = value;
                    Invalidate();
                    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? SelectedValue
        {
            get => _selectedIndex >= 0 && _selectedIndex < _options.Count ? _options[_selectedIndex].Value : null;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    SelectedIndex = -1;
                    return;
                }
                int idx = _options.FindIndex(o => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase));
                SelectedIndex = idx;
            }
        }

        public FluentSegmentedControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            Font = Windows11Theme.BodyStrong;
            Height = 36;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        public void SetOptions(IEnumerable<SegmentedOption> options)
        {
            _options.Clear();
            _options.AddRange(options);
            _selectedIndex = _options.Count > 0 ? 0 : -1;
            Invalidate();
        }

        private RectangleF GetSegmentRect(int index)
        {
            if (_options.Count == 0) return RectangleF.Empty;
            float pad = 3f;
            float totalWidth = Width - pad * 2f;
            float segWidth = totalWidth / _options.Count;
            return new RectangleF(pad + index * segWidth, pad, segWidth, Height - pad * 2f);
        }

        private int HitTestIndex(Point p)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                if (GetSegmentRect(i).Contains(p))
                    return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTestIndex(e.Location);
            if (idx != _hoveredIndex)
            {
                _hoveredIndex = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoveredIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                int idx = HitTestIndex(e.Location);
                if (idx >= 0)
                {
                    Focus();
                    SelectedIndex = idx;
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var palette = Windows11Theme.Current;
            var outerRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var outerPath = Windows11Theme.CreateRoundedRectPath(outerRect, 6f);
            using var trackBrush = new SolidBrush(palette.CardBackgroundSecondary);
            using var borderPen = new Pen(palette.ControlBorder, 1f);
            g.FillPath(trackBrush, outerPath);
            g.DrawPath(borderPen, outerPath);

            for (int i = 0; i < _options.Count; i++)
            {
                var segRect = GetSegmentRect(i);
                bool isSelected = i == _selectedIndex;
                bool isHovered = i == _hoveredIndex;

                if (isSelected)
                {
                    using var segPath = Windows11Theme.CreateRoundedRectPath(segRect, 4.5f);
                    using var accentBrush = new SolidBrush(Enabled ? palette.Accent : palette.SubtleDivider);
                    g.FillPath(accentBrush, segPath);
                }
                else if (isHovered && Enabled)
                {
                    using var segPath = Windows11Theme.CreateRoundedRectPath(segRect, 4.5f);
                    using var hoverBrush = new SolidBrush(palette.SubtleHover);
                    g.FillPath(hoverBrush, segPath);
                }

                var textColor = !Enabled
                    ? palette.TextDisabled
                    : (isSelected ? palette.AccentText : palette.TextPrimary);

                TextRenderer.DrawText(
                    g,
                    _options[i].Label,
                    isSelected ? Windows11Theme.BodyStrong : Windows11Theme.Body,
                    Rectangle.Round(segRect),
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                );
            }
        }
    }

    /// <summary>
    /// Sleek Windows 11 thin indeterminate progress bar.
    /// </summary>
    public class FluentProgressBar : Control
    {
        private readonly System.Windows.Forms.Timer _animTimer;
        private float _phase;
        private bool _running = true;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsRunning
        {
            get => _running;
            set
            {
                _running = value;
                _animTimer.Enabled = value && Visible;
                Invalidate();
            }
        }

        public FluentProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Height = 4;
            BackColor = Color.Transparent;

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _animTimer.Tick += (_, _) =>
            {
                _phase += 0.025f;
                if (_phase > 1.4f) _phase = -0.4f;
                Invalidate();
            };
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            _animTimer.Enabled = _running && Visible;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var palette = Windows11Theme.Current;
            var trackRect = new RectangleF(0, 0, Width, Height);
            using var trackPath = Windows11Theme.CreateRoundedRectPath(trackRect, Height / 2f);
            using var trackBrush = new SolidBrush(palette.SubtleDivider);
            g.FillPath(trackBrush, trackPath);

            if (!_running) return;

            float barWidth = Width * 0.32f;
            float x = _phase * Width;
            float left = Math.Max(0, x);
            float right = Math.Min(Width, x + barWidth);
            if (right > left)
            {
                var barRect = new RectangleF(left, 0, right - left, Height);
                using var barPath = Windows11Theme.CreateRoundedRectPath(barRect, Height / 2f);
                using var barBrush = new SolidBrush(palette.Accent);
                g.FillPath(barBrush, barPath);
            }
        }
    }

    /// <summary>
    /// Modern Windows 11 renderer for ContextMenuStrip (system tray menu).
    /// </summary>
    public class FluentToolStripRenderer : ToolStripProfessionalRenderer
    {
        public FluentToolStripRenderer() : base(new FluentColorTable())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            var palette = Windows11Theme.Current;
            using var brush = new SolidBrush(palette.CardBackground);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var palette = Windows11Theme.Current;
            using var pen = new Pen(palette.CardBorder, 1f);
            var rect = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            e.Graphics.DrawRectangle(pen, rect);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            bool isChecked = e.Item is ToolStripMenuItem mi && mi.Checked;
            if (!e.Item.Selected && !isChecked) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var palette = Windows11Theme.Current;
            var rect = new RectangleF(4, 2, e.Item.Width - 8, e.Item.Height - 4);
            using var path = Windows11Theme.CreateRoundedRectPath(rect, 4f);
            using var brush = new SolidBrush(e.Item.Selected ? palette.SubtleHover : palette.ControlFillHover);
            g.FillPath(brush, path);

            if (isChecked)
            {
                var pillRect = new RectangleF(7f, (e.Item.Height - 14f) / 2f, 3f, 14f);
                using var pillPath = Windows11Theme.CreateRoundedRectPath(pillRect, 1.5f);
                using var pillBrush = new SolidBrush(palette.Accent);
                g.FillPath(pillBrush, pillPath);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Windows11Theme.Current.TextPrimary : Windows11Theme.Current.TextDisabled;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var palette = Windows11Theme.Current;
            int y = e.Item.Height / 2;
            using var pen = new Pen(palette.SubtleDivider, 1f);
            e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
        }

        private class FluentColorTable : ProfessionalColorTable
        {
            public override Color ImageMarginGradientBegin => Windows11Theme.Current.CardBackground;
            public override Color ImageMarginGradientMiddle => Windows11Theme.Current.CardBackground;
            public override Color ImageMarginGradientEnd => Windows11Theme.Current.CardBackground;
            public override Color MenuBorder => Windows11Theme.Current.CardBorder;
            public override Color ToolStripDropDownBackground => Windows11Theme.Current.CardBackground;
        }
    }

    /// <summary>
    /// Pure Windows 11 Fluent dropdown selector with zero native Win32 ComboBox chrome or white borders.
    /// Matches FluentTextBox corner radius, border, hover, and Light/Dark theming.
    /// </summary>
    public class FluentComboBox : Control
    {
        public sealed class ItemCollection
        {
            private readonly FluentComboBox _owner;
            private readonly List<object> _items = new();

            internal ItemCollection(FluentComboBox owner) => _owner = owner;

            public int Count => _items.Count;
            public object this[int index] => _items[index];

            public void Add(object item)
            {
                _items.Add(item);
                _owner.Invalidate();
            }

            public void AddRange(IEnumerable<object> items)
            {
                _items.AddRange(items);
                _owner.Invalidate();
            }

            public void Clear()
            {
                _items.Clear();
                _owner._selectedIndex = -1;
                _owner.Invalidate();
            }
        }

        private int _selectedIndex = -1;
        private bool _hovered;
        private bool _dropdownOpen;
        private long _lastClosedTick;
        private ContextMenuStrip? _activeMenu;

        public ItemCollection Items { get; }

        public event EventHandler? SelectedIndexChanged;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (value >= -1 && value < Items.Count && _selectedIndex != value)
                {
                    _selectedIndex = value;
                    Invalidate();
                    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object? SelectedItem
        {
            get => _selectedIndex >= 0 && _selectedIndex < Items.Count ? Items[_selectedIndex] : null;
            set
            {
                if (value == null)
                {
                    SelectedIndex = -1;
                    return;
                }
                for (int i = 0; i < Items.Count; i++)
                {
                    if (Equals(Items[i], value))
                    {
                        SelectedIndex = i;
                        return;
                    }
                }
            }
        }

        public FluentComboBox()
        {
            Items = new ItemCollection(this);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            Font = Windows11Theme.Body;
            Height = 34;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        public void ApplyTheme()
        {
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            if (!Enabled)
            {
                _hovered = false;
                _activeMenu?.Close();
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            if (Enabled)
            {
                _hovered = true;
                Invalidate();
            }
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;

            Focus();

            // Prevent immediate reopen when user clicks the box to dismiss the open popup
            if (Environment.TickCount64 - _lastClosedTick < 180)
                return;

            ShowDropDown();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled || Items.Count == 0) return;

            if (e.KeyCode is Keys.Space or Keys.Enter || (e.Alt && e.KeyCode == Keys.Down))
            {
                ShowDropDown();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down && _selectedIndex < Items.Count - 1)
            {
                SelectedIndex = _selectedIndex + 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up && _selectedIndex > 0)
            {
                SelectedIndex = _selectedIndex - 1;
                e.Handled = true;
            }
        }

        private void ShowDropDown()
        {
            if (Items.Count == 0) return;

            _activeMenu?.Dispose();

            var palette = Windows11Theme.Current;
            var menu = new ContextMenuStrip
            {
                Renderer = new FluentToolStripRenderer(),
                Font = Font,
                ShowImageMargin = false,
                ShowCheckMargin = false,
                AutoSize = true,
                Padding = new Padding(2, 4, 2, 4),
                BackColor = palette.CardBackground,
                ForeColor = palette.TextPrimary
            };

            int desiredWidth = Width;
            int itemHeight = Math.Max(30, TextRenderer.MeasureText("Ag", Font).Height + 12);

            for (int i = 0; i < Items.Count; i++)
            {
                int idx = i;
                string text = Items[i]?.ToString() ?? string.Empty;
                int measured = TextRenderer.MeasureText(text, Font).Width + 36;
                if (measured > desiredWidth) desiredWidth = measured;
            }

            // Keep popup width aligned with the box unless items need extra room (capped cleanly)
            int maxMenuWidth = Math.Max(Width, (int)(Width * 1.45));
            desiredWidth = Math.Min(desiredWidth, maxMenuWidth);

            for (int i = 0; i < Items.Count; i++)
            {
                int idx = i;
                string text = Items[i]?.ToString() ?? string.Empty;
                var mi = new ToolStripMenuItem(text)
                {
                    AutoSize = false,
                    Size = new Size(desiredWidth - 4, itemHeight),
                    Checked = idx == _selectedIndex,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(8, 0, 8, 0)
                };
                mi.Click += (_, _) => SelectedIndex = idx;
                menu.Items.Add(mi);
            }

            menu.Closed += (_, _) =>
            {
                _dropdownOpen = false;
                _lastClosedTick = Environment.TickCount64;
                Invalidate();
            };

            _activeMenu = menu;
            _dropdownOpen = true;
            Invalidate();

            menu.Show(this, new Point(0, Height + 2));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _activeMenu?.Dispose();
                _activeMenu = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FluentButton.ResolveParentSurfaceColor(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var palette = Windows11Theme.Current;
            Color fill = !Enabled
                ? palette.CardBackgroundSecondary
                : _dropdownOpen
                    ? palette.ControlFillPressed
                    : _hovered
                        ? palette.ControlFillHover
                        : palette.InputBackground;

            Color border = (_dropdownOpen || Focused) && Enabled
                ? palette.Accent
                : palette.InputBorder;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = Windows11Theme.CreateRoundedRectPath(rect, 5f);
            using var fillBrush = new SolidBrush(fill);
            using var borderPen = new Pen(border, 1f);

            g.FillPath(fillBrush, path);
            g.DrawPath(borderPen, path);

            // Subtle bottom edge matching FluentTextBox
            if ((_dropdownOpen || Focused) && Enabled)
            {
                using var accentPen = new Pen(palette.Accent, 2f);
                g.DrawLine(accentPen, 4f, Height - 1.5f, Width - 4f, Height - 1.5f);
            }

            // Selected item text
            int chevronArea = 30;
            string displayText = SelectedItem?.ToString() ?? string.Empty;
            var textRect = new Rectangle(10, 0, Math.Max(10, Width - 10 - chevronArea), Height);
            TextRenderer.DrawText(
                g,
                displayText,
                Font,
                textRect,
                Enabled ? palette.TextPrimary : palette.TextDisabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
            );

            // Crisp Windows 11 chevron
            float cx = Width - (chevronArea / 2f);
            float cy = Height / 2f;
            float halfW = 4f;
            float halfH = 2.2f;
            using var chevronPen = new Pen(Enabled ? palette.TextSecondary : palette.TextDisabled, 1.5f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            if (_dropdownOpen)
            {
                g.DrawLines(chevronPen, new[]
                {
                    new PointF(cx - halfW, cy + halfH),
                    new PointF(cx, cy - halfH),
                    new PointF(cx + halfW, cy + halfH)
                });
            }
            else
            {
                g.DrawLines(chevronPen, new[]
                {
                    new PointF(cx - halfW, cy - halfH),
                    new PointF(cx, cy + halfH),
                    new PointF(cx + halfW, cy - halfH)
                });
            }
        }
    }
}

