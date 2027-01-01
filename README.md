# Starlight Player

[![License: MIT](https://img.shields.io/badge/License-MIT-a78bfa.svg)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/Windows-10%2F11%20x64-67e8f9.svg)](#windows)
[![Platform: Android](https://img.shields.io/badge/Android-7%2B-f0abfc.svg)](#android)
[![Release](https://img.shields.io/github/v/release/Anmuzzz/starlight-player?label=release&color=success)](https://github.com/Anmuzzz/starlight-player/releases)

**Starlight Player** — бесплатный музыкальный плеер с открытым исходным кодом для Windows и Android. Интерфейс перекрашивается под обложку текущего трека, текст песни синхронизируется и подсвечивается в такт, а поиск работает по SoundCloud, YouTube, плейлистам и каталогу альбомов Apple Music. Без рекламы и подписок.

🌐 **Сайт проекта:** <https://anmuzzz.github.io/starlight-player/>  
⬇️ **Скачать:** [GitHub Releases](https://github.com/Anmuzzz/starlight-player/releases) (Windows `.zip`, Android `.apk` и `.aab`)

![Starlight Player для Windows](docs/img/windows-home.png)

## Скачать

| Платформа | Файл | Версия | Примечание |
|---|---|---|---|
| Windows 10/11 (x64) | [Starlight-Player-2.0.0-Setup.exe](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-2.0.0-Setup.exe) | 2.0.0 | **Установщик** (52 МБ): ярлыки, деинсталлятор в «Программах и компонентах», без прав администратора |
| Windows 10/11 (x64) | [Starlight-Player-2.0.0-win64.zip](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-2.0.0-win64.zip) | 2.0.0 | Портативная сборка, распакуй и запусти `Starlight Player.exe` |
| Android 7+ | [Starlight-Player-1.2.0-android.apk](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-1.2.0-android.apk) | 1.2.0 | APK для установки вручную |
| Android (Google Play) | [Starlight-Player-1.2.0-android.aab](https://github.com/Anmuzzz/starlight-player/releases/download/v2.0.0/Starlight-Player-1.2.0-android.aab) | 1.2.0 | Android App Bundle |

Сборки не подписаны сертификатами Microsoft и Google Play, поэтому SmartScreen / Android могут попросить подтверждение — это обычная практика для открытых проектов. В Windows-архив уже входят `ffmpeg.exe` и `yt-dlp.exe`, ничего дополнительно скачивать не нужно.

## Возможности

- **Адаптивная тема по обложке.** Из текущей обложки извлекается доминирующая палитра, и весь интерфейс — фон с градиентом и мягкими цветными пятнами, акценты, кнопки, карточки, стеклянные панели и полноэкранный экран «Сейчас играет» — плавно перекрашивается под трек. Без обложки используется спокойная фиолетовая тема.
- **Синхронизированный текст.** Текст ищется в LRCLIB и подсвечивается по мере воспроизведения с автопрокруткой. Поддерживаются обычный текст, `.lrc` и `.vtt`: встроенные теги, файлы рядом с треком и ручная загрузка. Для «грязных» названий с YouTube/SoundCloud поиск очищает название и уточняет совпадение по длительности.
- **Поиск.** SoundCloud, YouTube, пользовательские плейлисты SoundCloud и видео. Выдача не закрывается при запуске трека или добавлении в избранное.
- **Альбомы, EP и исполнители.** Источник «Альбомы» использует каталог Apple Music, показывает подходящих авторов, их релизы и трек-листы. Со страницы артиста можно открыть альбом и вернуться обратно. У SoundCloud-артистов доступны аватары, подписчики, релизы, перезаливы и треки.
- **Медиатека.** Треки, избранное, пользовательские плейлисты, очередь и история прослушивания. В Windows — несколько локальных аккаунтов и перенос медиатеки архивом `.starlight` (треки, плейлисты, избранное, история, статистика, настройки, локальные файлы и обложки).
- **Статистика.** Время за сегодня, 7 дней, 30 дней и за всё время; график по дням; топ треков и исполнителей; количество прослушиваний и пропусков.
- **«Моя волна».** Персональный поток, который стартует от текущего трека, случайного любимого или недавнего из истории и продолжает подбирать рекомендации через YouTube Mix.
- **Импорт музыки.** Плейлисты YouTube/SoundCloud по ссылке и текстовый список «Исполнитель — Название». `yt-dlp` вызывается с тайм-аутами: зависшая загрузка не оставляет плеер в состоянии «Готовим трек…» навсегда.
- **Telegram-бот (Windows).** Подключается по токену от @BotFather, принимает аудиофайлы, ссылки и списки треков из личных сообщений и каналов, где он администратор. Токен хранится в зашифрованном виде (Windows DPAPI). Команды `/wave`, `/stats`, `/help`.
- **Воспроизведение без рекламы.** Аудио загружается через `yt-dlp` и играет нативно через WPF MediaElement в Windows-версии и через собственный сервер Starlight Cloud — в мобильной. Для 30-секундных фрагментов SoundCloud можно автоматически включить полную версию с YouTube.
- **Анимации и горячие клавиши.** Плавное появление полноэкранного плеера, «дыхание» фонового свечения, выезд панелей, тонкие скруглённые скроллбары. `Ctrl+K` — поиск, `Ctrl+L` — лайк текущего трека, `Space` — плей/пауза, `Esc` — закрыть полноэкранный плеер, очередь или диалог.

### Скриншоты

| Windows | Android |
|---|---|
| ![Поиск: исполнители и альбомы](docs/img/windows-albums.png) | ![Сейчас играет](docs/img/mobile-now-playing.png) |
| ![Страница альбома](docs/img/windows-album.png) | ![Текст песни](docs/img/mobile-lyrics.png) |

Больше экранов — на [сайте проекта](https://anmuzzz.github.io/starlight-player/#screenshots).

## Из чего состоит репозиторий

```
starlight-player/
├── windows/   # Starlight Player для Windows — C#, WPF, .NET Framework 4.8
├── mobile/    # Flutter-приложение для Android, iOS и Web/PWA
├── server/    # Starlight Cloud — API на FastAPI для мобильной версии
├── scripts/   # fetch-tools.ps1 — скачивание бинарников; build-installer.ps1 — сборка установщика
├── installer/ # StarlightPlayer.iss — скрипт установщика для Inno Setup
├── docs/      # сайт-лендинг для GitHub Pages
├── LICENSE    # MIT
└── README.md
```

Тяжёлые сторонние бинарники (`ffmpeg.exe` ~100 МБ, `yt-dlp.exe` ~23 МБ, компилятор Roslyn ~36 МБ), артефакты сборок и ключи подписи в git **не хранятся** — они перечислены в [`.gitignore`](.gitignore). Готовые сборки лежат в [Releases](https://github.com/Anmuzzz/starlight-player/releases).

## Windows

Требуется Windows 10/11 (x64) и .NET Framework 4.8. Visual Studio не нужен: используется Roslyn `csc.exe`.

```powershell
# 1. Скачать ffmpeg, yt-dlp и компилятор Roslyn (один раз; ~160 МБ)
powershell -ExecutionPolicy Bypass -File .\scripts\fetch-tools.ps1

# 2. Собрать из исходников
.\windows\build.ps1
```

Результат — `windows\bin\Starlight Player.exe` вместе с `bin\lib`, `bin\fonts` и `bin\ui.xaml`. Архив для распространения — всё содержимое `windows\bin`.

### Установщик Windows

Готовый установщик `Starlight-Player-2.0.0-Setup.exe` собирается [Inno Setup 6](https://jrsoftware.org/isdl.php) из уже собранного `windows\bin`:

```powershell
winget install JRSoftware.InnoSetup      # один раз
.\scripts\build-installer.ps1            # результат: dist\Starlight-Player-2.0.0-Setup.exe
```

Установщик ставит плеер для текущего пользователя в `%LOCALAPPDATA%\Programs\Starlight Player` (права администратора не нужны), создаёт ярлыки в «Пуск» и на рабочем столе, добавляет программу в «Программы и компоненты» и кладёт рядом деинсталлятор. Пользовательские данные в `%LOCALAPPDATA%\StarlightNative` при удалении сохраняются. Скрипт установщика — [`installer/StarlightPlayer.iss`](installer/StarlightPlayer.iss).

В папке `windows\` лежат исходники: `Starlight.cs` (точка входа), `MainViewModel*.cs` (логика), `Catalog.cs` (каталог альбомов), `LyricsService.cs`, `YtDlp.cs`, `SoundTools.cs`, `TelegramBotService.cs`, `ThemePalette.cs`, `AccountStore.cs`, XAML-разметка и скриншоты.

## Android / iOS / Web (Flutter)

Нужны Flutter 3.50.4, JDK 17 и Android SDK 36. API-адрес и ключ доступа по умолчанию заданы в `mobile/lib/core/api_client.dart`, при необходимости переопределяются:

```powershell
cd mobile
flutter pub get
flutter build apk --release `
  --dart-define=STARLIGHT_API_URL=https://<ваш-домен> `
  --dart-define=STARLIGHT_APP_KEY=<ключ>
```

APK появится в `build/app/outputs/flutter-apk/app-release.apk`.

**Подпись релиза.** Для сборки release-APK создайте собственный keystore и файл `mobile/android/key.properties` (путь к файлу и пароли). В репозиторий он не входит — храните ключ отдельно, без него нельзя выпускать обновления для уже установленного приложения. Подробнее — в [mobile/README.md](mobile/README.md) и [mobile/IOS_BUILD.md](mobile/IOS_BUILD.md).

**iOS** собирается только на macOS с Xcode; проект `mobile/ios` и иконки готовы. Для предпросмотра на iPhone доступна PWA-версия.

**Web / PWA:**

```powershell
cd mobile
flutter build web --release --base-href /app/
```

Готовое содержимое `build/web` раскладывается на статический хостинг (в Starlight Cloud — в `/var/www/starlight/app`).

## Сервер (Starlight Cloud)

`server/` — личный API для мобильного приложения: FastAPI + uvicorn + `yt-dlp`, разворачивается на Debian/VPS за Caddy. Эндпоинты: поиск, артисты и релизы SoundCloud, подписанные потоки и обложки, тексты песен. Установка, переменные окружения и управление службами описаны в [server/README.md](server/README.md), импорт Telegram-канала — в [server/TELEGRAM.md](server/TELEGRAM.md).

Домен и IP сервера в репозитории не указаны: `server/Caddyfile` берёт домен из переменной окружения `STARLIGHT_DOMAIN`. Ключ `STARLIGHT_APP_KEY` хранится только в `/opt/starlight/.env` на сервере.

> **О ключе в мобильном приложении.** Значение по умолчанию в `mobile/lib/core/api_client.dart` нужно, чтобы официальная сборка работала «из коробки». Оно не является секретом: его можно извлечь из APK, и он даёт доступ только к публичному API. Для собственного сервера обязательно задайте свой ключ.

## Сайт

Лендинг лежит в [`docs/index.html`](docs/index.html) и автоматически публикуется GitHub Pages: <https://anmuzzz.github.io/starlight-player/>. Локальный предпросмотр:

```powershell
python -m http.server 8000 --directory docs
```

## Лицензия и сторонние компоненты

Код проекта распространяется по лицензии [MIT](LICENSE).

| Компонент | Назначение | Лицензия |
|---|---|---|
| [ffmpeg](https://ffmpeg.org/) (сборка gyan.dev essentials) | Конвертация аудио в AAC | GPL v3 (текст — `windows/lib/ffmpeg-license.txt`); в git не входит, скачивается скриптом |
| [yt-dlp](https://github.com/yt-dlp/yt-dlp) | Загрузка аудио и метаданных | Unlicense; в git не входит, скачивается скриптом |
| [NAudio](https://github.com/naudio/NAudio) | Работа с аудио | MIT (`windows/lib/NAudio-license.txt`) |
| [TagLib#](https://github.com/mono/taglib-sharp) | Чтение тегов и обложек | LGPL-2.1 / MPL-2.0 |
| [Material Icons](https://fonts.google.com/icons) | Иконки | Apache 2.0 (`windows/fonts/MaterialIcons-LICENSE.txt`) |
| [Roslyn / Microsoft.Net.Compilers.Toolset](https://github.com/dotnet/roslyn) | Компилятор C# для сборки Windows-версии | MIT; в git не входит, скачивается скриптом |

Starlight Player не связан с SoundCloud, YouTube, Apple Music, Telegram или LRCLIB. Названия сервисов принадлежат их владельцам; приложение использует публичные и неофициальные интерфейсы, которые могут меняться.

## Автор

[Anmuzzz](https://github.com/Anmuzzz) · 2026
