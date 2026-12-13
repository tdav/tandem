using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Tandem.Preview;

public partial class PreviewScene : UserControl
{
    private readonly Design d = null!;
    private readonly bool compact;
    private readonly int width, height;
    private readonly FontFamily mono = null!;
    private bool Soft => d.Role("button", "shape") == "soft";
    private bool Copper => d.Role("button", "shape") == "outline";
    private double Side => compact ? (Soft ? 11 : 8) : d.Metric("side");
    private double Radius => d.Size("radius-button");
    private double DataSize => compact ? 12 : d.Theme.TextStyles["data"].FontSize;
    private int Metric(string key, int small) => compact ? small : d.Metric(key);

    public PreviewScene() => InitializeComponent();

    internal PreviewScene(Design design, int width, int height) : this()
    {
        d = design;
        this.width = width;
        this.height = height;
        compact = width == 640;
        Resources["ActionBackground"] = d[d.Role("button", "default")];
        Resources["ActionHover"] = d[d.Role("button", "hover")];
        Resources["ActionPressed"] = d[d.Role("button", "pressed")];
        Resources["ActionEdge"] = d["line"];
        Resources["FieldFill"] = d[d.Role("input", "background")];
        Resources["FieldBorder"] = d[d.Role("input", "border")];
        Resources["FieldText"] = d[d.Role("input", "text")];
        Resources["FieldHint"] = d[d.Role("input", "placeholder")];
        Resources["FieldFocus"] = d[d.Role("input", "focusBorder")];
        Resources["FieldHover"] = d[d.Role("input", "hoverBorder")];
        Resources["FieldDisabledFill"] = d["surface-raised"];
        Resources["FieldDisabledText"] = d[d.Role("input", "disabled")];
        Background = d["workspace"];
        FontFamily = Family("ui");
        mono = Family("mono");
        FontFamily Family(string token)
        {
            string[] fonts = d.Theme.FontFamilies[token].Split(',').Select(v => v.Trim().Trim('"')).ToArray();
            return fonts[0] == "Inter" ? new FontFamily("fonts:Inter#Inter") : new FontFamily(string.Join(", ", fonts));
        }
        TitleBar.Height = Metric("titleHeight", 28);
        TitleBar.Child = Title();
        TitleBar.BorderBrush = d["line"];
        TitleBar.BorderThickness = new Thickness(0, 0, 0, Soft ? 0 : 1);

        double frame = Metric("frame", Soft ? 4 : 0);
        Panels.Margin = new Thickness(frame, 0);
        Splitter.Width = compact ? 4 : d.Size("pane-gap");
        Splitter.Background = d[Soft ? "workspace" : "line"];
        CommandLine.Margin = new Thickness(Side, compact ? 4 : 8);
        CommandLine.Height = compact ? 26 : d.Size("field-height");
        CommandLine.Child = Prompt();
        FKeys.Margin = new Thickness(Side, 0, Side, compact ? 4 : 8);
        FKeys.Height = compact ? 27 : d.Size("fkey-height");
        FKeys.Child = Actions();

        PopulatePanel(LeftPanel, true);
        PopulatePanel(RightPanel, false);
    }

    private TextBlock Text(string value, string color = "ink", double size = 13,
        FontWeight weight = FontWeight.Normal, bool fixedWidth = false) => new()
        {
            Text = value,
            Foreground = d[color],
            FontSize = size,
            FontWeight = weight,
            FontFamily = fixedWidth ? mono : FontFamily,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap
        };

    private Control Icon(string name, string color = "ink-muted", double size = 16, bool filled = false) =>
        Icons.Make(name, d[color], size, filled);

