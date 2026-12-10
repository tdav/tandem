# Очередь модальных окон и восемь доработок — план реализации

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** К одному окну открыт один модальный диалог; плюс восемь мелких доработок (цифровой блок, размер папки по
Пробелу, вставка имени и пути в командную строку, файлы через буфер, меню «Сеть», закрытие вкладки SFTP, значок
SSH-консоли).

**Architecture:** Статический `ModalGate` держит очередь диалогов на каждое окно-владельца; все места показа
модальных окон идут через него. Остальные пункты — новые команды в существующем реестре `CommandRegistry` и точечные
правки моделей панели, вкладок и сети. Платформенное (буфер macOS, панель задач Windows) — в `Tandem.Platform.*`.

**Tech Stack:** .NET 11, C#, Avalonia 12.1.6, CommunityToolkit.Mvvm, Native AOT, xunit.v3 + Avalonia.Headless.XUnit.

**Spec:** `docs/superpowers/specs/2026-12-10-modal-queue-and-conveniences-design.md` — исполнитель читает его вместе
с задачей.

## Global Constraints

- Avalonia 12.1.6, Native AOT: без рефлексии; P/Invoke только через `LibraryImport`.
- `TreatWarningsAsErrors` включён: сборка без предупреждений.
- Приватные поля — с `_`, как в проекте. Новые комментарии в коде и commit-сообщения — на русском; идентификаторы —
  на английском.
- Сочетания в `KeyMap` пишутся как `Cmd+…`; на Windows `Cmd` становится `Ctrl` автоматически.
- Каждая новая команда получает строки `Menu_<id с '_' вместо '.'>` в `Strings.resx` (английский) и
  `Strings.ru.resx` (русский).
- Тест пишется до кода и должен упасть до правки (шаг «запустить и увидеть падение» обязателен).
- `git add` — только по точным путям файлов. Никаких `git add -A`, `git add .`, `git add <папка>`.
- Процессы: запоминать PID своего и завершать только его. `taskkill /IM dotnet.exe` запрещён.
- При MSB3026/MSB3027 (вывод сборки занят) — собирать с `-o <свой каталог>`, чужие процессы не трогать.
- Версию приложения и README план не меняет.

## Окружение для исполнителей

- Windows 11, PowerShell и Git Bash. Корень: `C:\Works_Tools\tandem`. Ветка: `main` (или worktree от неё).
- Сборка: `dotnet build Tandem.slnx -nologo -v q`. Тесты: `dotnet test Tandem.slnx --no-build -nologo`.
- Один тестовый класс: `dotnet test tests/Tandem.App.Tests --no-build --filter "FullyQualifiedName~<ИмяКласса>"`.
- БД, Docker и сеть не нужны. Тесты, помеченные как macOS-only, на Windows пропускаются — это норма.
- Навигация по C#: MCP `cwm-roslyn-navigator` (`find_symbol`, `find_references`, `find_callers`).

## Волны и модели

| Волна | Задачи | Как | Модель |
|---|---|---|---|
| 0 | Task 0 | координатор сам | — |
| 1 | Task 1, 2, 3, 4, 5 | параллельно, пять агентов; файлы не пересекаются | sonnet (Task 5 — opus: COM без рефлексии) |
| 2 | Task 6 → 7 → 8 | по очереди: общие `CommandIds.cs`, `KeyMap.cs`, `Strings*.resx`, `MainMenu.cs` | sonnet |
| 3 | Task 9 | координатор + ревьюер | opus |

Скиллы: `superpowers:subagent-driven-development`, `plan-driven-agents`, `superpowers:systematic-debugging` (при
красном тесте), `dotnet-claude-kit:code-review` (ревью задач), `design:design-critique`,
`design:accessibility-review`, `ui-ux-pro-max` и агент `voltagent-qa-sec:ui-ux-tester` (Task 9).

Ревьюеру каждой задачи называть риск из раздела Review Focus и разрешать читать смежные файлы. Предупреждать: конец
хунка в диффе не равен концу файла.

## Review Focus

1. **Диалог, открытый из потока другого диалога того же владельца, ждёт сам себя.** Если код, которого ждёт
   открытый диалог главного окна, показывает ещё один диалог с владельцем «главное окно», оба зависнут. Ожидается:
   вложенный диалог получает владельцем открытый диалог. → тест и аудит в Task 1.
2. **Главное окно закрывается, пока вопросы стоят в очереди.** Ожидается: ожидающие отвечают значением по
   умолчанию, приложение закрывается, ничего не висит. → тест в Task 1.
