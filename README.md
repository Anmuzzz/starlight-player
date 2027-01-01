# Starlight Player

[![License: MIT](https://img.shields.io/badge/License-MIT-a78bfa.svg)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/Windows-10%2F11%20x64-67e8f9.svg)](#windows)
[![Platform: Android](https://img.shields.io/badge/Android-7%2B-f0abfc.svg)](#android)
[![Release](https://img.shields.io/github/v/release/Anmuzzz/starlight-player?label=release&color=success)](https://github.com/Anmuzzz/starlight-player/releases)

**Starlight Player** is a free, open-source music player for Windows and Android. The interface adapts to the current track’s artwork, lyrics are synchronized and highlighted during playback, and search covers SoundCloud, YouTube, playlists and the Apple Music album catalog. No ads or subscriptions.

🌐 **Project site:** <https://anmuzzz.github.io/starlight-player/>  
⬇️ **Download:** [GitHub Releases](https://github.com/Anmuzzz/starlight-player/releases) (Windows `.zip`, Android `.apk` and `.aab`)

![Starlight Player for Windows](docs/img/windows-home.png)

## Downloads

| Platform | File | Version | Notes |
|---|---|---|---|
| Windows 10/11 (x64) | [Starlight-Player-2.0.0-Setup.exe](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-2.0.0-Setup.exe) | 2.0.0 | **Installer** (52 MB): shortcuts and an uninstaller in Apps & Features, no administrator rights required |
| Windows 10/11 (x64) | [Starlight-Player-2.0.0-win64.zip](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-2.0.0-win64.zip) | 2.0.0 | Portable build. Extract and run `Starlight Player.exe` |
| Android 7+ | [Starlight-Player-1.2.0-android.apk](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-1.2.0-android.apk) | 1.2.0 | APK for manual installation |
| Android (Google Play) | [Starlight-Player-1.2.0-android.aab](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-1.2.0-android.aab) | 1.2.0 | Android App Bundle |

The builds are not signed with Microsoft or Google Play certificates, so SmartScreen or Android may request confirmation. This is common for open-source projects. The Windows archive includes `ffmpeg.exe` and `yt-dlp.exe`.

## Features

- **Artwork-based theme.** The dominant palette is extracted from the current artwork. The gradient background, soft color glows, accents, buttons, cards, glass panels and full-screen Now Playing view transition smoothly to match the track. A calm purple theme is used without artwork.
- **Synced lyrics.** Lyrics are retrieved from LRCLIB and highlighted during playback with automatic scrolling. Plain text, `.lrc` and `.vtt` are supported through embedded tags, sidecar files and manual loading. Search cleans up messy YouTube/SoundCloud titles and improves matching using duration.
- **Search.** SoundCloud, YouTube, user SoundCloud playlists and videos. Results remain visible when a track is played or favorited.
- **Albums, EPs and artists.** The Albums source uses the Apple Music catalog to show matching artists, releases and track lists. Open an album from an artist page and navigate back. SoundCloud artists have avatars, follower counts, releases, reuploads and tracks.
- **Library.** Tracks, favorites, custom playlists, queue and listening history. Windows supports multiple local accounts and library transfer through a `.starlight` archive containing tracks, playlists, favorites, history, statistics, settings, local files and artwork.
- **Statistics.** Listening time for today, 7 days, 30 days and all time, a daily chart, top tracks and artists, and play and skip counts.
- **My Wave.** A personal stream starting from the current track, a random favorite or a recent track from history, with further recommendations from YouTube Mix.
- **Music import.** Import YouTube/SoundCloud playlists by link or a text list in “Artist — Title” format. `yt-dlp` uses timeouts to prevent a stalled download from leaving the player stuck on “Preparing track…” indefinitely.
- **Telegram bot (Windows).** Connect using a token from @BotFather. The bot accepts audio files, links and track lists from private messages and channels where it is an administrator. The token is encrypted with Windows DPAPI. Commands include `/wave`, `/stats` and `/help`.
- **Ad-free playback.** Audio is downloaded through `yt-dlp` and played natively via WPF MediaElement on Windows or through the Starlight Cloud server on mobile. For 30-second SoundCloud previews, the full version can be selected automatically from YouTube.
- **Animations and shortcuts.** Smooth full-screen player transitions, a breathing background glow, sliding panels and slim rounded scrollbars. `Ctrl+K` opens search, `Ctrl+L` favorites the current track, `Space` toggles playback, and `Esc` closes the full-screen player, queue or dialog.

### Screenshots

| Windows | Android |
|---|---|
| ![Search: artists and albums](docs/img/windows-albums.png) | ![Now Playing](docs/img/mobile-now-playing.png) |
| ![Album page](docs/img/windows-album.png) | ![Lyrics](docs/img/mobile-lyrics.png) |

More screenshots are available on the [project site](https://anmuzzz.github.io/starlight-player/#screenshots).

## Repository Layout

```
starlight-player/
├── windows/   # Starlight Player for Windows — C#, WPF, .NET Framework 4.8
├── mobile/    # Flutter app for Android, iOS and Web/PWA
├── server/    # Starlight Cloud — FastAPI backend for mobile
├── scripts/   # fetch-tools.ps1 downloads binaries; build-installer.ps1 builds the installer
├── installer/ # StarlightPlayer.iss — Inno Setup script
├── docs/      # GitHub Pages landing site
├── LICENSE    # MIT
└── README.md
```

Large third-party binaries (`ffmpeg.exe` ~100 MB, `yt-dlp.exe` ~23 MB, Roslyn compiler ~36 MB), build artifacts and signing keys are **not stored in git**. They are listed in [`.gitignore`](.gitignore). Ready-to-use builds are available in [Releases](https://github.com/Anmuzzz/starlight-player/releases).

## Windows

Requires Windows 10/11 (x64) and .NET Framework 4.8. Visual Studio is unnecessary because the build uses Roslyn `csc.exe`.

```powershell
# 1. Download ffmpeg, yt-dlp and the Roslyn compiler once (~160 MB)
powershell -ExecutionPolicy Bypass -File .\scripts\fetch-tools.ps1

# 2. Build from source
.\windows\build.ps1
```

The result is `windows\bin\Starlight Player.exe` together with `bin\lib`, `bin\fonts` and `bin\ui.xaml`. Distribute the entire contents of `windows\bin` as an archive.

### Windows Installer

The `Starlight-Player-2.0.0-Setup.exe` installer is built with [Inno Setup 6](https://jrsoftware.org/isdl.php) from the compiled `windows\bin` directory.

```powershell
winget install JRSoftware.InnoSetup      # once
.\scripts\build-installer.ps1            # output: dist\Starlight-Player-2.0.0-Setup.exe
```

The installer installs the player for the current user in `%LOCALAPPDATA%\Programs\Starlight Player` without administrator rights. It creates Start menu and desktop shortcuts, registers the app in Apps & Features and includes an uninstaller. User data in `%LOCALAPPDATA%\StarlightNative` is retained on uninstall. The installer script is [`installer/StarlightPlayer.iss`](installer/StarlightPlayer.iss).

The `windows\` folder contains the sources: `Starlight.cs` (entry point), `MainViewModel*.cs` (logic), `Catalog.cs` (album catalog), `LyricsService.cs`, `YtDlp.cs`, `SoundTools.cs`, `TelegramBotService.cs`, `ThemePalette.cs`, `AccountStore.cs`, XAML layouts and screenshots.

## Android / iOS / Web (Flutter)

Requires Flutter 3.50.4, JDK 17 and Android SDK 36. The default API URL and access key are set in `mobile/lib/core/api_client.dart` and can be overridden.

```powershell
cd mobile
flutter pub get
flutter build apk --release `
  --dart-define=STARLIGHT_API_URL=https://<your-domain> `
  --dart-define=STARLIGHT_APP_KEY=<key>
```

The APK is generated at `build/app/outputs/flutter-apk/app-release.apk`.

**Release signing.** To build a release APK, create your own keystore and `mobile/android/key.properties` file with the file path and passwords. These are excluded from the repository. Keep the key separately, as updates to an installed app require it. See [mobile/README.md](mobile/README.md) and [mobile/IOS_BUILD.md](mobile/IOS_BUILD.md).

**iOS** can only be built on macOS with Xcode. The `mobile/ios` project and icons are ready. A PWA version is available for previewing on iPhone.

**Web / PWA:**

```powershell
cd mobile
flutter build web --release --base-href /app/
```

Deploy the contents of `build/web` to static hosting. Starlight Cloud serves them from `/var/www/starlight/app`.

## Server (Starlight Cloud)

`server/` is the self-hosted API for the mobile app. It uses FastAPI, uvicorn and `yt-dlp` and runs behind Caddy on Debian/VPS. Endpoints cover search, SoundCloud artists and releases, signed streams and artwork, and lyrics. Installation, environment variables and service management are documented in [server/README.md](server/README.md). Telegram channel import is documented in [server/TELEGRAM.md](server/TELEGRAM.md).

The server domain and IP are not included in the repository. `server/Caddyfile` reads the domain from the `STARLIGHT_DOMAIN` environment variable. The `STARLIGHT_APP_KEY` key is stored in `/opt/starlight/.env` on the server.

> **About the mobile app key.** The default value in `mobile/lib/core/api_client.dart` lets official builds work out of the box. It is not a secret: it can be extracted from the APK and only grants access to the public API. Always configure your own key for your server.

## Website

The landing page lives in [`docs/index.html`](docs/index.html) and is automatically published by GitHub Pages at <https://anmuzzz.github.io/starlight-player/>. Local preview

```powershell
python -m http.server 8000 --directory docs
```

## License and Third-Party Components

The project is distributed under the [MIT](LICENSE) license.

| Component | Purpose | License |
|---|---|---|
| [ffmpeg](https://ffmpeg.org/) (gyan.dev essentials build) | Audio conversion to AAC | GPL v3 (text in `windows/lib/ffmpeg-license.txt`); downloaded by script, not tracked in git |
| [yt-dlp](https://github.com/yt-dlp/yt-dlp) | Audio and metadata downloads | Unlicense; downloaded by script, not tracked in git |
| [NAudio](https://github.com/naudio/NAudio) | Audio processing | MIT (`windows/lib/NAudio-license.txt`) |
| [TagLib#](https://github.com/mono/taglib-sharp) | Reading tags and artwork | LGPL-2.1 / MPL-2.0 |
| [Material Icons](https://fonts.google.com/icons) | Icons | Apache 2.0 (`windows/fonts/MaterialIcons-LICENSE.txt`) |
| [Roslyn / Microsoft.Net.Compilers.Toolset](https://github.com/dotnet/roslyn) | C# compiler for the Windows build | MIT; downloaded by script, not tracked in git |

Starlight Player is not affiliated with SoundCloud, YouTube, Apple Music, Telegram or LRCLIB. Service names belong to their respective owners. The app uses public and unofficial interfaces that may change.

## Author

[Anmuzzz](https://github.com/Anmuzzz) · 2026
