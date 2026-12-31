import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import 'common.dart';

class MiniPlayer extends StatelessWidget {
  const MiniPlayer({
    super.key,
    required this.onOpen,
    this.margin = const EdgeInsets.fromLTRB(12, 0, 12, 8),
  });
  final VoidCallback onOpen;
  final EdgeInsetsGeometry margin;

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final track = controller.currentTrack;
    if (track == null) return const SizedBox.shrink();
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    return Padding(
      padding: margin,
      child: GlassCard(
        strong: true,
        color: colors.playerBar,
        padding: EdgeInsets.zero,
        radius: 24,
        onTap: onOpen,
        child: ClipRRect(
          borderRadius: BorderRadius.circular(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Row(
                children: [
                  Padding(
                    padding: const EdgeInsets.fromLTRB(8, 8, 10, 8),
                    child: AnimatedSwitcher(
                      duration: const Duration(milliseconds: 300),
                      child: CoverArt(
                        key: ValueKey(track.id),
                        coverPath: track.cover,
                        size: 48,
                        radius: 14,
                        heroTag: 'cover-${track.id}',
                      ),
                    ),
                  ),
                  Expanded(
                    child: AnimatedSwitcher(
                      layoutBuilder: (current, previous) => Stack(
                        alignment: Alignment.centerLeft,
                        children: [...previous, ?current],
                      ),
                      switchInCurve: Curves.easeOutCubic,
                      duration: const Duration(milliseconds: 240),
                      child: Column(
                        key: ValueKey(track.id),
                        mainAxisSize: MainAxisSize.min,
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            track.title,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.titleSmall
                                ?.copyWith(fontSize: 14.5),
                          ),
                          const SizedBox(height: 2),
                          Text(
                            track.safeArtist,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(
                                  fontSize: 12,
                                  color: scheme.onSurfaceVariant,
                                ),
                          ),
                        ],
                      ),
                    ),
                  ),
                  if (controller.isBusy)
                    const Padding(
                      padding: EdgeInsets.all(12),
                      child: SizedBox(
                        width: 22,
                        height: 22,
                        child: CircularProgressIndicator(strokeWidth: 2.2),
                      ),
                    )
                  else
                    IconButton(
                      style: IconButton.styleFrom(
                        backgroundColor: scheme.primary,
                        foregroundColor: scheme.onPrimary,
                      ),
                      onPressed: controller.togglePlayPause,
                      tooltip: controller.isPlaying ? 'Пауза' : 'Слушать',
                      icon: AnimatedSwitcher(
                        duration: const Duration(milliseconds: 180),
                        transitionBuilder: (child, animation) =>
                            ScaleTransition(scale: animation, child: child),
                        child: Icon(
                          controller.isPlaying
                              ? Icons.pause_rounded
                              : Icons.play_arrow_rounded,
                          key: ValueKey(controller.isPlaying),
                          size: 28,
                        ),
                      ),
                    ),
                  IconButton(
                    onPressed: () => controller.next(),
                    tooltip: 'Следующий трек',
                    icon: const Icon(Icons.skip_next_rounded, size: 26),
                  ),
                  const SizedBox(width: 4),
                ],
              ),
              ValueListenableBuilder<Duration>(
                valueListenable: controller.position,
                builder: (context, position, _) {
                  return ValueListenableBuilder<Duration?>(
                    valueListenable: controller.duration,
                    builder: (context, duration, _) {
                      final total = duration?.inMilliseconds ?? 0;
                      final progress = total <= 0
                          ? 0.0
                          : (position.inMilliseconds / total).clamp(0.0, 1.0);
                      return SizedBox(
                        height: 3,
                        child: Stack(
                          fit: StackFit.expand,
                          children: [
                            Opacity(
                              opacity: 0.12,
                              child: ColoredBox(color: scheme.onSurface),
                            ),
                            AnimatedFractionallySizedBox(
                              duration: MediaQuery.disableAnimationsOf(context)
                                  ? Duration.zero
                                  : const Duration(milliseconds: 170),
                              alignment: Alignment.centerLeft,
                              widthFactor: progress,
                              child: DecoratedBox(
                                decoration: BoxDecoration(
                                  gradient: LinearGradient(
                                    colors: [scheme.tertiary, scheme.primary],
                                  ),
                                ),
                              ),
                            ),
                          ],
                        ),
                      );
                    },
                  );
                },
              ),
            ],
          ),
        ),
      ),
    );
  }
}