3. **Ctrl+V, когда в буфере не файлы (текст, картинка) или файлы уже удалены.** Ожидается: ничего не происходит
   или заметка в строке состояния; исключения нет. → тест в Task 8.
4. **Вставка папки в саму себя или в свою подпапку.** Ожидается: отказ, как у обычного копирования. → тест в
   Task 8.
5. **Закрытие вкладки SFTP, когда сервер уже оборвал связь и разрыв бросает исключение.** Ожидается: вкладка всё
   равно закрывается, ошибка уходит в журнал. → тест в Task 4.

---

### Task 0: Зелёная база

**Files:** нет.

**Базовая линия, снятая 2026-12-10 на `main` (`6ff054c`), Windows:** сборка — 0 ошибок, 0 предупреждений.

| Проект | Пройдено | Упало | Пропущено |
|---|---|---|---|
| Tandem.App.Tests | 1376 | 0 | 115 |
| Tandem.Core.Tests | 895 | 0 | 19 |
| Tandem.Archives.Tests | 245 | 0 | 27 |
| Tandem.Net.Tests | 281 | 0 | 88 |
| Tandem.Platform.Windows.Tests | 49 | 0 | 0 |
| Tandem.Platform.Mac.Tests | 5 | 117 | 3 |

`Tandem.Platform.Mac.Tests` на Windows падает целиком по одной причине — нет `/usr/lib/libSystem.B.dylib`. Это
известная красная база: проект на Windows из проверок исключается, остальные пять должны оставаться без падений.
Следствие: macOS-часть Task 8 (`MacPasteboard.ChangeCount`, метка «вырезано») на этой машине не проверяется —
код пишется, но приёмка на Mac остаётся за пользователем.

- [ ] **Step 1:** `git status` — чисто; `dotnet build Tandem.slnx -nologo -v q` — 0 ошибок, 0 предупреждений.
- [ ] **Step 2:** `dotnet test Tandem.slnx --no-build -nologo` — записать число пройденных, упавших и пропущенных
  по каждому проекту в файл прогресса. Если есть упавшие — остановиться и доложить: чинится отдельным коммитом до
  волны 1, либо список падений фиксируется как базовая линия по решению пользователя.

---

### Task 1: `ModalGate` — очередь модальных окон

**Files:**
- Create: `src/Tandem.App/Services/ModalGate.cs`
- Modify: `src/Tandem.App/Services/DialogService.cs` (`ShowAsync<T>`, `ShowMessageAsync`)
- Modify: `src/Tandem.App/Services/NetDialogs.cs` (`ShowAsync`)
- Modify: `src/Tandem.App/Services/ToolWindows.cs` (`ShowDialogAsync`, строка с `window.ShowDialog(shownOwner)`)
- Modify: `src/Tandem.App/Services/WindowService.cs` (`ShowSettingsAsync`)
- Modify: `src/Tandem.App/Views/MessageDialog.cs` (`ShowAsync`), `src/Tandem.App/Views/AboutDialog.cs` (статический показ)
- Modify: `src/Tandem.App/Views/MainWindow.axaml.cs` (`OnAboutRequested`, `OnOperationsPropertyChanged`)
- Test: `tests/Tandem.App.Tests/Views/ModalGateTests.cs` (новый), `tests/Tandem.App.Tests/Views/FileCommandsWindowTests.cs`

**Interfaces:**
- Produces:

```csharp
namespace Tandem.App.Services;

/// UI-поток. Очередь — на каждое окно-владельца, порядок по времени прихода.
public static class ModalGate
{
    /// Показывает dialog модально к owner, когда у owner нет другого диалога, открытого через шлюз.
    /// default без показа: ct отменён до своей очереди; owner закрыт или невидим к своей очереди.
    public static Task<T?> ShowDialogAsync<T>(Window dialog, Window owner, CancellationToken ct = default);
    public static Task ShowDialogAsync(Window dialog, Window owner, CancellationToken ct = default);

    /// Есть ли у owner диалог, открытый или ожидающий в очереди.
    public static bool IsBusy(Window owner);

    /// Завершается, когда IsBusy(owner) становится false (сразу, если уже false).
    public static Task WhenFreeAsync(Window owner);
}
```

- [ ] **Step 1: Тесты `ModalGateTests`** (`[AvaloniaFact]`, владелец — показанное `new Window()`):

