import 'dart:ui' show DisplayFeatureType;

import 'package:flutter/material.dart';

/// Window classification used by the shell and the player.
/// It deliberately does not hard-code device models: phones, foldables in both
/// postures, flips, tablets and split-view windows all resolve to a size class.
class AdaptiveSpec {
  const AdaptiveSpec({
    required this.size,
    required this.useRail,
    required this.extendedRail,
    required this.twoPanePlayer,
    required this.hingeAxis,
    required this.hingeBounds,
    required this.shortHeight,
    required this.horizontalPadding,
  });

  final Size size;
  final bool useRail;
  final bool extendedRail;
  final bool twoPanePlayer;
  final Axis? hingeAxis;
  final Rect? hingeBounds;
  final bool shortHeight;
  final double horizontalPadding;

  bool get hasHinge => hingeAxis != null;
  bool get verticalHinge => hingeAxis == Axis.vertical;
  bool get landscape => size.width > size.height;
  bool get compact => !useRail;
  double get maxContentWidth => 1180;

  factory AdaptiveSpec.of(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final features = MediaQuery.displayFeaturesOf(context);
    Axis? hingeAxis;
    Rect? hingeBounds;
    for (final feature in features) {
      if (feature.type != DisplayFeatureType.hinge &&
          feature.type != DisplayFeatureType.fold) {
        continue;
      }
      final bounds = feature.bounds;
      hingeBounds = bounds;
      hingeAxis = bounds.width < bounds.height
          ? Axis.vertical
          : Axis.horizontal;
      break;
    }
    final landscape = size.width > size.height;
    final verticalHinge = hingeAxis == Axis.vertical;
    final useRail =
        size.width >= 680 || verticalHinge || (size.width >= 600 && landscape);
    final extendedRail = size.width >= 1160 && !verticalHinge;
    final twoPanePlayer =
        size.width >= 760 || (verticalHinge && size.width >= 600);
    final shortHeight = size.height < 540;
    final horizontalPadding = size.width >= 1000
        ? 32.0
        : useRail
        ? 24.0
        : 18.0;
    return AdaptiveSpec(
      size: size,
      useRail: useRail,
      extendedRail: extendedRail,
      twoPanePlayer: twoPanePlayer,
      hingeAxis: hingeAxis,
      hingeBounds: hingeBounds,
      shortHeight: shortHeight,
      horizontalPadding: horizontalPadding,
    );
  }
}
