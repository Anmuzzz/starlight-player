"""Starlight Cloud API — search, cached audio streaming, covers and lyrics."""
from __future__ import annotations

import asyncio
import base64
import hashlib
import hmac
import json
import mimetypes
import os
import re
import shutil
import time
import uuid
from pathlib import Path
from typing import Optional
from urllib.parse import quote, urljoin, urlsplit, unquote_to_bytes

import httpx
from fastapi import Depends, FastAPI, Header, HTTPException, Query, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import FileResponse, Response, StreamingResponse

VERSION = "1.1.0"
APP_KEY = os.environ.get("STARLIGHT_APP_KEY", "")
DATA_DIR = Path(os.environ.get("STARLIGHT_DATA_DIR", "/var/lib/starlight"))
AUDIO_DIR = DATA_DIR / "audio"
COVER_DIR = DATA_DIR / "covers"
TMP_DIR = DATA_DIR / "tmp"
YTDLP = os.environ.get("STARLIGHT_YTDLP", "/opt/starlight/.venv/bin/yt-dlp")
FFMPEG = os.environ.get("STARLIGHT_FFMPEG", "/usr/bin/ffmpeg")
NODE = os.environ.get("STARLIGHT_NODE", "/usr/bin/node")
MAX_AUDIO_CACHE_MB = int(os.environ.get("STARLIGHT_MAX_CACHE_MB", "2500"))
MAX_SEARCH_RESULTS = 15
SEARCH_TTL = 600
SOUNDCLOUD_API = "https://api-v2.soundcloud.com"
SOUNDCLOUD_HOME = "https://soundcloud.com/"
SOUNDCLOUD_UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36"
SOUNDCLOUD_CACHE_TTL = 600
SOUNDCLOUD_TRACK_ID = re.compile(r"^sc_(\d+)$")
SOUNDCLOUD_ARTIST_LIMIT = 30
SOUNDCLOUD_RELEASES_LIMIT = 12
SOUNDCLOUD_REPOSTS_LIMIT = 18

for directory in (AUDIO_DIR, COVER_DIR, TMP_DIR):
    directory.mkdir(parents=True, exist_ok=True)

app = FastAPI(title="Starlight Cloud", version=VERSION, docs_url=None, redoc_url=None, openapi_url=None)
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["GET", "HEAD", "OPTIONS"],
    allow_headers=["*"],
)

SEARCH_CACHE: dict[str, tuple[float, list[dict]]] = {}
LYRICS_CACHE: dict[str, tuple[float, dict]] = {}
SOUNDCLOUD_CACHE: dict[str, tuple[float, object]] = {}
LOCKS: dict[str, asyncio.Lock] = {}
LOCKS_GUARD = asyncio.Lock()
SEARCH_SEM = asyncio.Semaphore(2)
DOWNLOAD_SEM = asyncio.Semaphore(2)
SOUNDCLOUD_META_SEM = asyncio.Semaphore(2)
SOUNDCLOUD_DETAIL_SEM = asyncio.Semaphore(4)
SOUNDCLOUD_CLIENT_ID = ""
SOUNDCLOUD_CLIENT_EXPIRES = 0.0
SOUNDCLOUD_CLIENT_LOCK = asyncio.Lock()
VIDEO_ID = re.compile(r"^[A-Za-z0-9_-]{11}$")
COVER_HOSTS = {
    "i.ytimg.com",
    "img.youtube.com",
    "i1.sndcdn.com",
    "i2.sndcdn.com",
    "i3.sndcdn.com",
    "is1-ssl.mzstatic.com",
    "is2-ssl.mzstatic.com",
    "is3-ssl.mzstatic.com",
}


def sign(kind: str, value: str) -> str:
    return hmac.new(APP_KEY.encode("utf-8"), f"{kind}:{value}".encode("utf-8"), hashlib.sha256).hexdigest()[:32]


def stream_path(video_id: str) -> str:
    return f"/api/stream/{video_id}?sig={sign('stream', video_id)}"


def cover_path(video_id: str) -> str:
    return f"/api/cover/{video_id}?sig={sign('cover', video_id)}"


def require_app_key(x_starlight_key: Optional[str] = Header(default=None, alias="X-Starlight-Key")) -> None:
    if not APP_KEY:
        raise HTTPException(status_code=503, detail="Server is not configured")
    if not x_starlight_key or not hmac.compare_digest(x_starlight_key, APP_KEY):
        raise HTTPException(status_code=401, detail="Invalid Starlight app key")


async def get_lock(key: str) -> asyncio.Lock:
    async with LOCKS_GUARD:
        lock = LOCKS.get(key)
        if lock is None:
            lock = asyncio.Lock()
            LOCKS[key] = lock
        return lock


async def run_command(args: list[str], timeout: int) -> tuple[int, str, str]:
    env = os.environ.copy()
    env["PATH"] = "/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin"
    proc = await asyncio.create_subprocess_exec(*args, stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.PIPE, env=env)
    try:
        stdout, stderr = await asyncio.wait_for(proc.communicate(), timeout=timeout)
    except asyncio.TimeoutError:
        try:
            proc.kill()
        except ProcessLookupError:
            pass
        await proc.wait()
        raise HTTPException(status_code=504, detail="Music service timed out")
    return proc.returncode or 0, stdout.decode("utf-8", "replace"), stderr.decode("utf-8", "replace")


def clean_title(value: str) -> str:
    value = re.sub(
        r"\s*[\(\[\{][^\)\]\}]*(?:official|video|audio|lyric|visuali[sz]er|remaster(?:ed)?|explicit|hd|hq|4k|mv|clip)[^\)\]\}]*[\)\]\}]",
        "",
        value,
        flags=re.I,
    )
    value = re.sub(r"\s*[\(\[\{]\s*(?:feat\.?|ft\.?|with)\s+[^\)\]\}]*[\)\]\}]", "", value, flags=re.I)
    value = re.sub(r"\s+(?:feat\.?|ft\.?)\s+.*$", "", value, flags=re.I)
    value = re.sub(r"\s*\|\s*(?:official|music\s+video|audio|lyric|visuali[sz]er).*$", "", value, flags=re.I)
    value = re.sub(r"\s+", " ", value).strip(" -–—|")
    return value


