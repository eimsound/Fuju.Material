using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Cancelling one snackbar request, as cancelling SnackbarHostState.showSnackbar's coroutine does.</summary>
[TestClass]
public sealed class MaterialSnackbarCancellationTests
{
    private static bool Shows(UITest ui, string text) => ui.TryFind(node => node is TextNode t && t.Content == text) is not null;

    [TestMethod]
    public void CancellingTheShownRequestHidesItAndShowsTheNext()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()), new Size(420, 240));
        using var cancel = new CancellationTokenSource();
        Task<MaterialSnackbarResult> first = host.Show("Uploading", actionLabel: "Stop", cancellationToken: cancel.Token);
        Task<MaterialSnackbarResult> second = host.Show("Next", duration: TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        Assert.IsTrue(Shows(ui, "Uploading"));
        cancel.Cancel();
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.IsTrue(first.IsCanceled, "the request's task is cancelled, as the coroutine is");
        Assert.IsFalse(Shows(ui, "Uploading"));
        Assert.IsTrue(Shows(ui, "Next"), "the next request takes its place");
        Assert.IsFalse(second.IsCompleted);
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, second.Result, "the next request has its whole duration");
    }

    [TestMethod]
    public void CancellingAQueuedRequestRemovesItWithoutShowingIt()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()), new Size(420, 240));
        using var cancel = new CancellationTokenSource();
        Task<MaterialSnackbarResult> first = host.Show("First", duration: TimeSpan.FromSeconds(1));
        Task<MaterialSnackbarResult> second = host.Show("Second", duration: TimeSpan.FromSeconds(1), cancellationToken: cancel.Token);
        Task<MaterialSnackbarResult> third = host.Show("Third", duration: TimeSpan.FromSeconds(1));
        ui.RunUntilIdle();
        cancel.Cancel();
        ui.RunUntilIdle();
        Assert.IsTrue(second.IsCanceled);
        Assert.IsTrue(Shows(ui, "First"), "the shown request is not touched");
        Assert.IsFalse(first.IsCompleted);
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, first.Result);
        Assert.IsFalse(Shows(ui, "Second"), "the cancelled request is never shown");
        Assert.IsTrue(Shows(ui, "Third"));
    }

    [TestMethod]
    public void ARequestWhoseTokenIsAlreadyCancelledIsNeverQueued()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()), new Size(420, 240));
        Task<MaterialSnackbarResult> result = host.Show("Never", cancellationToken: new CancellationToken(canceled: true));
        ui.RunUntilIdle();
        Assert.IsTrue(result.IsCanceled);
        Assert.IsFalse(Shows(ui, "Never"));
    }

    [TestMethod]
    public void AFinishedRequestIgnoresALaterCancellationAndLetsGoOfItsToken()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()), new Size(420, 240));
        using var cancel = new CancellationTokenSource();
        Task<MaterialSnackbarResult> first = host.Show("Saved", duration: TimeSpan.FromSeconds(1), cancellationToken: cancel.Token);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, first.Result);
        Task<MaterialSnackbarResult> second = host.Show("Next", duration: TimeSpan.FromSeconds(1));
        ui.RunUntilIdle();
        cancel.Cancel();
        ui.RunUntilIdle();
        Assert.IsTrue(first.IsCompletedSuccessfully);
        Assert.IsTrue(Shows(ui, "Next"), "a cancellation after the request ended touches nothing");
        Assert.IsFalse(second.IsCompleted);
    }

    [TestMethod]
    public void ACancellationFromAnotherThreadIsHandledOnTheWindowsThread()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()), new Size(420, 240));
        using var cancel = new CancellationTokenSource();
        Task<MaterialSnackbarResult> first = host.Show("Syncing", actionLabel: "Hide", cancellationToken: cancel.Token);
        ui.RunUntilIdle();
        Task.Run(cancel.Cancel).Wait();
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.IsTrue(first.IsCanceled);
        Assert.IsFalse(Shows(ui, "Syncing"));
    }
}
