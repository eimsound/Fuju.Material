using System.Globalization;
using Fuju;
using Fuju.Input;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The parts of the pickers a caller can replace, against DatePicker.kt's title, headline and
/// dateFormatter and TimePickerDialog.kt's buttons.</summary>
[TestClass]
public sealed class MaterialPickerSlotsTests
{
    private static readonly Size Window = new(360, 620);

    private sealed class IsoFormatter : IMaterialDatePickerFormatter
    {
        public string FormatMonthYear(DateOnly month, DateTimeFormatInfo format) =>
            month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        public string FormatDate(DateOnly date, DateTimeFormatInfo format, bool forAccessibility) =>
            (forAccessibility ? "day " : "") + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static MaterialDatePickerState March(IMaterialDatePickerFormatter? formatter = null) =>
        new(new DateOnly(2024, 3, 5), dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000,
            lastYear: 2060, dateFormatter: formatter) { DisplayedMonth = new DateOnly(2024, 3, 1) };

    [TestMethod]
    public void AFormatterWritesTheMonthTheHeadlineAndTheDaysAnnounced()
    {
        MaterialDatePickerState state = March(new IsoFormatter());
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Assert.AreEqual("2024-03", ((TextNode)ui.FindByTestId("date-month-label")).Content);
        Assert.IsNotNull(ui.FindByText("2024-03-05"), "the headline");
        Assert.IsTrue(ui.AccessibleElementOf(ui.FindByTestId("date-headline"))!.Name!.Contains("day 2024-03-05"),
            "the headline is announced with the date for assistive technology");
        Assert.IsTrue(ui.AccessibleElementOf(ui.FindByTestId("date-day-2024-03-09"))!.Name!.Contains("day 2024-03-09"),
            "a day is announced with it too");
    }

