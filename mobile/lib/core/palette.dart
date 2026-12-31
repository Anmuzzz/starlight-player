import 'dart:math' as math;
import 'dart:typed_data';
import 'dart:ui' as ui;

import 'package:flutter/material.dart';

class StarlightPalette {
  StarlightPalette({
    required this.primary,
    required this.onPrimary,
    required this.primaryContainer,
    required this.onPrimaryContainer,
    required this.secondaryContainer,
    required this.onSecondaryContainer,
    required this.tertiary,
    required this.surface,
    required this.surfaceLow,
    required this.surfaceContainer,
    required this.surfaceHigh,
    required this.outline,
    required this.outlineVariant,
    required this.ink,
    required this.muted,
    required this.inverse,
    required this.glass,
    required this.glassStrong,
    required this.glassBorder,
    required this.panelGlass,
    required this.playerBar,
    required this.scrim,
    required this.divider,
    required this.heroStart,
    required this.heroMid,
    required this.heroEnd,
    required this.heroInk,
    required this.heroMuted,
    required this.heroLabel,
    required this.nowStart,
    required this.nowMid,
    required this.nowEnd,
    required this.backdropStart,
    required this.backdropMid,
    required this.backdropEnd,
    required this.glowA,
    required this.glowB,
  });

  final Color primary;
  final Color onPrimary;
  final Color primaryContainer;
  final Color onPrimaryContainer;
  final Color secondaryContainer;
  final Color onSecondaryContainer;
  final Color tertiary;
  final Color surface;
  final Color surfaceLow;
  final Color surfaceContainer;
  final Color surfaceHigh;
  final Color outline;
  final Color outlineVariant;
  final Color ink;
  final Color muted;
  final Color inverse;
  final Color glass;
  final Color glassStrong;
  final Color glassBorder;
  final Color panelGlass;
  final Color playerBar;
  final Color scrim;
  final Color divider;
  final Color heroStart;
  final Color heroMid;
  final Color heroEnd;
  final Color heroInk;
  final Color heroMuted;
  final Color heroLabel;
  final Color nowStart;
  final Color nowMid;
  final Color nowEnd;
  final Color backdropStart;
  final Color backdropMid;
  final Color backdropEnd;
  final Color glowA;
  final Color glowB;

  List<Color> get swatches => [
    primary,
    primaryContainer,
    secondaryContainer,
    heroEnd,
    nowEnd,
  ];

  static final StarlightPalette defaultPalette = _create(
    264,
    306,
    0.55,
    0.52,
    false,
  );

