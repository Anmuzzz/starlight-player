import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import 'common.dart';

class SoundCloudAvatar extends StatelessWidget {
  const SoundCloudAvatar({
    super.key,
    required this.artist,
    this.size = 64,
    this.heroTag,
  });

  final SoundCloudArtist artist;
  final double size;
  final Object? heroTag;

  String get _initials {
    final parts = artist.name
        .trim()
        .split(RegExp(r'\s+'))
        .where((part) => part.isNotEmpty)
        .toList();
    if (parts.isEmpty) return '';
    if (parts.length == 1) {
      return String.fromCharCodes(parts.first.runes.take(2)).toUpperCase();
    }
    return '${String.fromCharCodes(parts.first.runes.take(1))}${String.fromCharCodes(parts[1].runes.take(1))}'
        .toUpperCase();
  }

  @override
  Widget build(BuildContext context) {
    final controller = context.read<PlayerController>();
    final scheme = Theme.of(context).colorScheme;
    final fallback = DecoratedBox(
      decoration: BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [scheme.primaryContainer, scheme.secondaryContainer],
        ),
      ),
      child: Center(
        child: _initials.isEmpty
            ? Icon(
                Icons.person_rounded,
                color: scheme.onPrimaryContainer,
                size: size * 0.46,
              )
            : Text(
                _initials,
                style: TextStyle(
                  fontSize: size * 0.32,
                  fontWeight: FontWeight.w800,
                  color: scheme.onPrimaryContainer,
                ),
              ),
      ),
    );
    Widget image = ClipOval(
      child: SizedBox(
        width: size,
        height: size,
        child: artist.avatar.trim().isEmpty
            ? fallback
            : Image.network(
                controller.api.resolve(artist.avatar),
                fit: BoxFit.cover,
                gaplessPlayback: true,
                excludeFromSemantics: true,
                errorBuilder: (context, error, stackTrace) => fallback,
              ),
      ),
    );
    if (heroTag != null) image = Hero(tag: heroTag!, child: image);
    return Container(
      width: size + 6,
      height: size + 6,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        border: Border.all(
          color: scheme.primary.withValues(alpha: 0.28),
          width: 2,
        ),
        boxShadow: [
          BoxShadow(
            color: scheme.primary.withValues(alpha: 0.16),
            blurRadius: 18,
            offset: const Offset(0, 7),
          ),
        ],
      ),
      child: image,
    );
  }
}

String _avatarHeroTag(SoundCloudArtist artist) =>
    'sc-artist-avatar-${artist.id}';

class ArtistMatchSection extends StatelessWidget {
  const ArtistMatchSection({
    super.key,
    required this.artists,
    required this.onOpen,
    this.artistsAvailable = true,
  });

  final List<SoundCloudArtist> artists;
  final ValueChanged<SoundCloudArtist> onOpen;
  final bool artistsAvailable;

  @override
  Widget build(BuildContext context) {
    if (artists.isEmpty && artistsAvailable) return const SizedBox.shrink();
    final scheme = Theme.of(context).colorScheme;
    final exact = artists
        .where((artist) => artist.exact)
        .toList(growable: false);
    final others = artists
        .where((artist) => !artist.exact)
        .toList(growable: false);
    final scale = MediaQuery.textScalerOf(context)
        .scale(1)
        .clamp(1.0, 2.5)
        .toDouble();
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Row(
          children: [
            Expanded(
              child: Text(
                'Исполнители',
                style: Theme.of(context).textTheme.titleLarge
                    ?.copyWith(fontSize: 20),
              ),
            ),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 4),
              decoration: BoxDecoration(
                color: scheme.secondaryContainer,
                borderRadius: BorderRadius.circular(9),
              ),
              child: Text(
                'SoundCloud',
                style: TextStyle(
                  fontSize: 10.5,
                  fontWeight: FontWeight.w800,
                  letterSpacing: 0.2,
                  color: scheme.onSecondaryContainer,
                ),
              ),
            ),
          ],
        ),
        const SizedBox(height: 10),
        if (!artistsAvailable)
          GlassCard(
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
                    'Поиск исполнителей SoundCloud сейчас недоступен. Треки продолжают искаться.',
                    style: Theme.of(context).textTheme.bodySmall
                        ?.copyWith(height: 1.35),
                  ),
                ),
              ],
            ),
          ),
        for (final artist in exact) ...[
          _FeaturedArtistCard(artist: artist, onTap: () => onOpen(artist)),
          const SizedBox(height: 10),
        ],
        if (others.isNotEmpty) ...[
          if (exact.isNotEmpty)
            Padding(
              padding: const EdgeInsets.only(bottom: 8, top: 2),
              child: Text(
                'Другие исполнители',
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(fontSize: 11.5, fontWeight: FontWeight.w700),
              ),
            ),
          SizedBox(
            height: 146 + (scale - 1) * 34,
            child: ListView.separated(
              scrollDirection: Axis.horizontal,
              physics: const BouncingScrollPhysics(),
              padding: const EdgeInsets.symmetric(horizontal: 2),
              itemCount: others.length,
              separatorBuilder: (context, index) => const SizedBox(width: 9),
              itemBuilder: (context, index) {
                final artist = others[index];
                return _CompactArtistTile(
                  artist: artist,
                  onTap: () => onOpen(artist),
                );
              },
            ),
          ),
        ],
        const SizedBox(height: 14),
      ],
    );
  }
}

