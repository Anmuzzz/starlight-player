import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/formatters.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import '../widgets/common.dart';

class ProfilePage extends StatelessWidget {
  const ProfilePage({super.key});

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final spec = AdaptiveSpec.of(context);
    final horizontal = spec.horizontalPadding;
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    final top = controller.topTracks;

    return SingleChildScrollView(
      physics: const BouncingScrollPhysics(
        parent: AlwaysScrollableScrollPhysics(),
      ),
      padding: EdgeInsets.fromLTRB(horizontal, 14, horizontal, 28),
      child: PageWidth(
        maxWidth: spec.maxContentWidth,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(
              'Профиль',
              style: Theme.of(context).textTheme.displaySmall
                  ?.copyWith(fontSize: 30),
            ),
            const SizedBox(height: 4),
            Text(
              'Локальная медиатека и подключение к Starlight Cloud',
              style: Theme.of(context).textTheme.bodySmall
                  ?.copyWith(fontSize: 12.5),
            ),
            const SizedBox(height: 16),
            GlassCard(
              strong: true,
              radius: 28,
              padding: const EdgeInsets.all(16),
              child: Row(
                children: [
                  const StarlightMark(size: 58, radius: 19),
                  const SizedBox(width: 14),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Мой профиль',
                          style: Theme.of(context).textTheme.titleLarge
                              ?.copyWith(fontSize: 20),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          '${pluralTracks(controller.library.length)} · ${controller.favoriteTracks.length} в избранном',
                          style: Theme.of(context).textTheme.bodySmall
                              ?.copyWith(fontSize: 12.5),
                        ),
                      ],
                    ),
                  ),
                  Container(
                    padding: const EdgeInsets.symmetric(
                      horizontal: 10,
                      vertical: 6,
                    ),
                    decoration: BoxDecoration(
                      color: scheme.secondaryContainer,
                      borderRadius: BorderRadius.circular(14),
                    ),
                    child: Text(
                      'MOBILE',
                      style: TextStyle(
                        fontSize: 10,
                        fontWeight: FontWeight.w800,
                        letterSpacing: 0.8,
                        color: scheme.onSecondaryContainer,
                      ),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 14),
            GlassCard(
              radius: 28,
              padding: const EdgeInsets.all(18),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Container(
                        width: 44,
                        height: 44,
                        decoration: BoxDecoration(
                          borderRadius: BorderRadius.circular(15),
                          gradient: LinearGradient(
                            colors: [scheme.primary, colors.heroEnd],
                          ),
                        ),
                        child: const Icon(
                          Icons.cloud_rounded,
                          color: Colors.white,
                          size: 24,
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              'Starlight Cloud',
                              style: Theme.of(context).textTheme.titleMedium
                                  ?.copyWith(fontSize: 17),
                            ),
                            const SizedBox(height: 3),
                            Row(
                              children: [
                                Container(
                                  width: 8,
                                  height: 8,
                                  decoration: BoxDecoration(
                                    shape: BoxShape.circle,
                                    color: controller.serverChecking
                                        ? scheme.outline
                                        : controller.serverOnline
                                        ? const Color(0xff279e70)
                                        : const Color(0xffc25a4a),
                                  ),
                                ),
                                const SizedBox(width: 7),
                                Expanded(
                                  child: Text(
                                    controller.serverChecking
                                        ? 'Проверяем соединение…'
                                        : controller.serverOnline
                                        ? 'Подключено${controller.serverVersion.isEmpty ? '' : ' · v${controller.serverVersion}'}'
                                        : 'Сервер недоступен',
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: Theme.of(context).textTheme.bodySmall
                                        ?.copyWith(
                                          fontSize: 12.5,
                                          fontWeight: FontWeight.w600,
                                          color: scheme.onSurface,
                                        ),
                                  ),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 14),
                  Container(
                    padding: const EdgeInsets.symmetric(
                      horizontal: 12,
                      vertical: 10,
                    ),
                    decoration: BoxDecoration(
                      color: colors.glass,
                      borderRadius: BorderRadius.circular(16),
                      border: Border.all(color: colors.glassBorder),
                    ),
                    child: Row(
                      children: [
                        Icon(
                          Icons.link_rounded,
                          size: 18,
                          color: scheme.onSurfaceVariant,
                        ),
                        const SizedBox(width: 8),
                        Expanded(
                          child: SelectableText(
                            controller.serverBaseUrl,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(
                                  fontSize: 12.5,
                                  fontFamily: 'monospace',
                                  color: scheme.onSurface,
                                ),
                          ),
                        ),
                      ],
                    ),
                  ),
                  if (!controller.serverOnline &&
                      !controller.serverChecking &&
                      controller.serverError != null) ...[
                    const SizedBox(height: 10),
                    Text(
                      controller.serverError!,
                      style: Theme.of(context).textTheme.bodySmall?.copyWith(
                        color: const Color(0xffb74a3c),
                        fontSize: 12.5,
                      ),
                    ),
                  ],
                  const SizedBox(height: 14),
                  Align(
                    alignment: Alignment.centerLeft,
                    child: OutlinedButton.icon(
                      onPressed: controller.serverChecking
                          ? null
                          : controller.refreshServer,
                      icon: controller.serverChecking
                          ? const SizedBox(
                              width: 16,
                              height: 16,
                              child: CircularProgressIndicator(strokeWidth: 2),
                            )
                          : const Icon(Icons.refresh_rounded, size: 19),
                      label: const Text('Проверить соединение'),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 14),
            GlassCard(
              radius: 28,
              padding: const EdgeInsets.all(18),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Icon(
                        Icons.insights_rounded,
                        color: scheme.primary,
                        size: 22,
                      ),
                      const SizedBox(width: 9),
                      Text(
                        'Статистика',
                        style: Theme.of(context).textTheme.titleMedium
                            ?.copyWith(fontSize: 17),
                      ),
                    ],
                  ),
                  const SizedBox(height: 14),
                  if (controller.totalSeconds <= 0) ...[
                    Text(
                      'Послушай немного музыки — здесь появится время прослушивания, любимый исполнитель и топ треков.',
                      style: Theme.of(context).textTheme.bodyMedium
                          ?.copyWith(fontSize: 13.5),
                    ),
                  ] else ...[
                    Row(
                      children: [
                        Expanded(
                          child: _StatTile(
                            label: 'Сегодня',
                            value: formatListening(controller.todaySeconds),
                          ),
                        ),
                        const SizedBox(width: 8),
                        Expanded(
                          child: _StatTile(
                            label: '7 дней',
                            value: formatListening(controller.weekSeconds),
                          ),
                        ),
                        const SizedBox(width: 8),
                        Expanded(
                          child: _StatTile(
                            label: 'Всего',
                            value: formatListening(controller.totalSeconds),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 16),
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                'Любимый исполнитель',
                                style: Theme.of(context).textTheme.bodySmall
                                    ?.copyWith(fontSize: 11.5),
                              ),
                              const SizedBox(height: 3),
                              Text(
                                controller.topArtistName(),
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: Theme.of(context).textTheme.titleSmall
                                    ?.copyWith(fontSize: 14),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                'Прослушиваний',
                                style: Theme.of(context).textTheme.bodySmall
                                    ?.copyWith(fontSize: 11.5),
                              ),
                              const SizedBox(height: 3),
                              Text(
                                '${controller.library.fold<int>(0, (sum, track) => sum + (controller.getTrackPlays(track.id)))}',
                                style: Theme.of(context).textTheme.titleSmall
                                    ?.copyWith(fontSize: 14),
                              ),
                            ],
                          ),
                        ),
                      ],
                    ),
                    if (top.isNotEmpty) ...[
                      const SizedBox(height: 16),
                      Text(
                        'Топ треков',
                        style: Theme.of(context).textTheme.titleSmall
                            ?.copyWith(fontSize: 13.5),
                      ),
                      const SizedBox(height: 8),
                      for (var i = 0; i < top.length; i++)
                        Padding(
                          padding: const EdgeInsets.only(bottom: 8),
                          child: Row(
                            children: [
                              SizedBox(
                                width: 20,
                                child: Text(
                                  '${i + 1}',
                                  style: TextStyle(
                                    fontWeight: FontWeight.w800,
                                    color: scheme.primary,
                                    fontSize: 13,
                                  ),
                                ),
                              ),
                              CoverArt(
                                coverPath: top[i].cover,
                                size: 38,
                                radius: 11,
                              ),
                              const SizedBox(width: 10),
                              Expanded(
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Text(
                                      top[i].title,
                                      maxLines: 1,
                                      overflow: TextOverflow.ellipsis,
                                      style: Theme.of(context)
                                          .textTheme
                                          .titleSmall
                                          ?.copyWith(fontSize: 13),
                                    ),
                                    Text(
                                      top[i].safeArtist,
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
                              Text(
                                formatListening(
                                  controller.getTrackSeconds(top[i].id),
                                ),
                                style: Theme.of(context).textTheme.bodySmall
                                    ?.copyWith(
                                      fontSize: 11.5,
                                      fontWeight: FontWeight.w600,
                                    ),
                              ),
                            ],
                          ),
                        ),
                    ],
                  ],
                ],
              ),
            ),
            const SizedBox(height: 14),
            GlassCard(
              radius: 28,
              padding: const EdgeInsets.all(18),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Icon(
                        Icons.palette_rounded,
                        color: scheme.primary,
                        size: 22,
                      ),
                      const SizedBox(width: 9),
                      Text(
                        'Тема из обложки',
                        style: Theme.of(context).textTheme.titleMedium
                            ?.copyWith(fontSize: 17),
                      ),
                    ],
                  ),
                  const SizedBox(height: 8),
                  Text(
                    'Палитра текущего трека перекрашивает фон, кнопки и стеклянные панели. Цвета меняются плавно.',
                    style: Theme.of(context).textTheme.bodyMedium
                        ?.copyWith(fontSize: 13.5),
                  ),
                  const SizedBox(height: 14),
                  Row(
                    children: [
                      for (final swatch in controller.palette.swatches)
                        Padding(
                          padding: const EdgeInsets.only(right: 8),
                          child: AnimatedContainer(
                            duration: kThemeTransition,
                            curve: kThemeCurve,
                            width: 34,
                            height: 34,
                            decoration: BoxDecoration(
                              color: swatch,
                              shape: BoxShape.circle,
                              border: Border.all(color: colors.glassBorder),
                            ),
                          ),
                        ),
                      const SizedBox(width: 4),
                      Expanded(
                        child: Text(
                          controller.currentTrack == null
                              ? 'Тема по умолчанию'
                              : 'Тема трека',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: Theme.of(context).textTheme.bodySmall
                              ?.copyWith(fontWeight: FontWeight.w600),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
            const SizedBox(height: 18),
            Center(
              child: Text(
                'Starlight Player 1.1.0 · Starlight Cloud',
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(fontSize: 11.5),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _StatTile extends StatelessWidget {
  const _StatTile({required this.label, required this.value});
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 11),
      decoration: BoxDecoration(
        color: colors.glass,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: colors.glassBorder),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            label,
            style: Theme.of(context).textTheme.bodySmall
                ?.copyWith(fontSize: 11.5, color: scheme.onSurfaceVariant),
          ),
          const SizedBox(height: 4),
          Text(
            value,
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
            style: Theme.of(context).textTheme.titleSmall
                ?.copyWith(fontSize: 14.5, color: scheme.onSurface),
          ),
        ],
      ),
    );
  }
}
