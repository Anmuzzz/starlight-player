import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:provider/provider.dart';

import 'core/player_controller.dart';
import 'screens/shell.dart';
import 'theme/starlight_theme.dart';
import 'widgets/common.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await SystemChrome.setEnabledSystemUIMode(SystemUiMode.edgeToEdge);
  final controller = PlayerController();
  await controller.init();
  runApp(
    ChangeNotifierProvider<PlayerController>.value(
      value: controller,
      child: const StarlightApp(),
    ),
  );
}

class StarlightApp extends StatelessWidget {
  const StarlightApp({super.key});

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final palette = controller.palette;
    return MaterialApp(
      title: 'Starlight Player',
      debugShowCheckedModeBanner: false,
      theme: StarlightTheme.build(palette),
      themeAnimationDuration: kThemeTransition,
      themeAnimationCurve: kThemeCurve,
      locale: const Locale('ru'),
      supportedLocales: const [Locale('ru'), Locale('en')],
      localizationsDelegates: GlobalMaterialLocalizations.delegates,
      home: const StarlightShell(),
      builder: (context, child) {
        return AnnotatedRegion<SystemUiOverlayStyle>(
          value: const SystemUiOverlayStyle(
            statusBarColor: Colors.transparent,
            statusBarIconBrightness: Brightness.dark,
            statusBarBrightness: Brightness.light,
            systemNavigationBarColor: Colors.transparent,
            systemNavigationBarIconBrightness: Brightness.dark,
            systemNavigationBarDividerColor: Colors.transparent,
            systemNavigationBarContrastEnforced: false,
            systemStatusBarContrastEnforced: false,
          ),
          child: StarlightBackdrop(
            palette: palette,
            child: child ?? const SizedBox.shrink(),
          ),
        );
      },
    );
  }
}
