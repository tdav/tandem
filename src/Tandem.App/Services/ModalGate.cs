using Avalonia.Controls;

namespace Tandem.App.Services;

/// <summary>
/// Очередь модальных окон: у одного окна-владельца одновременно открыт один диалог, остальные ждут в порядке
/// прихода. Диалог, владелец которого другой диалог, в очереди главного окна не стоит. Только UI-поток.
/// </summary>
public static class ModalGate
{
    private sealed class State
    {
        public readonly LinkedList<TaskCompletionSource<bool>> Waiters = new();
        public readonly List<TaskCompletionSource> Free = [];
        public Window? Current;
        public bool Closed;
    }

    private static readonly Dictionary<Window, State> States = [];

    /// <summary>Показывает диалог модально к владельцу, когда у того нет другого диалога, открытого через шлюз.
    /// default без показа: токен отменён до своей очереди; владелец закрыт или невидим к своей очереди.</summary>
    public static async Task<T?> ShowDialogAsync<T>(Window dialog, Window owner, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(owner);
        if (!await AcquireAsync(owner, ct)) return default;
        States[owner].Current = dialog;
        try
        {
            return await dialog.ShowDialog<T?>(owner);
        }
        finally
        {
            Release(owner);
        }
    }

    /// <inheritdoc cref="ShowDialogAsync{T}"/>
    public static async Task ShowDialogAsync(Window dialog, Window owner, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(owner);
        if (!await AcquireAsync(owner, ct)) return;
        States[owner].Current = dialog;
        try
        {
            await dialog.ShowDialog(owner);
        }
        finally
        {
            Release(owner);
        }
    }

    /// <summary>Есть ли у владельца диалог, открытый или ожидающий в очереди.</summary>
    public static bool IsBusy(Window owner) => States.ContainsKey(owner);

    /// <summary>Окно, поверх которого показывать вопрос, возникший внутри открытого диалога (пароль архива, ключ
    /// хоста: их задаёт проверка пути в самом диалоге, и шлюз иначе ждал бы закрытия этого же диалога): открытый
    /// сейчас диалог владельца или сам владелец.</summary>
    public static Window OverTop(Window owner) =>
        States.TryGetValue(owner, out var state) && state.Current is { IsVisible: true } top ? top : owner;

    /// <summary>Завершается, когда <see cref="IsBusy"/> становится false (сразу, если уже false).</summary>
    public static Task WhenFreeAsync(Window owner)
    {
        if (!States.TryGetValue(owner, out var state)) return Task.CompletedTask;
        var free = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        state.Free.Add(free);
        return free.Task;
    }

    private static async Task<bool> AcquireAsync(Window owner, CancellationToken ct)
    {
        if (ct.IsCancellationRequested || !owner.IsVisible) return false;
        if (!States.TryGetValue(owner, out var state))
        {
            state = new State();
            States[owner] = state;
            owner.Closed += (_, _) => OwnerClosed(owner);
            return true;
        }
        if (state.Closed) return false;

        var waiter = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var node = state.Waiters.AddLast(waiter);
        await using var registration = ct.Register(() =>
        {
            if (waiter.TrySetResult(false)) state.Waiters.Remove(node);
        });
        // Владелец (очередь) передаётся ожидающему без промежутка: запись состояния не удаляется между диалогами.
        if (!await waiter.Task) return false;
        if (ct.IsCancellationRequested || state.Closed || !owner.IsVisible)
        {
            Release(owner);
            return false;
        }
        return true;
    }

    private static void Release(Window owner)
    {
        if (!States.TryGetValue(owner, out var state)) return;
        state.Current = null;
        while (state.Waiters.First is { } first)
        {
            state.Waiters.RemoveFirst();
            if (first.Value.TrySetResult(true)) return; // место передано следующему
        }
        States.Remove(owner);
        foreach (var free in state.Free) free.TrySetResult();
    }

    private static void OwnerClosed(Window owner)
    {
        if (!States.Remove(owner, out var state)) return;
        state.Closed = true;
        foreach (var waiter in state.Waiters) waiter.TrySetResult(false);
        state.Waiters.Clear();
        foreach (var free in state.Free) free.TrySetResult();
    }
}