```csharp
SecondDialog_WaitsUntilFirstCloses        // второй IsVisible == false, пока первый открыт; после first.Close() — true
Dialogs_ShowInArrivalOrder                // три диалога: видимы по одному, в порядке вызова
DialogOwnedByOpenDialog_DoesNotWait       // owner = первый диалог → показывается сразу
WaitingDialog_CancelledToken_NeverShown   // результат default, IsVisible ни разу не стал true
WaitingDialog_OwnerClosed_ReturnsDefault  // owner.Close() пока второй ждёт → задача завершается default
IsBusy_TrueWhileOpenOrWaiting_FalseAfter
WhenFreeAsync_CompletesAfterLastDialogCloses
ResultOfDialog_IsReturned                 // dialog.Close("x") → "x"
```

- [ ] **Step 2:** запустить `--filter "FullyQualifiedName~ModalGateTests"` — FAIL (типа нет).
- [ ] **Step 3: Реализовать `ModalGate`.** Состояние — `Dictionary<Window, …>` с очередью; запись удаляется, когда
  очередь пуста. Отмена ожидающего — через регистрацию `ct`; закрытие владельца — через `owner.Closed`.
- [ ] **Step 4:** тесты `ModalGateTests` — PASS.
- [ ] **Step 5: Перевести шесть мест показа на шлюз.** Везде, где сейчас `dialog.ShowDialog(owner)` /
  `ShowDialog<T>(owner)`, — `ModalGate.ShowDialogAsync`. Существующую регистрацию `ct → dialog.Close()` оставить:
  она закрывает уже показанный диалог. Ветки «владельца нет → `Show()`» в `MessageDialog` и `AboutDialog` не
  трогать.
- [ ] **Step 6: Окно «Операции».** В `MainWindow.OnOperationsPropertyChanged` заменить проверку по `OwnedWindows`
  на `ModalGate.IsBusy(this)` и повтор через `ModalGate.WhenFreeAsync(this)`.
- [ ] **Step 7: Тест в `FileCommandsWindowTests`:** `ProgressWindow_AppearsAfterQueuedQuestionsAnswered` — два
  вопроса о конфликте подряд: `main.Progress` равен null, пока открыт любой из них, и не null после ответа на
  второй при идущей операции. Запустить до Step 6 → FAIL, после → PASS.
- [ ] **Step 8: Аудит на самоожидание (Review Focus 1).** Через `find_callers` пройти все вызовы
  `IDialogService`, `INetDialogs`, `IToolWindows.ShowDialogAsync`, `MessageDialog.ShowAsync`. Для каждого ответить:
  может ли он выполниться, пока его ждёт открытый диалог главного окна? Если да — передать владельцем этот
  диалог (параметр `owner` у методов уже есть; где его нет — добавить). Список проверенных мест и решений — в
  сообщение коммита. Тест: `NestedQuestion_FromOpenDialog_IsShownOverIt` на одном найденном потоке (например
  сравнение файлов из `ConflictDialog`).
- [ ] **Step 9: Тест Review Focus 2:** `MainWindowClosing_AnswersWaitingQuestionsWithDefault` — владелец
  закрывается, пока два вопроса `DialogService` стоят в очереди: обе задачи завершаются (`AskConflictAsync` →
  `ConflictAction.Cancel`, `AskErrorAsync` → `ErrorAction.Abort`).
- [ ] **Step 10:** полный `dotnet test tests/Tandem.App.Tests --no-build` — без новых падений. Особое внимание:
  `DialogWindowTests`, `ToolWindowsTests`, `SettingsWindowTests`, `ConnectionDialogTests`,
  `DialogOperationInteractionTests`.
- [ ] **Step 11: Commit** — `fix: модальные окна одного владельца открываются по одному`.

---

### Task 2: Num+ / Num− / Num*

**Files:**
- Modify: `src/Tandem.App/Commands/KeyChordRules.cs` (`RefusalOf`)
- Modify: `src/Tandem.App/Commands/KeyMap.cs` (таблица по умолчанию)
- Test: `tests/Tandem.App.Tests/Commands/KeyChordRulesTests.cs`, `KeyMapTests.cs`, `KeyMapWindowsTests.cs`,
  `tests/Tandem.App.Tests/Views/MainWindowTests.cs`

- [ ] **Step 1: Тесты.**

