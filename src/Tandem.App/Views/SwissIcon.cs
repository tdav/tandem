using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Tandem.App.Views;

/// <summary>One 16 DIP icon. Recycled rows share the paths, never visuals or theme brushes.</summary>
public sealed class SwissIcon : Control
{
    public static readonly StyledProperty<string> KindProperty =
        AvaloniaProperty.Register<SwissIcon, string>(nameof(Kind), "file");
    public static readonly StyledProperty<bool> FilledProperty =
        AvaloniaProperty.Register<SwissIcon, bool>(nameof(Filled));
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<SwissIcon>();

    public string Kind { get => GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public bool Filled { get => GetValue(FilledProperty); set => SetValue(FilledProperty, value); }
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    static SwissIcon() => AffectsRender<SwissIcon>(KindProperty, FilledProperty, ForegroundProperty);

    public SwissIcon() => IsHitTestVisible = false;

    private sealed record Part(StreamGeometry Path, double Stroke, double Opacity);
    private static readonly Dictionary<(string, bool), Part[]> Shapes = new();

    protected override Size MeasureOverride(Size availableSize) => new(16, 16);

    public override void Render(DrawingContext context)
    {
        if (Foreground is not { } brush || string.IsNullOrEmpty(Kind)) return;
        var key = (Kind, Filled);
        if (!Shapes.TryGetValue(key, out var parts)) Shapes[key] = parts = Build(Kind, Filled);
        double scale = Math.Min(Bounds.Width, Bounds.Height) / 16;
        using var transform = context.PushTransform(Matrix.CreateScale(scale, scale) *
            Matrix.CreateTranslation((Bounds.Width - 16 * scale) / 2, (Bounds.Height - 16 * scale) / 2));
        foreach (var part in parts)
        {
            using var opacity = context.PushOpacity(part.Opacity);
            var pen = part.Stroke > 0 ? new Pen(brush, part.Stroke, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round) : null;
            context.DrawGeometry(pen is null ? brush : null, pen, part.Path);
        }
    }

    private const string Folder = "M1.5 12V4Q1.5 2.5 3 2.5H6L8 4.5H13Q14.5 4.5 14.5 6V12Q14.5 13.5 13 13.5H3Q1.5 13.5 1.5 12Z";
    private const string Page = "M4 1.5H9.5L13.5 5.5V13Q13.5 14.5 12 14.5H4Q2.5 14.5 2.5 13V3Q2.5 1.5 4 1.5Z";
    private const string Frame = "M3.5 2.5H12.5Q14.5 2.5 14.5 4.5V11.5Q14.5 13.5 12.5 13.5H3.5Q1.5 13.5 1.5 11.5V4.5Q1.5 2.5 3.5 2.5Z";

    private static Part[] Build(string name, bool filled)
    {
        var parts = new List<Part>();
        void Draw(string geometry, double stroke = 1.4, double opacity = 1) =>
            parts.Add(new Part(StreamGeometry.Parse(geometry), stroke, opacity));

        void Outline(string geometry)
        {
            if (filled) Draw(geometry, 0, 0.14);
            Draw(geometry, 1.2);
        }

        switch (name)
        {
            case "folder" when filled:
                Draw("M1 6V3.5Q1 2 2.5 2H6L8 4H13.5Q15 4 15 5.5V6Z", 0, 0.66);
                Draw("M1 6H15V12.5Q15 14 13.5 14H2.5Q1 14 1 12.5Z", 0);
                break;
            case "folder":
                Draw(Folder, 1.3);
                Draw("M1.5 6.5H14.5", 1.1);
                break;
            case "parent":
                Draw("M1.75 6.5L5.5 2.75L9.25 6.5M5.5 3V10Q5.5 12.5 8 12.5H14");
                break;
            case "file" or "doc" or "pdf" or "code":
                Outline(Page);
                Draw("M9.5 1.5V4.5Q9.5 5.5 10.5 5.5H13.5", 1.1);
                if (name == "doc") Draw("M5.5 6H7M5.5 8.5H10.5M5.5 11H9", 1.2);
                if (name == "pdf") Draw("M5 12Q7.5 10 8 6.5Q8.5 10 11.5 11Q8 10 5 12Z", 1.1);
                if (name == "code") Draw("M6.5 7.75L4.75 9.5L6.5 11.25M9.5 7.75L11.25 9.5L9.5 11.25", 1.2);
                break;
            case "image":
                Outline(Frame);
                Draw("M1.5 11L5 7.5L8.5 11L11 8.5L14.5 12", 1.25);
                Draw("M11.5 6A1.25 1.25 0 1 1 9 6A1.25 1.25 0 1 1 11.5 6Z", 0);
                break;
            case "video":
                Outline(Frame);
                Draw("M6.5 5L11 8L6.5 11Z", 0);
                break;
            case "audio":
                Draw("M5.5 11.75V4L13 2.25V10M5.5 6.75L13 5", 1.35);
                Draw("M6 11.75C6 14.25 1 15.25 1 12.5C1 10 6 9 6 11.75ZM13.5 10C13.5 12.5 8.5 13.5 8.5 10.75C8.5 8.25 13.5 7.25 13.5 10Z", 0);
                break;
            case "archive":
                Outline("M1.5 2.5H14.5V5.5H13.5V12Q13.5 13.5 12 13.5H4Q2.5 13.5 2.5 12V5.5H1.5Z");
                Draw("M2.5 5.5H13.5M6.5 8.5H9.5", 1.25);
                break;
            case "sheet":
                Outline(Frame);
                Draw("M1.5 6.5H14.5M1.5 10H14.5M6 6.5V13.5", 1.1);
                break;
            case "drive":
                Outline("M1.5 8.5L3.5 3H12.5L14.5 8.5V12Q14.5 13 13.5 13H2.5Q1.5 13 1.5 12Z");
                Draw("M1.5 8.5H14.5M10.5 10.75H12", 1.2);
                break;
            case "external":
                Outline("M5 1.5H11Q13 1.5 13 3.5V12.5Q13 14.5 11 14.5H5Q3 14.5 3 12.5V3.5Q3 1.5 5 1.5Z");
                Draw("M3 10H13M9.5 12.25H10.5", 1.15);
                break;
            case "pin": Draw("M6 2H14V10L11.5 8.5L8 11L5 8L7.5 4.5ZM6.5 9.5L2 14", 1.35); break;
            case "close": Draw("M4 4L12 12M12 4L4 12", 1.6); break;
            case "plus": Draw("M8 3V13M3 8H13", 1.5); break;
            case "back": Draw("M10 3L5 8L10 13", 1.6); break;
            case "forward" or "chevron": Draw("M6 3L11 8L6 13", 1.6); break;
            case "up": Draw("M3 10L8 5L13 10", 1.7); break;
            case "down": Draw("M3 6L8 11L13 6", 1.7); break;
            case "star": Draw("M8 1.5L10 5.6L14.5 6.2L11.25 9.4L12 14L8 11.8L4 14L4.75 9.4L1.5 6.2L6 5.6Z", filled ? 0 : 1.3); break;
            case "check": Draw("M2.5 8.5L6 12L13.5 4", 1.9); break;
            case "search": Draw("M11.5 6.5A5 5 0 1 1 1.5 6.5A5 5 0 1 1 11.5 6.5ZM10 10L14 14"); break;
            case "terminal": Draw("M2.5 3.5L7 8L2.5 12.5M8.5 12.5H14", 1.6); break;
            case "eye": Draw("M1 8Q8 -2.5 15 8Q8 18.5 1 8ZM10 8A2 2 0 1 1 6 8A2 2 0 1 1 10 8Z", 1.25); break;
            case "edit": Draw("M2 14L2.75 10.5L11.5 1.75L14.25 4.5L5.5 13.25ZM9.5 3.75L12.25 6.5", 1.3); break;
            case "copy": Draw("M5.5 5.5H14V14H5.5ZM2 10.5V2H10.5", 1.35); break;
            case "move": Draw("M2 8H14M9 3L14 8L9 13"); break;
            case "new-folder": Draw(Folder, 1.3); Draw("M8 7V11M6 9H10", 1.3); break;
            case "trash": Draw("M2 4H14M6 4V1.75H10V4M3.5 4L4.25 14H11.75L12.5 4M6.5 7V11M9.5 7V11", 1.25); break;
            case "logo":
                Draw("M3 2H7V14H3Q1 14 1 12V4Q1 2 3 2ZM9 2H13Q15 2 15 4V12Q15 14 13 14H9ZM3 4H5V5H3ZM11 4H13V5H11Z", 0);
                break;
            default: return [];
        }

        return parts.ToArray();
    }
}
