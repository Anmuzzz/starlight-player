# Нативная сборка Starlight Player для iOS

## Почему IPA не приложен

Flutter на Windows не предоставляет цель `ios` (в `flutter build` доступны только Android, Web и Windows). Для компиляции и подписи iOS-приложения нужен компьютер с macOS, Xcode и инструментами командной строки Xcode. Linux-сервер Starlight Cloud для этой задачи не подходит: в нём нет и не может быть Xcode/подписи Apple. Поэтому в текущей среде готовы:

- полностью настроенный Xcode-проект в `ios/` (иконки, `Info.plist`, фоновое аудио, ориентации);
- общий Dart-код, уже проверенный на Android/Web;
- PWA, которую можно установить на iPhone через Safari без сборки.

## Что нужно на Mac

1. macOS 14+ и Xcode 16+ (с установленными дополнительными компонентами).
2. Flutter **3.50.4** (стабильный канал). Установите Flutter в PATH.
3. JDK не нужен, CocoaPods — только если ваш Flutter переключён на CocoaPods вместо Swift Package Manager (см. ниже).
4. Apple ID с командой разработчика в Xcode для установки на устройство. Для App Store/TestFlight — платный Apple Developer Program.

## Порядок сборки

```bash
cd Starlight-Mobile
flutter pub get
flutter doctor -v          # убедитесь, что Xcode и CocoaPods/SPM отмечены галочкой
open ios/Runner.xcworkspace
```

В Xcode:

1. Выберите схему **Runner** и цель **Runner**.
2. На вкладке **Signing & Capabilities** выберите свою **Team** и при необходимости замените Bundle Identifier (`studio.starlight.starlightPlayer`) на уникальный.
3. Проверьте, что в **Background Modes** включён **Audio** (он уже прописан в `ios/Runner/Info.plist` как `UIBackgroundModes: audio`).
4. Для симулятора: выберите симулятор iPhone/iPad и нажмите Run.
5. Для устройства/TestFlight: **Product → Archive → Distribute App** и следуйте мастеру подписи.

Альтернатива из терминала (после настройки Team в Xcode):

```bash
flutter build ipa --release
```

Готовый `.ipa` появится в `build/ios/ipa/`. При необходимости адрес API и ключ задаются так же, как для Android:

```bash
flutter build ipa --release \
  --dart-define=STARLIGHT_API_URL=https://<ваш-домен> \
  --dart-define=STARLIGHT_APP_KEY=<ключ>
```

## Swift Package Manager / CocoaPods

Новые проекты Flutter 3.50 по умолчанию используют Swift Package Manager, поэтому в `ios/` нет `Podfile`. Не создавайте его вручную без необходимости: Flutter сам подключит плагины при первой сборке на Mac. Если ваш Flutter переключён на CocoaPods (`flutter config --no-enable-swift-package-manager`), выполните:

```bash
cd ios
pod install
open Runner.xcworkspace
```

## Проверка без Mac

В репозитории есть `.github/workflows/ios-unsigned.yml`: на раннере `macos-latest` он собирает **неподписанное** приложение (`flutter build ios --release --no-codesign`) и загружает `Runner.app` как артефакт. Это проверка компиляции, а не готовый к установке IPA. Для установки на iPhone всё равно понадобятся ваша команда и подпись в Xcode. Workflow запускается вручную (`workflow_dispatch`) после размещения проекта в GitHub.

## До сборки IPA

Открывайте `https://<ваш-домен>/app/` в Safari на iPhone, нажмите «Поделиться» → «На экран „Домой“». Это та же адаптивная версия Starlight, подключённая к серверу; она учитывает размеры экрана и Safe Area, но работает как PWA, а не как нативное приложение.
