import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:http/http.dart' as http;

import 'models.dart';

const String kDefaultApiBaseUrl = String.fromEnvironment(
  'STARLIGHT_API_URL',
  defaultValue: 'https://153-70-228-125.sslip.io',
);

const String kDefaultAppKey = String.fromEnvironment(
  'STARLIGHT_APP_KEY',
  defaultValue: 'dPWkIsTO-bCSG99TEEk_-yW2Zg2rzXR4_YkhXgQNQAE',
);

class ApiException implements Exception {
  ApiException(this.message);
  final String message;
  @override
  String toString() => message;
}

class HealthInfo {
  const HealthInfo({
    required this.ok,
    required this.version,
    required this.service,
  });
  final bool ok;
  final String version;
  final String service;
}

class ApiClient {
  ApiClient({String? baseUrl, String? appKey})
    : baseUrl = _normalizeBase(baseUrl ?? kDefaultApiBaseUrl),
      appKey = appKey ?? kDefaultAppKey;

  final String baseUrl;
  final String appKey;
  final http.Client _client = http.Client();

  static String _normalizeBase(String value) {
    var result = value.trim();
    while (result.endsWith('/')) {
      result = result.substring(0, result.length - 1);
    }
    return result;
  }

  String resolve(String path) {
    if (path.isEmpty) return '';
    if (path.startsWith('http://') || path.startsWith('https://')) return path;
    return path.startsWith('/') ? '$baseUrl$path' : '$baseUrl/$path';
  }

  Map<String, String> get _authHeaders => {
    'X-Starlight-Key': appKey,
    'Accept': 'application/json',
  };

  Never _fail(Object error) {
    if (error is ApiException) throw error;
    if (error is TimeoutException) {
      throw ApiException('Сервер не ответил вовремя. Попробуй ещё раз.');
    }
    if (error is http.ClientException) {
      throw ApiException('Нет связи с сервером Starlight Cloud.');
    }
    if (error is FormatException) {
      throw ApiException('Сервер вернул неожиданный ответ.');
    }
    throw ApiException('Не удалось связаться с сервером Starlight Cloud.');
  }

  void _check(http.Response response) {
    if (response.statusCode >= 200 && response.statusCode < 300) return;
    String detail = '';
    try {
      final decoded = jsonDecode(utf8.decode(response.bodyBytes));
      if (decoded is Map && decoded['detail'] != null) {
        detail = decoded['detail'].toString();
      }
    } catch (_) {}
    if (response.statusCode == 401) {
      throw ApiException('Сервер отклонил ключ доступа.');
    }
    if (response.statusCode == 403) {
      throw ApiException('Ссылка устарела или подпись не подошла.');
    }
    if (response.statusCode == 404) {
      throw ApiException('Ничего не найдено на сервере.');
    }
    if (response.statusCode == 503) {
      if (detail.toLowerCase().contains('rate limiting')) {
        throw ApiException(
          'SoundCloud временно ограничил запросы. Попробуй через минуту.',
        );
      }
      throw ApiException(
        'Сервис временно перегружен. Попробуй ещё раз через минуту.',
      );
    }
    if (response.statusCode == 502 || response.statusCode == 504) {
      if (detail.toLowerCase().contains('soundcloud')) {
        throw ApiException('SoundCloud временно недоступен. Попробуй ещё раз.');
      }
      throw ApiException(
        detail.isNotEmpty
            ? 'Сервер: $detail'
            : 'Музыкальный сервис временно недоступен.',
      );
    }
    throw ApiException(
      'Ошибка сервера (${response.statusCode})${detail.isEmpty ? '' : ': $detail'}',
    );
  }

  Future<Map<String, dynamic>> _getJson(
    Uri uri, {
    bool auth = true,
    Duration timeout = const Duration(seconds: 25),
  }) async {
    try {
      final response = await _client
          .get(
            uri,
            headers: auth ? _authHeaders : const {'Accept': 'application/json'},
          )
          .timeout(timeout);
      _check(response);
      final decoded = jsonDecode(utf8.decode(response.bodyBytes));
      if (decoded is! Map<String, dynamic>) {
        throw ApiException('Сервер вернул неожиданный ответ.');
      }
      return decoded;
    } catch (error) {
      _fail(error);
    }
  }

  Future<HealthInfo> health() async {
    final json = await _getJson(
      Uri.parse('$baseUrl/api/health'),
      auth: false,
      timeout: const Duration(seconds: 8),
    );
    return HealthInfo(
      ok: json['ok'] == true,
      version: (json['version'] ?? '').toString(),
      service: (json['service'] ?? '').toString(),
    );
  }

  Future<SearchBundle> search(
    String query, {
    String source = 'youtube',
    int limit = 14,
  }) async {
    final uri = Uri.parse('$baseUrl/api/search').replace(
      queryParameters: {'q': query, 'limit': '$limit', 'source': source},
    );
    final json = await _getJson(uri, timeout: const Duration(seconds: 55));
    final raw = json['results'];
    final tracks = raw is List
        ? raw
              .whereType<Map>()
              .map((item) => Track.fromJson(Map<String, dynamic>.from(item)))
              .toList(growable: false)
        : const <Track>[];
    final rawArtists = json['artists'];
    final artists = rawArtists is List
        ? rawArtists
              .whereType<Map>()
              .map(
                (item) =>
                    SoundCloudArtist.fromJson(Map<String, dynamic>.from(item)),
              )
              .toList(growable: false)
        : const <SoundCloudArtist>[];
    return SearchBundle(
      tracks: tracks,
      artists: artists,
      artistsAvailable: json['artists_available'] != false,
    );
  }

  Future<SoundCloudArtistData> soundcloudArtist(String id) async {
    final uri = Uri.parse(
      '$baseUrl/api/soundcloud/artists/${Uri.encodeComponent(id)}',
    );
    final json = await _getJson(uri, timeout: const Duration(seconds: 100));
    return SoundCloudArtistData.fromJson(json);
  }

  Future<SoundCloudPlaylist> soundcloudPlaylist(String id) async {
    final uri = Uri.parse(
      '$baseUrl/api/soundcloud/playlists/${Uri.encodeComponent(id)}',
    );
    final json = await _getJson(uri, timeout: const Duration(seconds: 50));
    final raw = json['playlist'];
    if (raw is! Map) throw ApiException('Сервер не вернул данные релиза.');
    return SoundCloudPlaylist.fromJson(Map<String, dynamic>.from(raw));
  }

  Future<LyricsResult> lyrics(Track track) async {
    final uri = Uri.parse('$baseUrl/api/lyrics').replace(
      queryParameters: {
        'title': track.title,
        'artist': track.artist,
        'duration': '${track.duration}',
      },
    );
    final json = await _getJson(uri, timeout: const Duration(seconds: 25));
    return LyricsResult.fromJson(json);
  }

  Future<Uint8List> imageBytes(String path) async {
    if (path.isEmpty) throw ApiException('У трека нет обложки.');
    try {
      final response = await _client
          .get(Uri.parse(resolve(path)))
          .timeout(const Duration(seconds: 15));
      _check(response);
      return response.bodyBytes;
    } catch (error) {
      _fail(error);
    }
  }

  void dispose() {
    _client.close();
  }
}