    [TestMethod]
    public void ARangeFormatterWritesTheHeadlineAndTheMonths()
    {
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 5), new DateOnly(2024, 3, 9),
            dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2024, lastYear: 2024,
            dateFormatter: new IsoFormatter());
        using var ui = UITest.Mount(() => Column(MaterialUI.DateRangePicker(state).Height(560)), Window);
        Assert.AreEqual("2024-03-05", ((TextNode)ui.FindByTestId("range-headline-start")).Content);
        Assert.AreEqual("2024-03-09", ((TextNode)ui.FindByTestId("range-headline-end")).Content);
        Assert.IsTrue(ui.FindAllContainingText("2024-03").Count > 2, "the months are written by the formatter too");
    }

    [TestMethod]
    public void ACallerReplacesOrLeavesOutTheTitleAndTheHeadline()
    {
        MaterialDatePickerState state = March();
        using (var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state,
                   title: () => Text("Departure").TestId("own-title"),
                   headline: () => Text(() => state.SelectedDate?.Day.ToString(CultureInfo.InvariantCulture) ?? "-")
                       .TestId("own-headline"))), Window))
        {
            Assert.IsNotNull(ui.FindByTestId("own-title"));
            Assert.AreEqual("5", ((TextNode)ui.FindByTestId("own-headline")).Content);
            Assert.AreEqual(0, ui.FindAll(n => n.TestIdentifier == "date-title").Count);
            Assert.AreEqual(0, ui.FindAll(n => n.TestIdentifier == "date-headline").Count);
            Assert.IsNotNull(ui.FindByTestId("date-mode-toggle"), "the mode toggle stays");
        }

        using (var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state, showModeToggle: false,
                   title: () => null, headline: () => null)), Window))
        {
            Assert.AreEqual(0, ui.FindAll(n => n.TestIdentifier is "date-title" or "date-headline").Count);
            Rect picker = UITest.BoundsOf(ui.FindByTestId("date-picker-inline"));
            Rect month = UITest.BoundsOf(ui.FindByTestId("date-month"));
            // Source: DateEntryContainer shows the divider only with a title, a headline or a toggle.
            Assert.AreEqual((56f - month.Height) / 2f, month.Y - picker.Y, .5f,
                "without a header or its divider the month row is at the top");
        }

        using (var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state, title: () => null)), Window))
        {
            Rect picker = UITest.BoundsOf(ui.FindByTestId("date-picker-inline"));
            Rect month = UITest.BoundsOf(ui.FindByTestId("date-month"));
            Assert.AreEqual(0, ui.FindAll(n => n.TestIdentifier == "date-title").Count);
            // Source: DatePickerHeader applies HeaderContainerHeight, 120, only with a title.
            Assert.IsTrue(month.Y - picker.Y < 100, $"without a title the header is only the headline's row, {month.Y - picker.Y}");
        }
    }

    // Source: DatePicker.kt, DateEntryContainer: the headline takes Modifier.weight(1f) beside the mode toggle.
    [TestMethod]
    public void AHeadlineWithoutATitleWrapsBesideTheToggle()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state, title: () => null,
            headline: () => Text("Wednesday the fifth of March, two thousand and twenty-four").Wrap()
                .TestId("long-headline"))), Window);
        Rect headline = UITest.BoundsOf(ui.FindByTestId("long-headline"));
        Rect toggle = UITest.BoundsOf(ui.FindByTestId("date-mode-toggle"));
        Assert.IsTrue(headline.Right <= toggle.X + 0.5f,
            $"the headline ends at {headline.Right}, before the toggle at {toggle.X}");
        Assert.IsTrue(headline.Height > 40, "it wraps instead");
    }

    [TestMethod]
    public void ADialogTakesTheCallersTitle()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(), Window);
        using var session = MaterialUI.DatePickerDialog(ui.Host, state, _ => { },
            title: () => Text("Check-in").TestId("own-title"));
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByTestId("own-title"));
    }

    [TestMethod]
    public void ATimeDialogBodysConfirmButtonConfirmsOnlyAValidTime()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false) { Mode = MaterialTimePickerDisplayMode.Input };
        List<TimeOnly> confirmed = [];
        using var ui = UITest.Mount(() => Column(MaterialUI.TimePickerDialogBody(state, confirmed.Add, () => { },
            confirmButton: confirm => MaterialUI.FilledButton("Set alarm", confirm).TestId("own-confirm"))), Window);
        ui.Focus(ui.FindAll<TextEditorNode>()[0]);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("13");
        ui.RunUntilIdle();
        ui.Click(ui.FindByTestId("own-confirm"));
        Assert.AreEqual(0, confirmed.Count, "an hour out of range is not confirmed");
        ui.Focus(ui.FindAll<TextEditorNode>()[0]);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("10");
        ui.RunUntilIdle();
        ui.Click(ui.FindByTestId("own-confirm"));
        Assert.AreEqual(1, confirmed.Count);
        Assert.AreEqual(10, state.Time.Hour);
    }

    [TestMethod]
    public void ATimeDialogsButtonsAreTheCallersAndConfirmOnlyAValidTime()
    {
        var state = new MaterialTimePickerState(new TimeOnly(9, 30), false);
        List<TimeOnly> confirmed = [];
        int cancelled = 0;
        using var ui = UITest.Mount(() => Column(), Window);
        using var session = MaterialUI.TimePickerDialog(ui.Host, state, confirmed.Add, () => cancelled++,
            confirmButton: confirm => MaterialUI.FilledButton("Set alarm", confirm).TestId("own-confirm"),
            dismissButton: dismiss => MaterialUI.TextButton("Not now", dismiss).TestId("own-dismiss"));
        ui.RunAnimations();
        Assert.AreEqual(0, ui.FindAll(n => n is TextNode t && t.Content == "OK").Count, "the dialog's OK is replaced");
        session.Picker.Mode = MaterialTimePickerDisplayMode.Input;
        ui.RunUntilIdle();
        ui.Focus(session.Picker.HourInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("13");
        ui.RunUntilIdle();
        Assert.IsFalse(session.Picker.IsInputValid);
        ui.Click(ui.FindByTestId("own-confirm"));
        ui.RunAnimations();
        Assert.IsFalse(session.IsClosed, "an hour out of range is not confirmed");
        Assert.AreEqual(0, confirmed.Count);
        session.Draft.SetTime(new TimeOnly(10, 15));
        ui.Click(ui.FindByTestId("own-confirm"));
        ui.RunAnimations();
        CollectionAssert.AreEqual(new[] { new TimeOnly(10, 15) }, confirmed);
        Assert.AreEqual(new TimeOnly(10, 15), state.Time);

        using var second = MaterialUI.TimePickerDialog(ui.Host, state, confirmed.Add, () => cancelled++,
            dismissButton: dismiss => MaterialUI.TextButton("Not now", dismiss).TestId("own-dismiss"));
        ui.RunAnimations();
        ui.Click(ui.FindByTestId("own-dismiss"));
        ui.RunAnimations();
        Assert.AreEqual(1, cancelled);
        Assert.IsTrue(second.IsClosed);
    }
}
