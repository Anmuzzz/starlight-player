import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/palette.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';

const Duration kThemeTransition = Duration(milliseconds: 650);
const Cubic kThemeCurve = Curves.easeOutCubic;

class StarlightBackdrop extends StatelessWidget {
  const StarlightBackdrop({
    super.key,
    required this.palette,
    required this.child,
  });

  final StarlightPalette palette;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightColors.fromPalette(palette);
    return AnimatedContainer(
      duration: kThemeTransition,
      curve: kThemeCurve,
      decoration: BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [
            colors.backdropStart,
            colors.backdropMid,
            colors.backdropEnd,
          ],
          stops: const [0, 0.48, 1],
        ),
      ),
      child: Stack(
        clipBehavior: Clip.hardEdge,
        children: [
          Positioned(
            left: -190,
            top: -230,
            width: 560,
            height: 560,
            child: IgnorePointer(child: _Glow(color: colors.glowA)),
          ),
          Positioned(
            right: -220,
            top: -260,
            width: 680,
            height: 680,
            child: IgnorePointer(child: _Glow(color: colors.glowB)),
          ),
          Positioned(
            left: -180,
            bottom: -380,
            width: 620,
            height: 620,
            child: IgnorePointer(
              child: _Glow(
                color: colors.glowA.withValues(alpha: colors.glowA.a * 0.7),
              ),
            ),
          ),
          Positioned.fill(child: child),
        ],
      ),
    );
  }
}

class _Glow extends StatelessWidget {
  const _Glow({required this.color});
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

class StarlightMark extends StatelessWidget {
  const StarlightMark({
    super.key,
    this.size = 44,
    this.radius = 15,
    this.iconSize,
  });
  final double size;
  final double radius;
  final double? iconSize;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(radius),
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [
            Color.lerp(scheme.primary, colors.heroEnd, 0.28)!,
            scheme.primary,
          ],
        ),
        boxShadow: [
          BoxShadow(
            color: scheme.primary.withValues(alpha: 0.24),
            blurRadius: size * 0.38,
            offset: Offset(0, size * 0.16),
          ),
        ],
      ),
      child: Icon(
        Icons.auto_awesome_rounded,
        color: Colors.white,
        size: iconSize ?? size * 0.52,
      ),
    );
  }
}

class GlassCard extends StatelessWidget {
  const GlassCard({
    super.key,
    required this.child,
    this.padding = const EdgeInsets.all(16),
    this.margin,
    this.radius = 26,
    this.strong = false,
    this.onTap,
    this.color,
    this.borderColor,
    this.shadow = true,
  });

  final Widget child;
  final EdgeInsetsGeometry padding;
  final EdgeInsetsGeometry? margin;
  final double radius;
  final bool strong;
  final VoidCallback? onTap;
  final Color? color;
  final Color? borderColor;
  final bool shadow;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightTheme.colors(context);
    final scheme = Theme.of(context).colorScheme;
    final card = AnimatedContainer(
      duration: kThemeTransition,
      curve: kThemeCurve,
      margin: margin,
      padding: padding,
      decoration: BoxDecoration(
        color: color ?? (strong ? colors.glassStrong : colors.glass),
        borderRadius: BorderRadius.circular(radius),
        border: Border.all(color: borderColor ?? colors.glassBorder),
        boxShadow: shadow
            ? [
                BoxShadow(
                  color: scheme.onSurface.withValues(alpha: 0.07),
                  blurRadius: 26,
                  offset: const Offset(0, 12),
                ),
              ]
            : null,
      ),
      child: child,
    );
    if (onTap == null) return card;
    return Material(
      color: Colors.transparent,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(radius),
        child: card,
      ),
    );
  }
}

class GlassIconButton extends StatelessWidget {
  const GlassIconButton({
    super.key,
    required this.icon,
    required this.onTap,
    this.tooltip,
    this.iconSize = 22,
    this.active = false,
    this.size = 44,
    this.background,
    this.foreground,
  });

