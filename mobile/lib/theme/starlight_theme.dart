import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../core/palette.dart';

class StarlightColors extends ThemeExtension<StarlightColors> {
  const StarlightColors({
    required this.backdropStart,
    required this.backdropMid,
    required this.backdropEnd,
    required this.glowA,
    required this.glowB,
    required this.heroStart,
    required this.heroMid,
    required this.heroEnd,
    required this.heroInk,
    required this.heroMuted,
    required this.heroLabel,
    required this.nowStart,
    required this.nowMid,
    required this.nowEnd,
    required this.glass,
    required this.glassStrong,
    required this.glassBorder,
    required this.panelGlass,
    required this.playerBar,
    required this.scrim,
    required this.divider,
  });

  final Color backdropStart;
  final Color backdropMid;
  final Color backdropEnd;
  final Color glowA;
  final Color glowB;
  final Color heroStart;
  final Color heroMid;
  final Color heroEnd;
  final Color heroInk;
  final Color heroMuted;
  final Color heroLabel;
  final Color nowStart;
  final Color nowMid;
  final Color nowEnd;
  final Color glass;
  final Color glassStrong;
  final Color glassBorder;
  final Color panelGlass;
  final Color playerBar;
  final Color scrim;
  final Color divider;

  factory StarlightColors.fromPalette(StarlightPalette p) => StarlightColors(
    backdropStart: p.backdropStart,
    backdropMid: p.backdropMid,
    backdropEnd: p.backdropEnd,
    glowA: p.glowA,
    glowB: p.glowB,
    heroStart: p.heroStart,
    heroMid: p.heroMid,
    heroEnd: p.heroEnd,
    heroInk: p.heroInk,
    heroMuted: p.heroMuted,
    heroLabel: p.heroLabel,
    nowStart: p.nowStart,
    nowMid: p.nowMid,
    nowEnd: p.nowEnd,
    glass: p.glass,
    glassStrong: p.glassStrong,
    glassBorder: p.glassBorder,
    panelGlass: p.panelGlass,
    playerBar: p.playerBar,
    scrim: p.scrim,
    divider: p.divider,
  );

  @override
  StarlightColors copyWith({
    Color? backdropStart,
    Color? backdropMid,
    Color? backdropEnd,
    Color? glowA,
    Color? glowB,
    Color? heroStart,
    Color? heroMid,
    Color? heroEnd,
    Color? heroInk,
    Color? heroMuted,
    Color? heroLabel,
    Color? nowStart,
    Color? nowMid,
    Color? nowEnd,
    Color? glass,
    Color? glassStrong,
    Color? glassBorder,
    Color? panelGlass,
    Color? playerBar,
    Color? scrim,
    Color? divider,
  }) {
    return StarlightColors(
      backdropStart: backdropStart ?? this.backdropStart,
      backdropMid: backdropMid ?? this.backdropMid,
      backdropEnd: backdropEnd ?? this.backdropEnd,
      glowA: glowA ?? this.glowA,
      glowB: glowB ?? this.glowB,
      heroStart: heroStart ?? this.heroStart,
      heroMid: heroMid ?? this.heroMid,
      heroEnd: heroEnd ?? this.heroEnd,
      heroInk: heroInk ?? this.heroInk,
      heroMuted: heroMuted ?? this.heroMuted,
      heroLabel: heroLabel ?? this.heroLabel,
      nowStart: nowStart ?? this.nowStart,
      nowMid: nowMid ?? this.nowMid,
      nowEnd: nowEnd ?? this.nowEnd,
      glass: glass ?? this.glass,
      glassStrong: glassStrong ?? this.glassStrong,
      glassBorder: glassBorder ?? this.glassBorder,
      panelGlass: panelGlass ?? this.panelGlass,
      playerBar: playerBar ?? this.playerBar,
      scrim: scrim ?? this.scrim,
      divider: divider ?? this.divider,
    );
  }

