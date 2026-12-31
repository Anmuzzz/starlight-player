import 'dart:async';

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import '../widgets/common.dart';
import '../widgets/track_tile.dart';

class HomePage extends StatelessWidget {
  const HomePage({super.key, required this.onNavigate});
  final ValueChanged<int> onNavigate;

  Future<void> _playFavorites(
    BuildContext context,
    PlayerController controller,
  ) async {
    await controller.playFavorites();
  }

  Future<void> _shuffle(
    BuildContext context,
    PlayerController controller,
  ) async {
    await controller.playShuffleLibrary();
  }

  Future<void> _searchMood(
    BuildContext context,
    PlayerController controller,
    String query,
  ) async {
    controller.searchFromExternal(query);
    onNavigate(1);
  }

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final colors = StarlightTheme.colors(context);
    final scheme = Theme.of(context).colorScheme;
    final spec = AdaptiveSpec.of(context);
    final horizontal = spec.horizontalPadding;
    final recent = controller.recentTracks;
    final library = controller.library;
    final favorites = controller.favoriteTracks;
    final textScaleExtra = MediaQuery.textScalerOf(context).scale(14) - 14;
    final cardHeight = 238.0 + textScaleExtra * 4.5;

    return Scrollbar(
      child: SingleChildScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: EdgeInsets.fromLTRB(horizontal, 14, horizontal, 24),
        child: PageWidth(
          maxWidth: spec.maxContentWidth,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              _HomeTopBar(
                controller: controller,
                onProfile: () => onNavigate(3),
                showMark: !spec.useRail,
              ),
              const SizedBox(height: 14),
              _HeroCard(
                controller: controller,
                onFindMusic: () => onNavigate(1),
                onOpenLibrary: () => onNavigate(2),
                onPlayFavorites: () => _playFavorites(context, controller),
                onShuffle: () => _shuffle(context, controller),
              ),
              const SizedBox(height: 20),
              Text(
                'Настроение',
                style: Theme.of(context).textTheme.titleLarge
                    ?.copyWith(fontSize: 20),
              ),
              const SizedBox(height: 10),
              SizedBox(
                height: 40,
                child: ListView(
                  scrollDirection: Axis.horizontal,
                  physics: const BouncingScrollPhysics(),
                  children: [
                    _MoodChip(
                      label: 'Синтвейв',
                      icon: Icons.nightlight_round,
                      onTap: () => _searchMood(
                        context,
                        controller,
                        'synthwave night drive',
                      ),
                    ),
                    _MoodChip(
                      label: 'Хип-хоп',
                      icon: Icons.mic_external_on_rounded,
                      onTap: () => _searchMood(
                        context,
                        controller,
                        'underground hip hop',
                      ),
                    ),
                    _MoodChip(
                      label: 'Хаус',
                      icon: Icons.graphic_eq_rounded,
                      onTap: () =>
                          _searchMood(context, controller, 'deep house mix'),
                    ),
                    _MoodChip(
                      label: 'Эмбиент',
                      icon: Icons.cloud_queue_rounded,
                      onTap: () => _searchMood(
                        context,
                        controller,
                        'ambient space music',
                      ),
                    ),
                    _MoodChip(
                      label: 'Инди',
                      icon: Icons.album_rounded,
                      onTap: () => _searchMood(
                        context,
                        controller,
                        'indie rock playlist',
                      ),
                    ),
                    _MoodChip(
                      label: 'Драм-н-бейс',
                      icon: Icons.bolt_rounded,
                      onTap: () =>
                          _searchMood(context, controller, 'drum and bass mix'),
                    ),
                  ],
                ),
              ),
              if (recent.isNotEmpty) ...[
                SectionHeader(title: 'Недавно слушали'),
                _TrackRail(
                  height: cardHeight,
                  tracks: recent.take(10).toList(),
                  onTap: (track) => controller.playTrack(track, queue: recent),
                ),
              ],
              if (favorites.isNotEmpty) ...[
                SectionHeader(
                  title: 'Любимые',
                  actionLabel: 'Все',
                  onAction: () => onNavigate(2),
                ),
                _TrackRail(
                  height: cardHeight,
                  tracks: favorites.take(10).toList(),
                  onTap: (track) =>
                      controller.playTrack(track, queue: favorites),
                ),
              ],
              if (library.isNotEmpty) ...[
                SectionHeader(
                  title: 'Из медиатеки',
                  actionLabel: 'Все',
                  onAction: () => onNavigate(2),
                ),
                _TrackRail(
                  height: cardHeight,
                  tracks: library.take(12).toList(),
                  onTap: (track) => controller.playTrack(track, queue: library),
                ),
              ],
              if (library.isEmpty) ...[
                const SizedBox(height: 8),
                GlassCard(
                  strong: true,
                  radius: 28,
                  padding: const EdgeInsets.fromLTRB(20, 20, 20, 20),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Container(
                            width: 42,
                            height: 42,
                            decoration: BoxDecoration(
                              color: scheme.secondaryContainer,
                              borderRadius: BorderRadius.circular(14),
                            ),
                            child: Icon(
                              Icons.travel_explore_rounded,
                              color: scheme.primary,
                              size: 23,
                            ),
                          ),
                          const SizedBox(width: 12),
                          Expanded(
                            child: Text(
                              'С чего начать',
                              style: Theme.of(context).textTheme.titleMedium,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 12),
                      Text(
                        'Найди трек или исполнителя в поиске. Starlight Cloud подберёт аудио, обложку и текст, а плеер окрасит интерфейс под первую же песню.',
                        style: Theme.of(context).textTheme.bodyMedium,
                      ),
                      const SizedBox(height: 14),
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: [
                          _MiniFeature(
                            icon: Icons.palette_rounded,
                            text: 'Цвет из обложки',
                            background: colors.glass,
                            color: scheme.primary,
                          ),
                          _MiniFeature(
                            icon: Icons.lyrics_rounded,
                            text: 'Текст в такт',
                            background: colors.glass,
                            color: scheme.primary,
                          ),
                          _MiniFeature(
                            icon: Icons.devices_rounded,
                            text: 'Фолд и флип',
                            background: colors.glass,
                            color: scheme.primary,
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ],
              const SizedBox(height: 8),
            ],
          ),
        ),
      ),
    );
  }
}