```csharp
// KeyChordRulesTests — на обеих платформах (windows: true и false)
Assert.Null(KeyChordRules.RefusalOf(new KeyChord(Key.Add, KeyModifiers.None), windows));
Assert.Null(KeyChordRules.RefusalOf(new KeyChord(Key.Subtract, KeyModifiers.None), windows));
Assert.Null(KeyChordRules.RefusalOf(new KeyChord(Key.Multiply, KeyModifiers.None), windows));

// KeyMapTests и KeyMapWindowsTests
Assert.Equal(CommandIds.SelectByMask,   map.Find(KeyChord.Parse("Add")));
Assert.Equal(CommandIds.UnselectByMask, map.Find(KeyChord.Parse("Subtract")));
Assert.Equal(CommandIds.SelectInvert,   map.Find(KeyChord.Parse("Multiply")));
```

- [ ] **Step 2:** запустить три класса — FAIL.
- [ ] **Step 3:** в `RefusalOf` добавить `Key.Add`, `Key.Subtract`, `Key.Multiply` к клавишам, разрешённым без
  Cmd/Ctrl; в `KeyMap` добавить три привязки рядом с существующими `Cmd+OemPlus` / `Cmd+OemMinus` /
  `Cmd+Shift+A`.
- [ ] **Step 4: Тест в `MainWindowTests`:** `NumpadMultiply_InvertsSelection_AndDoesNotStartQuickSearch` — нажатие
  `Key.Multiply` в списке файлов: выделение инвертировано, быстрый поиск панели не начат (символ «*» не ушёл в
  `HandleTextInput`). Если падает из-за быстрого поиска — в `MainWindow.OnTextInput` не передавать текст, когда
  предыдущее нажатие клавиши было использовано командой.
- [ ] **Step 5:** все четыре класса — PASS.
- [ ] **Step 6: Commit** — `feat: выделение по маске и инверсия клавишами цифрового блока`.

---

### Task 3: Размер папки при выделении

**Files:**
- Modify: `src/Tandem.App/ViewModels/PanelViewModel.Selection.cs` (`ToggleSelectAndMoveDown`)
- Test: `tests/Tandem.App.Tests/ViewModels/FolderSizeTests.cs`

- [ ] **Step 1: Тесты.**

```csharp
ToggleSelect_OnFolder_ComputesItsSize      // после ToggleSelectAndMoveDown() на папке её строка получает размер
ToggleSelect_OnFile_ComputesNothing
ToggleSelect_OnParentLink_ComputesNothing  // строка ".."
ToggleSelect_OnFolderWithKnownSize_DoesNotRecompute  // счётчик обращений провайдера не растёт
ToggleSelect_Unselecting_DoesNotCompute    // снятие выделения с папки без размера расчёт не запускает
```

- [ ] **Step 2:** запустить `FolderSizeTests` — новые FAIL.
- [ ] **Step 3:** в `ToggleSelectAndMoveDown`, до `SetCursor`, для строки-папки, которая стала выделенной и размер
  которой неизвестен, вызвать `ComputeFolderSizeAsync(_cursorIndex)` без ожидания.
- [ ] **Step 4:** `FolderSizeTests` и `PanelSelectionTests` — PASS.
- [ ] **Step 5: Commit** — `feat: выделение папки считает её размер`.

---

### Task 4: Закрытие вкладки SFTP

**Files:**
- Modify: `src/Tandem.App/ViewModels/PanelTabsViewModel.cs` (`CanClose`, `CloseAsync`, три новых свойства)
- Modify: `src/Tandem.App/ViewModels/Net/NetCommands.cs` (новый `ReleaseServerAsync`, привязка свойств к обеим
  сторонам в конструкторе; локальную `InUse()` из `LeaveServersAsync` вынести в метод класса)
- Test: `tests/Tandem.App.Tests/ViewModels/PanelTabsTests.cs`,
  `tests/Tandem.App.Tests/ViewModels/Net/NetCommandsRoutingTests.cs`

**Interfaces:**
- Produces (в `PanelTabsViewModel`, задаёт `NetCommands`; null — сети нет, поведение прежнее):

```csharp
/// Идентификатор провайдера сервера, на котором лежит path (учитывая архив внутри сервера), иначе null.
public Func<VfsPath, string?>? ServerOf { get; set; }
/// Рвёт соединение, если им никто не пользуется. Не бросает.
public Func<string, Task>? ReleaseServerAsync { get; set; }
/// Куда уходит единственная вкладка: первый том на Windows (тот же путь, что открывает кнопка первого диска), "/" иначе.
public Func<VfsPath>? FirstVolume { get; set; }
```

- [ ] **Step 1: Тесты `PanelTabsTests`** (с поддельными `ServerOf` / `ReleaseServerAsync` / `FirstVolume`):