def normalize_track(raw_title: str, channel: str) -> tuple[str, str]:
    raw_title = (raw_title or "").strip()
    channel = (channel or "").strip()
    topic = bool(re.search(r"\s-\sTopic$", channel, flags=re.I))
    clean_channel = re.sub(r"\s-\sTopic$", "", channel, flags=re.I)
    clean_channel = re.sub(r"\s*VEVO$", "", clean_channel, flags=re.I).strip()
    if topic and clean_channel:
        return clean_title(raw_title) or raw_title, clean_channel
    match = re.match(r"^(.{1,80}?)\s[-–—]\s(.+)$", raw_title)
    if match:
        left, right = match.group(1).strip(), match.group(2).strip()
        song = clean_title(right) or right
        artist = re.sub(r"\s*VEVO$", "", left, flags=re.I).strip()
        if artist:
            return song, artist
    artist = clean_channel or "YouTube"
    return clean_title(raw_title) or raw_title, artist


def safe_int(value: object, default: int = 0) -> int:
    try:
        return int(value)  # type: ignore[arg-type]
    except (TypeError, ValueError):
        return default


def proxied_image(url: object, size: str = "t500x500") -> str:
    value = str(url or "").strip()
    if not value:
        return ""
    if value.startswith("http://"):
        value = "https://" + value[7:]
    if "-large." in value:
        value = value.replace("-large.", f"-{size}.")
    token = base64.urlsafe_b64encode(value.encode("utf-8")).decode("ascii").rstrip("=")
    return f"/api/image?u={token}&sig={sign('image', token)}"


def name_key(value: object) -> str:
    return re.sub(r"[\W_]+", "", str(value or "").casefold(), flags=re.UNICODE)


def normalize_soundcloud_user(raw: object) -> Optional[dict]:
    if not isinstance(raw, dict) or raw.get("id") is None:
        return None
    username = str(raw.get("username") or "").strip()
    full_name = str(raw.get("full_name") or "").strip()
    badges = raw.get("badges") if isinstance(raw.get("badges"), dict) else {}
    return {
        "id": str(raw.get("id")),
        "name": username or full_name or "SoundCloud",
        "username": username,
        "full_name": full_name,
        "avatar": proxied_image(raw.get("avatar_url")),
        "followers": safe_int(raw.get("followers_count")),
        "track_count": safe_int(raw.get("track_count")),
        "playlist_count": safe_int(raw.get("playlist_count")),
        "reposts_count": safe_int(raw.get("reposts_count")),
        "verified": bool(raw.get("verified") or badges.get("verified")),
        "city": str(raw.get("city") or "").strip(),
        "country": str(raw.get("country_code") or "").strip(),
        "description": str(raw.get("description") or "").strip()[:2000],
        "source": "soundcloud",
    }


def soundcloud_user_matches(query: str, user: dict) -> bool:
    key = name_key(query)
    if not key:
        return False
    names = {name_key(user.get("name")), name_key(user.get("username"))}
    return key in names


def normalize_soundcloud_track(raw: object, uploader: Optional[dict] = None) -> Optional[dict]:
    if not isinstance(raw, dict):
        return None
    if raw.get("kind") and raw.get("kind") != "track":
        return None
    raw_id = raw.get("id")
    if raw_id is None:
        return None
    if raw.get("streamable") is False or str(raw.get("policy") or "").upper() == "BLOCK":
        return None
    title = str(raw.get("title") or "").strip()
    if not title:
        return None
    user = raw.get("user") if isinstance(raw.get("user"), dict) else {}
    if not user and isinstance(uploader, dict):
        user = uploader
    publisher = raw.get("publisher_metadata") if isinstance(raw.get("publisher_metadata"), dict) else {}
    artist = str(user.get("username") or user.get("full_name") or publisher.get("artist") or "SoundCloud").strip()
    duration_ms = safe_int(raw.get("duration"))
    full_ms = safe_int(raw.get("full_duration")) or duration_ms
    playable_ms = duration_ms or full_ms
    preview = str(raw.get("policy") or "").upper() == "SNIP" or (full_ms > playable_ms + 2000 > 0)
    artwork = raw.get("artwork_url") or user.get("avatar_url")
    audio_id = f"sc_{raw_id}"
    artist_id = str(user.get("id") or raw.get("user_id") or "")
    return {
        "id": audio_id,
        "source": "soundcloud",
        "title": title,
        "artist": artist,
        "artist_id": artist_id,
        "duration": int(round(playable_ms / 1000)),
        "cover": proxied_image(artwork),
        "stream": stream_path(audio_id),
        "url": str(raw.get("permalink_url") or ""),
        "preview": preview,
    }


def normalize_soundcloud_playlist(raw: object, include_tracks: bool = False) -> Optional[dict]:
    if not isinstance(raw, dict) or raw.get("id") is None:
        return None
    user = raw.get("user") if isinstance(raw.get("user"), dict) else {}
    tracks_raw = raw.get("tracks") if isinstance(raw.get("tracks"), list) else []
    tracks: list[dict] = []
    if include_tracks:
        for item in tracks_raw:
            normalized = normalize_soundcloud_track(item)
            if normalized is not None:
                tracks.append(normalized)
    is_album = bool(raw.get("is_album")) or str(raw.get("set_type") or "").lower() in {"album", "ep", "single"}
    release_date = str(raw.get("release_date") or raw.get("display_date") or "")
    return {
        "id": str(raw.get("id")),
        "title": str(raw.get("title") or "Без названия").strip(),
        "artist": str(user.get("username") or user.get("full_name") or "SoundCloud").strip(),
        "artist_id": str(user.get("id") or raw.get("user_id") or ""),
        "cover": proxied_image(raw.get("artwork_url") or user.get("avatar_url")),
        "track_count": safe_int(raw.get("track_count"), len(tracks_raw)),
        "duration": int(round(safe_int(raw.get("duration")) / 1000)),
        "kind": "album" if is_album else "playlist",
        "is_album": is_album,
        "release_date": release_date,
        "label": str(raw.get("label_name") or "").strip(),
        "url": str(raw.get("permalink_url") or ""),
        "tracks": tracks,
    }


