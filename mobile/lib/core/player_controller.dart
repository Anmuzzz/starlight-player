import 'dart:async';
import 'dart:convert';
import 'dart:math';

import 'package:audio_session/audio_session.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter/services.dart';
import 'package:flutter/foundation.dart'
    show kIsWeb, defaultTargetPlatform, TargetPlatform;
import 'package:just_audio/just_audio.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'api_client.dart';
import 'formatters.dart';
import 'models.dart';
import 'palette.dart';

class PlaylistInfo {
  const PlaylistInfo({required this.name, required this.count});
  final String name;
  final int count;
}

class PlayerController with ChangeNotifier, WidgetsBindingObserver {
  PlayerController({ApiClient? api}) : api = api ?? ApiClient();

  final ApiClient api;
  late AudioPlayer _player;
  StreamSubscription<AudioInterruptionEvent>? _focusSub;
  StreamSubscription<dynamic>? _micSub;
  bool _capturing = false;
  void _interruptPlayback() {
    if (_player.playing) unawaited(_player.pause().catchError((_) {}));
  }

  late SharedPreferences _prefs;

  static const _stateKey = 'starlight_mobile_state_v1';

  final ValueNotifier<Duration> position = ValueNotifier(Duration.zero);
  final ValueNotifier<Duration?> duration = ValueNotifier(null);
  final ValueNotifier<int> lyricIndex = ValueNotifier(-1);
  final ValueNotifier<String?> notice = ValueNotifier(null);

  final List<Track> _library = [];
  final Set<String> _favorites = {};
  final Map<String, List<String>> _playlists = {};
  final List<String> _history = [];
  final List<String> _recentSearches = [];
  final Map<String, double> _trackSeconds = {};
  final Map<String, int> _trackPlays = {};
  final Map<String, double> _daySeconds = {};

  List<Track> _searchResults = [];
  List<SoundCloudArtist> _searchArtists = [];
  List<Track> _queue = [];
  List<LyricLine> _lyrics = [];
  Track? _current;
  int _queueIndex = -1;
  int _repeatMode = 0;
  bool _shuffle = false;
  bool _isPlaying = false;
  bool _buffering = false;
  bool _loadingPlayback = false;
  bool _searching = false;
  bool _hasLyrics = false;
  bool _lyricsSynced = false;
  bool _initialized = false;
  int _tickCounter = 0;
  int _playToken = 0;
  int _searchToken = 0;
  int _paletteToken = 0;
  int _lyricsToken = 0;
  int _lyricsVersion = 0;
  bool _completionScheduled = false;
  StreamSubscription<PlayerState>? _stateSub;
  StreamSubscription<Duration>? _positionSub;
  StreamSubscription<Duration?>? _durationSub;
  StreamSubscription<PlayerException>? _errorSub;
  Timer? _ticker;
  PlayerState? _audioState;
  String _lyricsStatus = '';
  String _searchError = '';
  String? _serverError;
  String _serverVersion = '';
  String searchQuery = '';
  String _lastSearchedQuery = '';
  SearchSource _searchSource = SearchSource.youtube;
  bool _artistsAvailable = true;
  bool _serverOnline = false;
  StarlightPalette palette = StarlightPalette.defaultPalette;

