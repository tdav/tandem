using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Tandem.Preview;

public partial class PreviewScene
{
    // Fixed, fictitious data. The rows below the visible area only affect the count and scroll thumb.
    private sealed record Entry(string Name, string Size, string Date, bool Current = false, bool Marked = false)
    {
        public bool Folder => Size.Length == 0;
        public string Extension => Folder ? "" : Path.GetExtension(Name).TrimStart('.');
        public string Stem => Folder ? Name : Path.GetFileNameWithoutExtension(Name);
        public string Permissions => Folder ? "rwxr-xr-x" : "rw-r--r--";
    }

    private static readonly Entry[] Projects =
    [
        new("..", "", ""),
        new("Дизайн-система", "", "12.12.26  16:24"),
        new("Исходники", "", "11.12.26  19:08"),
        new("Макеты", "", "11.12.26  15:30", Current: true),
        new("Референсы", "", "09.12.26  13:12"),
        new("Брендбук.pdf", "6,2 МБ", "12.12.26  11:05", Marked: true),
        new("Визитки.png", "2,4 МБ", "11.12.26  17:40", Marked: true),
        new("Демонстрация.mov", "148,5 МБ", "11.12.26  10:22"),
        new("Иконки.zip", "18,3 МБ", "10.12.26  09:48"),
        new("Итоги встречи.md", "12 КБ", "09.12.26  15:17"),
        new("Концепция оформления главного окна.fig", "24,6 МБ", "09.12.26  14:30"),
        new("Логотип.svg", "38 КБ", "08.12.26  12:06"),
        new("Описание проекта.docx", "126 КБ", "07.12.26  18:03"),
        new("Палитра.json", "8 КБ", "07.12.26  17:25"),
        new("План работ.xlsx", "312 КБ", "06.12.26  11:10"),
        new("Презентация.pdf", "9,8 МБ", "06.12.26  10:02"),
        new("Прототип.html", "52 КБ", "05.12.26  13:12"),
        new("Сценарий.md", "7 КБ", "05.12.26  09:44"),
        new("Фотографии.zip", "1,2 ГБ", "04.12.26  14:32"),
        new("Шрифты.zip", "15 МБ", "03.12.26  15:37"),
        new("Эскиз.png", "496 КБ", "03.12.26  14:10")
    ];

    private static readonly Entry[] Archive =
    [
        new("..", "", ""),
        new("01 · Январь", "", "31.01.26  18:45"),
        new("02 · Февраль", "", "28.02.26  17:12"),
        new("03 · Март", "", "31.03.26  12:08"),
        new("04 · Апрель", "", "30.04.26  19:30", Current: true),
        new("05 · Май", "", "31.05.26  16:05"),
        new("06 · Июнь", "", "30.06.26  13:10"),
        new("07 · Июль", "", "31.07.26  14:15"),
        new("08 · Август", "", "31.08.26  12:38"),
        new("09 · Сентябрь", "", "30.09.26  16:05"),
        new("10 · Октябрь", "", "31.10.26  17:43"),
        new("11 · Ноябрь", "", "30.11.26  19:10"),
        new("12 · Декабрь", "", "12.12.26  16:12"),
        new("Годовой отчёт.pdf", "5,1 МБ", "12.12.26  14:31"),
        new("Каталог.xlsx", "764 КБ", "11.12.26  10:58"),
        new("Обложка.jpg", "3,6 МБ", "10.12.26  12:32"),
        new("Опись архива.txt", "142 КБ", "09.12.26  11:51"),
        new("Рабочие материалы.zip", "2,4 ГБ", "09.12.26  10:53"),
        new("Резервная копия.7z", "8,1 ГБ", "08.12.26  14:15"),
        new("Список проектов.csv", "48 КБ", "06.12.26  12:44"),
        new("Файлы.sha256", "2 КБ", "04.12.26  11:05")
    ];

