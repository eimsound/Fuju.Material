using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerDialogTests
{
    [TestCleanup]
    public void Cleanup() => Fuju.Theming.AppTheme.ReducesMotion = null;

    private static MaterialDatePickerState State() =>
        new(new DateOnly(2024, 3, 10), dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000, lastYear: 2060);

    [TestMethod]
    public void DialogIsTheReferenceSurfaceWithItsActionsAtTheEnd()
    {
        MaterialDatePickerState state = State();
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialUI.DatePickerDialog(WindowHost.Current!, state, _ => { }));
        using var ui = UITest.Mount(() => Column(open), new Size(480, 700));
        ui.Click(open);
        Assert.IsTrue(session!.IsOpen);
        Rect surface = UITest.BoundsOf(ui.FindByTestId("date-dialog-surface"));
        // Source: DatePickerDialog.android.kt: requiredWidth(ContainerWidth), heightIn(max = ContainerHeight).
        Assert.AreEqual(360f, surface.Width, 0.1f);
        Assert.AreEqual(568f, surface.Height, 0.1f, "the calendar and the actions make ContainerHeight exactly");
        Rect cancel = UITest.BoundsOf(ui.FindByTestId("date-dialog-cancel"));
        Rect confirm = UITest.BoundsOf(ui.FindByTestId("date-dialog-confirm"));
        // Source: DialogButtonsPadding (bottom 8, end 6), DialogButtonsMainAxisSpacing 8, the dismiss action first.
        Assert.AreEqual(surface.Right - 6f, confirm.Right, 0.1f, "the actions end 6 from the edge");
        Assert.AreEqual(confirm.X - 8f, cancel.Right, 0.1f, "8 apart, the dismiss action before the confirm action");
        Assert.AreEqual(surface.Bottom - 8f, confirm.Bottom, 0.1f, "and 8 from the bottom");
        Assert.AreEqual(cancel.Y, confirm.Y, 0.1f);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Cancel"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "OK"));
        Rect picker = UITest.BoundsOf(ui.FindByTestId("date-picker-inline"));
        Assert.AreEqual(surface.Y, picker.Y, 0.1f);
        Assert.AreEqual(picker.Bottom, cancel.Y, 0.1f, "the actions follow the picker");
        Image image = ui.Capture();
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        Assert.IsTrue(Pixel.Distance(container, image[(int)surface.X + 30, (int)surface.Y + 4]) <= 1, "DatePickerModalTokens.ContainerColor");
        Assert.IsTrue(Pixel.Distance(container, image[(int)surface.X + 2, (int)surface.Y + 2]) > 4, "the corner is ShapeKeyTokens.CornerExtraLarge, 28");
        Assert.IsTrue(Pixel.Distance(container, image[(int)surface.X + 9, (int)surface.Y + 9]) <= 1, "and no rounder");
        Assert.IsTrue(Pixel.Distance(container, image[(int)surface.X + 30, (int)surface.Bottom - 4]) <= 1, "the actions are on the same surface");

        // The input form is shorter, and the surface with it.
        ui.Click(ui.FindByTestId("date-mode-toggle"));
        ui.RunAnimations();
        Rect input = UITest.BoundsOf(ui.FindByTestId("date-dialog-surface"));
        Assert.IsTrue(input.Height < 320f, $"the surface wraps the input form: {input.Height}");
        Assert.AreEqual(input.Bottom - 8f, UITest.BoundsOf(ui.FindByTestId("date-dialog-confirm")).Bottom, 0.1f);
        session.Cancel();
        ui.RunAnimations();
        Assert.AreEqual(MaterialDatePickerDisplayMode.Picker, state.DisplayMode, "cancelling restores the form the dialog opened in");
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void NarrowDateDialogsKeepAllSevenColumnsAndBothActionsInsideTheSurface(bool rtl, bool range)
    {
        using var ui = UITest.Mount(() => Column(Text("Calendar"))
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(480, 650));
        var start = new DateOnly(2024, 3, 3);
        DateOnly? confirmed = null;
        var dates = new MaterialDateRangePickerState(start, dateFormat: MaterialDatePickerTests.UnitedStates());
        var session = range
            ? MaterialUI.DateRangePickerDialog(ui.Host, dates, (_, end) => confirmed = end)
            : MaterialUI.DatePickerDialog(ui.Host, State(), day => confirmed = day);
        ui.RunAnimations();
        ui.Window.Resize(new Size(320, 650), 1);
        ui.RunAnimations();
        Rect surface = UITest.BoundsOf(ui.FindByTestId("date-dialog-surface"));
        Node ok = ui.FindByTestId("date-dialog-confirm");
        Rect confirm = UITest.BoundsOf(ok);
        Rect cancel = UITest.BoundsOf(ui.FindByTestId("date-dialog-cancel"));
        Assert.AreEqual(320, surface.Width, .1f);
        Assert.AreEqual(6, rtl ? confirm.Left - surface.Left : surface.Right - confirm.Right, .1f);
        Assert.AreEqual(8, rtl ? cancel.Left - confirm.Right : confirm.Left - cancel.Right, .1f);
        string prefix = range ? "range" : "date";
        for (int day = 3; day <= 9; day++)
        {
            Rect cell = UITest.BoundsOf(ui.FindByTestId($"{prefix}-day-2024-03-0{day}"));
            Assert.IsTrue(cell.Left >= surface.Left && cell.Right <= surface.Right);
        }
        Assert.IsTrue(ui.Focus(ui.FindByTestId("date-dialog-cancel")));
        ui.Press(Key.Tab);
        Assert.AreSame(ok, ui.FocusedNode);
        ui.Click(ui.FindByTestId($"{prefix}-day-2024-03-09"));
        ui.Click(ok);
        Assert.IsFalse(session.IsOpen);
        Assert.AreEqual(new DateOnly(2024, 3, 9), confirmed);
    }

    [TestMethod]
    public void AShortDateDialogScrollsToTheSixthWeekWithoutMovingTheActions()
    {
        using var ui = UITest.Mount(() => Column(Text("Calendar")), new Size(480, 340));
        DateOnly? confirmed = null;
        MaterialUI.DatePickerDialog(ui.Host, State(), day => confirmed = day);
        ui.RunAnimations();
        Node ok = ui.FindByTestId("date-dialog-confirm");
        Rect initial = UITest.BoundsOf(ok);
        ui.Scroll(ui.FindByTestId("date-weekdays"), 0, 300);
        ui.RunAnimations();
        Node last = ui.FindByTestId("date-day-2024-03-31");
        Assert.IsTrue(UITest.BoundsOf(last).Bottom <= initial.Top, "the last Sunday scrolls above the actions");
        Assert.AreEqual(initial, UITest.BoundsOf(ok));
        ui.Click(last);
        ui.Click(ok);
        Assert.AreEqual(new DateOnly(2024, 3, 31), confirmed);
    }

    [TestMethod]
    public void ModalCancelRestoresSelectionAndFocusAndConfirmCommits()
    {
        var original = new DateOnly(2024, 3, 10);
        MaterialDatePickerState state = State();
        DateOnly? confirmed = null;
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialUI.DatePickerDialog(WindowHost.Current!, state, date => confirmed = date)).Role(SemanticRole.Button).AccessibleName("Open date picker");
        using var ui = UITest.Mount(() => Column(open), new Size(480, 700));

        Assert.IsTrue(ui.Focus(open));
        ui.Click(open);
        Assert.IsTrue(session!.IsOpen);
        ui.Click(ui.FindByTestId("date-day-2024-03-11"));
        Assert.AreEqual(new DateOnly(2024, 3, 11), state.SelectedDate);
        ui.Click(ui.FindByTestId("date-dialog-cancel"));
        Assert.AreEqual(original, state.SelectedDate);
        Assert.IsFalse(session.IsOpen);
        Assert.IsTrue(open.IsFocused, "removing the modal overlay restores the previously focused caller control");
        ui.RunAnimations();

        session = null;
        ui.Click(open);
        ui.Click(ui.FindByTestId("date-day-2024-03-12"));
        ui.Click(ui.FindByTestId("date-dialog-confirm"));
        Assert.AreEqual(new DateOnly(2024, 3, 12), confirmed);
        Assert.IsFalse(session!.IsOpen);
    }

    [TestMethod]
    public void RangeDialogCannotConfirmIncompleteSelectionAndCancelRestoresRange()
    {
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10), dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000, lastYear: 2060);
        MaterialDatePickerDialogSession? session = null;
        DateOnly? confirmedStart = null, confirmedEnd = null;
        var open = Stack(Text("Choose range")).MinHeight(40).Clickable(() =>
            session = MaterialUI.DateRangePickerDialog(WindowHost.Current!, state, (start, end) => { confirmedStart = start; confirmedEnd = end; })).Role(SemanticRole.Button).AccessibleName("Open range picker");
        using var ui = UITest.Mount(() => Column(open), new Size(480, 700));

        ui.Click(open);
        Rect surface = UITest.BoundsOf(ui.FindByTestId("date-dialog-surface"));
        Assert.AreEqual(360f, surface.Width, 0.1f);
        Assert.AreEqual(568f, surface.Height, 0.1f, "the months list fills the dialog up to ContainerHeight");
        Assert.AreEqual(surface.Bottom - 8f, UITest.BoundsOf(ui.FindByTestId("date-dialog-confirm")).Bottom, 0.1f);
        Assert.IsFalse(session!.Confirm(), "an incomplete range stays open");
        Assert.IsTrue(session.IsOpen);
        ui.Click(ui.FindByTestId("range-day-2024-03-05"));
        Assert.AreEqual(new DateOnly(2024, 3, 5), state.SelectedStartDate);
        session.Cancel();
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        Assert.IsNull(state.SelectedEndDate);
        ui.RunAnimations();

        ui.Click(open);
        ui.Click(ui.FindByTestId("range-day-2024-03-11"));
        Assert.IsTrue(session!.Confirm());
        Assert.AreEqual(new DateOnly(2024, 3, 10), confirmedStart);
        Assert.AreEqual(new DateOnly(2024, 3, 11), confirmedEnd);
    }

    [TestMethod]
    public void OutsideDismissRestoresStateCallsDismissOnceDoesNotClickThroughAndRestoresFocusAfterExit()
    {
        MaterialDatePickerState state = State();
        int underlyingClicks = 0, dismissals = 0;
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialUI.DatePickerDialog(WindowHost.Current!, state, _ => { }, () => dismissals++)).Role(SemanticRole.Button).AccessibleName("Open date picker");
        var background = Stack(Text("Background")).MinHeight(40).Clickable(() => underlyingClicks++);
        using var ui = UITest.Mount(() => Column(open, background), new Size(480, 700));
        Assert.IsTrue(ui.Focus(open));
        ui.Click(open);
        Rect backdropBounds = UITest.BoundsOf(ui.FindByTestId("date-dialog-backdrop"));
        Rect dialogBounds = UITest.BoundsOf(ui.FindByTestId("date-dialog-surface"));
        Assert.IsTrue(backdropBounds.Width >= 480 && backdropBounds.Height >= 700, $"scrim should fill overlay bounds; actual {backdropBounds}");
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
        MaterialDatePickerState state = State();
        int dismissals = 0;
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialUI.DatePickerDialog(WindowHost.Current!, state, _ => { }, () => dismissals++, dismissOnClickOutside: false));
        using var ui = UITest.Mount(() => Column(open), new Size(480, 700));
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
        MaterialDatePickerState state = State();
        MaterialDatePickerDialogSession? session = null;
        var open = Stack(Text("Choose date")).MinHeight(40).Clickable(() =>
            session = MaterialUI.DatePickerDialog(WindowHost.Current!, state, _ => { }));
        using (var ui = UITest.Mount(() => Column(open), new Size(480, 700)))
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
            session = MaterialUI.DatePickerDialog(WindowHost.Current!, state, _ => { }));
        using var reducedUi = UITest.Mount(() => Column(reducedOpen), new Size(480, 700));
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
