import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import 'common.dart';

Future<void> showQueueSheet(BuildContext context) async {
  final controller = context.read<PlayerController>();
  await showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    backgroundColor: Colors.transparent,
    barrierColor: controller.palette.scrim,
    builder: (sheetContext) {
      final screen = MediaQuery.sizeOf(sheetContext);
      return SizedBox(
        height: math.min(screen.height * 0.78, 720),
        child: _QueueSheet(controller: controller),
      );
    },
  );
}

class _SheetSurface extends StatelessWidget {
  const _SheetSurface({required this.child});
  final Widget child;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightTheme.colors(context);
    return Container(
      decoration: BoxDecoration(
        color: colors.glassStrong,
        borderRadius: const BorderRadius.vertical(top: Radius.circular(30)),
        border: Border.fromBorderSide(BorderSide(color: colors.glassBorder)),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withValues(alpha: 0.16),
            blurRadius: 40,
            offset: const Offset(0, -8),
          ),
        ],
      ),
      child: Column(
        children: [
          const SizedBox(height: 10),
          Container(
            width: 38,
            height: 4,
            decoration: BoxDecoration(
              color: Theme.of(context).colorScheme.onSurface
                  .withValues(alpha: 0.18),
              borderRadius: BorderRadius.circular(4),
            ),
          ),
          const SizedBox(height: 4),
          Expanded(child: child),
        ],
      ),
    );
  }
}

class _QueueSheet extends StatelessWidget {
  const _QueueSheet({required this.controller});
  final PlayerController controller;

  @override
  Widget build(BuildContext context) {
    return _SheetSurface(
      child: ListenableBuilder(
        listenable: controller,
        builder: (context, _) {
          final queue = controller.queue;
          final scheme = Theme.of(context).colorScheme;
          return Column(
            children: [
              Padding(
                padding: const EdgeInsets.fromLTRB(22, 8, 12, 10),
                child: Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            'Очередь',
                            style: Theme.of(context).textTheme.headlineSmall,
                          ),
                          const SizedBox(height: 3),
                          Text(
                            pluralTracks(queue.length),
                            style: Theme.of(context).textTheme.bodySmall,
                          ),
                        ],
                      ),
                    ),
                    IconButton(
                      onPressed: () => Navigator.pop(context),
                      tooltip: 'Закрыть',
                      icon: const Icon(Icons.close_rounded),
                    ),
                  ],
                ),
              ),
              Divider(height: 1, color: StarlightTheme.colors(context).divider),
              Expanded(
                child: queue.isEmpty
                    ? EmptyState(
                        icon: Icons.queue_music_rounded,
                        title: 'Очередь пуста',
                        message: 'Найди трек и нажми на него — он появится здесь вместе с соседними результатами.',
                        actionLabel: 'Закрыть',
                        onAction: () => Navigator.pop(context),
                      )
                    : ListView.builder(
                        padding: const EdgeInsets.fromLTRB(12, 10, 12, 20),
                        itemCount: queue.length,
                        itemBuilder: (context, index) {
                          final track = queue[index];
                          final active = index == controller.queueIndex;
                          return Padding(
                            padding: const EdgeInsets.only(bottom: 6),
                            child: Material(
                              color: active
                                  ? scheme.primaryContainer.withValues(
                                      alpha: 0.74,
                                    )
                                  : Colors.transparent,
                              borderRadius: BorderRadius.circular(18),
                              child: InkWell(
                                borderRadius: BorderRadius.circular(18),
                                onTap: () {
                                  controller.playQueueIndex(index);
                                  Navigator.pop(context);
                                },
                                child: Padding(
                                  padding: const EdgeInsets.all(8),
                                  child: Row(
                                    children: [
                                      SizedBox(
                                        width: 26,
                                        child: Text(
                                          active ? '♪' : '${index + 1}',
                                          textAlign: TextAlign.center,
                                          style: TextStyle(
                                            color: active
                                                ? scheme.primary
                                                : scheme.onSurfaceVariant,
                                            fontWeight: FontWeight.w700,
                                            fontSize: 13,
                                          ),
                                        ),
                                      ),
                                      const SizedBox(width: 4),
                                      CoverArt(
                                        coverPath: track.cover,
                                        size: 44,
                                        radius: 12,
                                      ),
                                      const SizedBox(width: 11),
                                      Expanded(
                                        child: Column(
                                          crossAxisAlignment:
                                              CrossAxisAlignment.start,
                                          children: [
                                            Text(
                                              track.title,
                                              maxLines: 1,
                                              overflow: TextOverflow.ellipsis,
                                              style: Theme.of(context)
                                                  .textTheme
                                                  .titleSmall
                                                  ?.copyWith(
                                                    fontSize: 13.5,
                                                    color: active
                                                        ? scheme
                                                              .onPrimaryContainer
                                                        : scheme.onSurface,
                                                  ),
                                            ),
                                            const SizedBox(height: 2),
                                            Text(
                                              '${track.safeArtist} · ${formatSeconds(track.duration)}',
                                              maxLines: 1,
                                              overflow: TextOverflow.ellipsis,
                                              style: Theme.of(context)
                                                  .textTheme
                                                  .bodySmall
                                                  ?.copyWith(fontSize: 11.5),
                                            ),
                                          ],
                                        ),
                                      ),
                                      if (active && controller.isPlaying)
                                        Icon(
                                          Icons.graphic_eq_rounded,
                                          color: scheme.primary,
                                          size: 19,
                                        ),
                                    ],
                                  ),
                                ),
                              ),
                            ),
                          );
                        },
                      ),
              ),
            ],
          );
        },
      ),
    );
  }
}