class _HomeTopBar extends StatelessWidget {
  const _HomeTopBar({
    required this.controller,
    required this.onProfile,
    required this.showMark,
  });
  final PlayerController controller;
  final VoidCallback onProfile;
  final bool showMark;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightTheme.colors(context);
    final scheme = Theme.of(context).colorScheme;
    return Row(
      children: [
        if (showMark) ...[
          const StarlightMark(size: 42, radius: 14),
          const SizedBox(width: 11),
        ],
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'STARLIGHT',
                style: Theme.of(context).textTheme.labelSmall?.copyWith(
                  fontSize: 10,
                  fontWeight: FontWeight.w800,
                  letterSpacing: 1.6,
                  color: scheme.primary,
                ),
              ),
              Text(
                'Твой плеер',
                style: Theme.of(context).textTheme.titleLarge
                    ?.copyWith(fontSize: 21, height: 1.1),
              ),
            ],
          ),
        ),
        GlassCard(
          strong: true,
          radius: 20,
          shadow: false,
          padding: const EdgeInsets.symmetric(horizontal: 11, vertical: 7),
          onTap: onProfile,
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                width: 8,
                height: 8,
                decoration: BoxDecoration(
                  color: controller.serverOnline
                      ? const Color(0xff279e70)
                      : scheme.onSurfaceVariant.withValues(alpha: 0.45),
                  shape: BoxShape.circle,
                  boxShadow: controller.serverOnline
                      ? [
                          BoxShadow(
                            color: const Color(0xff279e70)
                                .withValues(alpha: 0.3),
                            blurRadius: 6,
                            spreadRadius: 2,
                          ),
                        ]
                      : null,
                ),
              ),
              const SizedBox(width: 7),
              Text(
                controller.serverOnline ? 'Cloud' : 'Офлайн',
                style: TextStyle(
                  fontSize: 11.5,
                  fontWeight: FontWeight.w700,
                  color: controller.serverOnline
                      ? scheme.onSurface
                      : colors.heroMuted,
                ),
              ),
            ],
          ),
        ),
      ],
    );
  }
}

class _HeroCard extends StatelessWidget {
  const _HeroCard({
    required this.controller,
    required this.onFindMusic,
    required this.onOpenLibrary,
    required this.onPlayFavorites,
    required this.onShuffle,
  });

