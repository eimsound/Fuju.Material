using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialTooltipBoxTests
{
    [TestMethod]
    public void HoveringAPlainTooltipLeavesTheKeyboardInTheEditorUntilTheMouseLeaves()
    {
        var state = new MaterialTooltipState();
        TextEditorNode editor = TextField("");
        Node button = MaterialUI.TextButton("Save", static () => { });
        PopupNode popup = MaterialUI.TooltipBox(button, state,
            () => MaterialUI.PlainTooltipSurface(Text("Store the draft")));
        using var ui = UITest.Mount(() => Column(editor, button).Theme(MaterialTheme.Light), new Size(420, 320));
        Assert.IsTrue(ui.Focus(editor));
        ui.Window.Move(UITest.CenterOf(button));
        ui.RunUntilIdle();
        Assert.IsTrue(state.IsOpen);
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        Assert.IsTrue(state.IsOpen, "a mouse hover lasts for the entire visit");
        Assert.IsNull(popup.Popup!.FocusedNode);
        ui.Type("Thursday");
        Assert.AreEqual("Thursday", editor.Text, "the tooltip does not intercept text input");
        ui.Window.Move(new Point(415, 310));
        ui.RunUntilIdle();
        Assert.IsFalse(state.IsOpen);
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
    }

    [TestMethod]
    public void ASecondShowRestartsTheTimeoutAndClosingCancelsIt()
    {
        var state = new MaterialTooltipState();
        Node anchor = MaterialUI.TextButton("Save", static () => { });
        MaterialUI.TooltipBox(anchor, state, () => MaterialUI.PlainTooltipSurface(Text("Saved")),
            enableUserInput: false);
        using var ui = UITest.Mount(() => Column(anchor), new Size(380, 240));
        ui.AdvanceTime(TimeSpan.FromMinutes(3));
        state.Open();
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1100));
        state.Open();
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1499));
        Assert.IsTrue(state.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1));
        Assert.IsFalse(state.IsOpen, "BasicTooltipDefaults.TooltipDuration is 1500 ms from the last request");
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
        state.Open();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(50));
        state.Close();
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
        Assert.IsFalse(ui.Host.Clock.IsRunning);
    }

    [TestMethod]
    public void AnAnchoredPlainSurfaceUsesItsOwnRolesAndPointsBackAtTheButton()
    {
        var state = new MaterialTooltipState(initiallyOpen: true, isPersistent: true);
        Node anchor = MaterialUI.TextButton("Share", static () => { });
        PopupNode popup = MaterialUI.TooltipBox(anchor, state, () => MaterialUI.PlainTooltipSurface(
            Text("Share a private link with your team").Wrap(), showCaret: true, maxWidth: 128,
            containerColor: MaterialColors.TertiaryContainer, contentColor: MaterialColors.OnTertiaryContainer),
            MaterialTooltipAnchorPosition.End, spacing: 12);
        using var ui = UITest.Mount(() => Stack(anchor).AlignItems(Align.Center).Direction(LayoutDirection.RightToLeft)
            .Theme(MaterialTheme.Light), new Size(580, 320));
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        Assert.IsTrue(state.IsOpen);
        Assert.AreEqual(PopupSide.Left, popup.Side);
        Assert.AreEqual(SemanticRole.Tooltip, ui.FindAccessible(SemanticRole.Tooltip).Role);
        Rect bounds = UITest.BoundsOf(popup.Popup!.Root!);
        Assert.IsTrue(bounds.Width is >= 40 and <= 128 && bounds.Height > 24);
        Image image = ui.Window.Popups.Single().TestRenderer.Capture();
        Pixel fill = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.TertiaryContainer));
        int middle = (int)(bounds.Top + bounds.Height / 2);
        Assert.IsTrue(Pixel.Distance(image[(int)bounds.Right + 3, middle], fill) <= 2,
            "the caret follows the final side and container colour");
        Assert.IsTrue(Pixel.Distance(image[(int)bounds.Left + 6, (int)bounds.Top + 2], fill) <= 2);
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(state.IsOpen);
    }

    [TestMethod]
    public void RemovingAnAnchorDismissesItsHoverHintEvenWhenTheButtonIsReused()
    {
        var show = new Signal<bool>(true);
        var state = new MaterialTooltipState();
        Node anchor = MaterialUI.TextButton("Read", static () => { });
        MaterialUI.TooltipBox(anchor, state, () => MaterialUI.PlainTooltipSurface(Text("Read later")));
        using var ui = UITest.Mount(() => Column(Dynamic(() => show.Value ? anchor : Text("Away"))),
            new Size(420, 240));
        ui.Window.Move(UITest.CenterOf(anchor));
        ui.RunAnimations();
        Assert.IsTrue(state.IsOpen);
        show.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(state.IsOpen);
        ui.Window.Move(new Point(400, 200));
        show.Value = true;
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
        ui.Window.Move(UITest.CenterOf(anchor));
        ui.RunAnimations();
        Assert.HasCount(1, ui.Window.Popups);
    }

    [TestMethod]
    public void AKeyboardFocusedAnchorKeepsItsTooltipUntilFocusLeaves()
    {
        var state = new MaterialTooltipState();
        Node before = MaterialUI.TextButton("Back", static () => { });
        Node anchor = MaterialUI.TextButton("Send", static () => { });
        Node after = MaterialUI.TextButton("Next", static () => { });
        MaterialUI.TooltipBox(anchor, state, () => MaterialUI.PlainTooltipSurface(Text("Send the document")));
        using var ui = UITest.Mount(() => Column(before, anchor, after), new Size(360, 260));
        Assert.IsTrue(ui.Focus(before));
        ui.Press(Key.Tab);
        Assert.IsTrue(anchor.IsFocused);
        ui.RunUntilIdle();
        Assert.IsTrue(state.IsOpen, "keyboard focus shows the tooltip");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1900));
        Assert.IsTrue(state.IsOpen, "PreventUserInput is not dismissed by the timeout");
        ui.Press(Key.Tab);
        ui.RunUntilIdle();
        Assert.IsTrue(after.IsFocused);
        Assert.IsFalse(state.IsOpen, "leaving the anchor dismisses it");

        state.Open();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1500));
        Assert.IsFalse(state.IsOpen, "a programmatic show still times out");
    }

    [TestMethod]
    public void APlainHoldConsumesThePressAndTimesOutOnceWithoutFiringTheButton()
    {
        var state = new MaterialTooltipState();
        int clicks = 0;
        Node anchor = MaterialUI.TextButton("Send", () => clicks++);
        MaterialUI.TooltipBox(anchor, state, () => MaterialUI.PlainTooltipSurface(Text("Send the document")));
        using var ui = UITest.Mount(() => Column(anchor), new Size(360, 260));
        Point at = UITest.CenterOf(anchor);
        ui.Window.TouchDown(at);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(499));
        Assert.IsFalse(state.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1));
        Assert.IsTrue(state.IsOpen);
        ui.Window.TouchUp(at);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.IsTrue(state.IsOpen);
        Assert.AreEqual(0, clicks);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.IsFalse(state.IsOpen);
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
    }

    [TestMethod]
    public void ALongHoldKeepsThePlainHintUntilTheFingerLifts()
    {
        var state = new MaterialTooltipState();
        int clicks = 0;
        Node anchor = MaterialUI.TextButton("Send", () => clicks++);
        MaterialUI.TooltipBox(anchor, state, () => MaterialUI.PlainTooltipSurface(Text("Send the document")));
        using var ui = UITest.Mount(() => Column(anchor), new Size(360, 260));
        Point at = UITest.CenterOf(anchor);
        ui.Window.TouchDown(at);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsTrue(state.IsOpen);
        // Source: Tooltip.kt, TooltipStateImpl.show with PreventUserInput times out without dismissing, and
        // internal/BasicTooltip.kt, handleGestures dismisses once the long press ends.
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        Assert.IsTrue(state.IsOpen, "the hint stays while the finger is down");
        ui.Window.TouchUp(at);
        ui.RunUntilIdle();
        Assert.IsFalse(state.IsOpen, "lifting after the timeout dismisses it at once");
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
        Assert.AreEqual(0, clicks);

        ui.Window.TouchDown(at);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        ui.Window.TouchUp(at);
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.IsTrue(state.IsOpen, "a short hold keeps the hint for the timeout");
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.IsFalse(state.IsOpen, "a short hold still times out");
        ui.RunAnimations();

        ui.Window.TouchDown(at);
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        state.Open();
        ui.Window.TouchUp(at);
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.IsTrue(state.IsOpen, "Open() during a hold restarts the timeout instead of waiting for the finger");
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.IsFalse(state.IsOpen);
    }

    [TestMethod]
    public void LiftingAfterALongHoldLeavesARichTooltipOpen()
    {
        var state = new MaterialRichTooltipState();
        Node anchor = MaterialUI.FilledButton("Send", static () => { });
        MaterialUI.RichTooltip(anchor, state, () => MaterialUI.RichTooltipSurface(Text("Send this draft")));
        using var ui = UITest.Mount(() => Column(anchor), new Size(420, 360));
        Point at = UITest.CenterOf(anchor);
        ui.Window.TouchDown(at);
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.Window.TouchUp(at);
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        Assert.IsTrue(state.IsOpen, "a persistent tooltip waits to be dismissed");
    }

    [TestMethod]
    public void AssistiveTechnologyCanShowAndHideTheHintWithoutActivatingItsAnchor()
    {
        int clicks = 0;
        var state = new MaterialTooltipState();
        Node button = MaterialUI.TextButton("Send", () => clicks++);
        MaterialUI.TooltipBox(button, state, () => MaterialUI.PlainTooltipSurface(Text("Send the draft")));
        using var ui = UITest.Mount(() => Column(button), new Size(380, 210));
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Send"), SemanticAction.ShowTooltip));
        ui.RunUntilIdle();
        Assert.IsTrue(state.IsOpen);
        Assert.AreEqual(SemanticRole.Tooltip, ui.FindAccessible(SemanticRole.Tooltip).Role);
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Send"), SemanticAction.HideTooltip));
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
        Assert.AreEqual(0, clicks);
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Send"), SemanticAction.Click));
        Assert.AreEqual(1, clicks);
    }

    [TestMethod]
    public void AKeyboardHintLeavesTheAnchorInTheTabOrder()
    {
        var state = new MaterialTooltipState();
        TextEditorNode first = TextField("");
        Node other = MaterialUI.TextButton("Send", static () => { });
        MaterialUI.TooltipBox(first, state, () => MaterialUI.PlainTooltipSurface(Text("Enter a folder name")));
        using var ui = UITest.Mount(() => Column(first, other), new Size(330, 220));
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(state.IsOpen);
        Assert.AreSame(first, ui.Host.FocusedNode);
        ui.Type("Trip");
        Assert.AreEqual("Trip", first.Text, "a keyboard hint leaves typing with the focused editor");
        Assert.IsTrue(ui.Tab());
        Assert.AreSame(other, ui.Host.FocusedNode);
        Assert.IsFalse(state.IsOpen);
        ui.RunAnimations();
        Assert.IsEmpty(ui.Window.Popups);
    }
}
