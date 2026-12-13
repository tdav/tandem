using System.Text.Json;

namespace Tandem.Core.Themes;

/// <summary>Swiss Blue is the default pair. Stone remains the compatibility base for older theme files.</summary>
public static class BuiltInThemes
{
    public const string StoneId = "stone";
    public const string SwissBlueId = "swiss-blue";

    private static string Read(string id)
    {
        using var stream = typeof(BuiltInThemes).Assembly.GetManifestResourceStream($"Tandem.Core.Themes.{id}.json")
                           ?? throw new InvalidOperationException($"The built-in theme {id}.json is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static readonly Lazy<ThemeDefinition> StoneTheme = new(() => ThemeParser.Parse(Read(StoneId), StoneId));
    private static readonly Lazy<ThemeDefinition> SwissTheme = new(() =>
    {
        // Keep the approved DESIGN.json format. Only the embedded design owns these extra roles and metrics.
        var json = Read(SwissBlueId);
        var theme = ThemeParser.Parse(json, SwissBlueId);
        using var doc = JsonDocument.Parse(json);
        var design = doc.RootElement.GetProperty("preview");
        var colors = new Dictionary<string, ThemeColor>(theme.Colors);
        foreach (var entry in design.GetProperty("colors").EnumerateObject())
            colors.Add(entry.Name, new ThemeColor(entry.Value.GetProperty("light").GetString()!,
                entry.Value.GetProperty("dark").GetString()!));
        var sizes = new Dictionary<string, double>(theme.Sizes);
        foreach (var entry in design.GetProperty("layout").EnumerateObject())
            sizes.Add(entry.Name, entry.Value.GetDouble());
        var controls = design.GetProperty("components");
        var choice = controls.GetProperty("selection");
        sizes.Add("indicator-gap", choice.GetProperty("gap").GetDouble());
        sizes.Add("indicator-size", choice.GetProperty("indicator").GetDouble());
        sizes.Add("switch-width", choice.GetProperty("switch")[0].GetDouble());
        sizes.Add("switch-height", choice.GetProperty("switch")[1].GetDouble());
        var input = controls.GetProperty("input");
        sizes.Add("focus-width", input.GetProperty("focusWidth").GetDouble());
        sizes.Add("input-x", input.GetProperty("padding")[0].GetDouble());
        sizes.Add("input-y", input.GetProperty("padding")[1].GetDouble());
        return theme with { Colors = colors, Sizes = sizes };
    });

    public static ThemeDefinition Stone => StoneTheme.Value;
    public static ThemeDefinition SwissBlue => SwissTheme.Value;
}
