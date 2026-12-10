using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using Tandem.App.Commands;
using Tandem.App.Resources;
using Tandem.App.ViewModels;
using Tandem.Core.Listing;
using Tandem.Core.Settings;

namespace Tandem.App.Views;

/// <summary>
/// The application's native menus: the application menu, and the window's File, Selection, Go, Tools, Network, View, Window, Help. Every command has an item (one registered by a
/// later part of the app shows disabled until then), labelled from <c>Menu_&lt;id&gt;</c> and showing its first
/// chord from the key map.
/// </summary>
public static class MainMenu
{
    private static readonly string[] FileCommands =
    [
        CommandIds.FileView, CommandIds.FileEdit, CommandIds.FileCopy, CommandIds.FileMove, CommandIds.FileMkdir,
        CommandIds.FileRename, CommandIds.FileDelete, CommandIds.FileDeletePermanent, "-",
        CommandIds.FileClipboardCopy, CommandIds.FileClipboardCut, CommandIds.FileClipboardPaste, "-",
        CommandIds.FileQuickLook, CommandIds.FileProperties, "-",
        CommandIds.ShellReveal, CommandIds.ShellOpenTerminal, CommandIds.ShellOpenWith, CommandIds.FileCopyPath, "-",
        CommandIds.SearchFiles, "-",
        CommandIds.ArchivePack, CommandIds.ArchiveUnpack,
    ];

    private static readonly string[] SelectionCommands =
    [
        CommandIds.SelectToggleDown, CommandIds.SelectAll, CommandIds.SelectInvert, "-",
        CommandIds.SelectByMask, CommandIds.UnselectByMask,
    ];

    private static readonly string[] GoCommands =
    [
        CommandIds.NavUp, CommandIds.NavEnter, CommandIds.NavBack, CommandIds.NavForward, CommandIds.PathEdit,
        CommandIds.FavoritesShow, "-",
        CommandIds.PanelSwitch, CommandIds.PanelSwap, CommandIds.PanelMirror, CommandIds.PanelRefresh, "-",
        CommandIds.CmdlineFocus, CommandIds.CmdlineInsertName, CommandIds.CmdlineInsertPath, CommandIds.CmdlineInsertFolder,
    ];

    private static readonly string[] ToolsCommands =
    [
        CommandIds.ToolsMultiRename, CommandIds.ToolsUndoRename, "-",
        CommandIds.ToolsCompareDirs, CommandIds.ToolsSyncDirs, CommandIds.ToolsCompareFiles, "-",
        CommandIds.ToolsChecksumCreate, CommandIds.ToolsChecksumVerify, "-",
        CommandIds.ToolsFolderSize, CommandIds.ToolsFolderSizeAll,
    ];

    private static readonly string[] NetCommands =
    [
        CommandIds.NetConnect, CommandIds.NetDisconnect, "-",
        CommandIds.NetConsole, CommandIds.NetShowConsole,
    ];

    private static readonly string[] WindowCommands =
    [
        CommandIds.TabNew, CommandIds.TabDuplicate, CommandIds.TabClose, CommandIds.TabCloseOthers, "-",
        CommandIds.TabTogglePin, "-",
        CommandIds.TabNext, CommandIds.TabPrev,
    ];

    /// <summary>The resource key of a command's menu label: "Menu_" and the id with '.' as '_'.</summary>
    public static string LabelKey(string commandId) => "Menu_" + commandId.Replace('.', '_');

    /// <summary>The application menu ("Tandem", the leftmost one), for <see cref="NativeMenu.SetMenu"/> on the
    /// application: "About Tandem" and the settings item; the system adds the rest (Hide, Quit, ...).</summary>
    public static NativeMenu BuildApplicationMenu(MainViewModel main)
    {
        ArgumentNullException.ThrowIfNull(main);
        var menu = new NativeMenu();
        menu.Items.Add(CommandItem(main, CommandIds.AppAbout));
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(CommandItem(main, CommandIds.AppSettings));
        return menu;
    }