  bool get initialized => _initialized;
  bool get serverOnline => _serverOnline;
  bool get serverChecking => _serverChecking;
  bool _serverChecking = false;
  String? get serverError => _serverError;
  String get serverVersion => _serverVersion;
  bool get isPlaying => _isPlaying;
  bool get isBuffering => _buffering;
  bool get isLoadingPlayback => _loadingPlayback;
  bool get isBusy => _loadingPlayback || _buffering;
  bool get shuffle => _shuffle;
  int get repeatMode => _repeatMode;
  bool get isSearching => _searching;
  String get searchError => _searchError;
  String get lastSearchedQuery => _lastSearchedQuery;
  SearchSource get searchSource => _searchSource;
  bool get artistsAvailable => _artistsAvailable;
  bool get hasLyrics => _hasLyrics;
  bool get lyricsSynced => _lyricsSynced;
  int get lyricsVersion => _lyricsVersion;
  String get lyricsStatus => _lyricsStatus;
  Track? get currentTrack => _current;
  List<Track> get library => List.unmodifiable(_library);
  List<Track> get searchResults => List.unmodifiable(_searchResults);
  List<SoundCloudArtist> get searchArtists => List.unmodifiable(_searchArtists);
  List<Track> get queue => List.unmodifiable(_queue);
  List<LyricLine> get lyrics => List.unmodifiable(_lyrics);
  List<String> get recentSearches => List.unmodifiable(_recentSearches);
  int get queueIndex => _queueIndex;
  Set<String> get favoriteIds => Set.unmodifiable(_favorites);
  List<String> get historyIds => List.unmodifiable(_history);
  double get totalSeconds => _trackSeconds.values.fold(0, (a, b) => a + b);
  double get totalMinutes => totalSeconds / 60;

  bool isFavorite(String id) => _favorites.contains(id);
  int getTrackPlays(String id) => _trackPlays[id] ?? 0;
  double getTrackSeconds(String id) => _trackSeconds[id] ?? 0;

  List<Track> get favoriteTracks => _library
      .where((track) => _favorites.contains(track.id))
      .toList(growable: false);

  List<Track> get recentTracks {
    final result = <Track>[];
    for (final id in _history) {
      final track = findTrackById(_library, id);
      if (track != null && result.every((item) => item.id != id)) {
        result.add(track);
      }
    }
    return result;
  }

  List<PlaylistInfo> get playlists => _playlists.entries
      .map((entry) => PlaylistInfo(name: entry.key, count: entry.value.length))
      .toList(growable: false);

  List<Track> playlistTracks(String name) {
    final ids = _playlists[name] ?? const <String>[];
    return ids
        .map((id) => findTrackById(_library, id))
        .whereType<Track>()
        .toList(growable: false);
  }

  double get todaySeconds => _daySeconds[dayKey(DateTime.now())] ?? 0;

  double get weekSeconds {
    var sum = 0.0;
    final now = DateTime.now();
    for (var offset = 0; offset < 7; offset++) {
      sum += _daySeconds[dayKey(now.subtract(Duration(days: offset)))] ?? 0;
    }
    return sum;
  }

  List<Track> get topTracks {
    final entries =
        _trackSeconds.entries.where((entry) => entry.value > 0).toList()
          ..sort((a, b) => b.value.compareTo(a.value));
    return entries
        .map((entry) => findTrackById(_library, entry.key))
        .whereType<Track>()
        .take(5)
        .toList(growable: false);
  }

  String topArtistName() {
    if (topTracks.isEmpty) return '—';
    final values = <String, double>{};
    for (final entry in _trackSeconds.entries) {
      final track = findTrackById(_library, entry.key);
      if (track == null) continue;
      final artist = track.safeArtist;
      values[artist] = (values[artist] ?? 0) + entry.value;
    }
    if (values.isEmpty) return '—';
    return values.entries.reduce((a, b) => a.value >= b.value ? a : b).key;
  }

  Future<void> init() async {
    if (_initialized) return;
    _prefs = await SharedPreferences.getInstance();
    _restoreState();
    final android = !kIsWeb && defaultTargetPlatform == TargetPlatform.android;
    _player = AudioPlayer(handleInterruptions: !android);
    if (android) {
      _micSub = const EventChannel('studio.starlight/recording')
          .receiveBroadcastStream()
          .listen(
            (event) {
              _capturing = event == true;
              if (_capturing) _interruptPlayback();
            },
            onError: (Object _) {
              _capturing = false;
            },
          );
    }
    try {
      final session = await AudioSession.instance;
      if (android) {
        _focusSub = session.interruptionEventStream.listen((e) {
          if (e.begin) _interruptPlayback();
        });
      }
      await session.configure(
        const AudioSessionConfiguration.music().copyWith(
          androidWillPauseWhenDucked: android,
        ),
      );
    } catch (_) {}
    WidgetsBinding.instance.addObserver(this);
    _bindPlayer();
    _ticker = Timer.periodic(const Duration(seconds: 1), (_) => _onTick());
    _initialized = true;
    notifyListeners();
    unawaited(refreshServer());
  }

