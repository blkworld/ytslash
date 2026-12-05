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
                CornerRadius = new CornerRadius(12),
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
                SetColor(window, "BgPrimary", "#090909");
                SetColor(window, "BgSecondary", "#141414");
                SetColor(window, "BgTertiary", "#1E1E1E");
                SetColor(window, "BgQuaternary", "#272727");
                SetColor(window, "BgInversePrimary", "#FAFAFA");
                SetColor(window, "BgInverseHover", "#EBEBEB");
                SetColor(window, "BgInverseDown", "#D4D4D4");

                // Soft translucent hairlines (Agent Kit Light Alpha scale) prevent harsh WPF edges
                SetColor(window, "BorderPrimary", "#14FFFFFF");
                SetColor(window, "BorderSecondary", "#1AFFFFFF");
                SetColor(window, "BorderHover", "#28FFFFFF");
                SetColor(window, "BorderFocus", "#44FFFFFF");

                SetColor(window, "TextPrimary", "#FAFAFA");
                SetColor(window, "TextSecondary", "#939393");
                SetColor(window, "TextTertiary", "#6C6C6C");
                SetColor(window, "TextInversePrimary", "#090909");

                SetColor(window, "InputBg", "#0B0B0B");
                SetColor(window, "InputFocusBg", "#0F0F0F");
                SetColor(window, "SegmentTrackBg", "#0B0B0B");
                SetColor(window, "SegmentActiveBg", "#1E1E1E");

                SetColor(window, "DisabledBg", "#121212");
                SetColor(window, "DisabledBorder", "#10FFFFFF");
                SetColor(window, "DisabledFg", "#4A4A4A");

                SetColor(window, "SwitchTrackOff", "#252525");
                SetColor(window, "SwitchKnobOff", "#939393");
                SetColor(window, "ProgressTrackBg", "#18FFFFFF");

                SetColor(window, "SkyMain", "#38BDF8");
                SetColor(window, "SkyAlpha8", "#180099FF");
                SetColor(window, "SkyAlpha16", "#2E0099FF");

                SetColor(window, "EmeraldBg", "#1E10B981");
                SetColor(window, "EmeraldFg", "#A7F3D0");
                SetColor(window, "EmeraldBorder", "#3C34D399");

                SetColor(window, "RoseBg", "#24F43F5E");
                SetColor(window, "RoseHoverBg", "#34F43F5E");
                SetColor(window, "RoseFg", "#FECDD3");
                SetColor(window, "RoseBorder", "#44FB7185");

                SetColor(window, "CheckBg", "#0B0B0B");
            }
            else
            {
                SetColor(window, "BgPrimary", "#FFFFFF");
                SetColor(window, "BgSecondary", "#FAFAFA");
                SetColor(window, "BgTertiary", "#F5F5F5");
                SetColor(window, "BgQuaternary", "#EBEBEB");
                SetColor(window, "BgInversePrimary", "#090909");
                SetColor(window, "BgInverseHover", "#272727");
                SetColor(window, "BgInverseDown", "#141414");

                SetColor(window, "BorderPrimary", "#12090909");
                SetColor(window, "BorderSecondary", "#18090909");
                SetColor(window, "BorderHover", "#28090909");
                SetColor(window, "BorderFocus", "#48090909");

                SetColor(window, "TextPrimary", "#090909");
                SetColor(window, "TextSecondary", "#3B3B3B");
                SetColor(window, "TextTertiary", "#6C6C6C");
                SetColor(window, "TextInversePrimary", "#F5F5F5");

                SetColor(window, "InputBg", "#FFFFFF");
                SetColor(window, "InputFocusBg", "#FFFFFF");
                SetColor(window, "SegmentTrackBg", "#F5F5F5");
                SetColor(window, "SegmentActiveBg", "#FFFFFF");

                SetColor(window, "DisabledBg", "#F5F5F5");
                SetColor(window, "DisabledBorder", "#10090909");
                SetColor(window, "DisabledFg", "#939393");

                SetColor(window, "SwitchTrackOff", "#E4E4E4");
                SetColor(window, "SwitchKnobOff", "#FFFFFF");
                SetColor(window, "ProgressTrackBg", "#14090909");

                SetColor(window, "SkyMain", "#0284C7");
                SetColor(window, "SkyAlpha8", "#140099FF");
                SetColor(window, "SkyAlpha16", "#280099FF");

                SetColor(window, "EmeraldBg", "#18059669");
                SetColor(window, "EmeraldFg", "#065F46");
                SetColor(window, "EmeraldBorder", "#38059669");

                SetColor(window, "RoseBg", "#14E11D48");
                SetColor(window, "RoseHoverBg", "#22E11D48");
                SetColor(window, "RoseFg", "#9F1239");
                SetColor(window, "RoseBorder", "#38E11D48");

                SetColor(window, "CheckBg", "#FFFFFF");
            }

            var moonIcon = window.FindName("ThemeIconMoon") as UIElement;
            var sunIcon = window.FindName("ThemeIconSun") as UIElement;
            if (moonIcon != null) moonIcon.Visibility = isDark ? Visibility.Visible : Visibility.Collapsed;
            if (sunIcon != null) sunIcon.Visibility = isDark ? Visibility.Collapsed : Visibility.Visible;

            try
            {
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
            AnimateDouble(window, UIElement.OpacityProperty, 1.0, 220);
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
                    pill.SetResourceReference(Border.BackgroundProperty, "BgTertiary");
                    pill.SetResourceReference(Border.BorderBrushProperty, "BorderSecondary");
                    textBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
                    break;
                default:
                    pill.SetResourceReference(Border.BackgroundProperty, "BgTertiary");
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
