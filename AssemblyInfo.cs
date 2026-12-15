using System.Reflection;
using System.Runtime.InteropServices;

#if IS_SETUP
[assembly: AssemblyTitle("YtSlash Setup")]
[assembly: AssemblyDescription("Installer and uninstaller for YtSlash")]
#else
[assembly: AssemblyTitle("YtSlash")]
[assembly: AssemblyDescription("Lightweight Windows media downloader powered by yt-dlp")]
#endif

[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("YtSlash")]
[assembly: AssemblyProduct("YtSlash")]
[assembly: AssemblyCopyright("Copyright (c) YtSlash")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

[assembly: ComVisible(false)]

[assembly: AssemblyVersion("1.0.2.0")]
[assembly: AssemblyFileVersion("1.0.2.0")]
