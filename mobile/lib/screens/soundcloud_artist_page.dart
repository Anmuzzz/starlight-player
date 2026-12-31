import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/api_client.dart';
import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../widgets/common.dart';
import '../widgets/sheets.dart';
import '../widgets/soundcloud_artist_cards.dart';
import '../widgets/track_tile.dart';
import 'soundcloud_release_page.dart';

class SoundCloudArtistPage extends StatefulWidget {
  const SoundCloudArtistPage({
    super.key,
    required this.artistId,
    this.initialArtist,
  });

  final String artistId;
  final SoundCloudArtist? initialArtist;

  @override
  State<SoundCloudArtistPage> createState() => _SoundCloudArtistPageState();
}

class _SoundCloudArtistPageState extends State<SoundCloudArtistPage> {
  late final PlayerController _controller;
  SoundCloudArtist? _artist;
  SoundCloudArtistData? _data;
  bool _loading = true;
  String _error = '';
  int _request = 0;

  @override
  void initState() {
    super.initState();
    _controller = context.read<PlayerController>();
    _artist = widget.initialArtist;
    _load(initial: true);
  }

  @override
  void didUpdateWidget(covariant SoundCloudArtistPage oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.artistId != widget.artistId) {
      _request++;
      _artist = widget.initialArtist;
      _data = null;
      _error = '';
      _loading = true;
      _load(initial: true);
    }
  }

  Future<void> _load({bool initial = false}) async {
    final token = ++_request;
    if (initial) {
      _loading = true;
      _error = '';
    } else if (mounted) {
      setState(() {
        _loading = true;
        _error = '';
      });
    }
    try {
      final data = await _controller.fetchSoundCloudArtist(widget.artistId);
      if (!mounted || token != _request) return;
      setState(() {
        _data = data;
        _artist = data.artist;
        _loading = false;
      });
    } on ApiException catch (error) {
      if (!mounted || token != _request) return;
      setState(() {
        _loading = false;
        _error = error.message;
      });
    } catch (_) {
      if (!mounted || token != _request) return;
      setState(() {
        _loading = false;
        _error = 'Не удалось загрузить профиль артиста. Попробуй ещё раз.';
      });
    }
  }

  Future<void> _play(List<Track> tracks, {required bool shuffle}) async {
    if (tracks.isEmpty) return;
    final queue = List<Track>.from(tracks);
    if (shuffle) queue.shuffle();
    await _controller.playTrack(queue.first, queue: queue);
  }

  void _openRelease(SoundCloudPlaylist playlist) {
    Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => SoundCloudReleasePage(
          playlistId: playlist.id,
          initialPlaylist: playlist,
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final spec = AdaptiveSpec.of(context);
    final artist = _artist;
    return Scaffold(
      backgroundColor: Colors.transparent,
      body: SafeArea(
        child: Column(
          children: [
            Padding(
              padding: EdgeInsets.fromLTRB(
                spec.horizontalPadding,
                8,
                spec.horizontalPadding,
                4,
              ),
              child: PageWidth(
                maxWidth: spec.maxContentWidth,
                child: Row(
                  children: [
                    GlassIconButton(
                      icon: Icons.arrow_back_rounded,
                      tooltip: 'Назад',
                      onTap: () => Navigator.of(context).pop(),
                    ),
                    const SizedBox(width: 10),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            'Профиль артиста',
                            style: Theme.of(context).textTheme.headlineSmall
                                ?.copyWith(fontSize: 21),
                          ),
                          Text(
                            artist == null || artist.handle.isEmpty
                                ? 'SoundCloud'
                                : 'SoundCloud · ${artist.handle}',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(fontSize: 11.5),
                          ),
                        ],
                      ),
                    ),
                    GlassIconButton(
                      icon: Icons.refresh_rounded,
                      tooltip: 'Обновить профиль',
                      onTap: _loading ? null : () => _load(),
                    ),
                  ],
                ),
              ),
            ),
            Expanded(child: _buildBody(context, spec, artist)),
          ],
        ),
      ),
    );
  }

  Widget _buildBody(
    BuildContext context,
    AdaptiveSpec spec,
    SoundCloudArtist? artist,
  ) {
    if (artist == null) {
      return Center(
        child: _loading
            ? const LoadingPill(label: 'Открываем профиль SoundCloud…')
            : SingleChildScrollView(
                padding: const EdgeInsets.fromLTRB(20, 20, 20, 30),
                child: EmptyState(
                  icon: Icons.person_off_rounded,
                  title: 'Не удалось открыть профиль',
                  message: _error.isEmpty
                      ? 'SoundCloud не отдал данные этого артиста.'
                      : _error,
                  actionLabel: 'Повторить',
                  onAction: _load,
                ),
              ),
      );
    }
    final data = _data;
    final tracks = data?.tracks ?? const <Track>[];
    return PageWidth(
      maxWidth: spec.maxContentWidth,
      child: ListView(
        physics: const BouncingScrollPhysics(
          parent: AlwaysScrollableScrollPhysics(),
        ),
        padding: EdgeInsets.fromLTRB(
          spec.horizontalPadding,
          6,
          spec.horizontalPadding,
          32,
        ),
        children: [
          _ArtistHeroCard(
            artist: artist,
            tracks: tracks,
            onPlay: tracks.isEmpty ? null : () => _play(tracks, shuffle: false),
            onShuffle: tracks.isEmpty
                ? null
                : () => _play(tracks, shuffle: true),
          ),
          if (_loading && data == null)
            const Padding(
              padding: EdgeInsets.only(top: 18),
              child: Center(
                child: LoadingPill(
                  label: 'Загружаем релизы, перезаливы и треки…',
                ),
              ),
            )
          else if (_error.isNotEmpty && data == null)
            Padding(
              padding: const EdgeInsets.only(top: 16),
              child: _InlineError(message: _error, onRetry: _load),
            )
          else if (data != null) ...[
            if (_error.isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: 14),
                child: _InlineError(
                  message: _error,
                  onRetry: _load,
                  compact: true,
                ),
              ),
            _buildAlbums(context, data.albums),
            _buildReposts(context, data.reposts),
            if (data.playlists.isNotEmpty)
              _buildPlaylists(context, data.playlists),
            _buildTracks(context, artist, data.tracks),
          ],
        ],
      ),
    );
  }

  Widget _buildAlbums(BuildContext context, List<SoundCloudPlaylist> albums) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SectionHeader(title: 'Альбомы и релизы'),
        if (albums.isEmpty)
          const _EmptySection(
            icon: Icons.album_outlined,
            text: 'У артиста пока нет загруженных релизов.',
          )
        else
          _ReleaseRow(items: albums, onOpen: _openRelease),
      ],
    );
  }

  Widget _buildPlaylists(
    BuildContext context,
    List<SoundCloudPlaylist> playlists,
  ) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SectionHeader(title: 'Плейлисты'),
        _ReleaseRow(
          items: playlists,
          onOpen: _openRelease,
          showPlaylistLabel: true,
        ),
      ],
    );
  }

  Widget _buildReposts(BuildContext context, List<SoundCloudRepost> reposts) {
    final items = reposts
        .where((repost) => repost.track != null || repost.playlist != null)
        .toList(growable: false);
    final trackQueue = items
        .map((repost) => repost.track)
        .whereType<Track>()
        .toList(growable: false);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SectionHeader(title: 'Перезаливы'),
        if (items.isEmpty)
          const _EmptySection(
            icon: Icons.repeat_rounded,
            text: 'Перезаливов пока нет — артист ещё ничего не репостнул.',
          )
        else
          SizedBox(
            height: _horizontalCardHeight(context),
            child: ListView.separated(
              scrollDirection: Axis.horizontal,
              physics: const BouncingScrollPhysics(),
              padding: const EdgeInsets.symmetric(horizontal: 2),
              itemCount: items.length,
              separatorBuilder: (context, index) => const SizedBox(width: 10),
              itemBuilder: (context, index) {
                final repost = items[index];
                final track = repost.track;
                final playlist = repost.playlist;
                if (track != null) {
                  return _RepostCard(
                    title: track.title,
                    subtitle: 'Трек · ${track.safeArtist}',
                    cover: track.cover,
                    onTap: () =>
                        _controller.playTrack(track, queue: trackQueue),
                  );
                }
                if (playlist != null) {
                  return _RepostCard(
                    title: playlist.title,
                    subtitle: '${playlist.typeLabel} · ${playlist.artist}',
                    cover: playlist.cover,
                    onTap: () => _openRelease(playlist),
                  );
                }
                return const SizedBox.shrink();
              },
            ),
          ),
      ],
    );
  }

  Widget _buildTracks(
    BuildContext context,
    SoundCloudArtist artist,
    List<Track> tracks,
  ) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SectionHeader(title: 'Треки'),
        if (tracks.isEmpty)
          const _EmptySection(
            icon: Icons.music_off_rounded,
            text: 'У артиста нет доступных для прослушивания треков.',
          )
        else ...[
          if (artist.trackCount > tracks.length)
            Padding(
              padding: const EdgeInsets.fromLTRB(4, 0, 4, 10),
              child: Text(
                'Показано ${tracks.length} из ${artist.trackCount} треков',
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(fontSize: 11.5),
              ),
            ),
          for (final track in tracks)
            TrackTile(
              track: track,
              onTap: () => _controller.playTrack(track, queue: tracks),
              onMore: () =>
                  showTrackActionsSheet(context, track, queue: tracks),
            ),
        ],
      ],
    );
  }
}