  final PlayerController controller;
  final VoidCallback onFindMusic;
  final VoidCallback onOpenLibrary;
  final VoidCallback onPlayFavorites;
  final VoidCallback onShuffle;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightTheme.colors(context);
    final scheme = Theme.of(context).colorScheme;
    final libraryCount = controller.library.length;
    final favoritesCount = controller.favoriteTracks.length;
    return AnimatedContainer(
      duration: kThemeTransition,
      curve: kThemeCurve,
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(32),
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [colors.heroStart, colors.heroMid, colors.heroEnd],
          stops: const [0, 0.5, 1],
        ),
        boxShadow: [
          BoxShadow(
            color: scheme.primary.withValues(alpha: 0.14),
            blurRadius: 34,
            offset: const Offset(0, 16),
          ),
        ],
      ),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(32),
        child: Stack(
          children: [
            Positioned(
              right: -50,
              top: -72,
              child: _DecorativeOrb(
                size: 220,
                color: Colors.white.withValues(alpha: 0.20),
              ),
            ),
            Positioned(
              right: 34,
              bottom: -96,
              child: _DecorativeOrb(
                size: 210,
                color: colors.heroEnd.withValues(alpha: 0.22),
              ),
            ),
            Positioned(
              right: -46,
              bottom: -90,
              child: _DecorativeOrb(
                size: 190,
                color: Colors.white.withValues(alpha: 0.12),
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(24, 22, 22, 24),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    'STARLIGHT / MUSIC',
                    style: TextStyle(
                      fontSize: 11.5,
                      fontWeight: FontWeight.w800,
                      letterSpacing: 1.5,
                      color: colors.heroLabel,
                    ),
                  ),
                  const SizedBox(height: 10),
                  Text(
                    'Твоя музыка',
                    style: Theme.of(context).textTheme.displaySmall?.copyWith(
                      fontSize: 36,
                      height: 1.02,
                      fontWeight: FontWeight.w800,
                      color: colors.heroInk,
                      letterSpacing: -1.2,
                    ),
                  ),
                  const SizedBox(height: 8),
                  Text(
                    libraryCount == 0
                        ? 'Добавь первый трек — и он появится здесь'
                        : '${pluralTracks(libraryCount)} · $favoritesCount в избранном',
                    style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                      fontSize: 14.5,
                      color: colors.heroMuted,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                  const SizedBox(height: 21),
                  Wrap(
                    spacing: 9,
                    runSpacing: 9,
                    children: [
                      if (favoritesCount > 0)
                        FilledButton.icon(
                          onPressed: onPlayFavorites,
                          icon: const Icon(Icons.play_arrow_rounded, size: 21),
                          label: const Text('Слушать любимое'),
                        )
                      else
                        FilledButton.icon(
                          onPressed: onFindMusic,
                          icon: const Icon(Icons.search_rounded, size: 20),
                          label: const Text('Найти музыку'),
                        ),
                      if (libraryCount > 0) ...[
                        FilledButton.tonalIcon(
                          onPressed: onOpenLibrary,
                          icon: const Icon(
                            Icons.library_music_rounded,
                            size: 19,
                          ),
                          label: const Text('Медиатека'),
                        ),
                        FilledButton.tonalIcon(
                          onPressed: onShuffle,
                          icon: const Icon(Icons.shuffle_rounded, size: 19),
                          label: const Text('Перемешать'),
                        ),
                      ] else
                        FilledButton.tonalIcon(
                          onPressed: onOpenLibrary,
                          icon: const Icon(
                            Icons.library_music_rounded,
                            size: 19,
                          ),
                          label: const Text('Медиатека'),
                        ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _DecorativeOrb extends StatelessWidget {
  const _DecorativeOrb({required this.size, required this.color});
  final double size;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(shape: BoxShape.circle, color: color),
    );
  }
}

class _MoodChip extends StatelessWidget {
  const _MoodChip({
    required this.label,
    required this.icon,
    required this.onTap,
  });
  final String label;
  final IconData icon;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightTheme.colors(context);
    final scheme = Theme.of(context).colorScheme;
    return Padding(
      padding: const EdgeInsets.only(right: 8),
      child: GlassCard(
        strong: true,
        shadow: false,
        radius: 22,
        padding: EdgeInsets.zero,
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 9),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(icon, size: 17, color: scheme.primary),
              const SizedBox(width: 7),
              Text(
                label,
                style: TextStyle(
                  fontSize: 13,
                  fontWeight: FontWeight.w700,
                  color: colors.heroInk.withValues(alpha: 0.88),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _MiniFeature extends StatelessWidget {
  const _MiniFeature({
    required this.icon,
    required this.text,
    required this.background,
    required this.color,
  });
  final IconData icon;
  final String text;
  final Color background;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 11, vertical: 8),
      decoration: BoxDecoration(
        color: background,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: StarlightTheme.colors(context).glassBorder),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 16, color: color),
          const SizedBox(width: 6),
          Text(
            text,
            style: TextStyle(
              fontSize: 12,
              fontWeight: FontWeight.w600,
              color: Theme.of(context).colorScheme.onSurface,
            ),
          ),
        ],
      ),
    );
  }
}

class _TrackRail extends StatelessWidget {
  const _TrackRail({
    required this.tracks,
    required this.height,
    required this.onTap,
  });
  final List<Track> tracks;
  final double height;
  final ValueChanged<Track> onTap;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      height: height,
      child: ListView.separated(
        scrollDirection: Axis.horizontal,
        physics: const BouncingScrollPhysics(),
        clipBehavior: Clip.none,
        padding: const EdgeInsets.only(left: 2, right: 2, bottom: 2),
        itemCount: tracks.length,
        separatorBuilder: (_, _) => const SizedBox(width: 10),
        itemBuilder: (context, index) {
          final track = tracks[index];
          return TrackCard(track: track, onTap: () => onTap(track));
        },
      ),
    );
  }
}