```csharp
CanClose_OnlyTab_OnServer_IsTrue
CanClose_OnlyTab_Local_IsFalse                 // прежнее правило
CanClose_PinnedTab_OnServer_IsFalse
CloseAsync_ServerTab_WithOtherTabs_RemovesTab_AndReleasesServer   // Release вызван один раз с id сервера
CloseAsync_OnlyServerTab_NavigatesToFirstVolume_KeepsTab_AndReleasesServer
CloseAsync_LocalTab_DoesNotCallRelease
CloseOthersAsync_ReleasesServersOfClosedTabs
```

- [ ] **Step 2: Тесты `NetCommandsRoutingTests`:**

```csharp
ReleaseServer_NoOtherUsers_Disconnects
ReleaseServer_OpenInAnotherTab_KeepsConnection
ReleaseServer_OperationRunningFromServer_KeepsConnection
ReleaseServer_DisconnectThrowsIOException_DoesNotThrow_AndLogs   // Review Focus 5
ReleaseServer_SshConsoleOfSameProfileOpen_StillDisconnectsSftp   // подтверждает, что у консоли свой транспорт
```

Если последний тест показывает, что консоль делит транспорт с SFTP, — остановиться и доложить.

- [ ] **Step 3:** запустить оба класса — новые FAIL.
- [ ] **Step 4:** реализовать. `CloseAsync` для вкладки-папки: запомнить `ServerOf(путь)`; единственная вкладка с
  папкой на сервере — `NavigateToAsync(FirstVolume())`, иначе `Close(tab)`; затем `ReleaseServerAsync(сервер)`.
  `ReleaseServerAsync` в `NetCommands`: выйти, если сервер есть в цепочке провайдеров любой панели или занят
  операцией; иначе `Task.Run(() => net.DisconnectAsync(id))`, `IOException` и `UnauthorizedAccessException` — в
  `ErrorLog`.
- [ ] **Step 5:** оба класса, `TabCommandsTests`, `TabStripWindowTests` — PASS.
- [ ] **Step 6: Commit** — `fix: «×» закрывает вкладку SFTP и разрывает соединение`.

---

### Task 5: SSH-консоль — отдельная кнопка на панели задач (Windows)

**Files:**
- Create: `src/Tandem.Platform.Windows/WinTaskbar.cs`
- Modify: `src/Tandem.Platform.Windows/Interop/Shell32.cs` (`SHGetPropertyStoreForWindow`)
- Create: `src/Tandem.App/Assets/Console.ico` (16, 32, 48, 256 px; в стиле `build/icon/tandem.svg`)
- Modify: `src/Tandem.App/Views/Net/TerminalWindow.axaml.cs`, `src/Tandem.App/Tandem.App.csproj` (ресурс значка)
- Test: `tests/Tandem.Platform.Windows.Tests/WinTaskbarTests.cs` (новый)

**Interfaces:**
- Produces:

```csharp
namespace Tandem.Platform.Windows;

[SupportedOSPlatform("windows")]
public static class WinTaskbar
{
    public const string ConsoleAppId = "Tandem.SshConsole";
    /// Задаёт окну System.AppUserModel.ID. false — не удалось (окно не существует, отказ оболочки); не бросает.
    public static bool SetAppId(IntPtr hwnd, string appId);
}
```

- [ ] **Step 1: Проба до кода.** Способ не проверен на Avalonia 12 + Native AOT. Написать `SetAppId`
  (`SHGetPropertyStoreForWindow` → `IPropertyStore.SetValue(PKEY_AppUserModel_ID, VT_LPWSTR)` → `Commit`; вызовы
  COM — через указатели на функции таблицы виртуальных методов, без `ComImport`), вызвать из
  `TerminalWindow.Opened`, запустить приложение (`dotnet run --project src/Tandem.App`, запомнить PID), открыть
  SSH-консоль в отдельном окне и снять снимок панели задач. **Критерий:** кнопка консоли стоит отдельно от кнопки
  Tandem. Не выполнен — остановиться и доложить; обход не искать.
- [ ] **Step 2: Тесты `WinTaskbarTests`:**

```csharp
SetAppId_InvalidWindow_ReturnsFalse_AndDoesNotThrow   // hwnd = IntPtr.Zero и заведомо несуществующий
SetAppId_RealWindow_ReturnsTrue                       // окно создать через CreateWindowExW класса "STATIC", затем уничтожить
```

- [ ] **Step 3:** довести `SetAppId` до прохождения тестов.
- [ ] **Step 4:** `TerminalWindow`: на Windows в `Opened` — `WinTaskbar.SetAppId(TryGetPlatformHandle()!.Handle,
  WinTaskbar.ConsoleAppId)` и `Icon` из `Console.ico`. На macOS — ничего.
