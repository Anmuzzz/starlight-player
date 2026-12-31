import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import '../widgets/common.dart';
import '../widgets/mini_player.dart';
import 'home_page.dart';
import 'library_page.dart';
import 'now_playing_page.dart';
import 'profile_page.dart';
import 'search_page.dart';

class StarlightShell extends StatefulWidget {
  const StarlightShell({super.key});

  @override
  State<StarlightShell> createState() => _StarlightShellState();
}

class _StarlightShellState extends State<StarlightShell> {
  int _index = 0;
  late final PlayerController _controller;

  static const _destinations = [
    NavigationDestination(
      icon: Icon(Icons.home_outlined),
      selectedIcon: Icon(Icons.home_rounded),
      label: 'Главная',
    ),
    NavigationDestination(
      icon: Icon(Icons.search_rounded),
      selectedIcon: Icon(Icons.saved_search_rounded),
      label: 'Поиск',
    ),
    NavigationDestination(
      icon: Icon(Icons.library_music_outlined),
      selectedIcon: Icon(Icons.library_music_rounded),
      label: 'Медиатека',
    ),
    NavigationDestination(
      icon: Icon(Icons.person_outline_rounded),
      selectedIcon: Icon(Icons.person_rounded),
      label: 'Профиль',
    ),
  ];

