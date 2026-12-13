using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Tandem.App.Resources;
using Tandem.App.Services;
using Tandem.App.ViewModels.Dialogs;
using Tandem.Core.Operations;
using Tandem.Core.Vfs;

namespace Tandem.App.Views.Dialogs;

/// <summary>The destination exists: both files' size and date, the choices and "apply to all". Closing the window
/// any other way cancels the operation.</summary>
public sealed class ConflictDialog : DialogWindow
{
    /// <param name="compare">When given, opens the comparison of the two files (the source, the existing file) modal
    /// to this dialog.</param>
    public ConflictDialog(ConflictDialogViewModel vm, Func<FileEntry, FileEntry, Window, Task>? compare = null)
        : base(vm.Title)
    {
        Compare = compare;
        var all = new CheckBox { Name = "ApplyToAll", Content = Loc.Get("Conflict_ApplyToAll") };
        all.IsCheckedChanged += (_, _) => vm.ApplyToAll = all.IsChecked == true;
        var buttons = vm.Actions.Select(action =>
        {
            var button = MakeButton(Loc.Enum(action), isDefault: action == vm.DefaultAction,
                isCancel: action == ConflictAction.Cancel, name: action.ToString(),
                danger: action is ConflictAction.Overwrite or ConflictAction.OverwriteOlder);
            button.Click += (_, _) => Close(vm.Decide(action));
            return button;
        }).ToList();
        if (compare is not null && vm.Source.Kind == EntryKind.File && vm.Existing.Kind == EntryKind.File)
        {
            var compareButton = MakeButton(Loc.Get("Compare_ConflictButton"), name: "CompareFiles");
            compareButton.Click += async (_, _) =>
            {
                compareButton.IsEnabled = false;
                try { await compare(vm.Source, vm.Existing, this); }
                finally { compareButton.IsEnabled = true; }
            };
            buttons.Insert(0, compareButton);
        }
        // Два ряда кнопок: сверху — сравнение и перезапись, снизу — «Применить ко всем», «Отмена», «Переименовать»
        // и «Пропустить» (по умолчанию, крайняя справа). В один ряд шесть кнопок не помещаются в ширину окна.
        string[] topNames = ["CompareFiles", nameof(ConflictAction.Overwrite), nameof(ConflictAction.OverwriteOlder)];
        var topRow = new WrapPanel
        {
            ItemSpacing = 8,
            LineSpacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 4, 0, 0),
        };
        foreach (var button in buttons.Where(b => topNames.Contains(b.Name))) topRow.Children.Add(button);
        var bottom = buttons.Where(b => !topNames.Contains(b.Name))
            .OrderBy(b => b.IsCancel ? 0 : b.IsDefault ? 2 : 1).ToArray();
        SetContent(buttons.Single(b => b.IsDefault),
            [Text(vm.Message), Text(vm.SourceDetails, secondary: true), Text(vm.ExistingDetails, secondary: true),
                topRow],
            all, bottom);
    }

    /// <summary>The comparison this dialog was given (<see cref="IDialogService.CompareFiles"/>), or null.</summary>
    public Func<FileEntry, FileEntry, Window, Task>? Compare { get; }
}