def normalize_soundcloud_repost(raw: object) -> Optional[dict]:
    if not isinstance(raw, dict):
        return None
    reposted_at = str(raw.get("created_at") or "")
    track_raw = raw.get("track")
    if isinstance(track_raw, dict):
        track = normalize_soundcloud_track(track_raw)
        if track is not None:
            return {"type": "track", "track": track, "reposted_at": reposted_at}
    playlist_raw = raw.get("playlist")
    if isinstance(playlist_raw, dict):
        playlist = normalize_soundcloud_playlist(playlist_raw)
        if playlist is not None:
            return {"type": "playlist", "playlist": playlist, "reposted_at": reposted_at}
    return None


async def soundcloud_client_id(force: bool = False) -> str:
    global SOUNDCLOUD_CLIENT_ID, SOUNDCLOUD_CLIENT_EXPIRES
    if not force and SOUNDCLOUD_CLIENT_ID and time.time() < SOUNDCLOUD_CLIENT_EXPIRES:
        return SOUNDCLOUD_CLIENT_ID
    async with SOUNDCLOUD_CLIENT_LOCK:
        if not force and SOUNDCLOUD_CLIENT_ID and time.time() < SOUNDCLOUD_CLIENT_EXPIRES:
            return SOUNDCLOUD_CLIENT_ID
        found = ""
        try:
            async with httpx.AsyncClient(timeout=20, follow_redirects=True, headers={"User-Agent": SOUNDCLOUD_UA}) as client:
                home = await client.get(SOUNDCLOUD_HOME)
                if home.status_code == 200:
                    scripts = re.findall(r'<script[^>]+src="([^"]+\.js[^"]*)"', home.text)
                    for src in scripts[:14]:
                        script_url = urljoin(SOUNDCLOUD_HOME, src)
                        try:
                            script = await client.get(script_url)
                        except httpx.HTTPError:
                            continue
                        match = re.search(r'client_id\s*[:=]\s*["\']([A-Za-z0-9_-]{20,80})["\']', script.text)
                        if match:
                            found = match.group(1)
                            break
                    if not found:
                        match = re.search(r'client_id\s*[:=]\s*["\']([A-Za-z0-9_-]{20,80})["\']', home.text)
                        if match:
                            found = match.group(1)
        except httpx.HTTPError as error:
            print(f"SoundCloud client bootstrap failed: {type(error).__name__}", flush=True)
            raise HTTPException(status_code=503, detail="SoundCloud is unavailable right now")
        if not found:
            raise HTTPException(status_code=503, detail="SoundCloud is unavailable right now")
        SOUNDCLOUD_CLIENT_ID = found
        SOUNDCLOUD_CLIENT_EXPIRES = time.time() + 6 * 3600
        return found


async def soundcloud_get(path: str, params: Optional[dict] = None, timeout: float = 25.0) -> object:
    query = dict(params or {})
    refresh_client = False
    for attempt in range(2):
        client_id = await soundcloud_client_id(force=refresh_client)
        query["client_id"] = client_id
        try:
            async with httpx.AsyncClient(timeout=timeout, follow_redirects=True, headers={"User-Agent": SOUNDCLOUD_UA, "Accept": "application/json"}) as client:
                response = await client.get(SOUNDCLOUD_API + path, params=query)
        except httpx.HTTPError as error:
            print(f"SoundCloud request failed ({path}): {type(error).__name__}", flush=True)
            raise HTTPException(status_code=502, detail="SoundCloud is unavailable right now")
        if response.status_code in (401, 403) and attempt == 0:
            refresh_client = True
            continue
        if response.status_code == 429:
            if attempt == 0:
                await asyncio.sleep(0.8)
                continue
            raise HTTPException(status_code=503, detail="SoundCloud is rate limiting requests. Try again in a minute.")
        if response.status_code == 404:
            raise HTTPException(status_code=404, detail="SoundCloud item not found")
        if response.status_code >= 400:
            print(f"SoundCloud returned {response.status_code} for {path}", flush=True)
            raise HTTPException(status_code=502, detail="SoundCloud is unavailable right now")
        try:
            return response.json()
        except ValueError:
            raise HTTPException(status_code=502, detail="Unexpected SoundCloud response")
    raise HTTPException(status_code=502, detail="SoundCloud is unavailable right now")


async def soundcloud_collection(path: str, params: Optional[dict] = None) -> list:
    try:
        payload = await soundcloud_get(path, params)
    except HTTPException as error:
        print(f"SoundCloud section unavailable ({path}): {error.detail}", flush=True)
        return []
    if isinstance(payload, dict) and isinstance(payload.get("collection"), list):
        return payload["collection"]
    return []


def soundcloud_cache_get(key: str) -> Optional[object]:
    cached = SOUNDCLOUD_CACHE.get(key)
    if cached and time.time() - cached[0] < SOUNDCLOUD_CACHE_TTL:
        return cached[1]
    return None


def soundcloud_cache_set(key: str, value: object) -> None:
    SOUNDCLOUD_CACHE[key] = (time.time(), value)
    if len(SOUNDCLOUD_CACHE) > 240:
        for stale in list(SOUNDCLOUD_CACHE)[:60]:
            SOUNDCLOUD_CACHE.pop(stale, None)


async def search_soundcloud_users(query: str, limit: int = 6) -> list[dict]:
    cache_key = f"users|{query.casefold()}|{limit}"
    cached = soundcloud_cache_get(cache_key)
    if isinstance(cached, list):
        return cached
    payload = await soundcloud_get("/search/users", {"q": query, "limit": min(20, max(limit * 2, 10))})
    raw_users = payload.get("collection") if isinstance(payload, dict) else []
    users: list[dict] = []
    seen: set[str] = set()
    for raw in raw_users if isinstance(raw_users, list) else []:
        user = normalize_soundcloud_user(raw)
        if user is None or user["id"] in seen:
            continue
        seen.add(user["id"])
        user["exact"] = soundcloud_user_matches(query, user)
        users.append(user)
    users.sort(key=lambda user: (not user["exact"], not user["verified"], -user["followers"], user["name"].casefold()))
    exact_users = [user for user in users if user["exact"]]
    if exact_users:
        # Official and fan accounts often share the same display name. Keep only
        # the best exact match as a profile suggestion, and leave the rest as
        # ordinary "similar artists" instead of a wall of impostors.
        result = [exact_users[0]] + [user for user in users if not user["exact"]][: max(0, limit - 1)]
    else:
        result = users[:limit]
    soundcloud_cache_set(cache_key, result)
    return result


