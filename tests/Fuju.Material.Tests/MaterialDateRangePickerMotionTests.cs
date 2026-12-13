using Fuju;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDateRangePickerMotionTests
{
    [TestMethod]
    public void SwitchingTheModeCrossfadesTheFormsInPlace()
    {
        var state = new MaterialDateRangePickerState(dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000, lastYear: 2060)
        {
            DisplayedMonth = new DateOnly(2024, 3, 1),
        };
        using var ui = UITest.Mount(() => Stack(MaterialUI.DateRangePicker(state)).Height(568), new Size(360, 568));
        float weekdays = UITest.BoundsOf(ui.FindByTestId("date-weekdays")).Y;
        ui.Click(ui.FindByTestId("range-mode-toggle"));
        Assert.AreEqual(MaterialDatePickerDisplayMode.Input, state.DisplayMode);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(32));
        // Source: DateRangePicker.kt's SwitchableDateEntryContent is a Crossfade: both forms stay where they are while
        // one fades out and the other in; nothing slides, as the single picker's forms do.
        Assert.AreEqual(weekdays, UITest.BoundsOf(ui.FindByTestId("date-weekdays")).Y, 0.1f, "the months do not move");
        float field = UITest.BoundsOf(ui.FindByTestId("range-start-input")).Y;
        Assert.AreEqual(weekdays + 10f, field, 0.1f, "the fields are already in their place");
        Assert.AreEqual(568f, UITest.BoundsOf(ui.FindByTestId("range-picker-inline")).Height, 0.1f, "the taller form keeps the height");
        ui.RunAnimations();
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("range-months"));
        Assert.AreEqual(field, UITest.BoundsOf(ui.FindByTestId("range-start-input")).Y, 0.1f);
        Assert.IsTrue(UITest.BoundsOf(ui.FindByTestId("range-picker-inline")).Height < 300f, "the input form is as tall as its fields");
        ui.Click(ui.FindByTestId("range-mode-toggle"));
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByTestId("range-months"));
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("range-start-input"));
    }
}