  final IconData icon;
  final VoidCallback? onTap;
  final String? tooltip;
  final double iconSize;
  final bool active;
  final double size;
  final Color? background;
  final Color? foreground;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    return IconButton(
      onPressed: onTap,
      tooltip: tooltip,
      icon: Icon(icon, size: iconSize),
      style: IconButton.styleFrom(
        minimumSize: Size(size, size),
        padding: EdgeInsets.zero,
        backgroundColor:
            background ?? (active ? scheme.primaryContainer : colors.glass),
        foregroundColor:
            foreground ?? (active ? scheme.primary : scheme.onSurface),
        side: BorderSide(color: colors.glassBorder),
        shape: const CircleBorder(),
      ),
    );
  }
}

class CoverArt extends StatelessWidget {
  const CoverArt({
    super.key,
    required this.coverPath,
    required this.size,
    this.radius = 18,
    this.heroTag,
  });

  final String coverPath;
  final double size;
  final double radius;
  final Object? heroTag;

  @override
  Widget build(BuildContext context) {
    final controller = context.read<PlayerController>();
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    final url = controller.api.resolve(coverPath);
    Widget placeholder() => Container(
      color: scheme.secondaryContainer,
      alignment: Alignment.center,
      child: Icon(
        Icons.music_note_rounded,
        color: scheme.primary,
        size: size * 0.44,
      ),
    );
    Widget art = ClipRRect(
      borderRadius: BorderRadius.circular(radius),
      child: SizedBox(
        width: size,
        height: size,
        child: url.isEmpty
            ? placeholder()
            : Image.network(
                url,
                fit: BoxFit.cover,
                gaplessPlayback: true,
                frameBuilder: (context, child, frame, wasSynchronouslyLoaded) {
                  if (wasSynchronouslyLoaded) return child;
                  return Stack(
                    fit: StackFit.expand,
                    children: [
                      placeholder(),
                      AnimatedOpacity(
                        opacity: frame == null ? 0 : 1,
                        duration: const Duration(milliseconds: 320),
                        curve: Curves.easeOut,
                        child: child,
                      ),
                    ],
                  );
                },
                errorBuilder: (context, error, stackTrace) => placeholder(),
              ),
      ),
    );
    final hatSize = (size * .40).clamp(20.0, 100.0);
    art = Stack(
      clipBehavior: Clip.none,
      fit: StackFit.expand,
      children: [
        art,
        Positioned(
          top: -hatSize * .12,
          right: -hatSize * .06,
          child: IgnorePointer(
            child: CustomPaint(
              size: Size.square(hatSize),
              painter: const _HolidayHat(),
            ),
          ),
        ),
      ],
    );
    if (heroTag != null) {
      art = Hero(tag: heroTag!, child: art);
    }
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(radius),
        border: Border.all(color: colors.glassBorder),
        boxShadow: [
          BoxShadow(
            color: scheme.primary.withValues(alpha: 0.18),
            blurRadius: size * 0.18,
            offset: Offset(0, size * 0.08),
          ),
        ],
      ),
      child: art,
    );
  }
}

class _HolidayHat extends CustomPainter {
  const _HolidayHat();
  @override
  void paint(Canvas canvas, Size size) {
    canvas.save();
    canvas.scale(size.width / 100);
    final red = Paint()..color = const Color(0xffdf2342);
    final white = Paint()..color = const Color(0xfffff8ee);
    final cap = Path()
      ..moveTo(9, 53)
      ..quadraticBezierTo(49, -11, 74, 20)
      ..quadraticBezierTo(87, 36, 90, 64)
      ..lineTo(75, 68)
      ..lineTo(65, 49)
      ..lineTo(61, 74)
      ..close();
    canvas.drawShadow(cap, const Color(0xff311125), 3, true);
    canvas.drawPath(cap, red);
    canvas.drawPath(
      Path()
        ..moveTo(61, 73)
        ..lineTo(44, 63)
        ..lineTo(66, 33)
        ..close(),
      Paint()..color = const Color(0xffaf1032),
    );
    canvas.save();
    canvas.translate(8, 41);
    canvas.rotate(.35);
    final brim = RRect.fromRectAndRadius(
      const Rect.fromLTWH(0, 0, 68, 22),
      const Radius.circular(9),
    );
    canvas.drawRRect(
      brim.shift(const Offset(0, 3)),
      Paint()..color = const Color(0x70000000),
    );
    canvas.drawRRect(brim, white);
    canvas.restore();
    canvas.drawCircle(const Offset(85, 67), 13, white);
    canvas.restore();
  }

  @override
  bool shouldRepaint(_HolidayHat oldDelegate) => false;
}