double _horizontalCardHeight(BuildContext context) {
  final scale = MediaQuery.textScalerOf(context)
      .scale(1)
      .clamp(1.0, 2.0)
      .toDouble();
  return 226 + (scale - 1) * 76;
}

class _ArtistHeroCard extends StatelessWidget {
  const _ArtistHeroCard({
    required this.artist,
    required this.tracks,
    required this.onPlay,
    required this.onShuffle,
  });

  final SoundCloudArtist artist;
  final List<Track> tracks;
  final VoidCallback? onPlay;
  final VoidCallback? onShuffle;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final hasPreview = tracks.any((track) => track.preview);
    final description = artist.description.trim();
    return GlassCard(
      strong: true,
      radius: 30,
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 15),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              SoundCloudAvatar(
                artist: artist,
                size: 84,
                heroTag: 'sc-artist-avatar-${artist.id}',
              ),
              const SizedBox(width: 13),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Flexible(
                          child: Text(
                            artist.name,
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.headlineSmall
                                ?.copyWith(fontSize: 23, height: 1.08),
                          ),
                        ),
                        if (artist.verified) ...[
                          const SizedBox(width: 6),
                          Tooltip(
                            message: 'Подтверждённый артист SoundCloud',
                            child: Icon(
                              Icons.verified_rounded,
                              size: 19,
                              color: scheme.primary,
                              semanticLabel: 'Подтверждённый артист',
                            ),
                          ),
                        ],
                      ],
                    ),
                    if (artist.handle.isNotEmpty) ...[
                      const SizedBox(height: 3),
                      Text(
                        artist.handle,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.bodySmall?.copyWith(
                          fontSize: 12,
                          color: scheme.primary,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ],
                    if (artist.location.isNotEmpty) ...[
                      const SizedBox(height: 3),
                      Row(
                        children: [
                          Icon(
                            Icons.location_on_outlined,
                            size: 13,
                            color: scheme.onSurfaceVariant,
                          ),
                          const SizedBox(width: 3),
                          Expanded(
                            child: Text(
                              artist.location,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: Theme.of(context).textTheme.bodySmall
                                  ?.copyWith(fontSize: 11.5),
                            ),
                          ),
                        ],
                      ),
                    ],
                    const SizedBox(height: 9),
                    Wrap(
                      spacing: 16,
                      runSpacing: 7,
                      children: [
                        _ArtistStat(
                          value: compactCount(artist.followers),
                          label: 'Подписчики',
                        ),
                        _ArtistStat(
                          value: compactCount(artist.trackCount),
                          label: 'Треки',
                        ),
                        _ArtistStat(
                          value: compactCount(artist.playlistCount),
                          label: 'Плейлисты',
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ],
          ),
          if (description.isNotEmpty) ...[
            const SizedBox(height: 13),
            Text(
              description,
              maxLines: 4,
              overflow: TextOverflow.ellipsis,
              style: Theme.of(context).textTheme.bodySmall
                  ?.copyWith(fontSize: 12, height: 1.4),
            ),
          ],
          if (onPlay != null) ...[
            const SizedBox(height: 14),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                FilledButton.icon(
                  onPressed: onPlay,
                  icon: const Icon(Icons.play_arrow_rounded, size: 20),
                  label: const Text('Слушать'),
                ),
                OutlinedButton.icon(
                  onPressed: onShuffle,
                  icon: const Icon(Icons.shuffle_rounded, size: 18),
                  label: const Text('Перемешать'),
                ),
              ],
            ),
          ],
          if (hasPreview) ...[
            const SizedBox(height: 10),
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Icon(
                  Icons.info_outline_rounded,
                  size: 15,
                  color: scheme.onSurfaceVariant,
                ),
                const SizedBox(width: 6),
                Expanded(
                  child: Text(
                    'Часть треков SoundCloud доступна только короткими фрагментами — они отмечены в списке.',
                    style: Theme.of(context).textTheme.bodySmall
                        ?.copyWith(fontSize: 11, height: 1.3),
                  ),
                ),
              ],
            ),
          ],
        ],
      ),
    );
  }
}