  @override
  StarlightColors lerp(ThemeExtension<StarlightColors>? other, double t) {
    if (other is! StarlightColors) return this;
    return StarlightColors(
      backdropStart: Color.lerp(backdropStart, other.backdropStart, t)!,
      backdropMid: Color.lerp(backdropMid, other.backdropMid, t)!,
      backdropEnd: Color.lerp(backdropEnd, other.backdropEnd, t)!,
      glowA: Color.lerp(glowA, other.glowA, t)!,
      glowB: Color.lerp(glowB, other.glowB, t)!,
      heroStart: Color.lerp(heroStart, other.heroStart, t)!,
      heroMid: Color.lerp(heroMid, other.heroMid, t)!,
      heroEnd: Color.lerp(heroEnd, other.heroEnd, t)!,
      heroInk: Color.lerp(heroInk, other.heroInk, t)!,
      heroMuted: Color.lerp(heroMuted, other.heroMuted, t)!,
      heroLabel: Color.lerp(heroLabel, other.heroLabel, t)!,
      nowStart: Color.lerp(nowStart, other.nowStart, t)!,
      nowMid: Color.lerp(nowMid, other.nowMid, t)!,
      nowEnd: Color.lerp(nowEnd, other.nowEnd, t)!,
      glass: Color.lerp(glass, other.glass, t)!,
      glassStrong: Color.lerp(glassStrong, other.glassStrong, t)!,
      glassBorder: Color.lerp(glassBorder, other.glassBorder, t)!,
      panelGlass: Color.lerp(panelGlass, other.panelGlass, t)!,
      playerBar: Color.lerp(playerBar, other.playerBar, t)!,
      scrim: Color.lerp(scrim, other.scrim, t)!,
      divider: Color.lerp(divider, other.divider, t)!,
    );
  }
}

class StarlightTheme {
  static StarlightColors colors(BuildContext context) {
    return Theme.of(context).extension<StarlightColors>() ??
        StarlightColors.fromPalette(StarlightPalette.defaultPalette);
  }

