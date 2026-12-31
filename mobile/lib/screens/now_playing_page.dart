import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import '../widgets/common.dart';
import '../widgets/lyrics_panel.dart';
import '../widgets/sheets.dart';

Future<void> openNowPlaying(BuildContext context) {
  return Navigator.of(context).push(
    PageRouteBuilder<void>(
      settings: const RouteSettings(name: 'now-playing'),
      transitionDuration: const Duration(milliseconds: 430),
      reverseTransitionDuration: const Duration(milliseconds: 300),
      pageBuilder: (context, animation, secondaryAnimation) =>
          const NowPlayingPage(),
      transitionsBuilder: (context, animation, secondaryAnimation, child) {
        if (MediaQuery.disableAnimationsOf(context)) return child;
        final curve = CurvedAnimation(
          parent: animation,
          curve: Curves.easeOutCubic,
          reverseCurve: Curves.easeInCubic,
        );
        return FadeTransition(
          opacity: curve,
          child: SlideTransition(
            position: Tween<Offset>(
              begin: const Offset(0, 0.055),
              end: Offset.zero,
            ).animate(curve),
            child: child,
          ),
        );
      },
    ),
  );
}

class NowPlayingPage extends StatefulWidget {
  const NowPlayingPage({super.key});

  @override
  State<NowPlayingPage> createState() => _NowPlayingPageState();
}