class _ArtistStat extends StatelessWidget {
  const _ArtistStat({required this.value, required this.label});
  final String value;
  final String label;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(
          value,
          style: Theme.of(context).textTheme.titleSmall
              ?.copyWith(fontSize: 14.5, fontWeight: FontWeight.w800),
        ),
        Text(
          label,
          style: Theme.of(context).textTheme.bodySmall
              ?.copyWith(fontSize: 10.5, height: 1.2),
        ),
      ],
    );
  }
}

class _ReleaseRow extends StatelessWidget {
  const _ReleaseRow({
    required this.items,
    required this.onOpen,
    this.showPlaylistLabel = false,
  });

  final List<SoundCloudPlaylist> items;
  final ValueChanged<SoundCloudPlaylist> onOpen;
  final bool showPlaylistLabel;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      height: _horizontalCardHeight(context),
      child: ListView.separated(
        scrollDirection: Axis.horizontal,
        physics: const BouncingScrollPhysics(),
        padding: const EdgeInsets.symmetric(horizontal: 2),
        itemCount: items.length,
        separatorBuilder: (context, index) => const SizedBox(width: 10),
        itemBuilder: (context, index) {
          final item = items[index];
          final leading = showPlaylistLabel
              ? 'Плейлист'
              : item.year != null
              ? '${item.year}'
              : item.typeLabel;
          final subtitle = '$leading · ${pluralTracks(item.trackCount)}';
          return _ReleaseCard(
            title: item.title,
            subtitle: subtitle,
            cover: item.cover,
            onTap: () => onOpen(item),
          );
        },
      ),
    );
  }
}