  void _bindPlayer() {
    _stateSub = _player.playerStateStream.listen((state) {
      _audioState = state;
      final nextBuffering =
          state.processingState == ProcessingState.loading ||
          state.processingState == ProcessingState.buffering;
      var changed = false;
      if (_buffering != nextBuffering) {
        _buffering = nextBuffering;
        changed = true;
      }
      final nextPlaying =
          state.playing && state.processingState != ProcessingState.completed;
      if (_isPlaying != nextPlaying) {
        _isPlaying = nextPlaying;
        changed = true;
      }
      if (changed) notifyListeners();
      if (state.processingState == ProcessingState.completed) {
        _scheduleCompletion();
      }
    });
    _positionSub = _player.positionStream.listen((value) {
      position.value = value;
      _updateLyricIndex();
    });
    _durationSub = _player.durationStream.listen((value) {
      if (value != null && value > Duration.zero) duration.value = value;
    });
    _errorSub = _player.errorStream.listen((error) {
      _loadingPlayback = false;
      _buffering = false;
      showNotice(
        'Не удалось воспроизвести трек. Проверь соединение с сервером.',
      );
      notifyListeners();
    });
  }

  void _restoreState() {
    final raw = _prefs.getString(_stateKey);
    if (raw == null || raw.isEmpty) return;
    try {
      final data = jsonDecode(raw);
      if (data is! Map) return;
      final tracks = data['library'];
      if (tracks is List) {
        _library
          ..clear()
          ..addAll(
            tracks.whereType<Map>().map(
              (item) => Track.fromJson(Map<String, dynamic>.from(item)),
            ),
          );
      }
      final favorites = data['favorites'];
      if (favorites is List) {
        _favorites
          ..clear()
          ..addAll(favorites.map((e) => e.toString()));
      }
      final playlists = data['playlists'];
      if (playlists is Map) {
        _playlists.clear();
        for (final entry in playlists.entries) {
          if (entry.value is List) {
            _playlists[entry.key.toString()] = entry.value
                .map((e) => e.toString())
                .toList();
          }
        }
      }
      final history = data['history'];
      if (history is List) {
        _history
          ..clear()
          ..addAll(history.map((e) => e.toString()));
      }
      final searches = data['recentSearches'];
      if (searches is List) {
        _recentSearches
          ..clear()
          ..addAll(searches.map((e) => e.toString()));
      }
      final stats = data['stats'];
      if (stats is Map) {
        final seconds = stats['trackSeconds'];
        if (seconds is Map) {
          _trackSeconds.clear();
          for (final entry in seconds.entries) {
            _trackSeconds[entry.key.toString()] =
                (entry.value as num?)?.toDouble() ?? 0;
          }
        }
        final plays = stats['trackPlays'];
        if (plays is Map) {
          _trackPlays.clear();
          for (final entry in plays.entries) {
            _trackPlays[entry.key.toString()] =
                (entry.value as num?)?.toInt() ?? 0;
          }
        }
        final days = stats['daySeconds'];
        if (days is Map) {
          _daySeconds.clear();
          for (final entry in days.entries) {
            _daySeconds[entry.key.toString()] =
                (entry.value as num?)?.toDouble() ?? 0;
          }
        }
      }
    } catch (_) {
      // A damaged local cache must never prevent the player from opening.
    }
  }