    private static StackPanel Row(double space, params Control[] children)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = space,
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var control in children) row.Children.Add(control);
        return row;
    }

    private static Grid Columns(string widths, params Control[] items)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(widths) };
        for (int i = 0; i < items.Length; i++)
        {
            Grid.SetColumn(items[i], i);
            grid.Children.Add(items[i]);
        }
        return grid;
    }

    private Border Box(Control? child, string? fill = null, double radius = 0, string? edge = null) =>
        new()
        {
            Child = child,
            Background = fill is null ? null : d[fill],
            CornerRadius = new CornerRadius(radius),
            BorderBrush = edge is null ? null : d[edge],
            BorderThickness = new Thickness(edge is null ? 0 : 1)
        };

    private void Raise(Border box, double blur)
    {
        box.BoxShadow = new BoxShadows(new BoxShadow
        {
            OffsetY = 1,
            Blur = blur,
            Color = d["shadow"].Color
        });
    }

    private Control Title()
    {
        // Headless has no platform decorations. Only these three system indicators are simulated.
        var dots = Row(8);
        dots.Margin = new Thickness(12, 0);
        foreach (var hex in new[] { "#FF6059", "#FFBD44", "#29C840" })
            dots.Children.Add(new Border
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadius(6),
                Background = Brush.Parse(hex),
                BorderBrush = Brush.Parse("#23000000"),
                BorderThickness = new Thickness(1)
            });
        var title = Row(6, Icon("logo", "accent", 18), Text("Tandem", "ink", 14, FontWeight.SemiBold));
        title.HorizontalAlignment = HorizontalAlignment.Center;
        return new Panel { Children = { dots, title } };
    }

    private void PopulatePanel(Border host, bool active)
    {
        host.Background = d["surface"];
        if (Soft)
        {
            host.CornerRadius = new CornerRadius(d.Metric("paneRadius"));
            host.ClipToBounds = true;
            host.BorderThickness = new Thickness(1);
            host.BorderBrush = d["line"];
            Raise(host, 6);
        }
        int drives = Metric("driveHeight", 29), tabs = Metric("tabHeight", 26);
        int path = Metric("pathHeight", 28), header = Metric("headerHeight", 24);
        int status = Metric("statusHeight", 24);
        var panel = new Grid
        {
            RowDefinitions = new RowDefinitions($"{drives},{tabs},{path},{header},*,{status}")
        };
        int available = height - (int)(TitleBar.Height + CommandLine.Height + CommandLine.Margin.Top +
            CommandLine.Margin.Bottom + FKeys.Height + FKeys.Margin.Bottom)
            - drives - tabs - path - header - status - (Soft ? 2 : 0);
        var rows = new[] { Volume(active), Tabs(active), Location(active), FileGrid(null),
            FileList(active, available), Status(active) };
        for (int i = 0; i < rows.Length; i++)
        {
            Grid.SetRow(rows[i], i);
            panel.Children.Add(rows[i]);
        }
        host.Child = panel;
    }

    private Control Volume(bool left)
    {
        var drive = Row(6, Icon(left ? "drive" : "external", "link", 16),
            Text(left ? "Macintosh HD" : "Studio SSD", "ink", compact ? 12 : 13, FontWeight.SemiBold),
            Icon("down", "ink-muted", 12));
        var button = Box(drive, Soft ? null : "button", Radius, Soft ? null : "line");
        button.VerticalAlignment = VerticalAlignment.Center;
        button.Padding = new Thickness(Soft ? 0 : 6, compact ? 2 : 4);
        if (!Soft && !Copper) Raise(button, 2);

        string space = left ? "268 ГБ из 1 ТБ" : "641 ГБ из 2 ТБ";
        var free = Text((compact ? "" : "Свободно ") + space, "ink-muted", 12);
        var detail = Row(10, free);
        if (!compact)
        {
            var meter = Box(null, d.Role("meter", "background"), Copper ? 0 : 3);
            meter.Width = 72;
            meter.Height = 5;
            meter.VerticalAlignment = VerticalAlignment.Center;
            string fill = d.Role("meter", left ? "fill" : "inactive");
            if (d.Component("meter").GetProperty("segmented").GetBoolean())
            {
                var ticks = Row(0);
                for (var i = 0; i < 12; i++)
                    ticks.Children.Add(new Border
                    {
                        Width = 6,
                        Height = 5,
                        Background = i < (left ? 9 : 8) ? d[fill] : null,
                        BorderThickness = new Thickness(0, 0, 1, 0),
                        BorderBrush = d["bar"]
                    });
                meter.Child = ticks;
            }
            else
                meter.Child = new Border
                {
                    Background = d[fill],
                    Width = left ? 53 : 49,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    CornerRadius = meter.CornerRadius
                };
            detail.Children.Add(meter);
        }
        var bar = Box(Columns("Auto,*,Auto", button, new Panel(), detail), Soft ? "surface" : "bar");
        bar.Padding = new Thickness(Side, 0);
        return bar;
    }

    private Control Tabs(bool left)
    {
        string[] tabs = left ? ["Документы", "Проекты", "Загрузки"] : ["Архив", "2026", "Медиа"];
        var strip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Soft ? 4 : 0 };
        var shape = d.Role("tabs", "shape");
        for (int i = 0; i < (compact ? 2 : 3); i++)
        {
            bool active = i == 1;
            string ink = d.Role("tabs", active ? (left ? "active" : "passiveText") : "inactive");
            var label = Text(tabs[i], ink, compact ? 12 : 13, active ? FontWeight.SemiBold : FontWeight.Medium);
            var tab = Box(i == 0 ? Row(6, Icon("pin", ink, 13), label) : Row(10, label, Icon("close", ink, 13)),
                active ? d.Role("tabs", left ? "selectedBackground" : "passiveBackground") : null,
                shape == "segment" ? Radius : 0);
            tab.Padding = new Thickness(compact ? 9 : 14, 0);
            tab.BorderBrush = d[active ? (left ? "focus" : "edge") : "line"];
            tab.BorderThickness = shape switch
            {
                "underline" => active ? new Thickness(0, 0, 0, 2) : new Thickness(0, 0, 1, 0),
                "outline" => active ? new Thickness(0, 2, 0, 0) : new Thickness(0, 0, 1, 1),
                _ => new Thickness(0)
            };
            strip.Children.Add(tab);
        }
        var plus = Icon("plus", "ink-muted", 16);
        plus.Margin = new Thickness(10, 0);
        strip.Children.Add(plus);
        var bar = Box(strip, Soft ? "surface" : "surface-raised");
        if (Soft) bar.Padding = new Thickness(8, 2);
        return bar;
    }

    private Control Location(bool active)
    {
        var nav = Row(compact ? 6 : 10, Icon("back", "ink"), Icon("forward", "ink-disabled"));
        nav.Margin = new Thickness(Side, 0, compact ? 6 : 10, 0);
        string fg = d.Role("pane", active ? "activeText" : "inactiveText");
        string bg = d.Role("pane", active ? "activeBackground" : "inactiveBackground");
        var crumbs = Row(compact ? 4 : 6);
        var parts = active ? new[] { "Users", "alex", "Работа", "Проекты" } : new[] { "Volumes", "Studio SSD", "Архив", "2026" };
        if (!compact) crumbs.Children.Add(Icon("folder", fg, 16));
        for (int i = compact ? 2 : 0; i < parts.Length; i++)
        {
            if (i > (compact ? 2 : 0)) crumbs.Children.Add(Icon("chevron", fg, 12));
            crumbs.Children.Add(Text(parts[i], fg, compact ? 12 : 13, i == 3 ? FontWeight.SemiBold : FontWeight.Normal));
        }
        var path = Box(Columns("Auto,*,Auto", crumbs, new Panel(), Icon("star", fg, 15)), bg, Soft ? Radius : 0);
        path.Padding = new Thickness(compact ? 7 : 10, 0);
        path.BorderBrush = d["accent"];
        if (active && Copper) path.BorderThickness = new Thickness(3, 0, 0, 0);
        if (Soft) path.Margin = new Thickness(0, compact ? 2 : 4, 8, compact ? 2 : 4);
        return Box(Columns("Auto,*", nav, path), Soft ? "surface" : "bar");
    }

    private Control Status(bool left)
    {
        string picked = left ? "2 из 32" : "0 из 24";
        var label = Row(6, Icon(left ? "check" : "folder", left ? "marked" : "ink-muted", 14),
            Text("Выбрано " + picked, left ? "marked" : "ink-muted", 12, left ? FontWeight.SemiBold : FontWeight.Normal));
        var size = Text(left ? "8,6 МБ" : "0 Б", "ink-muted", 12, FontWeight.Medium);
        var bar = Box(Columns("Auto,*,Auto", label, new Panel(), size), "bar");
        bar.Padding = new Thickness(Side, 0);
        bar.BorderBrush = d["line"];
        bar.BorderThickness = new Thickness(0, 1, 0, 0);
        return bar;
    }

    private Control Prompt()
    {
        var lead = Row(7, Icon("terminal", "link"), Text(compact ? "~/Работа/Проекты" : "/Users/alex/Работа/Проекты", "link", 12, FontWeight.Medium, true));
        lead.Margin = new Thickness(0, 0, 10, 0);
        var padding = d.Component("input").GetProperty("padding");
        var input = new TextBox
        {
            Classes = { "prompt" },
            PlaceholderText = "Введите команду…",
            Focusable = true,
            FontSize = 12,
            Padding = new Thickness(padding[0].GetInt32(), compact ? 2 : padding[1].GetInt32()),
            CornerRadius = new CornerRadius(d.Size("radius-field")),
            BorderThickness = new Thickness(1),
            SelectionBrush = d[d.Role("input", "selection")],
            SelectionForegroundBrush = d[d.Role("input", "onSelection")]
        };
        return Columns("Auto,*", lead, input);
    }

    private Control Actions()
    {
        (string icon, string label)[] commands = [("eye","Просмотр"),("edit","Правка"),("copy","Копия"),
            ("move","Перенос"),("new-folder","Папка"),("trash","Удалить")];
        var actions = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*,*,*,*"),
            ColumnSpacing = compact ? 4 : Copper ? 4 : 8
        };
        for (int i = 0; i < commands.Length; i++)
        {
            string color = i == 5 ? "danger" : "ink";
            var shortcut = Box(Text("F" + (i + 3), "link", 12, FontWeight.SemiBold, Copper),
                compact ? null : d.Role("button", "shortcut"), Soft ? 5 : 2);
            shortcut.Padding = compact ? new Thickness(0) : new Thickness(5, 2);
            shortcut.VerticalAlignment = VerticalAlignment.Center;
            var name = Text(commands[i].label, color, compact ? 12 : 13, FontWeight.Medium);
            var glyph = Icon(commands[i].icon, color);
            bool trailing = d.Role("button", "iconPlacement") == "trailing";
            bool keyFirst = d.Role("button", "shortcutPosition") == "start";
            Control content = compact ? Row(4, shortcut, name) :
                trailing ? Columns("Auto,*,Auto", Row(10, shortcut, name), new Panel(), glyph) :
                keyFirst ? Row(8, shortcut, glyph, name) : Row(8, glyph, name, shortcut);
            if (trailing && !compact) content.Margin = new Thickness(10, 0);
            var button = new Button
            {
                Classes = { "action" },
                Content = content,
                CornerRadius = new CornerRadius(Radius),
                HorizontalContentAlignment = trailing && !compact ? HorizontalAlignment.Stretch : HorizontalAlignment.Center,
                BorderThickness = new Thickness(Soft ? 0 : 1)
            };
            var frame = Box(button, null, Radius);
            if (!Soft && !Copper) Raise(frame, 3);
            Grid.SetColumn(frame, i);
            actions.Children.Add(frame);
        }
        return actions;
    }

    internal void CheckLayout()
    {
        if (Bounds.Size != new Size(width, height)) throw new InvalidDataException($"Unexpected size {Bounds}");
        foreach (var text in this.GetVisualDescendants().OfType<TextBlock>())
        {
            if (!text.IsEffectivelyVisible || string.IsNullOrEmpty(text.Text)) continue;
            var origin = text.TranslatePoint(default, this)!.Value;
            if (origin.Y < 0 || origin.Y + text.Bounds.Height > height || origin.X < 0 ||
                origin.X + text.Bounds.Width > width || text.TextLayout.Height > text.Bounds.Height + 1 ||
                (text.TextTrimming == TextTrimming.None && text.TextLayout.Width > text.Bounds.Width + 1))
                throw new InvalidDataException($"{d.Theme.Name} {width}: '{text.Text}' {origin} {text.Bounds.Size}");
        }
    }
}