  static StarlightPalette _create(
    double hueA,
    double hueB,
    double seedS,
    double seedL,
    bool fromCover,
  ) {
    final h = _normHue(hueA);
    final h2 = _normHue(hueB);
    final accentS = fromCover ? _clamp(seedS * 1.12, 0.50, 0.78) : 0.48;
    var accentL = fromCover ? _clamp(seedL * 0.82, 0.34, 0.46) : 0.42;
    var primary = _hsl(h, accentS, accentL);
    while (accentL > 0.24 && _contrast(primary, Colors.white) < 4.5) {
      accentL -= 0.02;
      primary = _hsl(h, accentS, accentL);
    }
    final primaryContainer = _hsl(h, fromCover ? 0.56 : 0.44, 0.925);
    final secondaryContainer = _hsl(h, 0.40, 0.925);
    return StarlightPalette(
      primary: primary,
      onPrimary: Colors.white,
      primaryContainer: primaryContainer,
      onPrimaryContainer: _hsl(h, 0.55, 0.20),
      secondaryContainer: secondaryContainer,
      onSecondaryContainer: _hsl(h, 0.32, 0.19),
      tertiary: _hsl(h2, 0.48, 0.42),
      surface: _hsl(h, 0.30, 0.992),
      surfaceLow: _hsl(h, 0.30, 0.972),
      surfaceContainer: _hsl(h, 0.28, 0.946),
      surfaceHigh: _hsl(h, 0.26, 0.918),
      outline: _hsl(h, 0.10, 0.52),
      outlineVariant: _hsl(h, 0.20, 0.82),
      ink: _hsl(h, 0.22, 0.12),
      muted: _hsl(h, 0.14, 0.36),
      inverse: _hsl(h, 0.22, 0.16),
      glass: _hsl(h, 0.36, 0.975, alpha: 0.80),
      glassStrong: _hsl(h, 0.32, 0.978, alpha: 0.94),
      glassBorder: _hsl(h, 0.30, 0.995, alpha: 0.78),
      panelGlass: _hsl(h, 0.48, 0.945, alpha: 0.88),
      playerBar: _hsl(h, 0.38, 0.972, alpha: 0.95),
      scrim: _hsl(h, 0.28, 0.10, alpha: 0.55),
      divider: _hsl(h, 0.24, 0.86, alpha: 0.75),
      heroStart: _hsl(h, 0.62, 0.855),
      heroMid: _hsl(_normHue(h + 24), 0.52, 0.905),
      heroEnd: _hsl(h2, 0.56, 0.865),
      heroInk: _hsl(h, 0.55, 0.18),
      heroMuted: _hsl(h, 0.38, 0.32),
      heroLabel: _hsl(h, 0.58, 0.36),
      nowStart: _hsl(h, 0.52, 0.91),
      nowMid: _hsl(_normHue(h + 20), 0.38, 0.958),
      nowEnd: _hsl(h2, 0.46, 0.92),
      backdropStart: _hsl(h, 0.55, 0.93),
      backdropMid: _hsl(_normHue(h + 18), 0.40, 0.975),
      backdropEnd: _hsl(h2, 0.48, 0.94),
      glowA: _hsl(h, 0.78, 0.72, alpha: 0.36),
      glowB: _hsl(h2, 0.75, 0.72, alpha: 0.30),
    );
  }
}

double _clamp(double value, double min, double max) => value < min
    ? min
    : value > max
    ? max
    : value;

double _normHue(double hue) {
  final value = hue % 360;
  return value < 0 ? value + 360 : value;
}

Color _hsl(
  double hue,
  double saturation,
  double lightness, {
  double alpha = 1,
}) {
  final h = _normHue(hue);
  final s = _clamp(saturation, 0, 1);
  final l = _clamp(lightness, 0, 1);
  final c = (1 - (2 * l - 1).abs()) * s;
  final hp = h / 60;
  final x = c * (1 - ((hp % 2) - 1).abs());
  final m = l - c / 2;
  double r = 0, g = 0, b = 0;
  if (hp < 1) {
    r = c;
    g = x;
  } else if (hp < 2) {
    r = x;
    g = c;
  } else if (hp < 3) {
    g = c;
    b = x;
  } else if (hp < 4) {
    g = x;
    b = c;
  } else if (hp < 5) {
    r = x;
    b = c;
  } else {
    r = c;
    b = x;
  }
  return Color.fromARGB(
    (_clamp(alpha, 0, 1) * 255).round(),
    ((r + m) * 255).round().clamp(0, 255),
    ((g + m) * 255).round().clamp(0, 255),
    ((b + m) * 255).round().clamp(0, 255),
  );
}

List<double> _rgbToHsl(double r, double g, double b) {
  final maxValue = math.max(r, math.max(g, b));
  final minValue = math.min(r, math.min(g, b));
  final l = (maxValue + minValue) / 2;
  if ((maxValue - minValue).abs() < 0.0001) return [0, 0, l];
  final d = maxValue - minValue;
  final s = l > 0.5 ? d / (2 - maxValue - minValue) : d / (maxValue + minValue);
  double h;
  if (maxValue == r) {
    h = (g - b) / d + (g < b ? 6 : 0);
  } else if (maxValue == g) {
    h = (b - r) / d + 2;
  } else {
    h = (r - g) / d + 4;
  }
  return [h * 60, s, l];
}

double _linearChannel(double channel) {
  return channel <= 0.03928
      ? channel / 12.92
      : math.pow((channel + 0.055) / 1.055, 2.4).toDouble();
}

