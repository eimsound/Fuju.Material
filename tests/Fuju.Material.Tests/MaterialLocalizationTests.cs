using System.Globalization;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialLocalizationTests
{
    private static readonly Size Window = new(500, 700);

    [TestMethod]
    public void ACalendarFollowsTheRegionalWeekAndTheLanguageOfTheSameFocusedDay()
    {
        var selected = new DateOnly(2026, 4, 3);
        var state = new MaterialDatePickerState(selected);
        int changes = 0;
        state.SelectionChanged += _ => changes++;
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        ui.Platform.Locale = UiLocale.FromPreferences(["en-GB"], "en-GB", true);
        ui.RunUntilIdle();
        Node day = ui.FindByTestId("date-day-2026-04-03");
        Node sunday = ui.FindByTestId("date-day-2026-04-05");
        Node monday = ui.FindByTestId("date-day-2026-04-06");
        // Source: CalendarModelImpl.android.kt, firstDayOfWeek. In the UK the new row begins on Monday.
        Assert.IsTrue(UITest.BoundsOf(monday).Y > UITest.BoundsOf(sunday).Y);
        Assert.AreSame(day, ui.FindAccessible(SemanticRole.Button, "Friday, 3 April 2026").Node);
        Assert.IsTrue(ui.Focus(day));

        ui.Platform.Locale = UiLocale.FromPreferences(["zh-CN"], "en-GB", true);
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindByText("选择日期"));
        Assert.IsNotNull(ui.FindByText("2026年4月"));
        Assert.AreSame(day, ui.FindAccessible(SemanticRole.Button, "2026年4月3日星期五").Node);
        Assert.AreSame(day, ui.FocusedNode);
        Assert.IsTrue(UITest.BoundsOf(monday).Y > UITest.BoundsOf(sunday).Y);

        ui.Platform.Locale = UiLocale.FromPreferences(["zh-CN"], "en-US", true);
        ui.RunUntilIdle();
        Assert.AreEqual(UITest.BoundsOf(sunday).Y, UITest.BoundsOf(monday).Y);
        Assert.AreSame(day, ui.FocusedNode);
        Assert.AreEqual(0, changes);
        Assert.AreEqual(selected, state.SelectedDate);
        Assert.AreEqual(new DateOnly(2026, 4, 1), state.DisplayedMonth);
    }

    [TestMethod]
    public void ARangeDraftFinishesInTheOriginalOrderWhileItsOtherFieldAndErrorFollowTheChange()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-GB"));
        var state = new MaterialDateRangePickerState(displayMode: MaterialDatePickerDisplayMode.Input);
        using var ui = UITest.Mount(() => Column(MaterialUI.DateRangePicker(state)).Provide(UiLocale.Key, locale), Window);
        var start = ui.FindByTestId<MaterialTextFieldNode>("range-start-input");
        var end = ui.FindByTestId<MaterialTextFieldNode>("range-end-input");
        ui.Type(start.Editor, "0304");
        Assert.AreEqual("03/04/", ShownText.Of(ui, start));
        locale.Value = new UiLocale("zh-Hans", "en-US");
        ui.RunUntilIdle();
        Assert.AreEqual("开始日期", start.LabelText);
        Assert.AreEqual("DD/MM/YYYY", start.PlaceholderText);
        Assert.AreEqual("MM/DD/YYYY", end.PlaceholderText);
        Assert.AreEqual("03/04/", ShownText.Of(ui, start));
        Assert.AreSame(start.Editor, ui.FocusedNode);
        ui.Type(start.Editor, "2026");
        Assert.AreEqual(new DateOnly(2026, 4, 3), state.SelectedStartDate);
        Assert.AreEqual("04/03/2026", ShownText.Of(ui, start));
        Assert.AreEqual("MM/DD/YYYY", start.PlaceholderText);

        ui.Type(end.Editor, "04022026");
        Assert.AreEqual("输入的日期范围无效", end.ErrorText);
        locale.Value = new UiLocale("en", "en-GB");
        ui.RunUntilIdle();
        Assert.AreEqual("Invalid date range input", end.ErrorText);
        Assert.AreEqual("04/02/2026", ShownText.Of(ui, end));
        Assert.AreEqual("MM/DD/YYYY", end.PlaceholderText);
        Assert.AreEqual("03/04/2026", ShownText.Of(ui, start));
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("04052026");
        Assert.AreEqual(new DateOnly(2026, 4, 5), state.SelectedEndDate);
        Assert.AreEqual("05/04/2026", ShownText.Of(ui, end));
    }

    [TestMethod]
    public void LocalDigitsRoundTripALeapDayEvenWhenADigitTakesTwoCodeUnits()
    {
        var locale = new Signal<UiLocale>(new UiLocale("ar", "ar-EG"));
        var state = new MaterialDatePickerState(displayMode: MaterialDatePickerDisplayMode.Input);
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)).Provide(UiLocale.Key, locale), Window);
        var field = ui.FindByTestId<MaterialTextFieldNode>("date-input");
        var editor = field.Editor;
        ui.Type(editor, "٢٩٠٢٢٠٢٤");
        Assert.AreEqual(new DateOnly(2024, 2, 29), state.SelectedDate);
        Assert.AreEqual("٢٩٠٢٢٠٢٤", editor.Text, "the value is the digits");
        Assert.AreEqual("٢٩/٠٢/٢٠٢٤", ShownText.Of(ui, field), "the delimiters are only shown");
        locale.Value = new UiLocale("en", "ff-Adlm");
        ui.RunUntilIdle();
        Assert.AreEqual("𞥒𞥙-𞥐𞥒-𞥒𞥐𞥒𞥔", ShownText.Of(ui, field), "a delimiter goes after whole digits of two code units");
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("𞥒𞥙𞥐𞥒𞥒𞥐𞥒𞥘");
        Assert.AreEqual(new DateOnly(2028, 2, 29), state.SelectedDate);
    }

    [TestMethod]
    public void ARejectedDateKeepsItsPatternButItsErrorUsesTheCurrentMonthName()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-GB"));
        var state = new MaterialDatePickerState(isDateEnabled: static date => date.Day != 3,
            displayMode: MaterialDatePickerDisplayMode.Input);
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)).Provide(UiLocale.Key, locale), Window);
        var input = ui.FindByTestId<MaterialTextFieldNode>("date-input");
        ui.Type(input.Editor, "03042026");
        Assert.IsNull(state.SelectedDate);
        Assert.Contains("Apr", input.ErrorText ?? string.Empty);
        locale.Value = new UiLocale("zh-Hans", "en-US");
        ui.RunUntilIdle();
        Assert.AreEqual("日期无效：2026年4月3日", input.ErrorText);
        Assert.AreEqual("03/04/2026", ShownText.Of(ui, input));
        Assert.AreEqual("DD/MM/YYYY", input.PlaceholderText);
        Assert.IsNull(state.SelectedDate);
    }

    [TestMethod]
    public void AnExplicitCalendarFormatAndWeekSurviveLanguageAndRegionChanges()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-GB"));
        DateTimeFormatInfo format = MaterialDatePickerTests.UnitedStates();
        format.DateSeparator = ".";
        var state = new MaterialDatePickerState(new DateOnly(2026, 4, 3),
            firstDayOfWeek: DayOfWeek.Saturday, dateFormat: format);
        using var ui = UITest.Mount(() => MaterialUI.DatePicker(state).Provide(UiLocale.Key, locale), Window);
        locale.Value = new UiLocale("zh-Hans", "zh-CN");
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindByText("选择日期"));
        Assert.IsNotNull(ui.FindByText("April 2026"));
        Assert.IsTrue(UITest.BoundsOf(ui.FindByTestId("date-day-2026-04-04")).Y >
            UITest.BoundsOf(ui.FindByTestId("date-day-2026-04-03")).Y);
        state.DisplayMode = MaterialDatePickerDisplayMode.Input;
        ui.RunAnimations();
        var input = ui.FindByTestId<MaterialTextFieldNode>("date-input");
        Assert.AreEqual("日期", input.LabelText);
        Assert.AreEqual("04.03.2026", ShownText.Of(ui, input));
    }

    [TestMethod]
    public void ACalendarSnapshotsTheSuppliedPatternWithoutChangingTheCallersFormat()
    {
        var format = MaterialDatePickerTests.UnitedStates();
        format.YearMonthPattern = "'Month' MM/yyyy";
        var state = new MaterialDatePickerState(new DateOnly(2026, 4, 3), dateFormat: format);
        format.YearMonthPattern = "'Other' MM/yyyy";
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Assert.IsNotNull(ui.FindByText("Month 04/2026"));
        Assert.AreEqual("'Other' MM/yyyy", state.DateFormat.YearMonthPattern);
    }

    [TestMethod]
    public void ADialogKeepsTheOpeningSubtreesLocaleAndTheHourUnderKeyboardFocus()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-US", false));
        var state = new MaterialTimePickerState(new TimeOnly(21, 5));
        var confirmed = new List<TimeOnly>();
        Node open = MaterialUI.TextButton("Open", static () => { });
        using var ui = UITest.Mount(() => Column(open.Provide(UiLocale.Key, locale)).Provide(UiLocale.Key,
            new UiLocale("fr", "fr-FR", true)), Window);
        Assert.IsTrue(ui.Focus(open));
        using var session = MaterialUI.TimePickerDialog(ui.Host, state, confirmed.Add);
        ui.RunAnimations();
        Node Number(string name) => ui.FindAccessible(SemanticRole.RadioButton, name).Node!;
        Assert.IsTrue(ui.Focus(Number("Select hour")));
        ui.Press(Key.Enter);
        Assert.AreSame(Number("9 o'clock"), ui.FocusedNode);
        ui.Press(NamedKey.ArrowRight);
        Assert.AreSame(Number("10 o'clock"), ui.FocusedNode);
        locale.Value = new UiLocale("zh-Hans", "en-GB", true);
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindByText("选择时间"));
        Assert.AreSame(Number("22 小时"), ui.FocusedNode);
        Assert.AreEqual(new TimeOnly(21, 5), session.Draft.Time);
        Assert.IsEmpty(confirmed);
        ui.Press(Key.Space);
        Assert.AreEqual(new TimeOnly(22, 5), session.Draft.Time);
        Assert.AreEqual(new TimeOnly(21, 5), state.Time);
        ui.Click(ui.FindAccessible(SemanticRole.Button, "确定").Node!);
        Assert.IsTrue(session.IsClosed);
        Assert.AreEqual(new TimeOnly(22, 5), state.Time);
        CollectionAssert.AreEqual(new[] { state.Time }, confirmed);
    }

    [TestMethod]
    public void AccessibleWheelValuesFollowTheClockLanguageAndPeriod()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-US", false));
        var state = new MaterialTimePickerState(new TimeOnly(23, 59)) { Mode = MaterialTimePickerDisplayMode.Scroll };
        using var ui = UITest.Mount(() => Column(MaterialUI.TimePicker(state)).Provide(UiLocale.Key, locale), Window);
        AccessibleElement Wheel(string name) => ui.FindAccessible(SemanticRole.SpinButton, name);
        var hour = Wheel("Select hour");
        Assert.AreEqual((1d, 11d, 12d), (hour.Minimum, hour.Number, hour.Maximum));
        Assert.IsTrue(ui.PerformAccessibilityAction(hour, SemanticAction.Increment));
        Assert.AreEqual("12 o'clock", Wheel("Select hour").Value);
        Assert.IsTrue(ui.PerformAccessibilityAction(Wheel("Select minutes"), SemanticAction.Increment));
        Assert.AreEqual(new TimeOnly(12, 0), state.Time);
        ui.RunAnimations();

        locale.Value = new UiLocale("zh-Hans", "zh-CN", true);
        ui.RunUntilIdle();
        hour = Wheel("选择小时");
        Assert.AreEqual((0d, 12d, 23d), (hour.Minimum, hour.Number, hour.Maximum));
        Assert.IsTrue(ui.PerformAccessibilityAction(hour, new SemanticActionRequest(SemanticAction.SetValue) { Number = 18 }));
        Assert.IsTrue(ui.PerformAccessibilityAction(Wheel("选择分钟"), SemanticAction.Decrement));
        Assert.AreEqual(new TimeOnly(18, 59), state.Time);
        Assert.AreEqual("18 小时", Wheel("选择小时").Value);
        Assert.AreEqual("59 分钟", Wheel("选择分钟").Value);

        locale.Value = new UiLocale("en", "en-US", false);
        ui.RunUntilIdle();
        hour = Wheel("Select hour");
        Assert.AreEqual((1d, 6d, 12d), (hour.Minimum, hour.Number, hour.Maximum));
        Assert.IsTrue(ui.PerformAccessibilityAction(hour, new SemanticActionRequest(SemanticAction.SetValue) { Number = 1 }));
        ui.RunAnimations();
        Assert.AreEqual(new TimeOnly(13, 59), state.Time);
        Assert.AreEqual("1 o'clock", Wheel("Select hour").Value);
    }

    [TestMethod]
    public void APartialHourKeepsItsPeriodAndTheCompletedEditUsesTheNewClock()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-US", false));
        var state = new MaterialTimePickerState(new TimeOnly(21, 5)) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialTimePickerNode picker = MaterialUI.TimePicker(state);
        using var ui = UITest.Mount(() => Column(picker).Provide(UiLocale.Key, locale), Window);
        ui.Focus(picker.HourInput);
        ui.Type("1");
        locale.Value = new UiLocale("zh-Hans", "en-GB", true);
        ui.RunUntilIdle();
        Assert.AreSame(picker.HourInput, ui.FindAccessible(SemanticRole.TextInput, "输入小时").Node);
        Assert.AreEqual("1", picker.HourInput.Text);
        ui.Type("0");
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(22, 5), state.Time);
        Assert.AreEqual("22", picker.HourInput.Text);
        Assert.AreSame(picker.MinuteInput, ui.FocusedNode);
        ui.Type("4");
        locale.Value = new UiLocale("en", "en-US", false);
        ui.RunUntilIdle();
        Assert.AreEqual("22", picker.HourInput.Text);
        ui.Focus(picker.HourInput);
        ui.RunUntilIdle();
        Assert.AreEqual("10", picker.HourInput.Text);
        Assert.AreEqual("04", picker.MinuteInput.Text);
        Assert.AreEqual(new TimeOnly(22, 4), state.Time);
    }

    [TestMethod]
    public void ARejectedStandaloneDraftIsStillEditableInItsOriginalClock()
    {
        var state = new MaterialTimePickerState(new TimeOnly(21, 5), false) { Mode = MaterialTimePickerDisplayMode.Input };
        state.SetInput("13", "05");
        var picker = MaterialUI.TimePicker(state);
        using var ui = UITest.Mount(() => Column(picker).Provide(UiLocale.Key, new UiLocale("zh-Hans", "en-GB", true)), Window);
        Assert.IsFalse(picker.IsInputValid);
        Assert.AreEqual("13", picker.HourInput.Text);
        Assert.AreEqual(new TimeOnly(21, 5), state.Time);
        ui.Focus(picker.HourInput);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("10");
        Assert.IsTrue(picker.IsInputValid);
        Assert.AreEqual(new TimeOnly(22, 5), state.Time);
    }

    [TestMethod]
    public void TwoClocksShareTheTimeButKeepTheirOwnDigitsAndInvalidDrafts()
    {
        var state = new MaterialTimePickerState(new TimeOnly(21, 5)) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialTimePickerNode arabic = MaterialUI.TimePicker(state);
        MaterialTimePickerNode english = MaterialUI.TimePicker(state);
        using var ui = UITest.Mount(() => Column(
            arabic.Provide(UiLocale.Key, new UiLocale("ar", "ar-EG", true)),
            english.Provide(UiLocale.Key, new UiLocale("en", "en-US", false))), Window);
        Assert.AreEqual("٢١", arabic.HourInput.Text);
        Assert.AreEqual("09", english.HourInput.Text);
        Assert.IsTrue(arabic.IsRightToLeft);
        Assert.IsTrue(UITest.BoundsOf(arabic.HourInput).X < UITest.BoundsOf(arabic.MinuteInput).X);
        ui.Focus(arabic.HourInput);
        // Valid input is live. Only the second keystroke makes the hour invalid.
        ui.Type("٢");
        Assert.AreEqual(new TimeOnly(2, 5), state.Time);
        ui.Type("٥");
        Assert.IsFalse(arabic.IsInputValid);
        Assert.AreEqual("٢٥", arabic.HourInput.Text);
        Assert.AreEqual(new TimeOnly(2, 5), state.Time);
        Assert.IsTrue(english.IsInputValid);
        Assert.AreEqual("02", english.HourInput.Text);
        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.Type("١٦");
        ui.RunUntilIdle();
        Assert.AreEqual(new TimeOnly(16, 5), state.Time);
        Assert.AreEqual("١٦", arabic.HourInput.Text);
        Assert.AreEqual("04", english.HourInput.Text);
    }

    [TestMethod]
    public void AWheelReindexesMidnightWithoutWritingTheTimeOrMovingFocus()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-US", false));
        var changes = new List<TimeOnly>();
        var picker = MaterialUI.TimePicker(static () => new TimeOnly(0, 5), changes.Add);
        picker.Mode = MaterialTimePickerDisplayMode.Scroll;
        using var ui = UITest.Mount(() => Column(picker).Provide(UiLocale.Key, locale), Window);
        var hours = ui.FindByTestId<MaterialScrollFieldNode>("time-picker-scroll-hour");
        Assert.IsTrue(ui.Focus(hours));
        Assert.AreEqual((12, 11), (hours.State.ItemCount, hours.State.SelectedIndex));
        locale.Value = new UiLocale("ar", "ar-EG", true);
        ui.RunUntilIdle();
        Assert.AreEqual((24, 0), (hours.State.ItemCount, hours.State.SelectedIndex));
        Assert.AreSame(hours, ui.FocusedNode);
        Assert.IsNotNull(ui.Within("time-picker-scroll-hour").FindByText("٠٠"));
        locale.Value = new UiLocale("en", "en-GB", true);
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.Within("time-picker-scroll-hour").FindByText("00"));
        Assert.IsEmpty(changes);
        ui.Press(NamedKey.ArrowDown);
        Assert.AreEqual(1, changes.Count);
        Assert.AreEqual(new TimeOnly(1, 5), changes[0]);
    }

    [TestMethod]
    public void AnOpenVibrantTimeDialogKeepsItsDraftAsTheLanguageAndActionWidthsChange()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-GB", true));
        var state = new MaterialTimePickerState(new TimeOnly(8, 30)) { Mode = MaterialTimePickerDisplayMode.Scroll };
        using var ui = UITest.Mount(() => Column(Text("Alarm")).Provide(UiLocale.Key, locale), new Size(260, 520));
        using var session = MaterialUI.VibrantTimePickerDialog(ui.Host, state);
        ui.RunAnimations();
        Node surface = ui.FindAccessible(SemanticRole.Dialog, "Select Time").Node!;
        Node ok = ui.FindAccessible(SemanticRole.Button, "OK").Node!;
        session.Picker.SetTime(new TimeOnly(11, 45));
        locale.Value = new UiLocale("ky", "ky-KG", true);
        ui.RunUntilIdle();
        Rect confirm = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Жарайт").Node!);
        Rect cancel = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Жокко чыгаруу").Node!);
        Assert.IsTrue(confirm.Bottom <= cancel.Top, "the longer labels put the confirm action on its own row");
        Assert.IsTrue(UITest.BoundsOf(surface).Bottom >= cancel.Bottom);
        locale.Value = new UiLocale("zh-Hans", "zh-CN", true);
        ui.RunUntilIdle();
        Assert.AreSame(surface, ui.FindAccessible(SemanticRole.Dialog, "选择时间").Node);
        Assert.AreSame(ok, ui.FindAccessible(SemanticRole.Button, "确定").Node);
        Assert.AreEqual(new TimeOnly(8, 30), state.Time);
        ui.Click(ok);
        Assert.AreEqual(new TimeOnly(11, 45), state.Time);
    }

    [TestMethod]
    public void AnOpenSideSheetFollowsTheDirectionOfItsTriggerAndPreservesAnExplicitEdge()
    {
        var locale = new Signal<UiLocale>(UiLocale.System);
        Node trigger = MaterialUI.TextButton("Open", static () => { });
        using var ui = UITest.Mount(() => Column(trigger.Provide(UiLocale.Key, locale)), Window);
        ui.Platform.Locale = UiLocale.FromPreferences(["en-US"]);
        ui.RunUntilIdle();
        Assert.IsTrue(ui.Focus(trigger));
        using (var sheet = MaterialUI.ModalSideSheet(ui.Host, Text("First")))
        {
            ui.RunAnimations();
            Node panel = ui.FindByTestId("material-side-sheet");
            Assert.IsFalse(panel.IsRightToLeft);
            locale.Value = new UiLocale("ar");
            ui.RunUntilIdle();
            Assert.IsTrue(panel.IsRightToLeft);
            Assert.AreEqual(0f, UITest.BoundsOf(panel).X, .1f);
            trigger.FlowDirection = LayoutDirection.LeftToRight;
            ui.RunUntilIdle();
            Assert.IsFalse(panel.IsRightToLeft);
            Assert.IsTrue(sheet.IsOpen);
        }
        ui.RunAnimations();
        Assert.IsTrue(ui.Focus(trigger));
        using var pinned = MaterialUI.ModalSideSheet(ui.Host, Text("Second"), rightToLeft: true);
        ui.RunAnimations();
        Assert.IsTrue(ui.FindByTestId("material-side-sheet").IsRightToLeft);
    }

    [TestMethod]
    public void TheSameSheetHandleKeepsItsActionsWhenTheOpeningPageChangesLanguage()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en"));
        using var ui = UITest.Mount(() => Column(Text("Home")).Provide(UiLocale.Key, locale), Window);
        using var sheet = MaterialUI.ModalBottomSheet(ui.Host, Text("Content"));
        ui.RunAnimations();
        AccessibleElement before = ui.FindAccessible(SemanticRole.Button, "Drag handle");
        var dismiss = before.CustomActions.Single(action => action.Name == "Dismiss bottom sheet").Id;
        locale.Value = new UiLocale("zh-Hans");
        ui.RunUntilIdle();
        AccessibleElement after = ui.FindAccessible(SemanticRole.Button, "拖动手柄");
        Assert.AreSame(before.Node, after.Node);
        Assert.AreEqual(dismiss, after.CustomActions.Single(action => action.Name == "关闭底部动作条").Id);
        Assert.IsTrue(ui.PerformAccessibilityAction(after, "关闭底部动作条"));
        ui.RunAnimations();
        Assert.IsFalse(sheet.IsOpen);
    }

    [TestMethod]
    public void ExplicitClockAndApplicationTextWinEvenWhenTheNamesMatchTheEnglishDefaults()
    {
        var locale = new Signal<UiLocale>(new UiLocale("en", "en-US", false));
        var format = (DateTimeFormatInfo)CultureInfo.InvariantCulture.DateTimeFormat.Clone();
        format.ShortTimePattern = "HH:mm";
        format.PMDesignator = "evening";
        var changes = new List<TimeOnly>();
        Node namedBar = MaterialUI.SmallAppBar(Text("C")).AccessibleName("My toolbar");
        Node tools = MaterialUI.HorizontalFloatingToolbar(static () => true, [Text("D")], accessibleName: "Edit tools");
        var picker = MaterialUI.TimePicker(static () => new TimeOnly(21, 5), changes.Add,
            use24HourClock: false, timeFormat: format, accessibleName: "Select time");
        using var ui = UITest.Mount(() => Column(
            MaterialUI.SmallAppBar(Text("A")),
            MaterialUI.SmallAppBar(Text("B"), accessibleName: "App bar"),
            namedBar, tools, picker).Provide(UiLocale.Key, locale), new Size(500, 900));
        locale.Value = new UiLocale("zh-Hans", "en-GB", true);
        ui.RunUntilIdle();
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Toolbar, "应用栏"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Toolbar, "App bar"));
        Assert.AreSame(namedBar, ui.FindAccessible(SemanticRole.Toolbar, "My toolbar").Node);
        Assert.AreSame(tools, ui.FindAccessible(SemanticRole.Toolbar, "Edit tools").Node);
        Assert.AreSame(picker, ui.FindAccessible(SemanticRole.Group, "Select time").Node);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.RadioButton, "evening"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.RadioButton, "9 点"));
        Assert.IsEmpty(changes);
    }
}
