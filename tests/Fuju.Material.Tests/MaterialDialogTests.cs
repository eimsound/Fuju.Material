using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDialogTests
{
    private bool? _previousReducedMotion;

    [TestInitialize]
    public void SaveMotionSetting()
    {
        _previousReducedMotion = AppTheme.ReducesMotion;
        AppTheme.ReducesMotion = true;
    }

    [TestCleanup]
    public void RestoreMotionSetting() => AppTheme.ReducesMotion = _previousReducedMotion;

    [TestMethod]
    public void ARefusedOutsidePressLeavesTheDialogsFieldFocused()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            int requests = 0;
            MaterialTextFieldNode field = MaterialUI.OutlinedTextField();
            using var ui = UITest.Mount(() => Stack(Text("Page")), new Size(480, 640));
            MaterialDialogSession dialog = MaterialUI.AlertDialog(ui.Host, "Rename", MaterialUI.TextButton("Save", () => { }),
                text: field, onDismissRequest: () => requests++);
            Assert.IsTrue(ui.Focus(field.Editor));
            ui.Window.Click(new Point(8, 8));
            Assert.AreEqual(1, requests);
            Assert.IsTrue(dialog.IsOpen);
            Assert.IsTrue(field.Editor.IsFocused, "the press on the scrim did not take the field's focus away");
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void BasicDialogHasMaterialBoundsModalKeyboardDismissalAndFocusRestore()
    {
        int backgroundClicks = 0, dismissals = 0;
        MaterialDialogSession? session = null;
        Node confirm = MaterialUI.FilledButton("OK", () => session!.Close());
        var opener = Stack(Text("Open")).MinHeight(48).Clickable(() => session = MaterialUI.Dialog(WindowHost.Current!, "Confirm", Text("Continue?"),
            confirm,
            Stack(Text("Cancel")).MinHeight(40).Clickable(() => session!.Close()).Role(SemanticRole.Button).AccessibleName("Cancel"),
            onDismiss: () => dismissals++)).Role(SemanticRole.Button).AccessibleName("Open dialog");
        var background = Stack(Text("Background")).MinHeight(48).Clickable(() => backgroundClicks++);
        using var ui = UITest.Mount(() => Column(opener, background), new Size(640, 480));
        Assert.IsTrue(ui.Focus(opener));
        ui.Click(opener);
        Assert.IsTrue(session!.IsOpen);
        Node surface = ui.FindByTestId("material-dialog-surface");
        Rect bounds = UITest.BoundsOf(surface);
        Assert.IsTrue(bounds.Width >= 280 && bounds.Width <= 560, $"Material basic-dialog width: {bounds}");
        Pixel pixel = ui.Capture()[(int)(bounds.X + 12), (int)(bounds.Y + 12)];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh)), pixel) <= 1);
        Assert.IsTrue(confirm.IsFocused, "confirm action receives initial focus");
        Rect backgroundBounds = UITest.BoundsOf(background);
        ui.Window.Click(new Point(backgroundBounds.X + backgroundBounds.Width / 2, backgroundBounds.Y + backgroundBounds.Height / 2));
        Assert.AreEqual(0, backgroundClicks, "modal overlay blocks background pointer input");
        ui.Press(Key.Escape);
        Assert.IsFalse(session.IsOpen);
        Assert.AreEqual(1, dismissals);
        Assert.IsTrue(opener.IsFocused, "closing restores caller focus");
        session.Dismiss();
        Assert.AreEqual(1, dismissals, "dismiss callback is once-only");
    }

    [TestMethod]
    public void BasicDialogAnimatesScrimAndKeepsModalUntilExitCompletes()
    {
        AppTheme.ReducesMotion = false;
        int backgroundClicks = 0, dismissals = 0;
        MaterialDialogSession? session = null;
        Node confirm = MaterialUI.FilledButton("Confirm action", static () => { });
        Node marker = Stack().Width(240).Height(24).Background(Color.Hex(0xFFFF00FF)).TestId("dialog-marker");
        Node trigger = Stack(Text("Open")).MinHeight(48).Focusable().TabStop(true).Clickable(() => session = MaterialUI.Dialog(
            WindowHost.Current!, "Confirm", Column(Text("Continue?"), marker), confirm, onDismiss: () => dismissals++));
        Node background = Stack(Text("Background")).MinHeight(48).Clickable(() => backgroundClicks++);
        using var ui = UITest.Mount(() => Column(trigger, background).Theme(MaterialTheme.Light), new Size(640, 480));
        ui.Focus(trigger); ui.Click(trigger);
        Node surface = ui.FindByTestId("material-dialog-surface");
        float startOpacity = surface.GroupOpacity;
        Assert.IsTrue(startOpacity < .1f, $"surface entry starts transparent: {startOpacity}");
        Pixel start = ui.Capture()[10, 220];
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float opacity16 = surface.GroupOpacity;
        int width16 = MarkerWidth(ui.Capture());
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float opacity32 = surface.GroupOpacity;
        int width32 = MarkerWidth(ui.Capture());
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float opacity48 = surface.GroupOpacity;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float middleOpacity = surface.GroupOpacity;
        int width64 = MarkerWidth(ui.Capture());
        Pixel middle = ui.Capture()[10, 220];
        Assert.IsTrue(new[] { opacity16, opacity32, opacity48, middleOpacity }.Any(x => x > .1f && x < .99f), $"opacity samples={opacity16}, {opacity32}, {opacity48}, {middleOpacity}");
        Assert.IsTrue(width64 > width32 && width32 >= width16, $"marker width follows scale: {width16}, {width32}, {width64}");
        Assert.AreNotEqual(start, middle, "scrim alpha changes during entry");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.AreEqual(1f, surface.GroupOpacity, .01f);
        session!.Dismiss();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.IsTrue(session.IsOpen == false, "IsOpen becomes false as closing begins");
        Rect b = UITest.BoundsOf(background);
        ui.Window.Click(new Point(b.X + b.Width / 2, b.Y + b.Height / 2));
        Assert.AreEqual(0, backgroundClicks, "modal ownership blocks background input during exit");
        Assert.AreEqual(0, dismissals, "dismiss callback waits until removal and focus restoration");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.IsTrue(trigger.IsFocused);
        Assert.AreEqual(1, dismissals);
    }

    [TestMethod]
    public void FullScreenDialogMovesVisibleMarkerFromBelowAndBackOnExit()
    {
        AppTheme.ReducesMotion = false;
        MaterialDialogSession? session = null;
        Node marker = Stack().Width(180).Height(18).Background(Color.Hex(0xFFFF00FF));
        Node trigger = Stack(Text("Open")).MinHeight(48).Focusable().TabStop(true).Clickable(() => session = MaterialUI.FullScreenDialog(
            WindowHost.Current!, "Full screen", Column(marker), MaterialUI.FilledButton("Save", static () => { })));
        using var ui = UITest.Mount(() => trigger.Theme(MaterialTheme.Light), new Size(420, 420));
        ui.Focus(trigger); ui.Click(trigger);
        Image image = ui.Capture();
        int y0 = MarkerTop(image);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80)); int y80 = MarkerTop(ui.Capture());
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80)); int y160 = MarkerTop(ui.Capture());
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800)); int yEnd = MarkerTop(ui.Capture());
        Assert.IsTrue(y0 < 0 || y0 > y80, $"initial marker starts below/invisible: {y0}, then {y80}");
        Assert.IsTrue(y80 >= 0 && y160 >= 0 && yEnd >= 0 && yEnd < y160 && y160 <= y80, $"marker travels upward: {y80}, {y160}, {yEnd}");
        session!.Close(); ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        int yExit = MarkerTop(ui.Capture());
        Assert.IsTrue(yExit > yEnd, $"marker moves down on exit: {yEnd} -> {yExit}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800)); Assert.IsTrue(trigger.IsFocused);
    }

    [TestMethod]
    public void FirstCloseRequestWinsReopenCancelsDismissAndDisposeCompletesAcceptedDismiss()
    {
        AppTheme.ReducesMotion = false;
        int notices = 0; MaterialDialogSession? session = null; Fuju.WindowHost? host = null;
        Node trigger = Stack(Text("Open")).MinHeight(48).Focusable().TabStop(true).Clickable(() => session = MaterialUI.Dialog(
            host ??= WindowHost.Current!, "Dialog", Text("Body"), MaterialUI.FilledButton("OK", static () => { }), onDismiss: () => notices++));
        using var ui = UITest.Mount(() => trigger, new Size(420, 320)); ui.Focus(trigger); ui.Click(trigger);
        session!.Close();
        ui.Press(Key.Escape);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.AreEqual(0, notices, "Escape cannot upgrade the first programmatic Close");
        Assert.IsTrue(trigger.IsFocused);
        session = MaterialUI.Dialog(host!, "Dialog", Text("Body"), MaterialUI.FilledButton("OK", static () => { }), onDismiss: () => notices++);
        Node overlay = ui.FindByTestId("material-dialog");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        session.Dismiss();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        float exitOpacity = ui.FindByTestId("material-dialog-surface").GroupOpacity;
        Assert.IsTrue(exitOpacity > 0 && exitOpacity < 1, $"in-flight exit opacity: {exitOpacity}");
        session.Reopen();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(900));
        Assert.IsTrue(session.IsOpen); Assert.AreEqual(0, notices); Assert.AreSame(overlay, ui.FindByTestId("material-dialog"));
        session.Dismiss(); session.Dispose();
        Assert.AreEqual(1, notices, "Dispose immediately completes a pending accepted dismiss once");
        Assert.IsTrue(trigger.IsFocused); Assert.IsFalse(session.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.AreEqual(1, notices, "the interrupted animation cannot notify twice");
    }

    private static int MarkerWidth(Image image)
    {
        int best = 0;
        for (int y = 0; y < image.Height; y++)
        {
            int count = 0;
            for (int x = 0; x < image.Width; x++)
            {
                count = IsMarker(image[x, y]) ? count + 1 : 0;
                best = Math.Max(best, count);
            }
        }
        return best;
    }

    private static int MarkerTop(Image image)
    {
        for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
            if (IsMarker(image[x, y])) return y;
        return -1;
    }

    private static bool IsMarker(Pixel pixel) => pixel.R > 120 && pixel.B > 120 && pixel.G < 150;

    [TestMethod]
    public void CustomFocusIsInDialogTreeTabCyclesEscapeRestoresAndDialogCanReopen()
    {
        MaterialDialogSession? session = null;
        Node? custom = null, input = null, disabled = null, hidden = null, dismiss = null, confirm = null;
        int dismissals = 0;
        var opener = Stack(Text("Open")).MinHeight(48).Clickable(() =>
        {
            custom = Stack(Text("Review")).MinHeight(40).Focusable().TabStop(true);
            input = Stack(Text("Second input")).MinHeight(40).Focusable().TabStop(true);
            disabled = Stack(Text("Disabled")).MinHeight(40).Focusable().TabStop(true).Enabled(false);
            hidden = Stack(Text("Hidden")).MinHeight(40).Focusable().TabStop(true).Visible(false);
            dismiss = Stack(Text("Cancel")).MinHeight(40).Focusable().TabStop(true);
            confirm = Stack(Text("OK")).MinHeight(40).Focusable().TabStop(true);
            session = MaterialUI.Dialog(WindowHost.Current!, "Review", Column(custom, input, disabled, hidden, Text("Details")), confirm, dismiss, initialFocus: custom, onDismiss: () => dismissals++);
        }).Role(SemanticRole.Button).AccessibleName("Open dialog");
        using var ui = UITest.Mount(() => Column(opener), new Size(640, 480));
        Assert.IsTrue(ui.Focus(opener));
        ui.Click(opener);
        Assert.IsTrue(custom!.IsFocused);
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(input!.IsFocused, "Tab traverses the second caller content control");
        ui.Tab();
        // AlertDialogFlowRow's first child is the confirm button, shown last: focus follows the children's order.
        Assert.IsTrue(confirm!.IsFocused, "disabled and hidden nodes are skipped; traversal reaches the confirm action, the buttons' first child");
        ui.Tab();
        Assert.IsTrue(dismiss!.IsFocused, "traversal reaches the dismiss action");
        ui.Tab();
        Assert.IsTrue(custom.IsFocused, "Tab wraps at the last action to first content control");
        Assert.IsFalse(disabled!.IsFocused || hidden!.IsFocused);
        Assert.IsTrue(ui.Tab(backward: true));
        Assert.IsTrue(dismiss.IsFocused, "Shift+Tab wraps backward to the last action");
        ui.Press(Key.Escape);
        Assert.IsFalse(session!.IsOpen);
        Assert.AreEqual(1, dismissals);
        Assert.IsTrue(opener.IsFocused, "Escape restores focus to the invoking control");
        ui.Click(opener);
        Assert.IsTrue(session!.IsOpen, "dialog can be opened again after dismissal");
        Assert.IsTrue(custom.IsFocused);
        session.Close();
        Assert.IsTrue(opener.IsFocused);
    }

    [TestMethod]
    public void FullScreenShellFillsWideAndNarrowViewportsWhileContentColumnScrollsBetweenPinnedBars()
    {
        MaterialDialogSession? session = null;
        foreach (Size size in new[] { new Size(900, 720), new Size(480, 720) })
        {
            var opener = Stack(Text("Open full screen")).MinHeight(48).Clickable(() => session = MaterialUI.FullScreenDialog(
                WindowHost.Current!, "Edit details", Column(Enumerable.Range(0, 24).Select(i => Text($"Paragraph {i}").MinHeight(44)).ToArray()).TestId("full-screen-content"),
                Stack(Text("Save")).Focusable().TestId("full-screen-confirm"), Stack(Text("Cancel")).Focusable().TestId("full-screen-cancel")));
            using var ui = UITest.Mount(() => Column(opener), size);
            Assert.IsTrue(ui.Focus(opener));
            ui.Click(opener);
            Rect overlayBounds = UITest.BoundsOf(ui.FindByTestId("material-dialog"));
            Rect surfaceBounds = UITest.BoundsOf(ui.FindByTestId("material-dialog-surface"));
            Rect contentBounds = UITest.BoundsOf(ui.FindByTestId("material-dialog-scroll"));
            Assert.IsTrue(surfaceBounds.Width >= size.Width && surfaceBounds.Height >= size.Height, $"full-screen shell covers viewport {size}: {surfaceBounds}");
            Assert.IsTrue(overlayBounds.Width >= size.Width && overlayBounds.Height >= size.Height);
            Assert.IsTrue(contentBounds.Width <= 560, $"content column obeys 560dp max: {contentBounds}");
            Assert.IsTrue(contentBounds.Height < 24 * 44, "long content is constrained to the scroll viewport");
            Assert.IsTrue(ui.FindByTestId("full-screen-confirm").IsEffectivelyVisible, "pinned action remains visible");
            ui.Press(Key.Escape);
            Assert.IsFalse(session!.IsOpen);
            Assert.IsTrue(opener.IsFocused);
        }
    }



    [TestMethod]
    public void BasicDialogLaysOutItsIconTitleTextAndButtonsAsAlertDialogContentDoes()
    {
        MaterialDialogSession? session = null;
        Node icon = Icon(Glyphs.Close).Width(24).Height(24);
        Node body = Text("Supporting text").TestId("body-text");
        Node confirm = MaterialUI.TextButton("Confirm", () => { });
        Node dismiss = MaterialUI.TextButton("Dismiss", () => { });
        var opener = Stack(Text("Open")).MinHeight(48).Clickable(() => session = MaterialUI.Dialog(WindowHost.Current!,
            "Title", body, confirm, dismiss, icon: icon));
        using var ui = UITest.Mount(() => Column(opener).Theme(MaterialTheme.Light), new Size(640, 480));
        ui.Click(opener);
        ui.RunAnimations();
        Rect surface = UITest.BoundsOf(ui.FindByTestId("material-dialog-surface"));
        Rect glyph = UITest.BoundsOf(icon);
        Rect title = UITest.BoundsOf(ui.FindByTestId("material-dialog-title"));
        Rect text = UITest.BoundsOf(body);
        Rect c = UITest.BoundsOf(confirm), d = UITest.BoundsOf(dismiss);
        float centre = surface.X + surface.Width / 2;
        Assert.AreEqual(surface.Y + 24, glyph.Y, .6f, "the icon is at the top, inside the 24 dp padding");
        Assert.AreEqual(centre, glyph.X + glyph.Width / 2, .6f, "centred above the title");
        Assert.AreEqual(glyph.Bottom + 16, title.Y, .6f, "with 16 dp below it");
        Assert.AreEqual(centre, title.X + title.Width / 2, .6f, "a title under an icon is centred");
        Assert.AreEqual(title.Bottom, text.Y, .6f, "the text follows the title's 16 dp padding");
        Assert.AreEqual(surface.X + 24, text.X, .6f, "at the start");
        Assert.AreEqual(text.Bottom + 24, c.Y, .6f, "with 24 dp between the text and the buttons");
        Assert.AreEqual(surface.Right - 24, c.Right, .6f, "the confirm button is at the end");
        Assert.AreEqual(c.X - 8, d.Right, .6f, "the dismiss button is 8 dp before it");
        Assert.AreEqual(surface.Bottom - 24, Math.Max(c.Bottom, d.Bottom), .6f);
        Image shot = ui.Capture();
        Assert.IsLessThan(3, Nearest(shot, glyph, MaterialTheme.Light.Get(MaterialColors.Secondary)), "the icon takes the Secondary role");
        Assert.IsLessThan(3, Nearest(shot, text, MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant)), "the text takes OnSurfaceVariant");
        Assert.IsGreaterThan(3, Nearest(shot, text, MaterialTheme.Light.Get(MaterialColors.OnSurface)), "not OnSurface");
        session!.Close();
    }

    [TestMethod]
    public void BasicAlertDialogKeepsTheCallersSurfaceAndPassesItsWidthLimitsToTheContent()
    {
        var color = Color.Hex(0x034740);
        Node opener = MaterialUI.TextButton("Open", static () => { });
        using var ui = UITest.Mount(() => Column(opener), new Size(720, 540));
        ui.Focus(opener);
        Node skip = MaterialUI.TextButton("Unavailable", static () => { }).Enabled(false);
        Node first = MaterialUI.TextButton("Listen", static () => { });
        Node second = MaterialUI.TextButton("Later", static () => { });
        Node custom = Column(skip, first, second).Background(color);
        using var session = MaterialUI.BasicAlertDialog(ui.Host, "Voice note", custom);
        ui.RunUntilIdle();
        Node dialog = ui.FindAccessible(SemanticRole.Dialog, "Voice note").Node!;
        Assert.AreSame(first, ui.Host.FocusedNode);
        Assert.IsNull(ui.TryFind(node => node is TextNode label && label.Content == "Voice note"));
        Assert.AreEqual(280, custom.Bounds.Width);
        Assert.AreEqual(UITest.BoundsOf(dialog), UITest.BoundsOf(custom));
        Rect bounds = UITest.BoundsOf(custom);
        Assert.AreEqual(Pixel.Of(color), ui.Capture()[(int)bounds.Right - 1, (int)bounds.Top + 1]);
        ui.Tab();
        Assert.IsTrue(second.IsFocused);
        ui.Tab();
        Assert.IsTrue(first.IsFocused);
        custom.Width(650);
        ui.RunUntilIdle();
        Assert.AreEqual(560f, custom.Bounds.Width);
        ui.Window.Resize(new Size(252, 420), 1);
        ui.RunUntilIdle();
        Assert.AreEqual(252f, custom.Bounds.Width);
        ui.Press(Key.Escape);
        Assert.IsFalse(session.IsOpen);
        Assert.IsTrue(opener.IsFocused);
    }

    [TestMethod]
    public void ABasicDialogCanKeepARequestedDismissalPendingEvenWithoutTabStops()
    {
        int requests = 0, closes = 0;
        Node opener = MaterialUI.TextButton("Open", static () => { });
        using var ui = UITest.Mount(() => Column(opener), new Size(720, 540));
        ui.Focus(opener);
        using var session = MaterialUI.BasicAlertDialog(ui.Host, "Downloading", Stack(Text("Preparing")).Padding(20),
            onDismiss: () => closes++, onDismissRequest: () => requests++);
        ui.RunUntilIdle();
        Node dialog = ui.FindAccessible(SemanticRole.Dialog, "Downloading").Node!;
        Assert.AreSame(dialog, ui.Host.FocusedNode);
        ui.Press(Key.Escape);
        Assert.AreEqual(1, requests);
        Assert.IsTrue(session.IsOpen);
        ui.Window.Click(new Point(20, 20));
        Assert.AreEqual(2, requests);
        Assert.AreEqual(0, closes);
        session.Dismiss();
        Assert.AreEqual(1, closes);
        Assert.IsTrue(opener.IsFocused);
    }

    [TestMethod]
    public void AnAlertWithoutATitleNeedsOnlyItsSupportingTextAndConfirmation()
    {
        using var ui = UITest.Mount(() => Stack(), new Size(640, 440));
        Node confirm = MaterialUI.TextButton("OK", static () => { });
        Node message = Text("Sending complete");
        using var session = MaterialUI.AlertDialog(ui.Host, "Status", confirm, text: message,
            dismissOnClickOutside: false, dismissOnEscape: false);
        ui.RunUntilIdle();
        Rect panel = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Dialog, "Status").Node!);
        Assert.IsTrue(confirm.IsFocused);
        Assert.AreEqual(panel.Top + 24, UITest.BoundsOf(message).Top, .5f, "there is no title padding");
        Assert.AreEqual(UITest.BoundsOf(message).Bottom + 24, UITest.BoundsOf(confirm).Top, .5f);
        ui.Window.Click(new Point(8, 8));
        ui.Press(Key.Escape);
        Assert.IsTrue(session.IsOpen);
        session.Close();
        Assert.IsFalse(session.IsOpen);
    }

    [TestMethod]
    public void AnAlertCanPutALiveHeadingImmediatelyBeforeItsActions()
    {
        using var ui = UITest.Mount(() => Stack(), new Size(640, 440));
        var name = new Signal<string>("Ready?");
        Node title = Text(() => name.Value).Wrap();
        Node confirm = MaterialUI.TextButton("Go", static () => { });
        using var session = MaterialUI.AlertDialog(ui.Host, "Run", confirm, title: title);
        ui.RunUntilIdle();
        Assert.IsTrue(title.IsMounted);
        Assert.AreEqual(UITest.BoundsOf(title).Bottom + 16, UITest.BoundsOf(confirm).Top, 1);
        name.Value = "Ready to start downloading the next volume in this collection?";
        ui.RunUntilIdle();
        Assert.IsTrue(title.Bounds.Height > 32);
        Assert.AreEqual(UITest.BoundsOf(title).Bottom + 16, UITest.BoundsOf(confirm).Top, 1);
        Assert.IsTrue(confirm.IsFocused);
    }

    [TestMethod]
    public void AnAlertWithDisabledConfirmationStartsOnTheNextEnabledAction()
    {
        Node opener = MaterialUI.TextButton("Open", static () => { });
        using var ui = UITest.Mount(() => Column(opener), new Size(640, 440));
        ui.Focus(opener);
        Node confirm = MaterialUI.TextButton("Delete", static () => { }).Enabled(false);
        Node cancel = MaterialUI.TextButton("Close", static () => { });
        using var session = MaterialUI.AlertDialog(ui.Host, "Details", confirm, dismissButton: cancel);
        ui.RunUntilIdle();
        Assert.IsTrue(cancel.IsFocused);
        ui.Press(Key.Escape);
        Assert.IsFalse(session.IsOpen);
        Assert.IsTrue(opener.IsFocused);
    }

    [TestMethod]
    public void ATwoLineAlertAndTwoWrappedActionsFitInAShortWindow()
    {
        using var ui = UITest.Mount(() => Stack(), new Size(320, 250));
        Node message = Text("First line\nSecond line");
        Node confirm = MaterialUI.TextButton("Allow a more accurate location for this device", static () => { });
        Node cancel = MaterialUI.TextButton("Keep using the current location settings", static () => { });
        using var session = MaterialUI.Dialog(ui.Host, "Location", message, confirm, cancel);
        ui.RunUntilIdle();
        var scroll = (ScrollViewNode)ui.FindByTestId("material-dialog-scroll");
        Assert.AreEqual(0f, scroll.MaxScrollOffset.Y, "shorten the gaps before scrolling two lines");
        Assert.IsTrue(UITest.BoundsOf(message).Bottom + 8 <= UITest.BoundsOf(confirm).Top);
        Assert.IsTrue(UITest.BoundsOf(cancel).Bottom <= 234);
        Assert.IsTrue(UITest.BoundsOf(confirm).Bottom <= UITest.BoundsOf(cancel).Top);
    }

    [TestMethod]
    public void AFullScreenEditorWrapsLongActionsAboveTheWindowEdge()
    {
        using var ui = UITest.Mount(() => Stack(), new Size(320, 360));
        Node confirm = MaterialUI.TextButton("Save these changes to this device", static () => { });
        Node dismiss = MaterialUI.TextButton("Discard the changes and keep editing", static () => { });
        using var session = MaterialUI.FullScreenDialog(ui.Host, "Edit profile",
            Column(Text("Name"), Spacer().Height(720)), confirm, dismiss);
        ui.RunUntilIdle();
        Rect actions = UITest.BoundsOf(confirm), other = UITest.BoundsOf(dismiss);
        Rect scroller = UITest.BoundsOf(ui.FindByTestId("material-dialog-scroll"));
        Assert.IsTrue(actions.Left >= 24 && actions.Right <= 296);
        Assert.IsTrue(other.Left >= 24 && other.Right <= 296);
        Assert.IsTrue(actions.Top >= scroller.Bottom && actions.Bottom <= other.Top && other.Bottom <= 336);
        ui.Window.Resize(new Size(880, 1200), 1);
        ui.RunUntilIdle();
        float end = Math.Max(UITest.BoundsOf(confirm).Bottom, UITest.BoundsOf(dismiss).Bottom);
        Assert.IsTrue(end is >= 1160 and <= 1176, $"the action group stays at the bottom of the window: {end}");
        Assert.IsTrue(confirm.IsFocused);
    }

    [TestMethod]
    public void AShortDialogKeepsItsActionsReachableAsLongContentScrolls()
    {
        Node last = Text("End of details");
        Node content = Column(Text("First"), Spacer().Height(420), last);
        int clicks = 0;
        Node accept = MaterialUI.TextButton("Save changes to this document", () => clicks++);
        Node decline = MaterialUI.TextButton("Keep the original document instead", () => { });
        using var ui = UITest.Mount(() => Stack(), new Size(296, 260));
        using var session = MaterialUI.Dialog(ui.Host, "Save changes?", content, accept, decline);
        ui.RunAnimations();
        Rect panel = UITest.BoundsOf(ui.FindByTestId("material-dialog-surface"));
        Rect first = UITest.BoundsOf(accept), second = UITest.BoundsOf(decline);
        Assert.IsTrue(first.Bottom <= second.Top && second.Bottom <= panel.Bottom - 16,
            "the buttons fit above the bottom padding");
        Assert.IsTrue(UITest.BoundsOf(last).Bottom > first.Top);
        var article = (ScrollViewNode)ui.FindByTestId("material-dialog-scroll");
        ui.Tab(backward: true);
        Assert.AreSame(article, ui.Host.FocusedNode);
        ui.Press(Key.PageDown);
        ui.RunAnimations();
        Assert.IsTrue(article.ScrollOffset.Y > 0);
        ui.Scroll(article, 0, 1000);
        ui.RunAnimations();
        Assert.IsTrue(UITest.BoundsOf(last).Bottom <= first.Top);
        Assert.AreEqual(first, UITest.BoundsOf(accept));
        Assert.AreEqual(second, UITest.BoundsOf(decline));
        ui.Click(accept);
        Assert.AreEqual(1, clicks);
        ui.Window.Resize(new Size(820, 800), 1);
        ui.RunUntilIdle();
        Assert.AreEqual(UITest.BoundsOf(ui.FindByTestId("material-dialog-surface")).Bottom - 24,
            Math.Max(UITest.BoundsOf(accept).Bottom, UITest.BoundsOf(decline).Bottom), 1);
        Assert.IsFalse(article.IsTabStop);
        Assert.IsTrue(UITest.BoundsOf(content).Top >= UITest.BoundsOf(ui.FindByTestId("material-dialog-title")).Bottom);
    }

    [TestMethod]
    public void BasicDialogWithoutAnIconStartsItsTitleAndStacksButtonsThatDoNotFit()
    {
        MaterialDialogSession? session = null;
        Node confirm = MaterialUI.TextButton("Confirm this rather long action now", () => { });
        Node dismiss = MaterialUI.TextButton("Dismiss and keep editing instead", () => { });
        var opener = Stack(Text("Open")).MinHeight(48).Clickable(() => session = MaterialUI.Dialog(WindowHost.Current!,
            "Title", Text("Text"), confirm, dismiss));
        // A 340 px window leaves the dialog less room than the two buttons need side by side.
        using var ui = UITest.Mount(() => Column(opener), new Size(340, 480));
        ui.Click(opener);
        ui.RunAnimations();
        Rect surface = UITest.BoundsOf(ui.FindByTestId("material-dialog-surface"));
        Rect title = UITest.BoundsOf(ui.FindByTestId("material-dialog-title"));
        Rect c = UITest.BoundsOf(confirm), d = UITest.BoundsOf(dismiss);
        Assert.AreEqual(surface.X + 24, title.X, .6f, "a title without an icon is at the start");
        // Source: AlertDialog.kt, AlertDialogFlowRow: stacked, the confirm button comes first, and each is at the end.
        Assert.IsTrue(c.Bottom <= d.Y, $"the buttons stack, confirm above dismiss: confirm={c}, dismiss={d}");
        Assert.AreEqual(0f, d.Y - c.Bottom, .6f, "their 48 dp targets touching, which leaves 8 dp between their 40 dp containers");
        Assert.AreEqual(48f, c.Height, .6f);
        Assert.AreEqual(surface.Right - 24, c.Right, .6f, "confirm at the end");
        Assert.AreEqual(surface.Right - 24, d.Right, .6f, "dismiss at the end");
        Assert.IsTrue(c.X >= surface.X + 24 - .6f && d.X >= surface.X + 24 - .6f, "neither overflows the dialog");
        session!.Close();
    }

    /// <summary>How near the nearest pixel inside a rectangle comes to a colour.</summary>
    private static int Nearest(Image shot, Rect bounds, Color color)
    {
        Pixel wanted = Pixel.Of(color);
        int nearest = int.MaxValue;
        for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
            for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
                nearest = Math.Min(nearest, Pixel.Distance(shot[x, y], wanted));
        return nearest;
    }
}