  static ThemeData build(StarlightPalette p) {
    final scheme =
        ColorScheme.fromSeed(
          seedColor: p.primary,
          brightness: Brightness.light,
        ).copyWith(
          primary: p.primary,
          onPrimary: Colors.white,
          primaryContainer: p.primaryContainer,
          onPrimaryContainer: p.onPrimaryContainer,
          secondary: p.primary,
          onSecondary: Colors.white,
          secondaryContainer: p.secondaryContainer,
          onSecondaryContainer: p.onSecondaryContainer,
          tertiary: p.tertiary,
          onTertiary: Colors.white,
          surface: p.surface,
          onSurface: p.ink,
          onSurfaceVariant: p.muted,
          outline: p.outline,
          outlineVariant: p.outlineVariant,
          inverseSurface: p.inverse,
          onInverseSurface: Colors.white,
          surfaceContainerLow: p.surfaceLow,
          surfaceContainer: p.surfaceContainer,
          surfaceContainerHigh: p.surfaceHigh,
          scrim: p.scrim,
          surfaceTint: Colors.transparent,
        );

    final base = ThemeData(
      useMaterial3: true,
      colorScheme: scheme,
      brightness: Brightness.light,
    );
    final textTheme = base.textTheme
        .apply(bodyColor: p.ink, displayColor: p.ink)
        .copyWith(
          displayLarge: base.textTheme.displayLarge?.copyWith(
            fontWeight: FontWeight.w800,
            letterSpacing: -1.6,
            height: 1.04,
            color: p.ink,
          ),
          displaySmall: base.textTheme.displaySmall?.copyWith(
            fontWeight: FontWeight.w800,
            letterSpacing: -1.1,
            height: 1.08,
            color: p.ink,
          ),
          headlineMedium: base.textTheme.headlineMedium?.copyWith(
            fontWeight: FontWeight.w800,
            letterSpacing: -0.7,
            height: 1.12,
            color: p.ink,
          ),
          headlineSmall: base.textTheme.headlineSmall?.copyWith(
            fontWeight: FontWeight.w700,
            letterSpacing: -0.4,
            color: p.ink,
          ),
          titleLarge: base.textTheme.titleLarge?.copyWith(
            fontWeight: FontWeight.w700,
            letterSpacing: -0.3,
            color: p.ink,
          ),
          titleMedium: base.textTheme.titleMedium?.copyWith(
            fontWeight: FontWeight.w700,
            letterSpacing: -0.1,
            color: p.ink,
          ),
          titleSmall: base.textTheme.titleSmall?.copyWith(
            fontWeight: FontWeight.w700,
            color: p.ink,
          ),
          bodyLarge: base.textTheme.bodyLarge?.copyWith(
            fontSize: 16,
            height: 1.42,
            color: p.ink,
          ),
          bodyMedium: base.textTheme.bodyMedium?.copyWith(
            fontSize: 14,
            height: 1.4,
            color: p.muted,
          ),
          bodySmall: base.textTheme.bodySmall?.copyWith(
            fontSize: 12.5,
            height: 1.35,
            color: p.muted,
          ),
          labelLarge: base.textTheme.labelLarge?.copyWith(
            fontWeight: FontWeight.w700,
            letterSpacing: 0,
            color: p.ink,
          ),
          labelMedium: base.textTheme.labelMedium?.copyWith(
            fontWeight: FontWeight.w600,
            letterSpacing: 0.1,
            color: p.muted,
          ),
        );

    const stadium = StadiumBorder();
    final labelStyle = textTheme.labelLarge?.copyWith(fontSize: 15);
    final buttonBase = ButtonStyle(
      minimumSize: const WidgetStatePropertyAll(Size(0, 48)),
      padding: const WidgetStatePropertyAll(
        EdgeInsets.symmetric(horizontal: 20, vertical: 12),
      ),
      shape: const WidgetStatePropertyAll(stadium),
      elevation: const WidgetStatePropertyAll(0),
      shadowColor: const WidgetStatePropertyAll(Colors.transparent),
      textStyle: WidgetStatePropertyAll(labelStyle),
      tapTargetSize: MaterialTapTargetSize.padded,
    );

    return base.copyWith(
      scaffoldBackgroundColor: Colors.transparent,
      canvasColor: Colors.transparent,
      dividerColor: p.divider,
      textTheme: textTheme,
      iconTheme: IconThemeData(color: p.ink, size: 24),
      splashColor: p.primary.withValues(alpha: 0.07),
      highlightColor: Colors.transparent,
      extensions: [StarlightColors.fromPalette(p)],
      appBarTheme: AppBarTheme(
        backgroundColor: Colors.transparent,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        scrolledUnderElevation: 0,
        foregroundColor: p.ink,
        systemOverlayStyle: const SystemUiOverlayStyle(
          statusBarColor: Colors.transparent,
          statusBarIconBrightness: Brightness.dark,
          statusBarBrightness: Brightness.light,
          systemNavigationBarColor: Colors.transparent,
          systemNavigationBarIconBrightness: Brightness.dark,
          systemNavigationBarDividerColor: Colors.transparent,
        ),
      ),
      textSelectionTheme: TextSelectionThemeData(
        cursorColor: p.primary,
        selectionColor: p.primary.withValues(alpha: 0.22),
        selectionHandleColor: p.primary,
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: p.glassStrong,
        hintStyle: TextStyle(
          color: p.muted.withValues(alpha: 0.8),
          fontSize: 15,
        ),
        contentPadding: const EdgeInsets.symmetric(
          horizontal: 18,
          vertical: 16,
        ),
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(22),
          borderSide: BorderSide(color: p.glassBorder),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(22),
          borderSide: BorderSide(color: p.glassBorder),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(22),
          borderSide: BorderSide(color: p.primary, width: 1.6),
        ),
        errorBorder: const OutlineInputBorder(
          borderRadius: BorderRadius.all(Radius.circular(22)),
        ),
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: buttonBase.copyWith(
          backgroundColor: WidgetStateProperty.resolveWith(
            (states) => states.contains(WidgetState.disabled)
                ? p.primary.withValues(alpha: 0.38)
                : p.primary,
          ),
          foregroundColor: const WidgetStatePropertyAll(Colors.white),
          overlayColor: WidgetStatePropertyAll(
            Colors.white.withValues(alpha: 0.14),
          ),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: buttonBase.copyWith(
          backgroundColor: WidgetStatePropertyAll(
            p.glass.withValues(alpha: 0.65),
          ),
          foregroundColor: WidgetStatePropertyAll(p.ink),
          side: WidgetStatePropertyAll(BorderSide(color: p.glassBorder)),
          overlayColor: WidgetStatePropertyAll(
            p.primary.withValues(alpha: 0.07),
          ),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: buttonBase.copyWith(
          backgroundColor: const WidgetStatePropertyAll(Colors.transparent),
          foregroundColor: WidgetStatePropertyAll(p.primary),
          padding: const WidgetStatePropertyAll(
            EdgeInsets.symmetric(horizontal: 14, vertical: 10),
          ),
          overlayColor: WidgetStatePropertyAll(
            p.primary.withValues(alpha: 0.08),
          ),
        ),
      ),
      iconButtonTheme: IconButtonThemeData(
        style: ButtonStyle(
          foregroundColor: WidgetStatePropertyAll(p.ink),
          overlayColor: WidgetStatePropertyAll(
            p.primary.withValues(alpha: 0.08),
          ),
          tapTargetSize: MaterialTapTargetSize.padded,
        ),
      ),
      sliderTheme: SliderThemeData(
        trackHeight: 4,
        activeTrackColor: p.primary,
        inactiveTrackColor: p.outlineVariant.withValues(alpha: 0.55),
        disabledActiveTrackColor: p.primary.withValues(alpha: 0.38),
        disabledInactiveTrackColor: p.outlineVariant.withValues(alpha: 0.35),
        thumbColor: p.primary,
        overlayColor: p.primary.withValues(alpha: 0.12),
        trackShape: const RoundedRectSliderTrackShape(),
        thumbShape: const RoundSliderThumbShape(
          enabledThumbRadius: 7,
          elevation: 0,
          pressedElevation: 0,
        ),
        overlayShape: const RoundSliderOverlayShape(overlayRadius: 16),
      ),
      progressIndicatorTheme: ProgressIndicatorThemeData(
        color: p.primary,
        linearTrackColor: p.outlineVariant.withValues(alpha: 0.42),
        circularTrackColor: Colors.transparent,
        linearMinHeight: 4,
      ),
      navigationBarTheme: NavigationBarThemeData(
        height: 68,
        backgroundColor: p.playerBar,
        elevation: 0,
        indicatorColor: p.primaryContainer,
        indicatorShape: const StadiumBorder(),
        surfaceTintColor: Colors.transparent,
        labelBehavior: NavigationDestinationLabelBehavior.alwaysShow,
        iconTheme: WidgetStateProperty.resolveWith((states) {
          return IconThemeData(
            color: states.contains(WidgetState.selected) ? p.primary : p.muted,
            size: 24,
          );
        }),
        labelTextStyle: WidgetStateProperty.resolveWith((states) {
          return TextStyle(
            fontSize: 11.5,
            fontWeight: states.contains(WidgetState.selected)
                ? FontWeight.w700
                : FontWeight.w600,
            color: states.contains(WidgetState.selected) ? p.ink : p.muted,
          );
        }),
      ),
      navigationRailTheme: NavigationRailThemeData(
        backgroundColor: Colors.transparent,
        elevation: 0,
        indicatorColor: p.primaryContainer,
        indicatorShape: const StadiumBorder(),
        selectedIconTheme: IconThemeData(color: p.primary, size: 24),
        unselectedIconTheme: IconThemeData(color: p.muted, size: 24),
        selectedLabelTextStyle: TextStyle(
          color: p.ink,
          fontWeight: FontWeight.w700,
          fontSize: 12.5,
        ),
        unselectedLabelTextStyle: TextStyle(
          color: p.muted,
          fontWeight: FontWeight.w600,
          fontSize: 12.5,
        ),
      ),
      chipTheme: ChipThemeData(
        backgroundColor: p.glassStrong,
        selectedColor: p.primaryContainer,
        disabledColor: p.surfaceContainer,
        side: BorderSide(color: p.glassBorder),
        shape: const StadiumBorder(),
        labelStyle: TextStyle(
          color: p.ink,
          fontWeight: FontWeight.w600,
          fontSize: 13,
        ),
        secondaryLabelStyle: TextStyle(
          color: p.onPrimaryContainer,
          fontWeight: FontWeight.w700,
          fontSize: 13,
        ),
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      ),
      snackBarTheme: SnackBarThemeData(
        behavior: SnackBarBehavior.floating,
        backgroundColor: p.inverse,
        elevation: 8,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
        contentTextStyle: const TextStyle(
          color: Colors.white,
          fontWeight: FontWeight.w600,
          fontSize: 14,
        ),
        actionTextColor: p.primaryContainer,
        insetPadding: const EdgeInsets.fromLTRB(16, 0, 16, 14),
      ),
      dividerTheme: DividerThemeData(color: p.divider, thickness: 1, space: 1),
      bottomSheetTheme: const BottomSheetThemeData(
        backgroundColor: Colors.transparent,
        elevation: 0,
        modalBackgroundColor: Colors.transparent,
        surfaceTintColor: Colors.transparent,
      ),
    );
  }
}
