using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSheetsTests
{
    [TestInitialize]
    public void UseSynchronousMotionForLegacyCases() => AppTheme.ReducesMotion = true;

    [TestCleanup]
    public void RestoreMotionPreference() => AppTheme.ReducesMotion = null;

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
        // The reference's close action is the scrim, described as "Close Options": it is inside the modal's focus scope
        // and a screen reader can reach it, while Escape stays the keyboard's way out.
        Node scrim = ui.FindByTestId("material-sheet-scrim");
        ui.Press(Key.Tab);
        Assert.AreSame(scrim, ui.Host.FocusedNode, "Tab advances to the sheet's close action, the scrim");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Close Options").Node, "and it is described as closing the sheet");
        Assert.AreSame(scrim, ui.FindAccessible(SemanticRole.Button, "Close Options").Node);
        ui.Press(Key.Tab);
        Assert.AreSame(action, ui.Host.FocusedNode, "Tab wraps inside the modal focus scope");
        ui.Window.Press(Key.Tab, KeyModifiers.Shift);
        Assert.AreSame(scrim, ui.Host.FocusedNode, "Shift+Tab wraps backward inside the modal focus scope");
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
    public void StandardBottomSheetReservesContentAndAttachesPanelToBottom()
    {
        Node body = Stack(Text("Main")).Width(300).Height(100);
        Node sheet = Stack(Text("Sheet")).Width(200).Height(80);
        Node root = MaterialBottomSheet.Standard(body, sheet);
        using var ui = UITest.Mount(() => root, new Size(480, 300));
        Rect bodyBounds = UITest.BoundsOf(body), sheetBounds = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(0f, bodyBounds.Y, .1f);
        Assert.AreEqual(300f, bodyBounds.Height, .1f);
        Assert.AreEqual(300f, sheetBounds.Bottom, .1f);
        Assert.AreEqual(480f, sheetBounds.Width, .1f, "surface width follows viewport constraints");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Bottom sheet").Node);
    }

    [TestMethod]
    public void StandardBottomSheetAnimatesBetweenPeekAndExpandedStops()
    {
        var state = new MaterialBottomSheetState();
        Node body = Stack(Text("Main")).Width(300).Height(100);
        Node sheet = Stack(Text("Sheet")).Width(200).Height(500);
        using var ui = UITest.Mount(() => MaterialBottomSheet.Standard(body, sheet, state), new Size(800, 600));
        ui.Host.Clock.ReducesMotion = false;
        Rect initial = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(640f, initial.Width, .1f);
        Assert.AreEqual(80f, initial.X, .1f);
        state.SetExpanded(true);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect middle = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.IsTrue(middle.Height > initial.Height, $"expansion advances from peek: {initial.Height} -> {middle.Height}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Rect expanded = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.IsTrue(expanded.Height > middle.Height, $"animation reaches expanded stop: {middle.Height} -> {expanded.Height}");
        Assert.AreEqual(600f, expanded.Bottom, .1f);
        ui.Host.Clock.ReducesMotion = true;
        state.SetExpanded(false);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Rect reduced = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.IsTrue(reduced.Height < expanded.Height, "reduced motion snaps back to peek without advancing the clock");
        Assert.AreEqual(80f, reduced.X, .1f);

    }

    [TestMethod]
    public void StandardBottomSheetFitsNarrowWindow()
    {
        var narrowState = new MaterialBottomSheetState();
        Node narrowBody = Stack(Text("Main"));
        Node narrowSheet = Stack(Text("Sheet"));
        using var narrow = UITest.Mount(() => MaterialBottomSheet.Standard(narrowBody, narrowSheet, narrowState), new Size(320, 240));
        Rect narrowPanel = UITest.BoundsOf(narrow.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(0f, narrowPanel.X, .1f);
        Assert.AreEqual(320f, narrowPanel.Width, .1f);
    }

    [TestMethod]
    public void ModalSheetEntersAndExitsAcrossMeasuredFramesWithoutLosingModalOwnership()
    {
        AppTheme.ReducesMotion = false;
        MaterialSheetSession? session = null;
        int dismissed = 0;
        Node trigger = Trigger("Open", () => session = MaterialBottomSheet.Show(WindowHost.Current!, Stack(Text("Modal body")), "Animated", () => dismissed++));
        Node behind = Stack(Text("Behind")).MinHeight(48).Focusable().Role(SemanticRole.Button).AccessibleName("Behind");
        using var ui = UITest.Mount(() => Column(trigger, behind), new Size(400, 500));
        ui.Host.Clock.ReducesMotion = false;
        ui.Focus(trigger);
        ui.Click(trigger);
        Rect start = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        Image entryStart = ui.Capture();
        Assert.IsTrue(start.Y >= 500, $"entry begins below the viewport: {start}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect middle = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        Image entryMiddle = ui.Capture();
        Assert.IsTrue(middle.Y < start.Y && middle.Y > 0, $"entry has an intermediate position: {start.Y} -> {middle.Y}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Rect entered = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        Image entryEnd = ui.Capture();
        Assert.IsTrue(entered.Y < middle.Y);
        Assert.IsGreaterThan(0, ImageComparison.Compare(entryStart, entryMiddle, 0).DifferentPixels, "scrim alpha changes during entry");
        Assert.IsGreaterThan(0, ImageComparison.Compare(entryMiddle, entryEnd, 0).DifferentPixels);
        session!.Close();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect exitMiddle = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        Image exitImage = ui.Capture();
        Assert.IsTrue(exitMiddle.Y > entered.Y && exitMiddle.Y < start.Y, $"exit has an intermediate position: {entered.Y} -> {exitMiddle.Y} -> {start.Y}");
        Assert.IsGreaterThan(0, ImageComparison.Compare(entryEnd, exitImage, 0).DifferentPixels, "scrim alpha changes during exit");
        Assert.AreEqual(0, dismissed, "dismiss callback waits until the exit finishes");
        Assert.IsFalse(trigger.IsFocused, "focus is not restored before the overlay is removed");
        Rect behindBounds = UITest.BoundsOf(behind);
        ui.Window.Click(new Point(behindBounds.X + 4, behindBounds.Y + 4));
        Assert.AreEqual(0, dismissed, "background input does not pass through the exiting scrim");
        session.Close();
        Assert.AreEqual(0, dismissed, "repeated close does not duplicate callback");
        session.Reopen();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsTrue(session.IsOpen, "a rapid reopen reverses the exit on the existing modal node");
        Assert.AreEqual(0, dismissed, "reversing an exit does not send a dismissal callback");
        session.Close();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(1, dismissed);
        Assert.IsTrue(trigger.IsFocused);
        Assert.IsFalse(session.IsOpen);
    }

    [TestMethod]
    public void DisposeFinishesAnInProgressModalExitImmediately()
    {
        AppTheme.ReducesMotion = false;
        MaterialSheetSession? session = null;
        Node content = Stack(Text("Dispose body"));
        Node trigger = Trigger("Open", () => session = MaterialBottomSheet.Show(WindowHost.Current!, content, "Dispose"));
        using var ui = UITest.Mount(() => Column(trigger), new Size(360, 480));
        ui.Host.Clock.ReducesMotion = false;
        ui.Focus(trigger); ui.Click(trigger);
        session!.Close();
        Assert.IsTrue(content.IsMounted, "content stays mounted during an animated exit");
        session.Dispose();
        Assert.IsFalse(session.IsOpen);
        Assert.IsFalse(content.IsMounted, "Dispose detaches the content immediately");
        Assert.IsTrue(trigger.IsFocused, "Dispose restores focus immediately");
    }

    [TestMethod]
    public void ModalSideSheetAnimatesBothDirectionsAndKeepsActionsInsideTheModalDuringExit()
    {
        AssertModalSideTransition(rightToLeft: false);
        AssertModalSideTransition(rightToLeft: true);
    }

    private static void AssertModalSideTransition(bool rightToLeft)
    {
        AppTheme.ReducesMotion = false;
        MaterialSheetSession? session = null;
        int panelActions = 0, backgroundActions = 0, dismissed = 0;
        Node action = Stack(Text("Panel action")).MinHeight(48).Clickable(() => panelActions++).Focusable()
            .Role(SemanticRole.Button).AccessibleName("Panel action");
        Node trigger = Trigger("Open", () => session = MaterialSideSheet.ShowModal(WindowHost.Current!, Row(action), "Side", () => dismissed++));
        Node background = Stack(Text("Background")).MinHeight(48).Clickable(() => backgroundActions++).Focusable();
        using var ui = UITest.Mount(() => Column(trigger, background), new Size(520, 400));
        ui.Host.Clock.ReducesMotion = false;
        if (rightToLeft) ui.Host.Direction = LayoutDirection.RightToLeft;
        ui.Focus(trigger); ui.Click(trigger);
        Rect entryStart = UITest.BoundsOf(ui.FindByTestId("material-side-sheet"));
        Image imageStart = ui.Capture();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect entryMiddle = UITest.BoundsOf(ui.FindByTestId("material-side-sheet"));
        Image imageMiddle = ui.Capture();
        Assert.IsTrue(rightToLeft ? entryMiddle.X > entryStart.X : entryMiddle.X < entryStart.X,
            $"side entry advances toward its edge (rtl={rightToLeft}): {entryStart.X}->{entryMiddle.X}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Rect entered = UITest.BoundsOf(ui.FindByTestId("material-side-sheet"));
        Assert.AreEqual(rightToLeft ? 0f : 120f, entered.X, .1f);
        Assert.IsGreaterThan(0, ImageComparison.Compare(imageStart, imageMiddle, 0).DifferentPixels, "scrim alpha changes at an intermediate frame");
        session!.Close();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect exitMiddle = UITest.BoundsOf(ui.FindByTestId("material-side-sheet"));
        Assert.IsTrue(rightToLeft ? exitMiddle.X < entered.X : exitMiddle.X > entered.X,
            $"side exit reverses direction (rtl={rightToLeft}): {entered.X}->{exitMiddle.X}");
        ui.Click(action);
        Assert.AreEqual(1, panelActions, "panel remains interactive during exit");
        Assert.AreEqual(0, backgroundActions, "panel action does not leak into the background");
        Assert.AreNotSame(background, ui.Host.FocusedNode, "focus does not drop to the background while the exiting overlay owns focus");
        Assert.AreEqual(0, dismissed, "panel action and repeated close do not duplicate dismissal");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(1, dismissed);
        Assert.AreEqual(0, backgroundActions);
    }

    [TestMethod]
    public void StandardSideSheetCloseInvokesCallerAndPanelActivationDoesNotDismissModal()
    {
        int standardCloses = 0;
        Node panel = MaterialSideSheet.Standard(Stack(Text("Body")),
            Column(Text("Side"), MaterialButton.Text("Close", () => standardCloses++).TestId("side-close")));
        using (var standard = UITest.Mount(() => panel, new Size(480, 300)))
        {
            standard.Click(standard.FindByTestId("side-close"));
            Assert.AreEqual(1, standardCloses, "a close action in the sheet's own content calls the caller");
            Assert.IsNull(standard.TryFind(n => n.TestIdentifier == "material-sheet-close"), "and the sheet adds no close button of its own");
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
        using (var ui = UITest.Mount(() => MaterialSideSheet.Standard(content, sheet, rightToLeft), new Size(400, 200)))
        {
            Rect body = UITest.BoundsOf(content), panel = UITest.BoundsOf(sheet);
            Assert.IsTrue(expectedTrailing ? panel.X > body.X : panel.X < body.X, $"side position must mirror: body=({body.X},{body.Y},{body.Width},{body.Height}), panel=({panel.X},{panel.Y},{panel.Width},{panel.Height})");
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Side sheet").Node, "standard sheet retains the documented Dialog role without modal presentation");
        }
        content = Stack(Text("Content")).Width(200).Height(100);
        sheet = Stack(Text("Panel")).Width(100).Height(100);
        using var narrow = UITest.Mount(() => MaterialSideSheet.Standard(content, sheet, rightToLeft), new Size(240, 200));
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

    [TestMethod]
    public void TheModalBottomSheetShowsItsDragHandleAboveTheContent()
    {
        WindowHost host = null!;
        using UITest ui = UITest.Mount(() => { host = WindowHost.Current!; return Column(); }, new Size(420, 640));
        ui.RunUntilIdle();

        using var session = MaterialBottomSheet.Show(host, Column(Text("Sheet content")).Padding(16));
        ui.RunAnimations();

        Node handle = ui.FindByTestId("material-sheet-drag-handle");
        Rect handleBounds = UITest.BoundsOf(handle);
        Rect surface = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        Rect scroll = UITest.BoundsOf(ui.FindByTestId("material-sheet-scroll"));

        Assert.AreEqual(48f, handleBounds.Height, 0.01f, "the handle's target is 48 px high");
        Assert.AreEqual(surface.X + (surface.Width / 2), handleBounds.X + (handleBounds.Width / 2), 0.01f,
            "centred across the sheet");
        Assert.IsTrue(handleBounds.Bottom <= scroll.Y, "and above the sheet's content");

        // The bar inside the target is the token's 32 by 4, in the on-surface-variant role.
        Image shot = ui.Capture();
        Pixel bar = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant));
        int painted = 0;
        for (int x = (int)handleBounds.X; x < (int)handleBounds.Right; x++)
            for (int y = (int)handleBounds.Y; y < (int)handleBounds.Bottom; y++)
                if (Pixel.Distance(shot[x, y], bar) <= 2)
                    painted++;
        Assert.IsGreaterThan(0, painted, "the handle is drawn in the on-surface-variant role");
        Assert.IsTrue(bar != Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow)),
            "and is not the sheet's own fill");
    }

    [TestMethod]
    public void ADraggedModalSheetFollowsThePointerAndRestsWhereItIsLeft()
    {
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialBottomSheet.Show(WindowHost.Current!, Stack(Text("No controls")).MinHeight(200)));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Click(trigger);
        ui.RunAnimations();

        Node panel = ui.FindByTestId("material-bottom-sheet");
        Rect resting = UITest.BoundsOf(panel);
        Point start = new(resting.X + resting.Width / 2, resting.Y + 20);
        ui.Window.Down(start);

        // A pull short of retracting most of the sheet moves it with the pointer and leaves it there, so a sheet can be
        // nudged down without being thrown away.
        ui.Window.Move(new Point(start.X, start.Y + 40));
        ui.RunAnimations();
        Assert.AreEqual(resting.Y + 40, UITest.BoundsOf(panel).Y, 2f, "the sheet follows the pointer while it is held");

        ui.Window.Up(new Point(start.X, start.Y + 40));
        ui.RunAnimations();
        Assert.AreEqual(resting.Y + 40, UITest.BoundsOf(panel).Y, 2f, "and rests at the height it was released at");
        Assert.IsTrue(sheet!.IsOpen, "a small pull does not dismiss the sheet");

        // A second pull continues from where the sheet rests instead of snapping back to its edge first.
        var resumed = new Point(start.X, UITest.BoundsOf(panel).Y + 20);
        ui.Window.Down(resumed);
        ui.Window.Move(new Point(resumed.X, resumed.Y + 40));
        ui.Window.Up(new Point(resumed.X, resumed.Y + 40));
        ui.RunAnimations();
        Assert.AreEqual(resting.Y + 80, UITest.BoundsOf(panel).Y, 2f, "the next pull adds to the distance it already keeps");
        Assert.IsTrue(sheet.IsOpen, "and it is still open");
    }

    [TestMethod]
    public void AModalSheetIsThrownAwayOnceADragRetractsMostOfIt()
    {
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialBottomSheet.Show(WindowHost.Current!, Stack(Text("No controls")).MinHeight(200)));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Click(trigger);
        ui.RunAnimations();

        Node panel = ui.FindByTestId("material-bottom-sheet");
        Rect resting = UITest.BoundsOf(panel);
        float retract = resting.Height * MaterialSheetMetrics.DefaultRetractShare + 8;
        Point start = new(resting.X + resting.Width / 2, resting.Y + 20);
        ui.Window.Down(start);
        ui.Window.Move(new Point(start.X, start.Y + retract));
        ui.Window.Up(new Point(start.X, start.Y + retract));
        ui.RunAnimations();
        Assert.IsFalse(sheet!.IsOpen, $"a drag of {retract} px, most of the sheet's {resting.Height} px, dismisses it");
    }

    [TestMethod]
    public void DraggingTheStandardSheetsHandleLeavesItAtTheHeightItWasReleasedAt()
    {
        var state = new MaterialBottomSheetState();
        Node sheet = MaterialBottomSheet.Standard(Column(Text("Main")).Padding(16),
            Column(Text("Body")).Padding(16), state).Height(400);
        using var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460));
        ui.RunUntilIdle();

        Node handle = ui.FindByTestId("material-bottom-sheet-handle");
        Node panel = ui.FindByTestId("material-sheet-surface");
        Rect peek = UITest.BoundsOf(panel);
        Rect h = UITest.BoundsOf(handle);

        // Hold the handle and pull it up: the sheet follows the pointer, part way between its stops, and stays there
        // when it is released instead of jumping to a stop.
        ui.Window.Down(new Point(h.X + 20, h.Y + 20));
        ui.Window.Move(new Point(h.X + 20, h.Y + 10));
        ui.Window.Move(new Point(h.X + 20, h.Y - 60));
        ui.RunAnimations();
        Rect pulled = UITest.BoundsOf(panel);
        Assert.IsTrue(pulled.Height > peek.Height, "a drag makes the sheet taller while it is held");
        Assert.IsTrue(state.Fraction > 0.05f && state.Fraction < 0.95f, $"and it is between the stops ({state.Fraction})");

        ui.Window.Up(new Point(h.X + 20, h.Y - 60));
        ui.RunAnimations();
        Assert.AreEqual(pulled.Height, UITest.BoundsOf(panel).Height, 1f, "the sheet keeps the height it was released at");
        Assert.IsTrue(!state.IsExpanded && state.Fraction > 0.05f, "a sheet can rest part way open");

        // A tap still switches stops.
        ui.Click(handle);
        ui.RunAnimations();
        Assert.IsTrue(state.IsExpanded, "a tap on the handle expands the sheet");
        ui.Click(handle);
        ui.RunAnimations();
        Assert.IsFalse(state.IsExpanded, "and another collapses it");
    }

    [TestMethod]
    public void TheModalSheetHeaderHoldsOnlyItsDragHandle()
    {
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialBottomSheet.Show(WindowHost.Current!, Column(Text("Result")).Padding(16)));
        using var ui = UITest.Mount(() => Column(trigger), new Size(640, 640));
        ui.Click(trigger);
        ui.RunAnimations();

        Node panel = ui.FindByTestId("material-bottom-sheet");
        Node handle = ui.FindByTestId("material-sheet-drag-handle");
        Rect p = UITest.BoundsOf(panel), h = UITest.BoundsOf(handle);
        Assert.AreEqual(p.X + p.Width / 2, h.X + h.Width / 2, 1f, "the handle is centred on the sheet");
        Assert.IsNull(ui.TryFind(n => n.TestIdentifier == "material-sheet-close"),
            "the sheet adds no close button: a caller puts one in the content, where the reference leaves it");

        // The rest of the header belongs to the sheet, so a press there moves nothing and dismisses nothing.
        var beside = new Point(p.X + 20, h.Y + h.Height / 2);
        ui.Window.Down(beside);
        ui.Window.Up(beside);
        ui.RunAnimations();
        Assert.IsTrue(sheet!.IsOpen, "a press beside the handle is not a dismissal");

        ui.Click(ui.FindByTestId("material-sheet-scrim"));
        ui.RunAnimations();
        Assert.IsFalse(sheet.IsOpen, "the scrim is the sheet's close action");
    }

    [TestMethod]
    public void TheStandardSheetHeaderCentresItsHandle()
    {
        var state = new MaterialBottomSheetState();
        Node sheet = MaterialBottomSheet.Standard(Column(Text("Main")).Padding(16),
            Column(Text("Body")).Padding(16), state).Height(400);
        using var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460));
        ui.RunUntilIdle();

        Node panel = ui.FindByTestId("material-sheet-surface");
        Node handle = ui.FindByTestId("material-bottom-sheet-handle");
        Rect p = UITest.BoundsOf(panel), h = UITest.BoundsOf(handle);
        Assert.AreEqual(p.X + p.Width / 2, h.X + h.Width / 2, 1f, "the handle is centred on the panel");
        Assert.IsNull(ui.TryFind(n => n.TestIdentifier == "material-sheet-close"), "the sheet adds no close button of its own");

        // The strip beside the handle belongs to the sheet: a press there switches nothing.
        var beside = new Point(p.X + 20, h.Y + h.Height / 2);
        ui.Window.Down(beside);
        ui.Window.Up(beside);
        ui.RunAnimations();
        Assert.IsFalse(state.IsExpanded, "a press beside the handle is not a tap on it");
    }

    [TestMethod]
    public void SheetMetricsSetEachStopAndTheRetractDistance()
    {
        var metrics = new MaterialSheetMetrics(peekHeight: 96, expandedShare: .8f, retractShare: .3f);
        Assert.AreEqual(96f, metrics.PeekHeight);
        Assert.AreEqual(.8f, metrics.ExpandedShare);
        Assert.AreEqual(.3f, metrics.RetractShare);
        Assert.AreEqual(MaterialSheetMetrics.Default, MaterialSheetMetrics.Default.With(), "With keeps what it is not given");

        // A standard sheet with a taller peek stop.
        var state = new MaterialBottomSheetState();
        Node sheet = MaterialBottomSheet.Standard(Column(Text("Main")).Padding(16), Column(Text("Body")).Padding(16), state, metrics).Height(400);
        using (var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460)))
        {
            ui.RunUntilIdle();
            Assert.AreEqual(96f, UITest.BoundsOf(ui.FindByTestId("material-sheet-surface")).Height, 1f,
                "the peek stop is the height the metrics name");
        }

        // A modal sheet that a short pull dismisses, because its retract share is small.
        MaterialSheetSession? modal = null;
        Node trigger = Trigger("Open", () => modal = MaterialBottomSheet.Show(WindowHost.Current!,
            Stack(Text("No controls")).MinHeight(200), metrics: metrics));
        using (var ui = UITest.Mount(() => Column(trigger), new Size(480, 640)))
        {
            ui.Click(trigger);
            ui.RunAnimations();
            Rect panel = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
            float pull = panel.Height * .3f + 8;
            Point start = new(panel.X + panel.Width / 2, panel.Y + 20);
            ui.Window.Down(start);
            ui.Window.Move(new Point(start.X, start.Y + pull));
            ui.Window.Up(new Point(start.X, start.Y + pull));
            ui.RunAnimations();
            Assert.IsFalse(modal!.IsOpen, $"a {pull} px pull dismisses a sheet whose retract share is .3");
        }

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialSheetMetrics(retractShare: 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialSheetMetrics(expandedShare: 1.5f));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialSheetMetrics(peekHeight: -1));
    }

    [TestMethod]
    public void TheStandardSheetSettlesOnTheStopsTheReferenceNames()
    {
        var state = new MaterialBottomSheetState();
        Node sheet = MaterialBottomSheet.Standard(Column(Text("Main")).Padding(16),
            Column(Text("Body")).Padding(16), state).Height(400);
        using var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460));
        ui.RunUntilIdle();

        Node panel = ui.FindByTestId("material-sheet-surface");
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.Value, "a standard sheet starts at its peek height");
        float peek = UITest.BoundsOf(panel).Height;

        Assert.IsTrue(state.SetValue(MaterialSheetValue.Expanded), "expanded is one of this sheet's stops");
        ui.RunAnimations();
        float expanded = UITest.BoundsOf(panel).Height;
        Assert.AreEqual(MaterialSheetValue.Expanded, state.Value);
        Assert.IsTrue(expanded > peek, "expanded is taller than the peek height");

        state.SetValue(MaterialSheetValue.PartiallyExpanded);
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.Value);
        Assert.AreEqual(peek, UITest.BoundsOf(panel).Height, 1f, "and it returns to the peek height");

        Assert.IsTrue(state.SetValue(MaterialSheetValue.Hidden), "hidden is one of this sheet's stops");
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Hidden, state.Value);
        Assert.AreEqual(0f, UITest.BoundsOf(panel).Height, 1f, "a hidden sheet takes no height");

        // A hidden sheet toggles back open rather than to its peek height.
        state.Toggle();
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, state.Value, "a tap on a hidden sheet opens it");

        // A sheet that is never out of the way refuses the stop.
        var fixedState = new MaterialBottomSheetState(allowHidden: false);
        Assert.IsFalse(fixedState.SetValue(MaterialSheetValue.Hidden), "a sheet may refuse to hide");
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, fixedState.Value);
    }

    private static void AssertPixelNear(Pixel expected, Pixel actual, string message) =>
        Assert.IsLessThan(3, Pixel.Distance(expected, actual), message);

    [TestMethod]
    public void TheStandardSideSheetSpansItsHeightAndRoundsTheEdgeFacingThePage()
    {
        Node page = Stack(Text("Page").Padding(16)).TestId("side-page");
        Node panel = Stack(Text("Side").Padding(16)).TestId("side-panel");
        using var ui = UITest.Mount(() => MaterialSideSheet.Standard(page, panel).Theme(MaterialTheme.Light),
            new Size(900, 400));
        ui.RunUntilIdle();

        Node sheet = ui.FindByTestId("material-sheet-surface");
        Rect region = UITest.BoundsOf(ui.FindByTestId("side-page"));
        Rect bounds = UITest.BoundsOf(sheet);
        Assert.AreEqual(region.Height, bounds.Height, 1f, "a side sheet spans the height it is given");
        Assert.AreEqual(Math.Min(MaterialSideSheet.MaximumWidth, 900f / 2), bounds.Width, 1f,
            "and takes at most half the window, up to its maximum width");
        Assert.AreEqual(900f, bounds.Right, 1f, "it is anchored to the window's trailing edge");

        // The edge that faces the page is rounded; the edge on the window is square.
        Image shot = ui.Capture();
        Pixel surface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow));
        int middle = (int)(bounds.Y + bounds.Height / 2);
        AssertPixelNear(surface, shot[(int)bounds.X + 8, middle], "the content-facing edge is the sheet");
        Assert.IsGreaterThan(3, Pixel.Distance(surface, shot[(int)bounds.X + 4, (int)bounds.Y + 4]),
            "the content-facing corner is rounded, so the page shows through it");
        AssertPixelNear(surface, shot[(int)bounds.Right - 2, (int)bounds.Y + 2], "the window corner is square, so the sheet fills it");
    }
}
