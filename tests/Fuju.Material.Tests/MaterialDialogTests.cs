using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDialogTests
{
    [TestMethod]
    public void BasicDialogHasMaterialBoundsModalKeyboardDismissalAndFocusRestore()
    {
        int backgroundClicks = 0, dismissals = 0;
        MaterialDialogSession? session = null;
        Node confirm = Stack(Text("OK")).MinHeight(40).Clickable(() => session!.Close()).Role(SemanticRole.Button).AccessibleName("Confirm");
        var opener = Stack(Text("Open")).MinHeight(48).Clickable(() => session = MaterialDialog.Show(WindowHost.Current!, "Confirm", Text("Continue?"),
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
            session = MaterialDialog.Show(WindowHost.Current!, "Review", Column(custom, input, disabled, hidden, Text("Details")), confirm, dismiss, initialFocus: custom, onDismiss: () => dismissals++);
        }).Role(SemanticRole.Button).AccessibleName("Open dialog");
        using var ui = UITest.Mount(() => Column(opener), new Size(640, 480));
        Assert.IsTrue(ui.Focus(opener));
        ui.Click(opener);
        Assert.IsTrue(custom!.IsFocused);
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(input!.IsFocused, "Tab traverses the second caller content control");
        ui.Tab();
        Assert.IsTrue(dismiss!.IsFocused, "disabled and hidden nodes are skipped; traversal reaches dismiss action");
        ui.Tab();
        Assert.IsTrue(confirm!.IsFocused, "traversal reaches confirm action");
        ui.Tab();
        Assert.IsTrue(custom.IsFocused, "Tab wraps at the last action to first content control");
        Assert.IsFalse(disabled!.IsFocused || hidden!.IsFocused);
        Assert.IsTrue(ui.Tab(backward: true));
        Assert.IsTrue(confirm.IsFocused, "Shift+Tab wraps backward to the last action");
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
            var opener = Stack(Text("Open full screen")).MinHeight(48).Clickable(() => session = MaterialDialog.ShowFullScreen(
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


}
