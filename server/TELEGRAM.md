# Импорт Telegram-канала в Starlight для Windows

Архив обновляет существующий Starlight Cloud на Linux с systemd. Бот хранит в SQLite название канала, номер публикации, название, автора, длительность и имя файла. Он не скачивает аудио. Секрет бота остаётся на сервере.

## Установка на сервере

1. Создай отдельного бота через @BotFather. Не подключай этот же токен к настольному боту или другому процессу getUpdates. Если раньше был настроен webhook, отключи его у прежнего обработчика.
2. Убедись, что сервис starlight-api работает из /opt/starlight и у пользователя starlight есть права записи в /var/lib/starlight. Сверь изменения app.py с версией на сервере. Если есть свои правки, перенеси только блок маршрута в конце файла. Перед заменой сделай резервную копию.
3. Из каталога распакованного архива выполни команды.

~~~sh
sudo cp -n /opt/starlight/app.py /opt/starlight/app.py.before-telegram
sudo install -m 644 channel_bot.py app.py /opt/starlight/
sudo install -m 644 starlight-channel.service /etc/systemd/system/
sudo touch /etc/starlight-channel.env
sudo chmod 600 /etc/starlight-channel.env
sudoedit /etc/starlight-channel.env
~~~

В файле укажи домен своего Starlight Cloud без пути и токен. Не публикуй файл в GitHub.

~~~ini
STARLIGHT_CHANNEL_BOT_TOKEN=ЗАМЕНИ_ТОКЕНОМ
STARLIGHT_PUBLIC_URL=https://music.example.org
STARLIGHT_DATA_DIR=/var/lib/starlight
~~~

API и бот должны использовать один STARLIGHT_DATA_DIR. Если меняешь путь, обнови ReadWritePaths в службе. Нужен HTTPS с проксированием POST /api/telegram/import в FastAPI. Штатный Caddyfile уже проксирует /api/*. Не записывай заголовки Authorization в логи.

~~~sh
sudo systemctl daemon-reload
sudo systemctl restart starlight-api
sudo systemctl enable --now starlight-channel
sudo systemctl status starlight-channel starlight-api
~~~

## Импорт

1. Назначь серверного бота администратором своего канала. Права на публикацию, удаление и редактирование сообщений ему не нужны.
2. Новые аудиопосты и документы MP3, FLAC, WAV, M4A, OGG, OPUS, AAC индексируются автоматически. Bot API не выдаёт архив канала. Если пересылка разрешена, перешли исходные старые посты в личку боту с сохранением источника.
3. Отправь боту в личку /link @имя_канала. Для закрытого канала используй /link -1001234567890 со своим ID. Бот подсказывает ID при пересылке. Доступ получают только администраторы этого канала.
4. Скопируй всё сообщение со ссылкой, включая часть после #. Не публикуй её. В Windows открой «Импорт и волна» → «Telegram-канал». Вставь ссылку и нажми «Импортировать канал». Ссылка действует 10 минут, один раз.
5. Для обновления получи новую ссылку. Импортируются последние 1000 аудиопостов. Совпадающие локальные файлы из медиатеки воспроизводятся в плеере. Для остальных записей нажатие копирует ссылку на публикацию. Вставь её в Telegram под аккаунтом с доступом к каналу. Удалённые посты автоматически не очищаются.

Для проверки без Telegram запусти python test_channel.py в окружении Starlight Cloud с установленными FastAPI и httpx. Ошибка 409 в журнале бота обычно означает второй процесс с тем же токеном или активный webhook.