async def search_soundcloud_tracks(query: str, limit: int = 14) -> list[dict]:
    cache_key = f"tracks|{query.casefold()}|{limit}"
    cached = soundcloud_cache_get(cache_key)
    if isinstance(cached, list):
        return cached
    payload = await soundcloud_get("/search/tracks", {"q": query, "limit": limit})
    raw_tracks = payload.get("collection") if isinstance(payload, dict) else []
    tracks: list[dict] = []
    seen: set[str] = set()
    for raw in raw_tracks if isinstance(raw_tracks, list) else []:
        track = normalize_soundcloud_track(raw)
        if track is None or track["id"] in seen:
            continue
        seen.add(track["id"])
        tracks.append(track)
    result = tracks[:limit]
    soundcloud_cache_set(cache_key, result)
    return result


async def soundcloud_listing(profile_raw: dict, tab: str, limit: int, timeout: int = 75) -> list[dict]:
    permalink = str(profile_raw.get("permalink") or "").strip()
    if tab not in {"tracks", "sets", "reposts"} or not re.fullmatch(r"[A-Za-z0-9_-]{1,80}", permalink):
        return []
    url = f"https://soundcloud.com/{permalink}/{tab}"
    try:
        async with SOUNDCLOUD_META_SEM:
            code, out, err = await run_command(
                [
                    YTDLP,
                    "--no-warnings",
                    "--flat-playlist",
                    "--skip-download",
                    "--dump-single-json",
                    "--playlist-end",
                    str(limit),
                    "--socket-timeout",
                    "15",
                    url,
                ],
                timeout=timeout,
            )
    except HTTPException:
        print(f"SoundCloud listing timed out: {permalink}/{tab}", flush=True)
        return []
    if code != 0:
        print(f"SoundCloud listing failed ({permalink}/{tab}): {(err or out or '').strip()[-400:]}", flush=True)
        return []
    try:
        payload = json.loads(out)
    except json.JSONDecodeError:
        print(f"Unexpected SoundCloud listing response: {permalink}/{tab}", flush=True)
        return []
    entries = payload.get("entries") if isinstance(payload, dict) else None
    result: list[dict] = []
    for entry in entries if isinstance(entries, list) else []:
        if not isinstance(entry, dict) or entry.get("id") is None:
            continue
        result.append(
            {
                "id": str(entry.get("id")),
                "title": str(entry.get("title") or ""),
                "url": str(entry.get("url") or ""),
            }
        )
    return result


async def hydrate_soundcloud_tracks(ids: list[str]) -> list[dict]:
    clean: list[str] = []
    for value in ids:
        text = str(value or "")
        if text.isdigit() and text not in clean:
            clean.append(text)
    found: dict[str, dict] = {}
    for start in range(0, len(clean), 40):
        chunk = clean[start:start + 40]
        try:
            payload = await soundcloud_get("/tracks", {"ids": ",".join(chunk)})
        except HTTPException as error:
            print(f"SoundCloud track hydration failed: {error.detail}", flush=True)
            continue
        if isinstance(payload, list):
            for raw in payload:
                if isinstance(raw, dict) and raw.get("id") is not None:
                    found[str(raw.get("id"))] = raw
    return [found[value] for value in clean if value in found]


async def hydrate_soundcloud_playlists(ids: list[str]) -> list[dict]:
    clean: list[str] = []
    for value in ids:
        text = str(value or "")
        if text.isdigit() and text not in clean:
            clean.append(text)

    async def one(playlist_id: str) -> object:
        async with SOUNDCLOUD_DETAIL_SEM:
            try:
                return await soundcloud_get(f"/playlists/{playlist_id}")
            except HTTPException as error:
                print(f"SoundCloud playlist {playlist_id} unavailable: {error.detail}", flush=True)
                return None

    results = await asyncio.gather(*(one(value) for value in clean), return_exceptions=True)
    return [item for item in results if isinstance(item, dict)]


async def soundcloud_fallback_tracks(profile_raw: dict, limit: int = SOUNDCLOUD_ARTIST_LIMIT) -> list[dict]:
    entries = await soundcloud_listing(profile_raw, "tracks", limit)
    raw_tracks = await hydrate_soundcloud_tracks([entry["id"] for entry in entries])
    tracks: list[dict] = []
    for raw in raw_tracks:
        track = normalize_soundcloud_track(raw)
        if track is not None:
            tracks.append(track)
    return tracks[:limit]


async def soundcloud_fallback_sets(profile_raw: dict) -> tuple[list[dict], list[dict]]:
    entries = await soundcloud_listing(profile_raw, "sets", 15)
    raw_playlists = await hydrate_soundcloud_playlists([entry["id"] for entry in entries])
    albums: list[dict] = []
    playlists: list[dict] = []
    for raw in raw_playlists:
        playlist = normalize_soundcloud_playlist(raw)
        if playlist is None:
            continue
        if playlist["is_album"]:
            albums.append(playlist)
        else:
            playlists.append(playlist)
    return albums, playlists


async def soundcloud_fallback_reposts(profile_raw: dict, limit: int = SOUNDCLOUD_REPOSTS_LIMIT) -> list[dict]:
    entries = await soundcloud_listing(profile_raw, "reposts", limit)
    if not entries:
        return []
    track_ids = [entry["id"] for entry in entries if "/sets/" not in entry["url"]]
    playlist_ids = [entry["id"] for entry in entries if "/sets/" in entry["url"]]
    raw_tracks = await hydrate_soundcloud_tracks(track_ids)
    raw_playlists = await hydrate_soundcloud_playlists(playlist_ids)
    tracks_by_id = {str(item.get("id")): item for item in raw_tracks if isinstance(item, dict)}
    playlists_by_id = {str(item.get("id")): item for item in raw_playlists if isinstance(item, dict)}
    reposts: list[dict] = []
    for entry in entries:
        is_playlist = "/sets/" in entry["url"]
        raw = playlists_by_id.get(entry["id"]) if is_playlist else tracks_by_id.get(entry["id"])
        if raw is None:
            continue
        wrapper = {"playlist": raw} if is_playlist else {"track": raw}
        repost = normalize_soundcloud_repost(wrapper)
        if repost is not None:
            reposts.append(repost)
    return reposts[:limit]


