using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace YTDownloader
{
    internal static class Program
    {
        private static readonly string AppDataDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        private static readonly string SettingsFile = Path.Combine(AppDataDir, "ytslash-folder.txt");
        private static readonly string LegacySettingsFile = Path.Combine(AppDataDir, "ytdl-gui-folder.txt");
        private static readonly string DismissedClipFile = Path.Combine(AppDataDir, "ytslash-dismissed-clip.txt");

        [STAThread]
        public static int Main(string[] args)
        {
            bool smokeTest = ThemeHelper.HasArgFlag(args, "--smoke-test");
            string renderPath = ThemeHelper.GetArgValue(args, "--render");
            string previewFolder = ThemeHelper.GetArgValue(args, "--preview-folder");
            bool isDark = ThemeHelper.LoadSavedIsDark(args);

            YtDlpService.RefreshEnvironmentPath();

            var app = new Application();
            Window window = LoadWindow();
            ThemeHelper.ConfigureWindowChrome(window, 41);
            ThemeHelper.ApplyTheme(window, isDark);

            // Locate named controls
            var rootShell = (Border)window.FindName("RootShell");
            var btnTheme = (Button)window.FindName("BtnTheme");
            var btnMinimize = (Button)window.FindName("BtnMinimize");
            var btnClose = (Button)window.FindName("BtnClose");
            var txtUrl = (TextBox)window.FindName("TxtUrl");
            var btnClearUrl = (Button)window.FindName("BtnClearUrl");
            var btnPaste = (Button)window.FindName("BtnPaste");
            var segmentGrid = (Grid)window.FindName("SegmentGrid");
            var segmentPillTransform = (TranslateTransform)window.FindName("SegmentPillTransform");
            var radBest = (RadioButton)window.FindName("RadBest");
            var radCompat = (RadioButton)window.FindName("RadCompat");
            var radAudio = (RadioButton)window.FindName("RadAudio");
            var chkPlaylist = (CheckBox)window.FindName("ChkPlaylist");
            var txtFolder = (TextBox)window.FindName("TxtFolder");
            var btnBrowse = (Button)window.FindName("BtnBrowse");
            var btnOpen = (Button)window.FindName("BtnOpen");
            var btnDownload = (Button)window.FindName("BtnDownload");
            var btnDownloadText = (TextBlock)window.FindName("BtnDownloadText");
            var progressHost = (Grid)window.FindName("ProgressHost");
            var progressFill = (Border)window.FindName("ProgressFill");
            var marqueePill = (Border)window.FindName("MarqueePill");
            var txtStatus = (TextBlock)window.FindName("TxtStatus");
            var txtPercent = (TextBlock)window.FindName("TxtPercent");
            var txtMetaLeft = window.FindName("TxtMetaLeft") as TextBlock;
            var statusPill = (Border)window.FindName("StatusPill");
            var statusPillText = (TextBlock)window.FindName("StatusPillText");
            var btnUpdate = (Button)window.FindName("BtnUpdate");
            var btnUpdateText = (TextBlock)window.FindName("BtnUpdateText");
            var txtEnvInfo = (TextBlock)window.FindName("TxtEnvInfo");
            var envStatusDot = window.FindName("EnvStatusDot") as System.Windows.Shapes.Ellipse;

            var primaryBtnStyle = (Style)window.FindResource("PrimaryBtnStyle");
            var cancelBtnStyle = (Style)window.FindResource("CancelBtnStyle");

            // Clicking anywhere outside TextBoxes removes focus & clears selection cleanly
            ThemeHelper.AttachOutsideClickFocusClear(window, rootShell);

            // Load saved destination folder (default to Downloads\YtSlash)
            string initialFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads",
                "YtSlash");
            if (!string.IsNullOrWhiteSpace(previewFolder))
            {
                initialFolder = previewFolder.Trim();
            }
            else
            {
                try
                {
                    string folderPref = File.Exists(SettingsFile) ? SettingsFile : LegacySettingsFile;
                    if (File.Exists(folderPref))
                    {
                        string saved = File.ReadAllText(folderPref).Trim();
                        if (!string.IsNullOrEmpty(saved)) initialFolder = saved;
                    }
                }
                catch { }
            }
            txtFolder.Text = initialFolder;

            Action<string> rememberDismissedUrl = dismissed =>
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(dismissed))
                    {
                        File.WriteAllText(DismissedClipFile, dismissed.Trim());
                    }
                }
                catch { }
            };

            // Segmented pill sliding animation
            Action<bool> updateSegmentPill = animate =>
            {
                double w = segmentGrid.ActualWidth;
                if (w <= 0) return;
                int idx = radAudio.IsChecked == true ? 2 : (radCompat.IsChecked == true ? 1 : 0);
                double targetX = idx * (w / 3.0);
                if (animate)
                {
                    ThemeHelper.AnimateDouble(segmentPillTransform, TranslateTransform.XProperty, targetX, 220);
                }
                else
                {
                    ThemeHelper.SnapDouble(segmentPillTransform, TranslateTransform.XProperty, targetX);
                }
            };

            segmentGrid.SizeChanged += (s, e) => updateSegmentPill(false);
            radBest.Checked += (s, e) => updateSegmentPill(true);
            radCompat.Checked += (s, e) => updateSegmentPill(true);
            radAudio.Checked += (s, e) => updateSegmentPill(true);

            // Progress & smooth marquee timer
            double marqueePhase = 0.0;
            bool isMarquee = false;
            double progressValue = 0.0;

            Action<bool> updateProgressVisual = animate =>
            {
                double hostW = progressHost.ActualWidth;
                if (hostW <= 0) return;

                if (isMarquee)
                {
                    ThemeHelper.SnapDouble(progressFill, FrameworkElement.WidthProperty, 0);
                    marqueePill.Visibility = Visibility.Visible;
                    double pillW = marqueePill.Width;
                    double x = -pillW + (hostW + pillW) * marqueePhase;
                    marqueePill.Margin = new Thickness(x, 0, 0, 0);
                }
                else
                {
                    marqueePill.Visibility = Visibility.Collapsed;
                    double targetW = progressValue <= 0
                        ? 0
                        : Math.Max(5, hostW * Math.Min(100.0, progressValue) / 100.0);

                    if (animate)
                    {
                        ThemeHelper.AnimateDouble(progressFill, FrameworkElement.WidthProperty, targetW, 180);
                    }
                    else
                    {
                        ThemeHelper.SnapDouble(progressFill, FrameworkElement.WidthProperty, targetW);
                    }
                }
            };

            var marqueeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            marqueeTimer.Tick += (s, e) =>
            {
                marqueePhase += 0.015;
                if (marqueePhase > 1.0) marqueePhase = 0.0;
                updateProgressVisual(false);
            };

            progressHost.SizeChanged += (s, e) => updateProgressVisual(false);

            Action<bool> setMarquee = active =>
            {
                isMarquee = active;
                if (active)
                {
                    marqueePhase = 0.0;
                    if (!marqueeTimer.IsEnabled) marqueeTimer.Start();
                }
                else
                {
                    if (marqueeTimer.IsEnabled) marqueeTimer.Stop();
                }
                updateProgressVisual(false);
            };

            Action<double, string> setProgress = (pct, barResourceKey) =>
            {
                progressValue = Math.Max(0, Math.Min(100, pct));
                progressFill.SetResourceReference(Border.BackgroundProperty, barResourceKey ?? "AccentBg");
                if (isMarquee)
                {
                    txtPercent.Text = "...";
                    txtPercent.Visibility = Visibility.Visible;
                }
                else
                {
                    txtPercent.Text = Math.Round(progressValue).ToString("0") + "%";
                    txtPercent.Visibility = Visibility.Visible;
                }
                updateProgressVisual(true);
            };

            Action<string> setMeta = msg =>
            {
                if (txtMetaLeft != null) txtMetaLeft.Text = msg;
            };

            Action<string, string, string, string> setStatus = (msg, textResourceKey, badgeText, badgeTone) =>
            {
                txtStatus.Text = msg;
                txtStatus.SetResourceReference(TextBlock.ForegroundProperty, textResourceKey ?? "TextPrimary");
                if (!string.IsNullOrEmpty(badgeText))
                {
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, badgeText, badgeTone);
                }
            };

            Action refreshEnvBadge = () =>
            {
                bool hasYt = !string.IsNullOrEmpty(YtDlpService.FindExecutable("yt-dlp"));
                bool hasFf = !string.IsNullOrEmpty(YtDlpService.FindExecutable("ffmpeg"));
                if (hasYt && hasFf)
                {
                    txtEnvInfo.Text = "yt-dlp · ffmpeg ready";
                    btnUpdateText.Text = "Update yt-dlp";
                    if (envStatusDot != null) envStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "OkMain");
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, "Ready", "neutral");
                }
                else if (!hasYt && !hasFf)
                {
                    txtEnvInfo.Text = "tools not installed";
                    btnUpdateText.Text = "Install tools";
                    if (envStatusDot != null) envStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "SkyMain");
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, "Setup needed", "sky");
                }
                else if (!hasYt)
                {
                    txtEnvInfo.Text = "yt-dlp missing";
                    btnUpdateText.Text = "Install tools";
                    if (envStatusDot != null) envStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "SkyMain");
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, "Setup needed", "sky");
                }
                else
                {
                    txtEnvInfo.Text = "ffmpeg missing";
                    btnUpdateText.Text = "Install tools";
                    if (envStatusDot != null) envStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "SkyMain");
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, "Setup needed", "sky");
                }
            };

            Control[] lockables = { txtUrl, btnClearUrl, btnPaste, radBest, radCompat, radAudio, chkPlaylist, txtFolder, btnBrowse };
            YtDlpService.ActiveJob activeJob = null;
            CancellationTokenSource setupCts = null;

            Action<bool> setDownloadingState = downloading =>
            {
                foreach (var c in lockables) c.IsEnabled = !downloading;
                btnUpdate.IsEnabled = !downloading;

                if (downloading)
                {
                    btnDownload.Style = cancelBtnStyle;
                    btnDownloadText.Text = "Cancel";
                }
                else
                {
                    btnDownload.Style = primaryBtnStyle;
                    btnDownloadText.Text = "Download";
                }
            };

            Func<Task<bool>> ensureDependenciesAsync = async () =>
            {
                YtDlpService.RefreshEnvironmentPath();
                if (DependencyManager.HasRequiredTools()) return true;

                setupCts = new CancellationTokenSource();
                setDownloadingState(true);
                setMarquee(false);
                setProgress(0, "SkyMain");
                setMeta("Installing tools...");
                setStatus("Preparing to download required tools...", "TextPrimary", "Installing", "sky");

                try
                {
                    await DependencyManager.EnsureToolsAsync(true, upd =>
                    {
                        window.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (!string.IsNullOrEmpty(upd.Message))
                            {
                                setStatus(upd.Message, "TextPrimary", "Installing", "sky");
                            }
                            if (upd.Percent.HasValue) setProgress(upd.Percent.Value, "SkyMain");
                        }));
                    }, setupCts.Token);

                    YtDlpService.RefreshEnvironmentPath();
                    refreshEnvBadge();
                    return DependencyManager.HasRequiredTools();
                }
                catch (OperationCanceledException)
                {
                    setProgress(0, "TextPrimary");
                    setStatus("Tool setup cancelled.", "TextSecondary", "Cancelled", "neutral");
                    return false;
                }
                catch (Exception ex)
                {
                    setProgress(0, "RoseFg");
                    setStatus("Tool setup failed: " + ex.Message, "RoseFg", "Failed", "rose");
                    return false;
                }
                finally
                {
                    setupCts.Dispose();
                    setupCts = null;
                    setDownloadingState(false);
                }
            };

            // Theme toggle & window caption buttons
            btnTheme.Click += (s, e) =>
            {
                isDark = !isDark;
                ThemeHelper.ApplyTheme(window, isDark);
                ThemeHelper.SaveThemePref(isDark);
            };
            btnMinimize.Click += (s, e) => window.WindowState = WindowState.Minimized;
            btnClose.Click += (s, e) => window.Close();

            // URL clear button visibility with subtle opacity
            txtUrl.TextChanged += (s, e) =>
            {
                btnClearUrl.Visibility = string.IsNullOrEmpty(txtUrl.Text) ? Visibility.Collapsed : Visibility.Visible;
            };
            btnClearUrl.Click += (s, e) =>
            {
                rememberDismissedUrl(txtUrl.Text);
                txtUrl.Clear();
                txtUrl.Focus();
            };

            // Paste button
            btnPaste.Click += (s, e) =>
            {
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        txtUrl.Text = Clipboard.GetText().Trim();
                        txtUrl.CaretIndex = txtUrl.Text.Length;
                    }
                }
                catch { }
            };

            // Drag & drop URL support
            window.PreviewDragOver += (s, e) =>
            {
                if (activeJob == null && e.Data.GetDataPresent(DataFormats.UnicodeText))
                {
                    e.Effects = DragDropEffects.Copy;
                    e.Handled = true;
                }
            };
            window.Drop += (s, e) =>
            {
                if (activeJob == null && e.Data.GetDataPresent(DataFormats.UnicodeText))
                {
                    string dropped = (e.Data.GetData(DataFormats.UnicodeText) as string ?? string.Empty).Trim();
                    if (Regex.IsMatch(dropped, @"^https?://", RegexOptions.IgnoreCase))
                    {
                        txtUrl.Text = dropped;
                    }
                }
            };

            // Browse folder
            btnBrowse.Click += (s, e) =>
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                string picked = FolderPicker.PickFolder(hwnd, txtFolder.Text.Trim(), "Choose a folder to save downloads");
                if (!string.IsNullOrEmpty(picked))
                {
                    txtFolder.Text = picked;
                    try { File.WriteAllText(SettingsFile, picked); } catch { }
                }
            };

            // Open folder
            btnOpen.Click += (s, e) =>
            {
                string dir = txtFolder.Text.Trim();
                if (string.IsNullOrEmpty(dir)) return;
                try
                {
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    Process.Start(new ProcessStartInfo("explorer.exe", YtDlpService.QuoteArg(dir)) { UseShellExecute = true });
                }
                catch
                {
                    setStatus("Could not open that folder.", "RoseFg", "Error", "rose");
                }
            };

            // Start / Cancel download
            Action startOrCancel = async () =>
            {
                if (setupCts != null)
                {
                    setStatus("Cancelling setup...", "TextSecondary", "Stopping", "neutral");
                    setupCts.Cancel();
                    return;
                }

                if (activeJob != null)
                {
                    setStatus("Cancelling...", "TextSecondary", "Stopping", "neutral");
                    activeJob.Cancel();
                    return;
                }

                string url = txtUrl.Text.Trim();
                if (!Regex.IsMatch(url, @"^https?://", RegexOptions.IgnoreCase))
                {
                    setStatus("Paste a link starting with http:// or https://", "RoseFg", "Invalid link", "rose");
                    txtUrl.Focus();
                    return;
                }

                YtDlpService.RefreshEnvironmentPath();
                if (!DependencyManager.HasRequiredTools())
                {
                    bool ready = await ensureDependenciesAsync();
                    if (!ready) return;
                }

                string ytdlp = YtDlpService.FindExecutable("yt-dlp");
                if (string.IsNullOrEmpty(ytdlp))
                {
                    setStatus("yt-dlp could not be located after setup.", "RoseFg", "Missing", "rose");
                    refreshEnvBadge();
                    return;
                }

                string dir = txtFolder.Text.Trim().TrimEnd('\\');
                if (string.IsNullOrEmpty(dir))
                {
                    setStatus("Choose a destination folder first.", "RoseFg", "No folder", "rose");
                    return;
                }
                if (Regex.IsMatch(dir, @"^[A-Za-z]:$")) dir += "\\";

                try
                {
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(SettingsFile, txtFolder.Text.Trim());
                }
                catch
                {
                    setStatus("Could not create the destination folder. Choose another one.", "RoseFg", "Folder error", "rose");
                    return;
                }

                DownloadFormat fmt = radAudio.IsChecked == true
                    ? DownloadFormat.AudioMp3
                    : (radCompat.IsChecked == true ? DownloadFormat.MostCompatible : DownloadFormat.BestQuality);

                bool playlist = chkPlaylist.IsChecked == true;

                activeJob = new YtDlpService.ActiveJob();
                setDownloadingState(true);
                setProgress(0, "AccentBg");
                setMarquee(true);
                setMeta("Fetching metadata...");
                setStatus("Getting video info...", "TextPrimary", "Fetching", "sky");

                DownloadOutcome outcome = await activeJob.RunAsync(ytdlp, url, dir, fmt, playlist, upd =>
                {
                    window.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (upd.Percent.HasValue)
                        {
                            setMarquee(false);
                            setProgress(upd.Percent.Value, "AccentBg");
                            setMeta("Downloading media...");
                        }
                        else if (upd.IsIndeterminate)
                        {
                            txtPercent.Text = "...";
                            txtPercent.Visibility = Visibility.Visible;
                            setMarquee(true);
                        }

                        if (!string.IsNullOrEmpty(upd.StatusText))
                        {
                            setStatus(upd.StatusText, "TextPrimary", "Active", "primary");
                        }
                    }));
                });

                activeJob = null;
                setMarquee(false);
                setDownloadingState(false);

                if (outcome.Cancelled)
                {
                    setProgress(0, "AccentBg");
                    setMeta("Cancelled");
                    setStatus(outcome.Message, "TextSecondary", "Cancelled", "neutral");
                }
                else if (outcome.Success)
                {
                    setProgress(100, "OkMain");
                    setMeta("Completed");
                    setStatus(outcome.Message, "EmeraldFg", "Done", "emerald");
                    rememberDismissedUrl(url);
                    txtUrl.Clear();
                    rootShell.Focus();
                }
                else
                {
                    setProgress(0, "RoseFg");
                    setMeta("Download failed");
                    setStatus(outcome.Message, "RoseFg", "Error", "rose");
                }
            };

            btnDownload.Click += (s, e) => startOrCancel();

            txtUrl.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter && activeJob == null)
                {
                    e.Handled = true;
                    startOrCancel();
                }
            };

            // Quick Ctrl+V anywhere in window fills link even when input isn't focused
            window.PreviewKeyDown += (s, e) =>
            {
                if (activeJob == null &&
                    (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control &&
                    e.Key == Key.V &&
                    !(Keyboard.FocusedElement is TextBox))
                {
                    try
                    {
                        if (Clipboard.ContainsText())
                        {
                            string clip = Clipboard.GetText().Trim();
                            if (Regex.IsMatch(clip, @"^https?://", RegexOptions.IgnoreCase))
                            {
                                txtUrl.Text = clip;
                                txtUrl.CaretIndex = txtUrl.Text.Length;
                                e.Handled = true;
                            }
                        }
                    }
                    catch { }
                }
            };

            // Inline yt-dlp updater (with direct CDN fallback on 403 rate limit)
            btnUpdate.Click += async (s, e) =>
            {
                if (activeJob != null || setupCts != null) return;
                YtDlpService.RefreshEnvironmentPath();
                if (!DependencyManager.HasRequiredTools())
                {
                    bool ok = await ensureDependenciesAsync();
                    if (ok)
                    {
                        setProgress(100, "EmeraldFg");
                        setStatus("yt-dlp and ffmpeg installed. Ready to download.", "EmeraldFg", "Done", "emerald");
                    }
                    return;
                }

                string ytdlp = YtDlpService.FindExecutable("yt-dlp");
                btnUpdate.IsEnabled = false;
                btnDownload.IsEnabled = false;
                setProgress(0, "SkyMain");
                setMarquee(true);
                setStatus("Checking for yt-dlp updates...", "TextSecondary", "Updating", "sky");

                var res = await YtDlpService.UpdateYtDlpAsync(ytdlp);

                setMarquee(false);
                btnUpdate.IsEnabled = true;
                btnDownload.IsEnabled = true;
                refreshEnvBadge();
                if (res.Item1)
                {
                    setStatus(res.Item2, "EmeraldFg", "Up to date", "emerald");
                }
                else
                {
                    setStatus(res.Item2, "RoseFg", "Error", "rose");
                }
            };

            int exitCode = 0;

            window.Loaded += (s, e) =>
            {
                ThemeHelper.ApplyTheme(window, isDark);
                refreshEnvBadge();
                updateSegmentPill(false);

                if (!smokeTest && string.IsNullOrEmpty(renderPath))
                {
                    try
                    {
                        if (string.IsNullOrEmpty(txtUrl.Text) && Clipboard.ContainsText())
                        {
                            string clip = Clipboard.GetText().Trim();
                            string lastDismissed = File.Exists(DismissedClipFile)
                                ? File.ReadAllText(DismissedClipFile).Trim()
                                : string.Empty;

                            // Auto-paste only if it's a fresh link not already seen/closed in a prior session
                            if (Regex.IsMatch(clip, @"^https?://\S+$", RegexOptions.IgnoreCase) &&
                                !string.Equals(clip, lastDismissed, StringComparison.Ordinal))
                            {
                                txtUrl.Text = clip;
                                txtUrl.CaretIndex = txtUrl.Text.Length;
                            }
                        }
                    }
                    catch { }
                }

                if (!DependencyManager.HasRequiredTools())
                {
                    setMeta("Required tools missing");
                    setStatus("First-run setup needed: click \"Install tools\" or Download.", "TextPrimary", "Setup needed", "sky");
                }
                else
                {
                    setMeta("Waiting for URL");
                    setStatus("Paste a link and press Download (or Enter).", "TextPrimary", "Ready", "neutral");
                }
                setProgress(0, "AccentBg");

                // Start calm with focus on RootShell (no harsh white input ring on launch)
                rootShell.Focus();

                ThemeHelper.FadeWindowIn(window, smokeTest || !string.IsNullOrEmpty(renderPath));
                ThemeHelper.RenderToPng(window, renderPath);

                if (smokeTest)
                {
                    try
                    {
                        ThemeHelper.VerifyGeistFontLoaded();
                    }
                    catch
                    {
                        exitCode = 1;
                    }
                    window.Close();
                }
            };

            window.Closing += (s, e) =>
            {
                rememberDismissedUrl(txtUrl.Text);
                txtUrl.Clear();
                if (setupCts != null) setupCts.Cancel();
                if (activeJob != null) activeJob.Cancel();
            };

            app.Run(window);
            return exitCode;
        }

        private static Window LoadWindow()
        {
            var asm = Assembly.GetExecutingAssembly();
            string resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("UI.xaml", StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrEmpty(resName))
            {
                throw new InvalidOperationException("Embedded UI.xaml resource was not found.");
            }
            using (Stream stream = asm.GetManifestResourceStream(resName))
            {
                return (Window)XamlReader.Load(stream);
            }
        }
    }
}
