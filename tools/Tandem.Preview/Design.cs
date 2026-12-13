using System.Text.Json;
using Avalonia.Media;
using Tandem.Core.Themes;

namespace Tandem.Preview;

internal sealed class Design
{
    private readonly Dictionary<string, SolidColorBrush> colors = new();
    private readonly JsonElement layout;
    private readonly JsonElement components;
    public ThemeDefinition Theme { get; }
    public SolidColorBrush this[string role] => colors[role];
    public double Size(string token) => Theme.Sizes[token];
    public int Metric(string token) => layout.GetProperty(token).GetInt32();
    public JsonElement Component(string key) => components.GetProperty(key);
    public string Role(string control, string key) => Component(control).GetProperty(key).GetString()!;

    public Design(string json, string id, string mode)
    {
        // Use the real parser before reading the additional, preview-only component rules.
        Theme = ThemeParser.Parse(json, id);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var extra = root.GetProperty("preview");
        layout = extra.GetProperty("layout").Clone();
        components = extra.GetProperty("components").Clone();
        var tokens = root.GetProperty("color").GetProperty("tokens");
        if (tokens.GetArrayLength() != Theme.Colors.Count ||
            !BuiltInThemes.Stone.Colors.Keys.ToHashSet().SetEquals(Theme.Colors.Keys))
            throw new InvalidDataException($"{id}: expected each Stone color exactly once.");
        foreach (var token in tokens.EnumerateArray())
            Add(token.GetProperty("name").GetString()!, token.GetProperty("value"));
        foreach (var token in extra.GetProperty("colors").EnumerateObject())
            Add(token.Name, token.Value);

        void Add(string name, JsonElement pair) =>
            colors.Add(name, new SolidColorBrush(Color.Parse(pair.GetProperty(mode).GetString()!)));
        CheckContrast();
    }

    private static double Luminance(Color c)
    {
        static double ToLinear(double x) => x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        return 0.2126 * ToLinear(c.R / 255d) + 0.7152 * ToLinear(c.G / 255d) + 0.0722 * ToLinear(c.B / 255d);
    }

    private void CheckContrast()
    {
        void Check(string fg, string bg, double minimum = 4.5)
        {
            double a = Luminance(this[fg].Color), b = Luminance(this[bg].Color);
            var ratio = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
            if (ratio < minimum)
                throw new InvalidDataException($"{Theme.Name} {fg}/{bg} {ratio:F2} < {minimum}");
        }
        foreach (var bg in new[] { "surface", "surface-raised", "bar", "button", "field", "marked-bg", "cursor" })
        {
            Check("ink", bg);
            Check("ink-muted", bg);
        }
        Check("on-accent", "accent");
        Check("on-path", "path");
        Check("on-focus", "focus");
        Check("marked", "marked-bg");
        Check("marked", "cursor");
        Check("link", "keycap");
        foreach (string bg in new[] { "button", "bar-hover", "bar-pressed" })
        {
            Check("danger", bg);
            Check("link", bg);
            Check("ink", bg);
        }
        Check("ink-disabled", "bar", 3);
        Check("ink-disabled", "surface-raised", 3);
        Check("focus", "cursor", 3);
        Check(Role("meter", "fill"), Role("meter", "background"), 3);
        Check(Role("meter", "inactive"), Role("meter", "background"), 3);
        foreach (var fg in new[] { "link", "success", "danger", "warning", "syntax" })
            Check(fg, "surface");
        foreach (var bg in new[] { "field", "surface", "bar", "surface-raised" })
        {
            Check("edge", bg, 3);
            Check("focus", bg, 3);
        }
        foreach (var bg in new[] { "surface", "cursor", "marked-bg" })
            foreach (var fg in new[] { "folder", "file", "hidden", "doc", "image", "code", "media", "archive", "success", "danger" })
                Check(fg, bg, 3);
    }
}