async def fetch_soundcloud_artist(artist_id: str) -> dict:
    raw_profile = await soundcloud_get(f"/users/{artist_id}")
    if not isinstance(raw_profile, dict):
        raise HTTPException(status_code=404, detail="Artist not found on SoundCloud")
    profile = normalize_soundcloud_user(raw_profile)
    if profile is None:
        raise HTTPException(status_code=404, detail="Artist not found on SoundCloud")

    collections = await asyncio.gather(
        soundcloud_collection(f"/users/{artist_id}/tracks", {"limit": 36}),
        soundcloud_collection(f"/users/{artist_id}/albums", {"limit": SOUNDCLOUD_RELEASES_LIMIT}),
        soundcloud_collection(f"/users/{artist_id}/playlists_without_albums", {"limit": SOUNDCLOUD_RELEASES_LIMIT}),
        soundcloud_collection(f"/stream/users/{artist_id}/reposts", {"limit": 24}),
        return_exceptions=True,
    )
    raw_tracks, raw_albums, raw_playlists, raw_reposts = [
        value if isinstance(value, list) else [] for value in collections
    ]

    tracks: list[dict] = []
    seen_tracks: set[str] = set()
    for raw in raw_tracks:
        track = normalize_soundcloud_track(raw)
        if track is not None and track["id"] not in seen_tracks:
            seen_tracks.add(track["id"])
            tracks.append(track)
    tracks = tracks[:SOUNDCLOUD_ARTIST_LIMIT]
    target_tracks = min(profile["track_count"], SOUNDCLOUD_ARTIST_LIMIT)
    if profile["track_count"] > 0 and len(tracks) < target_tracks:
        try:
            fallback_tracks = await soundcloud_fallback_tracks(raw_profile, SOUNDCLOUD_ARTIST_LIMIT)
        except HTTPException as error:
            print(f"SoundCloud artist tracks fallback failed: {error.detail}", flush=True)
            fallback_tracks = []
        for track in fallback_tracks:
            if track["id"] not in seen_tracks:
                seen_tracks.add(track["id"])
                tracks.append(track)
            if len(tracks) >= SOUNDCLOUD_ARTIST_LIMIT:
                break
        tracks = tracks[:SOUNDCLOUD_ARTIST_LIMIT]

    albums: list[dict] = []
    seen_albums: set[str] = set()
    for raw in raw_albums:
        playlist = normalize_soundcloud_playlist(raw)
        if playlist is not None and playlist["id"] not in seen_albums:
            seen_albums.add(playlist["id"])
            albums.append(playlist)
    albums = albums[:SOUNDCLOUD_RELEASES_LIMIT]

    playlists: list[dict] = []
    seen_playlists: set[str] = set()
    for raw in raw_playlists:
        playlist = normalize_soundcloud_playlist(raw)
        if playlist is not None and playlist["id"] not in seen_playlists:
            seen_playlists.add(playlist["id"])
            playlists.append(playlist)
    playlists = playlists[:SOUNDCLOUD_RELEASES_LIMIT]

    release_target = min(profile["playlist_count"], SOUNDCLOUD_RELEASES_LIMIT)
    if profile["playlist_count"] > 0 and (len(albums) < release_target or len(playlists) < release_target):
        try:
            fallback_albums, fallback_playlists = await soundcloud_fallback_sets(raw_profile)
        except HTTPException as error:
            print(f"SoundCloud release fallback failed: {error.detail}", flush=True)
            fallback_albums, fallback_playlists = [], []
        if len(albums) < release_target:
            for playlist in fallback_albums:
                if playlist["id"] not in seen_albums:
                    seen_albums.add(playlist["id"])
                    albums.append(playlist)
                if len(albums) >= SOUNDCLOUD_RELEASES_LIMIT:
                    break
        if len(playlists) < release_target:
            for playlist in fallback_playlists:
                if playlist["id"] not in seen_playlists:
                    seen_playlists.add(playlist["id"])
                    playlists.append(playlist)
                if len(playlists) >= SOUNDCLOUD_RELEASES_LIMIT:
                    break

    reposts: list[dict] = []
    seen_reposts: set[str] = set()
    for raw in raw_reposts:
        repost = normalize_soundcloud_repost(raw)
        if repost is None:
            continue
        item = repost.get("track") or repost.get("playlist") or {}
        identity = f"{repost['type']}:{item.get('id')}"
        if identity in seen_reposts:
            continue
        seen_reposts.add(identity)
        reposts.append(repost)
    reposts = reposts[:SOUNDCLOUD_REPOSTS_LIMIT]
    if not reposts and profile["reposts_count"] > 0:
        try:
            reposts = await soundcloud_fallback_reposts(raw_profile)
        except HTTPException as error:
            print(f"SoundCloud repost fallback failed: {error.detail}", flush=True)

    return {
        "artist": profile,
        "tracks": tracks,
        "albums": albums,
        "playlists": playlists,
        "reposts": reposts,
    }


async def get_soundcloud_artist(artist_id: str) -> dict:
    cache_key = f"artist|{artist_id}"
    cached = soundcloud_cache_get(cache_key)
    if isinstance(cached, dict):
        return cached
    lock = await get_lock(f"sc-artist:{artist_id}")
    async with lock:
        cached = soundcloud_cache_get(cache_key)
        if isinstance(cached, dict):
            return cached
        data = await fetch_soundcloud_artist(artist_id)
        soundcloud_cache_set(cache_key, data)
        return data


