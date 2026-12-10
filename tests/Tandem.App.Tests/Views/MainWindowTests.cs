using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Tandem.App.Commands;
using Tandem.App.ViewModels;
using Tandem.App.Views;
using Tandem.Core.Listing;
using Tandem.Core.Platform;
using Tandem.Core.Settings;
using WindowState = Tandem.Core.Settings.WindowState;
using Tandem.Core.Vfs;

namespace Tandem.App.Tests.Views;

// Start-up applies the saved language process-wide, so these tests run in the language collection.
[Collection(LanguageCollection.Name)]
public class MainWindowTests : LanguageTestBase
{
    private static int IndexOf(PanelViewModel panel, string name) => panel.Rows.ToList().FindIndex(r => r.Name == name);

    [AvaloniaFact]
    public async Task Shows_two_panels_with_rows()
    {
        await using var app = await TestApp.StartAsync();

        foreach (var side in new[] { PanelSide.Left, PanelSide.Right })
        {
            var list = app.FileList(side);
            Assert.True(list.ItemCount > 0);
            Assert.NotEmpty(list.GetRealizedContainers());
        }
        Assert.Equal("Tandem", app.Window.Title);
    }

    [AvaloniaFact]
    public async Task Tab_key_switches_active_panel()
    {
        await using var app = await TestApp.StartAsync();
        Assert.Equal(PanelSide.Left, app.Main.Workspace.ActiveSide);

        app.Press(Key.Tab, physical: PhysicalKey.Tab);

        Assert.Equal(PanelSide.Right, app.Main.Workspace.ActiveSide);
        Assert.True(app.Main.Right.IsActive);
        Assert.False(app.Main.Left.IsActive);
        Assert.True(app.FileList(PanelSide.Right).IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public async Task Typing_letters_runs_quick_search()
    {
        await using var app = await TestApp.StartAsync();

        app.Type("r");
        app.Type("e");

        Assert.Equal("README.md", app.Left.CursorRow?.Name);
        Assert.Equal("re", app.Left.QuickSearchText);
        Assert.Equal(app.Left.CursorIndex, app.FileList(PanelSide.Left).SelectedIndex);
    }

    [AvaloniaFact]
    public async Task Quick_search_finds_cyrillic_names_typed_on_a_russian_layout()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddFile(TestApp.Home + "/Отчёт.txt");
        await using var app = await TestApp.StartAsync(fs);

        app.Type("о");
        app.Type("т");

        Assert.Equal("Отчёт.txt", app.Left.CursorRow?.Name);
    }

    [AvaloniaFact]
    public async Task Text_typed_with_cmd_held_is_not_quick_search()
    {
        await using var app = await TestApp.StartAsync();
        var before = app.Left.CursorIndex;

        app.Window.KeyPress(Key.N, TestKeys.Platform(RawInputModifiers.Meta), PhysicalKey.N, "n");
        app.Type("n");
        app.Window.KeyRelease(Key.N, TestKeys.Platform(RawInputModifiers.Meta), PhysicalKey.N, "n");
        app.Pump();

        Assert.Equal(before, app.Left.CursorIndex);
        Assert.Equal("", app.Left.QuickSearchText);
    }

    [AvaloniaFact]
    public async Task Cmd_chords_use_the_physical_key_on_a_russian_layout()
    {
        await using var app = await TestApp.StartAsync();
        var refreshes = 0;
        app.Main.Commands.Register(CommandIds.PanelRefresh, () =>
        {
            refreshes++;
            return Task.CompletedTask;
        });

        // Cmd+R with the Russian layout active: the key produces "к"; only the physical key says R.
        app.Press(Key.None, RawInputModifiers.Meta, PhysicalKey.R, "к");

        Assert.Equal(1, refreshes);
    }

    [AvaloniaFact]
    public async Task NumpadMultiply_InvertsSelection_AndDoesNotStartQuickSearch()
    {
        await using var app = await TestApp.StartAsync();
        var before = app.Left.Rows.Where(r => !r.IsParentLink).Select(r => r.IsSelected).ToList();

        app.Press(Key.Multiply, physical: PhysicalKey.NumPadMultiply, symbol: "*");
        app.Type("*");

        Assert.Equal(before.Select(b => !b), app.Left.Rows.Where(r => !r.IsParentLink).Select(r => r.IsSelected));
        Assert.Equal("", app.Left.QuickSearchText);
    }

    [AvaloniaFact]
    public async Task NumpadAdd_OpensMaskDialog_AndDoesNotStartQuickSearch()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddFile(TestApp.Home + "/+plus.txt", "plus");
        await using var app = await TestApp.StartAsync(fs);

        app.Press(Key.Add, physical: PhysicalKey.NumPadAdd, symbol: "+");
        await TestApp.WaitUntil(() => { app.Pump(); return app.Dialogs.MaskRequests.Count == 1; });
        app.Type("+");

        Assert.True(app.Dialogs.MaskRequests[0].Select);
        Assert.Equal("", app.Left.QuickSearchText);
    }

    [AvaloniaFact]
    public async Task Space_selects_and_moves_down()
    {
        await using var app = await TestApp.StartAsync();
        app.Left.CursorIndex = IndexOf(app.Left, "docs");
        app.Pump();

        app.Press(Key.Space, physical: PhysicalKey.Space, symbol: " ");
        app.Type(" ");

        Assert.True(app.Left.Rows[IndexOf(app.Left, "docs")].IsSelected);
        Assert.Equal(IndexOf(app.Left, "docs") + 1, app.Left.CursorIndex);
        Assert.Equal(1, app.Left.SelectedCount);
    }

