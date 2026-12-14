[English](README.md) | **Русский**

# Tandem

Tandem — двухпанельный файловый менеджер для macOS: две панели с вкладками, управление с клавиатуры, копирование
и перенос через очередь операций с окном прогресса, корзина, Quick Look, перетаскивание из Finder и в Finder,
права и теги, встроенная командная строка, FTP/FTPS/SFTP и SSH-консоль. Текущая версия — 0.12.0.

В версии 0.12.0 появилась схема **Swiss Blue**. В меню **Вид → Тема** выберите схему и режим освещения.
Ранее выбранная схема сохраняется. [Дизайн-система](design.md) · [Тёмный вариант](docs/mockups/tandem/swiss-blue/dark-wide.png)

![Макет главного окна Tandem в светлой теме Swiss Blue](docs/mockups/tandem/swiss-blue/light-wide.png)

## Скачать

Универсальная сборка для Mac с Apple Silicon и Intel на macOS 14 или новее доступна в
[релизах](https://github.com/tdav/tandem/releases/latest) как `Tandem-<версия>-macOS-universal.zip`. Это Native AOT —
приложение скомпилировано в машинный код заранее, .NET устанавливать не нужно.

1. Распакуйте архив и перенесите `Tandem.app` в «Программы».
2. Сборка подписана ad-hoc, без сертификата Apple Developer, поэтому при первом запуске macOS её не откроет.
   Снимите карантин одной командой и запускайте как обычно:

   ```sh
   xattr -dr com.apple.quarantine /Applications/Tandem.app
   ```

   Или: правый щелчок по `Tandem.app` → «Открыть» → «Открыть»; на macOS 15 и новее — «Системные настройки →
   Конфиденциальность и безопасность → Всё равно открыть».

### Windows x64

Для Windows 10/11 x64 доступна [предыдущая версия 0.11.1](https://github.com/tdav/tandem/releases/tag/v0.11.1) в архиве `Tandem-0.11.1-win-x64.zip`.
Это Native AOT, .NET устанавливать не нужно. Распакуйте в любую папку и запустите `Tandem.exe`
(три DLL рядом с ним должны остаться в той же папке). Exe не подписан, поэтому SmartScreen может один раз предупредить: «Подробнее» → «Выполнить в любом
случае».

На Windows сочетания используют Ctrl там, где на macOS ⌘, в духе классических двухпанельных менеджеров (Ctrl+R —
перечитать, Ctrl+U — поменять панели, Ctrl+D — избранное, Ctrl+F — подключение, Ctrl+F3…F7 — сортировка,
Ctrl+F1 / Ctrl+F2 — краткий / подробный вид, Delete / Shift+Delete). Корень `/` локального диска — список дисков. Настройки — в `%APPDATA%\Tandem`, журнал — в
`%LOCALAPPDATA%\Tandem\Logs`. На Windows нет: тегов Finder, Quick Look (встроенный быстрый просмотр Ctrl+Q работает),
владельца файла, списка «Открыть с помощью». Сохранённые пароли хранятся в диспетчере учётных данных Windows.

## Скриншоты

| Поиск файлов (Alt+F7) | Просмотр, режим hex (F3) | Настройки: клавиши (Cmd+,) |
| --- | --- | --- |
| ![Поиск файлов](docs/screenshots/find-files.jpg) | ![Встроенный просмотр в режиме hex](docs/screenshots/viewer-hex.jpg) | ![Переназначение клавиш](docs/screenshots/settings-keys.jpg) |

## Избранные папки

Дважды щёлкните по строке адреса любой панели. Выберите **«Добавить текущую папку»**, чтобы сохранить локальную папку, или выберите папку из списка, чтобы открыть её в этой панели. Список общий для обеих панелей и сохраняется между запусками. Сочетание по умолчанию — `Ctrl+D` на Windows и `⌘D` на macOS.

## Что нового в 0.4.0

- SSH-консоль можно открывать прямо во вкладке файловой панели, рядом с обычными вкладками папок. Режим
  выбирается в «Настройки → SSH-консоль»: во вкладке панели или в отдельном окне, а также в какой панели
  (левой или правой) появляются новые вкладки. Ширину панелей меняет перетаскивание разделителя.
- Там же задаются шрифт консоли, его размер, насыщенность и межстрочный интервал; моноширинные шрифты стоят в
  начале списка.
- Кнопка «Показать SSH-консоль» под панелями возвращает к открытой консоли.
- В панели с SFTP- или SSH-подключением в полосе дисков есть кнопка «>_ SSH»: она открывает консоль того же
  сервера.
- В окне «Сетевые подключения» каждое подключение занимает одну строку: имя и адрес рядом.

![SSH-консоль во вкладке правой панели: htop на удалённом сервере](docs/screenshots/ssh-console-tab.jpg)

Возможности этапа 3:

- групповое переименование с предварительным просмотром и отменой последней операции;
- сравнение папок и файлов, синхронизация папок с выбором направления, создание и проверка контрольных сумм,
  подсчёт размеров папок;
- FTP, FTPS и SFTP в панелях, сохранённые подключения, восстановление связи после обрыва, правка через F4
  с сохранением на сервер;
- отдельные подключения через «Сеть → Подключиться по SSH…» открываются в консоли — в отдельном окне или
  во вкладке панели (см. 0.4.0). SSH-консоль
  также доступна для сохранённых SFTP-подключений (Cmd+Alt+K). Правый щелчок копирует выделение, следующий
  вставляет его без Enter.

Возможности этапа 2:

- поиск файлов (Alt+F7, Cmd+F) по маскам, регулярным выражениям и содержимому в разных кодировках, с фильтрами по
  размеру, дате и глубине; результаты по ходу поиска и в панели как обычная папка (F3/F4/F5/F6/F8 оттуда);
- встроенный просмотр (F3): текст в разных кодировках, hex, изображения, файлы любого размера (несколько ГБ
  открываются сразу); панель просмотра (Ctrl+Q); встроенный редактор (F4) с сохранением кодировки или внешний
  редактор из настроек;
- архивы zip, 7z, tar, tar.gz, tar.bz2, tar.xz, rar: вход как в папку (Enter, Cmd+↓), копирование из них, архив в
  архиве, пароли; правка zip (копирование внутрь, удаление, переименование, новая папка, F4); упаковка в zip, tar и
  tar.gz (Alt+F5) и распаковка (Alt+F9);
- настройки (Cmd+,): переназначение клавиш, темы (светлая, тёмная, как в системе), цвета по типам файлов, столбцы
  отдельно для каждой панели, шрифт и высота строк, панель кнопок с пользовательскими командами;
- краткий вид панели (Вид → Краткий, Ctrl+Cmd+B; на Windows Ctrl+F1): только имена, колонками сверху вниз,
  с прокруткой вбок; ← и → переходят на колонку. Вид → Подробный (Ctrl+Cmd+D; на Windows Ctrl+F2) возвращает
  подробный вид. Каждая панель помнит свой вид между запусками.

Чтение RAR и 7z с зашифрованным списком файлов не проверено автоматическими тестами: таких тестовых архивов в
проекте нет, их можно проверить только на своих файлах. Остальные ограничения — в конце `docs/checklists/stage-2.md`.

## Требования для сборки из исходников

- Mac с Apple Silicon (arm64), macOS 14 или новее;
- .NET 11 SDK (`dotnet --version` → 11.x).

## Сборка, тесты, пакет

```sh
dotnet build Tandem.slnx          # сборка
dotnet test Tandem.slnx           # все тесты
build/make-app.sh                 # пакет dist/Tandem.app (Release, osx-arm64, самодостаточный, ReadyToRun)
build/make-aot-app.sh             # пакет dist/Tandem.app в Native AOT и архив dist/Tandem-<версия>-macOS-arm64.zip
build/verify-app.sh               # проверка пакета: структура, Info.plist, архитектура, подпись, пробный запуск
open dist/Tandem.app              # запуск
build/publish-macos.sh            # Native AOT dist/macos-universal/Tandem.app (arm64 + x64) и его zip
build\publish-windows.bat         # Windows: Native AOT publish\win-x64\Tandem.exe (аргумент arm64 / all)
```

Публикация Native AOT, что для неё нужно (MSVC на Windows, Xcode command line tools на macOS) и параметры:
[build/README.md](build/README.md) (на английском).

`build/create-dev-cert.sh` — необязательный разовый шаг: создаёт в связке ключей входа самоподписанный сертификат
«Tandem Local Dev», чтобы разрешения macOS на папки не сбрасывались после каждой пересборки. Без него пакет
подписывается ad-hoc и всё работает. Скрипт объясняет, что добавит, и спрашивает подтверждение.

Настройки: `~/Library/Application Support/Tandem/` — `state.json` (вкладки, избранное, окно, меню «Вид»; формат
этапа 1), `settings.json` (клавиши, тема, цвета, столбцы, шрифт, панель кнопок, внешний редактор),
`known-hosts.json` (подтверждённые ключи и сертификаты) и `connections.json` (подключения до перехода
на зашифрованное хранилище). Временные файлы:
`~/Library/Caches/Tandem/tmp`. Журнал ошибок: `~/Library/Logs/Tandem/tandem.log`.

### Зашифрованное хранилище подключений

Откройте «Сеть → Подключиться к серверу…» и выберите создание хранилища. Tandem поместит профили FTP, FTPS
и SFTP, профили SSH, сохранённые пароли, закрытые SSH-ключи и ключевые фразы в `credentials.tandemvault` в папке настроек.
После перехода Tandem читает и обновляет этот файл. Ранее сохранённые записи macOS Keychain и исходные файлы
ключей сохраняются. Для переноса нужен зашифрованный файл и мастер-пароль. Хранилище открывается по
мастер-паролю в каждом запуске Tandem, когда требуются подключения.
[Спецификация формата для совместимых приложений](docs/superpowers/specs/2026-11-21-credential-vault-design.md).

## Проверки на настоящем сервере

По умолчанию сетевые автотесты работают на loopback или с поддельными источниками. Проверки на FTP, FTPS
и SFTP включаются переменными окружения. [Инструкция для сетевых тестов](tests/Tandem.Net.Tests/README.md).

## Документы

- Спецификация: `docs/superpowers/specs/2026-11-19-dual-pane-file-manager-design.md`
- План этапа 1: `docs/superpowers/plans/2026-11-19-stage-1-core-navigation-macos.md`
- План этапа 2: `docs/superpowers/plans/2026-11-19-stage-2-search-view-archives-settings.md`
- [План этапа 3](docs/superpowers/plans/2026-11-21-stage-3-tools-network.md)
- Ручная приёмка этапа 1: `docs/checklists/stage-1.md`
- Ручная приёмка этапа 2: `docs/checklists/stage-2.md`
- [Ручная приёмка этапа 3](docs/checklists/stage-3.md)

## Структура

- `src/Tandem.Core` — источники файлов, движок операций, маски, сортировка, поиск, кодировки, настройки (без
  интерфейса и macOS API);
- `src/Tandem.Archives` — архивы как источники файлов (чтение, правка zip, упаковка) на библиотеке SharpCompress;
- `src/Tandem.Net` — FTP, FTPS и SFTP как источники файлов, подключения и SSH-консоль;
- `src/Tandem.Platform.Mac` — корзина, копирование средствами системы, тома, Quick Look, запуск программ;
- `src/Tandem.App` — интерфейс на Avalonia (просмотр, редактор на AvaloniaEdit, поиск, настройки);
- `tests/` — тесты для каждого проекта;
- `build/` — скрипты сборки пакета.

---

## English

Tandem is a dual-pane file manager for macOS (C#, .NET 11, Avalonia). Stage 1 covers the core panels, tabs,
favourites and history, the operation queue (copy, move, delete to Trash), drag and drop with Finder, Quick Look,
permissions and Finder tags, and a built-in command line. Stage 2 adds file
search with results shown in a panel; a built-in viewer (text in several encodings, hex, images, multi-gigabyte
files), a quick-view panel and a text editor; archives (zip, 7z, tar, tar.gz/bz2/xz, rar) browsed as folders,
zip editing, packing into zip/tar/tar.gz and unpacking; and settings: rebindable shortcuts, light/dark/system themes,
file-type colours, per-panel columns, font and row height, and a user button bar. The UI is available in English and
Russian. Reading RAR archives and 7z archives with encrypted headers is untested: the project has no such test
archives, so only your own files can check it.

Stage 3 (0.3.0) adds batch rename with preview and undo, folder and file comparison,
folder synchronization, checksums and directory sizes. FTP, FTPS and SFTP connections can appear in either pane,
reconnect after a dropped connection and upload edits made in the built-in editor. Use Network → Connect via SSH…
for console-only profiles. Saved SFTP profiles can also open an SSH console. Right-click copies a selection, then
right-click again to paste without pressing Enter. [Stage 3 acceptance checklist](docs/checklists/stage-3.md).

Version 0.4.0 can open an SSH console as a tab in a file panel, next to folder tabs. Settings → SSH console
chooses between a panel tab and a separate window, and which panel (left or right) gets new console tabs; drag
the divider to resize the panels. ![SSH console in a panel tab](docs/screenshots/ssh-console-tab.jpg)

**Download.** A Native AOT build for Apple Silicon and Intel Macs (macOS 14+) is attached to the
[latest release](https://github.com/tdav/tandem/releases/latest) as `Tandem-<version>-macOS-universal.zip`; no .NET
install is needed. The app is signed ad-hoc (no Apple Developer certificate), so after moving it to Applications
clear the quarantine flag once: `xattr -dr com.apple.quarantine /Applications/Tandem.app` (or right-click → Open).

Requirements for building from source: Apple Silicon Mac, macOS 14+, .NET 11 SDK.

```sh
dotnet test Tandem.slnx     # run all tests
build/make-app.sh           # build dist/Tandem.app (self-contained, osx-arm64, signed)
build/make-aot-app.sh       # Native AOT dist/Tandem.app plus dist/Tandem-<version>-macOS-arm64.zip
build/verify-app.sh         # verify the bundle
open dist/Tandem.app
```

`build/create-dev-cert.sh` optionally creates a self-signed code-signing certificate in your login keychain so
that macOS folder permissions survive rebuilds; without it the app is signed ad-hoc and works the same.

Settings live in `~/Library/Application Support/Tandem/`: `state.json` (tabs, favourites, window; stage 1 format) and
`settings.json` (stage 2 settings), `credentials.tandemvault` (the portable encrypted vault after setup),
`connections.json` (legacy profiles) and `known-hosts.json` (trusted keys and certificates).
Enable the vault from the Network connection manager. A compatible reader uses the encrypted file and master
password. [Vault format specification](docs/superpowers/specs/2026-11-21-credential-vault-design.md).

Projects: `src/Tandem.Core`,
`src/Tandem.Archives` (archives over SharpCompress), `src/Tandem.Net` (files over FTP/FTPS/SFTP and SSH consoles),
`src/Tandem.Platform.Mac`, `src/Tandem.App`.

Live protocol tests are opt-in. [Network test instructions](tests/Tandem.Net.Tests/README.md).

Design: `docs/superpowers/specs/2026-11-19-dual-pane-file-manager-design.md`;
plans: `docs/superpowers/plans/2026-11-19-stage-1-core-navigation-macos.md`,
`docs/superpowers/plans/2026-11-19-stage-2-search-view-archives-settings.md`;
acceptance checklists (Russian): `docs/checklists/stage-1.md`, `docs/checklists/stage-2.md`.

## Лицензия / License

[MIT](LICENSE)
