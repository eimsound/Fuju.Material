using Fuju;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialRichTooltipTests
{
    private Design _previousDesign = null!;

    [TestInitialize]
    public void Initialize() { _previousDesign = AppTheme.Design; MaterialDesign.Install(); }

    [TestCleanup]
    public void Cleanup() { AppTheme.ReducesMotion = null; AppTheme.Design = _previousDesign; }

    [TestMethod]
    public void ExplicitRichTooltipKeepsActionInteractiveAndEscapeRestoresAnchorFocus()
    {
        Node anchor = null!;
        MaterialRichTooltipState open = new(true);
        bool actionInvoked = false;
        int builds = 0;
        Node apply = null!;
        Node background = null!;
        PopupNode popup = null!;
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("More")).Focusable().TabStop(true).AccessibleName("More options");
            popup = MaterialRichTooltip.Create(anchor, open, () =>
            {
                builds++;
                apply = Stack(Text("Apply")).Focusable().TabStop(true).Clickable(() => actionInvoked = true).ClicksOnEnter()
                    .Role(Fuju.Accessibility.SemanticRole.Button).AccessibleName("Apply");
                return MaterialRichTooltip.Surface(Text("More information"), Text("Additional contextual detail."), apply, open.Close);
            });
            background = Stack(Text("Background")).Focusable().TabStop(true).Clickable(() => { })
                .Role(Fuju.Accessibility.SemanticRole.Button).AccessibleName("Background action");
            return Column(anchor, background).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        Assert.IsTrue(ui.Window.Tab());
        ui.RunUntilIdle();
        Assert.HasCount(1, ui.Window.Popups);
        Assert.IsTrue(ui.Window.Tab());
        Assert.AreSame(apply, popup.Popup?.FocusedNode, "Explicit keyboard open focuses the first popup action.");
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.IsTrue(actionInvoked);
        Assert.IsTrue(open.IsOpen, "An action can run without implicitly dismissing the rich tooltip.");
        ui.Press(Key.Escape);
        Assert.IsFalse(open.IsOpen);
        Assert.HasCount(1, ui.Window.Popups, "Escape requests exit but keeps the popup mounted during its animation.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        float exitMiddle = ui.Window.Popups[0].TestRenderer.Capture()[0, 0].A;
        Assert.IsTrue(exitMiddle < 255, "The mounted popup is visibly fading during Escape exit.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        Assert.IsEmpty(ui.Window.Popups);
        Assert.IsTrue(ReferenceEquals(anchor, ui.Host.FocusedNode));
        Assert.AreEqual(1, builds);

        open.Open();
        ui.RunUntilIdle();
        Assert.HasCount(1, ui.Window.Popups);
        Assert.AreEqual(2, builds, "Each reopen gets fresh content nodes.");
        Node closeButton = ui.FindAccessible(Fuju.Accessibility.SemanticRole.Button, "Close tooltip").Node!;
        Assert.IsTrue(ui.Press(Key.Tab));
        Assert.AreSame(closeButton, popup.Popup?.FocusedNode);
        Assert.IsTrue(ui.Press(Key.Enter));
        ui.RunUntilIdle();
        Assert.IsFalse(open.IsOpen, "The explicit Close action updates requested state immediately.");
        Assert.HasCount(1, ui.Window.Popups, "Explicit close keeps the popup mounted through exit.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Assert.IsEmpty(ui.Window.Popups);
    }

    [TestMethod]
    public void RichTooltipEntryFadesThroughIntermediateFrameAndRestartsAfterReopen()
    {
        Node anchor = null!;
        MaterialRichTooltipState open = new(true);
        PopupNode popup = null!;
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).Focusable().TabStop(true);
            popup = MaterialRichTooltip.Create(anchor, open,
                () => MaterialRichTooltip.Surface(Text("Title"), Text("Body"),
                    Stack(Text("Action")).Focusable().TabStop(true), open.Close));
            return Column(anchor).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        Node surface = popup.Popup?.Root ?? throw new AssertFailedException("Popup should mount.");
        float start = surface.GroupOpacity;
        Assert.IsTrue(start >= 0 && start < 1, $"entry starts translucent, got {start}");
        float startScale = open.VisualScale;
        Assert.IsTrue(startScale < 1, $"entry starts scaled, got {startScale}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        float middle = surface.GroupOpacity;
        Assert.IsTrue(middle > start && middle < 1, $"entry has a real intermediate opacity, got {middle}");
        float middleScale = open.VisualScale;
        Assert.IsTrue(middleScale > startScale && middleScale < 1, $"entry has a real intermediate scale, got {middleScale}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(130));
        Assert.AreEqual(1f, surface.GroupOpacity, 0.001f);
        Assert.AreEqual(1f, open.VisualScale, 0.001f);

        open.Close();
        Assert.IsFalse(open.IsOpen);
        Assert.HasCount(1, ui.Window.Popups);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        float exitOpacity = popup.Popup!.Root!.GroupOpacity;
        Assert.IsTrue(exitOpacity > 0 && exitOpacity < 1, $"exit opacity mid-frame {exitOpacity}");
        float exitScale = open.VisualScale;
        Assert.IsTrue(exitScale > .96f && exitScale < 1, $"exit scale mid-frame {exitScale}");
        open.Open();
        float interrupted = popup.Popup!.Root!.GroupOpacity;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(30));
        float reversed = popup.Popup!.Root!.GroupOpacity;
        Assert.IsTrue(reversed >= interrupted, $"reopen reverses continuously from {interrupted} to {reversed}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Assert.AreEqual(1f, popup.Popup!.Root!.GroupOpacity, .001f);
        Assert.AreEqual(1f, open.VisualScale, .001f);
    }

    [TestMethod]
    public void RichTooltipEntrySnapsToFinalOpacityWhenMotionIsReduced()
    {
        AppTheme.ReducesMotion = true;
        Node anchor = null!;
        PopupNode popup = null!;
        var state = new MaterialRichTooltipState(true);
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).Focusable().TabStop(true);
            popup = MaterialRichTooltip.Create(anchor, state,
                () => MaterialRichTooltip.Surface(Text("Title"), Text("Body"), Stack(Text("Action")).Focusable(), state.Close));
            return Column(anchor).Theme(MaterialTheme.Light);
        }, new Size(360, 240));
        Assert.AreEqual(1f, popup.Popup!.Root!.GroupOpacity, 0.001f);
        state.Close();
        ui.RunUntilIdle();
        Assert.IsEmpty(ui.Window.Popups, "Reduced motion exits synchronously without holding native lifetime.");
    }

    [TestMethod]
    public void HoverOpensAfterDelayCrossesAnchorToPopupAndClosesAfterGrace()
    {
        Node anchor = null!;
        Node other = null!;
        var state = new MaterialRichTooltipState();
        PopupNode popup = null!;
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Hover details")).MinWidth(100).MinHeight(40).Focusable();
            popup = MaterialRichTooltip.Create(anchor, state,
                () => MaterialRichTooltip.Surface(Text("Title"), Text("Detail"), Stack(Text("Action")).Focusable(), state.Close));
            other = Stack(Text("Other control")).Focusable().TabStop(true);
            return Column(anchor, other).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        ui.Focus(other);
        ui.Window.Move(UITest.CenterOf(anchor));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(499));
        Assert.IsEmpty(ui.Window.Popups);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1));
        Assert.HasCount(1, ui.Window.Popups);
        Assert.AreSame(other, ui.Host.FocusedNode, "Passive hover does not steal owner focus.");
        Rect tip = ui.Window.Popups[0].Placement.Bounds;
        Point gap = new(tip.X + tip.Width / 2, UITest.BoundsOf(anchor).Bottom + 2);
        ui.Window.Move(gap);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.HasCount(1, ui.Window.Popups, "Moving through the owner-window gap stays inside the grace period.");
        TestWindow popupWindow = ui.Window.Popups[0];
        Node tipRoot = popup.Popup!.Root!;
        popupWindow.Move(UITest.CenterOf(tipRoot));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.HasCount(1, ui.Window.Popups, "Moving from anchor to the actual popup cancels close grace.");
    }

    [TestMethod]
    public void NativeOutsideLightDismissIsImmediateAndDoesNotRestoreAnchorFocus()
    {
        Node anchor = null!, outside = null!;
        var state = new MaterialRichTooltipState(true);
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Open")).Focusable().TabStop(true);
            MaterialRichTooltip.Create(anchor, state,
                () => MaterialRichTooltip.Surface(Text("Title"), Text("Detail"), Stack(Text("Action")).Focusable(), state.Close));
            outside = Stack(Text("Outside")).Focusable().TabStop(true).Clickable(() => { });
            return Column(anchor, outside).Theme(MaterialTheme.Light);
        }, new Size(360, 240));
        ui.Focus(anchor);
        ui.Click(outside);
        Assert.IsEmpty(ui.Window.Popups, "Native outside light-dismiss does not wait for the exit animation.");
        Assert.IsFalse(state.IsOpen);
    }

    [TestMethod]
    public void RichTooltipRtlNarrowEdgePlacementStaysInsideAvailableWorkArea()
    {
        Node anchor = null!;
        var state = new MaterialRichTooltipState(true);
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Edge action")).MinWidth(72).MinHeight(40).Focusable();
            MaterialRichTooltip.Create(anchor, state, () => MaterialRichTooltip.Surface(
                Text("Helpful title"), Text("Rich tooltip content must wrap inside a narrow RTL work area."),
                Stack(Text("Action")).Focusable(), state.Close));
            return Column(Spacer().Height(70), anchor).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light);
        }, new Size(112, 360));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Rect anchorBounds = UITest.BoundsOf(anchor);
        Rect placement = ui.Window.Popups[0].Placement.Bounds;
        Assert.IsGreaterThanOrEqualTo(0, placement.X, $"popup left {placement.X}, width {placement.Width}, anchor {anchorBounds}");
        Assert.IsLessThanOrEqualTo(112, placement.Right, $"popup right {placement.Right}, width {placement.Width}, anchor {anchorBounds}");
        Assert.IsLessThanOrEqualTo(112, placement.Width, $"popup wider than work area: {placement}");
        Assert.IsTrue(placement.Bottom <= 360 && placement.Y >= 0,
            $"popup bounds X={placement.X}, Y={placement.Y}, W={placement.Width}, H={placement.Height}; anchor={anchorBounds}; work=112x360");
    }
}