- [ ] **Step 5: Проверка публикации AOT:** `build/publish-windows.bat` — без предупреждений тримминга; запустить
  опубликованный `Tandem.exe`, повторить критерий Step 1 снимком.
- [ ] **Step 6: Commit** — `feat: SSH-консоль — отдельная кнопка и значок на панели задач Windows`.

---

### Task 6: Меню «Сеть» без «Подключиться по SSH»

**Files:**
- Modify: `src/Tandem.App/Views/MainMenu.cs` (массив `NetCommands`)
- Test: существующий тест состава меню (найти по `NetConnectSsh` в `tests/`); если его нет — добавить в
  `tests/Tandem.App.Tests/Views/MainWindowTests.cs`

- [ ] **Step 1: Тест** `NetMenu_HasNoConnectSshItem`: в меню «Сеть» нет пункта с командой
  `CommandIds.NetConnectSsh`, пункты `NetConnect`, `NetDisconnect`, `NetConsole`, `NetShowConsole` — есть. FAIL.
- [ ] **Step 2:** убрать `CommandIds.NetConnectSsh` из массива. Команду, обработчик, строки ресурсов и кнопку
  «>_ SSH» не трогать.
- [ ] **Step 3:** тест PASS; поправить существующие тесты, которые ждали пункт в меню.
- [ ] **Step 4: Commit** — `fix: из меню «Сеть» убран пункт «Подключиться по SSH»`.

---

### Task 7: Имя, путь и папка — в командную строку

**Files:**
- Modify: `src/Tandem.App/Commands/CommandIds.cs`, `KeyMap.cs`, `KeyChordRules.cs`
- Modify: `src/Tandem.App/ViewModels/CommandLineViewModel.cs` (новый `Append`)
- Modify: `src/Tandem.App/ViewModels/ShellCommands.cs` (три команды, рядом с `CopyPathAsync`)
- Modify: `src/Tandem.App/Views/MainMenu.cs` (рядом с `CmdlineFocus`), `Resources/Strings.resx`, `Strings.ru.resx`
- Test: `tests/Tandem.App.Tests/ViewModels/CommandLineTests.cs`, `ShellCommandsTests.cs`,
  `Commands/KeyChordRulesTests.cs`, `KeyMapTests.cs`, `KeyMapWindowsTests.cs`

**Interfaces:**
- Produces:

```csharp
// CommandIds
public const string CmdlineInsertName   = "cmdline.insertName";    // Cmd+Enter
public const string CmdlineInsertPath   = "cmdline.insertPath";    // Cmd+Shift+Enter
public const string CmdlineInsertFolder = "cmdline.insertFolder";  // Cmd+P

// CommandLineViewModel
/// Дописывает text в конец Text: пробел перед ним, если Text не пуст и не кончается пробелом; пробел после.
/// text с пробелом внутри берётся в двойные кавычки.
public void Append(string text);
```

Строки: `Menu_cmdline_insertName` = «Имя в командную строку» / «Name to Command Line»;
`Menu_cmdline_insertPath` = «Путь в командную строку» / «Path to Command Line»;
`Menu_cmdline_insertFolder` = «Текущую папку в командную строку» / «Current Folder to Command Line».

- [ ] **Step 1: Тесты `CommandLineTests`:**

```csharp
Append_ToEmpty                => Text == "a.txt "
Append_AfterWord              => "ls" → "ls a.txt "
Append_AfterTrailingSpace     => "ls " → "ls a.txt "
Append_NameWithSpace_IsQuoted => "\"my file.txt\" "
Append_Twice                  => "a.txt b.txt "
```

- [ ] **Step 2: Тесты `ShellCommandsTests`:**

```csharp
InsertName_CursorOnFile_AppendsName
InsertPath_CursorOnFile_AppendsOsPath            // та же форма, что у CopyPath для локального файла
InsertFolder_AppendsCurrentFolderOsPath
InsertName_CursorOnParentLink_IsDisabled
InsertPath_InArchivePanel_IsDisabled             // имя — доступно, путь и папка — нет
InsertFolder_InSearchResults_IsDisabled
Insert_KeepsFocusOnPanel                         // CommandLineFocusRequested не вызван
```

- [ ] **Step 3: Тесты раскладки:** `RefusalOf(Enter, Control)` на Windows и `RefusalOf(Enter, Meta)` на macOS —
  null; `RefusalOf(Enter, None)` — по-прежнему `ChordRefusal.PanelKey`; три новые привязки находятся в `KeyMap` на
  обеих платформах.
