using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace YTDownloader
{
    internal static class ThemeHelper
    {
        private static readonly string ThemePrefFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ytslash-theme.txt");

        private static readonly string LegacyThemePrefFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ytdl-gui-theme.txt");

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        public static readonly CubicEase SmoothEaseOut = CreateFrozenEase(EasingMode.EaseOut);
        public static readonly CubicEase SmoothEaseInOut = CreateFrozenEase(EasingMode.EaseInOut);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private static CubicEase CreateFrozenEase(EasingMode mode)
        {
            var ease = new CubicEase { EasingMode = mode };
            ease.Freeze();
            return ease;
        }

        public static bool LoadSavedIsDark(string[] args)
        {
            if (args != null)
            {
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (string.Equals(args[i], "--theme", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(args[i + 1], "light", StringComparison.OrdinalIgnoreCase)) return false;
                        if (string.Equals(args[i + 1], "dark", StringComparison.OrdinalIgnoreCase)) return true;
                    }
                }
            }

            try
            {
                string path = File.Exists(ThemePrefFile) ? ThemePrefFile : LegacyThemePrefFile;
                if (File.Exists(path))
                {
                    string val = File.ReadAllText(path).Trim();
                    if (string.Equals(val, "light", StringComparison.OrdinalIgnoreCase)) return false;
                    if (string.Equals(val, "dark", StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch { }

            return true;
        }

        public static void SaveThemePref(bool isDark)
        {
            try
            {
                File.WriteAllText(ThemePrefFile, isDark ? "dark" : "light");
            }
            catch { }
        }

        public static void ConfigureWindowChrome(Window window, double captionHeight)
        {
            var chrome = new WindowChrome
            {
                CaptionHeight = captionHeight,
                CornerRadius = new CornerRadius(8),
                GlassFrameThickness = new Thickness(1),
                ResizeBorderThickness = new Thickness(0),
                UseAeroCaptionButtons = false
            };
            WindowChrome.SetWindowChrome(window, chrome);

            window.SourceInitialized += (s, e) =>
            {
                try
                {
                    IntPtr hwnd = new WindowInteropHelper(window).Handle;
                    int roundPref = 2; // DWMWCP_ROUND
                    DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref roundPref, sizeof(int));
                }
                catch { }
            };
        }

        public static void ApplyTheme(Window window, bool isDark)
        {
            if (isDark)
            {
                SetColor(window, "BgPrimary", "#202020");
                SetColor(window, "BgTitlebar", "#1A1A1A");
                SetColor(window, "BgHeader", "#272727");
                SetColor(window, "BgPanel", "#262626");
                SetColor(window, "BgStatusbar", "#1A1A1A");
                SetColor(window, "BgSecondary", "#181818");
                SetColor(window, "BgTertiary", "#383838");
                SetColor(window, "BgQuaternary", "#282828");

                SetColor(window, "BorderPrimary", "#3A3A3A");
                SetColor(window, "BorderSecondary", "#333333");
                SetColor(window, "BorderControl", "#454545");
                SetColor(window, "BorderControlBottom", "#3B3B3B");
                SetColor(window, "InputBorder", "#404040");
                SetColor(window, "InputBorderBottom", "#555555");

                SetColor(window, "TextPrimary", "#F2F2F2");
                SetColor(window, "TextSecondary", "#B5B5B5");
                SetColor(window, "TextTertiary", "#8A8A8A");

                SetColor(window, "BtnBg", "#2F2F2F");
                SetColor(window, "InputBg", "#181818");
                SetColor(window, "InputFocusBg", "#141414");

                SetColor(window, "AccentBg", "#4CC2FF");
                SetColor(window, "AccentHover", "#62CAFF");
                SetColor(window, "AccentDown", "#38B5F5");
                SetColor(window, "AccentFg", "#062130");

                SetColor(window, "DangerBg", "#E05347");
                SetColor(window, "DangerHover", "#EC6358");
                SetColor(window, "DangerDown", "#C94439");
                SetColor(window, "DangerFg", "#1A0705");

                SetColor(window, "SegmentTrackBg", "#171717");
                SetColor(window, "SegmentActiveBg", "#323232");
                SetColor(window, "SegmentActiveBorder", "#4A4A4A");

                SetColor(window, "DisabledBg", "#242424");
                SetColor(window, "DisabledBorder", "#333333");
                SetColor(window, "DisabledFg", "#666666");

                SetColor(window, "ProgressTrackBg", "#383838");
                SetColor(window, "CaptionHoverBg", "#18FFFFFF");
                SetColor(window, "CloseHoverBg", "#C42B1C");
                SetColor(window, "CloseHoverFg", "#FFFFFF");

                SetColor(window, "OkMain", "#6CCB5F");
                SetColor(window, "SkyMain", "#4CC2FF");
                SetColor(window, "SkyAlpha8", "#1F4CC2FF");
                SetColor(window, "SkyAlpha16", "#4A4CC2FF");

                SetColor(window, "EmeraldBg", "#246CCB5F");
                SetColor(window, "EmeraldFg", "#6CCB5F");
                SetColor(window, "EmeraldBorder", "#526CCB5F");

                SetColor(window, "RoseBg", "#28E05347");
                SetColor(window, "RoseHoverBg", "#3CE05347");
                SetColor(window, "RoseFg", "#FF8A80");
                SetColor(window, "RoseBorder", "#52E05347");

                SetColor(window, "CheckBg", "#181818");
                SetColor(window, "CheckBorder", "#6E6E6E");

                SetColor(window, "IconTileBg", "#181818");
                SetColor(window, "IconTileBorder", "#666666");
                SetColor(window, "IconTileFg", "#FAFAFA");
            }
            else
            {
                SetColor(window, "BgPrimary", "#F3F3F3");
                SetColor(window, "BgTitlebar", "#ECECEC");
                SetColor(window, "BgHeader", "#FFFFFF");
                SetColor(window, "BgPanel", "#FBFBFB");
                SetColor(window, "BgStatusbar", "#EAEAEA");
                SetColor(window, "BgSecondary", "#FFFFFF");
                SetColor(window, "BgTertiary", "#F2F2F2");
                SetColor(window, "BgQuaternary", "#E6E6E6");

                SetColor(window, "BorderPrimary", "#C9C9C9");
                SetColor(window, "BorderSecondary", "#DCDCDC");
                SetColor(window, "BorderControl", "#C4C4C4");
                SetColor(window, "BorderControlBottom", "#A8A8A8");
                SetColor(window, "InputBorder", "#B8B8B8");
                SetColor(window, "InputBorderBottom", "#8A8A8A");

                SetColor(window, "TextPrimary", "#1A1A1A");
                SetColor(window, "TextSecondary", "#555555");
                SetColor(window, "TextTertiary", "#767676");

                SetColor(window, "BtnBg", "#FDFDFD");
                SetColor(window, "InputBg", "#FFFFFF");
                SetColor(window, "InputFocusBg", "#FFFFFF");

                SetColor(window, "AccentBg", "#0067C0");
                SetColor(window, "AccentHover", "#1473C7");
                SetColor(window, "AccentDown", "#00549E");
                SetColor(window, "AccentFg", "#FFFFFF");

                SetColor(window, "DangerBg", "#C42B1C");
                SetColor(window, "DangerHover", "#D13829");
                SetColor(window, "DangerDown", "#A52216");
                SetColor(window, "DangerFg", "#FFFFFF");

                SetColor(window, "SegmentTrackBg", "#E9E9E9");
                SetColor(window, "SegmentActiveBg", "#FFFFFF");
                SetColor(window, "SegmentActiveBorder", "#BFBFBF");

                SetColor(window, "DisabledBg", "#F0F0F0");
                SetColor(window, "DisabledBorder", "#DCDCDC");
                SetColor(window, "DisabledFg", "#999999");

                SetColor(window, "ProgressTrackBg", "#DCDCDC");
                SetColor(window, "CaptionHoverBg", "#10000000");
                SetColor(window, "CloseHoverBg", "#C42B1C");
                SetColor(window, "CloseHoverFg", "#FFFFFF");

                SetColor(window, "OkMain", "#0F7B0F");
                SetColor(window, "SkyMain", "#0067C0");
                SetColor(window, "SkyAlpha8", "#EBF4FC");
                SetColor(window, "SkyAlpha16", "#B9D8F5");

                SetColor(window, "EmeraldBg", "#DFF6DD");
                SetColor(window, "EmeraldFg", "#0F7B0F");
                SetColor(window, "EmeraldBorder", "#B5E0B2");

                SetColor(window, "RoseBg", "#FDE7E9");
                SetColor(window, "RoseHoverBg", "#F9CFD3");
                SetColor(window, "RoseFg", "#B91C1C");
                SetColor(window, "RoseBorder", "#F1B0B7");

                SetColor(window, "CheckBg", "#FFFFFF");
                SetColor(window, "CheckBorder", "#8A8A8A");

                SetColor(window, "IconTileBg", "#181818");
                SetColor(window, "IconTileBorder", "#666666");
                SetColor(window, "IconTileFg", "#FAFAFA");
            }

            var moonIcon = window.FindName("ThemeIconMoon") as UIElement;
            var sunIcon = window.FindName("ThemeIconSun") as UIElement;
            if (moonIcon != null) moonIcon.Visibility = isDark ? Visibility.Visible : Visibility.Collapsed;
            if (sunIcon != null) sunIcon.Visibility = isDark ? Visibility.Collapsed : Visibility.Visible;

            try
            {
                window.Background = window.Resources["BgPrimary"] as Brush ?? window.Background;
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    int darkAttr = isDark ? 1 : 0;
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkAttr, sizeof(int));
                }
            }
            catch { }
        }

        public static void AttachOutsideClickFocusClear(Window window, UIElement focusSink)
        {
            if (window == null || focusSink == null) return;

            window.PreviewMouseDown += (s, e) =>
            {
                DependencyObject src = e.OriginalSource as DependencyObject;
                if (!IsInsideTextInput(src))
                {
                    ClearAllTextBoxSelections(window);
                    Keyboard.ClearFocus();
                    focusSink.Focus();
                }
            };
        }

        private static bool IsInsideTextInput(DependencyObject obj)
        {
            while (obj != null)
            {
                if (obj is TextBox) return true;
                DependencyObject parent = (obj is Visual)
                    ? VisualTreeHelper.GetParent(obj)
                    : LogicalTreeHelper.GetParent(obj);
                if (parent == null && obj is FrameworkContentElement)
                {
                    parent = ((FrameworkContentElement)obj).Parent;
                }
                obj = parent;
            }
            return false;
        }

        private static void ClearAllTextBoxSelections(DependencyObject root)
        {
            if (root == null) return;
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                var tb = child as TextBox;
                if (tb != null && tb.SelectionLength > 0)
                {
                    tb.SelectionLength = 0;
                }
                ClearAllTextBoxSelections(child);
            }
        }

        public static void AnimateDouble(IAnimatable target, DependencyProperty prop, double toValue, int durationMs = 200)
        {
            if (target == null) return;
            var anim = new DoubleAnimation(toValue, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SmoothEaseOut,
                FillBehavior = FillBehavior.HoldEnd
            };
            target.BeginAnimation(prop, anim, HandoffBehavior.SnapshotAndReplace);
        }

        public static void SnapDouble(IAnimatable target, DependencyProperty prop, double value)
        {
            if (target == null) return;
            target.BeginAnimation(prop, null);
            var dpTarget = target as DependencyObject;
            if (dpTarget != null) dpTarget.SetValue(prop, value);
        }

        public static void FadeWindowIn(Window window, bool immediate)
        {
            if (window == null) return;
            if (immediate)
            {
                window.Opacity = 1.0;
                return;
            }
            window.Opacity = 0.0;
            AnimateDouble(window, UIElement.OpacityProperty, 1.0, 180);
        }

        public static void ApplyBadgeStyle(Border pill, TextBlock textBlock, string text, string tone)
        {
            if (pill == null || textBlock == null) return;
            textBlock.Text = text;
            switch (tone)
            {
                case "sky":
                    pill.SetResourceReference(Border.BackgroundProperty, "SkyAlpha8");
                    pill.SetResourceReference(Border.BorderBrushProperty, "SkyAlpha16");
                    textBlock.SetResourceReference(TextBlock.ForegroundProperty, "SkyMain");
                    break;
                case "emerald":
                    pill.SetResourceReference(Border.BackgroundProperty, "EmeraldBg");
                    pill.SetResourceReference(Border.BorderBrushProperty, "EmeraldBorder");
                    textBlock.SetResourceReference(TextBlock.ForegroundProperty, "EmeraldFg");
                    break;
                case "rose":
                    pill.SetResourceReference(Border.BackgroundProperty, "RoseBg");
                    pill.SetResourceReference(Border.BorderBrushProperty, "RoseBorder");
                    textBlock.SetResourceReference(TextBlock.ForegroundProperty, "RoseFg");
                    break;
                case "primary":
                    pill.SetResourceReference(Border.BackgroundProperty, "BgSecondary");
                    pill.SetResourceReference(Border.BorderBrushProperty, "AccentBg");
                    textBlock.SetResourceReference(TextBlock.ForegroundProperty, "AccentBg");
                    break;
                default:
                    pill.SetResourceReference(Border.BackgroundProperty, "BgPrimary");
                    pill.SetResourceReference(Border.BorderBrushProperty, "BorderSecondary");
                    textBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
                    break;
            }
        }

        public static void RenderToPng(Window window, string renderPath)
        {
            if (window == null || string.IsNullOrEmpty(renderPath)) return;
            window.Opacity = 1.0;
            window.UpdateLayout();
            var rtb = new RenderTargetBitmap(
                (int)Math.Ceiling(window.ActualWidth * 2),
                (int)Math.Ceiling(window.ActualHeight * 2),
                192, 192, PixelFormats.Pbgra32);
            rtb.Render(window);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            string dir = Path.GetDirectoryName(renderPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using (var fs = File.Create(renderPath))
            {
                encoder.Save(fs);
            }
        }

        public static void VerifyGeistFontLoaded()
        {
            var typefaces = Fonts.GetTypefaces(new Uri("pack://application:,,,/Fonts/#Geist"));
            int count = 0;
            foreach (var tf in typefaces)
            {
                GlyphTypeface gt;
                if (tf.TryGetGlyphTypeface(out gt)) count++;
            }
            if (count < 3)
            {
                throw new InvalidOperationException("Expected 3 Geist weights, got " + count);
            }
        }

        public static string GetArgValue(string[] args, string flag)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        public static bool HasArgFlag(string[] args, string flag)
        {
            return args != null && args.Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
        }

        private static void SetColor(Window window, string key, string hex)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var existing = window.Resources[key] as SolidColorBrush;
            if (existing != null && !existing.IsFrozen)
            {
                existing.Color = color;
            }
            else
            {
                window.Resources[key] = new SolidColorBrush(color);
            }
        }
    }
}
