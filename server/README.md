# Starlight Cloud

Личный API для мобильной версии Starlight Player (Debian 13, 1 vCPU, 1 ГБ RAM). Обслуживает поиск, метаданные, аудиопоток, обложки и текст песен для приложения Android / iOS / Web.

Публичный адрес в этом репозитории не указан: он задаётся вашим доменом (см. раздел «Развёртывание»).

## Что делает сервер

- `GET /api/health` — статус и версия API (без ключа).
- `GET /api/search?q=...&limit=14&source=youtube|soundcloud` — поиск треков в YouTube через `yt-dlp` или в SoundCloud через публичный API. В ответе всегда есть блок `artists` с исполнителями SoundCloud; точное совпадение выбирается с учётом подтверждения и числа подписчиков (нужен заголовок `X-Starlight-Key`).
- `GET /api/soundcloud/artists/{id}` — профиль артиста SoundCloud: треки, альбомы/релизы, плейлисты и перезаливы. Для официальных артистов с закрытыми коллекциями API используется резервный разбор страниц через `yt-dlp`; детали треков подтягиваются пакетно.
- `GET /api/soundcloud/playlists/{id}` — релиз/плейлист и полный доступный трек-лист. Заглушки треков из API дополняются через пакетный запрос; регионально заблокированные композиции не попадают в список.
- `GET /api/stream/{audioId}?sig=...` — аудио `m4a` с поддержкой HTTP Range. `audioId` — YouTube ID или `sc_<числовой id>` для SoundCloud. При первом обращении трек скачивается и конвертируется в AAC, затем кэшируется. Ссылка подписана HMAC.
- `GET /api/cover/{youtubeId}?sig=...` — обложка с кэшированием.
- `GET /api/image?u=...&sig=...` — подписанный прокси изображений SoundCloud (аватары, обложки), с кэшированием и списком разрешённых CDN.
- `GET /api/lyrics?title=...&artist=...&duration=...` — синхронизированный или обычный текст из LRCLIB (нужен ключ).
- `/` — страница проекта с кнопками Android APK и веб-версии.
- `/app/` — Flutter Web / PWA с тем же API.
- `/download/starlight.apk` — собранный Android APK.

## Ключи и секреты

- `STARLIGHT_APP_KEY` — общий ключ доступа к API. На сервере он хранится только в `/opt/starlight/.env`. В мобильном приложении этот ключ прописан как значение по умолчанию (`mobile/lib/core/api_client.dart`) — он не является секретом и легко извлекается из APK, поэтому не даёт доступа к чему-либо, кроме публичного API. Если вы разворачиваете собственный сервер, обязательно задайте свой ключ и пересоберите приложение с `--dart-define=STARLIGHT_APP_KEY=<ключ>`.
- `STARLIGHT_CHANNEL_BOT_TOKEN`, `STARLIGHT_PUBLIC_URL`, `STARLIGHT_DATA_DIR` — настройки Telegram-бота индексации канала, хранятся в `/etc/starlight-channel.env` (см. [TELEGRAM.md](TELEGRAM.md)).
- Аудио и обложки защищены подписанными ссылками, поэтому работают в HTML-аудио и на iOS без передачи заголовков. `client_id` SoundCloud извлекается из сайта автоматически, кэшируется в памяти и обновляется при ошибке авторизации; в коде он не захардкожен.
- Файлы `.env`, `key.properties`, `*.jks` в репозиторий не коммитятся.

## Развёртывание

Пример для Debian 13 с systemd, Caddy (HTTPS Let's Encrypt), FastAPI/uvicorn, `yt-dlp`, `ffmpeg` и node.

1. Создайте системного пользователя `starlight` и каталоги:

   ```sh
   sudo useradd --system --home /var/lib/starlight --shell /usr/sbin/nologin starlight
   sudo mkdir -p /opt/starlight /var/lib/starlight/audio /var/lib/starlight/covers /var/www/starlight
   sudo chown -R starlight:starlight /opt/starlight /var/lib/starlight /var/www/starlight
   ```

2. Скопируйте `app.py`, `channel_bot.py`, юниты и `Caddyfile` в `/opt/starlight` и `/etc/systemd/system`, создайте виртуальное окружение и установите зависимости из `requirements.txt`.

3. Создайте `/opt/starlight/.env` (права `600`, владелец `root`):

   ```ini
   STARLIGHT_APP_KEY=замените_на_длинный_случайный_ключ
   ```

4. В `/etc/systemd/system/starlight-api.service` при необходимости поправьте пути, затем:

   ```sh
   sudo systemctl daemon-reload
   sudo systemctl enable --now starlight-api
   ```

5. Caddy: укажите домен в переменной окружения `STARLIGHT_DOMAIN` (или впишите его первой строкой `Caddyfile` вместо `{$STARLIGHT_DOMAIN}`), скопируйте файл в `/etc/caddy/Caddyfile` и перезапустите `caddy`. Caddy сам выпустит сертификат Let's Encrypt и будет проксировать `/api/*` на `127.0.0.1:8787`, а статику отдавать из `/var/www/starlight`.

6. Проверка: `curl https://<ваш-домен>/api/health`.

## Службы и файлы

| Что | Где |
|---|---|
| Код API | `/opt/starlight/app.py` |
| Виртуальное окружение | `/opt/starlight/.venv` |
| Переменные окружения | `/opt/starlight/.env` (600, root) |
| systemd-юнит | `/etc/systemd/system/starlight-api.service` |
| Caddy | `/etc/caddy/Caddyfile`, служба `caddy` |
| Кэш аудио и обложек | `/var/lib/starlight/audio`, `/var/lib/starlight/covers` |
| Статика | `/var/www/starlight` |
| APK | `/var/www/starlight/download/starlight.apk` |
| PWA | `/var/www/starlight/app` |

Пользователь API — системный `starlight`; uvicorn слушает только `127.0.0.1:8787`, наружу его публикует Caddy. Кэш аудио ограничен 2,2 ГБ и чистится по времени изменения.

## Управление

```bash
systemctl status starlight-api caddy
journalctl -u starlight-api -n 80 --no-pager
systemctl restart starlight-api
caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
```

Обновление API: заменить `/opt/starlight/app.py`, затем `systemctl restart starlight-api`.
Обновление PWA: собрать `flutter build web --release --base-href /app/` и распаковать содержимое `build/web` в `/var/www/starlight/app`.
Обновление APK: загрузить новый APK в `/var/www/starlight/download/starlight.apk`.

## Ограничения

- Один процесс, без горизонтального масштабирования и очереди задач. При нескольких одновременных загрузках поиск/поток могут отвечать медленнее. Метаданные артистов и релизов кэшируются в памяти на 10 минут.
- YouTube может периодически требовать обновления `yt-dlp`; обновление: `/opt/starlight/.venv/bin/pip install -U "yt-dlp[default]"` и перезапуск службы.
- SoundCloud API неофициальный и может менять ограничения. Часть треков лейблов отдаётся только 30-секундными фрагментами, а регионально заблокированные треки недоступны для потока. Приложение помечает фрагменты и показывает только доступные для воспроизведения треки.
- Нет публичной регистрации, облачной синхронизации и пользовательских плейлистов на сервере: медиатека мобильного приложения хранится локально.
- Для постоянного продукта лучше подключить свой домен и пересобрать приложение с новым `STARLIGHT_API_URL`.