Future<void> showAddToPlaylistSheet(BuildContext context, Track track) async {
  final controller = context.read<PlayerController>();
  await showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    backgroundColor: Colors.transparent,
    barrierColor: controller.palette.scrim,
    builder: (sheetContext) {
      return Padding(
        padding: EdgeInsets.only(
          bottom: MediaQuery.viewInsetsOf(sheetContext).bottom,
        ),
        child: SizedBox(
          height: math.min(MediaQuery.sizeOf(sheetContext).height * 0.64, 580),
          child: _AddToPlaylistSheet(controller: controller, track: track),
        ),
      );
    },
  );
}

class _AddToPlaylistSheet extends StatefulWidget {
  const _AddToPlaylistSheet({required this.controller, required this.track});
  final PlayerController controller;
  final Track track;

  @override
  State<_AddToPlaylistSheet> createState() => _AddToPlaylistSheetState();
}

class _AddToPlaylistSheetState extends State<_AddToPlaylistSheet> {
  final _name = TextEditingController();
  bool _busy = false;

  @override
  void dispose() {
    _name.dispose();
    super.dispose();
  }

  Future<void> _createAndAdd() async {
    final name = _name.text.trim();
    if (name.isEmpty || _busy) return;
    setState(() => _busy = true);
    final navigator = Navigator.of(context);
    await widget.controller.createPlaylist(name);
    await widget.controller.addToPlaylist(name, widget.track);
    if (mounted) navigator.pop();
    widget.controller.showNotice('Добавлено в плейлист «$name»');
  }

