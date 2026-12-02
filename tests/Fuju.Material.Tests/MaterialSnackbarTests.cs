using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSnackbarTests
{
    [TestMethod]
    public void FiniteTimeoutAdvancesQueuedRequestsAndCompletesEachOnce()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(420, 240));

        Task<MaterialSnackbarResult> first = host.Show("Saved", duration: TimeSpan.FromSeconds(2));
        Task<MaterialSnackbarResult> second = host.Show("Next", duration: TimeSpan.FromSeconds(2));
        Assert.IsNotNull(ui.FindByText("Saved"));
        Assert.IsNull(ui.TryFind(node => node is TextNode text && text.Content == "Next"), "only the active request is visible");

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, first.Result);
        Assert.AreEqual(1, host.Children.Length, "the next queued snackbar is mounted");
        Assert.AreEqual("Next", ((TextNode)host.Children[0].Children[0].Children[0]).Content,
            "the queued message replaces the timed-out message in the mounted host tree");
        Assert.IsFalse(second.IsCompleted);

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, second.Result);
        Assert.AreEqual(0, ui.Host.Clock.RunningCount, "the timeout animator is removed on completion");
    }

    [TestMethod]
    public void ActionIsKeyboardOperableAndIndefiniteUntilActivated()
    {
        MaterialSnackbarHost host = null!;
        bool invoked = false;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(420, 240));

        Task<MaterialSnackbarResult> result = host.Show("Offline", "Retry", () => invoked = true, withDismissAction: true);
        Node action = ui.FindAccessible(SemanticRole.Button, "Retry").Node!;
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Dismiss"));
        Assert.IsTrue(ui.Focus(action));
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.IsTrue(invoked);
        Assert.AreEqual(MaterialSnackbarResult.ActionPerformed, result.Result);
        Assert.IsNull(ui.TryFind(node => node is TextNode text && text.Content == "Offline"));
    }

    [TestMethod]
    public void StandaloneActionRequiresCallbackButHostActionMayCompleteWithoutOne()
    {
        Assert.Throws<ArgumentNullException>(() => MaterialSnackbar.Create("Deleted", "Undo"));

        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(420, 240));
        Task<MaterialSnackbarResult> result = host.Show("Deleted", "Undo");
        Node action = ui.FindAccessible(SemanticRole.Button, "Undo").Node!;
        Assert.IsTrue(ui.Focus(action));
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual(MaterialSnackbarResult.ActionPerformed, result.Result);
    }

    [TestMethod]
    public void DismissButtonAndUnmountSettleRequestsAndCancelTimeout()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(420, 240));

        Task<MaterialSnackbarResult> close = host.Show("Timed close", duration: TimeSpan.FromSeconds(2), withDismissAction: true);
        Node dismiss = ui.FindAccessible(SemanticRole.Button, "Dismiss").Node!;
        ui.Click(dismiss);
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, close.Result);

        Task<MaterialSnackbarResult> indefinite = host.Show("Still here", "Undo");
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        Assert.IsFalse(indefinite.IsCompleted, "closing a timed message cancels its old deadline");
        host.Dismiss();
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, indefinite.Result);

        Task<MaterialSnackbarResult> active = host.Show("Timed", duration: TimeSpan.FromSeconds(30));
        Task<MaterialSnackbarResult> queued = host.Show("Queued");
        ui.Dispose();
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, active.Result);
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, queued.Result);
    }

    [TestMethod]
    public void MessageWrapsAndHostHonoursRightToLeftDirection()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost().Direction(LayoutDirection.RightToLeft))
            .Theme(MaterialTheme.Light), new Size(260, 220));
        host.Show("A long snackbar message that wraps within the available width", "Open",
            duration: TimeSpan.FromSeconds(10), withDismissAction: true, actionOnNewLine: true);
        ui.RunUntilIdle();

        TextNode message = ui.FindByText("A long snackbar message that wraps within the available width");
        Assert.IsGreaterThan(24f, message.Bounds.Height, "the text wraps into multiple body lines at this width");
        Assert.IsTrue(host.IsRightToLeft);
        Assert.IsLessThanOrEqualTo(260f, UITest.BoundsOf(host).Right);
        Rect hostBounds = UITest.BoundsOf(host);
        Rect messageBounds = UITest.BoundsOf(message);
        Rect actionBounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Open").Node!);
        Rect dismissBounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Dismiss").Node!);
        Assert.IsGreaterThan(16f, hostBounds.Right - messageBounds.Right, "leading inset mirrors to the right in RTL");
        Assert.IsGreaterThanOrEqualTo(dismissBounds.Right, actionBounds.X, "the action row mirrors its trailing alignment");
    }

    [TestMethod]
    public void ShortMessageActionAndDismissAreInlineAndUseDirectionRelativeLeadingInset()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(420, 240));
        host.Show("Archived", "Undo", withDismissAction: true);
        ui.RunUntilIdle();

        TextNode message = ui.FindByText("Archived");
        Rect messageBounds = UITest.BoundsOf(message);
        Rect actionBounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Undo").Node!);
        Rect dismissBounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Dismiss").Node!);
        Assert.IsGreaterThan(16f, messageBounds.X - UITest.BoundsOf(host).X, "horizontal inset is applied at Start in LTR");
        Assert.IsLessThanOrEqualTo(8f, MathF.Abs((actionBounds.Y + actionBounds.Height / 2)
            - (messageBounds.Y + messageBounds.Height / 2)), "the action remains on the message row");
        Assert.IsGreaterThanOrEqualTo(actionBounds.Right, dismissBounds.X, "dismiss follows the action at the trailing edge");
    }
}
