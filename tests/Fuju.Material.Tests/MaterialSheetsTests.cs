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
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!, Row(hidden, disabled, action), "Options"));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        Assert.IsTrue(ui.Focus(trigger));
        ui.Click(trigger);
        Assert.AreSame(action, ui.Host.FocusedNode, "opening automatically focuses the first interactive sheet item");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Options").Node);
        // The reference's scrim is a click action with a description, "Close Options", and takes no focus (Scrim.kt):
        // a screen reader can reach it, and Tab moves between the sheet's own controls, the drag handle among them.
        Node scrim = ui.FindByTestId("material-sheet-scrim");
        Node handle = ui.FindByTestId("material-sheet-drag-handle-button");
        Assert.IsFalse(scrim.IsFocusable, "the scrim is not a Tab stop");
        Assert.AreSame(scrim, ui.FindAccessible(SemanticRole.Button, "Close Options").Node, "it is described as closing the sheet");
        ui.Press(Key.Tab);
        Assert.AreSame(handle, ui.Host.FocusedNode, "Tab advances to the drag handle, which is a button");
        Assert.AreSame(handle, ui.FindAccessible(SemanticRole.Button, "Drag handle").Node);
        ui.Press(Key.Tab);
        Assert.AreSame(action, ui.Host.FocusedNode, "Tab wraps inside the modal focus scope");
        ui.Window.Press(Key.Tab, KeyModifiers.Shift);
        Assert.AreSame(handle, ui.Host.FocusedNode, "Shift+Tab wraps backward inside the modal focus scope");
        ui.Press(Key.Escape);
        Assert.IsFalse(sheet!.IsOpen, "Escape dismisses the modal sheet");
        Assert.IsTrue(trigger.IsFocused, "Escape returns focus to the opener");
    }

    [TestMethod]
    public void ScrimClickDismissesOnceRestoresFocusAndDoesNotActivateBackground()
    {
        MaterialSheetSession? sheet = null;
        int callbacks = 0, backgroundClicks = 0;
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!, Stack(Text("No controls")), "Notice", () => callbacks++));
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
        Node trigger = Trigger("Bottom", () => bottom = MaterialUI.ModalBottomSheet(WindowHost.Current!, Stack(Text("Tall")), "Bottom"));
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
        trigger = Trigger("Wide bottom", () => bottom = MaterialUI.ModalBottomSheet(WindowHost.Current!, Stack(Text("Wide")), "Wide"));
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
        Node trigger = Trigger("Open", () => bottom = MaterialUI.ModalBottomSheet(WindowHost.Current!, Row(Stack(Text("Inside")).MinHeight(48).Clickable(() => { }))));
        using (var ui = UITest.Mount(() => Column(trigger), new Size(480, 640)))
        {
            ui.Click(trigger);
            Rect panel = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
            ui.Drag(ui.FindByTestId("material-bottom-sheet"), new Point(panel.X + panel.Width / 2, panel.Bottom + 150));
            Assert.IsFalse(bottom!.IsOpen);
        }

        MaterialSheetSession? side = null;
        trigger = Trigger("Open side", () => side = MaterialUI.ModalSideSheet(WindowHost.Current!, Row(Stack(Text("Inside")).MinHeight(48).Clickable(() => { })), rightToLeft: true));
        using var rtl = UITest.Mount(() => Column(trigger), new Size(480, 640));
        rtl.Click(trigger);
        Rect sidePanel = UITest.BoundsOf(rtl.FindByTestId("material-side-sheet"));
        rtl.Drag(rtl.FindByTestId("material-side-sheet"), new Point(sidePanel.X - 150, sidePanel.Y + sidePanel.Height / 2));
        Assert.IsFalse(side!.IsOpen, "RTL side sheet dismisses by dragging outward toward the left edge");
    }

    [TestMethod]
    public void AModalSheetWithUnsavedWorkStaysOpenUntilItsHideIsConfirmed()
    {
        MaterialSheetSession? sheet = null;
        bool saved = false;
        int asked = 0, dismissed = 0;
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField();
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!, Column(field), "Draft",
            onDismiss: () => dismissed++, confirmHide: () => { asked++; return saved; }));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Click(trigger);
        Assert.IsTrue(ui.Focus(field.Editor));
        ui.Type("Half a reply");

        ui.Click(ui.FindByTestId("material-sheet-scrim"));
        Assert.AreEqual(1, asked, "the scrim asks");
        Assert.IsTrue(field.Editor.IsFocused, "a press on the scrim leaves the draft focused");
        ui.Press(Key.Escape);
        Assert.AreEqual(2, asked, "Escape asks");
        Rect panel = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        ui.Drag(ui.FindByTestId("material-sheet-drag-handle-button"), new Point(panel.X + panel.Width / 2, panel.Bottom + 150));
        ui.RunAnimations();
        Assert.AreEqual(3, asked, "a drag released towards hiding asks");
        Assert.AreEqual(panel, UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet")), "and settles back");
        Assert.IsTrue(sheet!.IsOpen);
        Assert.AreEqual(0, dismissed);
        Assert.IsTrue(field.Editor.IsMounted, "the draft keeps its editor");
        Assert.AreEqual("Half a reply", field.Editor.Text);

        saved = true;
        sheet.Close();
        ui.RunAnimations();
        Assert.IsFalse(sheet.IsOpen);
        Assert.AreEqual(1, dismissed, "the dismissal is reported once");
    }

    [TestMethod]
    public void AModalSheetCanKeepItsScrimEscapeAndDragsFromMovingIt()
    {
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!,
            Stack(Text("Pinned")).MinHeight(120), "Pinned", skipPartiallyExpanded: true, sheetGesturesEnabled: false,
            dismissOnClickOutside: false, dismissOnEscape: false, sheetMaxWidth: 300, showDragHandle: false));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Click(trigger);
        Node surface = ui.FindByTestId("material-bottom-sheet");
        Rect panel = UITest.BoundsOf(surface);
        Assert.AreEqual(300f, panel.Width, "sheetMaxWidth");
        Assert.IsEmpty(ui.FindAll(n => n.TestIdentifier == "material-sheet-drag-handle"), "no drag handle");
        Assert.IsEmpty(ui.FindAllAccessible(SemanticRole.Button).Where(e => e.Name == "Close Pinned").ToList(),
            "a scrim that does not dismiss is not offered as a button");
        ui.Click(ui.FindByTestId("material-sheet-scrim"));
        ui.Press(Key.Escape);
        ui.Drag(surface, new Point(panel.X + panel.Width / 2, panel.Bottom + 150));
        ui.RunAnimations();
        Assert.IsTrue(sheet!.IsOpen);
        Assert.AreEqual(panel, UITest.BoundsOf(surface), "nothing moved it");
        sheet.Close();
        ui.RunAnimations();
        Assert.IsFalse(sheet.IsOpen);
    }

    [TestMethod]
    public void SameContentCanReopenAndCloseIsIdempotent()
    {
        Node content = Row(Stack(Text("Reusable")).Focusable().Role(SemanticRole.Button).AccessibleName("Reusable"));
        MaterialSheetSession? session = null;
        Node trigger = Trigger("Open", () => session = MaterialUI.ModalBottomSheet(WindowHost.Current!, content, "Reusable sheet"));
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
    [DataRow(false)]
    [DataRow(true)]
    public void BottomSheetScaffoldGivesTheBodyItsPeekInsetAndFollowsTheSheetWithItsSnackbar(bool rtl)
    {
        var state = new MaterialBottomSheetState(skipHiddenState: false);
        Node bar = Stack(Text("Inbox")).Height(64);
        Node body = Stack(Text("Mail"));
        Node banner = Stack(Text("Saved")).Width(240).Height(48);
        Insets inset = default;
        int builds = 0;
        using var ui = UITest.Mount(() => MaterialUI.BottomSheetScaffold(padding =>
        {
            builds++;
            inset = padding;
            return body;
        }, Stack(Text("Labels")).Height(250), state, topBar: bar, snackbarHost: banner,
            metrics: new MaterialSheetMetrics(80), sheetMaxWidth: 440)
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(720, 480));
        ui.Host.Clock.ReducesMotion = false;
        Node panel = ui.FindByTestId("material-sheet-surface");
        Assert.AreEqual(new Insets(0, 0, 0, 80), inset);
        Assert.AreEqual(0, UITest.BoundsOf(bar).Top, .1f);
        Assert.AreEqual(64, UITest.BoundsOf(body).Top, .1f);
        Assert.AreEqual(480, UITest.BoundsOf(body).Bottom, .1f);
        Assert.AreEqual(140, UITest.BoundsOf(panel).Left, .1f);
        Assert.AreEqual(440, UITest.BoundsOf(panel).Width, .1f);
        Assert.AreEqual(240, UITest.BoundsOf(banner).Left, .1f);
        Assert.AreEqual(400, UITest.BoundsOf(banner).Bottom, .1f);
        state.Expand();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Assert.IsTrue(UITest.BoundsOf(panel).Top < 400);
        Assert.AreEqual(UITest.BoundsOf(panel).Top, UITest.BoundsOf(banner).Bottom, 1);
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);
        Assert.AreEqual(480, UITest.BoundsOf(banner).Bottom, .1f);
        state.Hide();
        ui.RunAnimations();
        Assert.AreEqual(480, UITest.BoundsOf(banner).Bottom, .1f);
        ui.Window.Resize(new Size(320, 400), 1);
        state.Show();
        ui.RunAnimations();
        Assert.AreEqual(320, UITest.BoundsOf(panel).Width, .1f);
        Assert.AreEqual(320, UITest.BoundsOf(banner).Bottom, .1f);
        Assert.AreEqual(1, builds);
    }

    [TestMethod]
    public void AScaffoldSnackbarDoesNotBlockThePageOrTheSheetsHandle()
    {
        var host = new MaterialSnackbarHost();
        var state = new MaterialBottomSheetState();
        int saves = 0;
        var save = MaterialUI.TextButton("Save item", () => saves++);
        using var ui = UITest.Mount(() => MaterialUI.BottomSheetScaffold(
            padding => Column(save).Padding(padding), Stack(Text("Labels")).Height(208), state, snackbarHost: host,
            metrics: new MaterialSheetMetrics(88)),
            new Size(420, 480));
        ui.Host.Clock.ReducesMotion = false;
        Task<MaterialSnackbarResult> undo = host.Show("Saved", "Undo", () => saves--);
        ui.RunAnimations();
        Node button = ui.FindAccessible(SemanticRole.Button, "Undo").Node!;
        Rect before = UITest.BoundsOf(button);
        Assert.IsTrue(before.Bottom <= UITest.BoundsOf(ui.FindByTestId("material-sheet-surface")).Top);
        ui.Click(save);
        Assert.AreEqual(1, saves);
        ui.Click(ui.FindByTestId("material-bottom-sheet-handle"));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(58));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);
        Assert.AreEqual(before.Top + 88, UITest.BoundsOf(button).Top, .5f);
        ui.Click(button);
        Assert.IsTrue(undo.IsCompletedSuccessfully);
        Assert.AreEqual(MaterialSnackbarResult.ActionPerformed, undo.Result);
        Assert.AreEqual(0, saves);
    }

    [TestMethod]
    public void AScaffoldCanDisableSwipesButKeepItsHandleAndPageInteractive()
    {
        var state = new MaterialBottomSheetState();
        using var ui = UITest.Mount(() => MaterialUI.BottomSheetScaffold(_ => Text("Home"),
            Stack(Text("Sheet")).Height(500), state, sheetSwipeEnabled: false), new Size(420, 400));
        AccessibleElement handle = ui.FindAccessible(SemanticRole.Button, "Drag handle");
        Assert.IsFalse(handle.CustomActions.Any());
        var grip = new Point(40, 360);
        ui.Window.Down(grip);
        ui.Window.Move(new Point(40, 300));
        ui.Window.Move(new Point(40, 180));
        ui.Window.Up(new Point(40, 180));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue);
        ui.Click(handle.Node!);
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);
        ui.Window.TouchDown(new Point(100, 120));
        ui.Window.TouchMove(new Point(100, 180));
        ui.Window.TouchMove(new Point(100, 300));
        ui.Window.TouchUp(new Point(100, 300));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue, "pulling past the list start leaves the panel open");
    }

    [TestMethod]
    public void AHandlelessScaffoldFitsAnUnboundedColumnAndKeepsTheBarAboveItsBody()
    {
        Node bar = Stack(Text("Bar")).Height(56);
        Node page = Stack(Text("Body")).Height(72);
        Node sheet = Stack(Text("Details")).Height(100);
        using var ui = UITest.Mount(() => Column(MaterialUI.BottomSheetScaffold(_ => page, sheet,
            topBar: bar, showDragHandle: false, sheetMaxWidth: float.PositiveInfinity)), new Size(800, 480));
        Assert.AreEqual(56, UITest.BoundsOf(page).Top, .1f);
        Rect panel = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(128, panel.Top, .1f);
        Assert.AreEqual(100, panel.Height, .1f);
        Assert.AreEqual(800, panel.Width, .1f);
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("material-bottom-sheet-handle"));
    }

    [TestMethod]
    [DataRow(float.NaN)]
    [DataRow(0f)]
    [DataRow(-1f)]
    public void AScaffoldRejectsAnInvalidSheetWidthBeforeBuildingItsPage(float width)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => MaterialUI.BottomSheetScaffold(
            _ => throw new InvalidOperationException(), Text("Sheet"), sheetMaxWidth: width));
    }

    [TestMethod]
    public void StandardBottomSheetReservesContentAndAttachesPanelToBottom()
    {
        Node body = Stack(Text("Main")).Width(300).Height(100);
        Node sheet = Stack(Text("Sheet")).Width(200).Height(80);
        Node root = MaterialUI.BottomSheet(body, sheet);
        using var ui = UITest.Mount(() => root, new Size(480, 300));
        Rect bodyBounds = UITest.BoundsOf(body), sheetBounds = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(0f, bodyBounds.Y, .1f);
        Assert.AreEqual(300f, bodyBounds.Height, .1f);
        Assert.AreEqual(300f - MaterialSheetMetrics.DefaultPeekHeight, sheetBounds.Y, .1f, "the sheet shows its peek height over the page's bottom edge");
        Assert.AreEqual(48f + 80f, sheetBounds.Height, .1f, "and is as tall as its handle and content, the rest below the edge");
        Assert.AreEqual(480f, sheetBounds.Width, .1f, "surface width follows viewport constraints");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Bottom sheet").Node);
    }

    [TestMethod]
    public void StandardBottomSheetAnimatesBetweenPeekAndExpandedStops()
    {
        var state = new MaterialBottomSheetState();
        Node body = Stack(Text("Main")).Width(300).Height(100);
        Node sheet = Stack(Text("Sheet")).Width(200).Height(300);
        using var ui = UITest.Mount(() => MaterialUI.BottomSheet(body, sheet, state), new Size(800, 600));
        ui.Host.Clock.ReducesMotion = false;
        Rect initial = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(640f, initial.Width, .1f);
        Assert.AreEqual(80f, initial.X, .1f);
        Assert.AreEqual(600f - 56f, initial.Y, .1f, "the sheet starts at its peek height");
        state.Expand();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect middle = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.IsTrue(middle.Y < initial.Y && middle.Y > 600f - 348f, $"expansion advances from peek: {initial.Y} -> {middle.Y}");
        Assert.AreEqual(initial.Height, middle.Height, .1f, "the sheet is moved, not resized");
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue, "the settled value waits for the animation");
        Assert.AreEqual(MaterialSheetValue.Expanded, state.TargetValue);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1500));
        Rect expanded = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(600f, expanded.Bottom, .6f, "the expanded sheet shows all of itself: its content's height, not a share of the region");
        Assert.AreEqual(348f, expanded.Height, .1f);
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);
        ui.Host.Clock.ReducesMotion = true;
        state.PartialExpand();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Rect reduced = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
        Assert.AreEqual(initial.Y, reduced.Y, .1f, "reduced motion snaps back to peek without advancing the clock");
        Assert.AreEqual(80f, reduced.X, .1f);
    }

    [TestMethod]
    public void StandardBottomSheetFitsNarrowWindow()
    {
        var narrowState = new MaterialBottomSheetState();
        Node narrowBody = Stack(Text("Main"));
        Node narrowSheet = Stack(Text("Sheet"));
        using var narrow = UITest.Mount(() => MaterialUI.BottomSheet(narrowBody, narrowSheet, narrowState), new Size(320, 240));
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
        Node trigger = Trigger("Open", () => session = MaterialUI.ModalBottomSheet(WindowHost.Current!, Stack(Text("Modal body")), "Animated", () => dismissed++));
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
        Node trigger = Trigger("Open", () => session = MaterialUI.ModalBottomSheet(WindowHost.Current!, content, "Dispose"));
        using var ui = UITest.Mount(() => Column(trigger), new Size(360, 480));
        ui.Host.Clock.ReducesMotion = false;
        ui.Focus(trigger); ui.Click(trigger);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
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
        Node trigger = Trigger("Open", () => session = MaterialUI.ModalSideSheet(WindowHost.Current!, Row(action), "Side", () => dismissed++));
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
        Node panel = MaterialUI.SideSheet(Stack(Text("Body")),
            Column(Text("Side"), MaterialUI.TextButton("Close", () => standardCloses++).TestId("side-close")));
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
        Node trigger = Trigger("Open side", () => modal = MaterialUI.ModalSideSheet(WindowHost.Current!, Row(action)));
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
        Node trigger = Trigger("Open RTL side", () => session = MaterialUI.ModalSideSheet(WindowHost.Current!, Row(Stack(Text("Side body")).MinHeight(48).Focusable())));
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
        using (var ui = UITest.Mount(() => MaterialUI.SideSheet(content, sheet, rightToLeft), new Size(400, 200)))
        {
            Rect body = UITest.BoundsOf(content), panel = UITest.BoundsOf(sheet);
            Assert.IsTrue(expectedTrailing ? panel.X > body.X : panel.X < body.X, $"side position must mirror: body=({body.X},{body.Y},{body.Width},{body.Height}), panel=({panel.X},{panel.Y},{panel.Width},{panel.Height})");
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.Dialog, "Side sheet").Node, "standard sheet retains the documented Dialog role without modal presentation");
        }
        content = Stack(Text("Content")).Width(200).Height(100);
        sheet = Stack(Text("Panel")).Width(100).Height(100);
        using var narrow = UITest.Mount(() => MaterialUI.SideSheet(content, sheet, rightToLeft), new Size(240, 200));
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
            ? MaterialUI.ModalSideSheet(WindowHost.Current!, content, "Options")
            : MaterialUI.ModalBottomSheet(WindowHost.Current!, content, "Options"));
        using var ui = UITest.Mount(() => Column(trigger), new Size(360, 190));
        ui.Click(trigger);
        // A bottom sheet opens showing half the window's height of itself; its end is reached once it is fully open.
        if (!isSide)
            session!.Expand();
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

        using var session = MaterialUI.ModalBottomSheet(host, Column(Text("Sheet content")).Padding(16));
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

    private static (UITest Ui, Func<MaterialSheetSession> Sheet) OpenTallModalSheet(bool skipPartiallyExpanded = false)
    {
        // 600 px of content under the 48 px handle in a 480 by 640 window: taller than the window, so the sheet is the
        // window's height, its partially expanded anchor shows half of it and its expanded anchor all of it.
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!,
            Stack(Text("No controls")).MinHeight(700), skipPartiallyExpanded: skipPartiallyExpanded));
        var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Click(trigger);
        ui.RunAnimations();
        return (ui, () => sheet!);
    }

    [TestMethod]
    public void AModalBottomSheetOpensHalfWayAndEscapeStepsDownBeforeItDismisses()
    {
        (UITest ui, Func<MaterialSheetSession> sheet) = OpenTallModalSheet();
        using (ui)
        {
            Node panel = ui.FindByTestId("material-bottom-sheet");
            // Source: BottomSheet.kt, calculatePartiallyExpandedOffset: min(fullHeight / 2, sheetHeight) shows.
            Assert.AreEqual(640f, UITest.BoundsOf(panel).Height, .1f, "a tall sheet is as tall as the window, with no 720 cap and no inset");
            Assert.AreEqual(320f, UITest.BoundsOf(panel).Y, .1f, "the sheet opens showing half the window's height");
            Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet().CurrentValue);
            Assert.IsTrue(sheet().HasPartiallyExpandedState);

            sheet().Expand();
            ui.RunAnimations();
            Assert.AreEqual(0f, UITest.BoundsOf(panel).Y, .1f, "expanded, it shows all of itself");
            Assert.AreEqual(MaterialSheetValue.Expanded, sheet().CurrentValue);

            // Source: ModalBottomSheet.kt, settleToDismiss: Expanded with a partial state steps down first.
            ui.Press(Key.Escape);
            ui.RunAnimations();
            Assert.IsTrue(sheet().IsOpen, "Escape on a fully open sheet does not dismiss it");
            Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet().CurrentValue, "it steps down to the half stop");
            Assert.AreEqual(320f, UITest.BoundsOf(panel).Y, .1f);
            ui.Press(Key.Escape);
            ui.RunAnimations();
            Assert.IsFalse(sheet().IsOpen, "and Escape from there dismisses it");
        }

        (ui, sheet) = OpenTallModalSheet(skipPartiallyExpanded: true);
        using (ui)
        {
            Assert.AreEqual(0f, UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet")).Y, .1f, "a sheet without the half stop opens fully");
            Assert.IsFalse(sheet().HasPartiallyExpandedState);
            Assert.ThrowsExactly<InvalidOperationException>(() => sheet().PartialExpand());
            ui.Press(Key.Escape);
            ui.RunAnimations();
            Assert.IsFalse(sheet().IsOpen, "and Escape dismisses it at once");
        }
    }

    [TestMethod]
    public void AShortModalBottomSheetShowsAllOfItselfAtItsPartialStop()
    {
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!, Stack(Text("Short")).Height(100)));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Click(trigger);
        ui.RunAnimations();
        Rect panel = UITest.BoundsOf(ui.FindByTestId("material-bottom-sheet"));
        // Source: BottomSheet.kt, calculatePartiallyExpandedOffset with the deterministic flag: a sheet shorter than half
        // the window is not lifted off the bottom edge.
        Assert.AreEqual(148f, panel.Height, .1f, "the sheet is its handle and its content, with no inset around them");
        Assert.AreEqual(640f, panel.Bottom, .1f, "and rests on the bottom edge");
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet!.CurrentValue, "at its partially expanded value, as show() leaves it");
        Assert.AreEqual(0f, UITest.BoundsOf(ui.FindByTestId("material-sheet-scroll")).X - panel.X, .1f, "the content reaches the sheet's edges");
    }

    [TestMethod]
    public void AFastShortDragPicksTheNextStopWhileAnInterruptedDragDoesNotDismiss()
    {
        (UITest ui, Func<MaterialSheetSession> sheet) = OpenTallModalSheet();
        using var _ = ui;
        var start = new Point(240, 480);
        ui.Window.TouchDown(start);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchMove(start.Offset(0, -18));
        ui.Window.TouchUp(start.Offset(0, -18));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, sheet().CurrentValue, "a short fling can open the sheet");

        ui.Window.TouchDown(start);
        ui.Window.TouchMove(start.Offset(0, 90));
        ui.Window.TouchCancel(start.Offset(0, 90));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, sheet().CurrentValue, "cancellation returns to the nearer anchor");
        Assert.IsTrue(sheet().IsOpen);

        ui.Window.Down(start);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        ui.Window.Move(start.Offset(0, 24));
        ui.Window.Up(start.Offset(0, 24));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet().CurrentValue, "the panel also receives the mouse release speed");
    }

    [TestMethod]
    public void APressHeldAtRestUsesTheNearestStopEvenPastThePositionalThreshold()
    {
        (UITest ui, Func<MaterialSheetSession> sheet) = OpenTallModalSheet();
        using var _ = ui;
        // Source: AnchoredDraggable.kt, computeTarget picks the closest anchor at zero velocity.
        var start = new Point(240, 510);
        ui.Window.TouchDown(start);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        ui.Window.TouchMove(start.Offset(0, -80));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(350));
        ui.Window.TouchUp(start.Offset(0, -80));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet().CurrentValue);

        ui.Window.Down(start);
        ui.Window.Move(start.Offset(0, 80));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(350));
        ui.Window.Up(start.Offset(0, 80));
        ui.RunAnimations();
        Assert.IsTrue(sheet().IsOpen, "a stop before lifting the mouse must not dismiss the sheet");
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet().CurrentValue);
    }

    [TestMethod]
    public void TheSheetAndItsListShareTheMoveThatCrossesEachEdge()
    {
        (UITest ui, Func<MaterialSheetSession> sheet) = OpenTallModalSheet();
        using var _ = ui;
        Node panel = ui.FindByTestId("material-bottom-sheet");
        var list = ui.FindAll<ScrollViewNode>().Single();
        ui.Window.TouchDown(new Point(240, 540));
        ui.Window.TouchMove(new Point(240, 420));
        ui.RunUntilIdle();
        Assert.AreEqual(200f, UITest.BoundsOf(panel).Y, .5f, "open the sheet first");
        Assert.AreEqual(0f, list.ScrollOffset.Y);
        ui.Window.TouchMove(new Point(240, 150));
        ui.RunUntilIdle();
        Assert.AreEqual(0f, UITest.BoundsOf(panel).Y, .5f);
        Assert.AreEqual(70f, list.ScrollOffset.Y, "the rest of that move scrolls the list");

        ui.Window.TouchMove(new Point(240, 195));
        ui.RunUntilIdle();
        Assert.AreEqual(25f, list.ScrollOffset.Y);
        Assert.AreEqual(0f, UITest.BoundsOf(panel).Y, .5f);
        ui.Window.TouchMove(new Point(240, 308));
        ui.RunUntilIdle();
        Assert.AreEqual(0f, list.ScrollOffset.Y);
        Assert.AreEqual(88f, UITest.BoundsOf(panel).Y, .5f, "the list runs out of room 25 pixels into the move");
        ui.Window.TouchUp(new Point(240, 308));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet().CurrentValue);
    }

    [TestMethod]
    public void ResizingDuringTheDragHandsTheNextMoveToTheListAtTheNewBoundary()
    {
        (UITest ui, Func<MaterialSheetSession> sheet) = OpenTallModalSheet();
        using var _ = ui;
        Node panel = ui.FindByTestId("material-bottom-sheet");
        var list = ui.FindAll<ScrollViewNode>().Single();
        ui.Window.TouchDown(new Point(240, 540));
        ui.Window.TouchMove(new Point(240, 300));
        ui.RunUntilIdle();
        Assert.AreEqual(80f, UITest.BoundsOf(panel).Y, .5f);

        ui.Window.Resize(new Size(480, 400), 1);
        ui.RunUntilIdle();
        Assert.AreEqual(0f, UITest.BoundsOf(panel).Y, .5f, "the open anchor cannot pass the top of the new viewport");
        ui.Window.TouchMove(new Point(240, 265));
        ui.Window.TouchUp(new Point(240, 265));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, sheet().CurrentValue);
        Assert.AreEqual(35f, list.ScrollOffset.Y, .1f);
    }

    [TestMethod]
    public void AReleasedModalSheetSettlesOnAnAnchor()
    {
        (UITest ui, Func<MaterialSheetSession> sheet) = OpenTallModalSheet();
        using var _ = ui;
        Node panel = ui.FindByTestId("material-bottom-sheet");
        var start = new Point(240, 320 + 100);

        // A pull shorter than the 56 dp positional threshold follows the pointer and springs back when released.
        ui.Window.Down(start);
        ui.Window.Move(new Point(start.X, start.Y + 10));
        ui.Window.Move(new Point(start.X, start.Y + 40));
        ui.RunAnimations();
        Assert.AreEqual(320f + 40f, UITest.BoundsOf(panel).Y, 1f, "the sheet follows the pointer while it is held");
        ui.Window.Up(new Point(start.X, start.Y + 40));
        ui.RunAnimations();
        Assert.AreEqual(320f, UITest.BoundsOf(panel).Y, .6f, "released short of the threshold, it settles back on its anchor");
        Assert.IsTrue(sheet().IsOpen);
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, sheet().CurrentValue);

        // A pull up past the threshold goes on to the expanded anchor.
        ui.Window.Down(start);
        ui.Window.Move(new Point(start.X, start.Y - 10));
        ui.Window.Move(new Point(start.X, start.Y - 60));
        ui.Window.Up(new Point(start.X, start.Y - 60));
        ui.RunAnimations();
        Assert.AreEqual(0f, UITest.BoundsOf(panel).Y, .6f, "pulled up 60 px, it opens fully");
        Assert.AreEqual(MaterialSheetValue.Expanded, sheet().CurrentValue);

        // Pulled down past the threshold from fully open, it steps to the half stop, not away.
        ui.Window.Down(start);
        ui.Window.Move(new Point(start.X, start.Y + 10));
        ui.Window.Move(new Point(start.X, start.Y + 60));
        ui.Window.Up(new Point(start.X, start.Y + 60));
        ui.RunAnimations();
        Assert.AreEqual(320f, UITest.BoundsOf(panel).Y, .6f, "pulled down 60 px, it settles on the next anchor down");
        Assert.IsTrue(sheet().IsOpen);

        // A pull that turns round is judged from the anchor behind its last movement: 100 down then 60 back up is 60
        // from the hidden side's nearest anchor behind it, which is the half stop it left, so it returns there.
        ui.Window.Down(start);
        ui.Window.Move(new Point(start.X, start.Y + 100));
        ui.Window.Move(new Point(start.X, start.Y + 40));
        ui.Window.Up(new Point(start.X, start.Y + 40));
        ui.RunAnimations();
        Assert.AreEqual(320f, UITest.BoundsOf(panel).Y, .6f);
        Assert.IsTrue(sheet().IsOpen);

        // And pulled down past the threshold from the half stop, it is dismissed.
        ui.Window.Down(start);
        ui.Window.Move(new Point(start.X, start.Y + 10));
        ui.Window.Move(new Point(start.X, start.Y + 60));
        ui.Window.Up(new Point(start.X, start.Y + 60));
        ui.RunAnimations();
        Assert.IsFalse(sheet().IsOpen, "pulled down 60 px from the half stop, the sheet is dismissed");
    }

    [TestMethod]
    public void TheModalDragHandleIsAButtonThatStepsTheSheet()
    {
        (UITest ui, Func<MaterialSheetSession> sheet) = OpenTallModalSheet();
        using var _ = ui;
        Node panel = ui.FindByTestId("material-bottom-sheet");
        Node handle = ui.FindByTestId("material-sheet-drag-handle-button");
        // Source: BottomSheet.kt, the handle's clickable: PartiallyExpanded -> expand(), Expanded -> animateToDismiss().
        ui.Click(handle);
        ui.RunAnimations();
        Assert.AreEqual(0f, UITest.BoundsOf(panel).Y, .6f, "a press on the handle of a half-open sheet opens it fully");
        Assert.IsTrue(ui.Focus(handle));
        ui.Press(Key.Enter);
        ui.RunAnimations();
        Assert.IsFalse(sheet().IsOpen, "and a press on the handle of a fully open sheet dismisses it");
    }

    [TestMethod]
    public void AStandardSheetReturnsTheDragToItsBodyAsSoonAsItOpensAgain()
    {
        var state = new MaterialBottomSheetState(MaterialSheetValue.Expanded);
        using var ui = UITest.Mount(() => MaterialUI.BottomSheet(Stack(), Stack().Height(1100), state),
            new Size(360, 480));
        var list = ui.FindByTestId<ScrollViewNode>("material-standard-sheet-scroll");
        Node panel = ui.FindByTestId("material-sheet-surface");
        list.ScrollTo(0, 35);
        ui.RunUntilIdle();
        float open = UITest.BoundsOf(panel).Y;

        ui.Window.TouchDown(new Point(120, 150));
        ui.Window.TouchMove(new Point(120, 262));
        ui.RunUntilIdle();
        Assert.AreEqual(0f, list.ScrollOffset.Y);
        Assert.AreEqual(open + 77, UITest.BoundsOf(panel).Y, .5f);
        ui.Window.TouchMove(new Point(120, 142));
        ui.Window.TouchUp(new Point(120, 142));
        ui.RunAnimations();
        Assert.AreEqual(open, UITest.BoundsOf(panel).Y, .5f);
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);
        Assert.AreEqual(43f, list.ScrollOffset.Y);
    }

    [TestMethod]
    public void AReleasedSheetSpringsOnAtItsReleaseSpeedAndStopsAtItsStop()
    {
        // Source: AnchoredDraggable.kt, anchoredDraggableFlingBehavior, and SnapFlingBehavior.kt, animateWithTarget:
        // the snap spring starts at the release velocity and is cut off at its target.
        AppTheme.ReducesMotion = false;
        var state = new MaterialBottomSheetState();
        Node sheet = MaterialUI.BottomSheet(Column(Text("Main")).Padding(16),
            Stack(Text("Body")).Height(200), state).Height(400);
        using var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460));
        ui.RunUntilIdle();
        Node panel = ui.FindByTestId("material-sheet-surface");
        Rect peek = UITest.BoundsOf(panel);
        const float Open = 420f - 248f;

        (float firstFrame, float highest) Release(bool flick)
        {
            state.PartialExpand();
            ui.RunAnimations();
            var grip = new Point(peek.X + 30, peek.Y + 20);
            ui.Window.TouchDown(grip);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(grip.Offset(0, -10));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(grip.Offset(0, -130));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(flick ? 16 : 350));
            ui.Window.TouchUp(grip.Offset(0, -130));
            float released = UITest.BoundsOf(panel).Y;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            float first = released - UITest.BoundsOf(panel).Y;
            float highest = UITest.BoundsOf(panel).Y;
            for (int i = 0; i < 60; i++)
            {
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                highest = MathF.Min(highest, UITest.BoundsOf(panel).Y);
            }
            Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);
            Assert.AreEqual(Open, UITest.BoundsOf(panel).Y, .6f);
            return (first, highest);
        }

        (float atRest, float restHighest) = Release(flick: false);
        (float flicked, float flickHighest) = Release(flick: true);
        Assert.IsGreaterThan(atRest * 2, flicked, $"a flick carries its speed into the spring ({flicked} px against {atRest} px)");
        Assert.IsGreaterThanOrEqualTo(Open - .5f, flickHighest, "and the sheet does not pass the stop it settles on");
        Assert.IsGreaterThanOrEqualTo(Open - .5f, restHighest);

        // Flung down from the open stop onto the peek, which is not an edge the sheet is held within.
        var top = new Point(peek.X + 30, Open + 20);
        ui.Window.TouchDown(top);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchMove(top.Offset(0, 10));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchMove(top.Offset(0, 140));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchUp(top.Offset(0, 140));
        float lowest = 0;
        for (int i = 0; i < 60; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            lowest = MathF.Max(lowest, UITest.BoundsOf(panel).Y);
        }
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue);
        Assert.IsLessThanOrEqualTo(peek.Y + .5f, lowest, "a flick onto the peek stops there");
    }

    [TestMethod]
    public void TheStandardSheetIsDraggedAnywhereOnItAndSettlesOnAnAnchor()
    {
        var state = new MaterialBottomSheetState();
        Node sheet = MaterialUI.BottomSheet(Column(Text("Main")).Padding(16),
            Stack(Text("Body")).Height(200), state).Height(400);
        using var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460));
        ui.RunUntilIdle();

        Node handle = ui.FindByTestId("material-bottom-sheet-handle");
        Node panel = ui.FindByTestId("material-sheet-surface");
        Rect peek = UITest.BoundsOf(panel);
        Assert.AreEqual(248f, peek.Height, .1f);
        Assert.AreEqual(420f - 56f, peek.Y, .1f);

        // Hold the sheet beside its handle and pull it up: it follows the pointer, and springs back when it is released
        // short of the threshold.
        var grip = new Point(peek.X + 30, peek.Y + 20);
        ui.Window.Down(grip);
        ui.Window.Move(new Point(grip.X, grip.Y - 10));
        ui.Window.Move(new Point(grip.X, grip.Y - 40));
        ui.RunAnimations();
        Assert.AreEqual(peek.Y - 40, UITest.BoundsOf(panel).Y, 1f, "a drag moves the sheet while it is held");
        Assert.AreEqual(peek.Height, UITest.BoundsOf(panel).Height, .1f, "and does not resize it");
        ui.Window.Up(new Point(grip.X, grip.Y - 40));
        ui.RunAnimations();
        Assert.AreEqual(peek.Y, UITest.BoundsOf(panel).Y, .6f, "released 40 px up, it settles back at its peek height");
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue);

        ui.Window.Down(grip);
        ui.Window.Move(new Point(grip.X, grip.Y - 10));
        ui.Window.Move(new Point(grip.X, grip.Y - 70));
        ui.Window.Up(new Point(grip.X, grip.Y - 70));
        ui.RunAnimations();
        Assert.AreEqual(420f - 248f, UITest.BoundsOf(panel).Y, .6f, "released 70 px up, it settles fully open");
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);

        // A sheet without a hidden value cannot be dragged below its peek height.
        Rect open = UITest.BoundsOf(panel);
        grip = new Point(open.X + 30, open.Y + 20);
        ui.Window.Down(grip);
        ui.Window.Move(new Point(grip.X, grip.Y + 10));
        ui.Window.Move(new Point(grip.X, grip.Y + 380));
        ui.RunAnimations();
        Assert.AreEqual(peek.Y, UITest.BoundsOf(panel).Y, 1f, "the drag stops at the lowest anchor");
        ui.Window.Up(new Point(grip.X, grip.Y + 380));
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue);

        // Source: BottomSheetScaffold.kt, the handle's clickable: PartiallyExpanded -> expand(); Expanded ->
        // partialExpand() when the sheet has no hidden value.
        ui.Click(handle);
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue, "a tap on the handle expands the sheet");
        ui.Click(handle);
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue, "and another returns it to its peek height");
    }

    [TestMethod]
    public void TheModalSheetHeaderHoldsOnlyItsDragHandle()
    {
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!, Column(Text("Result")).Padding(16)));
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
        Node sheet = MaterialUI.BottomSheet(Column(Text("Main")).Padding(16),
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
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue, "a press beside the handle is not a tap on it");
    }

    [TestMethod]
    public void SheetMetricsSetThePeekHeight()
    {
        var metrics = new MaterialSheetMetrics(peekHeight: 96);
        Assert.AreEqual(96f, metrics.PeekHeight);
        Assert.AreEqual(56f, default(MaterialSheetMetrics).PeekHeight, "a default struct is the Material measurements");
        Assert.AreEqual(MaterialSheetMetrics.Default, MaterialSheetMetrics.Default.With(), "With keeps what it is not given");

        var state = new MaterialBottomSheetState();
        Node sheet = MaterialUI.BottomSheet(Column(Text("Main")).Padding(16), Stack(Text("Body")).Height(200), state, metrics).Height(400);
        using (var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460)))
        {
            ui.RunUntilIdle();
            Assert.AreEqual(420f - 96f, UITest.BoundsOf(ui.FindByTestId("material-sheet-surface")).Y, 1f,
                "the peek stop shows the height the metrics name");
        }

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialSheetMetrics(peekHeight: -1));
    }

    [TestMethod]
    public void TheStandardSheetSettlesOnTheStopsTheReferenceNames()
    {
        var state = new MaterialBottomSheetState(skipHiddenState: false);
        Node sheet = MaterialUI.BottomSheet(Column(Text("Main")).Padding(16),
            Stack(Text("Body")).Height(200), state).Height(400);
        using var ui = UITest.Mount(() => Column(sheet).Padding(20), new Size(520, 460));
        ui.RunUntilIdle();

        Node panel = ui.FindByTestId("material-sheet-surface");
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue, "a standard sheet starts at its peek height");
        Assert.AreEqual(420f - 56f, UITest.BoundsOf(panel).Y, .6f);

        state.Expand();
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Expanded, state.CurrentValue);
        Assert.AreEqual(420f - 248f, UITest.BoundsOf(panel).Y, .6f, "expanded shows the whole sheet");

        state.PartialExpand();
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue);
        Assert.AreEqual(420f - 56f, UITest.BoundsOf(panel).Y, .6f, "and it returns to the peek height");

        state.Hide();
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.Hidden, state.CurrentValue);
        Assert.IsFalse(state.IsVisible);
        Assert.AreEqual(420f, UITest.BoundsOf(panel).Y, .6f, "a hidden sheet is below the region's edge");

        // Source: SheetDefaults.kt, SheetState.show: to the partially expanded anchor when the sheet has one.
        state.Show();
        ui.RunAnimations();
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, state.CurrentValue, "showing a hidden sheet brings it to its peek height");

        // Source: BottomSheetScaffold.kt, rememberBottomSheetScaffoldState: enabledValues = setOf(PartiallyExpanded,
        // Expanded), so a standard sheet has no hidden value unless it is asked for.
        var fixedState = new MaterialBottomSheetState();
        Assert.IsTrue(fixedState.SkipHiddenState, "a standard sheet cannot be hidden by default");
        Assert.ThrowsExactly<InvalidOperationException>(fixedState.Hide);
        Assert.AreEqual(MaterialSheetValue.PartiallyExpanded, fixedState.CurrentValue);
        Assert.ThrowsExactly<ArgumentException>(() => new MaterialBottomSheetState(MaterialSheetValue.Hidden));
    }

    private static void AssertPixelNear(Pixel expected, Pixel actual, string message) =>
        Assert.IsLessThan(3, Pixel.Distance(expected, actual), message);

    [TestMethod]
    public void TheStandardSideSheetSpansItsHeightAndRoundsTheEdgeFacingThePage()
    {
        Node page = Stack(Text("Page").Padding(16)).TestId("side-page");
        Node panel = Stack(Text("Side").Padding(16)).TestId("side-panel");
        using var ui = UITest.Mount(() => MaterialUI.SideSheet(page, panel).Theme(MaterialTheme.Light),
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

    [TestMethod]
    public void ASideSheetIsDrawnAsTheShapeItIsGiven()
    {
        // Standard: the polygon replaces the rounded rectangle, so the window corner is no longer filled.
        using (var ui = UITest.Mount(() => MaterialUI.SideSheet(Stack(Text("Page")), Stack(Text("Side").Padding(16)),
            shape: MaterialShapes.Circle).Theme(MaterialTheme.Light), new Size(900, 400)))
        {
            ui.RunUntilIdle();
            Rect bounds = UITest.BoundsOf(ui.FindByTestId("material-sheet-surface"));
            Image shot = ui.Capture();
            Pixel surface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow));
            AssertPixelNear(surface, shot[(int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + bounds.Height / 2)], "the shape is filled in the middle");
            Assert.IsGreaterThan(3, Pixel.Distance(surface, shot[(int)bounds.Right - 2, (int)bounds.Y + 2]),
                "and the sheet's corner is outside the shape");
        }

        MaterialSheetSession? modal = null;
        Node trigger = Trigger("Open", () => modal = MaterialUI.ModalSideSheet(WindowHost.Current!, Stack(Text("Side").Padding(16)),
            shape: MaterialShapes.Circle));
        using var window = UITest.Mount(() => Column(trigger).Theme(MaterialTheme.Light), new Size(900, 400));
        window.Click(trigger);
        window.RunAnimations();
        Rect panel = UITest.BoundsOf(window.FindByTestId("material-side-sheet"));
        Assert.AreEqual(400f, panel.Height, .1f, "a modal side sheet spans the window's height");
        Assert.AreEqual(0f, panel.Y, .1f);
        Image modalShot = window.Capture();
        Pixel fill = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow));
        AssertPixelNear(fill, modalShot[(int)(panel.X + panel.Width / 2), 200], "the modal sheet's shape is filled in the middle");
        Assert.IsGreaterThan(3, Pixel.Distance(fill, modalShot[(int)panel.Right - 2, 2]), "and its corner is outside the shape");
        modal!.Dispose();
    }

    [TestMethod]
    public void AModalSheetSettlesOnSpringsAndFadesItsScrimApartFromItsMovement()
    {
        AppTheme.ReducesMotion = false;
        MaterialSheetSession? sheet = null;
        Node trigger = Trigger("Open", () => sheet = MaterialUI.ModalBottomSheet(WindowHost.Current!, Stack(Text("No controls")).MinHeight(700)));
        using var ui = UITest.Mount(() => Column(trigger), new Size(480, 640));
        ui.Host.Clock.ReducesMotion = false;
        ui.Click(trigger);
        Node scrim = ui.FindByTestId("material-sheet-scrim");
        Node panel = ui.FindByTestId("material-bottom-sheet");
        ui.RunAnimations();
        Assert.AreEqual(320f, UITest.BoundsOf(panel).Y, .6f);
        Assert.AreEqual(MaterialColors.ScrimOpacity, scrim.GroupOpacity, .005f, "the scrim is at 0.32 once the sheet is shown");

        var start = new Point(240, 420);
        ui.Window.Down(start);
        ui.Window.Move(new Point(start.X, start.Y + 10));
        ui.Window.Move(new Point(start.X, start.Y + 40));
        ui.RunAnimations();
        Assert.AreEqual(MaterialColors.ScrimOpacity, scrim.GroupOpacity, .005f, "a drag that stays nearest an open anchor leaves the scrim alone");
        ui.Window.Up(new Point(start.X, start.Y + 40));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        float settling = UITest.BoundsOf(panel).Y;
        Assert.IsTrue(settling > 320.5f && settling < 360f, $"the release settles over time, not at once: {settling}");
        ui.RunAnimations();
        Assert.AreEqual(320f, UITest.BoundsOf(panel).Y, .6f);

        // Source: ModalBottomSheet.kt: the scrim follows targetValue != Hidden on its own effects spring, so it is on its
        // way out as soon as the sheet is asked to hide, whatever the sheet's position.
        sheet!.Close();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Assert.IsTrue(scrim.GroupOpacity < MaterialColors.ScrimOpacity - .01f && scrim.GroupOpacity >= 0, $"the scrim fades as the sheet hides: {scrim.GroupOpacity}");
        ui.RunAnimations();
        Assert.IsFalse(sheet.IsOpen);
    }

    [TestMethod]
    public void TheStandardBottomSheetCastsItsLevelOneShadow()
    {
        Node body = Stack().Background(MaterialColors.Surface);
        using var ui = UITest.Mount(() => MaterialUI.BottomSheet(body, Stack(Text("Sheet")).Height(100)).Theme(MaterialTheme.Light), new Size(480, 300));
        ui.RunUntilIdle();
        // Source: BottomSheetScaffold.kt: sheetShadowElevation = BottomSheetDefaults.Elevation (Level1).
        Assert.IsGreaterThan(0, ui.Scene.Shadows.Length, "the standard sheet casts a shadow");
    }
}