class SoftTabs extends StatelessWidget {
  const SoftTabs({
    super.key,
    required this.labels,
    required this.selected,
    required this.onChanged,
  });
  final List<String> labels;
  final int selected;
  final ValueChanged<int> onChanged;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightTheme.colors(context);
    final scheme = Theme.of(context).colorScheme;
    return Container(
      padding: const EdgeInsets.all(4),
      decoration: BoxDecoration(
        color: colors.glass,
        borderRadius: BorderRadius.circular(22),
        border: Border.all(color: colors.glassBorder),
      ),
      child: Row(
        children: [
          for (var index = 0; index < labels.length; index++)
            Expanded(
              child: Semantics(
                button: true,
                selected: index == selected,
                child: InkWell(
                  onTap: () => onChanged(index),
                  borderRadius: BorderRadius.circular(18),
                  child: AnimatedContainer(
                    duration: const Duration(milliseconds: 240),
                    curve: Curves.easeOutCubic,
                    padding: const EdgeInsets.symmetric(
                      vertical: 10,
                      horizontal: 8,
                    ),
                    alignment: Alignment.center,
                    decoration: BoxDecoration(
                      color: index == selected
                          ? scheme.primaryContainer
                          : Colors.transparent,
                      borderRadius: BorderRadius.circular(18),
                    ),
                    child: Text(
                      labels[index],
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.labelLarge?.copyWith(
                        fontSize: 13,
                        color: index == selected
                            ? scheme.onPrimaryContainer
                            : scheme.onSurfaceVariant,
                        fontWeight: index == selected
                            ? FontWeight.w700
                            : FontWeight.w600,
                      ),
                    ),
                  ),
                ),
              ),
            ),
        ],
      ),
    );
  }
}

class SectionHeader extends StatelessWidget {
  const SectionHeader({
    super.key,
    required this.title,
    this.actionLabel,
    this.onAction,
  });
  final String title;
  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(4, 22, 4, 12),
      child: Row(
        children: [
          Expanded(
            child: Text(
              title,
              style: Theme.of(context).textTheme.titleLarge
                  ?.copyWith(fontSize: 21),
            ),
          ),
          if (actionLabel != null && onAction != null)
            TextButton(
              onPressed: onAction,
              child: Text(
                actionLabel!,
                style: const TextStyle(
                  fontWeight: FontWeight.w700,
                  fontSize: 13,
                ),
              ),
            ),
        ],
      ),
    );
  }
}

class EmptyState extends StatelessWidget {
  const EmptyState({
    super.key,
    required this.icon,
    required this.title,
    required this.message,
    this.actionLabel,
    this.onAction,
  });
  final IconData icon;
  final String title;
  final String message;

  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return Center(
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 430),
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                width: 78,
                height: 78,
                decoration: BoxDecoration(
                  color: scheme.secondaryContainer,
                  borderRadius: BorderRadius.circular(26),
                ),
                child: Icon(icon, color: scheme.primary, size: 38),
              ),
              const SizedBox(height: 18),
              Text(
                title,
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.titleLarge,
              ),
              const SizedBox(height: 7),
              Text(
                message,
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.bodyMedium,
              ),
              if (actionLabel != null && onAction != null) ...[
                const SizedBox(height: 18),
                FilledButton(onPressed: onAction, child: Text(actionLabel!)),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class PageWidth extends StatelessWidget {
  const PageWidth({super.key, required this.child, this.maxWidth = 1180});
  final Widget child;
  final double maxWidth;

  @override
  Widget build(BuildContext context) {
    return Align(
      alignment: Alignment.topCenter,
      child: ConstrainedBox(
        constraints: BoxConstraints(maxWidth: maxWidth),
        child: child,
      ),
    );
  }
}

class LoadingPill extends StatelessWidget {
  const LoadingPill({super.key, this.label = 'Загрузка…'});
  final String label;

  @override
  Widget build(BuildContext context) {
    return GlassCard(
      strong: true,
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
      radius: 20,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          const SizedBox(
            width: 16,
            height: 16,
            child: CircularProgressIndicator(strokeWidth: 2.2),
          ),
          const SizedBox(width: 12),
          Text(
            label,
            style: TextStyle(
              fontWeight: FontWeight.w700,
              color: Theme.of(context).colorScheme.onSurface,
            ),
          ),
        ],
      ),
    );
  }
}
