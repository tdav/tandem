using Avalonia.Controls;
using Tandem.App.ViewModels;
using Tandem.Core.Settings;

namespace Tandem.App.Tests.ViewModels;

public class ListLayoutTests
{
    [Fact]
    public void Layout_maps_columns_to_cells_in_order_and_hides_with_zero_width()
    {
        var layout = new ListLayoutViewModel();
        var changed = new List<string?>();
        layout.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        layout.Apply([
            new ColumnSetting(ColumnId.Size, true, 90),
            new ColumnSetting(ColumnId.Mode, false, 70),
            new ColumnSetting(ColumnId.Extension, true, 50),
            new ColumnSetting(ColumnId.Modified, true, 130),
        ], fontSize: 16, rowHeight: 28);

        Assert.Equal(1, layout.SizeCell);
        Assert.Equal(2, layout.ModeCell);
        Assert.Equal(3, layout.ExtensionCell);
        Assert.Equal(4, layout.ModifiedCell);
        Assert.Equal(new GridLength(90), layout.Cell1Width);
        Assert.Equal(new GridLength(0), layout.Cell2Width);
        Assert.Equal(new GridLength(50), layout.Cell3Width);
        Assert.Equal(new GridLength(130), layout.Cell4Width);
        Assert.True(layout.SizeVisible);
        Assert.False(layout.ModeVisible);
        Assert.Equal(16, layout.FontSize);
        Assert.Equal(28, layout.RowHeight);
        Assert.Equal([ColumnId.Size, ColumnId.Mode, ColumnId.Extension, ColumnId.Modified],
            layout.Columns.Select(c => c.Column));
        Assert.Contains(nameof(ListLayoutViewModel.SizeCell), changed);
        Assert.Contains(nameof(ListLayoutViewModel.Cell2Width), changed);
        Assert.Contains(nameof(ListLayoutViewModel.RowHeight), changed);
    }

    [Fact]
    public void New_layout_shows_the_default_columns_and_sizes()
    {
        var layout = new ListLayoutViewModel();

        Assert.Equal(AppSettings.DefaultColumns, layout.Columns);
        Assert.Equal((1, 2, 3, 4), (layout.ExtensionCell, layout.SizeCell, layout.ModifiedCell, layout.ModeCell));
        Assert.Equal(new GridLength(53), layout.Cell1Width);
        Assert.Equal(AppSettings.DefaultFontSize, layout.FontSize);
        Assert.Equal(12, layout.DataFontSize);
        Assert.Equal(26, layout.RowHeight);
    }

    [Fact]
    public void Saved_legacy_dimensions_are_preserved_even_after_resizing()
    {
        var layout = new ListLayoutViewModel();
        layout.Apply([
            new ColumnSetting(ColumnId.Extension, true, 56),
            new ColumnSetting(ColumnId.Size, true, 84),
            new ColumnSetting(ColumnId.Modified, true, 124),
            new ColumnSetting(ColumnId.Mode, true, 84),
        ], fontSize: 14, rowHeight: 22);

        foreach (var width in new[] { 318, 600 })
        {
            layout.SetAvailableWidth(width);
            Assert.Equal(22, layout.RowHeight);
            Assert.Equal(new GridLength(84), layout.Cell2Width);
            Assert.Equal(new GridLength(124), layout.Cell3Width);
        }
        Assert.Equal(new GridLength(56), layout.Cell1Width);
        Assert.Equal(new GridLength(84), layout.Cell4Width);
    }

