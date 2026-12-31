int _asInt(Object? value) {
  if (value is num) return value.toInt();
  return int.tryParse('${value ?? 0}') ?? 0;
}

String _asString(Object? value) => (value ?? '').toString();

enum SearchSource { youtube, soundcloud }

extension SearchSourceX on SearchSource {
  String get sourceKey => name;
  String get label => this == SearchSource.youtube ? 'YouTube' : 'SoundCloud';
}

class Track {
  const Track({
    required this.id,
    required this.source,
    required this.title,
    required this.artist,
    required this.cover,
    required this.stream,
    required this.url,
    required this.duration,
    this.artistId = '',
    this.preview = false,
  });

  final String id;
  final String source;
  final String title;
  final String artist;
  final String cover;
  final String stream;
  final String url;
  final int duration;
  final String artistId;
  final bool preview;

  String get safeArtist => artist.trim().isEmpty
      ? (source == 'soundcloud' ? 'SoundCloud' : 'YouTube')
      : artist.trim();

  factory Track.fromJson(Map<String, dynamic> json) => Track(
    id: (json['id'] ?? '').toString(),
    source: (json['source'] ?? 'youtube').toString(),
    title: (json['title'] ?? 'Без названия').toString(),
    artist: (json['artist'] ?? '').toString(),
    cover: (json['cover'] ?? '').toString(),
    stream: (json['stream'] ?? '').toString(),
    url: (json['url'] ?? '').toString(),
    duration: _asInt(json['duration']),
    artistId: _asString(json['artist_id']),
    preview: json['preview'] == true,
  );

  Map<String, dynamic> toJson() => {
    'id': id,
    'source': source,
    'title': title,
    'artist': artist,
    'cover': cover,
    'stream': stream,
    'url': url,
    'duration': duration,
    'artist_id': artistId,
    'preview': preview,
  };
}

class SoundCloudArtist {
  const SoundCloudArtist({
    required this.id,
    required this.name,
    required this.username,
    required this.fullName,
    required this.avatar,
    required this.followers,
    required this.trackCount,
    required this.playlistCount,
    required this.repostsCount,
    required this.verified,
    required this.city,
    required this.country,
    required this.description,
    required this.exact,
  });

  final String id;
  final String name;
  final String username;
  final String fullName;
  final String avatar;
  final int followers;
  final int trackCount;
  final int playlistCount;
  final int repostsCount;
  final bool verified;
  final String city;
  final String country;
  final String description;
  final bool exact;

  String get handle => username.trim().isEmpty ? '' : '@$username';
  String get location =>
      [city, country].where((part) => part.trim().isNotEmpty).join(', ');

  factory SoundCloudArtist.fromJson(Map<String, dynamic> json) =>
      SoundCloudArtist(
        id: _asString(json['id']),
        name: _asString(json['name']).trim().isEmpty
            ? 'SoundCloud'
            : _asString(json['name']),
        username: _asString(json['username']),
        fullName: _asString(json['full_name']),
        avatar: _asString(json['avatar']),
        followers: _asInt(json['followers']),
        trackCount: _asInt(json['track_count']),
        playlistCount: _asInt(json['playlist_count']),
        repostsCount: _asInt(json['reposts_count']),
        verified: json['verified'] == true,
        city: _asString(json['city']),
        country: _asString(json['country']),
        description: _asString(json['description']),
        exact: json['exact'] == true,
      );
}

class SoundCloudPlaylist {
  const SoundCloudPlaylist({
    required this.id,
    required this.title,
    required this.artist,
    required this.artistId,
    required this.cover,
    required this.trackCount,
    required this.duration,
    required this.kind,
    required this.isAlbum,
    required this.releaseDate,
    required this.label,
    required this.url,
    this.tracks = const [],
  });

  final String id;
  final String title;
  final String artist;
  final String artistId;
  final String cover;
  final int trackCount;
  final int duration;
  final String kind;
  final bool isAlbum;
  final String releaseDate;
  final String label;
  final String url;
  final List<Track> tracks;

  String get typeLabel => isAlbum ? 'Альбом' : 'Плейлист';

  int? get year {
    final match = RegExp(r'^(\d{4})').firstMatch(releaseDate);
    return match == null ? null : int.tryParse(match.group(1)!);
  }

  factory SoundCloudPlaylist.fromJson(Map<String, dynamic> json) =>
      SoundCloudPlaylist(
        id: _asString(json['id']),
        title: _asString(json['title']).trim().isEmpty
            ? 'Без названия'
            : _asString(json['title']),
        artist: _asString(json['artist']).trim().isEmpty
            ? 'SoundCloud'
            : _asString(json['artist']),
        artistId: _asString(json['artist_id']),
        cover: _asString(json['cover']),
        trackCount: _asInt(json['track_count']),
        duration: _asInt(json['duration']),
        kind: _asString(json['kind']),
        isAlbum: json['is_album'] == true || _asString(json['kind']) == 'album',
        releaseDate: _asString(json['release_date']),
        label: _asString(json['label']),
        url: _asString(json['url']),
        tracks: (json['tracks'] is List)
            ? (json['tracks'] as List)
                  .whereType<Map>()
                  .map(
                    (item) => Track.fromJson(Map<String, dynamic>.from(item)),
                  )
                  .toList(growable: false)
            : const [],
      );
}

