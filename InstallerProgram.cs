using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

namespace YTDownloader
{
    internal static class InstallerProgram
    {
        private const string AppVersion = "1.0.0";

        [STAThread]
        public static int Main(string[] args)
        {
            bool uninstallMode = ThemeHelper.HasArgFlag(args, "--uninstall");
            bool smokeTest = ThemeHelper.HasArgFlag(args, "--smoke-test");
            string renderPath = ThemeHelper.GetArgValue(args, "--render");
            bool isDark = ThemeHelper.LoadSavedIsDark(args);

            RefreshPath();

            var app = new Application();
            Window window = LoadSetupWindow();
            ThemeHelper.ConfigureWindowChrome(window, 52);
            ThemeHelper.ApplyTheme(window, isDark);

            var rootShell = (Border)window.FindName("RootShell");
            var btnTheme = (Button)window.FindName("BtnTheme");
            var btnMinimize = (Button)window.FindName("BtnMinimize");
            var btnClose = (Button)window.FindName("BtnClose");
            var txtBarTitle = (TextBlock)window.FindName("TxtBarTitle");
            var txtHeader = (TextBlock)window.FindName("TxtHeader");
            var txtSubheader = (TextBlock)window.FindName("TxtSubheader");
            var installPanel = (StackPanel)window.FindName("InstallPanel");
            var uninstallPanel = (StackPanel)window.FindName("UninstallPanel");
            var txtInstallDir = (TextBox)window.FindName("TxtInstallDir");
            var btnBrowseDir = (Button)window.FindName("BtnBrowseDir");
            var chkDesktop = (CheckBox)window.FindName("ChkDesktop");
            var chkStartMenu = (CheckBox)window.FindName("ChkStartMenu");
            var chkDeps = (CheckBox)window.FindName("ChkDeps");
            var txtDepInfo = (TextBlock)window.FindName("TxtDepInfo");
            var chkRemoveTools = (CheckBox)window.FindName("ChkRemoveTools");
            var progressHost = (Grid)window.FindName("ProgressHost");
            var progressFill = (Border)window.FindName("ProgressFill");
            var txtStatus = (TextBlock)window.FindName("TxtStatus");
            var txtPercent = (TextBlock)window.FindName("TxtPercent");
            var statusPill = (Border)window.FindName("StatusPill");
            var statusPillText = (TextBlock)window.FindName("StatusPillText");
            var btnAction = (Button)window.FindName("BtnAction");
            var btnActionText = (TextBlock)window.FindName("BtnActionText");
            var doneActions = (Grid)window.FindName("DoneActions");
            var btnLaunch = (Button)window.FindName("BtnLaunch");
            var btnDoneClose = (Button)window.FindName("BtnDoneClose");

            var dangerBtnStyle = (Style)window.FindResource("DangerBtnStyle");

            ThemeHelper.AttachOutsideClickFocusClear(window, rootShell);

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "YtSlash");
            string existingDir = ShortcutHelper.GetInstalledLocation();
            txtInstallDir.Text = !string.IsNullOrWhiteSpace(existingDir) ? existingDir : defaultDir;

            double progressPct = 0.0;
            Action<double, string> setProgress = (pct, fillResourceKey) =>
            {
                progressPct = Math.Max(0, Math.Min(100, pct));
                progressFill.SetResourceReference(Border.BackgroundProperty, fillResourceKey ?? "TextPrimary");
                double hostW = progressHost.ActualWidth;
                if (hostW > 0)
                {
                    double targetW = progressPct <= 0 ? 0 : Math.Max(5, hostW * progressPct / 100.0);
                    ThemeHelper.AnimateDouble(progressFill, FrameworkElement.WidthProperty, targetW, 180);
                }
                if (progressPct > 0 && progressPct <= 100)
                {
                    txtPercent.Text = Math.Round(progressPct).ToString("0") + "%";
                    txtPercent.Visibility = Visibility.Visible;
                }
                else
                {
                    txtPercent.Visibility = Visibility.Collapsed;
                }
            };