    [Fact]
    public void Compact_layout_rechecks_custom_widths_and_keeps_space_for_the_font()
    {
        var layout = new ListLayoutViewModel();
        layout.SetAvailableWidth(318);
        Assert.Equal(23, layout.RowHeight);
        var columns = AppSettings.DefaultColumns.ToArray();
        columns[1] = columns[1] with { Width = 170 };
        layout.Apply(columns, fontSize: 18, rowHeight: AppSettings.DefaultRowHeight);
        Assert.Equal(24, layout.RowHeight);
        Assert.Equal(new GridLength(170), layout.Cell2Width);
        Assert.False(layout.ModifiedVisible);

        layout.SetAvailableWidth(370);
        Assert.True(layout.ModifiedVisible);
        Assert.Equal(new GridLength(65), layout.Cell3Width);
        layout.SetAvailableWidth(600);
        Assert.Equal(AppSettings.DefaultRowHeight, layout.RowHeight);
    }

    [Fact]
    public void Narrow_pane_preserves_the_users_layout_and_restores_it_on_expansion()
    {
        var layout = new ListLayoutViewModel();
        var columns = AppSettings.DefaultColumns.Reverse().ToArray();
        layout.Apply(columns, 16, 30);
        layout.SetAvailableWidth(318);
        Assert.True(layout.IsCompact);
        Assert.False(layout.ModeVisible);
        Assert.False(layout.ExtensionVisible);
        Assert.Equal(new GridLength(65), layout.Cell2Width);
        Assert.Equal(new GridLength(77), layout.Cell3Width);
        Assert.Equal(16, layout.FontSize);
        Assert.Equal(30, layout.RowHeight);

        layout.SetAvailableWidth(225);
        Assert.False(layout.ModifiedVisible);
        Assert.True(layout.SizeVisible);
        layout.SetAvailableWidth(120);
        Assert.False(layout.SizeVisible);
        layout.SetAvailableWidth(600);
        Assert.False(layout.IsCompact);
        Assert.Equal(columns, layout.Columns);
        Assert.True(layout.ModeVisible);
        Assert.True(layout.ExtensionVisible);
        Assert.Equal(new GridLength(columns[0].Width), layout.Cell1Width);
        Assert.Equal(new GridLength(columns[3].Width), layout.Cell4Width);
    }

    [Fact]
    public void Applying_the_same_layout_again_raises_nothing()
    {
        var layout = new ListLayoutViewModel();
        var changes = 0;
        layout.PropertyChanged += (_, _) => changes++;

        layout.Apply(AppSettings.DefaultColumns.ToArray(), AppSettings.DefaultFontSize, AppSettings.DefaultRowHeight);

        Assert.Equal(0, changes);
    }

    [Fact]
    public void Layout_without_every_column_is_refused()
    {
        var layout = new ListLayoutViewModel();
        Assert.Throws<ArgumentException>(() => layout.Apply([new ColumnSetting(ColumnId.Size, true, 80)], 14, 22));
    }

    [Fact]
    public void Column_change_is_announced_once_with_the_whole_new_layout()
    {
        var layout = new ListLayoutViewModel();
        var seen = new List<(int Ext, int Size, int Modified, int Mode, GridLength First)>();
        layout.ColumnsChanged += (_, _) => seen.Add((layout.ExtensionCell, layout.SizeCell, layout.ModifiedCell,
            layout.ModeCell, layout.Cell1Width));

        layout.Apply([
            new ColumnSetting(ColumnId.Size, true, 90),
            new ColumnSetting(ColumnId.Extension, false, 50),
            new ColumnSetting(ColumnId.Mode, true, 70),
            new ColumnSetting(ColumnId.Modified, true, 130),
        ], fontSize: 16, rowHeight: 26);

        Assert.Equal([(2, 1, 4, 3, new GridLength(90))], seen);
    }

    [Fact]
    public void Font_or_row_height_change_alone_does_not_announce_a_column_change()
    {
        var layout = new ListLayoutViewModel();
        var announced = 0;
        layout.ColumnsChanged += (_, _) => announced++;

        layout.Apply(AppSettings.DefaultColumns.ToArray(), fontSize: 18, rowHeight: 30);
        layout.Apply(AppSettings.DefaultColumns.ToArray(), fontSize: 18, rowHeight: 30);

        Assert.Equal(0, announced);
        Assert.Equal(18, layout.FontSize);
    }
}
