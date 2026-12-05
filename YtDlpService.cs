using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace YTDownloader
{
    internal enum DownloadFormat
    {
        BestQuality = 0,
        MostCompatible = 1,
        AudioMp3 = 2
    }

    internal sealed class ProgressUpdate
    {
        public string StatusText { get; set; }
        public double? Percent { get; set; }
        public bool IsIndeterminate { get; set; }
    }

    internal sealed class DownloadOutcome
    {
        public bool Cancelled { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    internal static class YtDlpService
    {
        private static readonly Regex PercentRegex = new Regex(@"^\[download\]\s+([\d.]+)%", RegexOptions.Compiled);
        private static readonly Regex ItemRegex = new Regex(@"^\[download\] Downloading item (\d+) of (\d+)", RegexOptions.Compiled);
        private static readonly Regex DestRegex = new Regex(@"^\[download\] Destination: (.+)$", RegexOptions.Compiled);
        private static readonly Regex PostProcRegex = new Regex(@"^\[(Merger|VideoRemuxer|ExtractAudio|ffmpeg)\]", RegexOptions.Compiled);
        private static readonly Regex InfoRegex = new Regex(@"^\[(?!download\])[A-Za-z0-9:_]+\] (.+)$", RegexOptions.Compiled);
        private static readonly Regex StagePrefixRegex = new Regex(@"^[\w-]{6,}: ", RegexOptions.Compiled);
        private static readonly Regex ErrorRegex = new Regex(@"ERROR:\s*(.+)$", RegexOptions.Compiled);

        public static void RefreshEnvironmentPath()
        {
            try
            {
                string current = Environment.GetEnvironmentVariable("Path") ?? string.Empty;
                string machine = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.Machine) ?? string.Empty;
                string user = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User) ?? string.Empty;
                string combined = string.Join(";", new[]
                {
                    DependencyManager.AppBinDir,
                    DependencyManager.ManagedBinDir,
                    current,
                    machine,
                    user
                }.Where(s => !string.IsNullOrWhiteSpace(s)));
                Environment.SetEnvironmentVariable("Path", combined);
            }
            catch
            {
                // Ignore registry read failures
            }
        }

        public static string FindExecutable(string exeName)
        {
            return DependencyManager.FindTool(exeName);
        }

        public static string QuoteArg(string arg)
        {
            if (string.IsNullOrEmpty(arg)) return "\"\"";
            bool needsQuotes = arg.Any(c => char.IsWhiteSpace(c) || c == '"');
            if (!needsQuotes) return arg;

            var sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    if (backslashes > 0)
                    {
                        sb.Append('\\', backslashes);
                        backslashes = 0;
                    }
                    sb.Append(c);
                }
            }
            if (backslashes > 0) sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        public static string BuildArguments(string url, string saveDir, DownloadFormat format, bool entirePlaylist)
        {
            var args = new List<string>
            {
                "--ignore-config",
                "--newline",
                "--no-colors",
                "-P", saveDir,
                "-o", "%(title)s.%(ext)s",
                entirePlaylist ? "--yes-playlist" : "--no-playlist"
            };

            if (format == DownloadFormat.BestQuality)
            {
                args.Add("-f");
                args.Add("bv*+ba[ext=m4a]/bv*+ba/b");
                args.Add("--merge-output-format");
                args.Add("mp4");
                args.Add("--remux-video");
                args.Add("mp4");
            }
            else if (format == DownloadFormat.MostCompatible)
            {
                args.Add("-S");
                args.Add("vcodec:h264,res,acodec:m4a");
                args.Add("--merge-output-format");
                args.Add("mp4");
                args.Add("--remux-video");
                args.Add("mp4");
            }
            else
            {
                args.Add("-x");
                args.Add("--audio-format");
                args.Add("mp3");
                args.Add("--audio-quality");
                args.Add("0");
            }

            args.Add(url);
            return string.Join(" ", args.Select(QuoteArg));
        }

        public sealed class ActiveJob
        {
            private Process _process;
            private volatile bool _cancelled;

            public void Cancel()
            {
                _cancelled = true;
                KillProcessTree(_process);
            }

            public Task<DownloadOutcome> RunAsync(
                string ytDlpPath,
                string url,
                string saveDir,
                DownloadFormat format,
                bool entirePlaylist,
                Action<ProgressUpdate> onProgress)
            {
                return Task.Run(() =>
                {
                    DateTime startTime = DateTime.Now;
                    string itemText = string.Empty;
                    bool started = false;
                    var errLines = new List<string>();
                    object sync = new object();

                    var psi = new ProcessStartInfo
                    {
                        FileName = ytDlpPath,
                        Arguments = BuildArguments(url, saveDir, format, entirePlaylist),
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    };
                    psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
                    psi.EnvironmentVariables["PYTHONUTF8"] = "1";
                    psi.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
                    string curPath = psi.EnvironmentVariables["Path"] ?? string.Empty;
                    psi.EnvironmentVariables["Path"] = DependencyManager.AppBinDir + ";" + DependencyManager.ManagedBinDir + ";" + curPath;

                    var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                    _process = proc;

                    proc.OutputDataReceived += (s, e) =>
                    {
                        if (string.IsNullOrEmpty(e.Data)) return;
                        string ln = e.Data;

                        Match mPct = PercentRegex.Match(ln);
                        if (mPct.Success)
                        {
                            double p;
                            if (double.TryParse(mPct.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out p))
                            {
                                onProgress(new ProgressUpdate
                                {
                                    Percent = Math.Max(0, Math.Min(100, p)),
                                    IsIndeterminate = false
                                });
                            }
                            return;
                        }

                        Match mItem = ItemRegex.Match(ln);
                        if (mItem.Success)
                        {
                            itemText = "Video " + mItem.Groups[1].Value + " of " + mItem.Groups[2].Value + ": ";
                            return;
                        }

                        Match mDest = DestRegex.Match(ln);
                        if (mDest.Success)
                        {
                            started = true;
                            string leaf = Path.GetFileName(mDest.Groups[1].Value.Trim());
                            onProgress(new ProgressUpdate
                            {
                                StatusText = "Downloading " + itemText + leaf
                            });
                            return;
                        }

                        if (ln.IndexOf("has already been downloaded", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            onProgress(new ProgressUpdate
                            {
                                StatusText = "This file already exists in the destination folder."
                            });
                            return;
                        }

                        if (PostProcRegex.IsMatch(ln))
                        {
                            started = true;
                            onProgress(new ProgressUpdate
                            {
                                StatusText = "Processing " + itemText + "merging / converting...",
                                IsIndeterminate = true
                            });
                            return;
                        }

                        if (!started)
                        {
                            Match mInfo = InfoRegex.Match(ln);
                            if (mInfo.Success)
                            {
                                string stage = StagePrefixRegex.Replace(mInfo.Groups[1].Value, string.Empty);
                                onProgress(new ProgressUpdate
                                {
                                    StatusText = "Getting video info: " + stage
                                });
                            }
                        }
                    };

                    proc.ErrorDataReceived += (s, e) =>
                    {
                        if (e.Data == null) return;
                        lock (sync)
                        {
                            errLines.Add(e.Data);
                        }
                    };

                    try
                    {
                        proc.Start();
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();
                        proc.WaitForExit();
                    }
                    catch (Exception ex)
                    {
                        return new DownloadOutcome
                        {
                            Cancelled = _cancelled,
                            Success = false,
                            Message = "Could not start yt-dlp: " + ex.Message
                        };
                    }

                    int exitCode = proc.ExitCode;
                    proc.Dispose();
                    _process = null;

                    if (_cancelled)
                    {
                        return new DownloadOutcome
                        {
                            Cancelled = true,
                            Success = false,
                            Message = "Cancelled."
                        };
                    }

                    if (exitCode == 0)
                    {
                        string res = string.Empty;
                        if (format != DownloadFormat.AudioMp3)
                        {
                            res = ProbeLatestVideoResolution(saveDir, startTime);
                        }

                        string msg = "Done" + res + ". Click \"Open\" to view the file.";
                        lock (sync)
                        {
                            if (errLines.Any(l => l.IndexOf("JavaScript runtime", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                  l.IndexOf("js runtime", StringComparison.OrdinalIgnoreCase) >= 0))
                            {
                                msg += "\nNo JavaScript runtime (deno) found; some resolutions may be missing.";
                            }
                        }

                        return new DownloadOutcome
                        {
                            Cancelled = false,
                            Success = true,
                            Message = msg
                        };
                    }

                    string errMsg = "Failed. Check the link or your internet connection.";
                    lock (sync)
                    {
                        string lastErr = errLines.LastOrDefault(l => l.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0);
                        if (!string.IsNullOrEmpty(lastErr))
                        {
                            Match mErr = ErrorRegex.Match(lastErr);
                            errMsg = mErr.Success ? mErr.Groups[1].Value.Trim() : lastErr.Trim();
                        }
                        if (errMsg.IndexOf("ffmpeg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            errMsg.IndexOf("ffprobe", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            errMsg = "ffmpeg is not installed. Run: winget install ffmpeg";
                        }
                    }

                    return new DownloadOutcome
                    {
                        Cancelled = false,
                        Success = false,
                        Message = errMsg
                    };
                });
            }
        }

        private static string ProbeLatestVideoResolution(string saveDir, DateTime startTime)
        {
            string ffprobe = FindExecutable("ffprobe");
            if (string.IsNullOrEmpty(ffprobe) || !Directory.Exists(saveDir)) return string.Empty;

            try
            {
                DateTime since = startTime.AddSeconds(-2);
                var latest = new DirectoryInfo(saveDir)
                    .EnumerateFiles()
                    .Where(f => f.LastWriteTime >= since &&
                                (f.Extension.Equals(".mp4", StringComparison.OrdinalIgnoreCase) ||
                                 f.Extension.Equals(".mkv", StringComparison.OrdinalIgnoreCase) ||
                                 f.Extension.Equals(".webm", StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(f => f.LastWriteTime)
                    .FirstOrDefault();

                if (latest == null) return string.Empty;

                var psi = new ProcessStartInfo
                {
                    FileName = ffprobe,
                    Arguments = "-v error -select_streams v:0 -show_entries stream=width,height -of csv=s=x:p=0 " + QuoteArg(latest.FullName),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };

                using (var p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadLine();
                    p.WaitForExit(3000);
                    if (!string.IsNullOrEmpty(output) && Regex.IsMatch(output.Trim(), @"^\d+x\d+$"))
                    {
                        return " (" + output.Trim() + ")";
                    }
                }
            }
            catch
            {
                // Non-critical probe
            }

            return string.Empty;
        }

        public static async Task<Tuple<bool, string>> UpdateYtDlpAsync(string ytDlpPath)
        {
            string combinedOut = string.Empty;
            int exitCode = -1;

            try
            {
                var runRes = await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = ytDlpPath,
                        Arguments = "-U",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    };
                    using (var proc = Process.Start(psi))
                    {
                        string stdout = proc.StandardOutput.ReadToEnd();
                        string stderr = proc.StandardError.ReadToEnd();
                        proc.WaitForExit();
                        return Tuple.Create(proc.ExitCode, stdout + "\n" + stderr);
                    }
                });

                exitCode = runRes.Item1;
                combinedOut = runRes.Item2 ?? string.Empty;
            }
            catch (Exception ex)
            {
                return Tuple.Create(false, "Update failed: " + ex.Message);
            }

            string lastLine = combinedOut
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .LastOrDefault() ?? string.Empty;

            if (exitCode == 0)
            {
                return Tuple.Create(true, string.IsNullOrWhiteSpace(lastLine) ? "yt-dlp is up to date." : lastLine.Trim());
            }

            // GitHub REST API unauthenticated quota (HTTP 403) blocks `yt-dlp -U`;
            // fall back to direct release download (302 CDN redirect, no API rate limit).
            bool hitRateLimit = combinedOut.IndexOf("403", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                combinedOut.IndexOf("rate limit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                combinedOut.IndexOf("Unable to obtain version info", StringComparison.OrdinalIgnoreCase) >= 0;

            if (hitRateLimit)
            {
                try
                {
                    string target = Path.Combine(DependencyManager.ManagedBinDir, "yt-dlp.exe");
                    string updatedPath = await DependencyManager.DownloadLatestYtDlpAsync(target, System.Threading.CancellationToken.None);
                    RefreshEnvironmentPath();
                    string ver = await Task.Run(() => ReadYtDlpVersion(updatedPath));
                    string msg = string.IsNullOrEmpty(ver)
                        ? "yt-dlp updated directly from GitHub Releases."
                        : "yt-dlp updated to " + ver + ".";
                    return Tuple.Create(true, msg);
                }
                catch (Exception ex)
                {
                    return Tuple.Create(false, "Update failed: " + ex.Message);
                }
            }

            return Tuple.Create(false, string.IsNullOrWhiteSpace(lastLine) ? "Could not update yt-dlp." : lastLine.Trim());
        }

        private static string ReadYtDlpVersion(string ytDlpPath)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = ytDlpPath,
                    Arguments = "--version",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };
                using (var proc = Process.Start(psi))
                {
                    string v = proc.StandardOutput.ReadLine();
                    proc.WaitForExit(3000);
                    return (v ?? string.Empty).Trim();
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void KillProcessTree(Process proc)
        {
            if (proc == null) return;
            try
            {
                if (proc.HasExited) return;
                var psi = new ProcessStartInfo
                {
                    FileName = "taskkill.exe",
                    Arguments = "/PID " + proc.Id + " /T /F",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var kill = Process.Start(psi))
                {
                    if (kill != null) kill.WaitForExit(4000);
                }
            }
            catch
            {
                // Ignore if already exited
            }
        }
    }
}