double _luminance(Color color) {
  return 0.2126 * _linearChannel(color.r) +
      0.7152 * _linearChannel(color.g) +
      0.0722 * _linearChannel(color.b);
}

double _contrast(Color a, Color b) {
  final x = _luminance(a);
  final y = _luminance(b);
  return (math.max(x, y) + 0.05) / (math.min(x, y) + 0.05);
}

/// Extracts a warm, hue-balanced palette from the dominant chromatic colours of a cover.
Future<StarlightPalette> paletteFromCoverBytes(Uint8List bytes) async {
  ui.Codec? codec;
  ui.Image? image;
  try {
    codec = await ui.instantiateImageCodec(bytes, targetWidth: 64);
    final frame = await codec.getNextFrame();
    image = frame.image;
    final data = await image.toByteData(format: ui.ImageByteFormat.rawRgba);
    if (data == null) return StarlightPalette.defaultPalette;
    final width = image.width;
    final height = image.height;
    if (width < 2 || height < 2) return StarlightPalette.defaultPalette;
    final pixels = data.buffer.asUint8List(
      data.offsetInBytes,
      data.lengthInBytes,
    );
    const binCount = 24;
    final weights = List<double>.filled(binCount, 0);
    final sumR = List<double>.filled(binCount, 0);
    final sumG = List<double>.filled(binCount, 0);
    final sumB = List<double>.filled(binCount, 0);
    for (var y = 0; y < height; y++) {
      for (var x = 0; x < width; x++) {
        final index = (y * width + x) * 4;
        final alpha = pixels[index + 3] / 255.0;
        if (alpha < 0.5) continue;
        final r = pixels[index] / 255.0;
        final g = pixels[index + 1] / 255.0;
        final b = pixels[index + 2] / 255.0;
        final hsl = _rgbToHsl(r, g, b);
        final h = hsl[0], s = hsl[1], l = hsl[2];
        if (l < 0.07 || l > 0.94 || s < 0.17) continue;
        final center = 1.0 - (l - 0.55).abs() / 0.55;
        final weight = s * (0.35 + 0.65 * math.max(0.0, center));
        final bin = ((h / 360.0) * binCount).floor() % binCount;
        weights[bin] += weight;
        sumR[bin] += r * weight;
        sumG[bin] += g * weight;
        sumB[bin] += b * weight;
      }
    }
    var top = -1;
    for (var i = 0; i < binCount; i++) {
      if (top < 0 || weights[i] > weights[top]) top = i;
    }
    if (top < 0 || weights[top] < 0.8) return StarlightPalette.defaultPalette;
    var second = -1;
    var secondWeight = 0.0;
    for (var i = 0; i < binCount; i++) {
      if (weights[i] <= secondWeight) continue;
      var distance = (i - top).abs();
      distance = math.min(distance, binCount - distance);
      if (distance >= 3) {
        second = i;
        secondWeight = weights[i];
      }
    }
    final firstRgb = [
      sumR[top] / weights[top],
      sumG[top] / weights[top],
      sumB[top] / weights[top],
    ];
    final firstHsl = _rgbToHsl(firstRgb[0], firstRgb[1], firstRgb[2]);
    final h = firstHsl[0], s = firstHsl[1], l = firstHsl[2];
    var hueB = h + 38;
    if (second >= 0 && secondWeight >= weights[top] * 0.28) {
      final secondRgb = [
        sumR[second] / weights[second],
        sumG[second] / weights[second],
        sumB[second] / weights[second],
      ];
      final secondHsl = _rgbToHsl(secondRgb[0], secondRgb[1], secondRgb[2]);
      hueB = secondHsl[0];
      if ((_normHue(hueB - h)).abs() < 24) hueB = h + 38;
    }
    return StarlightPalette._create(h, hueB, s, l, true);
  } catch (_) {
    return StarlightPalette.defaultPalette;
  } finally {
    image?.dispose();
    codec?.dispose();
  }
}
