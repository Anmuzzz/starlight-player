import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../core/player_controller.dart';
import '../widgets/common.dart';
import '../widgets/sheets.dart';
import '../widgets/track_tile.dart';

class PlaylistPage extends StatelessWidget {
  const PlaylistPage({super.key, required this.name});
  final String name;

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final tracks = controller.playlistTracks(name);
    return Scaffold(
      backgroundColor: Colors.transparent,
      body: SafeArea(
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(12, 8, 18, 6),
              child: Row(
                children: [
                  GlassIconButton(
                    icon: Icons.arrow_back_rounded,
                    tooltip: 'Назад',
                    onTap: () => Navigator.pop(context),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          name,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: Theme.of(context).textTheme.headlineSmall
                              ?.copyWith(fontSize: 22),
                        ),
                        const SizedBox(height: 2),
                        Text(
                          pluralTracks(tracks.length),
                          style: Theme.of(context).textTheme.bodySmall,
                        ),
                      ],
                    ),
                  ),
                  if (tracks.isNotEmpty)
                    FilledButton.icon(
                      onPressed: () =>
                          controller.playTrack(tracks.first, queue: tracks),
                      icon: const Icon(Icons.play_arrow_rounded, size: 20),
                      label: const Text('Слушать'),
                    ),
                ],
              ),
            ),
            Expanded(
              child: tracks.isEmpty
                  ? Center(
                      child: SingleChildScrollView(
                        padding: const EdgeInsets.only(bottom: 24),
                        child: EmptyState(
                          icon: Icons.playlist_add_rounded,
                          title: 'Плейлист пока пуст',
                          message: 'Открой любой трек и выбери «В плейлист» — он появится в этой подборке.',
                          actionLabel: 'Назад',
                          onAction: () => Navigator.pop(context),
                        ),
                      ),
                    )
                  : ListView.builder(
                      physics: const BouncingScrollPhysics(
                        parent: AlwaysScrollableScrollPhysics(),
                      ),
                      padding: const EdgeInsets.fromLTRB(18, 10, 18, 20),
                      itemCount: tracks.length,
                      itemBuilder: (context, index) {
                        final track = tracks[index];
                        return TrackTile(
                          track: track,
                          onTap: () =>
                              controller.playTrack(track, queue: tracks),
                          onMore: () => showTrackActionsSheet(
                            context,
                            track,
                            queue: tracks,
                            playlistName: name,
                          ),
                        );
                      },
                    ),
            ),
          ],
        ),
      ),
    );
  }
}