  Future<void> _addTo(String name) async {
    final navigator = Navigator.of(context);
    await widget.controller.addToPlaylist(name, widget.track);
    if (mounted) navigator.pop();
    widget.controller.showNotice('Добавлено в плейлист «$name»');
  }

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return _SheetSurface(
      child: ListenableBuilder(
        listenable: widget.controller,
        builder: (context, _) {
          final playlists = widget.controller.playlists;
          return Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Padding(
                padding: const EdgeInsets.fromLTRB(22, 8, 12, 8),
                child: Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            'В плейлист',
                            style: Theme.of(context).textTheme.headlineSmall,
                          ),
                          const SizedBox(height: 3),
                          Text(
                            widget.track.title,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodySmall,
                          ),
                        ],
                      ),
                    ),
                    IconButton(
                      onPressed: () => Navigator.pop(context),
                      tooltip: 'Закрыть',
                      icon: const Icon(Icons.close_rounded),
                    ),
                  ],
                ),
              ),
              Divider(height: 1, color: StarlightTheme.colors(context).divider),
              Expanded(
                child: playlists.isEmpty
                    ? Center(
                        child: Padding(
                          padding: const EdgeInsets.symmetric(horizontal: 28),
                          child: Text(
                            'Плейлистов пока нет. Создай первый — и добавь в него этот трек.',
                            textAlign: TextAlign.center,
                            style: Theme.of(context).textTheme.bodyMedium,
                          ),
                        ),
                      )
                    : ListView.builder(
                        padding: const EdgeInsets.fromLTRB(12, 10, 12, 6),
                        itemCount: playlists.length,
                        itemBuilder: (context, index) {
                          final playlist = playlists[index];
                          return Padding(
                            padding: const EdgeInsets.only(bottom: 6),
                            child: GlassCard(
                              strong: true,
                              shadow: false,
                              radius: 18,
                              padding: const EdgeInsets.symmetric(
                                horizontal: 14,
                                vertical: 10,
                              ),
                              onTap: () => _addTo(playlist.name),
                              child: Row(
                                children: [
                                  Icon(
                                    Icons.queue_music_rounded,
                                    color: scheme.primary,
                                    size: 22,
                                  ),
                                  const SizedBox(width: 12),
                                  Expanded(
                                    child: Text(
                                      playlist.name,
                                      maxLines: 1,
                                      overflow: TextOverflow.ellipsis,
                                      style: Theme.of(context)
                                          .textTheme
                                          .titleSmall,
                                    ),
                                  ),
                                  Text(
                                    pluralTracks(playlist.count),
                                    style: Theme.of(context)
                                        .textTheme
                                        .bodySmall,
                                  ),
                                  const SizedBox(width: 4),
                                  Icon(
                                    Icons.add_rounded,
                                    color: scheme.primary,
                                    size: 22,
                                  ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 8, 16, 14),
                child: Row(
                  children: [
                    Expanded(
                      child: TextField(
                        controller: _name,
                        textInputAction: TextInputAction.done,
                        onSubmitted: (_) => _createAndAdd(),
                        decoration: const InputDecoration(
                          hintText: 'Новый плейлист',
                          isDense: true,
                        ),
                      ),
                    ),
                    const SizedBox(width: 10),
                    FilledButton(
                      onPressed: _busy ? null : _createAndAdd,
                      child: const Text('Создать'),
                    ),
                  ],
                ),
              ),
            ],
          );
        },
      ),
    );
  }
}

