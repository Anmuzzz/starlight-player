String formatDuration(Duration? duration) {
  if (duration == null) return '0:00';
  final total = duration.inSeconds.clamp(0, 359999);
  final hours = total ~/ 3600;
  final minutes = (total % 3600) ~/ 60;
  final seconds = total % 60;
  if (hours > 0) {
    return '$hours:${minutes.toString().padLeft(2, '0')}:${seconds.toString().padLeft(2, '0')}';
  }
  return '$minutes:${seconds.toString().padLeft(2, '0')}';
}

String formatSeconds(int seconds) => formatDuration(Duration(seconds: seconds));

String formatListening(double seconds) {
  final total = seconds.round();
  if (total < 60) return '$total с';
  final minutes = total ~/ 60;
  final hours = minutes ~/ 60;
  if (hours > 0) return '$hours ч ${minutes % 60} мин';
  return '$minutes мин';
}

String dayKey(DateTime date) {
  final month = date.month.toString().padLeft(2, '0');
  final day = date.day.toString().padLeft(2, '0');
  return '${date.year}-$month-$day';
}

String pluralTracks(int count) {
  final mod10 = count % 10;
  final mod100 = count % 100;
  if (mod10 == 1 && mod100 != 11) return '$count трек';
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) {
    return '$count трека';
  }
  return '$count треков';
}

String _compactUnit(double value) {
  final text = value >= 10
      ? value.round().toString()
      : value.toStringAsFixed(1);
  return text.endsWith('.0')
      ? text.substring(0, text.length - 2)
      : text.replaceAll('.', ',');
}

String compactCount(int value) {
  if (value >= 1000000) return '${_compactUnit(value / 1000000)} млн';
  if (value >= 1000) return '${_compactUnit(value / 1000)} тыс.';
  return '$value';
}

String pluralFollowers(int count) {
  final mod10 = count % 10;
  final mod100 = count % 100;
  if (mod10 == 1 && mod100 != 11) return '$count подписчик';
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) {
    return '$count подписчика';
  }
  return '$count подписчиков';
}

String followersLabel(int count) => count >= 1000
    ? '${compactCount(count)} подписчиков'
    : pluralFollowers(count);
