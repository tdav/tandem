using Avalonia.Controls;

namespace Tandem.App.Services;

/// <summary>
/// Очередь модальных окон: у одного окна-владельца одновременно открыт один диалог, остальные ждут в порядке
/// прихода. Диалог, владелец которого другой диалог, в очереди главного окна не стоит. Только UI-поток; отмена
/// токена ожидающего допустима с любого потока (она лишь завершает его задачу).
/// </summary>
public static class ModalGate
{
    private sealed class State
    {
        public readonly LinkedList<TaskCompletionSource<bool>> Waiters = new();
        public readonly List<TaskCompletionSource> Free = [];
        public EventHandler? OwnerClosedHandler;
        public bool Closed;
    }

    private sealed class Scope(Window? previous) : IDisposable
    {
        public void Dispose() => Asking.Value = previous;
    }

    private static readonly Dictionary<Window, State> States = [];
    private static readonly AsyncLocal<Window?> Asking = new();

    /// <summary>Диалог, из собственного потока которого сейчас спрашивают (проверка пути в диалоге копирования,
    /// упаковки, распаковки); иначе null: вопрос идёт в обычную очередь главного окна. Читать в потоке, где область
    /// ещё унаследована (он может быть не UI-потоком: свойств окна не трогает), и передавать владельцем явным
    /// параметром. Закрытый к показу диалог вопрос не получит: он отвечается как отказ.</summary>
    public static Window? AskingDialog => Asking.Value;

    /// <summary>Открывает область: вопросы, заданные из кода под ней, принадлежат <paramref name="dialog"/> и
    /// показываются поверх него, а не ждут его в очереди (иначе диалог ждал бы вопрос, а вопрос диалог).</summary>
    public static IDisposable AskingFrom(Window dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        var scope = new Scope(Asking.Value);
        Asking.Value = dialog;
        return scope;
    }

    /// <summary>Показывает диалог модально к владельцу, когда у того нет другого диалога, открытого через шлюз.
    /// default без показа: токен отменён до своей очереди; владелец закрыт или невидим к своей очереди.</summary>
    public static async Task<T?> ShowDialogAsync<T>(Window dialog, Window owner, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(owner);
        if (!await AcquireAsync(owner, ct)) return default;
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
        try
        {
            await dialog.ShowDialog(owner);
        }
        finally
        {
            Release(owner);
        }
    }

    /// <summary>У владельца открывается первый диалог (до показа): <see cref="IsBusy"/> стал true.</summary>
    public static event Action<Window>? BecameBusy;

    /// <summary>Есть ли у владельца диалог, открытый или ожидающий в очереди.</summary>
    public static bool IsBusy(Window owner) => States.ContainsKey(owner);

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
            state.OwnerClosedHandler = (_, _) => OwnerClosed(owner);
            owner.Closed += state.OwnerClosedHandler;
            States[owner] = state;
            BecameBusy?.Invoke(owner);
            return true;
        }
        if (state.Closed) return false;

        var waiter = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var node = state.Waiters.AddLast(waiter);
        // Колбэк отмены идёт в потоке вызвавшего Cancel(): очередь он не трогает, только завершает задачу ожидающего.
        await using var registration = ct.Register(() => waiter.TrySetResult(false));
        // Место передаётся ожидающему без промежутка: запись состояния не удаляется между диалогами.
        if (!await waiter.Task)
        {
            if (node.List is not null) state.Waiters.Remove(node); // уже на UI-потоке
            return false;
        }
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
        while (state.Waiters.First is { } first)
        {
            state.Waiters.RemoveFirst();
            if (first.Value.TrySetResult(true)) return; // место передано следующему
        }
        owner.Closed -= state.OwnerClosedHandler;
        States.Remove(owner);
        foreach (var free in state.Free) free.TrySetResult();
    }

    private static void OwnerClosed(Window owner)
    {
        if (!States.Remove(owner, out var state)) return;
        owner.Closed -= state.OwnerClosedHandler;
        state.Closed = true;
        foreach (var waiter in state.Waiters) waiter.TrySetResult(false);
        state.Waiters.Clear();
        foreach (var free in state.Free) free.TrySetResult();
    }
}
