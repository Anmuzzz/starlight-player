import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import 'common.dart';

class TrackTile extends StatelessWidget {
  const TrackTile({
    super.key,
    required this.track,
    required this.onTap,
    this.onMore,
    this.showFavorite = true,
    this.margin = const EdgeInsets.only(bottom: 10),
  });

  final Track track;
  final VoidCallback onTap;
  final VoidCallback? onMore;
  final bool showFavorite;
  final EdgeInsetsGeometry margin;

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    final isCurrent = controller.currentTrack?.id == track.id;
    final favorite = controller.isFavorite(track.id);
    return GlassCard(
      onTap: onTap,
      margin: margin,
      padding: const EdgeInsets.fromLTRB(10, 10, 6, 10),
      radius: 22,
      color: isCurrent ? scheme.primaryContainer.withValues(alpha: 0.70) : null,
      child: Row(
        children: [
          Stack(
            clipBehavior: Clip.none,
            children: [
              CoverArt(coverPath: track.cover, size: 56, radius: 16),
              if (isCurrent)
                Positioned(
                  right: -4,
                  bottom: -4,
                  child: Container(
                    width: 23,
                    height: 23,
                    decoration: BoxDecoration(
                      color: scheme.primary,
                      shape: BoxShape.circle,
                      border: Border.all(color: colors.glassStrong, width: 2),
                    ),
                    child: Icon(
                      controller.isPlaying
                          ? Icons.graphic_eq_rounded
                          : Icons.pause_rounded,
                      size: 12,
                      color: Colors.white,
                    ),
                  ),
                ),
            ],
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  track.title,
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: Theme.of(context).textTheme.titleSmall?.copyWith(
                    fontSize: 14.5,
                    height: 1.24,
                    color: scheme.onSurface,
                  ),
                ),
                const SizedBox(height: 4),
                Text(
                  '${track.safeArtist} · ${formatSeconds(track.duration)}${track.preview ? ' · фрагмент' : ''}',
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: Theme.of(context).textTheme.bodySmall
                      ?.copyWith(fontSize: 12, color: scheme.onSurfaceVariant),
                ),
              ],
            ),
          ),
          if (showFavorite)
            IconButton(
              onPressed: () => controller.toggleFavorite(track),
              tooltip: favorite ? 'Убрать из избранного' : 'В избранное',
              visualDensity: VisualDensity.compact,
              icon: AnimatedSwitcher(
                duration: const Duration(milliseconds: 220),
                transitionBuilder: (child, animation) =>
                    ScaleTransition(scale: animation, child: child),
                child: Icon(
                  favorite
                      ? Icons.favorite_rounded
                      : Icons.favorite_border_rounded,
                  key: ValueKey(favorite),
                  color: favorite
                      ? const Color(0xffbe2d44)
                      : scheme.onSurfaceVariant,
                  size: 21,
                ),
              ),
            ),
          if (onMore != null)
            IconButton(
              onPressed: onMore,
              tooltip: 'Ещё',
              visualDensity: VisualDensity.compact,
              icon: Icon(
                Icons.more_horiz_rounded,
                color: scheme.onSurfaceVariant,
                size: 22,
              ),
            )
          else
            Padding(
              padding: const EdgeInsets.only(right: 8),
              child: Icon(
                Icons.play_arrow_rounded,
                color: scheme.onSurfaceVariant,
                size: 22,
              ),
            ),
        ],
      ),
    );
  }
}

class TrackCard extends StatelessWidget {
  const TrackCard({
    super.key,
    required this.track,
    required this.onTap,
    this.width = 152,
  });
  final Track track;
  final VoidCallback onTap;
  final double width;

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final scheme = Theme.of(context).colorScheme;
    final isCurrent = controller.currentTrack?.id == track.id;
    return SizedBox(
      width: width,
      child: GlassCard(
        onTap: onTap,
        padding: const EdgeInsets.all(8),
        radius: 24,
        color: isCurrent
            ? scheme.primaryContainer.withValues(alpha: 0.62)
            : null,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: [
            CoverArt(coverPath: track.cover, size: width - 16, radius: 19),
            const SizedBox(height: 10),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3),
              child: Text(
                track.title,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.titleSmall?.copyWith(
                  fontSize: 13.5,
                  height: 1.25,
                  color: scheme.onSurface,
                ),
              ),
            ),
            const SizedBox(height: 3),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3),
              child: Text(
                track.safeArtist,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(fontSize: 11.5, color: scheme.onSurfaceVariant),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