    public static NativeMenu Build(MainViewModel main)
    {
        ArgumentNullException.ThrowIfNull(main);
        var menu = new NativeMenu();
        // Windows has no application menu: its one item, Settings, ends the File menu.
        var fileItems = Commands(main, FileCommands);
        if (OperatingSystem.IsWindows())
            fileItems = [.. fileItems, new NativeMenuItemSeparator(), CommandItem(main, CommandIds.AppSettings)];
        menu.Items.Add(Submenu("Menu_File", fileItems));
        menu.Items.Add(Submenu("Menu_Selection", Commands(main, SelectionCommands)));
        menu.Items.Add(Submenu("Menu_Go", Commands(main, GoCommands)));
        menu.Items.Add(Submenu("Menu_Tools", Commands(main, ToolsCommands)));
        menu.Items.Add(Submenu("Menu_Net", Commands(main, NetCommands)));
        menu.Items.Add(Submenu("Menu_View", ViewItems(main)));
        menu.Items.Add(Submenu("Menu_Window", WindowItems(main)));
        menu.Items.Add(Submenu("Menu_Help", [CommandItem(main, CommandIds.AppAbout)]));
        return menu;
    }

    /// <summary>The tab commands; the pin item reads "Unpin Tab" while the active tab is pinned.</summary>
    private static IEnumerable<NativeMenuItemBase> WindowItems(MainViewModel main)
    {
        var items = Commands(main, WindowCommands).ToList();
        var pin = items.OfType<NativeMenuItem>().Single(i => i.CommandParameter as string == CommandIds.TabTogglePin);

        void Update() => pin.Header = Loc.Get(main.Workspace.IsLoaded && main.ActiveSide.Tabs.Active.IsPinned
            ? "Menu_UnpinTab"
            : LabelKey(CommandIds.TabTogglePin));

        Update();
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.ActiveSide)) Update();
        };
        // Raised for the active tab changing (swaps included) and for a tab's pin.
        main.Workspace.Left.StateChanged += (_, _) => Update();
        main.Workspace.Right.StateChanged += (_, _) => Update();
        return items;
    }

    private static NativeMenuItem Submenu(string labelKey, IEnumerable<NativeMenuItemBase> items)
    {
        var submenu = new NativeMenu();
        foreach (var item in items) submenu.Items.Add(item);
        return new NativeMenuItem(Loc.Get(labelKey)) { Menu = submenu };
    }

    private static IEnumerable<NativeMenuItemBase> Commands(MainViewModel main, IEnumerable<string> ids) =>
        ids.Select(id => id == "-" ? new NativeMenuItemSeparator() : (NativeMenuItemBase)CommandItem(main, id));

    private static NativeMenuItem CommandItem(MainViewModel main, string id)
    {
        var item = new NativeMenuItem(Loc.Get(LabelKey(id)))
        {
            Command = main.RunCommand,
            CommandParameter = id,
        };
        SetGesture(item, main.KeyMap, id);
        return item;
    }

    /// <summary>Gives every command item of <paramref name="menu"/> (submenus included) its first chord in
    /// <paramref name="keyMap"/>, or none. The items stay as they are otherwise, so nothing is built or subscribed
    /// again when the key map changes.</summary>
    public static void ApplyShortcuts(NativeMenu menu, KeyMap keyMap)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(keyMap);
        foreach (var item in menu.Items.OfType<NativeMenuItem>())
        {
            if (item.CommandParameter is string id) SetGesture(item, keyMap, id);
            if (item.Menu is { } submenu) ApplyShortcuts(submenu, keyMap);
        }
    }

    private static void SetGesture(NativeMenuItem item, KeyMap keyMap, string id) =>
        item.Gesture = keyMap.ChordsFor(id) is [var chord, ..] ? new KeyGesture(chord.Key, chord.Modifiers) : null;

    private static IEnumerable<NativeMenuItemBase> ViewItems(MainViewModel main)
    {
        var workspace = main.Workspace;
        var sidebar = Toggle("Menu_Sidebar", main.ToggleSidebar);
        var buttonBar = Toggle("Menu_ButtonBar", main.ToggleButtonBar);
        var volumeBars = Toggle("Menu_VolumeBars", main.ToggleVolumeBars);
        var commandLine = Toggle("Menu_CommandLine", main.ToggleCommandLine);
        var fkeyBar = Toggle("Menu_FKeyBar", main.ToggleFKeyBar);
        var hidden = CommandItem(main, CommandIds.ViewToggleHidden);
        hidden.ToggleType = MenuItemToggleType.CheckBox;
        var quickView = CommandItem(main, CommandIds.ViewQuickView);
        quickView.ToggleType = MenuItemToggleType.CheckBox;
        // The active panel's list mode.
        var brief = CommandItem(main, CommandIds.ViewBrief);
        brief.ToggleType = MenuItemToggleType.Radio;
        var full = CommandItem(main, CommandIds.ViewFull);
        full.ToggleType = MenuItemToggleType.Radio;

        (string? Code, NativeMenuItem Item)[] languages =
        [
            (null, Radio("Menu_LanguageSystem", () => main.SetLanguage(null))),
            ("ru", Radio("Menu_LanguageRussian", () => main.SetLanguage("ru"))),
            ("en", Radio("Menu_LanguageEnglish", () => main.SetLanguage("en"))),
        ];
        var languageMenu = new NativeMenu();
        foreach (var (_, item) in languages) languageMenu.Items.Add(item);
        (ThemeChoice Theme, NativeMenuItem Item)[] themes =
        [
            (ThemeChoice.System, Radio("Menu_ThemeSystem", () => main.SetTheme(ThemeChoice.System))),
            (ThemeChoice.Light, Radio("Menu_ThemeLight", () => main.SetTheme(ThemeChoice.Light))),
            (ThemeChoice.Dark, Radio("Menu_ThemeDark", () => main.SetTheme(ThemeChoice.Dark))),
        ];
        var themeMenu = new NativeMenu();
        foreach (var (_, item) in themes) themeMenu.Items.Add(item);
        themeMenu.Items.Add(new NativeMenuItemSeparator());
        AddThemeFiles(main, themeMenu);

        void Update()
        {
            var view = workspace.View;
            sidebar.IsChecked = view.Sidebar;
            buttonBar.IsChecked = view.ButtonBar;
            volumeBars.IsChecked = view.VolumeBars;
            commandLine.IsChecked = view.CommandLine;
            fkeyBar.IsChecked = view.FKeyBar;
            hidden.IsChecked = workspace.ShowHidden;
            quickView.IsChecked = main.QuickView.IsOpen;
            brief.IsChecked = main.ActiveSide.IsBrief;
            full.IsChecked = !main.ActiveSide.IsBrief;
            foreach (var (code, item) in languages) item.IsChecked = workspace.Language == code;
            foreach (var (theme, item) in themes) item.IsChecked = main.Theme == theme;
        }

        Update();
        workspace.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(WorkspaceViewModel.View) or nameof(WorkspaceViewModel.ShowHidden)
                or nameof(WorkspaceViewModel.Language) or nameof(WorkspaceViewModel.ActiveSide)) Update();
        };
        main.QuickView.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModels.Viewing.QuickViewViewModel.IsOpen)) Update();
        };
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Theme)) Update();
        };

        return
        [
            sidebar, buttonBar, volumeBars, commandLine, fkeyBar, new NativeMenuItemSeparator(), hidden,
            new NativeMenuItemSeparator(), brief, full,
            new NativeMenuItemSeparator(), quickView,
            new NativeMenuItemSeparator(),
            Submenu("Menu_Sort", SortItems(main)),
            new NativeMenuItemSeparator(),
            new NativeMenuItem(Loc.Get("Menu_Theme")) { Menu = themeMenu },
            new NativeMenuItem(Loc.Get("Menu_Language")) { Menu = languageMenu },
            new NativeMenuItemSeparator(),
            CommandItem(main, CommandIds.AppSettings),
        ];
    }

    /// <summary>The submenus to fill again each time they open, with what fills them (see <see cref="Opening"/>).
    /// </summary>
    private static readonly ConditionalWeakTable<NativeMenu, Action> Refills = new();

    /// <summary>Tells <paramref name="menu"/> it is opening, so a submenu read from disk (the theme files) is filled
    /// anew. macOS raises <see cref="NativeMenu.Opening"/> itself; the Windows menu bar does not, and its window calls
    /// this from <see cref="MenuItem.SubmenuOpenedEvent"/>.</summary>
    public static void Opening(NativeMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (Refills.TryGetValue(menu, out var refill)) refill();
    }

    /// <summary>Appends to <paramref name="menu"/> the themes of <see cref="ThemeMenuModel"/>: the built-in one and the
    /// files of the themes folder, the chosen one checked, a broken file disabled with its error as the tool tip. They
    /// are read again whenever the menu opens, so a file dropped into the folder shows without a restart; choosing one
    /// saves it, and the main view model applies it.</summary>
    private static void AddThemeFiles(MainViewModel main, NativeMenu menu)
    {
        var model = new ThemeMenuModel(main.Settings);
        var first = menu.Items.Count;
        var items = new List<(string Id, NativeMenuItem Item)>();

        void Fill()
        {
            while (menu.Items.Count > first) menu.Items.RemoveAt(menu.Items.Count - 1);
            items.Clear();
            foreach (var entry in model.Entries())
            {
                var id = entry.Id;
                var enabled = entry.IsEnabled;
                // A check box, not a radio: the Windows menu would group it with the light and dark radios above.
                // The item takes its enabled state from the command's CanExecute.
                var item = new NativeMenuItem(entry.Label)
                {
                    ToggleType = MenuItemToggleType.CheckBox,
                    IsChecked = entry.IsSelected,
                    ToolTip = entry.Error,
                    Command = new RelayCommand(() =>
                    {
                        model.Choose(id);
                        Check();
                    }, () => enabled),
                };
                items.Add((id, item));
                menu.Items.Add(item);
            }
        }

        // The menu's own toggling of a clicked item is put right, and a choice made in the settings window shown.
        void Check()
        {
            foreach (var (id, item) in items) item.IsChecked = item.IsEnabled && model.IsChosen(id);
        }

        Fill();
        Refills.AddOrUpdate(menu, Fill);
        menu.Opening += (_, _) => Fill();
        main.Settings.Changed += (_, _) => Check();
    }

    /// <summary>The sort commands of the active panel: its column checked, and "Reversed" checked while it sorts
    /// the other way round.</summary>
    private static IEnumerable<NativeMenuItemBase> SortItems(MainViewModel main)
    {
        (SortColumn Column, NativeMenuItem Item)[] columns =
        [
            (SortColumn.Name, CommandItem(main, CommandIds.SortByName)),
            (SortColumn.Extension, CommandItem(main, CommandIds.SortByExtension)),
            (SortColumn.Size, CommandItem(main, CommandIds.SortBySize)),
            (SortColumn.Modified, CommandItem(main, CommandIds.SortByDate)),
            (SortColumn.Mode, CommandItem(main, CommandIds.SortByMode)),
        ];
        foreach (var (_, item) in columns) item.ToggleType = MenuItemToggleType.Radio;
        var reverse = CommandItem(main, CommandIds.SortReverse);
        reverse.ToggleType = MenuItemToggleType.CheckBox;

        void Update()
        {
            var sort = main.ActiveSide.Panel?.Sort;
            foreach (var (column, item) in columns) item.IsChecked = sort?.Column == column;
            reverse.IsChecked = sort?.Descending == true;
        }

        Update();
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.ActiveSide)) Update();
        };
        foreach (var side in new[] { main.Left, main.Right })
            side.PropertyChanged += (_, e) =>
            {
                // A side raises its sort marks when its panel's sort changes or another tab's panel is shown.
                if (e.PropertyName is nameof(SideViewModel.Panel) or nameof(SideViewModel.NameSortMark)) Update();
            };

        return [.. columns.Select(c => c.Item), new NativeMenuItemSeparator(), reverse];
    }

    private static NativeMenuItem Toggle(string labelKey, Action toggle) => new(Loc.Get(labelKey))
    {
        ToggleType = MenuItemToggleType.CheckBox,
        Command = new RelayCommand(toggle),
    };

    private static NativeMenuItem Radio(string labelKey, Action choose) => new(Loc.Get(labelKey))
    {
        ToggleType = MenuItemToggleType.Radio,
        Command = new RelayCommand(choose),
    };
}