    [AvaloniaFact]
    public async Task Insert_selects_and_moves_down()
    {
        await using var app = await TestApp.StartAsync();
        app.Left.CursorIndex = IndexOf(app.Left, "docs");
        app.Pump();

        app.Press(Key.Insert);

        Assert.True(app.Left.Rows[IndexOf(app.Left, "docs")].IsSelected);
        Assert.Equal(IndexOf(app.Left, "docs") + 1, app.Left.CursorIndex);
    }

    [AvaloniaFact]
    public async Task Arrows_move_the_cursor_and_shift_marks()
    {
        await using var app = await TestApp.StartAsync();
        app.Left.CursorIndex = 1;

        app.Press(Key.Down, physical: PhysicalKey.ArrowDown);
        Assert.Equal(2, app.Left.CursorIndex);

        app.Press(Key.Down, RawInputModifiers.Shift, PhysicalKey.ArrowDown);
        Assert.Equal(3, app.Left.CursorIndex);
        Assert.True(app.Left.Rows[2].IsSelected);

        app.Press(Key.End, physical: PhysicalKey.End);
        Assert.Equal(app.Left.Rows.Count - 1, app.Left.CursorIndex);
        app.Press(Key.Home, physical: PhysicalKey.Home);
        Assert.Equal(0, app.Left.CursorIndex);
    }

    [AvaloniaFact]
    public async Task The_list_never_moves_its_highlight_on_its_own()
    {
        await using var app = await TestApp.StartAsync();
        var list = app.FileList(PanelSide.Left);
        app.Left.CursorIndex = 3;
        app.Pump();
        Assert.Equal(3, list.SelectedIndex);
        Assert.True(list.IsKeyboardFocusWithin);

        var moves = new (Key Key, PhysicalKey Physical)[]
        {
            (Key.Down, PhysicalKey.ArrowDown), (Key.Up, PhysicalKey.ArrowUp), (Key.Home, PhysicalKey.Home),
            (Key.End, PhysicalKey.End), (Key.PageUp, PhysicalKey.PageUp), (Key.PageDown, PhysicalKey.PageDown),
        };
        foreach (var modifiers in new[] { RawInputModifiers.Alt, RawInputModifiers.Meta, RawInputModifiers.Control })
            foreach (var (key, physical) in moves)
            {
                app.Press(key, modifiers, physical);
                await TestApp.WaitUntil(() => !app.Left.IsLoading); // Cmd+Up is nav.up: let the folder load
                app.Pump();
                AssertListFollowsCursor(app, list, $"{modifiers}+{key}");
            }

        app.Type("z"); // no name starts with z
        AssertListFollowsCursor(app, list, "typed z");
        app.Press(Key.A, RawInputModifiers.Meta, PhysicalKey.A, "a"); // select.all marks rows; the highlight stays one
        AssertListFollowsCursor(app, list, "Cmd+A");
        Assert.Equal(app.Left.TotalCount, app.Left.SelectedCount);
        app.Press(Key.Down, physical: PhysicalKey.ArrowDown);
        AssertListFollowsCursor(app, list, "Down");
    }

    private static void AssertListFollowsCursor(TestApp app, ListBox list, string after)
    {
        Assert.True(list.SelectedIndex == app.Left.CursorIndex,
            $"After {after}: list highlight {list.SelectedIndex}, cursor {app.Left.CursorIndex}.");
        Assert.True(list.Selection.Count <= 1, $"After {after}: {list.Selection.Count} rows highlighted.");
        Assert.True(list.IsKeyboardFocusWithin, $"After {after}: the focus left the list ({app.Focused?.GetType().Name}).");
        var focusedRow = (app.Focused as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
        if (focusedRow is not null)
            Assert.True(list.IndexFromContainer(focusedRow) == app.Left.CursorIndex,
                $"After {after}: focus on row {list.IndexFromContainer(focusedRow)}, cursor {app.Left.CursorIndex}.");
    }

    [AvaloniaFact]
    public async Task Enter_opens_a_folder_and_reports_a_file()
    {
        await using var app = await TestApp.StartAsync();
        FileEntry? activated = null;
        app.Left.FileActivated += (_, e) => activated = e;

        app.Left.CursorIndex = IndexOf(app.Left, "notes.txt");
        app.Press(Key.Enter, physical: PhysicalKey.Enter);
        await TestApp.WaitUntil(() => activated is not null); // once the archive mounter has declined it
        Assert.Equal("notes.txt", activated?.Name);

        app.Left.CursorIndex = IndexOf(app.Left, "docs");
        app.Press(Key.Enter, physical: PhysicalKey.Enter);
        await TestApp.WaitUntil(() => app.Left.CurrentPath.Path == "/home/docs");

        app.Press(Key.Back, physical: PhysicalKey.Backspace);
        await TestApp.WaitUntil(() => app.Left.CurrentPath.Path == "/home");
        Assert.Equal("docs", app.Left.CursorRow?.Name);
    }

    [AvaloniaFact]
    public async Task Header_click_changes_sort_and_toggles_direction()
    {
        await using var app = await TestApp.StartAsync();
        var header = app.PanelView(PanelSide.Left).GetVisualDescendants().OfType<Button>()
            .Single(b => b.Name == "SortBySize");

        app.Click(header);
        Assert.Equal(new SortSpec(SortColumn.Size), app.Left.Sort);
        Assert.Equal("▲", app.Main.Left.SizeSortMark);

        app.Click(header);
        Assert.Equal(new SortSpec(SortColumn.Size, Descending: true), app.Left.Sort);
        Assert.Equal("▼", app.Main.Left.SizeSortMark);
        Assert.Equal("", app.Main.Left.NameSortMark);

        app.Click(app.PanelView(PanelSide.Left).GetVisualDescendants().OfType<Button>().Single(b => b.Name == "SortByName"));
        Assert.Equal(new SortSpec(SortColumn.Name), app.Left.Sort);

        var permissions = app.PanelView(PanelSide.Left).GetVisualDescendants().OfType<Button>()
            .Single(b => b.Name == "SortByMode");
        app.Click(permissions);
        Assert.Equal(new SortSpec(SortColumn.Mode), app.Left.Sort);
        Assert.Equal("▲", app.Main.Left.ModeSortMark);
        Assert.Contains(permissions.GetVisualDescendants().OfType<TextBlock>(),
            t => t.Text == Tandem.App.Resources.Loc.Get("Column_Mode"));
        app.Click(permissions);
        Assert.Equal(new SortSpec(SortColumn.Mode, Descending: true), app.Left.Sort);
    }

    [AvaloniaFact]
    public async Task Ctrl_Cmd_3_sorts_by_size()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "macOS chords (Cmd); KeyMapWindowsTests and WindowsStartTests cover Windows.");
        await using var app = await TestApp.StartAsync();

