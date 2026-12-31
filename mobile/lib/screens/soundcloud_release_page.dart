import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/api_client.dart';
import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../widgets/common.dart';
import '../widgets/sheets.dart';
import '../widgets/track_tile.dart';
import 'soundcloud_artist_page.dart';

class SoundCloudReleasePage extends StatefulWidget {
  const SoundCloudReleasePage({
    super.key,
    required this.playlistId,
    this.initialPlaylist,
  });

  final String playlistId;
  final SoundCloudPlaylist? initialPlaylist;

  @override
  State<SoundCloudReleasePage> createState() => _SoundCloudReleasePageState();
}

class _SoundCloudReleasePageState extends State<SoundCloudReleasePage> {
  late final PlayerController _controller;
  SoundCloudPlaylist? _playlist;
  bool _loading = true;
  String _error = '';
  int _request = 0;

  @override
  void initState() {
    super.initState();
    _controller = context.read<PlayerController>();
    _playlist = widget.initialPlaylist;
    _load(initial: true);
  }

  @override
  void didUpdateWidget(covariant SoundCloudReleasePage oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.playlistId != widget.playlistId) {
      _request++;
      _playlist = widget.initialPlaylist;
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
      final playlist = await _controller.fetchSoundCloudPlaylist(
        widget.playlistId,
      );
      if (!mounted || token != _request) return;
      setState(() {
        _playlist = playlist;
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
        _error = 'Не удалось загрузить релиз. Попробуй ещё раз.';
      });
    }
  }

  void _openArtist() {
    final playlist = _playlist;
    if (playlist == null || playlist.artistId.isEmpty) return;
    Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => SoundCloudArtistPage(artistId: playlist.artistId),
      ),
    );
  }

  Future<void> _play(List<Track> tracks, {required bool shuffle}) async {
    if (tracks.isEmpty) return;
    final queue = List<Track>.from(tracks);
    if (shuffle) {
      queue.shuffle();
    }
    await _controller.playTrack(queue.first, queue: queue);
  }

  @override
  Widget build(BuildContext context) {
    final spec = AdaptiveSpec.of(context);
    final scheme = Theme.of(context).colorScheme;
    final playlist = _playlist;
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
                            playlist?.typeLabel ?? 'Релиз',
                            style: Theme.of(context).textTheme.headlineSmall
                                ?.copyWith(fontSize: 21),
                          ),
                          Text(
                            playlist?.title ?? 'SoundCloud',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(fontSize: 11.5),
                          ),
                        ],
                      ),
                    ),
                    if (playlist != null && playlist.artistId.isNotEmpty)
                      GlassIconButton(
                        icon: Icons.person_search_rounded,
                        tooltip: 'Открыть профиль артиста',
                        onTap: _openArtist,
                      ),
                    const SizedBox(width: 6),
                    GlassIconButton(
                      icon: Icons.refresh_rounded,
                      tooltip: 'Обновить релиз',
                      onTap: _loading ? null : () => _load(),
                    ),
                  ],
                ),
              ),
            ),
            Expanded(
              child: playlist == null
                  ? Center(
                      child: _loading
                          ? const LoadingPill(
                              label: 'Загружаем релиз из SoundCloud…',
                            )
                          : SingleChildScrollView(
                              padding: const EdgeInsets.fromLTRB(
                                20,
                                20,
                                20,
                                30,
                              ),
                              child: EmptyState(
                                icon: Icons.album_outlined,
                                title: 'Не удалось открыть релиз',
                                message: _error.isEmpty
                                    ? 'SoundCloud не отдал данные этого релиза.'
                                    : _error,
                                actionLabel: 'Повторить',
                                onAction: _load,
                              ),
                            ),
                    )
                  : PageWidth(
                      maxWidth: spec.maxContentWidth,
                      child: _buildRelease(context, spec, scheme, playlist),
                    ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildRelease(
    BuildContext context,
    AdaptiveSpec spec,
    ColorScheme scheme,
    SoundCloudPlaylist playlist,
  ) {
    final tracks = playlist.tracks;
    final hasPreview = tracks.any((track) => track.preview);
    final hasUnavailable =
        tracks.isNotEmpty && tracks.length < playlist.trackCount;
    final note = [
      if (hasPreview) 'SoundCloud отдаёт часть треков короткими фрагментами — они отмечены в списке.',
      if (hasUnavailable) 'Недоступные для стриминга треки не попали в список.',
    ].join(' ');
    return ListView.builder(
      physics: const BouncingScrollPhysics(
        parent: AlwaysScrollableScrollPhysics(),
      ),
      padding: EdgeInsets.fromLTRB(
        spec.horizontalPadding,
        6,
        spec.horizontalPadding,
        28,
      ),
      itemCount: tracks.length + 1,
      itemBuilder: (context, index) {
        if (index == 0) {
          return Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              GlassCard(
                strong: true,
                radius: 28,
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        CoverArt(
                          coverPath: playlist.cover,
                          size: 112,
                          radius: 24,
                        ),
                        const SizedBox(width: 15),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(
                                  horizontal: 9,
                                  vertical: 4,
                                ),
                                decoration: BoxDecoration(
                                  color: scheme.secondaryContainer,
                                  borderRadius: BorderRadius.circular(9),
                                ),
                                child: Text(
                                  playlist.typeLabel,
                                  style: TextStyle(
                                    fontSize: 10.5,
                                    fontWeight: FontWeight.w800,
                                    color: scheme.onSecondaryContainer,
                                  ),
                                ),
                              ),
                              const SizedBox(height: 7),
                              Text(
                                playlist.title,
                                maxLines: 3,
                                overflow: TextOverflow.ellipsis,
                                style: Theme.of(context).textTheme.headlineSmall
                                    ?.copyWith(fontSize: 22, height: 1.12),
                              ),
                              const SizedBox(height: 5),
                              Text(
                                playlist.artist,
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: Theme.of(context).textTheme.titleSmall
                                    ?.copyWith(fontSize: 13.5),
                              ),
                              const SizedBox(height: 6),
                              Text(
                                [
                                  if (playlist.year != null) '${playlist.year}',
                                  pluralTracks(playlist.trackCount),
                                  if (playlist.label.trim().isNotEmpty)
                                    playlist.label.trim(),
                                ].join(' · '),
                                maxLines: 2,
                                overflow: TextOverflow.ellipsis,
                                style: Theme.of(context).textTheme.bodySmall
                                    ?.copyWith(fontSize: 11.5, height: 1.3),
                              ),
                            ],
                          ),
                        ),
                      ],
                    ),
                    if (tracks.isNotEmpty) ...[
                      const SizedBox(height: 14),
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: [
                          FilledButton.icon(
                            onPressed: () => _play(tracks, shuffle: false),
                            icon: const Icon(
                              Icons.play_arrow_rounded,
                              size: 20,
                            ),
                            label: const Text('Слушать'),
                          ),
                          OutlinedButton.icon(
                            onPressed: () => _play(tracks, shuffle: true),
                            icon: const Icon(Icons.shuffle_rounded, size: 18),
                            label: const Text('Перемешать'),
                          ),
                        ],
                      ),
                    ],
                    if (note.isNotEmpty) ...[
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
                              note,
                              style: Theme.of(context).textTheme.bodySmall
                                  ?.copyWith(fontSize: 11, height: 1.3),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ],
                ),
              ),
              if (_loading)
                const Padding(
                  padding: EdgeInsets.only(top: 16),
                  child: Center(
                    child: LoadingPill(label: 'Загружаем полный трек-лист…'),
                  ),
                )
              else if (_error.isNotEmpty)
                Padding(
                  padding: const EdgeInsets.only(top: 14),
                  child: GlassCard(
                    radius: 20,
                    padding: const EdgeInsets.all(14),
                    child: Row(
                      children: [
                        Icon(
                          Icons.cloud_off_rounded,
                          color: scheme.onSurfaceVariant,
                          size: 20,
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Text(
                            _error,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(height: 1.35),
                          ),
                        ),
                        TextButton(
                          onPressed: _load,
                          child: const Text('Повторить'),
                        ),
                      ],
                    ),
                  ),
                )
              else if (tracks.isEmpty)
                Padding(
                  padding: const EdgeInsets.only(top: 14),
                  child: GlassCard(
                    radius: 20,
                    padding: const EdgeInsets.all(14),
                    child: Row(
                      children: [
                        Icon(
                          Icons.music_off_rounded,
                          color: scheme.onSurfaceVariant,
                          size: 20,
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Text(
                            'В этом релизе нет доступных для прослушивания треков.',
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(height: 1.35),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              if (tracks.isNotEmpty)
                Padding(
                  padding: const EdgeInsets.fromLTRB(4, 20, 4, 8),
                  child: Row(
                    children: [
                      Expanded(
                        child: Text(
                          'Трек-лист',
                          style: Theme.of(context).textTheme.titleLarge
                              ?.copyWith(fontSize: 20),
                        ),
                      ),
                      Text(
                        tracks.length < playlist.trackCount
                            ? 'Доступно ${tracks.length} из ${playlist.trackCount}'
                            : pluralTracks(tracks.length),
                        style: Theme.of(context).textTheme.bodySmall
                            ?.copyWith(fontSize: 11.5),
                      ),
                    ],
                  ),
                ),
            ],
          );
        }
        final track = tracks[index - 1];
        return TrackTile(
          track: track,
          onTap: () => _controller.playTrack(track, queue: tracks),
          onMore: () => showTrackActionsSheet(context, track, queue: tracks),
        );
      },
    );
  }
}
