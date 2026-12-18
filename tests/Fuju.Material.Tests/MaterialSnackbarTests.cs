using Fuju.Graphics;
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
    public void OnlyTheSnackbarSurfaceInterceptsClicksOverThePage()
    {
        var host = new MaterialSnackbarHost();
        int visits = 0;
        Node visit = MaterialUI.FilledButton("View inbox", () => visits++);
        using var ui = UITest.Mount(() => Stack(Column(visit), host).AlignItems(Align.Stretch), new Size(420, 300));
        ui.Click(visit);
        Assert.AreEqual(1, visits, "a host with no message is transparent to input");
        Task<MaterialSnackbarResult> result = host.Show("Saved", "Undo");
        ui.RunAnimations();
        ui.Click(visit);
        Assert.AreEqual(2, visits);
        ui.Click(ui.FindAccessible(SemanticRole.Button, "Undo").Node!);
        Assert.IsTrue(result.IsCompletedSuccessfully);
        Assert.AreEqual(MaterialSnackbarResult.ActionPerformed, result.Result);
        ui.Click(visit);
        ui.RunAnimations();
        ui.Click(visit);
        Assert.AreEqual(4, visits, "the exiting surface never captures the page");
    }

    [TestMethod]
    public void ASnackbarStaysForTheUsersAccessibilityTimeout()
    {
        // Source: SnackbarHost.kt, SnackbarDuration.toMillis: calculateRecommendedTimeoutMillis with icons and text, and
        // controls when there is an action.
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(420, 240));
        ui.Platform.AccessibilityTimeout = TimeSpan.FromSeconds(10);
        Task<MaterialSnackbarResult> shown = host.Show("Saved");
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        Assert.IsFalse(shown.IsCompleted, "the four seconds are lengthened to the user's ten");
        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        Assert.IsTrue(shown.IsCompletedSuccessfully);

        ui.Platform.AccessibilityTimeout = TimeSpan.FromSeconds(1);
        Task<MaterialSnackbarResult> brief = host.Show("Copied", duration: TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(2900));
        Assert.IsFalse(brief.IsCompleted, "a shorter accessibility timeout does not cut the message short");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Assert.IsTrue(brief.IsCompleted);
    }

    [TestMethod]
    public void FiniteTimeoutAdvancesQueuedRequestsAndCompletesEachOnce()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(420, 240));

        ui.AdvanceTime(TimeSpan.FromSeconds(15));
        Task<MaterialSnackbarResult> first = host.Show("Saved", duration: TimeSpan.FromSeconds(2));
        Task<MaterialSnackbarResult> second = host.Show("Next", duration: TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindByText("Saved"));
        Assert.IsNull(ui.TryFind(node => node is TextNode text && text.Content == "Next"), "only the active request is visible");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(1999));
        Assert.IsFalse(first.IsCompleted, "the window's idle time is not part of the display duration");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1));
        Assert.IsTrue(first.IsCompletedSuccessfully);
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, first.Result);
        Assert.IsNotNull(ui.FindByText("Next"), "the next queued snackbar is mounted");
        Assert.IsFalse(second.IsCompleted);

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        ui.RunAnimations();
        Assert.IsTrue(second.IsCompletedSuccessfully);
        Assert.AreEqual(MaterialSnackbarResult.Dismissed, second.Result);
        Assert.AreEqual(0, ui.Host.Clock.RunningCount, "the timeout animator is removed on completion");
    }

    [TestMethod]
    public void AQueuedMessageShownOnMountGetsItsFullDuration()
    {
        var host = new MaterialSnackbarHost();
        Task<MaterialSnackbarResult> pending = host.Show("Welcome", duration: TimeSpan.FromSeconds(1));
        using var ui = UITest.Mount(() => Stack(host), new Size(420, 240));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(999));
        Assert.IsFalse(pending.IsCompleted);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1));
        Assert.IsTrue(pending.IsCompletedSuccessfully);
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
            ui.RunAnimations();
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

    [TestMethod]
    public void TheSnackbarIsLaidOutAsTheLegacyOneRowSnackbar()
    {
        MaterialSnackbarHost host = null!;
        using UITest ui = UITest.Mount(() => Stack(host = new MaterialSnackbarHost()).Theme(MaterialTheme.Light), new Size(800, 240));
        host.Show("Archived", "Undo", withDismissAction: true);
        ui.RunAnimations();

        TextNode message = ui.FindByText("Archived");
        Rect surface = UITest.BoundsOf(message.Parent!);
        Rect text = UITest.BoundsOf(message);
        Rect action = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Undo").Node!);
        Rect label = UITest.BoundsOf(ui.FindByText("Undo"));
        Rect dismiss = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Dismiss").Node!);
        Assert.AreEqual(616f, surface.Width, 0.01f, "a 600 dp container after the 16 dp start padding, none at the dismiss button's end");
        Assert.AreEqual(48f, surface.Height, 0.01f, "SnackbarTokens.SingleLineContainerHeight");
        Assert.AreEqual(92f, surface.X, 0.01f, "centred in the host");
        Assert.AreEqual(240f - 12f, surface.Bottom, 0.01f, "the snackbar's 12 dp padding");
        Assert.AreEqual(surface.X + 16, text.X, 0.01f);
        Assert.AreEqual(40f, dismiss.Width, 0.01f, "an icon button's 40 dp container");
        Assert.AreEqual(40f, dismiss.Height, 0.01f);
        Assert.AreEqual(surface.Right - 4, dismiss.Right, 0.01f, "the 48 dp target ends at the snackbar's edge");
        Assert.AreEqual(dismiss.X - 4, action.Right, 0.01f, "the action sits before the dismiss button's target");
        Assert.AreEqual(40f, action.Height, 0.01f, "ButtonDefaults.MinHeight");
        Assert.AreEqual(58f, action.Width, 0.01f, "ButtonDefaults.MinWidth, wider than the label and its 12 dp paddings");
        Assert.AreEqual(text.Y + text.Height / 2, label.Y + label.Height / 2, 1f, "the label shares the message's baseline");
    }

    [TestMethod]
    public void ASnackbarWithoutADismissButtonKeepsEightAtItsEndAndGrowsForASecondLine()
    {
        Node one = MaterialUI.Snackbar("Saved", "Undo", () => { });
        Node two = MaterialUI.Snackbar("A message that is long enough to need a second line at this width").TestId("two");
        using UITest ui = UITest.Mount(() => Column(Stack(one).Width(300), Stack(two).Width(300)).AlignItems(Align.Start)
            .Theme(MaterialTheme.Light), new Size(360, 240));

        Rect surface = UITest.BoundsOf(one);
        Rect action = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Undo").Node!);
        Assert.AreEqual(300f, surface.Width, 0.01f);
        Assert.AreEqual(surface.Right - 8, action.Right, 0.01f, "HorizontalSpacingButtonSide");

        Rect tall = UITest.BoundsOf(two);
        TextNode message = ui.FindByText("A message that is long enough to need a second line at this width");
        Rect text = UITest.BoundsOf(message);
        Assert.AreEqual(2, message.LineCount);
        Assert.AreEqual(68f, tall.Height, 0.01f, "SnackbarTokens.TwoLinesContainerHeight");
        Assert.AreEqual(300f - 16 - 8 - 8, text.Width, 24f, "the text leaves the end padding and TextEndExtraSpacing");
        Assert.IsLessThanOrEqualTo(tall.X + 16 + 268 + 0.01f, text.Right, "the text stops 16 dp before the end");
        Assert.AreEqual(40f, text.Height, 0.01f);
        Assert.IsGreaterThan(tall.Y + (68f - 40f) / 2, text.Y, "the first baseline is 30 dp down, which is below centred");
    }

    [TestMethod]
    public void ASnackbarWithItsActionOnANewLinePutsTheButtonsUnderTheMessage()
    {
        Node snackbar = MaterialUI.Snackbar("Saved", "Undo", () => { }, onDismiss: () => { }, actionOnNewLine: true);
        using UITest ui = UITest.Mount(() => Column(Stack(snackbar).Width(300)).AlignItems(Align.Start)
            .Theme(MaterialTheme.Light), new Size(360, 240));

        Rect surface = UITest.BoundsOf(snackbar);
        Rect text = UITest.BoundsOf(ui.FindByText("Saved"));
        Rect action = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Undo").Node!);
        Rect dismiss = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Dismiss").Node!);
        Assert.AreEqual(300f, surface.Width, 0.01f);
        Assert.AreEqual(surface.X + 16, text.X, 0.01f);
        Assert.IsGreaterThanOrEqualTo(text.Bottom, action.Y, "the action is under the message");
        Assert.AreEqual(surface.Right - 4, dismiss.Right, 0.01f, "no end padding beside a dismiss button");
        Assert.AreEqual(dismiss.X - 4, action.Right, 0.01f);
        Assert.AreEqual(surface.Bottom - 2 - 4, dismiss.Bottom, 0.01f, "SeparateButtonExtraY under the buttons' 48 dp row");
    }

    [TestMethod]
    public void TheSnackbarCastsItsLevelThreeShadow()
    {
        Node snackbar = MaterialUI.Snackbar("Saved");
        using UITest ui = UITest.Mount(() => Stack(Stack(snackbar).Width(300)).Padding(40).Theme(MaterialTheme.Light), new Size(400, 200));
        float sigma = 0;
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
            sigma = MathF.Max(sigma, shadow.Sigma);
        Assert.AreEqual(3.5f, sigma, 0.01f, "the 10.5 px blur of the package's level 3 shadow (MaterialElevation), not level 2's 6 px");
    }
}
