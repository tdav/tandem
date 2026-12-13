using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Tandem.Core.Settings;
using Tandem.Core.Themes;

namespace Tandem.App.ViewModels;

/// <summary>
/// How one panel's file list is laid out: the font size, the (fixed) row height and the columns after "Name". The
/// column headers and every row use the same grid: cell 0 is "Name", taking the rest of the width; cells 1 to 4 hold
/// the other columns in the order of <see cref="Columns"/>, a hidden column with width 0 (and its cells hidden).
/// </summary>
/// <remarks>UI thread only. Starts with <see cref="AppSettings.DefaultColumns"/> and the default sizes.</remarks>
public sealed partial class ListLayoutViewModel : ObservableObject
{
    private static readonly ColumnId[] AllColumns = Enum.GetValues<ColumnId>();
    private static readonly IReadOnlyDictionary<ColumnId, double> DefaultWidths =
        AppSettings.DefaultColumns.ToDictionary(c => c.Column, c => c.Width);
    private double _fontSize;
    private double _rowHeight;
    private double _availableWidth = double.PositiveInfinity;
    private enum PaneWidth { Full, Compact, NoDate, NameOnly }
    private PaneWidth _width;

    public ListLayoutViewModel() => Apply(AppSettings.DefaultColumns, AppSettings.DefaultFontSize,
        AppSettings.DefaultRowHeight);

    [ObservableProperty]
    public partial double FontSize { get; private set; }

    [ObservableProperty]
    public partial double DataFontSize { get; private set; }

    public bool IsCompact => _width != PaneWidth.Full;

    [ObservableProperty]
    public partial double RowHeight { get; private set; }

    /// <summary>Every column but "Name", once each, in the order shown.</summary>
    public IReadOnlyList<ColumnSetting> Columns { get; private set; } = [];

    [ObservableProperty] public partial int ExtensionCell { get; private set; }
    [ObservableProperty] public partial int SizeCell { get; private set; }
    [ObservableProperty] public partial int ModifiedCell { get; private set; }
    [ObservableProperty] public partial int ModeCell { get; private set; }

    [ObservableProperty] public partial bool ExtensionVisible { get; private set; }
    [ObservableProperty] public partial bool SizeVisible { get; private set; }
    [ObservableProperty] public partial bool ModifiedVisible { get; private set; }
    [ObservableProperty] public partial bool ModeVisible { get; private set; }

    [ObservableProperty] public partial GridLength Cell1Width { get; private set; }
    [ObservableProperty] public partial GridLength Cell2Width { get; private set; }
    [ObservableProperty] public partial GridLength Cell3Width { get; private set; }
    [ObservableProperty] public partial GridLength Cell4Width { get; private set; }

    /// <summary>Raised once at the end of a layout change that changed the cells (their order, widths or
    /// visibility), when every cell property already holds the new layout. The view follows this one notification,
    /// not the property changes one by one.</summary>
    public event EventHandler? ColumnsChanged;

    /// <summary>Takes the layout of the settings (already normalized: <paramref name="columns"/> holds every column
    /// once); raises PropertyChanged only for what changed.</summary>
    public void Apply(IReadOnlyList<ColumnSetting> columns, double fontSize, double rowHeight)
    {
        ArgumentNullException.ThrowIfNull(columns);
        if (columns.Count != AllColumns.Length || AllColumns.Any(id => columns.Count(c => c?.Column == id) != 1))
            throw new ArgumentException("Every column must be listed once.", nameof(columns));

        _fontSize = fontSize;
        _rowHeight = rowHeight;
        UpdateTypography();
        if (Columns.SequenceEqual(columns)) return;
        Columns = columns.ToArray();
        OnPropertyChanged(nameof(Columns));

        int CellOf(ColumnId id) => 1 + Columns.ToList().FindIndex(c => c.Column == id);
        ExtensionCell = CellOf(ColumnId.Extension);
        SizeCell = CellOf(ColumnId.Size);
        ModifiedCell = CellOf(ColumnId.Modified);
        ModeCell = CellOf(ColumnId.Mode);
        UpdateCells(columnsChanged: true);
    }

    // Follow the individual pane, including splitter drags and the optional sidebar. Narrowing it does not
    // change the user's saved columns. Collapse date and size last so the filename always has room.
    public void SetAvailableWidth(double width)
    {
        if (width <= 0 || width == _availableWidth) return;
        _availableWidth = width;
        UpdateCells(columnsChanged: false);
    }

    private void UpdateTypography()
    {
        // Only default dimensions follow the compact density. Older saved heights such as 22 stay exact.
        var design = BuiltInThemes.SwissBlue;
        var useDefault = _fontSize == AppSettings.DefaultFontSize;
        FontSize = useDefault ? design.TextStyles[IsCompact ? "caption" : "item"].FontSize : _fontSize;
        DataFontSize = useDefault ? design.TextStyles["data"].FontSize : _fontSize;
        RowHeight = IsCompact && _rowHeight == AppSettings.DefaultRowHeight
            ? Math.Max(design.Sizes["compactRow"], FontSize + AppSettings.RowPadding)
            : _rowHeight;
    }

    private void UpdateCells(bool columnsChanged)
    {
        // Preserve custom widths. If they would crowd out the name, collapse the date or size sooner.
        static double CompactWidth(ColumnSetting column, double compact) =>
            !column.Visible ? 0 : column.Width == DefaultWidths[column.Column] ? compact : column.Width;
        var size = CompactWidth(Columns[SizeCell - 1], 77);
        var date = CompactWidth(Columns[ModifiedCell - 1], 65);
        var next = _availableWidth switch
        {
            >= 478 => PaneWidth.Full, // Half of a 960 DIP window with the 4 DIP splitter.
            var w when w < Math.Max(180, 100 + size) => PaneWidth.NameOnly,
            var w when w < Math.Max(260, 100 + size + date) => PaneWidth.NoDate,
            _ => PaneWidth.Compact,
        };
        if (!columnsChanged && _width == next) return;
        var wasCompact = IsCompact;
        _width = next;
        if (IsCompact != wasCompact)
        {
            OnPropertyChanged(nameof(IsCompact));
            UpdateTypography();
        }

        ExtensionVisible = !IsCompact && Columns[ExtensionCell - 1].Visible;
        ModeVisible = !IsCompact && Columns[ModeCell - 1].Visible;
        SizeVisible = _width != PaneWidth.NameOnly && Columns[SizeCell - 1].Visible;
        ModifiedVisible = _width is PaneWidth.Full or PaneWidth.Compact && Columns[ModifiedCell - 1].Visible;

        GridLength WidthOf(int index)
        {
            var column = Columns[index];
            double width = column.Column switch
            {
                ColumnId.Extension when ExtensionVisible => column.Width,
                ColumnId.Size when SizeVisible => IsCompact ? size : column.Width,
                ColumnId.Modified when ModifiedVisible => IsCompact ? date : column.Width,
                ColumnId.Mode when ModeVisible => column.Width,
                _ => 0
            };
            return new GridLength(width);
        }

        Cell1Width = WidthOf(0);
        Cell2Width = WidthOf(1);
        Cell3Width = WidthOf(2);
        Cell4Width = WidthOf(3);
        ColumnsChanged?.Invoke(this, EventArgs.Empty);
    }
}
