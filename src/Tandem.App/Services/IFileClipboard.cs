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

    /// <summary>Вырезано ли по метке «Preferred DropEffect»: установлен бит переноса (2) и снят бит копии (1).
    /// Значения 3 и 7 (копия|перенос) — копия: так метку ставят программы, разрешающие оба действия.</summary>
    public static bool IsCutEffect(ReadOnlySpan<byte> value) =>
        value.Length >= 4 && (BitConverter.ToInt32(value) & (DropEffectMove | 1)) == DropEffectMove;

    public async Task<bool> SetFilesAsync(IReadOnlyList<string> localPaths, bool cut)
    {
        ArgumentNullException.ThrowIfNull(localPaths);
        if (localPaths.Count == 0 || Window is not { Clipboard: { } clipboard, StorageProvider: { } storage })
            return false;
        var data = new DataTransfer();
        var taken = new List<IStorageItem>();
        try
        {
            foreach (var path in localPaths)
            {
                IStorageItem? item = Directory.Exists(path)
                    ? await storage.TryGetFolderFromPathAsync(path)
                    : await storage.TryGetFileFromPathAsync(path);
                if (item is null)
                {
                    foreach (var each in taken) each.Dispose(); // уже полученные элементы
                    return false;
                }
                taken.Add(item);
                data.Add(DataTransferItem.CreateFile(item));
            }
            if (OperatingSystem.IsWindows())
                data.Items[0].Set(PreferredDropEffect, BitConverter.GetBytes(cut ? DropEffectMove : DropEffectCopy));
            await clipboard.SetDataAsync(data);
            _cutChangeCount = cut && OperatingSystem.IsMacOS() ? MacPasteboard.ChangeCount() : null;
            return true;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Буфер занят другой программой (RDP, менеджер буфера): это отказ, а не непредвиденная ошибка.
            foreach (var each in taken) each.Dispose();
            return false;
        }
    }

    public async Task<ClipboardFiles?> GetFilesAsync()
    {
        if (Window?.Clipboard is not { } clipboard) return null;
        try
        {
            // Файлы и метка — из одного снимка буфера: между двумя обращениями он мог смениться.
            using var data = await clipboard.TryGetDataAsync();
            if (data is null) return null;
            var items = await data.TryGetFilesAsync();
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
                cut = await data.TryGetValueAsync(PreferredDropEffect) is { } effect && IsCutEffect(effect);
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
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return null; // буфер занят: как «в буфере нет файлов»
        }
    }

    public async Task ClearAsync()
    {
        _cutChangeCount = null;
        if (Window?.Clipboard is not { } clipboard) return;
        try
        {
            await clipboard.ClearAsync();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Буфер занят: очистить не вышло, вставке это не мешает.
        }
    }
}