class SoundCloudRepost {
  const SoundCloudRepost({
    required this.type,
    this.track,
    this.playlist,
    this.repostedAt = '',
  });

  final String type;
  final Track? track;
  final SoundCloudPlaylist? playlist;
  final String repostedAt;

  factory SoundCloudRepost.fromJson(Map<String, dynamic> json) {
    final rawTrack = json['track'];
    final rawPlaylist = json['playlist'];
    return SoundCloudRepost(
      type: _asString(json['type']),
      track: rawTrack is Map
          ? Track.fromJson(Map<String, dynamic>.from(rawTrack))
          : null,
      playlist: rawPlaylist is Map
          ? SoundCloudPlaylist.fromJson(Map<String, dynamic>.from(rawPlaylist))
          : null,
      repostedAt: _asString(json['reposted_at']),
    );
  }
}

class SoundCloudArtistData {
  const SoundCloudArtistData({
    required this.artist,
    required this.tracks,
    required this.albums,
    required this.playlists,
    required this.reposts,
  });

  final SoundCloudArtist artist;
  final List<Track> tracks;
  final List<SoundCloudPlaylist> albums;
  final List<SoundCloudPlaylist> playlists;
  final List<SoundCloudRepost> reposts;

  factory SoundCloudArtistData.fromJson(Map<String, dynamic> json) {
    List<Map<String, dynamic>> maps(Object? value) {
      if (value is! List) return const [];
      return value
          .whereType<Map>()
          .map((item) => Map<String, dynamic>.from(item))
          .toList(growable: false);
    }

    return SoundCloudArtistData(
      artist: SoundCloudArtist.fromJson(
        Map<String, dynamic>.from(json['artist'] as Map? ?? const {}),
      ),
      tracks: maps(json['tracks']).map(Track.fromJson).toList(growable: false),
      albums: maps(json['albums'])
          .map(SoundCloudPlaylist.fromJson)
          .toList(growable: false),
      playlists: maps(json['playlists'])
          .map(SoundCloudPlaylist.fromJson)
          .toList(growable: false),
      reposts: maps(json['reposts'])
          .map(SoundCloudRepost.fromJson)
          .toList(growable: false),
    );
  }
}

class SearchBundle {
  const SearchBundle({
    required this.tracks,
    required this.artists,
    required this.artistsAvailable,
  });

  final List<Track> tracks;
  final List<SoundCloudArtist> artists;
  final bool artistsAvailable;
}

class LyricLine {
  const LyricLine({required this.time, required this.text});
  final double time;
  final String text;
  bool get synced => time >= 0;
}

class LyricsResult {
  const LyricsResult({
    required this.found,
    required this.synced,
    required this.lrc,
    required this.plain,
    required this.track,
    required this.artist,
    required this.source,
  });

  final bool found;
  final bool synced;
  final String lrc;
  final String plain;
  final String track;
  final String artist;
  final String source;

  factory LyricsResult.fromJson(Map<String, dynamic> json) => LyricsResult(
    found: json['found'] == true,
    synced: json['synced'] == true,
    lrc: (json['lrc'] ?? '').toString(),
    plain: (json['plain'] ?? '').toString(),
    track: (json['track'] ?? '').toString(),
    artist: (json['artist'] ?? '').toString(),
    source: (json['source'] ?? 'LRCLIB').toString(),
  );
}

final RegExp _lrcStamp = RegExp(r'\[(\d{1,3}):(\d{2})(?:[.:](\d{1,3}))?\]');

List<LyricLine> parseLrc(String lrc) {
  final lines = <LyricLine>[];
  for (final raw in lrc.split(RegExp(r'\r?\n'))) {
    final matches = _lrcStamp.allMatches(raw).toList();
    if (matches.isEmpty) continue;
    final text = raw
        .replaceAll(_lrcStamp, '')
        .replaceAll(RegExp(r'\s+'), ' ')
        .trim();
    if (text.isEmpty) continue;
    for (final match in matches) {
      final minutes = int.parse(match.group(1)!);
      final seconds = int.parse(match.group(2)!);
      final fractionRaw = match.group(3);
      double fraction = 0;
      if (fractionRaw != null && fractionRaw.isNotEmpty) {
        fraction =
            int.parse(fractionRaw) /
            (fractionRaw.length == 1
                ? 10
                : fractionRaw.length == 2
                ? 100
                : 1000);
      }
      lines.add(LyricLine(time: minutes * 60 + seconds + fraction, text: text));
    }
  }
  lines.sort((a, b) => a.time.compareTo(b.time));
  return lines;
}

List<LyricLine> parsePlainLyrics(String plain) {
  return plain
      .split(RegExp(r'\r?\n'))
      .map((line) => line.trim())
      .where((line) => line.isNotEmpty)
      .map((line) => LyricLine(time: -1, text: line))
      .toList();
}

Track? findTrackById(List<Track> tracks, String id) {
  for (final track in tracks) {
    if (track.id == id) return track;
  }
  return null;
}
