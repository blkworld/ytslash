using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace YTDownloader
{
    internal static class ShortcutHelper
    {
        public const string UninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\YtSlash";
        private const string LegacyUninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\YTDownloader";

        public static string DesktopShortcutPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "YtSlash.lnk"); }
        }

        public static string StartMenuShortcutPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "YtSlash.lnk"); }
        }

        public static string CommonStartMenuShortcutPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "YtSlash.lnk"); }
        }

        public static string GetStartMenuShortcutPath(bool systemWide)
        {
            if (systemWide)
            {
                string common = CommonStartMenuShortcutPath;
                if (!string.IsNullOrEmpty(common)) return common;
            }
            return StartMenuShortcutPath;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, string dwItem1, IntPtr dwItem2);

        public static void CreateShortcut(string lnkPath, string targetExe, string workingDir, string description)
        {
            string dir = Path.GetDirectoryName(lnkPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var link = (IShellLinkW)new ShellLinkClass();
            try
            {
                link.SetPath(targetExe);
                link.SetWorkingDirectory(workingDir);
                link.SetDescription(description);
                link.SetIconLocation(targetExe, 0);

                var file = (IPersistFile)link;
                file.Save(lnkPath, true);
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }

            try
            {
                SHChangeNotify(0x00000002, 0x0005, lnkPath, IntPtr.Zero);
                if (!string.IsNullOrEmpty(dir))
                {
                    SHChangeNotify(0x00001000, 0x0005, dir, IntPtr.Zero);
                }
            }
            catch { }
        }

        public static void RegisterUninstall(string installDir, string exePath, string uninstallerPath, string version, bool systemWide)
        {
            RegistryKey root = systemWide ? Registry.LocalMachine : Registry.CurrentUser;
            try
            {
                WriteUninstallEntry(root, installDir, exePath, uninstallerPath, version);
            }
            catch
            {
                if (systemWide)
                {
                    WriteUninstallEntry(Registry.CurrentUser, installDir, exePath, uninstallerPath, version);
                }
            }
        }

        private static void WriteUninstallEntry(RegistryKey root, string installDir, string exePath, string uninstallerPath, string version)
        {
            using (RegistryKey key = root.CreateSubKey(UninstallRegPath))
            {
                if (key == null) return;
                key.SetValue("DisplayName", "YtSlash", RegistryValueKind.String);
                key.SetValue("DisplayVersion", version, RegistryValueKind.String);
                key.SetValue("Publisher", "YtSlash", RegistryValueKind.String);
                key.SetValue("DisplayIcon", exePath, RegistryValueKind.String);
                key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                key.SetValue("UninstallString", "\"" + uninstallerPath + "\" --uninstall", RegistryValueKind.String);
                key.SetValue("QuietUninstallString", "\"" + uninstallerPath + "\" --uninstall --quiet", RegistryValueKind.String);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", 1500, RegistryValueKind.DWord);
            }
        }

        public static string GetInstalledLocation()
        {
            foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using (RegistryKey key = root.OpenSubKey(UninstallRegPath))
                    {
                        if (key != null)
                        {
                            string loc = key.GetValue("InstallLocation") as string;
                            if (!string.IsNullOrWhiteSpace(loc)) return loc;
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        public static void UnregisterUninstall()
        {
            foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    root.DeleteSubKeyTree(UninstallRegPath, false);
                }
                catch { }
            }
        }

        public static void CleanupLegacyInstall()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(LegacyUninstallRegPath, false); } catch { }
            TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "YT Downloader.lnk"));
            TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "YT Downloader.lnk"));
            try
            {
                string legacyDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "YTDownloader");
                if (Directory.Exists(legacyDir))
                {
                    Directory.Delete(legacyDir, true);
                }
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

        [ComImport]
        [Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLinkClass { }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("0000010b-0000-0000-C000-000000000046")]
        private interface IPersistFile
        {
            void GetClassID(out Guid pClassID);
            [PreserveSig] int IsDirty();
            void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
            void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
            void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
            void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
        }
    }
}
