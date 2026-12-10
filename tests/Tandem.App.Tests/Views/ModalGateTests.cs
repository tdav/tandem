using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Tandem.App.Services;

namespace Tandem.App.Tests.Views;

/// <summary>Очередь модальных окон одного владельца.</summary>
[Collection(LanguageCollection.Name)]
public class ModalGateTests : LanguageTestBase
{
    private static Window ShownOwner()
    {
        var owner = new Window { Width = 400, Height = 300 };
        owner.Show();
        return owner;
    }

    private static void Pump() => Dispatcher.UIThread.RunJobs();

    [AvaloniaFact]
    public async Task SecondDialog_WaitsUntilFirstCloses()
    {
        var owner = ShownOwner();
        var first = new Window();
        var second = new Window();
        var firstTask = ModalGate.ShowDialogAsync<object>(first, owner);
        var secondTask = ModalGate.ShowDialogAsync<object>(second, owner);
        Pump();

        Assert.True(first.IsVisible);
        Assert.False(second.IsVisible);

        first.Close();
        await TestApp.WaitUntil(() =>
        {
            Pump();
            Assert.True(ModalGate.IsBusy(owner)); // между диалогами очередь не освобождается
            return second.IsVisible;
        });
        second.Close();
        await firstTask;
        await secondTask;
        owner.Close();
    }

    [AvaloniaFact]
    public async Task WaitingDialog_CancelledFromAnotherThread_DoesNotThrow_AndNextIsShown()
    {
        var owner = ShownOwner();
        var first = new Window();
        var second = new Window();
        var third = new Window();
        using var cts = new CancellationTokenSource();
        var firstTask = ModalGate.ShowDialogAsync(first, owner);
        var secondTask = ModalGate.ShowDialogAsync<object>(second, owner, cts.Token);
        var thirdTask = ModalGate.ShowDialogAsync(third, owner);
        Pump();

        await Task.Run(() => cts.Cancel()); // не с UI-потока: очередь шлюза колбэк отмены не трогает
        first.Close();

        await TestApp.WaitUntil(() => { Pump(); return third.IsVisible; });
        Assert.Null(await secondTask);
        Assert.False(second.IsVisible);
        third.Close();
        await firstTask;
        await thirdTask;
        owner.Close();
    }

    [AvaloniaFact]
    public async Task Dialogs_ShowInArrivalOrder()
    {
        var owner = ShownOwner();
        var dialogs = new[] { new Window(), new Window(), new Window() };
        var tasks = dialogs.Select(d => ModalGate.ShowDialogAsync(d, owner)).ToArray();
        Pump();

        for (var i = 0; i < dialogs.Length; i++)
        {
            await TestApp.WaitUntil(() => { Pump(); return dialogs[i].IsVisible; });
            Assert.Equal(1, dialogs.Count(d => d.IsVisible));
            Assert.All(dialogs.Skip(i + 1), d => Assert.False(d.IsVisible));
            dialogs[i].Close();
        }
        await Task.WhenAll(tasks);
        owner.Close();
    }

    [AvaloniaFact]
    public async Task DialogOwnedByOpenDialog_DoesNotWait()
    {
        var owner = ShownOwner();
        var first = new Window();
        var firstTask = ModalGate.ShowDialogAsync(first, owner);
        Pump();
        var nested = new Window();

        var nestedTask = ModalGate.ShowDialogAsync(nested, first);
        Pump();

        Assert.True(nested.IsVisible);
        nested.Close();
        first.Close();
        await nestedTask;
        await firstTask;
        owner.Close();
    }

    [AvaloniaFact]
    public async Task WaitingDialog_CancelledToken_NeverShown()
    {
        var owner = ShownOwner();
        var first = new Window();
        var second = new Window();
        var shown = false;
        second.Opened += (_, _) => shown = true;
        using var cts = new CancellationTokenSource();
        var firstTask = ModalGate.ShowDialogAsync(first, owner);
        var secondTask = ModalGate.ShowDialogAsync<object>(second, owner, cts.Token);
        Pump();

        await cts.CancelAsync();
        first.Close();
        await firstTask;

        Assert.Null(await secondTask);
        Assert.False(shown);
        Assert.False(second.IsVisible);
        owner.Close();
    }

    [AvaloniaFact]
    public async Task WaitingDialog_OwnerClosed_ReturnsDefault()
    {
        var owner = ShownOwner();
        var first = new Window();
        var second = new Window();
        var firstTask = ModalGate.ShowDialogAsync(first, owner);
        var secondTask = ModalGate.ShowDialogAsync<object>(second, owner);
        Pump();

        owner.Close();

        await TestApp.WaitUntil(() => { Pump(); return secondTask.IsCompleted; });
        Assert.Null(await secondTask);
        Assert.False(second.IsVisible);
        await firstTask;
    }

    [AvaloniaFact]
    public async Task IsBusy_TrueWhileOpenOrWaiting_FalseAfter()
    {
        var owner = ShownOwner();
        Assert.False(ModalGate.IsBusy(owner));
        var first = new Window();
        var second = new Window();
        var firstTask = ModalGate.ShowDialogAsync(first, owner);
        var secondTask = ModalGate.ShowDialogAsync(second, owner);
        Pump();
        Assert.True(ModalGate.IsBusy(owner));

        first.Close();
        await TestApp.WaitUntil(() => { Pump(); return second.IsVisible; });
        Assert.True(ModalGate.IsBusy(owner));

        second.Close();
        await Task.WhenAll(firstTask, secondTask);
        Assert.False(ModalGate.IsBusy(owner));
        owner.Close();
    }

    [AvaloniaFact]
    public async Task WhenFreeAsync_CompletesAfterLastDialogCloses()
    {
        var owner = ShownOwner();
        Assert.True(ModalGate.WhenFreeAsync(owner).IsCompleted);
        var first = new Window();
        var second = new Window();
        var firstTask = ModalGate.ShowDialogAsync(first, owner);
        var secondTask = ModalGate.ShowDialogAsync(second, owner);
        Pump();
        var free = ModalGate.WhenFreeAsync(owner);

        first.Close();
        await TestApp.WaitUntil(() => { Pump(); return second.IsVisible; });
        Assert.False(free.IsCompleted);

        second.Close();
        await TestApp.WaitUntil(() => { Pump(); return free.IsCompleted; });
        await Task.WhenAll(firstTask, secondTask);
        owner.Close();
    }

    [AvaloniaFact]
    public async Task ResultOfDialog_IsReturned()
    {
        var owner = ShownOwner();
        var dialog = new Window();
        var task = ModalGate.ShowDialogAsync<string>(dialog, owner);
        Pump();

        dialog.Close("x");

        Assert.Equal("x", await task);
        owner.Close();
    }
}