            Action<string, string, string, string> setStatus = (msg, textResourceKey, badgeText, badgeTone) =>
            {
                txtStatus.Text = msg;
                txtStatus.SetResourceReference(TextBlock.ForegroundProperty, textResourceKey ?? "TextSecondary");
                if (!string.IsNullOrEmpty(badgeText))
                {
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, badgeText, badgeTone);
                }
            };

            progressHost.SizeChanged += (s, e) => setProgress(progressPct, null);

            Action updateDepHint = () =>
            {
                bool hasYt = !string.IsNullOrEmpty(DependencyManager.FindTool("yt-dlp"));
                bool hasFf = !string.IsNullOrEmpty(DependencyManager.FindTool("ffmpeg"));
                bool hasDeno = !string.IsNullOrEmpty(DependencyManager.FindTool("deno"));

                if (hasYt && hasFf && hasDeno)
                {
                    txtDepInfo.Text = "Already detected on this PC. Nothing extra needs to be downloaded.";
                    txtDepInfo.SetResourceReference(TextBlock.ForegroundProperty, "EmeraldFg");
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, "Tools ready", "emerald");
                }
                else
                {
                    var missing = new System.Collections.Generic.List<string>();
                    if (!hasYt) missing.Add("yt-dlp");
                    if (!hasFf) missing.Add("ffmpeg");
                    if (!hasDeno) missing.Add("deno");
                    txtDepInfo.Text = "Missing on this PC: " + string.Join(", ", missing) + " (auto-downloaded to AppData).";
                    txtDepInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
                    ThemeHelper.ApplyBadgeStyle(statusPill, statusPillText, "Ready", "neutral");
                }
            };

            if (uninstallMode)
            {
                window.Title = "Uninstall YtSlash";
                txtBarTitle.Text = "Uninstall YtSlash";
                txtHeader.Text = "Uninstall YtSlash";
                txtSubheader.Text = "Remove the application from your PC.";
                installPanel.Visibility = Visibility.Collapsed;
                uninstallPanel.Visibility = Visibility.Visible;
                btnAction.Style = dangerBtnStyle;
                btnActionText.Text = "Uninstall";
                setStatus("Click Uninstall to remove YtSlash.", "TextSecondary", "Remove", "rose");
            }
            else
            {
                updateDepHint();
            }

            btnTheme.Click += (s, e) =>
            {
                isDark = !isDark;
                ThemeHelper.ApplyTheme(window, isDark);
                ThemeHelper.SaveThemePref(isDark);
            };
            btnMinimize.Click += (s, e) => window.WindowState = WindowState.Minimized;
            btnClose.Click += (s, e) => window.Close();
            btnDoneClose.Click += (s, e) => window.Close();

            btnBrowseDir.Click += (s, e) =>
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                string picked = FolderPicker.PickFolder(hwnd, txtInstallDir.Text.Trim(), "Choose install folder");
                if (!string.IsNullOrEmpty(picked))
                {
                    if (!picked.EndsWith("YtSlash", StringComparison.OrdinalIgnoreCase))
                    {
                        picked = Path.Combine(picked, "YtSlash");
                    }
                    txtInstallDir.Text = picked;
                }
            };

            string installedExePath = null;
            bool busy = false;
            CancellationTokenSource cts = null;

            btnLaunch.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(installedExePath) && File.Exists(installedExePath))
                {
                    Process.Start(new ProcessStartInfo(installedExePath) { UseShellExecute = true });
                }
                window.Close();
            };

            btnAction.Click += async (s, e) =>
            {
                if (busy)
                {
                    if (cts != null) cts.Cancel();
                    return;
                }

                if (uninstallMode)
                {
                    busy = true;
                    btnAction.IsEnabled = false;
                    chkRemoveTools.IsEnabled = false;
                    setStatus("Removing shortcuts and files...", "TextSecondary", "Removing", "rose");
                    setProgress(40, "RoseFg");

                    bool removeTools = chkRemoveTools.IsChecked == true;
                    string installDir = ShortcutHelper.GetInstalledLocation() ?? AppDomain.CurrentDomain.BaseDirectory;

                    await Task.Run(() =>
                    {
                        TryDeleteFile(ShortcutHelper.DesktopShortcutPath);
                        TryDeleteFile(ShortcutHelper.StartMenuShortcutPath);
                        ShortcutHelper.UnregisterUninstall();

                        if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
                        {
                            TryDeleteFile(Path.Combine(installDir, "YtSlash.exe"));
                        }

                        if (removeTools && Directory.Exists(DependencyManager.ManagedBinDir))
                        {
                            try { Directory.Delete(DependencyManager.ManagedBinDir, true); } catch { }
                        }
                    });

                    setProgress(100, "EmeraldFg");
                    setStatus("YtSlash has been uninstalled.", "EmeraldFg", "Done", "emerald");
                    btnAction.Visibility = Visibility.Collapsed;
                    doneActions.Visibility = Visibility.Visible;
                    btnLaunch.Visibility = Visibility.Collapsed;
                    Grid.SetColumn(btnDoneClose, 0);
                    Grid.SetColumnSpan(btnDoneClose, 3);

                    try
                    {
                        string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                        if (!string.IsNullOrEmpty(installDir) &&
                            selfExe.StartsWith(installDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                        {
                            string cmd = string.Format("/c ping -n 2 127.0.0.1 >nul & del /f /q \"{0}\" & rmdir \"{1}\"", selfExe, installDir.TrimEnd('\\'));
                            Process.Start(new ProcessStartInfo("cmd.exe", cmd)
                            {
                                WindowStyle = ProcessWindowStyle.Hidden,
                                CreateNoWindow = true,
                                UseShellExecute = false
                            });
                        }
                    }
                    catch { }

                    busy = false;
                    return;
                }

                // Install flow
                string targetDir = txtInstallDir.Text.Trim();
                if (string.IsNullOrWhiteSpace(targetDir))
                {
                    setStatus("Please choose an install folder.", "RoseFg", "Error", "rose");
                    return;
                }

                busy = true;
                cts = new CancellationTokenSource();
                txtInstallDir.IsEnabled = false;
                btnBrowseDir.IsEnabled = false;
                chkDesktop.IsEnabled = false;
                chkStartMenu.IsEnabled = false;
                chkDeps.IsEnabled = false;
                btnActionText.Text = "Cancel";

                try
                {
                    setStatus("Installing YtSlash.exe...", "TextSecondary", "Installing", "sky");
                    setProgress(10, "TextPrimary");

                    string exeDest = Path.Combine(targetDir, "YtSlash.exe");
                    string uninstDest = Path.Combine(targetDir, "Uninstall.exe");

                    await Task.Run(() =>
                    {
                        Directory.CreateDirectory(targetDir);
                        ExtractEmbeddedApp(exeDest);
                        string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                        File.Copy(selfExe, uninstDest, true);
                        ShortcutHelper.CleanupLegacyInstall();
                    }, cts.Token);

                    installedExePath = exeDest;

                    if (chkDeps.IsChecked == true)
                    {
                        await DependencyManager.EnsureToolsAsync(true, upd =>
                        {
                            window.Dispatcher.BeginInvoke(new Action(() =>
                            {
                                setStatus(upd.Message, "TextSecondary", "Installing", "sky");
                                if (upd.Percent.HasValue)
                                {
                                    setProgress(15.0 + upd.Percent.Value * 0.75, "SkyMain");
                                }
                            }));
                        }, cts.Token);
                    }

                    setStatus("Creating shortcuts...", "TextSecondary", "Finishing", "sky");
                    setProgress(95, "TextPrimary");

                    bool mkDesktop = chkDesktop.IsChecked == true;
                    bool mkStart = chkStartMenu.IsChecked == true;
                    await Task.Run(() =>
                    {
                        if (mkStart)
                        {
                            ShortcutHelper.CreateShortcut(
                                ShortcutHelper.StartMenuShortcutPath,
                                exeDest,
                                targetDir,
                                "YtSlash");
                        }
                        if (mkDesktop)
                        {
                            ShortcutHelper.CreateShortcut(
                                ShortcutHelper.DesktopShortcutPath,
                                exeDest,
                                targetDir,
                                "YtSlash");
                        }
                        ShortcutHelper.RegisterUninstall(targetDir, exeDest, uninstDest, AppVersion);
                    }, cts.Token);

                    setProgress(100, "EmeraldFg");
                    setStatus("Installation complete.", "EmeraldFg", "Done", "emerald");
                    btnAction.Visibility = Visibility.Collapsed;
                    doneActions.Visibility = Visibility.Visible;
                }
                catch (OperationCanceledException)
                {
                    setProgress(0, "TextPrimary");
                    setStatus("Installation cancelled.", "TextSecondary", "Cancelled", "neutral");
                    ResetInstallControls(txtInstallDir, btnBrowseDir, chkDesktop, chkStartMenu, chkDeps, btnActionText);
                }
                catch (Exception ex)
                {
                    setProgress(0, "RoseFg");
                    setStatus("Install failed: " + ex.Message, "RoseFg", "Failed", "rose");
                    ResetInstallControls(txtInstallDir, btnBrowseDir, chkDesktop, chkStartMenu, chkDeps, btnActionText);
                }
                finally
                {
                    if (cts != null) cts.Dispose();
                    cts = null;
                    busy = false;
                }
            };

            window.Loaded += (s, e) =>
            {
                ThemeHelper.ApplyTheme(window, isDark);
                rootShell.Focus();
                ThemeHelper.FadeWindowIn(window, smokeTest || !string.IsNullOrEmpty(renderPath));
                ThemeHelper.RenderToPng(window, renderPath);

                if (smokeTest)
                {
                    ThemeHelper.VerifyGeistFontLoaded();
                    window.Close();
                }
            };

            window.Closing += (s, e) =>
            {
                if (cts != null) cts.Cancel();
            };

            app.Run(window);
            return 0;
        }

        private static void ResetInstallControls(
            TextBox txtDir, Button btnBrowse, CheckBox c1, CheckBox c2, CheckBox c3, TextBlock btnActionText)
        {
            txtDir.IsEnabled = true;
            btnBrowse.IsEnabled = true;
            c1.IsEnabled = true;
            c2.IsEnabled = true;
            c3.IsEnabled = true;
            btnActionText.Text = "Install";
        }

        private static void ExtractEmbeddedApp(string destinationExe)
        {
            var asm = Assembly.GetExecutingAssembly();
            string resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("YtSlash.exe", StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrEmpty(resName))
            {
                throw new InvalidOperationException("Embedded YtSlash.exe payload was not found.");
            }
            string temp = destinationExe + ".tmp";
            using (Stream input = asm.GetManifestResourceStream(resName))
            using (FileStream output = File.Create(temp))
            {
                input.CopyTo(output);
            }
            if (File.Exists(destinationExe)) File.Delete(destinationExe);
            File.Move(temp, destinationExe);
        }

        private static Window LoadSetupWindow()
        {
            var asm = Assembly.GetExecutingAssembly();
            string resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("SetupUI.xaml", StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrEmpty(resName))
            {
                throw new InvalidOperationException("Embedded SetupUI.xaml resource was not found.");
            }
            using (Stream stream = asm.GetManifestResourceStream(resName))
            {
                return (Window)XamlReader.Load(stream);
            }
        }

        private static void RefreshPath()
        {
            try
            {
                string current = Environment.GetEnvironmentVariable("Path") ?? string.Empty;
                string machine = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.Machine) ?? string.Empty;
                string user = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User) ?? string.Empty;
                string combined = string.Join(";", new[] { current, machine, user }.Where(s => !string.IsNullOrWhiteSpace(s)));
                Environment.SetEnvironmentVariable("Path", combined);
            }
            catch { }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
            }
            catch { }
        }
    }
}