- [ ] **Step 4:** запустить — FAIL.
- [ ] **Step 5:** реализовать. В `RefusalOf` отказ `PanelKey` для Enter — только без Cmd/Ctrl.
- [ ] **Step 6:** пять классов и `LocalizationTests` — PASS.
- [ ] **Step 7: Commit** — `feat: имя, путь и текущая папка — в командную строку`.

---

### Task 8: Файлы через буфер — Ctrl+C / Ctrl+X / Ctrl+V

**Files:**
- Create: `src/Tandem.App/Services/IFileClipboard.cs` (интерфейс и `WindowFileClipboard`)
- Create: `src/Tandem.App/ViewModels/ClipboardCommands.cs`
- Create: `src/Tandem.Platform.Mac/MacPasteboard.cs` (`ChangeCount`)
- Modify: `src/Tandem.App/Composition.cs` (`AppServices` получает `IFileClipboard? FileClipboard = null`)
- Modify: `src/Tandem.App/App.axaml.cs` (окно для `WindowFileClipboard`, как у `WindowTextClipboard`)
- Modify: `src/Tandem.App/ViewModels/FileCommands.cs` (новый `PasteAsync`), `MainViewModel.cs` (создание
  `ClipboardCommands`), `EntryRowViewModel.cs` (`IsCut`), `PanelViewModel.cs` (`SetCutPaths`)
- Modify: `src/Tandem.App/Views/FileListView.axaml` (приглушение строк `IsCut`),
  `Views/MainWindow.axaml.cs` (`OnKeyDown`; `Activated` → обновление приглушения)
- Modify: `Commands/CommandIds.cs`, `KeyMap.cs`, `Views/MainMenu.cs`, `Resources/Strings.resx`, `Strings.ru.resx`
- Test: `tests/Tandem.App.Tests/ViewModels/ClipboardCommandsTests.cs` (новый), `FileCommandsTests.cs`,
  `Views/MainWindowTests.cs`, `Commands/KeyMapTests.cs`, `KeyMapWindowsTests.cs`

**Interfaces:**
- Produces:

```csharp
// CommandIds
public const string FileClipboardCopy  = "file.clipboardCopy";   // Cmd+C
public const string FileClipboardCut   = "file.clipboardCut";    // Cmd+X
public const string FileClipboardPaste = "file.clipboardPaste";  // Cmd+V

// Services/IFileClipboard.cs
public sealed record ClipboardFiles(IReadOnlyList<string> Paths, bool Cut);

public interface IFileClipboard
{
    /// false — буфер недоступен.
    Task<bool> SetFilesAsync(IReadOnlyList<string> localPaths, bool cut);
    /// null — в буфере нет файлов.
    Task<ClipboardFiles?> GetFilesAsync();
    Task ClearAsync();
}

// FileCommands
/// Копирует или переносит sources в destinationDirectory через очередь операций, без диалога.
/// false — отказ (нельзя писать, папка в саму себя, пустой список).
public Task<bool> PasteAsync(IReadOnlyList<VfsPath> sources, VfsPath destinationDirectory, bool move);

// PanelViewModel
public void SetCutPaths(IReadOnlySet<VfsPath> paths);   // строки с этими путями получают IsCut = true
```

Значения из спецификации: формат Windows — `DataFormat.CreateBytesPlatformFormat("Preferred DropEffect")`, 4 байта
little-endian: `2` для вырезания, `5` для копирования. На macOS метка «вырезано» — поле внутри
`WindowFileClipboard` плюс `MacPasteboard.ChangeCount()`, запомненный при вырезании; счётчик изменился — метка
снята.

Строки: `Menu_file_clipboardCopy` = «Копировать в буфер» / «Copy to Clipboard»; `Menu_file_clipboardCut` =
«Вырезать» / «Cut»; `Menu_file_clipboardPaste` = «Вставить» / «Paste»; `Paste_CopyName` = «{0} — копия» /
«{0} - Copy»; `Paste_CopyNameNumbered` = «{0} — копия ({1})» / «{0} - Copy ({1})».

- [ ] **Step 1: Проба формата.** Положить в буфер два файла с меткой `2` через `IClipboard.SetDataAsync`
  (`DataTransferItem.CreateFile`, как в `FileListView.axaml.cs`, плюс платформенный формат), вставить в
  Проводнике. **Критерий:** Проводник переносит файлы, а не копирует; с меткой `5` — копирует. Не выполнен —
  остановиться и доложить.