async def get_soundcloud_playlist(playlist_id: str) -> dict:
    cache_key = f"playlist|{playlist_id}"
    cached = soundcloud_cache_get(cache_key)
    if isinstance(cached, dict):
        return cached
    raw = await soundcloud_get(f"/playlists/{playlist_id}")
    if isinstance(raw, dict) and isinstance(raw.get("tracks"), list):
        raw_tracks = raw["tracks"]
        stub_ids = [
            str(track.get("id"))
            for track in raw_tracks
            if isinstance(track, dict)
            and track.get("id") is not None
            and (not track.get("title") or not track.get("user"))
        ]
        if stub_ids:
            hydrated_tracks = await hydrate_soundcloud_tracks(stub_ids)
            by_id = {str(item.get("id")): item for item in hydrated_tracks if isinstance(item, dict)}
            merged: list[object] = []
            for track in raw_tracks:
                if not isinstance(track, dict):
                    continue
                if (not track.get("title") or not track.get("user")) and str(track.get("id")) in by_id:
                    merged.append(by_id[str(track.get("id"))])
                else:
                    merged.append(track)
            raw = {**raw, "tracks": merged}
    playlist = normalize_soundcloud_playlist(raw, include_tracks=True)
    if playlist is None:
        raise HTTPException(status_code=404, detail="Release not found on SoundCloud")
    soundcloud_cache_set(cache_key, playlist)
    return playlist


async def search_youtube(query: str, limit: int) -> list[dict]:
    query = " ".join(query.split())[:200]
    cache_key = f"{query.lower()}|{limit}"
    cached = SEARCH_CACHE.get(cache_key)
    now = time.time()
    if cached and now - cached[0] < SEARCH_TTL:
        return cached[1]
    async with SEARCH_SEM:
        code, out, err = await run_command(
            [
                YTDLP,
                "--no-warnings",
                "--no-playlist",
                "--flat-playlist",
                "--skip-download",
                "--dump-single-json",
                "--socket-timeout",
                "15",
                "--js-runtimes",
                "node",
                f"ytsearch{limit}:{query}",
            ],
            timeout=45,
        )
    if code != 0:
        raise HTTPException(status_code=502, detail="YouTube search is unavailable right now")
    try:
        payload = json.loads(out)
    except json.JSONDecodeError:
        raise HTTPException(status_code=502, detail="Unexpected search response")
    results: list[dict] = []
    seen: set[str] = set()
    for entry in payload.get("entries") or []:
        if not isinstance(entry, dict):
            continue
        video_id = str(entry.get("id") or "")
        if not VIDEO_ID.match(video_id) or video_id in seen:
            continue
        duration = entry.get("duration") or 0
        try:
            duration = float(duration)
        except (TypeError, ValueError):
            duration = 0
        if duration and (duration < 20 or duration > 2400):
            continue
        raw_title = str(entry.get("title") or "").strip()
        if not raw_title:
            continue
        title, artist = normalize_track(raw_title, str(entry.get("channel") or entry.get("uploader") or ""))
        seen.add(video_id)
        results.append(
            {
                "id": video_id,
                "source": "youtube",
                "title": title,
                "artist": artist,
                "duration": int(round(duration)),
                "cover": cover_path(video_id),
                "stream": stream_path(video_id),
                "url": f"https://www.youtube.com/watch?v={video_id}",
            }
        )
    SEARCH_CACHE[cache_key] = (now, results)
    if len(SEARCH_CACHE) > 150:
        for key in list(SEARCH_CACHE)[:50]:
            SEARCH_CACHE.pop(key, None)
    return results


async def prune_audio_cache() -> None:
    limit = MAX_AUDIO_CACHE_MB * 1024 * 1024
    files = []
    total = 0
    for path in AUDIO_DIR.glob("*.m4a"):
        try:
            stat = path.stat()
        except OSError:
            continue
        files.append((stat.st_mtime, stat.st_size, path))
        total += stat.st_size
    if total <= limit:
        return
    files.sort()
    for _, size, path in files:
        if total <= limit:
            break
        try:
            path.unlink()
            total -= size
        except OSError:
            pass


async def resolve_audio_source(audio_id: str) -> str:
    match = SOUNDCLOUD_TRACK_ID.match(audio_id)
    if not match:
        return f"https://www.youtube.com/watch?v={audio_id}"
    raw = await soundcloud_get(f"/tracks/{match.group(1)}")
    if not isinstance(raw, dict) or raw.get("streamable") is False or str(raw.get("policy") or "").upper() == "BLOCK":
        raise HTTPException(status_code=404, detail="SoundCloud track is not streamable")
    permalink = str(raw.get("permalink_url") or "")
    parsed = urlsplit(permalink)
    if parsed.scheme != "https" or not parsed.hostname or not (
        parsed.hostname == "soundcloud.com" or parsed.hostname.endswith(".soundcloud.com")
    ):
        raise HTTPException(status_code=502, detail="Could not resolve SoundCloud track")
    return permalink


async def ensure_audio(audio_id: str) -> Path:
    target = AUDIO_DIR / f"{audio_id}.m4a"
    if target.exists() and target.stat().st_size > 1024:
        return target
    lock = await get_lock(f"audio:{audio_id}")
    async with lock:
        if target.exists() and target.stat().st_size > 1024:
            return target
        source_url = await resolve_audio_source(audio_id)
        temp = TMP_DIR / f"{audio_id}-{uuid.uuid4().hex[:8]}"
        temp.mkdir(parents=True, exist_ok=True)
        try:
            produced = temp / "audio.m4a"
            last_error = ""
            for attempt in range(2):
                async with DOWNLOAD_SEM:
                    code, out, err = await run_command(
                        [
                            YTDLP,
                            "--no-warnings",
                            "--no-playlist",
                            "--no-color",
                            "--js-runtimes",
                            "node",
                            "--ffmpeg-location",
                            FFMPEG,
                            "-x",
                            "--audio-format",
                            "m4a",
                            "--audio-quality",
                            "5",
                            "-f",
                            "bestaudio[ext=m4a]/bestaudio",
                            "--socket-timeout",
                            "20",
                            "-o",
                            str(temp / "audio.%(ext)s"),
                            source_url,
                        ],
                        timeout=150,
                    )
                if code == 0 and produced.exists() and produced.stat().st_size > 1024:
                    break
                last_error = (err or out or "").strip()[-700:]
                for stale in temp.iterdir():
                    if stale.suffix.lower() in (".part", ".ytdl", ".webm", ".m4a", ".mp4", ".mp3", ".opus", ".aac"):
                        try:
                            stale.unlink()
                        except OSError:
                            pass
                if attempt == 0:
                    await asyncio.sleep(1)
            if code != 0 or not produced.exists() or produced.stat().st_size < 1024:
                print(f"yt-dlp failed for {audio_id}: {last_error}", flush=True)
                raise HTTPException(status_code=502, detail="Could not prepare this track")
            os.replace(produced, target)
            await prune_audio_cache()
            return target
        finally:
            shutil.rmtree(temp, ignore_errors=True)


