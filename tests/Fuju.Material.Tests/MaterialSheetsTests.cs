using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSheetsTests
{
    [TestMethod]
    public void BottomSheetFocusesInteractiveContentAndEscapeRestoresTriggerFocus()
    {
        MaterialSheetSession? sheet = null;
        Node hidden = Stack(Text("Hidden")).Focusable().Role(SemanticRole.Button).AccessibleName("Hidden action");
        hidden.IsVisible = false;
        Node disabled = Stack(Text("Disabled")).Focusable().Enabled(false).Role(SemanticRole.Button).AccessibleName("Disabled action");
        Node action = Stack(Text("Inside")).MinHeight(48).Clickable(() => { }).Focusable().Role(SemanticRole.Button).AccessibleName("Inside action");
        Node trigger = Trigger("Open", () => sheet = MaterialBottomSheet.Show(WindowHost.Current!, Row(hidden, disabled, action), "Options"));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        Assert.IsTrue(ui.Focus(trigger));
        ui.Click(trigger);
        Assert.AreSame(action, ui.Host.FocusedNode, "opening automatically focuses the first interactive sheet item");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Options").Node);
        ui.Press(Key.Tab);
        Assert.AreSame(ui.FindByTestId("material-sheet-close"), ui.Host.FocusedNode, "Tab advances to the visible close action inside the modal");
        ui.Press(Key.Tab);
        Assert.AreSame(action, ui.Host.FocusedNode, "Tab wraps inside the modal focus scope");
        ui.Window.Press(Key.Tab, KeyModifiers.Shift);
        Assert.AreSame(ui.FindByTestId("material-sheet-close"), ui.Host.FocusedNode, "Shift+Tab wraps backward inside the modal focus scope");
        ui.Press(Key.Escape);
        Assert.IsFalse(sheet!.IsOpen, "Escape dismisses the modal sheet");
        Assert.IsTrue(trigger.IsFocused, "Escape returns focus to the opener");
    }

    [TestMethod]
    public void ScrimClickDismissesOnceRestoresFocusAndDoesNotActivateBackground()
    {
        MaterialSheetSession? sheet = null;
        int callbacks = 0, backgroundClicks = 0;
        Node trigger = Trigger("Open", () => sheet = MaterialBottomSheet.Show(WindowHost.Current!, Stack(Text("No controls")), "Notice", () => callbacks++));
        Node background = Stack(Text("Behind")).MinHeight(64).Clickable(() => backgroundClicks++);
        using var ui = UITest.Mount(() => Column(trigger, background), new Size(480, 640));
        ui.Focus(trigger);
        Rect backgroundBounds = UITest.BoundsOf(background);
        ui.Click(trigger);
        Assert.AreSame(ui.FindByTestId("material-bottom-sheet"), ui.Host.FocusedNode, "a sheet without interactive content receives focus itself");
        Rect sheetBounds = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        Assert.IsTrue(backgroundBounds.Y < sheetBounds.Y || backgroundBounds.Bottom > sheetBounds.Bottom,
            $"background point should lie outside sheet: background={backgroundBounds}, sheet={sheetBounds}");
        ui.Window.Click(new Point(backgroundBounds.X + backgroundBounds.Width / 2, backgroundBounds.Y + backgroundBounds.Height / 2));
        Assert.IsFalse(sheet!.IsOpen, "clicking the real scrim area dismisses");
        Assert.AreEqual(1, callbacks);
        Assert.AreEqual(0, backgroundClicks, "the modal scrim consumes input over the underlying content");
        Assert.IsTrue(trigger.IsFocused, "scrim dismissal restores focus");
        sheet.Close();
        Assert.AreEqual(1, callbacks, "dismiss callback is invoked at most once");
    }

    [TestMethod]
    public void BottomAndSideSheetsRespectBoundsAndMirrorInRtl()
    {
        MaterialSheetSession? bottom = null;
        Node trigger = Trigger("Bottom", () => bottom = MaterialBottomSheet.Show(WindowHost.Current!, Stack(Text("Tall")), "Bottom"));
        using (var ui = UITest.Mount(() => Column(trigger), new Size(480, 640)))
        {
            ui.Click(trigger);
            Rect panel = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
            Assert.AreEqual(480f, panel.Width, .1f);
            Assert.AreEqual(640f, panel.Bottom, .1f, "bottom sheet is attached to the viewport bottom");
            Assert.AreEqual(0f, panel.X, .1f, "narrow viewport constrains sheet width without overflow");
            bottom!.Close();
        }

        bottom = null;
        trigger = Trigger("Wide bottom", () => bottom = MaterialBottomSheet.Show(WindowHost.Current!, Stack(Text("Wide")), "Wide"));
        using (var wide = UITest.Mount(() => Column(trigger), new Size(800, 600)))
        {
            wide.Click(trigger);
            Rect panel = UITest.BoundsOf(wide.FindByTestId("material-bottom-sheet"));
            Assert.AreEqual(640f, panel.Width, .1f);
            Assert.AreEqual(80f, panel.X, .1f, "wide bottom sheet is horizontally centered at its maximum width");
            Assert.AreEqual(600f, panel.Bottom, .1f);
            bottom!.Close();
        }

        AssertSideGeometry(rightToLeft: false, expectedTrailing: true);
        AssertSideGeometry(rightToLeft: true, expectedTrailing: false);
    }

    [TestMethod]
    public void BottomHandleDragDismissesDownwardAndSideHandleDismissesOutward()
    {
        MaterialSheetSession? bottom = null;
        Node trigger = Trigger("Open", () => bottom = MaterialBottomSheet.Show(WindowHost.Current!, Row(Stack(Text("Inside")).MinHeight(48).Clickable(() => { }))));
        using (var ui = UITest.Mount(() => Column(trigger), new Size(480, 640)))
        {
            ui.Click(trigger);
            Rect panel = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
            ui.Drag(ui.FindByTestId("material-bottom-sheet"), new Point(panel.X + panel.Width / 2, panel.Bottom + 150));
            Assert.IsFalse(bottom!.IsOpen);
        }

        MaterialSheetSession? side = null;
        trigger = Trigger("Open side", () => side = MaterialSideSheet.ShowModal(WindowHost.Current!, Row(Stack(Text("Inside")).MinHeight(48).Clickable(() => { })), rightToLeft: true));
        using var rtl = UITest.Mount(() => Column(trigger), new Size(480, 640));
        rtl.Click(trigger);
        Rect sidePanel = UITest.BoundsOf(rtl.FindByTestId("material-side-sheet"));
        rtl.Drag(rtl.FindByTestId("material-side-sheet"), new Point(sidePanel.X - 150, sidePanel.Y + sidePanel.Height / 2));
        Assert.IsFalse(side!.IsOpen, "RTL side sheet dismisses by dragging outward toward the left edge");
    }

    [TestMethod]
    public void SameContentCanReopenAndCloseIsIdempotent()
    {
        Node content = Row(Stack(Text("Reusable")).Focusable().Role(SemanticRole.Button).AccessibleName("Reusable"));
        MaterialSheetSession? session = null;
        Node trigger = Trigger("Open", () => session = MaterialBottomSheet.Show(WindowHost.Current!, content, "Reusable sheet"));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Click(trigger); session!.Close(); session.Close(); session.Dispose();
        Assert.IsTrue(trigger.IsFocused);
        ui.Click(trigger);
        Assert.IsTrue(session!.IsOpen, "the same detached content node can be presented again");
        session.Dispose();
    }

    [TestMethod]
    public void BottomAndSideSheetsScrollTallContentToAnInteractiveLastItemInShortWindows()
    {
        AssertLastItemReachable(isSide: false);
        AssertLastItemReachable(isSide: true);
    }

    [TestMethod]
    public void StandardSideSheetMirrorsAndStaysWithinWideAndNarrowViewports()
    {
        AssertSideGeometry(rightToLeft: false, expectedTrailing: true);
        AssertSideGeometry(rightToLeft: true, expectedTrailing: false);
    }

    [TestMethod]
    public void StandardSideSheetCloseInvokesCallerAndPanelActivationDoesNotDismissModal()
    {
        int standardCloses = 0;
        Node panel = MaterialSideSheet.Standard(Stack(Text("Body")), Stack(Text("Side")), () => standardCloses++);
        using (var standard = UITest.Mount(() => panel, new Size(480, 300)))
        {
            standard.Click(standard.FindByTestId("material-sheet-close"));
            Assert.AreEqual(1, standardCloses, "standard side sheet close button calls the supplied callback");
        }
        MaterialSheetSession? modal = null;
        int insideClicks = 0;
        Node action = Stack(Text("Inside action")).MinHeight(48).Clickable(() => insideClicks++).Focusable()
            .Role(SemanticRole.Button).AccessibleName("Inside action");
        Node trigger = Trigger("Open side", () => modal = MaterialSideSheet.ShowModal(WindowHost.Current!, Row(action)));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 400));
        ui.Click(trigger); ui.Click(action);
        Assert.AreEqual(1, insideClicks);
        Assert.IsTrue(modal!.IsOpen, "an in-panel action does not pass through or dismiss the sheet");
        modal.Close();
    }

    [TestMethod]
    public void ModalSideSheetInheritsRtlForPlacementAndOutwardDrag()
    {
        MaterialSheetSession? session = null;
        Node trigger = Trigger("Open RTL side", () => session = MaterialSideSheet.ShowModal(WindowHost.Current!, Row(Stack(Text("Side body")).MinHeight(48).Focusable())));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 360));
        ui.Host.Direction = LayoutDirection.RightToLeft;
        ui.Click(trigger);
        Rect panel = UITest.BoundsOf(ui.FindByTestId("material-side-sheet"));
        Assert.AreEqual(0f, panel.X, .1f, "inherited RTL places the modal side sheet at the physical left edge");
        ui.Drag(ui.FindByTestId("material-side-sheet"), new Point(panel.Right + 120, panel.Y + panel.Height / 2));
        Assert.IsTrue(session!.IsOpen, "dragging inward from the left edge does not dismiss");
        ui.Drag(ui.FindByTestId("material-side-sheet"), new Point(panel.X - 120, panel.Y + panel.Height / 2));
        Assert.IsFalse(session.IsOpen, "dragging outward follows the same inherited RTL direction");
    }

    private static void AssertSideGeometry(bool rightToLeft, bool expectedTrailing)
    {
        Node content = Stack(Text("Content")).Width(200).Height(100);
        Node sheet = Stack(Text("Panel")).Width(100).Height(100);
        using (var ui = UITest.Mount(() => MaterialSideSheet.Standard(content, sheet, () => { }, rightToLeft), new Size(400, 200)))
        {
            Rect body = UITest.BoundsOf(content), panel = UITest.BoundsOf(sheet);
            Assert.IsTrue(expectedTrailing ? panel.X > body.X : panel.X < body.X, $"side position must mirror: body=({body.X},{body.Y},{body.Width},{body.Height}), panel=({panel.X},{panel.Y},{panel.Width},{panel.Height})");
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Side sheet").Node, "standard sheet retains the documented Dialog role without modal presentation");
        }
        content = Stack(Text("Content")).Width(200).Height(100);
        sheet = Stack(Text("Panel")).Width(100).Height(100);
        using var narrow = UITest.Mount(() => MaterialSideSheet.Standard(content, sheet, () => { }, rightToLeft), new Size(240, 200));
        Rect c = UITest.BoundsOf(content), s = UITest.BoundsOf(sheet);
        Assert.IsTrue(c.X >= 0 && s.X >= 0 && c.Right <= 240 && s.Right <= 240, $"narrow standard sheet does not overflow: content={c}, sheet={s}");
    }

    private static void AssertLastItemReachable(bool isSide)
    {
        int activated = 0;
        Node last = Stack(Text("Last option")).MinHeight(48).Clickable(() => activated++).Focusable()
            .Role(SemanticRole.Button).AccessibleName("Last option").TestId("sheet-last-option");
        Node content = Column(Enumerable.Range(0, 12).Select(i => (Node)Stack(Text($"Option {i}")).MinHeight(48)).Append(last).ToArray());
        MaterialSheetSession? session = null;
        Node trigger = Trigger("Open", () => session = isSide
            ? MaterialSideSheet.ShowModal(WindowHost.Current!, content, "Options")
            : MaterialBottomSheet.Show(WindowHost.Current!, content, "Options"));
        using var ui = UITest.Mount(() => Column(trigger), new Size(360, 190));
        ui.Click(trigger);
        ScrollViewNode scroll = (ScrollViewNode)ui.FindByTestId("material-sheet-scroll");
        ui.Scroll(scroll, 0, 2000);
        Rect lastBounds = UITest.BoundsOf(last), scrollBounds = UITest.BoundsOf(scroll);
        Assert.IsTrue(lastBounds.Bottom <= scrollBounds.Bottom + 1,
            $"last item is brought into the short viewport (side={isSide}): last=({lastBounds.X},{lastBounds.Y},{lastBounds.Width},{lastBounds.Height}), scroll=({scrollBounds.X},{scrollBounds.Y},{scrollBounds.Width},{scrollBounds.Height}), offsetY={scroll.ScrollOffset.Y}");
        ui.Click(last);
        Assert.AreEqual(1, activated, $"last item can be activated (side={isSide})");
        session!.Close();
    }

    private static Node Trigger(string label, Action click) => Stack(Text(label)).MinHeight(48).Clickable(click).Focusable().Role(SemanticRole.Button).AccessibleName(label);
}
