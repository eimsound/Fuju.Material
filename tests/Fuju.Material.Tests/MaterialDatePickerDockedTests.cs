using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerDockedTests
{
    [TestMethod]
    public void DockedSinglePickerKeepsInternalDateClicksOpenAndSupportsConfirmCancelAndDismiss()
    {
        var original = new DateOnly(2024, 3, 10);
        var state = new MaterialDatePickerState(original, dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000, lastYear: 2060);
        var isOpen = new Signal<bool>(false);
        DateOnly? confirmed = null;
        int dismissals = 0;
        Node? anchor = null;
        using var ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Open date")).MinHeight(40).Clickable(() => isOpen.Value = true)
                .Role(SemanticRole.Button).AccessibleName("Open date picker").TestId("docked-trigger");
            _ = MaterialUI.DockedDatePicker(anchor, () => isOpen.Value, () => isOpen.Value = false, state,
                value => confirmed = value, () => dismissals++);
            return Column(anchor);
        }, new Size(480, 720));

        ui.Click(anchor!);
        Assert.AreEqual(1, ui.Window.Popups.Count);
        Rect anchorBounds = UITest.BoundsOf(anchor!);
        Rect popupSurfaceBounds = ui.Window.Popups[0].Placement.Bounds;
        Assert.IsTrue(popupSurfaceBounds.Y >= anchorBounds.Bottom - 1,
            $"docked popup opens below its anchor: anchor=({anchorBounds.X},{anchorBounds.Y},{anchorBounds.Width},{anchorBounds.Height}), popup=({popupSurfaceBounds.X},{popupSurfaceBounds.Y},{popupSurfaceBounds.Width},{popupSurfaceBounds.Height})");
        Assert.IsTrue(popupSurfaceBounds.Width <= 480 && popupSurfaceBounds.Height <= 720,
            $"docked popup fits the 480x720 host: {popupSurfaceBounds}");
        // Ours: the docked popup is the dialog's surface, 360 wide with its actions at the end.
        Rect panel = UITest.BoundsOf(ui.FindByTestId("date-picker-docked"));
        Assert.AreEqual(360f, panel.Width, 0.1f);
        Rect ok = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Rect cancelBounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Cancel").Node!);
        Assert.AreEqual(panel.Right - 6f, ok.Right, 0.1f);
        Assert.AreEqual(ok.X - 8f, cancelBounds.Right, 0.1f);
        Assert.AreEqual(panel.Bottom - 8f, ok.Bottom, 0.1f);
        ui.Click(ui.FindByTestId("date-day-2024-03-11"));
        Assert.AreEqual(new DateOnly(2024, 3, 11), state.SelectedDate);
        Assert.AreEqual(1, ui.Window.Popups.Count, "a date pointer action inside the popup is not light dismissal");
        ui.Click(ui.FindAccessible(SemanticRole.Button, "Cancel").Node!);
        Assert.AreEqual(original, state.SelectedDate);
        Assert.IsTrue(anchor!.IsFocused, "the owner trigger keeps keyboard focus after popup cancellation");
        Assert.AreEqual(0, dismissals, "the explicit cancel action is not popup light-dismiss");

        ui.Click(anchor!);
        ui.Click(ui.FindByTestId("date-day-2024-03-12"));
        ui.Click(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.AreEqual(new DateOnly(2024, 3, 12), confirmed);
        Assert.IsTrue(anchor!.IsFocused, "focus returns to the owner trigger after popup confirmation");
        Assert.AreEqual(0, ui.Window.Popups.Count);

        DateOnly committedBeforeDismiss = state.SelectedDate!.Value;
        ui.Click(anchor!);
        Rect popupBounds = ui.Window.Popups[0].Placement.Bounds;
        Point outside = popupBounds.Y > 1
            ? new Point(popupBounds.X + popupBounds.Width / 2, 1)
            : popupBounds.Bottom < ui.Window.Size.Height - 1
                ? new Point(popupBounds.X + popupBounds.Width / 2, popupBounds.Bottom + 1)
                : popupBounds.X > 1
                    ? new Point(1, popupBounds.Y + popupBounds.Height / 2)
                    : new Point(ui.Window.Size.Width - 1, popupBounds.Y + popupBounds.Height / 2);
        Assert.IsTrue(outside.X < popupBounds.X || outside.X > popupBounds.Right || outside.Y < popupBounds.Y || outside.Y > popupBounds.Bottom,
            "the simulated light-dismiss press is outside the measured popup placement");
        ui.Window.Click(outside);
        Assert.AreEqual(committedBeforeDismiss, state.SelectedDate, "outside light dismissal restores the selection present when that opening began");
        Assert.AreEqual(1, dismissals);
    }

    [TestMethod]
    public void DockedRangeRequiresBothEndpointsAndCancelRestoresThePreviousRange()
    {
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 12), dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000, lastYear: 2060);
        var isOpen = new Signal<bool>(false);
        DateOnly? confirmedStart = null, confirmedEnd = null;
        Node? anchor = null;
        using var ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Open range")).MinHeight(40).Clickable(() => isOpen.Value = true)
                .Role(SemanticRole.Button).AccessibleName("Open range picker");
            _ = MaterialUI.DockedDateRangePicker(anchor, () => isOpen.Value, () => isOpen.Value = false, state,
                (start, end) => { confirmedStart = start; confirmedEnd = end; });
            return Column(anchor);
        }, new Size(480, 720));
        ui.Click(anchor!);
        ui.Click(ui.FindByTestId("range-day-2024-03-05")); // Restarts the range.
        ui.Click(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.AreEqual(1, ui.Window.Popups.Count, "an incomplete range cannot be confirmed");
        ui.Click(ui.FindAccessible(SemanticRole.Button, "Cancel").Node!);
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 12), state.SelectedEndDate);
        ui.Click(anchor!);
        ui.Click(ui.FindByTestId("range-day-2024-03-11"));
        ui.Click(ui.FindByTestId("range-day-2024-03-12"));
        ui.Click(ui.FindAccessible(SemanticRole.Button, "OK").Node!);
        Assert.AreEqual(new DateOnly(2024, 3, 11), confirmedStart);
        Assert.AreEqual(new DateOnly(2024, 3, 12), confirmedEnd);
    }
}
