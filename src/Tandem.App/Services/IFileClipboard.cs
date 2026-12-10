using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Tandem.Platform.Mac;

namespace Tandem.App.Services;

/// <summary>Файлы в буфере: их локальные пути и метка «вырезано» (вставка перенесёт их, а не скопирует).</summary>
public sealed record ClipboardFiles(IReadOnlyList<string> Paths, bool Cut);

/// <summary>Системный буфер обмена для файлов (Ctrl+C / Ctrl+X / Ctrl+V в панели).</summary>
public interface IFileClipboard
{
    /// <summary>Кладёт файлы в буфер вместо того, что там было. false — буфер недоступен.</summary>
    Task<bool> SetFilesAsync(IReadOnlyList<string> localPaths, bool cut);

    /// <summary>Файлы из буфера. null — в буфере нет файлов (текст, картинка, пусто) или они не локальные.</summary>
    Task<ClipboardFiles?> GetFilesAsync();

    /// <summary>Очищает буфер (после вставки вырезанного).</summary>
    Task ClearAsync();
}

/// <summary>
/// Буфер обмена окна <see cref="Window"/> (главного): файлы — элементами <see cref="DataTransferItem.CreateFile"/>, как
/// при перетаскивании. Метка «вырезано»: на Windows — формат Проводника «Preferred DropEffect» (4 байта little-endian:
/// 2 — перенос, 5 — копия); на macOS общепринятой метки нет — она хранится здесь вместе с
/// <see cref="MacPasteboard.ChangeCount"/>, запомненным при вырезании, и снимается, как только буфер сменился.
/// </summary>
/// <remarks>Всё, что касается настоящего буфера, — только в этом классе.</remarks>
public sealed class WindowFileClipboard : IFileClipboard
{
    private const int DropEffectMove = 2;
    private const int DropEffectCopy = 5;

    private static readonly DataFormat<byte[]> PreferredDropEffect =
        DataFormat.CreateBytesPlatformFormat("Preferred DropEffect");

    // macOS: changeCount буфера сразу после нашего вырезания; null — метки нет.
    private long? _cutChangeCount;

    public TopLevel? Window { get; set; }

    public async Task<bool> SetFilesAsync(IReadOnlyList<string> localPaths, bool cut)
    {
        ArgumentNullException.ThrowIfNull(localPaths);
        if (localPaths.Count == 0 || Window is not { Clipboard: { } clipboard, StorageProvider: { } storage })
            return false;
        var data = new DataTransfer();
        foreach (var path in localPaths)
        {
            IStorageItem? item = Directory.Exists(path)
                ? await storage.TryGetFolderFromPathAsync(path)
                : await storage.TryGetFileFromPathAsync(path);
            if (item is null) return false;
            data.Add(DataTransferItem.CreateFile(item));
        }
        if (OperatingSystem.IsWindows())
            data.Items[0].Set(PreferredDropEffect, BitConverter.GetBytes(cut ? DropEffectMove : DropEffectCopy));
        await clipboard.SetDataAsync(data);
        _cutChangeCount = cut && OperatingSystem.IsMacOS() ? MacPasteboard.ChangeCount() : null;
        return true;
    }

    public async Task<ClipboardFiles?> GetFilesAsync()
    {
        if (Window?.Clipboard is not { } clipboard) return null;
        var items = await clipboard.TryGetFilesAsync();
        if (items is not { Length: > 0 }) return null;
        var paths = new List<string>(items.Length);
        foreach (var item in items)
        {
            using (item)
            {
                if (item.TryGetLocalPath() is not { Length: > 0 } path) return null;
                paths.Add(path);
            }
        }
        bool cut;
        if (OperatingSystem.IsWindows())
        {
            var effect = await clipboard.TryGetValueAsync(PreferredDropEffect);
            cut = effect is { Length: >= 4 } && (BitConverter.ToInt32(effect, 0) & DropEffectMove) != 0;
        }
        else if (OperatingSystem.IsMacOS())
        {
            if (_cutChangeCount != MacPasteboard.ChangeCount()) _cutChangeCount = null;
            cut = _cutChangeCount is not null;
        }
        else
        {
            cut = false;
        }
        return new ClipboardFiles(paths, cut);
    }

    public async Task ClearAsync()
    {
        _cutChangeCount = null;
        if (Window?.Clipboard is { } clipboard) await clipboard.ClearAsync();
    }
}
