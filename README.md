<div align="center">
  <br />
  <img src=".github/media/icon.png" width="96" height="96" alt="YtSlash" />
  <h1>YtSlash</h1>
  <p>A lightweight Windows desktop downloader powered by <code>yt-dlp</code>. Works with YouTube and 1,000+ supported video and audio sites.</p>

  <p>
    <a href="https://github.com/blkworld/ytslash/releases/latest"><img src="https://img.shields.io/github/v/release/blkworld/ytslash?style=flat-square&color=111111&labelColor=1e1e1e&label=release&cache=1" alt="Latest release" /></a>
    <a href="https://github.com/blkworld/ytslash/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/blkworld/ytslash/build.yml?style=flat-square&color=10b981&labelColor=1e1e1e&label=build" alt="Build status" /></a>
    <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-111111?style=flat-square&labelColor=1e1e1e" alt="Windows 10/11" />
    <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-111111?style=flat-square&labelColor=1e1e1e" alt="MIT License" /></a>
  </p>

  <p>
    <a href="https://github.com/blkworld/ytslash/releases/latest/download/Setup.exe"><img src="https://img.shields.io/badge/Download%20Setup.exe-Installer-0067C0?style=for-the-badge&logo=windows&logoColor=white" alt="Download Setup.exe" /></a>
  </p>

  <p>
    <sub>Windows installer (<code>Setup.exe</code>). Installs per-user by default (no administrator rights required), or anywhere on <code>C:\</code> with automatic UAC elevation.</sub>
  </p>
</div>

<br />

## Preview

<table>
  <tr>
    <th align="center">Dark</th>
    <th align="center">Light</th>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src=".github/media/app-dark.png" alt="YtSlash Dark Mode" width="100%" />
    </td>
    <td align="center" width="50%">
      <img src=".github/media/app-light.png" alt="YtSlash Light Mode" width="100%" />
    </td>
  </tr>
</table>

<details>
<summary>Installer preview (<code>Setup.exe</code>)</summary>
<br />
<div align="center">
  <img src=".github/media/setup-dark.png" alt="YtSlash Setup Installer" width="460" />
</div>
</details>

## Supported Sites

Because YtSlash uses `yt-dlp` under the hood, it supports **YouTube** as well as **over 1,000 other websites**, including TikTok, Instagram, X (Twitter), Reddit, Twitch, Vimeo, Facebook, Bilibili, SoundCloud, and most standard embedded video/audio pages.

For the full list of extractors, see the [yt-dlp supported sites list](https://github.com/yt-dlp/yt-dlp/blob/master/supportedsites.md).

## Features

- **Compact Desktop UI**: Native-style Windows utility layout with Geist typography, concise controls, output options groupbox, activity panel, and a clean bottom status bar.
- **Automatic Dependency Setup**: Checks for `yt-dlp`, `ffmpeg`/`ffprobe`, and `deno` on your system. If anything is missing on a fresh PC, `Setup.exe` (or YtSlash on first use) downloads them automatically into `%LOCALAPPDATA%\YtSlash\bin` with mirror fallback for FFmpeg.
- **Built-in `yt-dlp` Updater**: Click `Update yt-dlp` in the status bar to keep extractors up to date. If `yt-dlp -U` encounters a GitHub REST API rate limit (`HTTP 403`), YtSlash automatically falls back to downloading the latest release binary directly.
- **Playlist & Single Media Option**: Choose whether a playlist URL downloads only the current item (`--no-playlist`) or the entire playlist (`--yes-playlist`).
- **Live Progress & Clean Cancellation**: Displays download stage, live percentage, and output resolution via `ffprobe`. Clicking `Cancel` terminates the entire `yt-dlp` and `ffmpeg` process tree cleanly.
- **Dark & Light Themes**: Toggle between dark and light mode from the title bar; your preference is saved automatically.
- **Folder & Link Handling**: Defaults to `%USERPROFILE%\Downloads\YtSlash`, remembers your destination folder, lets you open it directly in Explorer, supports `Paste`, `Ctrl + V` anywhere in the window, and drag-and-drop URLs. Completed or closed links are cleared on exit so the next launch starts fresh.
- **Clean Install & Uninstall**: `Setup.exe` installs to `%LOCALAPPDATA%\Programs\YtSlash` by default (or any folder you choose—automatically requesting UAC elevation for protected locations like `C:\Program Files` or `C:\`), automatically adds a Start Menu shortcut, optionally creates a Desktop shortcut, and registers a standard entry in Windows **Installed Apps** (`Uninstall.exe --uninstall`) without touching your downloaded files.

## Format Presets

| Preset | Output | Behavior |
| :--- | :--- | :--- |
| **Best quality (.mp4)** | `.mp4` | Downloads best video + best `m4a` audio (`bv*+ba[ext=m4a]/bv*+ba/b`) and remuxes with `ffmpeg` |
| **Compatible MP4 (H.264)** | `.mp4` | Prefers `H.264` + `AAC` (`-S vcodec:h264,res,acodec:m4a`) for broad compatibility on phones, TVs, and video editors |
| **Audio (MP3)** | `.mp3` | Extracts audio at highest VBR quality (`-x --audio-format mp3 --audio-quality 0`) |

## Installation

1. Download **`Setup.exe`** from [Releases](https://github.com/blkworld/ytslash/releases/latest).
2. Run `Setup.exe`. It will detect whether `yt-dlp`, `ffmpeg`, and `deno` are already available on your PC and only download what is missing.
3. Launch **YtSlash** from the Start Menu or Desktop shortcut.

> **Note on Windows SmartScreen:** Because `Setup.exe` is an independent open-source build without a paid code-signing certificate, Windows Defender SmartScreen may show *"Windows protected your PC"* when downloaded from the browser. Click **More info** → **Run anyway** (or right-click `Setup.exe` → **Properties** → check **Unblock** → **OK**), or compile `Setup.exe` locally from source below.

## Shortcuts

- `Ctrl + V`: paste a link anywhere in the window
- `Enter`: start download
- Drag and drop a URL onto the window to populate the link field

## Building from Source

No Visual Studio or .NET SDK is required. `build.ps1` compiles `Setup.exe` (with `YtSlash.exe` embedded inside) directly using Windows' built-in .NET Framework 4.x `csc.exe`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Build output is written to `dist\`:
- `dist\Setup.exe` (installer and uninstaller)

## Publishing a Release

Pushing a version tag triggers [`.github/workflows/build.yml`](.github/workflows/build.yml) to compile `Setup.exe`, run `--smoke-test`, and attach it to a GitHub Release:

```powershell
git tag v1.1.1
git push origin v1.1.1
```

## License

[MIT](LICENSE)