Future<void> showTrackActionsSheet(
  BuildContext context,
  Track track, {
  List<Track>? queue,
  String? playlistName,
}) async {
  final controller = context.read<PlayerController>();
  await showModalBottomSheet<void>(
    context: context,
    backgroundColor: Colors.transparent,
    barrierColor: controller.palette.scrim,
    builder: (sheetContext) {
      Widget action(
        IconData icon,
        String label,
        VoidCallback onTap, {
        bool destructive = false,
      }) {
        final scheme = Theme.of(sheetContext).colorScheme;
        return ListTile(
          contentPadding: const EdgeInsets.symmetric(
            horizontal: 22,
            vertical: 1,
          ),
          leading: Icon(
            icon,
            color: destructive ? const Color(0xffbe2d44) : scheme.primary,
          ),
          title: Text(
            label,
            style: TextStyle(
              fontWeight: FontWeight.w600,
              color: destructive ? const Color(0xffbe2d44) : scheme.onSurface,
            ),
          ),
          onTap: onTap,
        );
      }

      return _SheetSurface(
        child: SingleChildScrollView(
          padding: const EdgeInsets.only(top: 8, bottom: 18),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Padding(
                padding: const EdgeInsets.fromLTRB(22, 4, 14, 8),
                child: Row(
                  children: [
                    CoverArt(coverPath: track.cover, size: 52, radius: 14),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            track.title,
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(sheetContext).textTheme.titleMedium,
                          ),
                          const SizedBox(height: 2),
                          Text(
                            track.safeArtist,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(sheetContext).textTheme.bodySmall,
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
              Divider(
                height: 1,
                color: StarlightTheme.colors(sheetContext).divider,
              ),
              const SizedBox(height: 4),
              action(Icons.play_arrow_rounded, 'Играть сейчас', () {
                Navigator.pop(sheetContext);
                controller.playTrack(track, queue: queue);
              }),
              action(Icons.playlist_play_rounded, 'Следующим', () {
                controller.addNext(track);
                Navigator.pop(sheetContext);
                controller.showNotice('Трек добавлен следующим');
              }),
              action(Icons.queue_music_rounded, 'В очередь', () {
                controller.addToQueue(track);
                Navigator.pop(sheetContext);
                controller.showNotice('Трек добавлен в очередь');
              }),
              action(Icons.playlist_add_rounded, 'В плейлист', () {
                Navigator.pop(sheetContext);
                showAddToPlaylistSheet(context, track);
              }),
              if (playlistName != null)
                action(
                  Icons.remove_circle_outline_rounded,
                  'Убрать из плейлиста',
                  () {
                    controller.removeFromPlaylist(playlistName, track.id);
                    Navigator.pop(sheetContext);
                    controller.showNotice('Убрано из плейлиста');
                  },
                  destructive: true,
                ),
            ],
          ),
        ),
      );
    },
  );
}

Future<bool> showCreatePlaylistDialog(BuildContext context) async {
  final controller = context.read<PlayerController>();
  final textController = TextEditingController();
  final result = await showDialog<bool>(
    context: context,
    barrierColor: controller.palette.scrim,
    builder: (dialogContext) {
      final scheme = Theme.of(dialogContext).colorScheme;
      return Dialog(
        backgroundColor: Colors.transparent,
        insetPadding: const EdgeInsets.symmetric(horizontal: 24),
        child: GlassCard(
          strong: true,
          radius: 28,
          padding: const EdgeInsets.fromLTRB(22, 22, 22, 16),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                'Новый плейлист',
                style: Theme.of(dialogContext).textTheme.headlineSmall,
              ),
              const SizedBox(height: 6),
              Text(
                'Собери свою подборку — треки можно добавлять из медиатеки и плеера.',
                style: Theme.of(dialogContext).textTheme.bodyMedium
                    ?.copyWith(fontSize: 13),
              ),
              const SizedBox(height: 16),
              TextField(
                controller: textController,
                autofocus: true,
                maxLength: 60,
                textInputAction: TextInputAction.done,
                onSubmitted: (_) => Navigator.pop(dialogContext, true),
                decoration: const InputDecoration(
                  hintText: 'Название плейлиста',
                  counterText: '',
                ),
              ),
              const SizedBox(height: 12),
              Row(
                mainAxisAlignment: MainAxisAlignment.end,
                children: [
                  TextButton(
                    onPressed: () => Navigator.pop(dialogContext, false),
                    child: const Text('Отмена'),
                  ),
                  const SizedBox(width: 6),
                  FilledButton(
                    onPressed: () => Navigator.pop(dialogContext, true),
                    child: Text(
                      'Создать',
                      style: TextStyle(color: scheme.onPrimary),
                    ),
                  ),
                ],
              ),
            ],
          ),
        ),
      );
    },
  );
  if (result == true) {
    await controller.createPlaylist(textController.text);
  }
  textController.dispose();
  return result == true;
}
