"""Starlight Telegram channel index. Stores post metadata only."""
import hashlib
import json
import os
import re
import secrets
import sqlite3
import time
import urllib.request
from contextlib import closing
from pathlib import Path

DB = Path(os.getenv("STARLIGHT_DATA_DIR", "/var/lib/starlight")) / "channels.sqlite3"
BASE = os.getenv("STARLIGHT_PUBLIC_URL", "").rstrip("/")
BOT = os.getenv("STARLIGHT_CHANNEL_BOT_TOKEN", "")
ENDPOINT = "/api/telegram/import"


def connect():
    DB.parent.mkdir(parents=True, exist_ok=True)
    db = sqlite3.connect(DB, timeout=5)
    db.executescript("""
      CREATE TABLE IF NOT EXISTS posts(
        channel INTEGER, post INTEGER, name TEXT, title TEXT, artist TEXT,
        duration INTEGER, filename TEXT, PRIMARY KEY(channel,post));
      CREATE TABLE IF NOT EXISTS tickets(
        digest TEXT PRIMARY KEY, channel INTEGER, expires INTEGER);
      CREATE TABLE IF NOT EXISTS cursor_state(id INTEGER PRIMARY KEY, n INTEGER);
    """)
    return db


def remember(chat, post, message):
    if chat.get("type") != "channel" or not re.fullmatch(r"-100[1-9][0-9]+", str(chat.get("id"))):
        return False
    media = message.get("audio") or message.get("document") or {}
    filename = str(media.get("file_name", ""))[:240]
    if not message.get("audio") and not re.search(r"(?i)\.(mp3|flac|wav|m4a|ogg|opus|aac)$", filename):
        return False
    title = media.get("title") or Path(filename).stem or "Аудио"
    with closing(connect()) as db, db:
        db.execute("INSERT OR REPLACE INTO posts VALUES(?,?,?,?,?,?,?)",
                   (chat["id"], post, chat.get("title","Telegram")[:100],
                    title[:240], media.get("performer","")[:160],
                    int(media.get("duration",0)), filename))
    return True


def digest(code):
    return hashlib.sha256(code.encode()).hexdigest()


def issue(channel):
    code = secrets.token_urlsafe(32)
    with closing(connect()) as db, db:
        db.execute("DELETE FROM tickets WHERE expires<=?", (time.time(),))
        db.execute("INSERT INTO tickets VALUES(?,?,?)", (digest(code), channel, time.time()+600))
    return code


def redeem(code):
    if not re.fullmatch(r"[a-zA-Z0-9_-]{43}",code) or not DB.exists():
        return None
    with closing(connect()) as db, db:
        db.execute("BEGIN IMMEDIATE")
        row = db.execute("SELECT channel FROM tickets WHERE digest=? AND expires>?",
                         (digest(code), time.time())).fetchone()
        if not row:
            return None
        db.execute("DELETE FROM tickets WHERE digest=?", (digest(code),))
        db.row_factory = sqlite3.Row
        rows = db.execute("SELECT post,name,title,artist,duration,filename FROM posts WHERE channel=? ORDER BY post DESC LIMIT 1000",row).fetchall()
        return dict(channel=str(row[0]), items=[dict(r) for r in rows])


def api(method, **params):
    req = urllib.request.Request("https://api.telegram.org/bot"+BOT+"/"+method,
        json.dumps(params).encode(), {"Content-Type":"application/json"})
    with urllib.request.urlopen(req,timeout=45) as response:
        return json.load(response)["result"]


def handle(update):
    msg = update.get("channel_post") or update.get("edited_channel_post")
    if msg:
        remember(msg["chat"],msg["message_id"],msg)
        return
    msg = update.get("message",{})
    if msg.get("chat",{}).get("type")!="private":
        return
    uid = msg["from"]["id"]
    def reply(text):
        api("sendMessage",chat_id=uid,text=text,link_preview_options={"is_disabled":True})
    origin = msg.get("forward_origin",{})
    arg = msg.get("text","").strip()
    if origin.get("type")=="channel":
        chat=origin["chat"]
    elif re.fullmatch(r"/link\s+(?:@[A-Za-z0-9_]{4,32}|-100[1-9][0-9]+)",arg):
        chat=api("getChat",chat_id=arg.split()[1])
    else:
        reply("Добавь бота в канал. Перешли сюда аудиопосты и отправь /link @канал или /link -100… для импорта в Starlight.")
        return
    cid=chat["id"]
    if chat.get("type")!="channel":
        reply("Нужен канал Telegram.")
        return
    try:
        member=api("getChatMember",chat_id=cid,user_id=uid)
        active=api("getChatMember",chat_id=cid,user_id=BOT_ID)
    except OSError:
        reply("Не удалось проверить доступ. Назначь бота администратором канала.")
        return
    if member["status"] not in ("administrator","creator") or active["status"]!="administrator":
        reply("Запрос доступен администраторам канала. Бот тоже должен быть администратором.")
        return
    if origin.get("type")=="channel":
        remember(chat,origin["message_id"],msg)
        reply("Для импорта всех собранных постов отправь /link "+str(cid))
        return
    with closing(connect()) as db:
        count=db.execute("SELECT COUNT(*) FROM posts WHERE channel=?",(cid,)).fetchone()[0]
    if not count:
        reply("Аудиозаписей пока нет. Перешли сюда старые посты с аудио или опубликуй новый.")
        return
    reply("Скопируй следующее сообщение в «Импорт и волна» → «Telegram-канал». Ссылка одноразовая, действует 10 минут. Записей: "+str(min(count,1000)))
    reply(BASE+ENDPOINT+"#"+issue(cid))


def run():
    global BOT_ID
    if not BOT or not re.fullmatch(r"https://[A-Za-z0-9.-]+(?::[0-9]+)?",BASE):
        raise SystemExit("Set STARLIGHT_CHANNEL_BOT_TOKEN and STARLIGHT_PUBLIC_URL")
    BOT_ID=api("getMe")["id"]
    with closing(connect()) as db:
        offset=(db.execute("SELECT n FROM cursor_state WHERE id=1").fetchone() or (0,))[0]
    while True:
        try:
            updates=api("getUpdates",offset=offset,timeout=30,allowed_updates=["message","channel_post","edited_channel_post"])
            for update in updates:
                try:
                    handle(update)
                except urllib.error.HTTPError as error:
                    if error.code not in (400,403):
                        raise
                    print("Telegram rejected update",update["update_id"],error.code,flush=True)
                offset=update["update_id"]+1
                with closing(connect()) as db, db:
                    db.execute("INSERT OR REPLACE INTO cursor_state VALUES(1,?)",(offset,))
        except Exception as error:
            print("Telegram poll failed:",type(error).__name__,getattr(error,"code",""),flush=True)
            time.sleep(5)


if __name__=="__main__":
    try:
        run()
    except Exception as error:
        raise SystemExit("Channel bot failed: "+type(error).__name__) from None