        // Only the physical key says "3" (as with a layout whose digit row types other characters).
        app.Press(Key.None, RawInputModifiers.Control | RawInputModifiers.Meta, PhysicalKey.Digit3);

        Assert.Equal(new SortSpec(SortColumn.Size), app.Left.Sort);
        Assert.Equal("▲", app.Main.Left.SizeSortMark);
        Assert.Equal(new SortSpec(SortColumn.Name), app.Right.Sort);
        Assert.Empty(app.Failures);
    }

    [AvaloniaFact]
    public async Task View_toggles_hide_and_show_parts()
    {
        await using var app = await TestApp.StartAsync();
        var fkeys = app.Find<FKeyBar>("FKeyBar");
        var commandLine = app.Find<Control>("CommandLine");
        var sidebar = app.Find<SidebarView>("Sidebar");
        var volumeBars = app.Window.GetVisualDescendants().OfType<Control>().Where(c => c.Name == "VolumeBar").ToList();
        Assert.Equal(2, volumeBars.Count);

        Assert.True(fkeys.IsVisible);
        Assert.True(commandLine.IsVisible);
        Assert.All(volumeBars, v => Assert.True(v.IsVisible));

        app.Main.ToggleFKeyBar();
        app.Main.ToggleCommandLine();
        app.Main.ToggleVolumeBars();
        app.Main.ToggleSidebar();
        app.Pump();

        Assert.False(fkeys.IsVisible);
        Assert.False(commandLine.IsVisible);
        Assert.All(volumeBars, v => Assert.False(v.IsVisible));
        Assert.True(sidebar.IsVisible);
        Assert.Equal(new ViewState(Sidebar: true, VolumeBars: false, CommandLine: false, FKeyBar: false),
            app.Main.Workspace.View);

        app.Main.ToggleFKeyBar();
        app.Pump();
        Assert.True(fkeys.IsVisible);
    }

    [AvaloniaFact]
    public async Task Sidebar_hidden_by_default()
    {
        await using var app = await TestApp.StartAsync();

        Assert.False(app.Find<SidebarView>("Sidebar").IsVisible);
    }

    [AvaloniaFact]
    public async Task Keys_ignored_while_path_editor_focused()
    {
        await using var app = await TestApp.StartAsync();
        app.Left.CursorIndex = IndexOf(app.Left, "docs");

        app.Press(Key.G, RawInputModifiers.Meta | RawInputModifiers.Shift, PhysicalKey.G, "G");
        var editor = app.Find<TextBox>("PathEditor");
        Assert.True(app.Main.Left.IsEditingPath);
        Assert.Same(editor, app.Focused);

        app.Press(Key.Space, physical: PhysicalKey.Space, symbol: " ");
        app.Press(Key.Back, physical: PhysicalKey.Backspace);
        app.Press(Key.Down, physical: PhysicalKey.ArrowDown);
        app.Type("re");
        Assert.Equal(0, app.Left.SelectedCount);
        Assert.Equal("/home", app.Left.CurrentPath.Path);
        Assert.Equal("docs", app.Left.CursorRow?.Name);
        Assert.Equal("", app.Left.QuickSearchText);

        // Tab is the editor's too: it moves the focus on, it does not switch panels.
        app.Press(Key.Tab, physical: PhysicalKey.Tab);
        Assert.Equal(PanelSide.Left, app.Main.Workspace.ActiveSide);
    }

    [AvaloniaFact]
    public async Task Cmd_chords_still_work_in_an_editor_except_editing_ones()
    {
        await using var app = await TestApp.StartAsync();
        var refreshes = 0;
        app.Main.Commands.Register(CommandIds.PanelRefresh, () =>
        {
            refreshes++;
            return Task.CompletedTask;
        });
        app.Main.Left.BeginPathEdit();
        app.Pump();
        Assert.IsType<TextBox>(app.Focused);

        app.Press(Key.R, RawInputModifiers.Meta, PhysicalKey.R, "r");
        app.Press(Key.A, RawInputModifiers.Meta, PhysicalKey.A, "a");

        Assert.Equal(1, refreshes);
        Assert.Equal(0, app.Left.SelectedCount); // Cmd+A selected the editor's text, not the files
    }

    [AvaloniaFact]
    public async Task ClipboardChords_RunOnlyWhenFileListHasFocus()
    {
        await using var app = await TestApp.StartAsync();
        var copies = 0;
        app.Main.Commands.Register(CommandIds.FileClipboardCopy, () =>
        {
            copies++;
            return Task.CompletedTask;
        });
        void PressCopy() => app.Press(Key.C, RawInputModifiers.Meta, PhysicalKey.C, "c");

        // Командная строка.
        app.Press(Key.L, RawInputModifiers.Meta, PhysicalKey.L, "l");
        Assert.Same(app.Find<TextBox>("CommandLineBox"), app.Focused);
        PressCopy();
        Assert.Equal(0, copies);

        // Редактор пути.
        app.Main.Left.BeginPathEdit();
        app.Pump();
        Assert.Same(app.Find<TextBox>("PathEditor"), app.Focused);
        PressCopy();
        Assert.Equal(0, copies);
        app.Press(Key.Escape, physical: PhysicalKey.Escape);

        // Окно вывода команд: его текст и кнопка на его панели (не текстовое поле).
        app.Main.CommandLine.IsOutputVisible = true;
        app.Pump();
        app.Find<TextBox>("OutputText").Focus();
        app.Pump();
        PressCopy();
        // Плоские кнопки фокус не берут; здесь кнопке разрешено, чтобы проверить фокус вне текстового поля и вне списка.
        var clear = app.Find<Button>("ClearButton");
        clear.Focusable = true;
        Assert.True(clear.Focus());
        app.Pump();
        PressCopy();
        Assert.Equal(0, copies);

        // Список файлов: Escape в командной строке возвращает фокус в активную панель.
        app.Press(Key.L, RawInputModifiers.Meta, PhysicalKey.L, "l");
        app.Press(Key.Escape, physical: PhysicalKey.Escape);
        Assert.True(app.FileList(PanelSide.Left).IsKeyboardFocusWithin);
        PressCopy();
        Assert.Equal(1, copies);
    }

    [AvaloniaFact]
    public async Task Path_edit_navigates_on_enter()
    {
        await using var app = await TestApp.StartAsync();
        app.Main.Left.BeginPathEdit();
        app.Pump();
        var editor = app.Find<TextBox>("PathEditor");
        Assert.Equal("/home", editor.Text);

        editor.Text = "/nowhere";
        app.Press(Key.Enter, physical: PhysicalKey.Enter);
        await TestApp.WaitUntil(() => !app.Left.IsLoading && app.Main.Left.HasError);
        Assert.True(app.Main.Left.IsEditingPath);
        Assert.True(editor.IsVisible);
        Assert.Contains("/nowhere", app.Main.Left.StatusLine);
        Assert.Equal("/home", app.Left.CurrentPath.Path);

        editor.Text = "/other";
        app.Press(Key.Enter, physical: PhysicalKey.Enter);
        await TestApp.WaitUntil(() => app.Left.CurrentPath.Path == "/other");
        app.Pump();
        Assert.False(app.Main.Left.IsEditingPath);
        Assert.False(app.Main.Left.HasError);
        Assert.True(app.FileList(PanelSide.Left).IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public async Task Path_edit_escape_cancels()
    {
        await using var app = await TestApp.StartAsync();
        app.Main.Left.BeginPathEdit();
        app.Pump();
        app.Find<TextBox>("PathEditor").Text = "/other";

        app.Press(Key.Escape, physical: PhysicalKey.Escape);

        Assert.False(app.Main.Left.IsEditingPath);
        Assert.Equal("/home", app.Left.CurrentPath.Path);
        Assert.True(app.FileList(PanelSide.Left).IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public async Task Volume_list_updates_on_change_event()
    {
        await using var app = await TestApp.StartAsync();
        await TestApp.WaitUntil(() => app.Main.Volumes.Count == 1);
        var bar = app.PanelView(PanelSide.Left).GetVisualDescendants().OfType<ItemsControl>()
            .Single(c => c.Name == "VolumeButtons");
        app.Pump();
        Assert.Equal(1, bar.ItemCount);

        await app.Volumes.ChangeAsync(
        [
            new VolumeInfo("Macintosh HD", "/", 100, 50, false),
            new VolumeInfo("USB", "/Volumes/USB", 10, 5, true),
        ]);
        await TestApp.WaitUntil(() => app.Main.Volumes.Count == 2);
        app.Pump();

        Assert.Equal(2, bar.ItemCount);
        Assert.Contains("USB", app.Main.Volumes.Select(v => v.Name));
    }

    [AvaloniaFact]
    public async Task FKey_bar_click_executes_command()
    {
        await using var app = await TestApp.StartAsync();
        var f5 = app.Find<FKeyBar>("FKeyBar").GetVisualDescendants().OfType<Button>()
            .Single(b => b.Tag as string == CommandIds.FileCopy);
        Assert.False(app.Main.Commands.CanExecute(CommandIds.FileCopy)); // the cursor is on "..": nothing to copy
        Assert.True(f5.IsEffectivelyEnabled); // the F-key bar stays enabled anyway
        app.Click(f5); // clicking an unavailable command does nothing and throws nothing
        app.Pump();
        Assert.Empty(app.Dialogs.Log);

        var copies = 0;
        app.Main.Commands.Register(CommandIds.FileCopy, () =>
        {
            copies++;
            return Task.CompletedTask;
        });
        app.Main.Commands.RaiseCanExecuteChanged();
        app.Pump();
        Assert.True(f5.IsEffectivelyEnabled);

        app.Click(f5);

        Assert.Equal(1, copies);
    }

    [AvaloniaFact]
    public async Task FKey_bar_lists_F3_to_F8()
    {
        await using var app = await TestApp.StartAsync();

        var buttons = app.Find<FKeyBar>("FKeyBar").GetVisualDescendants().OfType<Button>().ToList();

        Assert.Equal(
            [CommandIds.FileView, CommandIds.FileEdit, CommandIds.FileCopy, CommandIds.FileMove, CommandIds.FileMkdir,
                CommandIds.FileDelete],
            buttons.Select(b => b.Tag as string));
        Assert.Equal(["F3", "F4", "F5", "F6", "F7", "F8"], app.Main.FKeys.Select(k => k.Key));
        Assert.Equal("Copy", app.Main.FKeys[2].Label);
    }

    [AvaloniaFact]
    public async Task Main_menu_shows_the_new_shortcut()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "macOS chords (Cmd); KeyMapWindowsTests and WindowsStartTests cover Windows.");
        await using var app = await TestApp.StartAsync();
        NativeMenuItem Item(string id) =>
            AllItems(NativeMenu.GetMenu(app.Window)!).Single(i => i.CommandParameter as string == id);
        Assert.Equal(new KeyGesture(Key.F5), Item(CommandIds.FileCopy).Gesture);

        app.Main.Settings.Update(app.Main.Settings.Current with
        {
            KeyBindings =
            [
                new KeyBindingOverride(CommandIds.FileCopy, ["Ctrl+Cmd+K"]),
                new KeyBindingOverride(CommandIds.ViewQuickView, []),
            ],
        });
        app.Pump();

        Assert.Equal(new KeyGesture(Key.K, KeyModifiers.Control | KeyModifiers.Meta), Item(CommandIds.FileCopy).Gesture);
        Assert.Null(Item(CommandIds.ViewQuickView).Gesture);
        Assert.Equal(new KeyGesture(Key.F6), Item(CommandIds.FileMove).Gesture);

        // The key itself, pressed in the window, runs the command.
        app.Left.CursorIndex = IndexOf(app.Left, "notes.txt");
        app.Press(Key.K, RawInputModifiers.Control | RawInputModifiers.Meta, PhysicalKey.K);
        await TestApp.WaitUntil(() => app.Dialogs.CopyMoveRequests.Count == 1);
    }

    [AvaloniaFact]
    public async Task New_shortcuts_update_the_same_menu_without_building_another()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "macOS chords (Cmd); KeyMapWindowsTests and WindowsStartTests cover Windows.");
        await using var app = await TestApp.StartAsync();
        var menu = NativeMenu.GetMenu(app.Window)!;
        var items = AllItems(menu).ToList();
        NativeMenuItem Item(string id) => items.Single(i => i.CommandParameter as string == id);

        for (var i = 0; i < 5; i++)
        {
            app.Main.Settings.Update(app.Main.Settings.Current with
            {
                KeyBindings = [new KeyBindingOverride(CommandIds.FileCopy, [$"Ctrl+Cmd+{i}"])],
            });
            app.Pump();
        }

        // One menu, its items still in place: nothing new subscribed to the model.
        Assert.Same(menu, NativeMenu.GetMenu(app.Window));
        Assert.Equal(items, AllItems(NativeMenu.GetMenu(app.Window)!));
        Assert.Equal(new KeyGesture(Key.D4, KeyModifiers.Control | KeyModifiers.Meta), Item(CommandIds.FileCopy).Gesture);
        // Ctrl+Cmd+4 was sort.byDate's; it lost it.
        Assert.Null(Item(CommandIds.SortByDate).Gesture);

        // Back to no overrides: the default map and the default shortcuts again.
        app.Main.Settings.Update(app.Main.Settings.Current with { KeyBindings = [] });
        app.Pump();

        Assert.Equal(KeyMap.Default.Bindings, app.Main.KeyMap.Bindings);
        Assert.Equal(new KeyGesture(Key.F5), Item(CommandIds.FileCopy).Gesture);
        Assert.Equal(new KeyGesture(Key.D4, KeyModifiers.Control | KeyModifiers.Meta), Item(CommandIds.SortByDate).Gesture);
    }

    [AvaloniaFact]
    public async Task Menu_lists_later_commands_disabled_and_shows_shortcuts()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "macOS chords (Cmd); KeyMapWindowsTests and WindowsStartTests cover Windows.");
        await using var app = await TestApp.StartAsync();
        var menu = NativeMenu.GetMenu(app.Window);
        Assert.NotNull(menu);
        var items = AllItems(menu).ToList();

        var copy = items.Single(i => i.CommandParameter as string == CommandIds.FileCopy);
        Assert.False(copy.Command!.CanExecute(copy.CommandParameter));
        copy.Command.Execute(copy.CommandParameter); // does nothing, throws nothing
        Assert.Equal(new KeyGesture(Key.F5), copy.Gesture);

        // Copy is off with the cursor on ".."; so are the commands that need an item.
        foreach (var id in new[]
                 { CommandIds.FileView, CommandIds.FileEdit, CommandIds.ShellReveal, CommandIds.FileProperties })
            Assert.False(items.Single(i => i.CommandParameter as string == id).Command!.CanExecute(id));
        var view = items.Single(i => i.CommandParameter as string == CommandIds.FileView);
        Assert.Equal(new KeyGesture(Key.F3), view.Gesture);
        var quickLook = items.Single(i => i.CommandParameter as string == CommandIds.FileQuickLook);
        Assert.True(quickLook.Command!.CanExecute(quickLook.CommandParameter));

        var refresh = items.Single(i => i.CommandParameter as string == CommandIds.PanelRefresh);
        Assert.True(refresh.Command!.CanExecute(refresh.CommandParameter));
        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Meta), refresh.Gesture);

        // Every command has a menu item, except SSH connect: its button is on the Network toolbar.
        Assert.All(CommandIds.All.Where(id => id != CommandIds.NetConnectSsh), id => Assert.Contains(items, i => i.CommandParameter as string == id));
    }

    [AvaloniaFact]
    public async Task NetMenu_HasNoConnectSshItem()
    {
        await using var app = await TestApp.StartAsync();
        var net = MainMenu.Build(app.Main).Items.OfType<NativeMenuItem>().Single(m => m.Header == "Network");
        var ids = net.Menu!.Items.OfType<NativeMenuItem>().Select(i => i.CommandParameter as string).ToList();

        Assert.DoesNotContain(CommandIds.NetConnectSsh, ids);
        Assert.Superset(
            new HashSet<string?> { CommandIds.NetConnect, CommandIds.NetDisconnect, CommandIds.NetConsole, CommandIds.NetShowConsole },
            ids.ToHashSet());
    }

    [AvaloniaFact]
    public async Task Tools_and_network_menus_list_every_new_command_in_order()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "macOS chords (Cmd); KeyMapWindowsTests and WindowsStartTests cover Windows.");
        await using var app = await TestApp.StartAsync();
        var menus = NativeMenu.GetMenu(app.Window)!.Items.OfType<NativeMenuItem>().ToList();

        Assert.Equal(["File", "Selection", "Go", "Tools", "Network", "View", "Window", "Help"], menus.Select(m => m.Header));

        static string[] Entries(NativeMenuItem menu) => menu.Menu!.Items
            .Select(i => i is NativeMenuItem { CommandParameter: string id } ? id : "-").ToArray();

        Assert.Equal(
        [
            CommandIds.ToolsMultiRename, CommandIds.ToolsUndoRename, "-",
            CommandIds.ToolsCompareDirs, CommandIds.ToolsSyncDirs, CommandIds.ToolsCompareFiles, "-",
            CommandIds.ToolsChecksumCreate, CommandIds.ToolsChecksumVerify, "-",
            CommandIds.ToolsFolderSize, CommandIds.ToolsFolderSizeAll,
        ], Entries(menus[3]));
        Assert.Equal([CommandIds.NetConnect, CommandIds.NetDisconnect, "-", CommandIds.NetConsole,
            CommandIds.NetShowConsole], Entries(menus[4]));
        static List<NativeMenuItem> Commands(NativeMenuItem menu) =>
            menu.Menu!.Items.OfType<NativeMenuItem>().Where(i => i is not NativeMenuItemSeparator).ToList();

        var tools = Commands(menus[3]);
        Assert.Equal(
        [
            "Multi-Rename…", "Undo Last Rename", "Compare Folders", "Synchronize Folders…", "Compare Files…",
            "Create Checksums…", "Verify Checksums", "Folder Size", "All Folder Sizes",
        ], tools.Select(i => i.Header));
        Assert.Equal(["Connect to Server…", "Connect via SSH…", "Disconnect", "SSH Console", "Show SSH Console"],
            Commands(menus[4]).Select(i => i.Header));
        Assert.Equal(new KeyGesture(Key.M, KeyModifiers.Meta), tools[0].Gesture);
        Assert.Null(tools.Single(i => i.CommandParameter as string == CommandIds.ToolsChecksumCreate).Gesture);
    }

    [AvaloniaFact]
    public async Task Menu_view_items_follow_the_view_state()
    {
        await using var app = await TestApp.StartAsync();
        var items = AllItems(NativeMenu.GetMenu(app.Window)!).ToList();
        var sidebar = items.Single(i => i.Header == "Sidebar");
        Assert.False(sidebar.IsChecked);

        sidebar.Command!.Execute(sidebar.CommandParameter);

        Assert.True(app.Main.Workspace.View.Sidebar);
        Assert.True(sidebar.IsChecked);
    }

    [AvaloniaFact]
    public async Task Clicks_move_the_cursor_mark_and_open()
    {
        await using var app = await TestApp.StartAsync();
        app.Main.Workspace.SwitchPanel();
        app.Pump();
        var list = app.FileList(PanelSide.Left);
        var docs = IndexOf(app.Left, "docs");
        var notes = IndexOf(app.Left, "notes.txt");

        app.Click((Control)list.ContainerFromIndex(notes)!);
        Assert.Equal(PanelSide.Left, app.Main.Workspace.ActiveSide);
        Assert.Equal(notes, app.Left.CursorIndex);
        Assert.Equal(0, app.Left.SelectedCount);

        app.Click((Control)list.ContainerFromIndex(notes)!, RawInputModifiers.Meta);
        Assert.True(app.Left.Rows[notes].IsSelected);
        app.Click((Control)list.ContainerFromIndex(notes)!, RawInputModifiers.Meta);
        Assert.False(app.Left.Rows[notes].IsSelected);

        var row = (Control)list.ContainerFromIndex(docs)!;
        var point = app.CenterOf(row);
        app.Window.MouseDown(point, MouseButton.Left);
        app.Window.MouseUp(point, MouseButton.Left);
        app.Window.MouseDown(point, MouseButton.Left);
        app.Window.MouseUp(point, MouseButton.Left);
        await TestApp.WaitUntil(() => app.Left.CurrentPath.Path == "/home/docs");
    }

    [AvaloniaFact]
    public async Task Parent_row_has_an_empty_size_cell()
    {
        await using var app = await TestApp.StartAsync();

        Assert.True(app.Left.Rows[0].IsParentLink);
        Assert.Equal("", app.Left.Rows[0].SizeText);
        Assert.Equal("Folder", app.Left.Rows[IndexOf(app.Left, "docs")].SizeText);
    }

    [AvaloniaFact]
    public async Task Access_denied_shows_the_error_and_the_access_settings_button()
    {
        var fs = TestApp.DefaultFileSystem();
        fs.AddDirectory("/locked");
        fs.FailOn((op, path) => op == "Enumerate" && path.Path == "/locked",
            () => new VfsAccessDeniedException("/locked"));
        await using var app = await TestApp.StartAsync(fs);
        var button = app.PanelView(PanelSide.Left).GetVisualDescendants().OfType<Button>()
            .Single(b => b.Name == "OpenAccessSettings");
        Assert.False(button.IsVisible);

        await app.Left.NavigateToAsync(VfsPath.Local("/locked"));
        app.Pump();

        Assert.Equal(PanelErrorKind.AccessDenied, app.Left.ErrorKind);
        Assert.Equal(app.Left.Error, app.Main.Left.StatusLine);
        Assert.True(button.IsVisible);
        Assert.True(button.IsEffectivelyEnabled);
        Assert.Equal("Open access settings", button.Content);
        app.Click(button);
        Assert.Equal([("settings", "")], app.Shell.Calls);
    }

    [AvaloniaFact]
    public async Task Favorites_command_opens_the_favorites_menu()
    {
        await using var app = await TestApp.StartAsync();
        var requested = 0;
        app.Main.FavoritesMenuRequested += (_, _) => requested++;

        app.Press(Key.D, RawInputModifiers.Meta, PhysicalKey.D, "d");

        Assert.Equal(1, requested);
    }

    [AvaloniaFact]
    public async Task Double_clicking_an_address_saves_and_opens_favorites_in_that_panel()
    {
        await using var app = await TestApp.StartAsync();
        await app.Right.NavigateToAsync(VfsPath.Local("/home/docs"));
        app.Pump();

        var address = app.PanelView(PanelSide.Right).PathRowControl;
        app.Click(address);
        Assert.Null(app.Window.FavoritesMenu);
        app.Click(address);

        Assert.Equal(PanelSide.Right, app.Main.Workspace.ActiveSide);
        var menu = Assert.IsType<MenuFlyout>(app.Window.FavoritesMenu);
        Assert.True(menu.IsOpen);
        Assert.Same(address, menu.Target);
        var add = menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Add Current Folder"));
        add.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        menu.Hide();

        app.Main.Workspace.Save();
        Assert.Equal(["/home/docs"], new JsonStateStore(app.StateDirectory).Load(TestApp.Home).Favorites);

        await app.Right.NavigateToAsync(VfsPath.Local("/"));
        app.Pump();
        app.Click(app.PanelView(PanelSide.Left).PathRowControl);
        app.Click(address);
        app.Click(address);

        menu = Assert.IsType<MenuFlyout>(app.Window.FavoritesMenu);
        Assert.True(menu.IsOpen);
        Assert.Same(address, menu.Target);
        var favorite = menu.Items.OfType<MenuItem>().Single(i => Equals(i.CommandParameter, "/home/docs"));
        favorite.Command!.Execute(favorite.CommandParameter);
        await TestApp.WaitUntil(() => app.Right.CurrentPath == VfsPath.Local("/home/docs"));
        Assert.Equal(VfsPath.Local("/home"), app.Left.CurrentPath);
        menu.Hide();
    }

    [AvaloniaFact]
    public async Task Plus_button_at_the_end_of_the_address_opens_favorites_in_that_panel()
    {
        await using var app = await TestApp.StartAsync();
        app.Pump();

        var view = app.PanelView(PanelSide.Right);
        app.Click(view.FavoritesButtonControl);

        Assert.Equal(PanelSide.Right, app.Main.Workspace.ActiveSide);
        var menu = Assert.IsType<MenuFlyout>(app.Window.FavoritesMenu);
        Assert.True(menu.IsOpen);
        Assert.Same(view.PathRowControl, menu.Target);
        menu.Hide();
    }

    [AvaloniaFact]
    public async Task Favorites_menu_items_do_not_take_the_address_colour()
    {
        await using var app = await TestApp.StartAsync();
        app.Main.Workspace.Favorites.Add("/home/docs");
        app.Pump();

        var view = app.PanelView(PanelSide.Left);
        app.Click(view.FavoritesButtonControl);
        var menu = Assert.IsType<MenuFlyout>(app.Window.FavoritesMenu);
        app.Pump();

        var favorite = menu.Items.OfType<MenuItem>().Single(i => Equals(i.CommandParameter, "/home/docs"));
        var label = Assert.IsType<TextBlock>(favorite.Header);
        var pathLabel = view.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PathLabel");
        Assert.NotEqual(pathLabel.Foreground, label.Foreground);
        menu.Hide();
    }

    [AvaloniaFact]
    public async Task About_command_shows_the_version()
    {
        await using var app = await TestApp.StartAsync();

        await app.Main.ExecuteCommandAsync(CommandIds.AppAbout);
        app.Pump();

        var about = Assert.IsType<AboutDialog>(app.Window.About);
        var version = about.GetVisualDescendants().OfType<SelectableTextBlock>().Single(t => t.Name == "Version");
        Assert.Contains(Tandem.App.Services.AppVersion.Current, version.Text);
        Assert.Matches(@"^\d+\.\d+\.\d+$", Tandem.App.Services.AppVersion.Current);
        about.Close();
        app.Pump();
        Assert.Null(app.Window.About);
    }

    [AvaloniaFact]
    public async Task Command_line_focus_command_focuses_the_command_line()
    {
        await using var app = await TestApp.StartAsync();

        app.Press(Key.L, RawInputModifiers.Meta, PhysicalKey.L, "l");

        Assert.Same(app.Find<TextBox>("CommandLineBox"), app.Focused);
        app.Press(Key.Escape, physical: PhysicalKey.Escape);
        Assert.True(app.FileList(PanelSide.Left).IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public async Task Window_placement_is_restored_and_saved_on_close()
    {
        var state = AppState.Default(TestApp.Home) with
        {
            Language = "en",
            Window = new WindowState(40, 50, 900, 600, Maximized: false, SplitRatio: 0.3),
        };
        await using var app = await TestApp.StartAsync(state: state, show: false);
        var screens = new[] { new PixelRect(0, 0, 1920, 1080) };
        var window = new MainWindow(app.Main, screens);
        window.Show();
        app.Pump();

        Assert.Equal(new PixelPoint(40, 50), window.Position);
        Assert.Equal(900, window.Width);
        Assert.Equal(600, window.Height);
        Assert.Equal(0.3, window.SplitRatio, 2);

        window.Close();
        var saved = new JsonStateStore(app.StateDirectory).Load(TestApp.Home);
        Assert.NotNull(saved.Window);
        Assert.Equal(900, saved.Window.Width);
        Assert.Equal(0.3, saved.Window.SplitRatio, 2);
    }

    [AvaloniaFact]
    public async Task Closing_while_an_operation_runs_asks_first_and_stays_or_stops_and_closes()
    {
        await using var app = await TestApp.StartAsync();
        var window = app.Window!;
        var op = new Tandem.App.Tests.ViewModels.GateOperation();
        _ = app.Main.Services.Operations.Enqueue(op, runImmediately: true);
        await op.Started;
        var closed = false;
        window.Closed += (_, _) => closed = true;

        app.Dialogs.QuitAnswers.Enqueue(false);
        window.Close();
        await TestApp.WaitUntil(() => { app.Pump(); return app.Dialogs.QuitRequests.Count == 1; });
        app.Pump();

        Assert.False(closed);
        Assert.True(window.IsVisible);
        Assert.Equal(Tandem.Core.Operations.OperationState.Running, op.State);

        app.Dialogs.QuitAnswers.Enqueue(true);
        window.Close();
        await TestApp.WaitUntil(() => { app.Pump(); return closed; });

        Assert.Equal([1, 1], app.Dialogs.QuitRequests);
        Assert.Equal(Tandem.Core.Operations.OperationState.Cancelled, (await op.Completion).State);
    }

    [AvaloniaFact]
    public async Task Off_screen_placement_is_centred_with_the_default_size()
    {
        var state = AppState.Default(TestApp.Home) with
        {
            Language = "en",
            Window = new WindowState(5000, 5000, 900, 600, Maximized: false, SplitRatio: 0.3),
        };
        await using var app = await TestApp.StartAsync(state: state, show: false);
        var window = new MainWindow(app.Main, [new PixelRect(0, 0, 1920, 1080)]);
        window.Show();
        app.Pump();

        Assert.Equal(1200, window.Width);
        Assert.Equal(750, window.Height);
        Assert.Equal(WindowStartupLocation.CenterScreen, window.WindowStartupLocation);
        window.Close();
    }

    [AvaloniaFact]
    public async Task File_list_realizes_only_visible_rows_of_a_huge_folder()
    {
        const int count = 100_000;
        var fs = TestApp.DefaultFileSystem();
        for (var i = 0; i < count; i++) fs.AddFile($"/big/file{i:D6}.txt");
        await using var app = await TestApp.StartAsync(fs);

        await app.Left.NavigateToAsync(VfsPath.Local("/big"));
        app.Pump();
        var list = app.FileList(PanelSide.Left);
        Assert.Equal(count + 1, list.ItemCount);
        var realized = list.GetRealizedContainers().Count();
        Assert.InRange(realized, 1, 200);

        app.Left.CursorIndex = count; // the last row
        app.Pump();

        Assert.Equal(count, list.SelectedIndex);
        var last = Assert.IsAssignableFrom<Control>(list.ContainerFromIndex(count));
        var top = last.TranslatePoint(new Point(0, 0), list)!.Value.Y;
        Assert.InRange(top, 0, list.Bounds.Height - last.Bounds.Height);
        Assert.InRange(list.GetRealizedContainers().Count(), 1, 200);
    }

    private static IEnumerable<NativeMenuItem> AllItems(NativeMenu menu)
    {
        foreach (var item in menu.Items.OfType<NativeMenuItem>())
        {
            yield return item;
            if (item.Menu is { } sub)
                foreach (var child in AllItems(sub))
                    yield return child;
        }
    }
}