class _FeaturedArtistCard extends StatelessWidget {
  const _FeaturedArtistCard({required this.artist, required this.onTap});
  final SoundCloudArtist artist;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final label = [
      'Открыть профиль артиста ${artist.name} в Starlight',
      if (artist.verified) 'подтверждённый артист',
      if (artist.exact) 'точное совпадение',
      followersLabel(artist.followers),
      pluralTracks(artist.trackCount),
    ].join('. ');
    return Semantics(
      container: true,
      button: true,
      label: label,
      onTap: onTap,
      excludeSemantics: true,
      child: GlassCard(
        strong: true,
        radius: 24,
        padding: const EdgeInsets.fromLTRB(14, 12, 8, 12),
        onTap: onTap,
        child: Row(
          children: [
            SoundCloudAvatar(
              artist: artist,
              size: 68,
              heroTag: _avatarHeroTag(artist),
            ),
            const SizedBox(width: 13),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  if (artist.exact)
                    Container(
                      margin: const EdgeInsets.only(bottom: 5),
                      padding: const EdgeInsets.symmetric(
                        horizontal: 8,
                        vertical: 3,
                      ),
                      decoration: BoxDecoration(
                        color: scheme.primaryContainer,
                        borderRadius: BorderRadius.circular(8),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(
                            Icons.check_circle_rounded,
                            size: 12.5,
                            color: scheme.onPrimaryContainer,
                          ),
                          const SizedBox(width: 4),
                          Flexible(
                            child: Text(
                              'Точное совпадение',
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: TextStyle(
                                fontSize: 10.5,
                                fontWeight: FontWeight.w800,
                                color: scheme.onPrimaryContainer,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  Row(
                    children: [
                      Flexible(
                        child: Text(
                          artist.name,
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                          style: Theme.of(context).textTheme.titleLarge
                              ?.copyWith(fontSize: 19, height: 1.12),
                        ),
                      ),
                      if (artist.verified) ...[
                        const SizedBox(width: 5),
                        Tooltip(
                          message: 'Подтверждённый артист SoundCloud',
                          child: Icon(
                            Icons.verified_rounded,
                            size: 18,
                            color: scheme.primary,
                            semanticLabel: 'Подтверждённый артист',
                          ),
                        ),
                      ],
                    ],
                  ),
                  if (artist.handle.isNotEmpty) ...[
                    const SizedBox(height: 2),
                    Text(
                      artist.handle,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.bodySmall?.copyWith(
                        fontSize: 11.5,
                        color: scheme.primary,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ],
                  const SizedBox(height: 5),
                  Text(
                    '${followersLabel(artist.followers)} · ${pluralTracks(artist.trackCount)}',
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: Theme.of(context).textTheme.bodySmall
                        ?.copyWith(fontSize: 11.5, height: 1.25),
                  ),
                ],
              ),
            ),
            const SizedBox(width: 6),
            Icon(
              Icons.chevron_right_rounded,
              color: scheme.onSurfaceVariant,
              size: 23,
            ),
          ],
        ),
      ),
    );
  }
}

class _CompactArtistTile extends StatelessWidget {
  const _CompactArtistTile({required this.artist, required this.onTap});
  final SoundCloudArtist artist;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 104,
      child: GlassCard(
        radius: 20,
        shadow: false,
        padding: const EdgeInsets.fromLTRB(6, 8, 6, 8),
        onTap: onTap,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            SoundCloudAvatar(
              artist: artist,
              size: 54,
              heroTag: _avatarHeroTag(artist),
            ),
            const SizedBox(height: 5),
            Text(
              artist.name,
              maxLines: 2,
              overflow: TextOverflow.ellipsis,
              textAlign: TextAlign.center,
              style: Theme.of(context).textTheme.titleSmall
                  ?.copyWith(fontSize: 11.5, height: 1.16),
            ),
          ],
        ),
      ),
    );
  }
}
