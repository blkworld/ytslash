using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace YTDownloader
{
    internal sealed class SetupProgress
    {
        public string Message { get; set; }
        public double? Percent { get; set; }
    }

    /// <summary>
    /// Locates and auto-downloads yt-dlp, ffmpeg/ffprobe, and deno into %LOCALAPPDATA%\YTDownloader\bin
    /// when not already present on the machine.
    /// </summary>
    internal static class DependencyManager
    {
        private const string YtDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
        private const string FfmpegPrimaryUrl = "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip";
        private const string FfmpegFallbackUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";
        private const string DenoUrl = "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip";

        public static string ManagedBinDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "YtSlash",
                    "bin");
            }
        }

        private static string LegacyBinDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "YTDownloader",
                    "bin");
            }
        }

        public static string AppBinDir
        {
            get
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin");
            }
        }

        public static string FindTool(string exeName)
        {
            string fileName = exeName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? exeName : exeName + ".exe";

            // 1. Check local app bin, YtSlash managed bin, legacy YTDownloader bin, & app dir first
            string[] priorityDirs = { AppBinDir, ManagedBinDir, LegacyBinDir, AppDomain.CurrentDomain.BaseDirectory };
            foreach (string dir in priorityDirs)
            {
                try
                {
                    if (string.IsNullOrEmpty(dir)) continue;
                    string candidate = Path.Combine(dir, fileName);
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }

            // 2. Check PATH
            string pathVar = Environment.GetEnvironmentVariable("Path") ?? string.Empty;
            foreach (string rawDir in pathVar.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string dir = rawDir.Trim().Trim('"');
                if (string.IsNullOrEmpty(dir)) continue;
                try
                {
                    string candidate = Path.Combine(dir, fileName);
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }

            return null;
        }

        public static bool HasRequiredTools()
        {
            return !string.IsNullOrEmpty(FindTool("yt-dlp")) && !string.IsNullOrEmpty(FindTool("ffmpeg"));
        }

        public static bool HasAllTools()
        {
            return HasRequiredTools() && !string.IsNullOrEmpty(FindTool("deno"));
        }

        public static async Task EnsureToolsAsync(
            bool includeDeno,
            Action<SetupProgress> onProgress,
            CancellationToken cancellationToken)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            Directory.CreateDirectory(ManagedBinDir);

            bool needYtDlp = string.IsNullOrEmpty(FindTool("yt-dlp"));
            bool needFfmpeg = string.IsNullOrEmpty(FindTool("ffmpeg")) || string.IsNullOrEmpty(FindTool("ffprobe"));
            bool needDeno = includeDeno && string.IsNullOrEmpty(FindTool("deno"));

            if (!needYtDlp && !needFfmpeg && !needDeno)
            {
                onProgress(new SetupProgress { Message = "All required tools are already installed.", Percent = 100 });
                return;
            }

            int totalSteps = (needYtDlp ? 1 : 0) + (needFfmpeg ? 1 : 0) + (needDeno ? 1 : 0);
            int stepIndex = 0;

            if (needYtDlp)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string dest = Path.Combine(ManagedBinDir, "yt-dlp.exe");
                string temp = dest + ".part";
                int currentStep = stepIndex;
                await DownloadFileAsync(YtDlpUrl, temp, pct =>
                {
                    double overall = (currentStep * 100.0 + pct) / totalSteps;
                    onProgress(new SetupProgress
                    {
                        Message = string.Format("Downloading yt-dlp ({0:0}%)...", pct),
                        Percent = overall
                    });
                }, cancellationToken);

                if (File.Exists(dest)) File.Delete(dest);
                File.Move(temp, dest);
                stepIndex++;
            }

            if (needFfmpeg)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string zipTemp = Path.Combine(ManagedBinDir, "ffmpeg-download.zip.part");
                int currentStep = stepIndex;

                try
                {
                    await DownloadWithFallbackAsync(
                        new[] { FfmpegPrimaryUrl, FfmpegFallbackUrl },
                        zipTemp,
                        pct =>
                        {
                            double overall = (currentStep * 100.0 + pct * 0.9) / totalSteps;
                            onProgress(new SetupProgress
                            {
                                Message = string.Format("Downloading ffmpeg ({0:0}%)...", pct),
                                Percent = overall
                            });
                        },
                        cancellationToken);

                    onProgress(new SetupProgress
                    {
                        Message = "Extracting ffmpeg & ffprobe...",
                        Percent = (currentStep * 100.0 + 95.0) / totalSteps
                    });

                    ExtractExecutablesFromZip(zipTemp, ManagedBinDir, new[] { "ffmpeg.exe", "ffprobe.exe" });
                }
                finally
                {
                    TryDelete(zipTemp);
                }
                stepIndex++;
            }

            if (needDeno)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string zipTemp = Path.Combine(ManagedBinDir, "deno-download.zip.part");
                int currentStep = stepIndex;

                try
                {
                    await DownloadFileAsync(DenoUrl, zipTemp, pct =>
                    {
                        double overall = (currentStep * 100.0 + pct * 0.9) / totalSteps;
                        onProgress(new SetupProgress
                        {
                            Message = string.Format("Downloading deno runtime ({0:0}%)...", pct),
                            Percent = overall
                        });
                    }, cancellationToken);

                    onProgress(new SetupProgress
                    {
                        Message = "Extracting deno runtime...",
                        Percent = (currentStep * 100.0 + 95.0) / totalSteps
                    });

                    ExtractExecutablesFromZip(zipTemp, ManagedBinDir, new[] { "deno.exe" });
                }
                finally
                {
                    TryDelete(zipTemp);
                }
            }

            onProgress(new SetupProgress { Message = "yt-dlp and ffmpeg are ready.", Percent = 100 });
        }

        public static async Task<string> DownloadLatestYtDlpAsync(
            string targetPath,
            CancellationToken cancellationToken)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            string dest = !string.IsNullOrWhiteSpace(targetPath)
                ? targetPath
                : Path.Combine(ManagedBinDir, "yt-dlp.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            string temp = dest + ".part";
            try
            {
                await DownloadFileAsync(YtDlpUrl, temp, _ => { }, cancellationToken);
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(temp, dest);
                return dest;
            }
            catch
            {
                TryDelete(temp);
                throw;
            }
        }

        private static async Task DownloadWithFallbackAsync(
            string[] urls,
            string destinationPath,
            Action<double> onPercent,
            CancellationToken cancellationToken)
        {
            Exception lastEx = null;
            foreach (string url in urls)
            {
                try
                {
                    await DownloadFileAsync(url, destinationPath, onPercent, cancellationToken);
                    return;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    TryDelete(destinationPath);
                }
            }
            if (lastEx != null) throw lastEx;
        }

        private static Task DownloadFileAsync(
            string url,
            string destinationPath,
            Action<double> onPercent,
            CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                TryDelete(destinationPath);
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.AllowAutoRedirect = true;
                req.UserAgent = "YtSlash/1.0";
                req.Timeout = 30000;
                req.ReadWriteTimeout = 30000;

                using (cancellationToken.Register(() => { try { req.Abort(); } catch { } }))
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (Stream netStream = resp.GetResponseStream())
                using (var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920))
                {
                    long totalBytes = resp.ContentLength;
                    byte[] buffer = new byte[65536];
                    long totalRead = 0;
                    int lastReported = -1;
                    int read;

                    while ((read = netStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        fileStream.Write(buffer, 0, read);
                        totalRead += read;

                        if (totalBytes > 0)
                        {
                            double pct = Math.Min(100.0, totalRead * 100.0 / totalBytes);
                            int rounded = (int)pct;
                            if (rounded != lastReported)
                            {
                                lastReported = rounded;
                                onPercent(pct);
                            }
                        }
                    }
                    onPercent(100.0);
                }
            }, cancellationToken);
        }

        private static void ExtractExecutablesFromZip(string zipPath, string targetDir, string[] targetExeNames)
        {
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    foreach (string exe in targetExeNames)
                    {
                        if (entry.Name.Equals(exe, StringComparison.OrdinalIgnoreCase))
                        {
                            string dest = Path.Combine(targetDir, exe);
                            string temp = dest + ".extract";
                            entry.ExtractToFile(temp, true);
                            if (File.Exists(dest)) File.Delete(dest);
                            File.Move(temp, dest);
                        }
                    }
                }
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }
    }
}