class _NowPlayingPageState extends State<NowPlayingPage> {
  int _compactTab = 0;

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final track = controller.currentTrack;
    final colors = StarlightTheme.colors(context);
    if (track == null) {
      return Scaffold(
        backgroundColor: Colors.transparent,
        body: SafeArea(
          child: Center(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                const EmptyState(
                  icon: Icons.music_off_rounded,
                  title: 'Ничего не играет',
                  message:
                      'Выбери трек в медиатеке или найди новый через поиск.',
                ),
                const SizedBox(height: 10),
                TextButton(
                  onPressed: () => Navigator.pop(context),
                  child: const Text('Назад'),
                ),
              ],
            ),
          ),
        ),
      );
    }
    final spec = AdaptiveSpec.of(context);
    return PopScope(
      canPop: true,
      child: Scaffold(
        backgroundColor: Colors.transparent,
        body: AnimatedContainer(
          duration: kThemeTransition,
          curve: kThemeCurve,
          decoration: BoxDecoration(
            gradient: LinearGradient(
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
              colors: [colors.nowStart, colors.nowMid, colors.nowEnd],
              stops: const [0, 0.5, 1],
            ),
          ),
          child: Stack(
            children: [
              Positioned(
                left: -190,
                top: -260,
                width: 600,
                height: 600,
                child: IgnorePointer(child: _NowGlow(color: colors.glowA)),
              ),
              Positioned(
                right: -240,
                bottom: -330,
                width: 700,
                height: 700,
                child: IgnorePointer(child: _NowGlow(color: colors.glowB)),
              ),
              SafeArea(
                child: LayoutBuilder(
                  builder: (context, constraints) {
                    final twoPane =
                        constraints.maxWidth >= 760 ||
                        (spec.verticalHinge && constraints.maxWidth >= 600);
                    return Column(
                      children: [
                        _TopBar(controller: controller, twoPane: twoPane),
                        if (!twoPane)
                          Padding(
                            padding: const EdgeInsets.fromLTRB(18, 8, 18, 0),
                            child: SoftTabs(
                              labels: const ['Плеер', 'Текст'],
                              selected: _compactTab,
                              onChanged: (value) =>
                                  setState(() => _compactTab = value),
                            ),
                          ),
                        Expanded(
                          child: twoPane
                              ? _buildWide(
                                  context,
                                  controller,
                                  track,
                                  constraints,
                                  spec,
                                )
                              : (_compactTab == 0
                                    ? _buildCompactPlayer(
                                        context,
                                        controller,
                                        track,
                                        constraints,
                                      )
                                    : _buildCompactLyrics(controller)),
                        ),
                      ],
                    );
                  },
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildWide(
    BuildContext context,
    PlayerController controller,
    Track track,
    BoxConstraints constraints,
    AdaptiveSpec spec,
  ) {
    final bodyHeight = math.max(240.0, constraints.maxHeight - 54);
    final coverSize = math.min(
      340.0,
      math.max(160.0, math.min(constraints.maxWidth * 0.34, bodyHeight * 0.46)),
    );
    final gap = spec.verticalHinge ? 30.0 : 18.0;
    return Padding(
      padding: const EdgeInsets.fromLTRB(26, 6, 22, 16),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Expanded(
            flex: 10,
            child: SingleChildScrollView(
              padding: const EdgeInsets.fromLTRB(4, 4, 16, 20),
              child: _PlayerDetails(
                controller: controller,
                track: track,
                wide: true,
                coverSize: coverSize,
              ),
            ),
          ),
          SizedBox(width: gap),
          Expanded(
            flex: 11,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(0, 2, 4, 2),
              child: LyricsPanel(controller: controller),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildCompactPlayer(
    BuildContext context,
    PlayerController controller,
    Track track,
    BoxConstraints constraints,
  ) {
    final coverSize = math.min(
      330.0,
      math.max(
        150.0,
        math.min(constraints.maxWidth - 84, constraints.maxHeight * 0.43),
      ),
    );
    return SingleChildScrollView(
      padding: const EdgeInsets.fromLTRB(18, 14, 18, 28),
      child: _PlayerDetails(
        controller: controller,
        track: track,
        wide: false,
        coverSize: coverSize,
      ),
    );
  }

  Widget _buildCompactLyrics(PlayerController controller) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(14, 10, 14, 12),
      child: LyricsPanel(controller: controller),
    );
  }
}

class _NowGlow extends StatelessWidget {
  const _NowGlow({required this.color});
  final Color color;

  @override
  Widget build(BuildContext context) {
    return AnimatedContainer(
      duration: kThemeTransition,
      curve: kThemeCurve,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        gradient: RadialGradient(colors: [color, color.withValues(alpha: 0)]),
      ),
    );
  }
}

class _TopBar extends StatelessWidget {
  const _TopBar({required this.controller, required this.twoPane});
  final PlayerController controller;
  final bool twoPane;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(12, 8, 12, twoPane ? 6 : 0),
      child: Row(
        children: [
          GlassIconButton(
            icon: Icons.keyboard_arrow_down_rounded,
            iconSize: 26,
            tooltip: 'Свернуть',
            onTap: () => Navigator.of(context).maybePop(),
          ),
          const SizedBox(width: 8),
          Expanded(
            child: Text(
              'Сейчас играет',
              textAlign: TextAlign.center,
              style: Theme.of(context).textTheme.titleMedium
                  ?.copyWith(fontSize: 16),
            ),
          ),
          GlassIconButton(
            icon: Icons.queue_music_rounded,
            tooltip: 'Очередь',
            onTap: () => showQueueSheet(context),
          ),
        ],
      ),
    );
  }
}

class _PlayerDetails extends StatelessWidget {
  const _PlayerDetails({
    required this.controller,
    required this.track,
    required this.wide,
    required this.coverSize,
  });
  final PlayerController controller;
  final Track track;
  final bool wide;
  final double coverSize;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final favorite = controller.isFavorite(track.id);
    final alignment = wide
        ? CrossAxisAlignment.start
        : CrossAxisAlignment.center;
    final textAlign = wide ? TextAlign.start : TextAlign.center;
    return Column(
      crossAxisAlignment: alignment,
      children: [
        Center(
          child: TrackCoverHero(
            trackId: track.id,
            coverPath: track.cover,
            size: coverSize,
            radius: wide ? 34 : 30,
          ),
        ),
        SizedBox(height: wide ? 22 : 20),
        Text(
          track.title,
          textAlign: textAlign,
          maxLines: 3,
          overflow: TextOverflow.ellipsis,
          style: Theme.of(context).textTheme.displaySmall
              ?.copyWith(fontSize: wide ? 34 : 28, height: 1.1),
        ),
        const SizedBox(height: 8),
        Text(
          '${track.safeArtist} · ${formatSeconds(track.duration)}',
          textAlign: textAlign,
          maxLines: 1,
          overflow: TextOverflow.ellipsis,
          style: Theme.of(context).textTheme.bodyLarge?.copyWith(
            fontSize: 15,
            color: scheme.onSurface.withValues(alpha: 0.72),
          ),
        ),
        const SizedBox(height: 12),
        SeekBar(controller: controller),
        const SizedBox(height: 2),
        _ControlRow(controller: controller),
        const SizedBox(height: 14),
        Wrap(
          alignment: wide ? WrapAlignment.start : WrapAlignment.center,
          spacing: 8,
          runSpacing: 8,
          children: [
            _ActionPill(
              icon: favorite
                  ? Icons.favorite_rounded
                  : Icons.favorite_border_rounded,
              label: favorite ? 'В избранном' : 'В избранное',
              active: favorite,
              onTap: () => controller.toggleFavorite(track),
            ),
            _ActionPill(
              icon: Icons.playlist_add_rounded,
              label: 'В плейлист',
              onTap: () => showAddToPlaylistSheet(context, track),
            ),
            _ActionPill(
              icon: Icons.queue_music_rounded,
              label: 'Очередь',
              onTap: () => showQueueSheet(context),
            ),
          ],
        ),
        if (!wide) const SizedBox(height: 8),
      ],
    );
  }
}

class TrackCoverHero extends StatelessWidget {
  const TrackCoverHero({
    super.key,
    required this.trackId,
    required this.coverPath,
    required this.size,
    required this.radius,
  });
  final String trackId;
  final String coverPath;
  final double size;
  final double radius;

  @override
  Widget build(BuildContext context) {
    return Hero(
      tag: 'cover-$trackId',
      child: CoverArt(coverPath: coverPath, size: size, radius: radius),
    );
  }
}

class _ActionPill extends StatelessWidget {
  const _ActionPill({
    required this.icon,
    required this.label,
    required this.onTap,
    this.active = false,
  });
  final IconData icon;
  final String label;
  final VoidCallback onTap;
  final bool active;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    return GlassCard(
      strong: true,
      shadow: false,
      radius: 22,
      padding: EdgeInsets.zero,
      color: active ? scheme.primaryContainer : colors.glass,
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(
              icon,
              size: 19,
              color: active ? scheme.primary : scheme.onSurface,
            ),
            const SizedBox(width: 7),
            Text(
              label,
              style: TextStyle(
                fontSize: 13,
                fontWeight: FontWeight.w700,
                color: active ? scheme.onPrimaryContainer : scheme.onSurface,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class SeekBar extends StatefulWidget {
  const SeekBar({super.key, required this.controller});
  final PlayerController controller;

  @override
  State<SeekBar> createState() => _SeekBarState();
}

class _SeekBarState extends State<SeekBar> {
  bool _dragging = false;
  double _dragValue = 0;

  @override
  Widget build(BuildContext context) {
    final controller = widget.controller;
    return ValueListenableBuilder<Duration>(
      valueListenable: controller.position,
      builder: (context, position, _) {
        return ValueListenableBuilder<Duration?>(
          valueListenable: controller.duration,
          builder: (context, duration, _) {
            final total = duration?.inMilliseconds ?? 0;
            final current = _dragging
                ? _dragValue
                : position.inMilliseconds
                      .clamp(0, math.max(1, total))
                      .toDouble();
            final scheme = Theme.of(context).colorScheme;
            return Column(
              children: [
                SizedBox(
                  height: 34,
                  child: SliderTheme(
                    data: SliderTheme.of(context).copyWith(
                      trackHeight: 4,
                      thumbShape: const RoundSliderThumbShape(
                        enabledThumbRadius: 6.5,
                        elevation: 0,
                        pressedElevation: 0,
                      ),
                      overlayShape: const RoundSliderOverlayShape(
                        overlayRadius: 16,
                      ),
                      activeTrackColor: scheme.primary,
                      inactiveTrackColor: scheme.outlineVariant.withValues(
                        alpha: 0.48,
                      ),
                      thumbColor: scheme.primary,
                    ),
                    child: Slider(
                      value: total > 0 ? current.clamp(0, total).toDouble() : 0,
                      min: 0,
                      max: total > 0 ? total.toDouble() : 1,
                      onChanged: total > 0
                          ? (value) {
                              setState(() {
                                _dragging = true;
                                _dragValue = value;
                              });
                            }
                          : null,
                      onChangeEnd: total > 0
                          ? (value) {
                              widget.controller.seek(
                                Duration(milliseconds: value.round()),
                              );
                              setState(() => _dragging = false);
                            }
                          : null,
                    ),
                  ),
                ),
                Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 20),
                  child: Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Text(
                        formatDuration(Duration(milliseconds: current.round())),
                        style: Theme.of(context).textTheme.bodySmall?.copyWith(
                          fontSize: 12,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                      Text(
                        formatDuration(duration),
                        style: Theme.of(context).textTheme.bodySmall?.copyWith(
                          fontSize: 12,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            );
          },
        );
      },
    );
  }
}

class _ControlRow extends StatelessWidget {
  const _ControlRow({required this.controller});
  final PlayerController controller;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    final repeatActive = controller.repeatMode != 0;
    final repeatIcon = controller.repeatMode == 2
        ? Icons.repeat_one_rounded
        : Icons.repeat_rounded;
    final tooltip = controller.repeatMode == 2
        ? 'Повтор трека'
        : controller.repeatMode == 1
        ? 'Повтор очереди'
        : 'Повтор выключен';
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 2),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          GlassIconButton(
            icon: Icons.shuffle_rounded,
            tooltip: 'Перемешать',
            iconSize: 21,
            active: controller.shuffle,
            onTap: controller.toggleShuffle,
          ),
          IconButton(
            onPressed: controller.previous,
            tooltip: 'Предыдущий',
            icon: Icon(
              Icons.skip_previous_rounded,
              size: 34,
              color: scheme.onSurface,
            ),
            style: IconButton.styleFrom(
              minimumSize: const Size(54, 54),
              backgroundColor: colors.glass.withValues(alpha: 0.52),
              side: BorderSide(color: colors.glassBorder),
              shape: const CircleBorder(),
            ),
          ),
          _PlayPauseButton(controller: controller),
          IconButton(
            onPressed: () => controller.next(),
            tooltip: 'Следующий',
            icon: Icon(
              Icons.skip_next_rounded,
              size: 34,
              color: scheme.onSurface,
            ),
            style: IconButton.styleFrom(
              minimumSize: const Size(54, 54),
              backgroundColor: colors.glass.withValues(alpha: 0.52),
              side: BorderSide(color: colors.glassBorder),
              shape: const CircleBorder(),
            ),
          ),
          GlassIconButton(
            icon: repeatIcon,
            tooltip: tooltip,
            iconSize: 21,
            active: repeatActive,
            onTap: controller.cycleRepeat,
          ),
        ],
      ),
    );
  }
}

class _PlayPauseButton extends StatefulWidget {
  const _PlayPauseButton({required this.controller});
  final PlayerController controller;

  @override
  State<_PlayPauseButton> createState() => _PlayPauseButtonState();
}

class _PlayPauseButtonState extends State<_PlayPauseButton> {
  bool _pressed = false;

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    final busy = controller.isBusy;
    return Semantics(
      button: true,
      label: controller.isPlaying ? 'Пауза' : 'Слушать',
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTapDown: (_) => setState(() => _pressed = true),
        onTapUp: (_) => setState(() => _pressed = false),
        onTapCancel: () => setState(() => _pressed = false),
        onTap: controller.togglePlayPause,
        child: AnimatedScale(
          scale: _pressed ? 0.93 : 1,
          duration: const Duration(milliseconds: 120),
          curve: Curves.easeOutCubic,
          child: AnimatedContainer(
            duration: kThemeTransition,
            curve: kThemeCurve,
            width: 72,
            height: 72,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              gradient: LinearGradient(
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
                colors: [
                  Color.lerp(scheme.primary, colors.heroEnd, 0.24)!,
                  scheme.primary,
                ],
              ),
              boxShadow: [
                BoxShadow(
                  color: scheme.primary.withValues(alpha: 0.34),
                  blurRadius: 24,
                  offset: const Offset(0, 10),
                ),
              ],
            ),
            child: Center(
              child: AnimatedSwitcher(
                duration: const Duration(milliseconds: 180),
                transitionBuilder: (child, animation) =>
                    ScaleTransition(scale: animation, child: child),
                child: busy
                    ? const SizedBox(
                        key: ValueKey('busy'),
                        width: 27,
                        height: 27,
                        child: CircularProgressIndicator(
                          strokeWidth: 2.8,
                          color: Colors.white,
                        ),
                      )
                    : Icon(
                        controller.isPlaying
                            ? Icons.pause_rounded
                            : Icons.play_arrow_rounded,
                        key: ValueKey(controller.isPlaying),
                        size: 38,
                        color: Colors.white,
                      ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
