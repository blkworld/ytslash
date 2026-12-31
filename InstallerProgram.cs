using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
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
        private const string AppVersion = "1.1.0";

        [STAThread]
        public static int Main(string[] args)
        {
            string selfExePath = Process.GetCurrentProcess().MainModule.FileName;
            bool isUninstallerExe = string.Equals(Path.GetFileName(selfExePath), "Uninstall.exe", StringComparison.OrdinalIgnoreCase);
            bool uninstallMode = ThemeHelper.HasArgFlag(args, "--uninstall") || isUninstallerExe;
            bool autoInstall = ThemeHelper.HasArgFlag(args, "--auto-install");
            bool autoUninstall = ThemeHelper.HasArgFlag(args, "--auto-uninstall");
            bool smokeTest = ThemeHelper.HasArgFlag(args, "--smoke-test");
            string renderPath = ThemeHelper.GetArgValue(args, "--render");
            string argInstallDir = ThemeHelper.GetArgValue(args, "--install-dir");
            string argDesktop = ThemeHelper.GetArgValue(args, "--desktop");
            string argDeps = ThemeHelper.GetArgValue(args, "--deps");
            string argRemoveTools = ThemeHelper.GetArgValue(args, "--remove-tools");
            bool isDark = ThemeHelper.LoadSavedIsDark(args);

            RefreshPath();

            var app = new Application();
            Window window = LoadSetupWindow();
            ThemeHelper.ConfigureWindowChrome(window, 32);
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
            var txtInstallHint = window.FindName("TxtInstallHint") as TextBlock;
            var chkDesktop = (CheckBox)window.FindName("ChkDesktop");
            var chkDeps = (CheckBox)window.FindName("ChkDeps");
            var txtDepInfo = (TextBlock)window.FindName("TxtDepInfo");
            var chkRemoveTools = (CheckBox)window.FindName("ChkRemoveTools");
            var progressHost = (Grid)window.FindName("ProgressHost");
            var progressFill = (Border)window.FindName("ProgressFill");
            var txtStatus = (TextBlock)window.FindName("TxtStatus");
            var txtPercent = (TextBlock)window.FindName("TxtPercent");
            var statusPill = window.FindName("StatusPill") as Border;
            var statusPillText = window.FindName("StatusPillText") as TextBlock;
            var actionButtons = window.FindName("ActionButtons") as Panel;
            var btnAction = (Button)window.FindName("BtnAction");
            var btnActionText = (TextBlock)window.FindName("BtnActionText");
            var btnActionArrow = window.FindName("BtnActionArrow") as UIElement;
            var btnCancel = window.FindName("BtnCancel") as Button;
            var doneActions = (Panel)window.FindName("DoneActions");
            var btnLaunch = (Button)window.FindName("BtnLaunch");
            var btnDoneClose = (Button)window.FindName("BtnDoneClose");

            var dangerBtnStyle = (Style)window.FindResource("DangerBtnStyle");

            ThemeHelper.AttachOutsideClickFocusClear(window, rootShell);

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "YtSlash");
            string existingDir = ShortcutHelper.GetInstalledLocation();
            if (!string.IsNullOrWhiteSpace(argInstallDir))
            {
                txtInstallDir.Text = NormalizeInstallDir(argInstallDir);
            }
            else
            {
                txtInstallDir.Text = !string.IsNullOrWhiteSpace(existingDir) ? NormalizeInstallDir(existingDir) : defaultDir;
            }

            if (argDesktop == "0") chkDesktop.IsChecked = false;
            else if (argDesktop == "1") chkDesktop.IsChecked = true;
            if (argDeps == "0") chkDeps.IsChecked = false;
            else if (argDeps == "1") chkDeps.IsChecked = true;
            if (argRemoveTools == "1") chkRemoveTools.IsChecked = true;

            Action updateInstallHint = () =>
            {
                if (txtInstallHint == null) return;
                string dir = NormalizeInstallDir(txtInstallDir.Text);
                bool simulatedLocalAppData = !string.IsNullOrEmpty(renderPath) &&
                    !string.IsNullOrEmpty(dir) &&
                    dir.IndexOf(@"\AppData\Local\", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!simulatedLocalAppData && !string.IsNullOrEmpty(dir) && !CanWriteToDirectory(dir) && !IsRunningAsAdmin())
                {
                    txtInstallHint.Text = "Protected location · Administrator prompt will be shown when installing.";
                }
                else
                {
                    txtInstallHint.Text = @"Default: %LOCALAPPDATA%\Programs\YtSlash · Per-user (no admin prompt).";
                }
            };
            txtInstallDir.TextChanged += (s, e) => updateInstallHint();
            updateInstallHint();

            double progressPct = 0.0;
            Action<double, string> setProgress = (pct, fillResourceKey) =>
            {
                progressPct = Math.Max(0, Math.Min(100, pct));
                progressFill.SetResourceReference(Border.BackgroundProperty, fillResourceKey ?? "AccentBg");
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
                if (btnActionArrow != null) btnActionArrow.Visibility = Visibility.Collapsed;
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
                    txtInstallDir.Text = EnsureYtSlashFolder(picked);
                }
            };

            string installedExePath = null;
            bool busy = false;
            bool uninstallCompleted = false;
            string uninstalledDir = null;
            CancellationTokenSource cts = null;
            int exitCode = 0;

            if (btnCancel != null)
            {
                btnCancel.Click += (s, e) =>
                {
                    if (busy && cts != null)
                    {
                        cts.Cancel();
                    }
                    else
                    {
                        window.Close();
                    }
                };
            }

            btnLaunch.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(installedExePath) && File.Exists(installedExePath))
                {
                    Process.Start(new ProcessStartInfo(installedExePath) { UseShellExecute = true });
                }
                window.Close();
            };

            Action runAction = async () =>
            {
                if (busy)
                {
                    if (cts != null) cts.Cancel();
                    return;
                }

                if (uninstallMode)
                {
                    string installDir = ShortcutHelper.GetInstalledLocation() ?? Path.GetDirectoryName(selfExePath);
                    if (!CanWriteToDirectory(installDir) && !IsRunningAsAdmin())
                    {
                        string elevatedArgs = string.Format(
                            "--uninstall --auto-uninstall --remove-tools {0} --theme {1}",
                            chkRemoveTools.IsChecked == true ? "1" : "0",
                            isDark ? "dark" : "light");
                        if (RelaunchElevated(elevatedArgs))
                        {
                            window.Close();
                        }
                        else
                        {
                            setStatus("Administrator permission is required to uninstall from that folder.", "RoseFg", "Permission", "rose");
                        }
                        return;
                    }

                    busy = true;
                    btnAction.IsEnabled = false;
                    chkRemoveTools.IsEnabled = false;
                    setStatus("Removing shortcuts and files...", "TextSecondary", "Removing", "rose");
                    setProgress(40, "RoseFg");

                    bool removeTools = chkRemoveTools.IsChecked == true;

                    await Task.Run(() =>
                    {
                        TryDeleteFile(ShortcutHelper.DesktopShortcutPath);
                        TryDeleteFile(ShortcutHelper.StartMenuShortcutPath);
                        TryDeleteFile(ShortcutHelper.CommonStartMenuShortcutPath);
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

                    uninstallCompleted = true;
                    uninstalledDir = installDir;

                    setProgress(100, "OkMain");
                    setStatus("YtSlash has been uninstalled.", "EmeraldFg", "Done", "emerald");
                    if (actionButtons != null) actionButtons.Visibility = Visibility.Collapsed;
                    else btnAction.Visibility = Visibility.Collapsed;
                    doneActions.Visibility = Visibility.Visible;
                    btnLaunch.Visibility = Visibility.Collapsed;

                    busy = false;
                    return;
                }

                // Install flow
                string targetDir = NormalizeInstallDir(txtInstallDir.Text);
                if (string.IsNullOrWhiteSpace(targetDir))
                {
                    setStatus("Please choose an install folder.", "RoseFg", "Error", "rose");
                    return;
                }
                txtInstallDir.Text = targetDir;

                if (!CanWriteToDirectory(targetDir) && !IsRunningAsAdmin())
                {
                    string elevatedArgs = string.Format(
                        "--auto-install --install-dir \"{0}\" --desktop {1} --deps {2} --theme {3}",
                        targetDir.TrimEnd('\\'),
                        chkDesktop.IsChecked == true ? "1" : "0",
                        chkDeps.IsChecked == true ? "1" : "0",
                        isDark ? "dark" : "light");
                    if (RelaunchElevated(elevatedArgs))
                    {
                        window.Close();
                    }
                    else
                    {
                        setStatus("Administrator permission is required to install in that folder.", "RoseFg", "Permission", "rose");
                    }
                    return;
                }

                busy = true;
                cts = new CancellationTokenSource();
                txtInstallDir.IsEnabled = false;
                btnBrowseDir.IsEnabled = false;
                chkDesktop.IsEnabled = false;
                chkDeps.IsEnabled = false;
                btnActionText.Text = "Cancel";
                if (btnCancel != null) btnCancel.Visibility = Visibility.Collapsed;
                if (btnActionArrow != null) btnActionArrow.Visibility = Visibility.Collapsed;

                try
                {
                    setStatus("Installing YtSlash.exe...", "TextPrimary", "Installing", "sky");
                    setProgress(10, "AccentBg");

                    string exeDest = Path.Combine(targetDir, "YtSlash.exe");
                    string uninstDest = Path.Combine(targetDir, "Uninstall.exe");

                    await Task.Run(() =>
                    {
                        Directory.CreateDirectory(targetDir);
                        ExtractEmbeddedApp(exeDest);
                        if (!string.Equals(Path.GetFullPath(selfExePath), Path.GetFullPath(uninstDest), StringComparison.OrdinalIgnoreCase))
                        {
                            File.Copy(selfExePath, uninstDest, true);
                        }
                        ShortcutHelper.CleanupLegacyInstall();
                    }, cts.Token);

                    installedExePath = exeDest;

                    if (chkDeps.IsChecked == true)
                    {
                        await DependencyManager.EnsureToolsAsync(true, upd =>
                        {
                            window.Dispatcher.BeginInvoke(new Action(() =>
                            {
                                setStatus(upd.Message, "TextPrimary", "Installing", "sky");
                                if (upd.Percent.HasValue)
                                {
                                    setProgress(15.0 + upd.Percent.Value * 0.75, "AccentBg");
                                }
                            }));
                        }, cts.Token);
                    }

                    setStatus("Creating shortcuts...", "TextPrimary", "Finishing", "sky");
                    setProgress(95, "AccentBg");

                    bool mkDesktop = chkDesktop.IsChecked == true;
                    bool systemWide = IsRunningAsAdmin() && !IsInsideUserProfile(targetDir);

                    // Always add to Start Menu so it is immediately searchable
                    string startLnk = ShortcutHelper.GetStartMenuShortcutPath(systemWide);
                    try
                    {
                        ShortcutHelper.CreateShortcut(startLnk, exeDest, targetDir, "YtSlash");
                    }
                    catch
                    {
                        if (!string.Equals(startLnk, ShortcutHelper.StartMenuShortcutPath, StringComparison.OrdinalIgnoreCase))
                        {
                            ShortcutHelper.CreateShortcut(ShortcutHelper.StartMenuShortcutPath, exeDest, targetDir, "YtSlash");
                        }
                        else
                        {
                            throw;
                        }
                    }

                    if (mkDesktop)
                    {
                        ShortcutHelper.CreateShortcut(ShortcutHelper.DesktopShortcutPath, exeDest, targetDir, "YtSlash");
                    }

                    await Task.Run(() =>
                    {
                        ShortcutHelper.RegisterUninstall(targetDir, exeDest, uninstDest, AppVersion, systemWide);
                    }, cts.Token);

                    setProgress(100, "OkMain");
                    txtHeader.Text = "Installation complete";
                    txtSubheader.Text = "YtSlash is installed and ready to use.";
                    setStatus("Setup finished successfully.", "EmeraldFg", "Done", "emerald");
                    if (actionButtons != null) actionButtons.Visibility = Visibility.Collapsed;
                    else btnAction.Visibility = Visibility.Collapsed;
                    doneActions.Visibility = Visibility.Visible;
                }
                catch (OperationCanceledException)
                {
                    setProgress(0, "AccentBg");
                    setStatus("Installation cancelled.", "TextSecondary", "Cancelled", "neutral");
                    ResetInstallControls(txtInstallDir, btnBrowseDir, chkDesktop, chkDeps, btnActionText, btnActionArrow, btnCancel);
                }
                catch (Exception ex)
                {
                    setProgress(0, "RoseFg");
                    setStatus("Install failed: " + ex.Message, "RoseFg", "Failed", "rose");
                    ResetInstallControls(txtInstallDir, btnBrowseDir, chkDesktop, chkDeps, btnActionText, btnActionArrow, btnCancel);
                }
                finally
                {
                    if (cts != null) cts.Dispose();
                    cts = null;
                    busy = false;
                }
            };

            btnAction.Click += (s, e) => runAction();

            window.Loaded += (s, e) =>
            {
                ThemeHelper.ApplyTheme(window, isDark);
                rootShell.Focus();
                ThemeHelper.FadeWindowIn(window, smokeTest || !string.IsNullOrEmpty(renderPath));
                ThemeHelper.RenderToPng(window, renderPath);

                if (smokeTest)
                {
                    try
                    {
                        ThemeHelper.VerifyGeistFontLoaded();
                        RunEmbeddedAppSmokeTest();
                    }
                    catch
                    {
                        exitCode = 1;
                    }
                    window.Close();
                    return;
                }

                if ((autoInstall && !uninstallMode) || (autoUninstall && uninstallMode))
                {
                    window.Dispatcher.BeginInvoke(new Action(() => runAction()));
                }
            };

            window.Closing += (s, e) =>
            {
                if (cts != null) cts.Cancel();
            };

            app.Run(window);

            if (uninstallCompleted)
            {
                try
                {
                    if (!string.IsNullOrEmpty(uninstalledDir) &&
                        selfExePath.StartsWith(uninstalledDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    {
                        string dirTrim = uninstalledDir.TrimEnd('\\');
                        bool safeToRemoveDir = string.Equals(Path.GetFileName(dirTrim), "YtSlash", StringComparison.OrdinalIgnoreCase);
                        string cmd = safeToRemoveDir
                            ? string.Format("/c ping -n 2 127.0.0.1 >nul & del /f /q \"{0}\" & rmdir \"{1}\"", selfExePath, dirTrim)
                            : string.Format("/c ping -n 2 127.0.0.1 >nul & del /f /q \"{0}\"", selfExePath);
                        Process.Start(new ProcessStartInfo("cmd.exe", cmd)
                        {
                            WindowStyle = ProcessWindowStyle.Hidden,
                            CreateNoWindow = true,
                            UseShellExecute = false
                        });
                    }
                }
                catch { }
            }

            return exitCode;
        }

        private static void ResetInstallControls(
            TextBox txtDir, Button btnBrowse, CheckBox c1, CheckBox c2, TextBlock btnActionText, UIElement btnActionArrow, Button btnCancel)
        {
            txtDir.IsEnabled = true;
            btnBrowse.IsEnabled = true;
            c1.IsEnabled = true;
            c2.IsEnabled = true;
            btnActionText.Text = "Install";
            if (btnCancel != null) btnCancel.Visibility = Visibility.Visible;
            if (btnActionArrow != null) btnActionArrow.Visibility = Visibility.Visible;
        }

        private static string EnsureYtSlashFolder(string rawDir)
        {
            if (string.IsNullOrWhiteSpace(rawDir)) return string.Empty;
            string cleaned = rawDir.Trim().Trim('"');
            try
            {
                string trimmed = cleaned.TrimEnd('\\');
                if (trimmed.Length == 2 && trimmed[1] == ':') trimmed += "\\";
                string full = Path.GetFullPath(trimmed).TrimEnd('\\');
                if (string.Equals(Path.GetFileName(full), "YtSlash", StringComparison.OrdinalIgnoreCase))
                {
                    return full;
                }
                string root = Path.GetPathRoot(full.Length == 2 && full[1] == ':' ? full + "\\" : full);
                string baseDir = (full.Length == 2 && full[1] == ':') ? root : full;
                return Path.Combine(baseDir, "YtSlash");
            }
            catch
            {
                return cleaned;
            }
        }

        private static string NormalizeInstallDir(string rawDir)
        {
            if (string.IsNullOrWhiteSpace(rawDir)) return string.Empty;
            string cleaned = rawDir.Trim().Trim('"');
            try
            {
                string trimmed = cleaned.TrimEnd('\\');
                if (trimmed.Length == 2 && trimmed[1] == ':') trimmed += "\\";
                string full = Path.GetFullPath(trimmed);
                string root = Path.GetPathRoot(full);
                string noTrail = full.TrimEnd('\\');

                if (string.Equals(Path.GetFileName(noTrail), "YtSlash", StringComparison.OrdinalIgnoreCase))
                {
                    return noTrail;
                }

                if (!string.IsNullOrEmpty(root) &&
                    string.Equals(noTrail, root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    return Path.Combine(root, "YtSlash");
                }

                string[] protectedRoots =
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
                };
                foreach (string pr in protectedRoots)
                {
                    if (!string.IsNullOrEmpty(pr) &&
                        string.Equals(noTrail, pr.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    {
                        return Path.Combine(noTrail, "YtSlash");
                    }
                }

                // Never scatter executables directly inside shared/existing folders
                if (Directory.Exists(noTrail) && !File.Exists(Path.Combine(noTrail, "YtSlash.exe")))
                {
                    return Path.Combine(noTrail, "YtSlash");
                }

                return noTrail;
            }
            catch
            {
                return cleaned;
            }
        }

        private static bool IsRunningAsAdmin()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool IsInsideUserProfile(string path)
        {
            try
            {
                string userRoot = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string full = Path.GetFullPath(path).TrimEnd('\\') + "\\";
                string profilePrefix = Path.GetFullPath(userRoot).TrimEnd('\\') + "\\";
                return full.StartsWith(profilePrefix, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool CanWriteToDirectory(string dirPath)
        {
            if (string.IsNullOrWhiteSpace(dirPath)) return false;
            try
            {
                string probeDir = Path.GetFullPath(dirPath);
                while (!Directory.Exists(probeDir))
                {
                    DirectoryInfo parent = Directory.GetParent(probeDir);
                    if (parent == null) return false;
                    probeDir = parent.FullName;
                }

                string probeFile = Path.Combine(probeDir, ".ytslash_write_" + Guid.NewGuid().ToString("N") + ".tmp");
                using (FileStream fs = File.Create(probeFile)) { }
                File.Delete(probeFile);
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (System.Security.SecurityException)
            {
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static bool RelaunchElevated(string arguments)
        {
            try
            {
                string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo(selfExe, arguments)
                {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                return true;
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) return false;
                throw;
            }
        }

        private static void RunEmbeddedAppSmokeTest()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "ytslash-smoke-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string tempExe = Path.Combine(tempDir, "YtSlash.exe");
            try
            {
                ExtractEmbeddedApp(tempExe);
                var psi = new ProcessStartInfo(tempExe, "--smoke-test")
                {
                    UseShellExecute = false
                };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(15000);
                    if (!p.HasExited || p.ExitCode != 0)
                    {
                        throw new InvalidOperationException("Embedded YtSlash.exe smoke test failed.");
                    }
                }
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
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
