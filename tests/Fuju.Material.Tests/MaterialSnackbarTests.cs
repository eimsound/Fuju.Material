using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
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
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindByText("Saved"));
        Assert.IsNull(ui.TryFind(node => node is TextNode text && text.Content == "Next"), "only the active request is visible");

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, first.Result);
        Assert.IsNotNull(ui.FindByText("Next"), "the next queued snackbar is mounted");
        Assert.IsFalse(second.IsCompleted);

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, second.Result);
        Assert.AreEqual(0, ui.Host.Clock.RunningCount, "the timeout animator is removed on completion");
    }

    [TestMethod]
    public void SnackbarColoursAreTheCallers()
    {
        MaterialSnackbarHost host = null!;
        var colors = new MaterialSnackbarColors(MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer,
            MaterialColors.OnTertiaryContainer, MaterialColors.OnTertiaryContainer);
        using var ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light),
            new Size(420, 240));
        host.Show("Saved", colors: colors, duration: TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));

        Image image = ui.Capture();
        Color container = MaterialTheme.Light.Get(colors.Container);
        bool painted = false;
        for (int y = 0; y < image.Height && !painted; y++)
            for (int x = 0; x < image.Width; x++)
                if (Pixel.Distance(image[x, y], Pixel.Of(container)) <= 2)
                {
                    painted = true;
                    break;
                }
        Assert.IsTrue(painted, "the custom snackbar container role paints");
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
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        Assert.IsNull(ui.TryFind(node => node is TextNode text && text.Content == "Offline"));
    }

    [TestMethod]
    public void HostFadesInAndRetainsAnExitingSurfaceWithoutExposingItsActions()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var host = new MaterialSnackbarHost();
            using UITest ui = UITest.Mount(() => Stack(host).Background(Color.White)
                .Theme(MaterialTheme.Light), new Size(420, 240));
            var content = (DynamicNode)host.Children[0];
            var empty = ui.Capture()[210, 192];
            Task<MaterialSnackbarResult> result = host.Show("Offline", "Retry");
            ui.Window.Frame();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(45));
            Node surface = content.Content!;
            var entering = ui.Capture()[210, 192];
            ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
            var settled = ui.Capture()[210, 192];
            Node action = ui.FindAccessible(SemanticRole.Button, "Retry").Node!;
            Assert.AreNotEqual(empty, entering);
            Assert.AreNotEqual(settled, entering);

            host.Dismiss();
            ui.Window.Frame();
            Assert.AreEqual(MaterialSnackbarResult.Dismissed, result.Result);
            Assert.IsTrue(surface.IsMounted && surface.IsExiting);
            Assert.IsNull(content.Content);
            Assert.IsFalse(ui.Focus(action), "the outgoing action is no longer focusable");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(45));
            var exiting = ui.Capture()[210, 192];
            Assert.AreNotEqual(empty, exiting);
            Assert.AreNotEqual(settled, exiting);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
            Assert.IsFalse(surface.IsMounted);

            ui.Host.Clock.ReducesMotion = true;
            host.Show("Reduced motion");
            ui.RunUntilIdle();
            Node reduced = content.Content!;
            host.Dismiss();
            ui.RunUntilIdle();
            Assert.IsFalse(reduced.IsMounted, "reduced motion removes the outgoing item immediately");
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void StandaloneActionRequiresCallbackButHostActionMayCompleteWithoutOne()
    {
        Assert.Throws<ArgumentNullException>(() => MaterialUI.Snackbar("Deleted", "Undo"));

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
    public void SingleLineMessageIsVerticallyCenteredWithoutActions()
    {
        Node snackbar = MaterialUI.Snackbar("Saved").Width(300);
        using UITest ui = UITest.Mount(() => Column(snackbar), new Size(360, 120));
        Rect surface = UITest.BoundsOf(snackbar);
        Rect message = UITest.BoundsOf(ui.FindByText("Saved"));
        Assert.AreEqual(surface.Y + surface.Height / 2, message.Y + message.Height / 2, 0.5f);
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
