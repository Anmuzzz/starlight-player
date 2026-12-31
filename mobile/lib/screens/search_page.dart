import 'dart:async';

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/adaptive.dart';
import '../core/models.dart';
import '../core/player_controller.dart';
import '../theme/starlight_theme.dart';
import '../widgets/common.dart';
import '../widgets/soundcloud_artist_cards.dart';
import '../widgets/track_tile.dart';
import 'soundcloud_artist_page.dart';

class SearchPage extends StatefulWidget {
  const SearchPage({super.key});

  @override
  State<SearchPage> createState() => _SearchPageState();
}

class _SearchPageState extends State<SearchPage> {
  final TextEditingController _text = TextEditingController();
  final FocusNode _focus = FocusNode();
  bool _textInitialized = false;

  static const _ideas = [
    'Daft Punk',
    'Tame Impala',
    'The Weeknd',
    'Molchat Doma',
    'Billie Eilish',
    'twenty one pilots',
  ];

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    final controller = context.read<PlayerController>();
    if (!_textInitialized) {
      _text.value = TextEditingValue(
        text: controller.searchQuery,
        selection: TextSelection.collapsed(
          offset: controller.searchQuery.length,
        ),
      );
      _textInitialized = true;
    }
  }

  @override
  void dispose() {
    _text.dispose();
    _focus.dispose();
    super.dispose();
  }

  Future<void> _runSearch([String? explicit]) async {
    final query = (explicit ?? _text.text).trim();
    if (explicit != null) {
      _text.value = TextEditingValue(
        text: explicit,
        selection: TextSelection.collapsed(offset: explicit.length),
      );
    }
    if (query.isEmpty) {
      _focus.requestFocus();
      return;
    }
    FocusScope.of(context).unfocus();
    await context.read<PlayerController>().search(query);
  }

  void _clear() {
    _text.clear();
    context.read<PlayerController>().clearSearch();
    _focus.requestFocus();
  }

  void _changeSource(int index) {
    final controller = context.read<PlayerController>();
    final source = SearchSource.values[index];
    if (source == controller.searchSource) return;
    FocusScope.of(context).unfocus();
    unawaited(controller.setSearchSource(source));
  }

  void _openArtist(SoundCloudArtist artist) {
    Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) =>
            SoundCloudArtistPage(artistId: artist.id, initialArtist: artist),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final controller = context.watch<PlayerController>();
    final spec = AdaptiveSpec.of(context);
    final horizontal = spec.horizontalPadding;
    if (!_focus.hasFocus && controller.searchQuery != _text.text) {
      final next = controller.searchQuery;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted && !_focus.hasFocus && _text.text != next) {
          _text.value = TextEditingValue(
            text: next,
            selection: TextSelection.collapsed(offset: next.length),
          );
        }
      });
    }
    return Column(
      children: [
        Padding(
          padding: EdgeInsets.fromLTRB(horizontal, 14, horizontal, 0),
          child: PageWidth(
            maxWidth: spec.maxContentWidth,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Text(
                        'Поиск',
                        style: Theme.of(context).textTheme.displaySmall
                            ?.copyWith(fontSize: 30),
                      ),
                    ),
                    _CloudStatus(
                      online: controller.serverOnline,
                      checking: controller.serverChecking,
                    ),
                  ],
                ),
                const SizedBox(height: 12),
                GlassCard(
                  strong: true,
                  radius: 27,
                  padding: const EdgeInsets.fromLTRB(16, 4, 6, 4),
                  child: Row(
                    children: [
                      Icon(
                        Icons.search_rounded,
                        color: Theme.of(context).colorScheme.onSurfaceVariant,
                        size: 22,
                      ),
                      const SizedBox(width: 9),
                      Expanded(
                        child: TextField(
                          controller: _text,
                          focusNode: _focus,
                          textInputAction: TextInputAction.search,
                          onSubmitted: (_) => _runSearch(),
                          onChanged: (value) {
                            controller.searchQuery = value;
                            setState(() {});
                          },
                          style: Theme.of(context).textTheme.bodyLarge
                              ?.copyWith(
                                fontSize: 15,
                                fontWeight: FontWeight.w500,
                              ),
                          decoration: const InputDecoration(
                            hintText: 'Трек, исполнитель или настроение',
                            filled: false,
                            isDense: true,
                            contentPadding: EdgeInsets.symmetric(vertical: 14),
                            border: InputBorder.none,
                            enabledBorder: InputBorder.none,
                            focusedBorder: InputBorder.none,
                          ),
                        ),
                      ),
                      ValueListenableBuilder<TextEditingValue>(
                        valueListenable: _text,
                        builder: (context, value, _) {
                          if (value.text.isEmpty) {
                            return const SizedBox(width: 4);
                          }
                          return IconButton(
                            onPressed: _clear,
                            tooltip: 'Очистить',
                            visualDensity: VisualDensity.compact,
                            icon: Icon(
                              Icons.close_rounded,
                              size: 20,
                              color: Theme.of(context)
                                  .colorScheme
                                  .onSurfaceVariant,
                            ),
                          );
                        },
                      ),
                      FilledButton(
                        onPressed: controller.isSearching ? null : _runSearch,
                        style: FilledButton.styleFrom(
                          minimumSize: const Size(46, 46),
                          padding: EdgeInsets.zero,
                          shape: const CircleBorder(),
                        ),
                        child: controller.isSearching
                            ? const SizedBox(
                                width: 18,
                                height: 18,
                                child: CircularProgressIndicator(
                                  strokeWidth: 2.2,
                                  color: Colors.white,
                                ),
                              )
                            : const Icon(
                                Icons.search_rounded,
                                color: Colors.white,
                                size: 22,
                              ),
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: 10),
                SoftTabs(
                  labels: const ['YouTube', 'SoundCloud'],
                  selected: controller.searchSource.index,
                  onChanged: _changeSource,
                ),
                if (!spec.shortHeight) ...[
                  const SizedBox(height: 5),
                  Text(
                    'Профили исполнителей — всегда из SoundCloud',
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.bodySmall
                        ?.copyWith(fontSize: 11, height: 1.25),
                  ),
                ],
                const SizedBox(height: 4),
              ],
            ),
          ),
        ),
        Expanded(
          child: Padding(
            padding: EdgeInsets.fromLTRB(horizontal, 0, horizontal, 0),
            child: PageWidth(
              maxWidth: spec.maxContentWidth,
              child: _buildBody(context, controller),
            ),
          ),
        ),
      ],
    );
  }

  Widget _buildBody(BuildContext context, PlayerController controller) {
    if (controller.isSearching) {
      return Center(
        child: LoadingPill(
          label: controller.searchSource == SearchSource.soundcloud
              ? 'Ищем треки и исполнителей в SoundCloud…'
              : 'Ищем треки и исполнителей…',
        ),
      );
    }
    if (controller.searchError.isNotEmpty) {
      return Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.only(bottom: 30),
          child: EmptyState(
            icon: Icons.cloud_off_rounded,
            title: 'Поиск не удался',
            message: controller.searchError,
            actionLabel: 'Повторить',
            onAction: _runSearch,
          ),
        ),
      );
    }
    final results = controller.searchResults;
    final artists = controller.searchArtists;
    final trimmed = controller.searchQuery.trim();
    final hasSearched =
        trimmed.isNotEmpty && controller.lastSearchedQuery == trimmed;
    if (hasSearched) {
      final artistsAvailable = controller.artistsAvailable;
      if (results.isEmpty && artists.isEmpty && artistsAvailable) {
        return Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.only(bottom: 30),
            child: EmptyState(
              icon: Icons.search_off_rounded,
              title: 'Ничего не нашлось',
              message:
                  'По запросу «$trimmed» нет треков и исполнителей. Попробуй другое название или исполнителя.',
              actionLabel: 'Изменить запрос',
              onAction: () {
                _focus.requestFocus();
                _text.selection = TextSelection(
                  baseOffset: 0,
                  extentOffset: _text.text.length,
                );
              },
            ),
          ),
        );
      }
      final showArtists = artists.isNotEmpty || !artistsAvailable;
      final noTracksMessage = artists.isNotEmpty
          ? 'Треки по запросу «$trimmed» не нашлись, но профиль исполнителя уже доступен выше.'
          : 'Треки по запросу «$trimmed» не нашлись. Поиск исполнителей SoundCloud сейчас недоступен.';
      return ListView(
        physics: const BouncingScrollPhysics(
          parent: AlwaysScrollableScrollPhysics(),
        ),
        padding: const EdgeInsets.only(top: 2, bottom: 22),
        children: [
          if (showArtists)
            ArtistMatchSection(
              artists: artists,
              artistsAvailable: artistsAvailable,
              onOpen: _openArtist,
            ),
          if (results.isNotEmpty) ...[
            Padding(
              padding: const EdgeInsets.fromLTRB(4, 4, 4, 8),
              child: Row(
                children: [
                  Expanded(
                    child: Text(
                      'Найдено: ${results.length}',
                      style: Theme.of(context).textTheme.titleSmall
                          ?.copyWith(fontSize: 13.5),
                    ),
                  ),
                  Text(
                    '${controller.searchSource.label} · Starlight Cloud',
                    style: Theme.of(context).textTheme.bodySmall
                        ?.copyWith(fontSize: 11.5),
                  ),
                ],
              ),
            ),
            for (final track in results)
              TrackTile(
                track: track,
                onTap: () => controller.playTrack(track, queue: results),
              ),
          ] else
            Padding(
              padding: const EdgeInsets.only(top: 2),
              child: GlassCard(
                radius: 20,
                padding: const EdgeInsets.all(14),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Icon(
                      Icons.search_off_rounded,
                      size: 20,
                      color: Theme.of(context).colorScheme.onSurfaceVariant,
                    ),
                    const SizedBox(width: 10),
                    Expanded(
                      child: Text(
                        noTracksMessage,
                        style: Theme.of(context).textTheme.bodySmall
                            ?.copyWith(fontSize: 12, height: 1.35),
                      ),
                    ),
                  ],
                ),
              ),
            ),
        ],
      );
    }
    return SingleChildScrollView(
      physics: const BouncingScrollPhysics(
        parent: AlwaysScrollableScrollPhysics(),
      ),
      padding: const EdgeInsets.only(top: 4, bottom: 30),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const SizedBox(height: 18),
          if (trimmed.isEmpty)
            EmptyState(
              icon: Icons.travel_explore_rounded,
              title: 'Найди свой следующий трек',
              message: 'Введи название или исполнителя сверху. Треки найдём в выбранном источнике, а профили исполнителей — в SoundCloud.',
            )
          else
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 8),
              child: Column(
                children: [
                  Container(
                    width: 68,
                    height: 68,
                    decoration: BoxDecoration(
                      color: Theme.of(context).colorScheme.secondaryContainer,
                      borderRadius: BorderRadius.circular(24),
                    ),
                    child: Icon(
                      Icons.keyboard_return_rounded,
                      color: Theme.of(context).colorScheme.primary,
                      size: 31,
                    ),
                  ),
                  const SizedBox(height: 14),
                  Text(
                    'Готово к поиску',
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.titleLarge,
                  ),
                  const SizedBox(height: 6),
                  Text(
                    'Нажми Enter или кнопку с лупой — найдём «$trimmed»: треки в ${controller.searchSource.label}, исполнителей в SoundCloud.',
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.bodyMedium,
                  ),
                ],
              ),
            ),
          if (controller.recentSearches.isNotEmpty) ...[
            const SizedBox(height: 22),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 4),
              child: Text(
                'Недавние запросы',
                style: Theme.of(context).textTheme.titleSmall
                    ?.copyWith(fontSize: 13.5),
              ),
            ),
            const SizedBox(height: 10),
            Wrap(
              alignment: WrapAlignment.center,
              spacing: 8,
              runSpacing: 8,
              children: [
                for (final query in controller.recentSearches)
                  ActionChip(
                    onPressed: () => _runSearch(query),
                    avatar: Icon(
                      Icons.history_rounded,
                      size: 17,
                      color: Theme.of(context).colorScheme.primary,
                    ),
                    label: Text(
                      query,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
              ],
            ),
          ],
          const SizedBox(height: 24),
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 4),
            child: Text(
              'Попробовать',
              style: Theme.of(context).textTheme.titleSmall
                  ?.copyWith(fontSize: 13.5),
            ),
          ),
          const SizedBox(height: 10),
          Wrap(
            alignment: WrapAlignment.center,
            spacing: 8,
            runSpacing: 8,
            children: [
              for (final idea in _ideas)
                ActionChip(
                  onPressed: () => _runSearch(idea),
                  label: Text(
                    idea,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
            ],
          ),
        ],
      ),
    );
  }
}

class _CloudStatus extends StatelessWidget {
  const _CloudStatus({required this.online, required this.checking});
  final bool online;
  final bool checking;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = StarlightTheme.colors(context);
    return GlassCard(
      strong: true,
      shadow: false,
      radius: 18,
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 7),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (checking)
            const SizedBox(
              width: 8,
              height: 8,
              child: CircularProgressIndicator(strokeWidth: 1.6),
            )
          else
            Container(
              width: 8,
              height: 8,
              decoration: BoxDecoration(
                color: online ? const Color(0xff279e70) : colors.heroMuted,
                shape: BoxShape.circle,
              ),
            ),
          const SizedBox(width: 6),
          Text(
            online ? 'Cloud' : 'Офлайн',
            style: TextStyle(
              fontSize: 11.5,
              fontWeight: FontWeight.w700,
              color: scheme.onSurface,
            ),
          ),
        ],
      ),
    );
  }
}