  @override
  void initState() {
    super.initState();
    _controller = context.read<PlayerController>();
    _controller.notice.addListener(_onNotice);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted && _controller.notice.value != null) _onNotice();
    });
  }

  @override
  void dispose() {
    _controller.notice.removeListener(_onNotice);
    super.dispose();
  }

  void _onNotice() {
    final message = _controller.notice.value;
    if (message == null) return;
    _controller.notice.value = null;
    if (!mounted) return;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      final messenger = ScaffoldMessenger.maybeOf(context);
      if (messenger == null) return;
      messenger.hideCurrentSnackBar();
      messenger.showSnackBar(
        SnackBar(
          duration: const Duration(milliseconds: 2600),
          content: Row(
            children: [
              const Icon(
                Icons.auto_awesome_rounded,
                size: 18,
                color: Colors.white,
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Text(
                  message,
                  style: const TextStyle(
                    color: Colors.white,
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ),
            ],
          ),
        ),
      );
    });
  }

  void _select(int index) {
    if (index == _index) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() => _index = index);
  }

  void _openPlayer() {
    openNowPlaying(context);
  }

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final spec = AdaptiveSpec.of(context);
    final pages = [
      HomePage(onNavigate: _select),
      const SearchPage(),
      LibraryPage(onNavigate: _select),
      const ProfilePage(),
    ];
    final reduced = MediaQuery.disableAnimationsOf(context);
    final body = IndexedStack(
      index: _index,
      children: [
        for (var i = 0; i < pages.length; i++)
          TweenAnimationBuilder<double>(
            tween: Tween(end: i == _index ? 1.0 : 0.0),
            duration: reduced || i != _index
                ? Duration.zero
                : const Duration(milliseconds: 275),
            curve: Curves.easeOutCubic,
            builder: (_, value, child) => Transform.translate(
              offset: Offset(0, 9 * (1 - value)),
              child: Opacity(opacity: 0.45 + value * 0.55, child: child),
            ),
            child: TickerMode(enabled: i == _index, child: pages[i]),
          ),
      ],
    );
    final hasTrack = controller.currentTrack != null;
    final colors = StarlightTheme.colors(context);

    if (spec.useRail) {
      return Scaffold(
        backgroundColor: Colors.transparent,
        body: SafeArea(
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              _SideRail(spec: spec, index: _index, onSelected: _select),
              Expanded(
                child: Column(
                  children: [
                    Expanded(child: body),
                    if (hasTrack)
                      MiniPlayer(
                        onOpen: _openPlayer,
                        margin: EdgeInsets.fromLTRB(
                          spec.horizontalPadding - 6,
                          0,
                          spec.horizontalPadding - 6,
                          10,
                        ),
                      ),
                  ],
                ),
              ),
            ],
          ),
        ),
      );
    }

    return Scaffold(
      backgroundColor: Colors.transparent,
      body: SafeArea(bottom: false, child: body),
      bottomNavigationBar: Container(
        decoration: BoxDecoration(
          color: colors.playerBar,
          border: Border(top: BorderSide(color: colors.glassBorder)),
        ),
        child: SafeArea(
          top: false,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              if (hasTrack)
                MiniPlayer(
                  onOpen: _openPlayer,
                  margin: const EdgeInsets.fromLTRB(12, 8, 12, 0),
                ),
              NavigationBar(
                selectedIndex: _index,
                onDestinationSelected: _select,
                destinations: _destinations,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _SideRail extends StatelessWidget {
  const _SideRail({
    required this.spec,
    required this.index,
    required this.onSelected,
  });
  final AdaptiveSpec spec;
  final int index;
  final ValueChanged<int> onSelected;

  @override
  Widget build(BuildContext context) {
    final colors = StarlightTheme.colors(context);
    final scheme = Theme.of(context).colorScheme;
    final width = spec.extendedRail ? 226.0 : 86.0;
    return Container(
      width: width,
      decoration: BoxDecoration(
        color: colors.panelGlass,
        border: Border(right: BorderSide(color: colors.glassBorder)),
      ),
      child: Column(
        children: [
          Padding(
            padding: EdgeInsets.fromLTRB(
              spec.extendedRail ? 18 : 0,
              16,
              spec.extendedRail ? 12 : 0,
              10,
            ),
            child: Row(
              mainAxisAlignment: spec.extendedRail
                  ? MainAxisAlignment.start
                  : MainAxisAlignment.center,
              children: [
                const StarlightMark(size: 40, radius: 13),
                if (spec.extendedRail) ...[
                  const SizedBox(width: 11),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Starlight',
                          style: Theme.of(context).textTheme.titleLarge
                              ?.copyWith(fontSize: 20, height: 1.05),
                        ),
                        Text(
                          'PLAYER',
                          style: TextStyle(
                            fontSize: 9.5,
                            fontWeight: FontWeight.w800,
                            letterSpacing: 1.5,
                            color: scheme.primary,
                          ),
                        ),
                      ],
                    ),
                  ),
                ],
              ],
            ),
          ),
          Expanded(
            child: NavigationRail(
              selectedIndex: index,
              onDestinationSelected: onSelected,
              extended: spec.extendedRail,
              minWidth: 78,
              minExtendedWidth: 212,
              labelType: spec.extendedRail
                  ? NavigationRailLabelType.none
                  : NavigationRailLabelType.all,
              backgroundColor: Colors.transparent,
              groupAlignment: 0,
              destinations: const [
                NavigationRailDestination(
                  icon: Icon(Icons.home_outlined),
                  selectedIcon: Icon(Icons.home_rounded),
                  label: Text('Главная'),
                ),
                NavigationRailDestination(
                  icon: Icon(Icons.search_rounded),
                  selectedIcon: Icon(Icons.saved_search_rounded),
                  label: Text('Поиск'),
                ),
                NavigationRailDestination(
                  icon: Icon(Icons.library_music_outlined),
                  selectedIcon: Icon(Icons.library_music_rounded),
                  label: Text('Медиатека'),
                ),
                NavigationRailDestination(
                  icon: Icon(Icons.person_outline_rounded),
                  selectedIcon: Icon(Icons.person_rounded),
                  label: Text('Профиль'),
                ),
              ],
            ),
          ),
          if (!spec.shortHeight)
            Padding(
              padding: const EdgeInsets.only(bottom: 10),
              child: Icon(
                Icons.auto_awesome_rounded,
                size: 16,
                color: scheme.primary.withValues(alpha: 0.45),
              ),
            ),
        ],
      ),
    );
  }
}