class _ReleaseCard extends StatelessWidget {
  const _ReleaseCard({
    required this.title,
    required this.subtitle,
    required this.cover,
    required this.onTap,
  });

  final String title;
  final String subtitle;
  final String cover;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 156,
      child: GlassCard(
        onTap: onTap,
        padding: const EdgeInsets.all(8),
        radius: 24,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: [
            CoverArt(coverPath: cover, size: 140, radius: 20),
            const SizedBox(height: 9),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3),
              child: Text(
                title,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.titleSmall
                    ?.copyWith(fontSize: 13.5, height: 1.2),
              ),
            ),
            const SizedBox(height: 3),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3),
              child: Text(
                subtitle,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(fontSize: 11.5),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _RepostCard extends StatelessWidget {
  const _RepostCard({
    required this.title,
    required this.subtitle,
    required this.cover,
    required this.onTap,
  });

  final String title;
  final String subtitle;
  final String cover;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return SizedBox(
      width: 156,
      child: GlassCard(
        onTap: onTap,
        padding: const EdgeInsets.all(8),
        radius: 24,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: [
            Stack(
              children: [
                CoverArt(coverPath: cover, size: 140, radius: 20),
                Positioned(
                  right: 6,
                  bottom: 6,
                  child: Container(
                    width: 28,
                    height: 28,
                    decoration: BoxDecoration(
                      color: scheme.primary,
                      shape: BoxShape.circle,
                      border: Border.all(
                        color: scheme.surface.withValues(alpha: 0.55),
                        width: 2,
                      ),
                    ),
                    child: const Icon(
                      Icons.repeat_rounded,
                      size: 15,
                      color: Colors.white,
                    ),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 9),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3),
              child: Text(
                title,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.titleSmall
                    ?.copyWith(fontSize: 13.5, height: 1.2),
              ),
            ),
            const SizedBox(height: 3),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3),
              child: Text(
                subtitle,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(fontSize: 11.5),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _EmptySection extends StatelessWidget {
  const _EmptySection({required this.icon, required this.text});
  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return GlassCard(
      radius: 20,
      padding: const EdgeInsets.all(14),
      child: Row(
        children: [
          Icon(icon, size: 20, color: scheme.onSurfaceVariant),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              text,
              style: Theme.of(context).textTheme.bodySmall
                  ?.copyWith(fontSize: 12, height: 1.35),
            ),
          ),
        ],
      ),
    );
  }
}

class _InlineError extends StatelessWidget {
  const _InlineError({
    required this.message,
    required this.onRetry,
    this.compact = false,
  });
  final String message;
  final VoidCallback onRetry;
  final bool compact;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return GlassCard(
      radius: 20,
      padding: EdgeInsets.all(compact ? 10 : 14),
      child: Row(
        children: [
          Icon(
            Icons.cloud_off_rounded,
            size: 20,
            color: scheme.onSurfaceVariant,
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              message,
              style: Theme.of(context).textTheme.bodySmall
                  ?.copyWith(fontSize: 12, height: 1.35),
            ),
          ),
          TextButton(onPressed: onRetry, child: const Text('Повторить')),
        ],
      ),
    );
  }
}
