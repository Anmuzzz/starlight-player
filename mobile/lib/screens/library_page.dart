import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import '../widgets/common.dart';
import '../widgets/sheets.dart';
import '../widgets/track_tile.dart';
import 'playlist_page.dart';

class LibraryPage extends StatefulWidget {
  const LibraryPage({super.key, required this.onNavigate});
  final ValueChanged<int> onNavigate;

  @override
  State<LibraryPage> createState() => _LibraryPageState();
}

class _LibraryPageState extends State<LibraryPage> {
  int _tab = 0;

  Future<void> _createPlaylist() async {
    final created = await showCreatePlaylistDialog(context);
    if (created && mounted) setState(() => _tab = 2);
  }

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final spec = AdaptiveSpec.of(context);
    final horizontal = spec.horizontalPadding;
    final library = controller.library;
    final favorites = controller.favoriteTracks;
    final playlists = controller.playlists;

    return Column(
      children: [
        Padding(
          padding: EdgeInsets.fromLTRB(horizontal, 14, horizontal, 0),
          child: PageWidth(
            maxWidth: spec.maxContentWidth,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            'Медиатека',
                            style: Theme.of(context).textTheme.displaySmall
                                ?.copyWith(fontSize: 30),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            '${pluralTracks(library.length)} · ${favorites.length} в избранном',
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(fontSize: 12.5),
                          ),
                        ],
                      ),
                    ),
                    if (library.isNotEmpty)
                      Padding(
                        padding: const EdgeInsets.only(right: 8),
                        child: GlassIconButton(
                          icon: Icons.shuffle_rounded,
                          iconSize: 21,
                          tooltip: 'Перемешать медиатеку',
                          onTap: controller.playShuffleLibrary,
                        ),
                      ),
                    GlassIconButton(
                      icon: Icons.playlist_add_rounded,
                      iconSize: 23,
                      tooltip: 'Новый плейлист',
                      onTap: _createPlaylist,
                    ),
                  ],
                ),
                const SizedBox(height: 14),
                SoftTabs(
                  labels: const ['Треки', 'Любимые', 'Плейлисты'],
                  selected: _tab,
                  onChanged: (value) => setState(() => _tab = value),
                ),
                const SizedBox(height: 12),
              ],
            ),
          ),
        ),
        Expanded(
          child: Padding(
            padding: EdgeInsets.fromLTRB(horizontal, 0, horizontal, 0),
            child: PageWidth(
              maxWidth: spec.maxContentWidth,
              child: _buildBody(
                context,
                controller,
                library,
                favorites,
                playlists,
              ),
            ),
          ),
        ),
      ],
    );
  }

  Widget _buildBody(
    BuildContext context,
    PlayerController controller,
    List<Track> library,
    List<Track> favorites,
    List<PlaylistInfo> playlists,
  ) {
    if (_tab == 0) {
      if (library.isEmpty) {
        return Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.only(bottom: 24),
            child: EmptyState(
              icon: Icons.library_music_rounded,
              title: 'Медиатека пока пуста',
              message: 'Найди любимую музыку через поиск — треки, которые ты слушаешь, будут собираться здесь.',
              actionLabel: 'Найти музыку',
              onAction: () => widget.onNavigate(1),
            ),
          ),
        );
      }
      return ListView.builder(
        physics: const BouncingScrollPhysics(
          parent: AlwaysScrollableScrollPhysics(),
        ),
        padding: const EdgeInsets.only(bottom: 16),
        itemCount: library.length,
        itemBuilder: (context, index) {
          final track = library[index];
          return TrackTile(
            track: track,
            onTap: () => controller.playTrack(track, queue: controller.library),
            onMore: () => showTrackActionsSheet(
              context,
              track,
              queue: controller.library,
            ),
          );
        },
      );
    }
    if (_tab == 1) {
      if (favorites.isEmpty) {
        return Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.only(bottom: 24),
            child: EmptyState(
              icon: Icons.favorite_border_rounded,
              title: 'Любимых треков пока нет',
              message: 'Нажми на сердечко у трека в поиске, медиатеке или плеере — он появится здесь.',
              actionLabel: controller.library.isEmpty
                  ? 'Найти музыку'
                  : 'Открыть треки',
              onAction: () => controller.library.isEmpty
                  ? widget.onNavigate(1)
                  : setState(() => _tab = 0),
            ),
          ),
        );
      }
      return ListView.builder(
        physics: const BouncingScrollPhysics(
          parent: AlwaysScrollableScrollPhysics(),
        ),
        padding: const EdgeInsets.only(bottom: 16),
        itemCount: favorites.length,
        itemBuilder: (context, index) {
          final track = favorites[index];
          return TrackTile(
            track: track,
            onTap: () =>
                controller.playTrack(track, queue: controller.favoriteTracks),
            onMore: () => showTrackActionsSheet(
              context,
              track,
              queue: controller.favoriteTracks,
            ),
          );
        },
      );
    }
    if (playlists.isEmpty) {
      return Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.only(bottom: 24),
          child: EmptyState(
            icon: Icons.queue_music_rounded,
            title: 'Своих плейлистов пока нет',
            message: 'Создай подборку для дороги, тренировки или вечера — и добавляй в неё треки.',
            actionLabel: 'Создать плейлист',
            onAction: _createPlaylist,
          ),
        ),
      );
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        OutlinedButton.icon(
          onPressed: _createPlaylist,
          icon: const Icon(Icons.add_rounded, size: 20),
          label: const Text('Новый плейлист'),
        ),
        const SizedBox(height: 10),
        Expanded(
          child: ListView.builder(
            physics: const BouncingScrollPhysics(
              parent: AlwaysScrollableScrollPhysics(),
            ),
            padding: const EdgeInsets.only(bottom: 16),
            itemCount: playlists.length,
            itemBuilder: (context, index) {
              final playlist = playlists[index];
              final scheme = Theme.of(context).colorScheme;
              final colors = StarlightTheme.colors(context);
              return Padding(
                padding: const EdgeInsets.only(bottom: 10),
                child: GlassCard(
                  onTap: () => Navigator.of(context).push(
                    MaterialPageRoute<void>(
                      builder: (_) => PlaylistPage(name: playlist.name),
                    ),
                  ),
                  padding: const EdgeInsets.all(12),
                  radius: 22,
                  child: Row(
                    children: [
                      Container(
                        width: 56,
                        height: 56,
                        decoration: BoxDecoration(
                          borderRadius: BorderRadius.circular(17),
                          gradient: LinearGradient(
                            colors: [
                              scheme.primaryContainer,
                              colors.heroEnd.withValues(alpha: 0.75),
                            ],
                          ),
                        ),
                        child: Icon(
                          Icons.queue_music_rounded,
                          color: scheme.primary,
                          size: 26,
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              playlist.name,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: Theme.of(context).textTheme.titleMedium
                                  ?.copyWith(fontSize: 15.5),
                            ),
                            const SizedBox(height: 3),
                            Text(
                              pluralTracks(playlist.count),
                              style: Theme.of(context).textTheme.bodySmall,
                            ),
                          ],
                        ),
                      ),
                      Icon(
                        Icons.chevron_right_rounded,
                        color: scheme.onSurfaceVariant,
                        size: 24,
                      ),
                    ],
                  ),
                ),
              );
            },
          ),
        ),
      ],
    );
  }
}