def range_file_response(path: Path, request: Request, media_type: str) -> Response:
    file_size = path.stat().st_size
    headers = {
        "Accept-Ranges": "bytes",
        "Cache-Control": "public, max-age=604800, immutable",
        "Content-Disposition": f'inline; filename="starlight-{path.stem}.m4a"',
    }
    range_header = request.headers.get("range")
    start = 0
    end = file_size - 1
    status = 200
    if range_header:
        match = re.match(r"bytes=(\d*)-(\d*)", range_header.strip())
        if not match or (not match.group(1) and not match.group(2)):
            return Response(status_code=416, headers={"Content-Range": f"bytes */{file_size}"})
        first, last = match.group(1), match.group(2)
        if first:
            start = int(first)
            end = int(last) if last else file_size - 1
        else:
            suffix = int(last)
            start = max(0, file_size - suffix)
        end = min(end, file_size - 1)
        if start > end or start >= file_size:
            return Response(status_code=416, headers={"Content-Range": f"bytes */{file_size}"})
        status = 206
        headers["Content-Range"] = f"bytes {start}-{end}/{file_size}"
    length = end - start + 1
    headers["Content-Length"] = str(length)
    if request.method == "HEAD":
        return Response(status_code=status, media_type=media_type, headers=headers)

    async def iterator():
        with path.open("rb") as handle:
            handle.seek(start)
            remaining = length
            while remaining > 0:
                chunk = await asyncio.to_thread(handle.read, min(64 * 1024, remaining))
                if not chunk:
                    break
                remaining -= len(chunk)
                yield chunk

    return StreamingResponse(iterator(), status_code=status, media_type=media_type, headers=headers)


@app.get("/api/health")
async def health() -> dict:
    return {
        "ok": True,
        "service": "starlight-cloud",
        "version": VERSION,
        "time": int(time.time()),
        "capabilities": ["search", "stream", "cover", "lyrics", "soundcloud", "artists", "releases", "reposts"],
    }


@app.get("/api/search")
async def search(
    q: str = Query(min_length=1, max_length=200),
    limit: int = Query(default=14, ge=1, le=MAX_SEARCH_RESULTS),
    source: str = Query(default="youtube", pattern="^(youtube|soundcloud)$"),
    _: None = Depends(require_app_key),
) -> dict:
    query = " ".join(q.split())[:200]
    if not query:
        raise HTTPException(status_code=400, detail="Empty query")
    tracks_result, artists_result = await asyncio.gather(
        search_soundcloud_tracks(query, limit) if source == "soundcloud" else search_youtube(query, limit),
        search_soundcloud_users(query, 6),
        return_exceptions=True,
    )
    if isinstance(tracks_result, Exception):
        if isinstance(tracks_result, HTTPException):
            raise tracks_result
        print(f"Search failed for {source}: {type(tracks_result).__name__}", flush=True)
        raise HTTPException(status_code=502, detail="Music search is unavailable right now")
    artists: list[dict] = []
    artists_available = not isinstance(artists_result, Exception)
    if artists_available:
        artists = artists_result if isinstance(artists_result, list) else []
    else:
        print(f"SoundCloud artist search unavailable: {artists_result}", flush=True)
    return {
        "ok": True,
        "query": query,
        "source": source,
        "results": tracks_result,
        "artists": artists,
        "artists_source": "soundcloud",
        "artists_available": artists_available,
    }


@app.get("/api/soundcloud/artists/{artist_id}")
async def soundcloud_artist(artist_id: str, _: None = Depends(require_app_key)) -> dict:
    if not artist_id.isdigit():
        raise HTTPException(status_code=400, detail="Invalid SoundCloud artist id")
    data = await get_soundcloud_artist(artist_id)
    return {"ok": True, **data}


@app.get("/api/soundcloud/playlists/{playlist_id}")
async def soundcloud_playlist(playlist_id: str, _: None = Depends(require_app_key)) -> dict:
    if not playlist_id.isdigit():
        raise HTTPException(status_code=400, detail="Invalid SoundCloud release id")
    playlist = await get_soundcloud_playlist(playlist_id)
    return {"ok": True, "playlist": playlist}


@app.api_route("/api/stream/{video_id}", methods=["GET", "HEAD"])
async def stream(video_id: str, request: Request, sig: str = Query(default="")) -> Response:
    if not (VIDEO_ID.match(video_id) or SOUNDCLOUD_TRACK_ID.match(video_id)) or not hmac.compare_digest(sig, sign("stream", video_id)):
        raise HTTPException(status_code=403, detail="Invalid stream signature")
    path = await ensure_audio(video_id)
    return range_file_response(path, request, "audio/mp4")


@app.get("/api/cover/{video_id}")
async def cover(video_id: str, sig: str = Query(default="")) -> Response:
    if not VIDEO_ID.match(video_id) or not hmac.compare_digest(sig, sign("cover", video_id)):
        raise HTTPException(status_code=403, detail="Invalid cover signature")
    cache = COVER_DIR / f"{video_id}.jpg"
    if not cache.exists() or cache.stat().st_size < 512:
        lock = await get_lock(f"cover:{video_id}")
        async with lock:
            if not cache.exists() or cache.stat().st_size < 512:
                fetched = False
                async with httpx.AsyncClient(timeout=15, follow_redirects=True, headers={"User-Agent": "StarlightCloud/1.0"}) as client:
                    for quality in ("maxresdefault", "hqdefault", "mqdefault"):
                        try:
                            response = await client.get(f"https://i.ytimg.com/vi/{video_id}/{quality}.jpg")
                        except httpx.HTTPError:
                            continue
                        if response.status_code == 200 and len(response.content) > 512:
                            temp = cache.with_suffix(".tmp")
                            temp.write_bytes(response.content)
                            os.replace(temp, cache)
                            fetched = True
                            break
                if not fetched:
                    raise HTTPException(status_code=404, detail="Cover not found")
    return FileResponse(cache, media_type="image/jpeg", headers={"Cache-Control": "public, max-age=2592000, immutable"})


