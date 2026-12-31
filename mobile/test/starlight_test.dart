import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:starlight_player/core/adaptive.dart';
import 'package:starlight_player/core/formatters.dart';
import 'package:starlight_player/core/models.dart';
import 'package:starlight_player/core/palette.dart';

void main() {
  test('parses synced LRC lines with multiple timestamps', () {
    final lines = parseLrc(
      '[00:12.50][00:30.00] First line\n[01:05.123] Second line\n[ar:Artist]',
    );
    expect(lines.length, 3);
    expect(lines.first.time, closeTo(12.5, 0.001));
    expect(lines[1].time, closeTo(30.0, 0.001));
    expect(lines.last.time, closeTo(65.123, 0.001));
    expect(lines.last.text, 'Second line');
  });

  test('plain lyrics are kept in order without timestamps', () {
    final lines = parsePlainLyrics('\nFirst\nSecond\n');
    expect(lines.map((e) => e.text), ['First', 'Second']);
    expect(lines.every((e) => !e.synced), isTrue);
  });

  test('formatters and Russian plurals', () {
    expect(formatDuration(const Duration(minutes: 3, seconds: 7)), '3:07');
    expect(formatListening(65), '1 мин');
    expect(pluralTracks(1), '1 трек');
    expect(pluralTracks(2), '2 трека');
    expect(pluralTracks(5), '5 треков');
    expect(compactCount(999), '999');
    expect(compactCount(1000), '1 тыс.');
    expect(compactCount(142562), '143 тыс.');
    expect(compactCount(2229652), '2,2 млн');
    expect(followersLabel(1), '1 подписчик');
    expect(followersLabel(2), '2 подписчика');
    expect(followersLabel(5), '5 подписчиков');
    expect(followersLabel(142562), '143 тыс. подписчиков');
  });

  test('track keeps SoundCloud source metadata across persistence', () {
    final track = Track.fromJson({
      'id': 'sc_254111788',
      'source': 'soundcloud',
      'title': 'Harder, Better, Faster, Stronger',
      'artist': 'Daft Punk',
      'artist_id': '203812859',
      'cover': '/api/image?u=abc&sig=def',
      'stream': '/api/stream/sc_254111788?sig=abc',
      'url':
          'https://soundcloud.com/daftpunkofficialmusic/harder-better-faster',
      'duration': 30,
      'preview': true,
    });
    expect(track.artistId, '203812859');
    expect(track.preview, isTrue);
    expect(track.source, 'soundcloud');
    final restored = Track.fromJson(track.toJson());
    expect(restored.artistId, '203812859');
    expect(restored.preview, isTrue);
    expect(restored.artist, 'Daft Punk');
  });

  test('SoundCloud artist payload parses releases, reposts and tracks', () {
    final trackJson = {
      'id': 'sc_254111788',
      'source': 'soundcloud',
      'title': 'Harder, Better, Faster, Stronger',
      'artist': 'Daft Punk',
      'artist_id': '203812859',
      'cover': '/api/image?u=abc&sig=def',
      'stream': '/api/stream/sc_254111788?sig=abc',
      'url':
          'https://soundcloud.com/daftpunkofficialmusic/harder-better-faster',
      'duration': 30,
      'preview': true,
    };
    final playlistJson = {
      'id': '1393448752',
      'title': 'Homework (25th Anniversary Edition)',
      'artist': 'Daft Punk',
      'artist_id': '203812859',
      'cover': '/api/image?u=album&sig=abc',
      'track_count': 31,
      'duration': 5200,
      'kind': 'album',
      'is_album': true,
      'release_date': '1997-01-20T00:00:00Z',
      'label': '',
      'url': 'https://soundcloud.com/daftpunkofficialmusic/sets/homework-25th-anniversary',
      'tracks': [],
    };
    final data = SoundCloudArtistData.fromJson({
      'artist': {
        'id': '203812859',
        'name': 'Daft Punk',
        'username': 'Daft Punk',
        'full_name': '',
        'avatar': '/api/image?u=avatar&sig=abc',
        'followers': 142562,
        'track_count': 216,
        'playlist_count': 38,
        'reposts_count': 0,
        'verified': true,
        'city': '',
        'country': '',
        'description': '',
        'exact': true,
      },
      'tracks': [trackJson],
      'albums': [playlistJson],
      'playlists': [
        {
          ...playlistJson,
          'id': '2042574897',
          'title': 'DUMB',
          'is_album': false,
          'kind': 'playlist',
        },
      ],
      'reposts': [
        {'type': 'track', 'track': trackJson, 'reposted_at': ''},
        {
          'type': 'playlist',
          'playlist': {
            ...playlistJson,
            'id': '2042574897',
            'title': 'DUMB',
            'is_album': false,
            'kind': 'playlist',
          },
          'reposted_at': '',
        },
      ],
    });
    expect(data.artist.name, 'Daft Punk');
    expect(data.artist.verified, isTrue);
    expect(data.artist.exact, isTrue);
    expect(data.artist.handle, '@Daft Punk');
    expect(data.tracks.single.preview, isTrue);
    expect(data.albums.single.year, 1997);
    expect(data.albums.single.trackCount, 31);
    expect(data.playlists.single.isAlbum, isFalse);
    expect(data.reposts.first.track?.title, 'Harder, Better, Faster, Stronger');
    expect(data.reposts.last.playlist?.title, 'DUMB');
    expect(SearchSource.youtube.label, 'YouTube');
    expect(SearchSource.soundcloud.sourceKey, 'soundcloud');
    const bundle = SearchBundle(
      tracks: [],
      artists: [],
      artistsAvailable: false,
    );
    expect(bundle.artistsAvailable, isFalse);
  });

  test('default palette stays readable on white', () {
    final p = StarlightPalette.defaultPalette;
    expect(p.primary.computeLuminance(), lessThan(0.35));
    expect(p.swatches.length, 5);
  });

  Future<AdaptiveSpec> specFor(
    WidgetTester tester,
    Size size, {
    List<ui.DisplayFeature> features = const [],
  }) async {
    late AdaptiveSpec spec;
    await tester.pumpWidget(
      MediaQuery(
        data: MediaQueryData(size: size, displayFeatures: features),
        child: Builder(
          builder: (context) {
            spec = AdaptiveSpec.of(context);
            return const SizedBox.shrink();
          },
        ),
      ),
    );
    return spec;
  }

  testWidgets('phone and cover screen use compact bottom navigation', (
    tester,
  ) async {
    final phone = await specFor(tester, const Size(412, 915));
    expect(phone.useRail, isFalse);
    expect(phone.twoPanePlayer, isFalse);
    expect(phone.shortHeight, isFalse);

    final cover = await specFor(tester, const Size(344, 420));
    expect(cover.useRail, isFalse);
    expect(cover.twoPanePlayer, isFalse);
    expect(cover.shortHeight, isTrue);
  });

  testWidgets('unfolded flip and tablet switch to rail navigation', (
    tester,
  ) async {
    final flip = await specFor(tester, const Size(720, 1000));
    expect(flip.useRail, isTrue);
    expect(flip.twoPanePlayer, isFalse);
    expect(flip.extendedRail, isFalse);

    final tablet = await specFor(tester, const Size(1024, 768));
    expect(tablet.useRail, isTrue);
    expect(tablet.twoPanePlayer, isTrue);
    expect(tablet.extendedRail, isFalse);

    final desktop = await specFor(tester, const Size(1320, 860));
    expect(desktop.extendedRail, isTrue);
  });

  testWidgets('book-style fold splits the player around the hinge', (
    tester,
  ) async {
    const hinge = ui.DisplayFeature(
      bounds: Rect.fromLTWH(340, 0, 40, 1000),
      type: ui.DisplayFeatureType.hinge,
      state: ui.DisplayFeatureState.postureFlat,
    );
    final folded = await specFor(
      tester,
      const Size(720, 1000),
      features: const [hinge],
    );
    expect(folded.useRail, isTrue);
    expect(folded.verticalHinge, isTrue);
    expect(folded.twoPanePlayer, isTrue);
  });

  testWidgets('landscape fold keeps rail and two panes in a short window', (
    tester,
  ) async {
    final fold = await specFor(tester, const Size(900, 420));
    expect(fold.useRail, isTrue);
    expect(fold.twoPanePlayer, isTrue);
    expect(fold.shortHeight, isTrue);
  });
}
