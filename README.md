<div align="center">
  <br />
  <img src=".github/media/icon.png" width="96" height="96" alt="YtSlash" />
  <h1>YtSlash</h1>
  <p>A lightweight Windows GUI for <code>yt-dlp</code>. Paste a link, pick a format, and save it to your folder.</p>

  <p>
    <a href="https://github.com/blkworld/ytslash/releases/latest"><img src="https://img.shields.io/github/v/release/blkworld/ytslash?style=flat-square&color=111111&labelColor=1e1e1e&label=release&cache=1" alt="Latest release" /></a>
    <a href="https://github.com/blkworld/ytslash/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/blkworld/ytslash/build.yml?style=flat-square&color=10b981&labelColor=1e1e1e&label=build" alt="Build status" /></a>
    <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-111111?style=flat-square&labelColor=1e1e1e" alt="Windows 10/11" />
    <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-111111?style=flat-square&labelColor=1e1e1e" alt="MIT License" /></a>
  </p>

  <p>
    <a href="https://github.com/blkworld/ytslash/releases/latest/download/Setup.exe"><img src="https://img.shields.io/badge/Download%20Setup.exe-Installer-fafafa?style=for-the-badge&labelColor=fafafa&color=e5e5e5" alt="Download Setup.exe" /></a>&nbsp;<a href="https://github.com/blkworld/ytslash/releases/latest/download/YtSlash.exe"><img src="https://img.shields.io/badge/Download%20YtSlash.exe-Portable-1e1e1e?style=for-the-badge&labelColor=141414&color=272727" alt="Download YtSlash.exe" /></a>
  </p>

  <p>
    <sub>Runs without admin rights. Use <code>Setup.exe</code> to install normally, or <code>YtSlash.exe</code> to run portable.</sub>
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
<summary>Installer screenshot (<code>Setup.exe</code>)</summary>
<br />
<div align="center">
  <img src=".github/media/setup-dark.png" alt="YtSlash Setup Installer" width="460" />
</div>
</details>

## Features

- Downloads single videos, playlists, or MP3 audio via `yt-dlp`.
- Automatically downloads `yt-dlp`, `ffmpeg`/`ffprobe`, and `deno` into `%LOCALAPPDATA%\YtSlash\bin` on first run if they are not on your PC.
- Built-in `Update yt-dlp` button (falls back to direct GitHub release download if `yt-dlp -U` hits API rate limits).
- Remembers your output folder and theme preference (dark or light).
- Clears the link field when closed so the previous URL does not stick around next time you open it.
- Per-user installer (`%LOCALAPPDATA%\Programs\YtSlash`) with Start Menu/Desktop shortcuts and normal uninstall from Windows Settings.

## Formats

| Option | File type | Flags used |
| :--- | :--- | :--- |
| **Best quality** | `.mp4` | `bv*+ba[ext=m4a]/bv*+ba/b` merged via `ffmpeg` |
| **Compatible MP4** | `.mp4` | `H.264 + AAC` sorted for wide player compatibility |
| **Audio (MP3)** | `.mp3` | `-x --audio-format mp3 --audio-quality 0` |

## Shortcuts

- `Ctrl + V`: paste a link anywhere in the window
- `Enter`: start download
- Drag and drop a URL onto the window to fill the link field

## Build from source

Requires Windows with .NET Framework 4.x (`csc.exe` is built into Windows, no SDK install needed):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Outputs are written to `dist\YtSlash.exe` and `dist\Setup.exe`.

## Releases

GitHub Actions builds and publishes both executables automatically when a version tag is pushed:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

## License

[MIT](LICENSE)