def clean_for_lyrics(value: str) -> str:
    value = re.sub(r"\s*[\(\[\{][^\)\]\}]*(?:official|video|audio|lyric|visuali[sz]er|remaster(?:ed)?|hd|hq|4k|mv|clip)[^\)\]\}]*[\)\]\}]", "", value, flags=re.I)
    value = re.sub(r"\s*[\(\[\{]\s*(?:feat\.?|ft\.?|with)\s+[^\)\]\}]*[\)\]\}]", "", value, flags=re.I)
    value = re.sub(r"\s+(?:feat\.?|ft\.?)\s+.*$", "", value, flags=re.I)
    value = re.sub(r"\s+", " ", value).strip(" -–—|")
    return value


@app.get("/api/lyrics")
async def lyrics(
    title: str = Query(min_length=1, max_length=200),
    artist: str = Query(default="", max_length=160),
    duration: float = Query(default=0, ge=0, le=7200),
    _: None = Depends(require_app_key),
) -> dict:
    title_clean = clean_for_lyrics(title)
    artist_clean = artist.strip()
    if " - " in title_clean:
        left, right = title_clean.split(" - ", 1)
        if right.strip():
            artist_clean, title_clean = left.strip(), clean_for_lyrics(right.strip())
    if not title_clean:
        title_clean = title
    cache_key = f"{title_clean.lower()}|{artist_clean.lower()}|{int(duration)}"
    cached = LYRICS_CACHE.get(cache_key)
    if cached and time.time() - cached[0] < 86400:
        return cached[1]
    headers = {"User-Agent": "StarlightCloud/1.0 (self-hosted music player)"}
    found: Optional[dict] = None
    params = {"artist_name": artist_clean, "track_name": title_clean}
    if duration > 0:
        params["duration"] = int(round(duration))
    try:
        async with httpx.AsyncClient(timeout=12, headers=headers, follow_redirects=True) as client:
            response = await client.get("https://lrclib.net/api/get", params=params)
            if response.status_code == 200:
                item = response.json()
                found = item if isinstance(item, dict) else None
            if found is None:
                search_params = {"track_name": title_clean}
                if artist_clean:
                    search_params["artist_name"] = artist_clean
                response = await client.get("https://lrclib.net/api/search", params=search_params)
                if response.status_code != 200 or not response.json():
                    search_params = {"q": f"{title_clean} {artist_clean}".strip()}
                    response = await client.get("https://lrclib.net/api/search", params=search_params)
                items = response.json() if response.status_code == 200 else []
                if isinstance(items, list) and items:
                    best = None
                    best_delta = 99999.0
                    for item in items[:12]:
                        if not isinstance(item, dict):
                            continue
                        has_text = bool(item.get("syncedLyrics") or item.get("plainLyrics"))
                        if not has_text:
                            continue
                        delta = abs(float(item.get("duration") or 0) - duration) if duration > 0 else 0.0
                        if best is None or (bool(item.get("syncedLyrics")) and not bool(best.get("syncedLyrics"))) or (bool(item.get("syncedLyrics")) == bool(best.get("syncedLyrics")) and delta < best_delta):
                            best = item
                            best_delta = delta
                    found = best
    except (httpx.HTTPError, ValueError):
        found = None
    if not found:
        result = {"found": False}
    else:
        synced = found.get("syncedLyrics") or ""
        plain = found.get("plainLyrics") or ""
        result = {
            "found": bool(synced or plain),
            "synced": bool(synced),
            "lrc": synced,
            "plain": plain,
            "track": found.get("trackName") or title_clean,
            "artist": found.get("artistName") or artist_clean,
            "duration": found.get("duration") or duration,
            "source": "LRCLIB",
        }
    LYRICS_CACHE[cache_key] = (time.time(), result)
    if len(LYRICS_CACHE) > 500:
        for key in list(LYRICS_CACHE)[:100]:
            LYRICS_CACHE.pop(key, None)
    return result


@app.get("/api/image")
async def image_proxy(u: str = Query(min_length=4, max_length=4096), sig: str = Query(default="")) -> Response:
    if not hmac.compare_digest(sig, sign("image", u)):
        raise HTTPException(status_code=403, detail="Invalid image signature")
    try:
        padded = u + "=" * (-len(u) % 4)
        url = base64.urlsafe_b64decode(padded.encode("ascii")).decode("utf-8")
    except Exception:
        raise HTTPException(status_code=400, detail="Invalid image token")
    parsed = urlsplit(url)
    host = (parsed.hostname or "").lower()
    allowed_host = host in COVER_HOSTS or host.endswith(".sndcdn.com") or host.endswith(".mzstatic.com") or host.endswith(".ytimg.com")
    if parsed.scheme != "https" or not allowed_host:
        raise HTTPException(status_code=400, detail="Image host is not allowed")
    cache = COVER_DIR / f"{hashlib.sha256(url.encode()).hexdigest()}.img"
    if not cache.exists() or cache.stat().st_size < 512:
        lock = await get_lock(f"image:{cache.stem}")
        async with lock:
            if not cache.exists() or cache.stat().st_size < 512:
                try:
                    async with httpx.AsyncClient(timeout=20, follow_redirects=True, headers={"User-Agent": "StarlightCloud/1.0"}) as client:
                        response = await client.get(url)
                    if response.status_code != 200 or len(response.content) < 512:
                        raise HTTPException(status_code=404, detail="Image not found")
                    temp = cache.with_suffix(".tmp")
                    temp.write_bytes(response.content)
                    os.replace(temp, cache)
                except httpx.HTTPError:
                    raise HTTPException(status_code=502, detail="Image service is unavailable")
    media_type = mimetypes.guess_type(parsed.path)[0] or "image/jpeg"
    return FileResponse(cache, media_type=media_type, headers={"Cache-Control": "public, max-age=2592000, immutable"})

# One-time channel import. The bot runs as a separate process.
from channel_bot import redeem as redeem_channel

@app.post("/api/telegram/import")
def import_channel(authorization: str = Header(default="")):
    data = redeem_channel(authorization.removeprefix("Bearer ")) if authorization.startswith("Bearer ") else None
    if data is None:
        raise HTTPException(403, "Invalid or expired import link")
    return Response(content=json.dumps(data, ensure_ascii=False), media_type="application/json",
                    headers={"Cache-Control": "no-store"})
