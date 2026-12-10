using Tandem.App.Commands;
using Tandem.App.Resources;
using Tandem.App.Services;
using Tandem.Core.Vfs;
using Tandem.Core.Vfs.Local;

namespace Tandem.App.ViewModels;

/// <summary>
/// Файлы через системный буфер: «Копировать в буфер» (Cmd+C), «Вырезать» (Cmd+X), «Вставить» (Cmd+V). Копируются и
/// вырезаются выделенные элементы, иначе элемент под курсором (".." — никогда), и только в панели на локальном диске.
/// Вставка идёт в папку активной панели (любого провайдера, куда можно писать) через очередь операций, без окна
/// «Копировать/Перенести»; вырезанное переносится, после переноса буфер очищается. Вырезанные строки приглушены, пока
/// буфер держит эти файлы. Ctrl+X ничего не удаляет: перенос происходит только при вставке.
/// </summary>
/// <remarks>Только UI-поток. Без буфера (<see cref="AppServices.FileClipboard"/> null) команды выключены. Когда
/// клавиши доходят до этих команд, решает главное окно: только при фокусе в списке файлов.</remarks>
public sealed class ClipboardCommands
{
    private readonly WorkspaceViewModel _workspace;
    private readonly IFileClipboard? _clipboard;
    private readonly FileCommands _files;
    private readonly ProviderRegistry _providers;
    private readonly ErrorLog _log;

    public ClipboardCommands(WorkspaceViewModel workspace, IFileClipboard? clipboard, FileCommands files,
        ProviderRegistry providers, CommandRegistry commands, ErrorLog log)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _clipboard = clipboard;
        _files = files ?? throw new ArgumentNullException(nameof(files));
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        ArgumentNullException.ThrowIfNull(commands);

        commands.Register(CommandIds.FileClipboardCopy, () => PutAsync(cut: false), CanPut);
        commands.Register(CommandIds.FileClipboardCut, () => PutAsync(cut: true), CanPut);
        commands.Register(CommandIds.FileClipboardPaste, PasteAsync, () =>
            _clipboard is not null && Active is { Error: null } panel && _files.CanWriteTo(panel.CurrentPath));
    }

    private PanelViewModel? Active => _workspace.IsLoaded ? _workspace.ActivePanel : null;

    /// <summary>Каждая вкладка обеих сторон: приглушение вырезанного видно везде, где показана та же папка.</summary>
    private IEnumerable<PanelViewModel> AllPanels =>
        _workspace.Left.Tabs.Concat(_workspace.Right.Tabs).Select(t => t.Panel).Distinct();

    /// <summary>
    /// Перечитывает буфер и приглушает в панелях вырезанное, если буфер всё ещё держит метку «вырезано»; иначе снимает
    /// приглушение. Для активации главного окна: буфер мог смениться в другом приложении. Сбой чтения буфера только
    /// пишется в журнал.
    /// </summary>
    public async Task RefreshCutMarksAsync()
    {
        if (_clipboard is null || !_workspace.IsLoaded) return;
        try
        {
            var files = await _clipboard.GetFilesAsync();
            IReadOnlySet<VfsPath> cut = files is { Cut: true } && DropHandler.Sources(files.Paths) is { } paths
                ? paths.ToHashSet()
                : new HashSet<VfsPath>();
            foreach (var panel in AllPanels) panel.SetCutPaths(cut);
        }
        catch (Exception e)
        {
            _log.Write(e, "clipboard");
        }
    }

    private bool CanPut() =>
        _clipboard is not null && Active is { } panel && ShellCommands.IsLocal(panel) &&
        (panel.SelectedCount > 0 || panel.CursorRow is { IsParentLink: false });

    /// <summary>Кладёт цели активной панели в буфер; вырезанные строки приглушаются, скопированные снимают прежнее
    /// приглушение (буфер теперь держит другое).</summary>
    private async Task PutAsync(bool cut)
    {
        if (!CanPut() || Active is not { } panel || panel.GetOperationTargets() is not { Count: > 0 } targets) return;
        if (!await _clipboard!.SetFilesAsync(targets.Select(t => t.Path.ToOsPath()).ToArray(), cut))
        {
            panel.ShowNotice(Loc.Get("FileClipboard_Failed"));
            return;
        }
        IReadOnlySet<VfsPath> marked = cut ? targets.Select(t => t.Path).ToHashSet() : new HashSet<VfsPath>();
        foreach (var each in AllPanels) each.SetCutPaths(marked);
    }

    /// <summary>
    /// Вставляет файлы из буфера в папку активной панели. Нет файлов (текст, картинка) — ничего не происходит; файлов
    /// больше нет — сообщение в строке состояния; вырезанное, которое уже лежит в этой папке, остаётся на месте.
    /// Отказы <see cref="FileCommands.PasteAsync"/> (папка в саму себя и т. п.) — тоже без последствий.
    /// </summary>
    private async Task PasteAsync()
    {
        if (_clipboard is null || Active is not { } panel) return;
        var destination = panel.CurrentPath;
        if (await _clipboard.GetFilesAsync() is not { } files || DropHandler.Sources(files.Paths) is not { } sources)
            return;

        // Файлы могли удалить или уже перенести: вставляются только те, что есть.
        var local = _providers.For(sources[0]);
        var existing = new List<VfsPath>();
        foreach (var source in sources)
        {
            try
            {
                if (await Task.Run(() => local.GetEntryAsync(source, CancellationToken.None)) is not null)
                    existing.Add(source);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // недоступный путь — как отсутствующий
            }
        }
        if (existing.Count == 0)
        {
            panel.ShowNotice(Loc.Get("Paste_Missing"));
            return;
        }
        if (files.Cut && existing.All(s => s.Parent == destination)) return;
        if (!await _files.PasteAsync(existing, destination, files.Cut) || !files.Cut) return;

        // Вторая вставка не должна искать перенесённые файлы.
        await _clipboard.ClearAsync();
        IReadOnlySet<VfsPath> none = new HashSet<VfsPath>();
        foreach (var each in AllPanels) each.SetCutPaths(none);
    }
}
