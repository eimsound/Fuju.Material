using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerDialogTests
{
    [TestCleanup]
    public void Cleanup() => Fuju.Theming.AppTheme.ReducesMotion = null;

    [TestMethod]
    public void ModalCancelRestoresSelectionAndFocusAndConfirmCommits()
    {
        var original = new DateOnly(2024, 3, 10);
        var state = new MaterialDatePickerState(original);
        DateOnly? confirmed = null;
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialDatePickerDialog.Show(WindowHost.Current!, state, date => confirmed = date)).Role(SemanticRole.Button).AccessibleName("Open date picker");
        using var ui = UITest.Mount(() => Column(open), new Size(480, 640));

        Assert.IsTrue(ui.Focus(open));
        ui.Click(open);
        Assert.IsTrue(session!.IsOpen);
        Node surface = ui.FindByTestId("date-picker-dialog").Children[1];
        Rect surfaceBounds = UITest.BoundsOf(surface);
        Assert.AreEqual(360f, surfaceBounds.Width, 0.1f, "modal width matches DatePickerModalTokens.ContainerWidth");
        Assert.IsTrue(surfaceBounds.Height <= 568f, $"modal height is capped by ContainerHeight: {surfaceBounds}");
        Pixel surfacePixel = ui.Capture()[(int)(surfaceBounds.X + 12), (int)(surfaceBounds.Y + 12)];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh)), surfacePixel) <= 1,
            "modal surface resolves DatePickerModalTokens.ContainerColor");
        ui.Click(ui.FindByTestId("date-cell-15")); // March 11.
        Assert.AreEqual(new DateOnly(2024, 3, 11), state.SelectedDate);
        session.Cancel();
        Assert.AreEqual(original, state.SelectedDate);
        Assert.IsFalse(session.IsOpen);
        Assert.IsTrue(open.IsFocused, "removing the modal overlay restores the previously focused caller control");

        session = null;
        ui.Click(open);
        ui.Click(ui.FindByTestId("date-cell-16")); // March 12.
        ui.Click(ui.FindByTestId("date-dialog-confirm"));
        Assert.AreEqual(new DateOnly(2024, 3, 12), confirmed);
        Assert.IsFalse(session!.IsOpen);
    }

    [TestMethod]
    public void RangeDialogCannotConfirmIncompleteSelectionAndCancelRestoresRange()
    {
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10));
        MaterialDatePickerDialogSession? session = null;
        DateOnly? confirmedStart = null, confirmedEnd = null;
        var open = Stack(Text("Choose range")).MinHeight(40).Clickable(() =>
            session = MaterialDatePickerDialog.ShowRange(WindowHost.Current!, state, (start, end) => { confirmedStart = start; confirmedEnd = end; })).Role(SemanticRole.Button).AccessibleName("Open range picker");
        using var ui = UITest.Mount(() => Column(open), new Size(480, 640));

        ui.Click(open);
        Assert.IsFalse(session!.Confirm(), "an incomplete range stays open");
        Assert.IsTrue(session.IsOpen);
        ui.Click(ui.FindByTestId("range-date-cell-9")); // Earlier than the selected start: restarts the range.
        Assert.IsNull(state.SelectedEndDate);
        session.Cancel();
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        Assert.IsNull(state.SelectedEndDate);

        ui.Click(open);
        ui.Click(ui.FindByTestId("range-date-cell-15"));
        Assert.IsTrue(session!.Confirm());
        Assert.AreEqual(new DateOnly(2024, 3, 10), confirmedStart);
        Assert.AreEqual(new DateOnly(2024, 3, 11), confirmedEnd);
    }

    [TestMethod]
    public void OutsideDismissRestoresStateCallsDismissOnceDoesNotClickThroughAndRestoresFocusAfterExit()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10));
        int underlyingClicks = 0, dismissals = 0;
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialDatePickerDialog.Show(WindowHost.Current!, state, _ => { }, () => dismissals++)).Role(SemanticRole.Button).AccessibleName("Open date picker");
        var background = Stack(Text("Background")).MinHeight(40).Clickable(() => underlyingClicks++);
        using var ui = UITest.Mount(() => Column(open, background), new Size(480, 640));
        Assert.IsTrue(ui.Focus(open));
        ui.Click(open);
        Rect backdropBounds = UITest.BoundsOf(ui.FindByTestId("date-dialog-backdrop"));
        Rect dialogBounds = UITest.BoundsOf(ui.FindByTestId("date-picker-dialog").Children[1]);
        Assert.IsTrue(backdropBounds.Width >= 480 && backdropBounds.Height >= 640, $"scrim should fill overlay bounds; actual {backdropBounds}");
        Assert.IsTrue(backdropBounds.X + 8 < dialogBounds.X, "the tested point lies on the scrim outside the surface");
        ui.Window.Click(new Point(backdropBounds.X + 8, backdropBounds.Y + backdropBounds.Height / 2));
        Assert.IsFalse(session!.IsOpen);
        Assert.AreEqual(1, dismissals);
        Assert.AreEqual(0, underlyingClicks, "modal scrim consumes the outside click");
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedDate);
        Assert.IsTrue(open.IsFocused, "passivating the exiting overlay returns focus immediately");
        ui.RunAnimations();
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-picker-dialog"));
    }

    [TestMethod]
    public void CancelDoesNotCallDismissRequestAndOutsideDismissCanBeDisabled()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10));
        int dismissals = 0;
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialDatePickerDialog.Show(WindowHost.Current!, state, _ => { }, () => dismissals++, dismissOnClickOutside: false));
        using var ui = UITest.Mount(() => Column(open), new Size(480, 640));
        ui.Click(open);
        Rect backdropBounds = UITest.BoundsOf(ui.FindByTestId("date-dialog-backdrop"));
        ui.Window.Click(new Point(backdropBounds.X + 8, backdropBounds.Y + backdropBounds.Height / 2));
        Assert.IsTrue(session!.IsOpen);
        Assert.AreEqual(0, dismissals);
        session.Cancel();
        Assert.AreEqual(0, dismissals, "the caller-owned cancel button/session action is not an onDismissRequest");
        ui.RunAnimations();
    }

    [TestMethod]
    public void ModalExitHasVisibleMiddleFrameAndReducedMotionRemovesItImmediately()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10));
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialDatePickerDialog.Show(WindowHost.Current!, state, _ => { }));
        using (var ui = UITest.Mount(() => Column(open), new Size(480, 640)))
        {
            ui.Click(open);
            Image visible = ui.Capture();
            session!.Cancel();
            Image start = ui.Capture();
            ui.Window.Frame(TimeSpan.FromMilliseconds(48));
            Image middle = ui.Capture();
            ui.RunAnimations();
            Image end = ui.Capture();
            Assert.IsTrue(DifferentPixels(visible, middle) > 0, "passive exit changes the visible dialog before removal");
            Assert.IsTrue(DifferentPixels(start, middle) > 0, "exit has a visible intermediate frame");
            Assert.IsTrue(DifferentPixels(middle, end) > 0, "exit reaches a distinct settled frame");
        }

        Fuju.Theming.AppTheme.ReducesMotion = true;
        session = null;
        Node reducedOpen = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialDatePickerDialog.Show(WindowHost.Current!, state, _ => { }));
        using var reducedUi = UITest.Mount(() => Column(reducedOpen), new Size(480, 640));
        reducedUi.Click(reducedOpen);
        session!.Cancel();
        Assert.ThrowsExactly<UITestException>(() => reducedUi.FindByTestId("date-picker-dialog"));
    }

    private static int DifferentPixels(Image first, Image second)
    {
        int count = 0;
        for (int y = 0; y < first.Height; y++)
            for (int x = 0; x < first.Width; x++)
                if (first[x, y] != second[x, y]) count++;
        return count;
    }
}
