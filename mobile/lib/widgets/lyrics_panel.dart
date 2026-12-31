import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/rendering.dart' show ScrollDirection;

import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import 'common.dart';

class LyricsPanel extends StatefulWidget {
  const LyricsPanel({super.key, required this.controller});
  final PlayerController controller;

  @override
  State<LyricsPanel> createState() => _LyricsPanelState();
}

class _LyricsPanelState extends State<LyricsPanel> {
  final ScrollController _scroll = ScrollController();
  List<double> _heights = [];
  double _measuredWidth = -1;
  String _measureKey = '';
  bool _initialScrollDone = false;
  bool _following = true;

  static const double _topPadding = 10;
  static const double _lineMargin = 4;

  @override
  void initState() {
    super.initState();
    widget.controller.lyricIndex.addListener(_onLyricIndex);
    WidgetsBinding.instance.addPostFrameCallback(
      (_) => _scrollToCurrent(animate: false),
    );
  }

  @override
  void didUpdateWidget(covariant LyricsPanel oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.controller != widget.controller) {
      oldWidget.controller.lyricIndex.removeListener(_onLyricIndex);
      widget.controller.lyricIndex.addListener(_onLyricIndex);
      _initialScrollDone = false;
      _following = true;
      _heights = [];
    }
  }

  @override
  void dispose() {
    widget.controller.lyricIndex.removeListener(_onLyricIndex);
    _scroll.dispose();
    super.dispose();
  }

  void _onLyricIndex() {
    if (widget.controller.lyricsSynced) {
      WidgetsBinding.instance.addPostFrameCallback((_) => _scrollToCurrent());
    }
  }

  void _scrollToCurrent({bool animate = true, bool force = false}) {
    if (!mounted || !_scroll.hasClients) return;
    final controller = widget.controller;
    if (!controller.lyricsSynced) return;
    if (!force && !_following) return;
    final lines = controller.lyrics;
    final index = controller.lyricIndex.value;
    if (index < 0 || index >= lines.length || _heights.length != lines.length) {
      return;
    }
    final viewport = _scroll.position.viewportDimension;
    var top = _topPadding;
    for (var i = 0; i < index; i++) {
      top += _heights[i];
    }
    final lineCenter = top + (_heights[index] - _lineMargin) / 2;
    final target = (lineCenter - viewport * 0.36)
        .clamp(0.0, _scroll.position.maxScrollExtent)
        .toDouble();
    _initialScrollDone = true;
    final centerInViewport = lineCenter - _scroll.position.pixels;
    final bandTop = viewport * 0.22;
    final bandBottom = viewport * 0.60;
    if (!force &&
        centerInViewport >= bandTop &&
        centerInViewport <= bandBottom) {
      // Keep the active line inside a comfortable reading band. Scrolling only
      // when it approaches an edge avoids a small, constant jump on every line.
      return;
    }
    if ((_scroll.position.pixels - target).abs() < 1.5) return;
    if (!animate || MediaQuery.disableAnimationsOf(context)) {
      _scroll.jumpTo(target);
      return;
    }
    final distance = (target - _scroll.position.pixels).abs();
    final durationMs = (460 + distance * 0.9).clamp(480, 760).round();
    unawaited(
      _scroll.animateTo(
        target,
        duration: Duration(milliseconds: durationMs),
        curve: Curves.easeInOutCubic,
      ),
    );
  }

  void _resumeFollowing() {
    if (!mounted) return;
    setState(() => _following = true);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) _scrollToCurrent(force: true);
    });
  }

  bool _onUserScroll(UserScrollNotification notification) {
    if (notification.direction != ScrollDirection.idle && _following) {
      setState(() => _following = false);
    }
    return false;
  }

  @override
  Widget build(BuildContext context) {
    final controller = widget.controller;
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    final lines = controller.lyrics;
    final hasLyrics = controller.hasLyrics && lines.isNotEmpty;
    return GlassCard(
      strong: true,
      padding: const EdgeInsets.fromLTRB(18, 16, 12, 12),
      radius: 30,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.only(right: 6),
            child: Row(
              children: [
                Container(
                  width: 38,
                  height: 38,
                  decoration: BoxDecoration(
                    color: scheme.secondaryContainer,
                    borderRadius: BorderRadius.circular(13),
                  ),
                  child: Icon(
                    Icons.lyrics_rounded,
                    color: scheme.primary,
                    size: 21,
                  ),
                ),
                const SizedBox(width: 11),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Текст песни',
                        style: Theme.of(context).textTheme.titleMedium
                            ?.copyWith(fontSize: 17),
                      ),
                      const SizedBox(height: 2),
                      Text(
                        controller.lyricsStatus.isEmpty
                            ? 'Ищем текст…'
                            : controller.lyricsStatus,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.bodySmall?.copyWith(
                          fontSize: 11.5,
                          color: scheme.onSurfaceVariant,
                        ),
                      ),
                    ],
                  ),
                ),
                IconButton(
                  onPressed: controller.reloadLyrics,
                  tooltip: 'Обновить текст',
                  icon: Icon(
                    Icons.refresh_rounded,
                    color: scheme.onSurfaceVariant,
                    size: 21,
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 10),
          Container(height: 1, color: colors.divider),
          Expanded(
            child: hasLyrics
                ? LayoutBuilder(
                    builder: (context, constraints) {
                      final width = math.max(80.0, constraints.maxWidth);
                      final scaler = MediaQuery.textScalerOf(context);
                      final baseStyle = TextStyle(
                        fontSize: 17,
                        fontWeight: FontWeight.w600,
                        height: 1.42,
                        letterSpacing: -0.1,
                        color: scheme.onSurfaceVariant,
                      );
                      final key =
                          '${controller.lyricsVersion}|${controller.currentTrack?.id ?? ''}|${width.toStringAsFixed(1)}|${scaler.scale(16).toStringAsFixed(2)}';
                      if (_measureKey != key || _measuredWidth != width) {
                        _measureKey = key;
                        _measuredWidth = width;
                        _heights = [];
                        _following = true;
                        _initialScrollDone = false;
                        final textWidth = math.max(48.0, width - 28);
                        for (final line in lines) {
                          final painter = TextPainter(
                            text: TextSpan(text: line.text, style: baseStyle),
                            textDirection: TextDirection.ltr,
                            textScaler: scaler,
                            maxLines: null,
                          )..layout(maxWidth: textWidth);
                          _heights.add(painter.height + 20 + _lineMargin + 0.5);
                          painter.dispose();
                        }
                      }
                      if (!_initialScrollDone) {
                        WidgetsBinding.instance.addPostFrameCallback((_) {
                          if (mounted) {
                            _scrollToCurrent(animate: false, force: true);
                          }
                        });
                      }
                      return ValueListenableBuilder<int>(
                        valueListenable: controller.lyricIndex,
                        builder: (context, activeIndex, _) {
                          final list =
                              NotificationListener<UserScrollNotification>(
                                onNotification: _onUserScroll,
                                child: ScrollConfiguration(
                                  behavior: ScrollConfiguration.of(context)
                                      .copyWith(scrollbars: false),
                                  child: RepaintBoundary(
                                    child: ListView.builder(
                                      controller: _scroll,
                                      padding: const EdgeInsets.fromLTRB(
                                        0,
                                        _topPadding,
                                        0,
                                        10,
                                      ),
                                      itemCount: lines.length,
                                      itemExtentBuilder: (index, _) =>
                                          index < _heights.length
                                          ? _heights[index]
                                          : 56,
                                      itemBuilder: (context, index) {
                                        final line = lines[index];
                                        final active =
                                            controller.lyricsSynced &&
                                            index == activeIndex;
                                        return SizedBox(
                                          height: index < _heights.length
                                              ? _heights[index]
                                              : 56,
                                          child: AnimatedContainer(
                                            duration: const Duration(
                                              milliseconds: 260,
                                            ),
                                            curve: Curves.easeOutCubic,
                                            margin: const EdgeInsets.only(
                                              bottom: _lineMargin,
                                            ),
                                            padding: const EdgeInsets.symmetric(
                                              horizontal: 14,
                                              vertical: 10,
                                            ),
                                            alignment: Alignment.centerLeft,
                                            decoration: BoxDecoration(
                                              color: active
                                                  ? scheme.primaryContainer
                                                        .withValues(alpha: 0.90)
                                                  : Colors.transparent,
                                              borderRadius:
                                                  BorderRadius.circular(16),
                                            ),
                                            child: AnimatedDefaultTextStyle(
                                              duration: const Duration(
                                                milliseconds: 260,
                                              ),
                                              curve: Curves.easeOutCubic,
                                              style: baseStyle.copyWith(
                                                color: active
                                                    ? scheme.onPrimaryContainer
                                                    : scheme.onSurfaceVariant
                                                          .withValues(
                                                            alpha: 0.88,
                                                          ),
                                              ),
                                              child: Text(line.text),
                                            ),
                                          ),
                                        );
                                      },
                                    ),
                                  ),
                                ),
                              );
                          final showResume =
                              controller.lyricsSynced &&
                              activeIndex >= 0 &&
                              !_following;
                          return Stack(
                            children: [
                              Positioned.fill(child: list),
                              if (showResume)
                                Positioned(
                                  left: 0,
                                  right: 0,
                                  bottom: 4,
                                  child: Center(
                                    child: FilledButton.tonalIcon(
                                      onPressed: _resumeFollowing,
                                      icon: const Icon(
                                        Icons.my_location_rounded,
                                        size: 16,
                                      ),
                                      label: const Text('К текущей строке'),
                                      style: FilledButton.styleFrom(
                                        minimumSize: const Size(44, 44),
                                        padding: const EdgeInsets.symmetric(
                                          horizontal: 14,
                                        ),
                                        textStyle: const TextStyle(
                                          fontSize: 12,
                                          fontWeight: FontWeight.w700,
                                        ),
                                      ),
                                    ),
                                  ),
                                ),
                            ],
                          );
                        },
                      );
                    },
                  )
                : Center(
                    child: SingleChildScrollView(
                      padding: const EdgeInsets.fromLTRB(12, 10, 18, 24),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Container(
                            width: 68,
                            height: 68,
                            decoration: BoxDecoration(
                              color: scheme.secondaryContainer,
                              borderRadius: BorderRadius.circular(24),
                            ),
                            child: Icon(
                              Icons.lyrics_outlined,
                              color: scheme.primary,
                              size: 32,
                            ),
                          ),
                          const SizedBox(height: 14),
                          Text(
                            controller.lyricsStatus.isEmpty
                                ? 'Ищем текст…'
                                : controller.lyricsStatus,
                            textAlign: TextAlign.center,
                            style: Theme.of(context).textTheme.titleMedium,
                          ),
                          const SizedBox(height: 6),
                          Text(
                            'Строки подсвечиваются вместе с музыкой. Если текста нет — можно обновить поиск позже.',
                            textAlign: TextAlign.center,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(fontSize: 12.5),
                          ),
                          const SizedBox(height: 10),
                          TextButton(
                            onPressed: controller.reloadLyrics,
                            child: const Text('Найти текст ещё раз'),
                          ),
                        ],
                      ),
                    ),
                  ),
          ),
        ],
      ),
    );
  }
}