  Future<void> persist() async {
    if (!_initialized) return;
    final data = {
      'library': _library.map((track) => track.toJson()).toList(),
      'favorites': _favorites.toList(),
      'playlists': _playlists,
      'history': _history,
      'recentSearches': _recentSearches,
      'stats': {
        'trackSeconds': _trackSeconds,
        'trackPlays': _trackPlays,
        'daySeconds': _daySeconds,
      },
    };
    try {
      await _prefs.setString(_stateKey, jsonEncode(data));
    } catch (_) {}
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.paused ||
        state == AppLifecycleState.inactive ||
        state == AppLifecycleState.detached) {
      unawaited(persist());
    }
  }

  void showNotice(String message) {
    notice.value = message;
  }

  Future<void> refreshServer() async {
    if (_serverChecking) return;
    _serverChecking = true;
    notifyListeners();
    try {
      final health = await api.health();
      _serverOnline = health.ok;
      _serverVersion = health.version;
      _serverError = null;
    } on ApiException catch (error) {
      _serverOnline = false;
      _serverError = error.message;
    } catch (_) {
      _serverOnline = false;
      _serverError = 'Нет связи с сервером';
    } finally {
      _serverChecking = false;
      notifyListeners();
    }
  }

  String get serverName => 'Starlight Cloud';
  String get serverBaseUrl => api.baseUrl;

  Future<SoundCloudArtistData> fetchSoundCloudArtist(String id) =>
      api.soundcloudArtist(id);
  Future<SoundCloudPlaylist> fetchSoundCloudPlaylist(String id) =>
      api.soundcloudPlaylist(id);

  Future<void> search(String query) async {
    final clean = query.trim();
    searchQuery = clean;
    final token = ++_searchToken;
    if (clean.isEmpty) {
      _lastSearchedQuery = '';
      _searching = false;
      _searchError = '';
      _searchResults = [];
      _searchArtists = [];
      _artistsAvailable = true;
      notifyListeners();
      return;
    }
    _lastSearchedQuery = clean;
    _searching = true;
    _searchError = '';
    notifyListeners();
    try {
      final bundle = await api.search(clean, source: _searchSource.sourceKey);
      if (token != _searchToken) return;
      _searchResults = bundle.tracks;
      _searchArtists = bundle.artists;
      _artistsAvailable = bundle.artistsAvailable;
      if (bundle.tracks.isNotEmpty || bundle.artists.isNotEmpty) {
        _rememberSearch(clean);
      }
    } on ApiException catch (error) {
      if (token != _searchToken) return;
      _searchResults = [];
      _searchArtists = [];
      _artistsAvailable = true;
      _searchError = error.message;
    } catch (_) {
      if (token != _searchToken) return;
      _searchResults = [];
      _searchArtists = [];
      _searchError = 'Не удалось выполнить поиск. Попробуй ещё раз.';
    } finally {
      if (token == _searchToken) {
        _searching = false;
        notifyListeners();
      }
    }
  }

  void searchFromExternal(String query) {
    searchQuery = query.trim();
    unawaited(search(searchQuery));
  }

  Future<void> setSearchSource(SearchSource source) async {
    if (_searchSource == source) return;
    _searchSource = source;
    _searchToken++;
    _searchResults = [];
    _searchArtists = [];
    _artistsAvailable = true;
    _searchError = '';
    _searching = false;
    final last = _lastSearchedQuery;
    final current = searchQuery.trim();
    if (last.isNotEmpty && current == last) {
      _lastSearchedQuery = '';
      await search(last);
      return;
    }
    _lastSearchedQuery = '';
    notifyListeners();
  }

  void _rememberSearch(String query) {
    _recentSearches.remove(query);
    _recentSearches.insert(0, query);
    if (_recentSearches.length > 8) {
      _recentSearches.removeRange(8, _recentSearches.length);
    }
    unawaited(persist());
  }

  void clearSearch() {
    _searchToken++;
    searchQuery = '';
    _lastSearchedQuery = '';
    _searching = false;
    _searchError = '';
    _searchResults = [];
    _searchArtists = [];
    _artistsAvailable = true;
    notifyListeners();
  }

  Track? _ensureInLibrary(Track track) {
    for (final existing in _library) {
      if (existing.id == track.id) return existing;
    }
    _library.add(track);
    return track;
  }

  Future<void> toggleFavorite(Track track) async {
    _ensureInLibrary(track);
    if (_favorites.contains(track.id)) {
      _favorites.remove(track.id);
    } else {
      _favorites.add(track.id);
    }
    notifyListeners();
    await persist();
  }

  Future<void> createPlaylist(String rawName) async {
    final name = rawName.trim();
    if (name.isEmpty) {
      showNotice('Введи название плейлиста');
      return;
    }
    if (_playlists.containsKey(name)) {
      showNotice('Плейлист с таким названием уже есть');
      return;
    }
    _playlists[name] = [];
    notifyListeners();
    await persist();
  }

  Future<void> addToPlaylist(String name, Track track) async {
    _ensureInLibrary(track);
    final list = _playlists.putIfAbsent(name, () => []);
    if (!list.contains(track.id)) list.add(track.id);
    notifyListeners();
    await persist();
  }

  Future<void> removeFromPlaylist(String name, String trackId) async {
    final list = _playlists[name];
    if (list == null) return;
    list.remove(trackId);
    notifyListeners();
    await persist();
  }

  Future<void> deletePlaylist(String name) async {
    _playlists.remove(name);
    notifyListeners();
    await persist();
  }

  void addToQueue(Track track) {
    _ensureInLibrary(track);
    if (_queue.any((item) => item.id == track.id)) return;
    _queue.add(track);
    if (_current == null) {
      _queueIndex = 0;
    }
    notifyListeners();
  }

  void addNext(Track track) {
    _ensureInLibrary(track);
    if (_queue.any((item) => item.id == track.id)) return;
    if (_queue.isEmpty) {
      _queue = [track];
      _queueIndex = -1;
    } else {
      _queue.insert(_queueIndex < 0 ? 0 : _queueIndex + 1, track);
      if (_queueIndex < 0) _queueIndex = 0;
    }
    notifyListeners();
  }

  Future<void> playTrack(
    Track track, {
    List<Track>? queue,
    bool playNow = true,
  }) async {
    _ensureInLibrary(track);
    if (queue != null && queue.isNotEmpty) {
      _queue = List<Track>.from(queue);
    } else if (_queue.isEmpty) {
      _queue = List<Track>.from(_library);
    }
    if (!_queue.any((item) => item.id == track.id)) _queue.insert(0, track);
    _queueIndex = _queue.indexWhere((item) => item.id == track.id);
    if (_queueIndex < 0) _queueIndex = 0;
    if (!playNow) {
      notifyListeners();
      return;
    }
    await _startTrack(track);
  }

  Future<bool> playFavorites() async {
    final tracks = favoriteTracks;
    if (tracks.isEmpty) {
      showNotice('В избранном пока пусто');
      return false;
    }
    await playTrack(tracks.first, queue: tracks);
    return true;
  }

  Future<void> playShuffleLibrary() async {
    if (_library.isEmpty) return;
    final shuffled = List<Track>.from(_library)..shuffle(Random());
    _shuffle = true;
    await playTrack(shuffled.first, queue: shuffled);
  }

  Future<void> suggestNextIfIdle() async {
    if (_current != null) return;
    if (_favorites.isNotEmpty) {
      await playFavorites();
    } else if (_library.isNotEmpty) {
      await playTrack(_library.first, queue: List<Track>.from(_library));
    } else {
      showNotice('Сначала найди музыку');
    }
  }

  Future<void> _startTrack(Track track) async {
    _ensureInLibrary(track);
    if (_current?.id == track.id &&
        _audioState != null &&
        _audioState!.processingState != ProcessingState.idle) {
      if (_audioState!.processingState == ProcessingState.completed) {
        await _player.seek(Duration.zero);
      }
      if (!_player.playing) _playSilently();
      return;
    }
    final token = ++_playToken;
    _current = track;
    _lyrics = [];
    _lyricsVersion++;
    _hasLyrics = false;
    _lyricsSynced = false;
    _lyricsStatus = 'Ищем текст…';
    lyricIndex.value = -1;
    _loadingPlayback = true;
    _buffering = false;
    position.value = Duration.zero;
    duration.value = Duration(seconds: track.duration);
    _rememberHistory(track.id);
    _trackPlays[track.id] = (_trackPlays[track.id] ?? 0) + 1;
    notifyListeners();
    unawaited(_loadLyrics(track, token));
    unawaited(_loadPalette(track));
    unawaited(persist());
    try {
      await _player.stop();
      if (token != _playToken) return;
      final loaded = await _player.setUrl(api.resolve(track.stream));
      if (token != _playToken) return;
      if (loaded != null) duration.value = loaded;
      _loadingPlayback = false;
      notifyListeners();
      _playSilently();
    } catch (_) {
      if (token != _playToken) return;
      _loadingPlayback = false;
      _isPlaying = false;
      _buffering = false;
      showNotice('Не удалось включить трек. Проверь соединение с сервером.');
      notifyListeners();
    }
  }

  void _rememberHistory(String id) {
    _history.remove(id);
    _history.insert(0, id);
    if (_history.length > 40) _history.removeRange(40, _history.length);
  }

  Future<void> _loadLyrics(Track track, int token) async {
    final lyricsToken = ++_lyricsToken;
    if (token != _playToken) return;
    try {
      final result = await api.lyrics(track);
      if (lyricsToken != _lyricsToken || token != _playToken) return;
      if (!result.found) {
        _hasLyrics = false;
        _lyricsStatus = 'Текст не найден';
        _lyrics = [];
        _lyricsVersion++;
        notifyListeners();
        return;
      }
      var parsed = result.synced ? parseLrc(result.lrc) : const <LyricLine>[];
      var synced = parsed.isNotEmpty;
      if (parsed.isEmpty) {
        parsed = parsePlainLyrics(
          result.plain.isNotEmpty ? result.plain : result.lrc,
        );
        synced = false;
      }
      if (parsed.isEmpty) {
        _hasLyrics = false;
        _lyricsStatus = 'Текст не найден';
        _lyrics = [];
        _lyricsVersion++;
      } else {
        _lyrics = parsed;
        _lyricsVersion++;
        _hasLyrics = true;
        _lyricsSynced = synced;
        _lyricsStatus = synced
            ? 'Синхронизированный текст · ${result.source}'
            : 'Текст песни · ${result.source}';
        _updateLyricIndex();
      }
      notifyListeners();
    } on ApiException catch (error) {
      if (lyricsToken != _lyricsToken || token != _playToken) return;
      _hasLyrics = false;
      _lyricsStatus = error.message;
      notifyListeners();
    } catch (_) {
      if (lyricsToken != _lyricsToken || token != _playToken) return;
      _hasLyrics = false;
      _lyricsStatus = 'Не удалось загрузить текст';
      notifyListeners();
    }
  }

  Future<void> reloadLyrics() async {
    final track = _current;
    if (track == null) return;
    _lyrics = [];
    _lyricsVersion++;
    _hasLyrics = false;
    _lyricsSynced = false;
    _lyricsStatus = 'Ищем текст…';
    notifyListeners();
    await _loadLyrics(track, _playToken);
  }

  Future<void> _loadPalette(Track track) async {
    final token = ++_paletteToken;
    try {
      final bytes = await api.imageBytes(track.cover);
      if (token != _paletteToken) return;
      final next = await paletteFromCoverBytes(bytes);
      if (token != _paletteToken) return;
      palette = next;
      notifyListeners();
    } catch (_) {
      if (token != _paletteToken) return;
      palette = StarlightPalette.defaultPalette;
      notifyListeners();
    }
  }

  void _updateLyricIndex() {
    if (_lyrics.isEmpty || !_lyricsSynced) {
      if (lyricIndex.value != -1) lyricIndex.value = -1;
      return;
    }
    final seconds = position.value.inMilliseconds / 1000.0 + 0.12;
    var next = -1;
    for (var i = _lyrics.length - 1; i >= 0; i--) {
      if (_lyrics[i].time <= seconds) {
        next = i;
        break;
      }
    }
    if (next != lyricIndex.value) lyricIndex.value = next;
  }

  Future<void> togglePlayPause() async {
    if (_current == null) {
      await suggestNextIfIdle();
      return;
    }
    if (_player.playing) {
      await _player.pause();
    } else {
      if (_audioState?.processingState == ProcessingState.completed) {
        await _player.seek(Duration.zero);
      }
      _playSilently();
    }
  }

  Future<void> seek(Duration target) async {
    if (_current == null) return;
    try {
      await _player.seek(target);
      position.value = target;
      _updateLyricIndex();
    } catch (_) {}
  }

  Future<void> next({bool auto = false}) async {
    if (_queue.isEmpty) return;
    if (auto && _repeatMode == 2) {
      await _player.seek(Duration.zero);
      _playSilently();
      return;
    }
    var nextIndex = _queueIndex;
    if (_shuffle && _queue.length > 1) {
      var candidate = _queueIndex;
      var attempts = 0;
      while (candidate == _queueIndex && attempts < 12) {
        candidate = Random().nextInt(_queue.length);
        attempts++;
      }
      nextIndex = candidate;
    } else {
      nextIndex = _queueIndex + 1;
      if (nextIndex >= _queue.length) {
        if (auto && _repeatMode == 0) {
          await _player.pause();
          await _player.seek(Duration.zero);
          notifyListeners();
          return;
        }
        nextIndex = 0;
      }
    }
    _queueIndex = nextIndex;
    await _startTrack(_queue[nextIndex]);
  }

  Future<void> previous() async {
    if (_queue.isEmpty) return;
    if (position.value.inSeconds > 3) {
      await seek(Duration.zero);
      return;
    }
    final prev = _queueIndex <= 0 ? _queue.length - 1 : _queueIndex - 1;
    _queueIndex = prev;
    await _startTrack(_queue[prev]);
  }

  Future<void> playQueueIndex(int index) async {
    if (index < 0 || index >= _queue.length) return;
    _queueIndex = index;
    await _startTrack(_queue[index]);
  }

  void toggleShuffle() {
    _shuffle = !_shuffle;
    notifyListeners();
  }

  void cycleRepeat() {
    _repeatMode = (_repeatMode + 1) % 3;
    notifyListeners();
  }

  void _scheduleCompletion() {
    if (_completionScheduled || _current == null) return;
    _completionScheduled = true;
    Future<void>.microtask(() async {
      try {
        await _onTrackCompleted();
      } finally {
        _completionScheduled = false;
      }
    });
  }

  Future<void> _onTrackCompleted() async {
    if (_current == null) return;
    if (_repeatMode == 2) {
      await _player.seek(Duration.zero);
      _playSilently();
      return;
    }
    final canContinue =
        _queue.isNotEmpty &&
        (_queue.length > 1 || _repeatMode == 1) &&
        (_shuffle || _repeatMode == 1 || _queueIndex < _queue.length - 1);
    if (!canContinue) {
      await _player.pause();
      await _player.seek(Duration.zero);
      notifyListeners();
      return;
    }
    await next(auto: true);
  }

  void _onTick() {
    if (_current != null &&
        (_audioState?.playing ?? false) &&
        _audioState?.processingState == ProcessingState.ready) {
      final id = _current!.id;
      _trackSeconds[id] = (_trackSeconds[id] ?? 0) + 1;
      final key = dayKey(DateTime.now());
      _daySeconds[key] = (_daySeconds[key] ?? 0) + 1;
      _tickCounter++;
      if (_tickCounter >= 10) {
        _tickCounter = 0;
        unawaited(persist());
        notifyListeners();
      }
    }
  }

  int get repeatGlyphMode => _repeatMode;

  void _playSilently() {
    if (_capturing) {
      notice.value = 'Микрофон занят. Включи музыку после записи или звонка.';
      return;
    }
    unawaited(_player.play().catchError((_) {}));
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _ticker?.cancel();
    unawaited(_micSub?.cancel());
    unawaited(_focusSub?.cancel());
    unawaited(_stateSub?.cancel());
    unawaited(_positionSub?.cancel());
    unawaited(_durationSub?.cancel());
    unawaited(_errorSub?.cancel());
    if (_initialized) {
      unawaited(_player.dispose());
      unawaited(persist());
    }
    position.dispose();
    duration.dispose();
    lyricIndex.dispose();
    notice.dispose();
    api.dispose();
    super.dispose();
  }
}