    private Control FileList(bool left, int available)
    {
        var entries = left ? Projects : Archive;
        var rowHeight = compact ? d.Metric("compactRow") : d.Size("row-height");
        int count = (int)(available / rowHeight);
        var rows = new StackPanel();
        foreach (var entry in entries.Take(count))
        {
            var style = d.Role("fileRow", "shape");
            bool current = left && entry.Current;
            var background = current ? d.Role("fileRow", "current") :
                entry.Marked ? d.Role("fileRow", "markedSurface") : d.Role("fileRow", "background");
            var frame = Box(null, background, style == "inset" ? Radius : 0);
            if (style == "inset") frame.Margin = new Thickness(5, 1);
            if (entry.Current)
            {
                double stripe = d.Component("fileRow").GetProperty("focusWidth").GetDouble();
                frame.BorderBrush = d[current ? "focus" : d.Role("fileRow", "unfocused")];
                frame.BorderThickness = !current ? new Thickness(1) : style switch
                {
                    "outline" => new Thickness(stripe, 1, 1, 1),
                    _ => new Thickness(stripe, 0, 0, 0)
                };
            }
            rows.Children.Add(new Panel { Height = rowHeight, Children = { frame, FileGrid(entry) } });
        }
        var thumb = Box(null, d.Role("scrollBar", "thumb"), 2);
        thumb.Width = d.Component("scrollBar").GetProperty("width").GetInt32();
        thumb.Height = Math.Round((available - 8) * count / (left ? 33d : 25d));
        thumb.Margin = new Thickness(0, 4, 2, 0);
        thumb.HorizontalAlignment = HorizontalAlignment.Right;
        thumb.VerticalAlignment = VerticalAlignment.Top;
        return new Panel { Children = { rows, thumb } };
    }

    private Control FileGrid(Entry? e)
    {
        bool heading = e == null;
        var ink = e?.Marked == true ? d.Role("fileRow", "marked") : "ink-muted";
        TextBlock Cell(string label, bool alignRight = false)
        {
            var cell = Text(label, ink, heading ? 12 : DataSize,
                heading ? FontWeight.SemiBold : FontWeight.Normal,
                !heading && d.Theme.TextStyles["data"].Family == "mono");
            if (alignRight)
            {
                cell.TextAlignment = TextAlignment.Right;
                cell.Margin = new Thickness(0, 0, compact ? 10 : 16, 0);
            }
            return cell;
        }

        Control name = e == null ? Row(5, Text("Имя", "link", 12, FontWeight.SemiBold), Icon("up", "link", 12)) : FileName(e);
        var size = Cell(e is null ? "Размер" : e.Folder ? e.Name == ".." ? "" : "Папка" : e.Size, true);
        var date = Cell(e == null ? "Дата" : compact && e.Date.Length > 0 ? e.Date[..8] : e.Date);
        var table = compact ? Columns("*,77,65", name, size, date) :
            Columns("*,53,87,119,74", name, Cell(e?.Extension ?? "Расш."), size, date,
                Cell(e is null ? "Права" : e.Name == ".." ? "" : e.Permissions));
        var block = Box(table, heading ? "surface-raised" : null);
        block.Padding = new Thickness(Side, 0);
        if (heading)
        {
            block.BorderBrush = d["line"];
            block.BorderThickness = new Thickness(0, 0, 0, 1);
        }
        return block;
    }

    private Control FileName(Entry e)
    {
        var (glyph, ink) = e.Extension switch
        {
            "" => (e.Name == ".." ? "parent" : "folder", "folder"),
            "pdf" => ("pdf", "danger"),
            "png" or "jpg" or "svg" or "fig" => ("image", "image"),
            "mov" => ("video", "media"),
            "docx" or "md" => ("doc", "doc"),
            "zip" or "7z" => ("archive", "archive"),
            "xlsx" or "csv" => ("sheet", "success"),
            "html" or "json" => ("code", "code"),
            _ => ("file", "file")
        };
        var file = d.Component("fileRow");
        var icon = Icon(glyph, ink, file.GetProperty("iconSize").GetInt32(), file.GetProperty("filledIcons").GetBoolean());
        icon.Margin = new Thickness(0, 0, compact ? 5 : 8, 0);
        var label = Text(e.Stem, e.Marked ? "marked" : "ink", compact ? 13 : d.Theme.TextStyles["item"].FontSize,
            e.Marked || e.Current ? FontWeight.SemiBold : e.Folder ? FontWeight.Medium : FontWeight.Normal);
        label.TextTrimming = TextTrimming.CharacterEllipsis;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        var group = new DockPanel { Margin = new Thickness(0, 0, compact ? 4 : 10, 0) };
        group.Children.Add(icon);
        if (e.Marked)
        {
            var mark = Icon(d.Role("fileRow", "markedIcon"), "marked", 14);
            mark.Margin = new Thickness(3, 0, 0, 0);
            DockPanel.SetDock(mark, Dock.Right);
            group.Children.Add(mark);
        }
        if (compact && !e.Folder)
        {
            var suffix = Text("." + e.Extension, e.Marked ? "marked" : "ink", 13);
            // Let the stem shrink first and keep its extension attached.
            var fileName = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Grid.SetColumn(suffix, 1);
            fileName.Children.Add(label);
            fileName.Children.Add(suffix);
            group.Children.Add(fileName);
        }
        else group.Children.Add(label);
        return group;
    }
}
