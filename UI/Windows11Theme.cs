using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VeriHash.UI
{
    public enum AppThemeMode
    {
        System,
        Light,
        Dark
    }

    public sealed class ThemePalette
    {
        public bool IsDark { get; init; }

        // Surfaces
        public Color WindowBackground { get; init; }
        public Color CardBackground { get; init; }
        public Color CardBackgroundSecondary { get; init; }
        public Color CardBorder { get; init; }
        public Color SubtleDivider { get; init; }
        public Color FooterBackground { get; init; }

        // Text
        public Color TextPrimary { get; init; }
        public Color TextSecondary { get; init; }
        public Color TextDisabled { get; init; }

        // Accent (Windows 11 Fluent Blue)
        public Color Accent { get; init; }
        public Color AccentHover { get; init; }
        public Color AccentPressed { get; init; }
        public Color AccentText { get; init; }
        public Color AccentSubtleFill { get; init; }

        // Controls
        public Color ControlFill { get; init; }
        public Color ControlFillHover { get; init; }
        public Color ControlFillPressed { get; init; }
        public Color ControlFillDisabled { get; init; }
        public Color ControlBorder { get; init; }
        public Color SubtleHover { get; init; }
        public Color SubtlePressed { get; init; }
        public Color InputBackground { get; init; }
        public Color InputBorder { get; init; }

        // Semantic Status
        public Color Success { get; init; }
        public Color SuccessHover { get; init; }
        public Color SuccessSubtleFill { get; init; }
        public Color SuccessText { get; init; }

        public Color Danger { get; init; }
        public Color DangerHover { get; init; }
        public Color DangerPressed { get; init; }
        public Color DangerSubtleFill { get; init; }
        public Color DangerText { get; init; }

        public Color Warning { get; init; }
        public Color WarningSubtleFill { get; init; }

        // Console / Log viewer
        public Color ConsoleBackground { get; init; }
        public Color ConsoleBorder { get; init; }
        public Color ConsoleText { get; init; }
        public Color ConsoleTimestamp { get; init; }
        public Color ConsoleSuccess { get; init; }
        public Color ConsoleWarning { get; init; }
        public Color ConsoleError { get; init; }
    }

    public static class Windows11Theme
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;

        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private static AppThemeMode _mode = AppThemeMode.System;
        public static event EventHandler? ThemeChanged;

        public static AppThemeMode Mode
        {
            get => _mode;
            set
            {
                if (_mode != value)
                {
                    _mode = value;
                    ThemeChanged?.Invoke(null, EventArgs.Empty);
                }
            }
        }

        public static bool IsDarkMode => _mode switch
        {
            AppThemeMode.Dark => true,
            AppThemeMode.Light => false,
            _ => ReadSystemDarkMode()
        };

        public static ThemePalette Current => IsDarkMode ? DarkPalette : LightPalette;

        public static void ToggleTheme()
        {
            Mode = IsDarkMode ? AppThemeMode.Light : AppThemeMode.Dark;
            try
            {
                Properties.Settings.Default.themeMode = Mode.ToString();
                Properties.Settings.Default.Save();
            }
            catch
            {
                // Ignore settings persistence failures
            }
        }

        public static bool ReadSystemDarkMode()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                if (key?.GetValue("AppsUseLightTheme") is int value)
                {
                    return value == 0;
                }
            }
            catch
            {
                // Fallback to light mode if registry access is restricted
            }
            return false;
        }

        public static readonly ThemePalette LightPalette = new()
        {
            IsDark = false,
            WindowBackground = Color.FromArgb(243, 243, 243),      // #F3F3F3 Win11 Mica Light
            CardBackground = Color.FromArgb(255, 255, 255),        // #FFFFFF Elevated Card
            CardBackgroundSecondary = Color.FromArgb(249, 249, 249),
            CardBorder = Color.FromArgb(229, 229, 229),            // #E5E5E5 Hairline
            SubtleDivider = Color.FromArgb(234, 234, 234),
            FooterBackground = Color.FromArgb(248, 248, 248),

            TextPrimary = Color.FromArgb(27, 27, 27),              // #1B1B1B
            TextSecondary = Color.FromArgb(97, 97, 97),            // #616161
            TextDisabled = Color.FromArgb(160, 160, 160),

            Accent = Color.FromArgb(0, 103, 192),                  // #0067C0 Win11 Fluent Blue
            AccentHover = Color.FromArgb(25, 117, 197),
            AccentPressed = Color.FromArgb(0, 84, 158),
            AccentText = Color.White,
            AccentSubtleFill = Color.FromArgb(232, 243, 253),

            ControlFill = Color.FromArgb(251, 251, 251),
            ControlFillHover = Color.FromArgb(245, 245, 245),
            ControlFillPressed = Color.FromArgb(238, 238, 238),
            ControlFillDisabled = Color.FromArgb(245, 245, 245),
            ControlBorder = Color.FromArgb(214, 214, 214),
            SubtleHover = Color.FromArgb(234, 234, 234),
            SubtlePressed = Color.FromArgb(224, 224, 224),
            InputBackground = Color.White,
            InputBorder = Color.FromArgb(210, 210, 210),

            Success = Color.FromArgb(15, 123, 15),                 // #0F7B0F
            SuccessHover = Color.FromArgb(18, 138, 18),
            SuccessSubtleFill = Color.FromArgb(223, 246, 221),
            SuccessText = Color.FromArgb(15, 123, 15),

            Danger = Color.FromArgb(196, 43, 28),                  // #C42B1C
            DangerHover = Color.FromArgb(212, 58, 43),
            DangerPressed = Color.FromArgb(168, 35, 22),
            DangerSubtleFill = Color.FromArgb(253, 231, 233),
            DangerText = Color.FromArgb(196, 43, 28),

            Warning = Color.FromArgb(157, 93, 0),
            WarningSubtleFill = Color.FromArgb(255, 244, 206),

            ConsoleBackground = Color.FromArgb(24, 26, 30),
            ConsoleBorder = Color.FromArgb(46, 50, 58),
            ConsoleText = Color.FromArgb(226, 232, 240),
            ConsoleTimestamp = Color.FromArgb(132, 146, 166),
            ConsoleSuccess = Color.FromArgb(108, 203, 95),
            ConsoleWarning = Color.FromArgb(252, 225, 0),
            ConsoleError = Color.FromArgb(255, 153, 164)
        };

        public static readonly ThemePalette DarkPalette = new()
        {
            IsDark = true,
            WindowBackground = Color.FromArgb(32, 32, 32),         // #202020 Win11 Mica Dark
            CardBackground = Color.FromArgb(43, 43, 43),           // #2B2B2B Elevated Card
            CardBackgroundSecondary = Color.FromArgb(38, 38, 38),
            CardBorder = Color.FromArgb(56, 56, 56),               // #383838 Hairline
            SubtleDivider = Color.FromArgb(52, 52, 52),
            FooterBackground = Color.FromArgb(28, 28, 28),

            TextPrimary = Color.FromArgb(255, 255, 255),
            TextSecondary = Color.FromArgb(182, 182, 182),
            TextDisabled = Color.FromArgb(115, 115, 115),

            Accent = Color.FromArgb(96, 205, 255),                 // #60CDFF Win11 Dark Accent
            AccentHover = Color.FromArgb(120, 213, 255),
            AccentPressed = Color.FromArgb(76, 184, 235),
            AccentText = Color.FromArgb(0, 24, 38),
            AccentSubtleFill = Color.FromArgb(30, 56, 72),

            ControlFill = Color.FromArgb(54, 54, 54),
            ControlFillHover = Color.FromArgb(64, 64, 64),
            ControlFillPressed = Color.FromArgb(48, 48, 48),
            ControlFillDisabled = Color.FromArgb(45, 45, 45),
            ControlBorder = Color.FromArgb(72, 72, 72),
            SubtleHover = Color.FromArgb(50, 50, 50),
            SubtlePressed = Color.FromArgb(42, 42, 42),
            InputBackground = Color.FromArgb(34, 34, 34),
            InputBorder = Color.FromArgb(74, 74, 74),

            Success = Color.FromArgb(108, 203, 95),
            SuccessHover = Color.FromArgb(126, 214, 114),
            SuccessSubtleFill = Color.FromArgb(32, 58, 36),
            SuccessText = Color.FromArgb(108, 203, 95),

            Danger = Color.FromArgb(232, 76, 61),
            DangerHover = Color.FromArgb(242, 96, 82),
            DangerPressed = Color.FromArgb(204, 58, 44),
            DangerSubtleFill = Color.FromArgb(70, 35, 38),
            DangerText = Color.FromArgb(255, 153, 164),

            Warning = Color.FromArgb(252, 225, 0),
            WarningSubtleFill = Color.FromArgb(67, 53, 25),

            ConsoleBackground = Color.FromArgb(22, 22, 24),
            ConsoleBorder = Color.FromArgb(54, 54, 58),
            ConsoleText = Color.FromArgb(226, 232, 240),
            ConsoleTimestamp = Color.FromArgb(132, 146, 166),
            ConsoleSuccess = Color.FromArgb(108, 203, 95),
            ConsoleWarning = Color.FromArgb(252, 225, 0),
            ConsoleError = Color.FromArgb(255, 153, 164)
        };

        // Typography helpers with graceful fallback
        private static readonly string PrimaryFontFamily = ResolveFontFamily("Segoe UI Variable Text", "Segoe UI");
        private static readonly string DisplayFontFamily = ResolveFontFamily("Segoe UI Variable Display", "Segoe UI");
        private static readonly string MonoFontFamily = ResolveFontFamily("Cascadia Mono", "Cascadia Code", "Consolas");

        private static string ResolveFontFamily(params string[] candidates)
        {
            foreach (var name in candidates)
            {
                try
                {
                    using var f = new Font(name, 9f);
                    if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase))
                        return name;
                }
                catch
                {
                    // Ignore missing font
                }
            }
            return "Segoe UI";
        }

        public static Font TitleLarge => new(DisplayFontFamily, 18f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Title => new(DisplayFontFamily, 14f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Subtitle => new(DisplayFontFamily, 11.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font BodyStrong => new(PrimaryFontFamily, 9.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Body => new(PrimaryFontFamily, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static Font Caption => new(PrimaryFontFamily, 8.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static Font CaptionStrong => new(PrimaryFontFamily, 8.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Mono => new(MonoFontFamily, 9f, FontStyle.Regular, GraphicsUnit.Point);
        public static Font MonoSmall => new(MonoFontFamily, 8.5f, FontStyle.Regular, GraphicsUnit.Point);

        public static void ApplyWindowChrome(Form form)
        {
            if (form == null || !form.IsHandleCreated)
                return;

            var palette = Current;
            try
            {
                int darkMode = palette.IsDark ? 1 : 0;
                DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

                int cornerPref = DWMWCP_ROUND;
                DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

                int captionColor = ColorTranslator.ToWin32(palette.WindowBackground);
                DwmSetWindowAttribute(form.Handle, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));

                int textColor = ColorTranslator.ToWin32(palette.TextPrimary);
                DwmSetWindowAttribute(form.Handle, DWMWA_TEXT_COLOR, ref textColor, sizeof(int));

                int borderColor = ColorTranslator.ToWin32(palette.CardBorder);
                DwmSetWindowAttribute(form.Handle, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
            }
            catch
            {
                // Older Windows versions without DWM attributes safely ignore
            }
        }

        public static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

