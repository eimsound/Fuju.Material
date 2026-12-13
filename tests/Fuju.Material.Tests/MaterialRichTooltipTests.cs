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
            popup = MaterialUI.RichTooltip(anchor, open, () =>
            {
                builds++;
                apply = Stack(Text("Apply")).Focusable().TabStop(true).Clickable(() => actionInvoked = true).ClicksOnEnter()
                    .Role(Fuju.Accessibility.SemanticRole.Button).AccessibleName("Apply");
                return MaterialUI.RichTooltipSurface(Text("Additional contextual detail."), Text("More information"), apply);
            });
            background = Stack(Text("Background")).Focusable().TabStop(true).Clickable(() => { })
                .Role(Fuju.Accessibility.SemanticRole.Button).AccessibleName("Background action");
            return Column(anchor, background).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        ui.RunUntilIdle();
        Assert.HasCount(1, ui.Window.Popups);
        Assert.AreSame(apply, popup.Popup?.FocusedNode, "Explicit keyboard open focuses the first popup action.");
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.IsTrue(actionInvoked);
        Assert.IsTrue(open.IsOpen, "An action can run without implicitly dismissing the rich tooltip.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        ui.Press(Key.Escape);
        Assert.IsFalse(open.IsOpen);
        Assert.HasCount(1, ui.Window.Popups, "Escape requests exit but keeps the popup mounted during its animation.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        float exitMiddle = ui.Window.Popups[0].TestRenderer.Capture()[0, 0].A;
        Assert.IsTrue(exitMiddle < 255, "The mounted popup is visibly fading during Escape exit.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.IsEmpty(ui.Window.Popups);
        Assert.IsTrue(ReferenceEquals(anchor, ui.Host.FocusedNode));
        Assert.AreEqual(1, builds);

        open.Open();
        ui.RunUntilIdle();
        Assert.HasCount(1, ui.Window.Popups);
        Assert.AreEqual(2, builds, "Each reopen gets fresh content nodes.");
        open.Close();
        Assert.HasCount(1, ui.Window.Popups, "Close keeps the popup mounted through exit.");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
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
            popup = MaterialUI.RichTooltip(anchor, open,
                () => MaterialUI.RichTooltipSurface(Text("Body"), Text("Title"),
                    Stack(Text("Action")).Focusable().TabStop(true)));
            return Column(anchor).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        Node surface = popup.Popup?.Root ?? throw new AssertFailedException("Popup should mount.");
        float start = surface.GroupOpacity;
        Assert.IsTrue(start >= 0 && start < 1, $"entry starts translucent, got {start}");
        float startScale = open.VisualScale;
        Assert.IsTrue(startScale < 1, $"entry starts scaled, got {startScale}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        float middle = surface.GroupOpacity;
        Assert.IsTrue(middle > start && middle < 1, $"entry has a real intermediate opacity, got {middle}");
        float middleScale = open.VisualScale;
        Assert.IsTrue(middleScale > startScale && middleScale < 1, $"entry has a real intermediate scale, got {middleScale}");
        Assert.AreEqual(0.8f, startScale, 0.03f, "Tooltip.kt, animateTooltip: the scale enters from 0.8");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.AreEqual(1f, surface.GroupOpacity, 0.001f);
        Assert.AreEqual(1f, open.VisualScale, 0.001f);

        open.Close();
        Assert.IsFalse(open.IsOpen);
        Assert.HasCount(1, ui.Window.Popups);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        float exitOpacity = popup.Popup!.Root!.GroupOpacity;
        Assert.IsTrue(exitOpacity > 0 && exitOpacity < 1, $"exit opacity mid-frame {exitOpacity}");
        float exitScale = open.VisualScale;
        Assert.IsTrue(exitScale > .8f && exitScale < 1, $"exit scale mid-frame {exitScale}");
        open.Open();
        float interrupted = popup.Popup!.Root!.GroupOpacity;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(30));
        float reversed = popup.Popup!.Root!.GroupOpacity;
        Assert.IsTrue(reversed >= interrupted, $"reopen reverses continuously from {interrupted} to {reversed}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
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
            popup = MaterialUI.RichTooltip(anchor, state,
                () => MaterialUI.RichTooltipSurface(Text("Body"), Text("Title"), Stack(Text("Action")).Focusable()));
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
            popup = MaterialUI.RichTooltip(anchor, state,
                () => MaterialUI.RichTooltipSurface(Text("Detail"), Text("Title"), Stack(Text("Action")).Focusable()));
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
            MaterialUI.RichTooltip(anchor, state,
                () => MaterialUI.RichTooltipSurface(Text("Detail"), Text("Title"), Stack(Text("Action")).Focusable()));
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
            MaterialUI.RichTooltip(anchor, state, () => MaterialUI.RichTooltipSurface(
                Text("Rich tooltip content must wrap inside a narrow RTL work area."), Text("Helpful title"),
                Stack(Text("Action")).Focusable()));
            return Column(Spacer().Height(70), anchor).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light);
        }, new Size(112, 360));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Rect anchorBounds = UITest.BoundsOf(anchor);
        Rect placement = ui.Window.Popups[0].Placement.Bounds;
        Assert.IsGreaterThanOrEqualTo(0, placement.X, $"popup left {placement.X}, width {placement.Width}, anchor {anchorBounds}");
        Assert.IsLessThanOrEqualTo(112, placement.Right, $"popup right {placement.Right}, width {placement.Width}, anchor {anchorBounds}");
        Assert.IsLessThanOrEqualTo(112, placement.Width, $"popup wider than work area: {placement}");
        Assert.IsTrue(placement.Bottom <= 360 && placement.Y >= 0,
            $"popup bounds X={placement.X}, Y={placement.Y}, W={placement.Width}, H={placement.Height}; anchor={anchorBounds}; work=112x360");
    }

    [TestMethod]
    public void KeyboardFocusOpensTheRichTooltipAndLeavingTheAnchorDismissesIt()
    {
        Node anchor = null!, other = null!, action = null!;
        int pressed = 0, acted = 0;
        var state = new MaterialRichTooltipState();
        PopupNode popup = null!;
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).MinWidth(100).MinHeight(40).Focusable().TabStop(true).Clickable(() => pressed++);
            popup = MaterialUI.RichTooltip(anchor, state, () => MaterialUI.RichTooltipSurface(Text("Detail"), Text("Title"),
                action = Stack(Text("Action")).Focusable().TabStop(true).Clickable(() => acted++).ClicksOnEnter()));
            other = Stack(Text("Other control")).Focusable().TabStop(true);
            return Column(anchor, other).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        ui.Click(anchor);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        ui.Window.Move(new Point(300, 200));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(1, pressed);
        Assert.IsFalse(state.IsOpen, "a focus that a press gave does not open the tooltip");
        ui.Focus(other);

        Assert.IsTrue(ui.Window.Tab());
        Assert.AreSame(anchor, ui.Host.FocusedNode);
        Assert.IsTrue(state.IsOpen, "BasicTooltip.kt, keyboardBehavior: the tooltip shows when the anchor is keyboard focused");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(2000));
        Assert.HasCount(1, ui.Window.Popups, "it stays while the anchor keeps the focus");
        Assert.AreSame(anchor, ui.Host.FocusedNode, "the focus stays on the anchor");

        ui.Press(Key.Enter);
        Assert.AreEqual(2, pressed, "the anchor is still pressed from the keyboard under its tooltip");
        Assert.IsTrue(ui.Press(Key.Tab));
        Assert.AreSame(action, popup.Popup?.FocusedNode, "Tab moves from the anchor into the tooltip's action");
        ui.Press(Key.Enter);
        Assert.AreEqual(1, acted);
        Assert.AreEqual(2, pressed);
        Assert.IsTrue(state.IsOpen, "the tooltip stays while the focus is in it");

        ui.Press(Key.Escape);
        Assert.IsFalse(state.IsOpen, "Escape dismisses it");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.IsEmpty(ui.Window.Popups);
    }

    [TestMethod]
    public void AFocusOpenedRichTooltipLeavesWhenTheAnchorLosesTheFocus()
    {
        Node anchor = null!, other = null!;
        var state = new MaterialRichTooltipState();
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).MinWidth(100).MinHeight(40).Focusable().TabStop(true);
            MaterialUI.RichTooltip(anchor, state, () => MaterialUI.RichTooltipSurface(Text("Detail")));
            other = Stack(Text("Other control")).Focusable().TabStop(true);
            return Column(anchor, other).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        Assert.IsTrue(ui.Window.Tab());
        Assert.AreSame(anchor, ui.Host.FocusedNode);
        Assert.IsTrue(state.IsOpen);
        ui.Focus(other);
        Assert.IsFalse(state.IsOpen, "BasicTooltip.kt, keyboardBehavior: losing the focus dismisses the tooltip");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.IsEmpty(ui.Window.Popups);
    }

    [TestMethod]
    public void TheRichTooltipIsLaidOutShapedAndSetAsRichTooltipIs()
    {
        AppTheme.ReducesMotion = true;
        Node anchor = null!;
        TextNode title = null!, text = null!, label = null!;
        var state = new MaterialRichTooltipState(true);
        PopupNode popup = null!;
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).MinWidth(100).MinHeight(40).Focusable();
            popup = MaterialUI.RichTooltip(anchor, state, () => MaterialUI.RichTooltipSurface(
                text = Text("Supporting text"), title = Text("Title"),
                Stack(label = Text("Action")).Focusable().TestId("action")));
            return Column(anchor).Theme(MaterialTheme.Light);
        }, new Size(480, 320));
        ui.RunUntilIdle();

        Node surface = title.Parent!.Parent!;
        Rect bounds = UITest.BoundsOf(surface);
        Rect titleBounds = UITest.BoundsOf(title), textBounds = UITest.BoundsOf(text), labelBounds = UITest.BoundsOf(label);
        Assert.AreEqual(bounds.X + 16, titleBounds.X, 0.01f, "RichTooltipHorizontalPadding");
        Assert.AreEqual(bounds.X + 16, textBounds.X, 0.01f);
        Assert.AreEqual(bounds.X + 16, labelBounds.X, 0.01f);
        Assert.AreEqual(textBounds.Width + 32, bounds.Width, 0.01f, "the tooltip wraps its widest line and the padding");
        // TitleSmall and BodyMedium are 20 dp lines, LabelLarge too: the baselines at 28 and 24 put the title's line
        // 28 - baseline down and the text's line 24 - baseline under the title's box.
        float titleBaseline = title.FirstLine.Baseline, textBaseline = text.FirstLine.Baseline;
        Assert.AreEqual(bounds.Y + 28 - titleBaseline, titleBounds.Y, 0.01f, "HeightToSubheadFirstLine");
        Assert.AreEqual(titleBounds.Bottom + 24 - textBaseline, textBounds.Y, 0.01f, "HeightFromSubheadToTextFirstLine");
        Assert.AreEqual(textBounds.Bottom + 16, labelBounds.Y, 0.01f, "TextBottomPadding");
        Assert.AreEqual(textBounds.Bottom + 16 + 36, bounds.Bottom, 0.01f, "ActionLabelMinHeight");

        // RichTooltipTokens.ContainerShape, CornerMedium: 4 px in from the corner is inside a 12 px corner and would be
        // outside a 16 px one.
        var image = ui.Window.Popups[0].TestRenderer.Capture();
        var inside = image[(int)bounds.X + 8, (int)bounds.Y + 8];
        var corner = image[(int)bounds.X + 4, (int)bounds.Y + 4];
        Assert.AreEqual(255, inside.A);
        Assert.AreEqual(inside, corner, "the container reaches 4 px from its corner");
        Assert.AreNotEqual(inside, image[(int)bounds.X + 1, (int)bounds.Y + 1], "and is rounded");
    }

    [TestMethod]
    public void TabLeavesAFocusOpenedRichTooltip()
    {
        Node anchor = null!, other = null!, action = null!;
        var plain = new MaterialRichTooltipState();
        using (UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).MinWidth(100).MinHeight(40).Focusable().TabStop(true);
            MaterialUI.RichTooltip(anchor, plain, () => MaterialUI.RichTooltipSurface(Text("Detail")));
            other = Stack(Text("Other control")).Focusable().TabStop(true);
            return Column(anchor, other).Theme(MaterialTheme.Light);
        }, new Size(360, 240)))
        {
            Assert.IsTrue(ui.Window.Tab());
            Assert.IsTrue(plain.IsOpen);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.HasCount(1, ui.Window.Popups);
            ui.Press(Key.Tab);
            Assert.AreSame(other, ui.Host.FocusedNode, "Tab moves on from the anchor of a tooltip that has nothing to focus");
            Assert.IsFalse(plain.IsOpen);
        }

        var state = new MaterialRichTooltipState();
        PopupNode popup = null!;
        using (UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).MinWidth(100).MinHeight(40).Focusable().TabStop(true);
            popup = MaterialUI.RichTooltip(anchor, state, () => MaterialUI.RichTooltipSurface(Text("Detail"), null,
                action = Stack(Text("Action")).Focusable().TabStop(true)));
            other = Stack(Text("Other control")).Focusable().TabStop(true);
            return Column(anchor, other).Theme(MaterialTheme.Light);
        }, new Size(360, 240)))
        {
            Assert.IsTrue(ui.Window.Tab());
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            ui.Press(Key.Tab);
            Assert.AreSame(action, popup.Popup?.FocusedNode);
            ui.Press(Key.Tab);
            Assert.AreSame(other, ui.Host.FocusedNode, "Tab moves on from the tooltip's last control");
            Assert.IsFalse(state.IsOpen);
        }
    }

    [TestMethod]
    public void HoverStillOpensTheRichTooltipAfterAFocusOpenedOneWasDismissed()
    {
        Node anchor = null!, other = null!;
        int pressed = 0;
        var state = new MaterialRichTooltipState();
        using UITest ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Details")).MinWidth(100).MinHeight(40).Focusable().TabStop(true).Clickable(() => pressed++);
            MaterialUI.RichTooltip(anchor, state, () => MaterialUI.RichTooltipSurface(Text("Detail")));
            other = Stack(Text("Other control")).Focusable().TabStop(true);
            return Column(anchor, other).Theme(MaterialTheme.Light);
        }, new Size(360, 240));

        Assert.IsTrue(ui.Window.Tab());
        Assert.IsTrue(state.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.HasCount(1, ui.Window.Popups);
        ui.Press(Key.Escape);
        Assert.IsFalse(state.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.IsEmpty(ui.Window.Popups);
        ui.Focus(other);

        ui.Window.Move(UITest.CenterOf(anchor));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.IsTrue(state.IsOpen, "the pointer opens the tooltip again");
        ui.Press(Key.Enter);
        Assert.AreEqual(0, pressed, "Enter presses the anchor only while the anchor has the focus");
    }
}