- [ ] **Step 2: Тесты `ClipboardCommandsTests`** (с поддельным `IFileClipboard` в памяти):

```csharp
Copy_SelectedItems_PutsTheirPaths_CutFalse
Cut_CursorItem_PutsItsPath_CutTrue
Copy_CursorOnParentLink_IsDisabled
Copy_InArchiveOrServerPanel_IsDisabled
Cut_MarksRowsAsCut                              // row.IsCut == true у вырезанных
Copy_AfterCut_ClearsCutMarks
Paste_CopiedFiles_StartsCopyOperation_ToCurrentFolder_WithoutCopyDialog   // ScriptedDialogs: AskCopyMoveAsync не вызван
Paste_CutFiles_StartsMoveOperation_ThenClearsClipboard
Paste_CutFiles_IntoSameFolder_DoesNothing
Paste_CopiedFile_IntoSameFolder_CreatesCopyName          // "a.txt" → "a — копия.txt"; при занятом — "a — копия (2).txt"
Paste_IntoServerPanel_Works
Paste_NoFilesInClipboard_DoesNothing                     // Review Focus 3: GetFilesAsync() == null
Paste_PathsThatNoLongerExist_ShowsNotice_NoException     // Review Focus 3
Paste_FolderIntoItself_IsRefused                         // Review Focus 4
Paste_FolderIntoItsSubfolder_IsRefused                   // Review Focus 4
```

- [ ] **Step 3: Тест `MainWindowTests`:** `ClipboardChords_RunOnlyWhenFileListHasFocus` — `Cmd+C` при фокусе в
  командной строке, в редакторе пути и в окне вывода команд не выполняет `file.clipboardCopy`; при фокусе в списке
  файлов — выполняет.
- [ ] **Step 4:** запустить — FAIL.
- [ ] **Step 5:** реализовать `IFileClipboard` и `WindowFileClipboard`, `MacPasteboard.ChangeCount`,
  `FileCommands.PasteAsync` (построение операции — как во второй половине существующего `CopyOrMoveAsync`, после
  ответа диалога; копия в ту же папку — отдельная операция на элемент с новым именем), `ClipboardCommands`.
- [ ] **Step 6:** `MainWindow.OnKeyDown`: три команды буфера выполняются, только когда фокус внутри
  `FileListView`; иначе клавиша уходит дальше необработанной. `Activated` главного окна — перечитать буфер и
  обновить `SetCutPaths` обеих панелей.
- [ ] **Step 7:** `FileListView.axaml`: строка с `IsCut` — `Opacity="0.5"`.
- [ ] **Step 8:** новые классы, `FileCommandsTests`, `DropHandlerTests`, `KeyRoutingTests`, `LocalizationTests` —
  PASS.
- [ ] **Step 9: Ручная проверка на Windows** (запомнить PID приложения): Ctrl+C в Tandem → Ctrl+V в Проводнике;
  Ctrl+X в Tandem → Ctrl+V в Проводнике (перенос); Ctrl+C и Ctrl+X в Проводнике → Ctrl+V в Tandem; Ctrl+C в
  командной строке копирует текст.
- [ ] **Step 10: Commit** — `feat: файлы через буфер — копировать, вырезать, вставить`.

---

### Task 9: Сумма, приёмка и оценка интерфейса

**Files:** правки только по найденным замечаниям.

- [ ] **Step 1:** `dotnet build Tandem.slnx -nologo -v q` — 0 предупреждений; `dotnet test Tandem.slnx --no-build
  -nologo` — сверить с записью Task 0: новых падений нет.
- [ ] **Step 2: Приёмка на запущенном приложении (Windows).** По таблицам «действие → результат» из спецификации,
  все девять пунктов. Отдельно: два конфликта подряд при копировании — вопросы по одному, окно «Операции» после
  второго; вопрос операции при открытых настройках — появляется после их закрытия.
- [ ] **Step 3: Оценка элементов управления.** `design:design-critique` и `design:accessibility-review` по снимкам:
  приглушённые вырезанные строки (контраст в светлой и тёмной теме), новые пункты меню, значок консоли 16 px.
  Агент `voltagent-qa-sec:ui-ux-tester` — проход по клавиатурным сценариям пунктов 2–6.
- [ ] **Step 4: Финальное ревью ветки** (`opus`, `dotnet-claude-kit:code-review`) с рисками из Review Focus.
  Спорные находки координатор проверяет сам до отправки на исправление.
- [ ] **Step 5:** `git status`, список своих процессов по PID — ничего не висит.
