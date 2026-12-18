using System.Globalization;
using Fuju;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerTests
{
    private static readonly Size Window = new(360, 620);

    private static MaterialDatePickerState March(DateOnly? selected = null, Func<DateOnly, bool>? isSelectable = null) =>
        new(selected, isDateEnabled: isSelectable, dateFormat: UnitedStates(),
            firstYear: 2000, lastYear: 2060) { DisplayedMonth = new DateOnly(2024, 3, 1) };

    /// <summary>The tests run without culture data, so the formats of en-US are written out.</summary>
    internal static DateTimeFormatInfo UnitedStates() => new()
    {
        ShortDatePattern = "M/d/yyyy", LongDatePattern = "dddd, MMMM d, yyyy", YearMonthPattern = "MMMM yyyy",
        FirstDayOfWeek = DayOfWeek.Sunday,
    };

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ANarrowDateHeadlineKeepsEveryDigitAndMovesTheToggleBesideTheTitle(bool rtl)
    {
        var state = new MaterialDatePickerState(new DateOnly(2026, 12, 15), dateFormat: UnitedStates());
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state))
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(560, 680));
        Node headline = ui.FindByTestId("date-headline");
        Node toggle = ui.FindByTestId("date-mode-toggle");
        Rect natural = UITest.BoundsOf(headline);
        Assert.IsTrue(ui.Focus(toggle));
        // The full date fits with 24 dp at the start and 12 at the end but not with another 60 for the toggle.
        int narrow = (int)MathF.Ceiling(natural.Width) + 48;
        ui.Window.Resize(new Size(narrow, 680), 1);
        ui.RunAnimations();
        Rect date = UITest.BoundsOf(headline);
        Rect button = UITest.BoundsOf(toggle);
        Rect title = UITest.BoundsOf(ui.FindByTestId("date-title"));
        Assert.AreEqual(natural.Width, date.Width, .1f);
        Assert.AreEqual(natural.Height, date.Height, .1f);
        Assert.IsTrue(button.Bottom <= date.Top);
        Assert.IsTrue(rtl ? button.Right <= title.Left : button.Left >= title.Right);
        Assert.AreEqual(12, rtl ? button.Left : narrow - button.Right, .1f);
        Assert.AreSame(toggle, ui.FocusedNode);
        ui.Window.Resize(new Size(560, 680), 1);
        ui.RunAnimations();
        Assert.AreEqual(natural, UITest.BoundsOf(headline));
        Assert.IsTrue(UITest.BoundsOf(toggle).Bottom > natural.Top);
        ui.Click(toggle);
        Assert.AreEqual(MaterialDatePickerDisplayMode.Input, state.DisplayMode);
    }

    [TestMethod]
    public void HeaderHasTheTitleTheHeadlineTheModeToggleAndTheDivider()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Rect picker = UITest.BoundsOf(ui.FindByTestId("date-picker-inline"));
        Assert.AreEqual(360f, picker.Width, 0.1f);
        Rect title = UITest.BoundsOf(ui.FindByText("Select date"));
        Assert.AreEqual(24f, title.X, 0.1f, "DatePickerTitlePadding starts at 24");
        Assert.AreEqual(16f, title.Y, 0.1f, "DatePickerTitlePadding has 16 above");
        Rect headline = UITest.BoundsOf(ui.FindByText("Selected date"));
        Assert.AreEqual(24f, headline.X, 0.1f);
        Rect toggle = UITest.BoundsOf(ui.FindByTestId("date-mode-toggle"));
        Assert.AreEqual(360f - 12f, toggle.Right, 0.1f, "DatePickerModeTogglePadding ends 12 from the edge");
        Assert.IsTrue(toggle.Y < headline.Bottom && toggle.Bottom > headline.Y, "the toggle shares the headline's row");
        Rect navigation = UITest.BoundsOf(ui.FindByTestId("date-month"));
        // Source: DatePickerModalTokens.HeaderContainerHeight, 120, the divider its last line, then MonthYearHeight, 56.
        Assert.AreEqual(120f + (56f - navigation.Height) / 2f, navigation.Y, 0.6f, "the header is 120 tall");
        // The row centres the headline (40 and 12 below) beside the toggle (a 48 target and 12 below).
        Assert.AreEqual(119f - 12f - 4f, headline.Bottom, 0.6f, "DatePickerHeadlinePadding has 12 below");

        state.SelectedDate = new DateOnly(2024, 3, 10);
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByText("Mar 10, 2024"), "the headline is the date with its abbreviated month");
        Image image = ui.Capture();
        Pixel surface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        // Source: DateEntryContainer's background(colors.containerColor) has no shape: the dialog's surface gives the corners.
        Assert.IsTrue(Pixel.Distance(surface, image[1, 1]) <= 1, "the picker itself is a square of its container colour");
        Assert.IsTrue(Pixel.Distance(surface, image[358, 1]) <= 1);
        Pixel divider = image[180, 119];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OutlineVariant)), divider) <= 2,
            $"a divider closes the header: {divider}");
    }

    [TestMethod]
    public void PickerFillsTheWidthItIsGivenAndIsThreeHundredSixtyWideWithoutOne()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(
            MaterialUI.DatePicker(state),
            ScrollView(MaterialUI.DatePicker(new MaterialDatePickerState(dateFormat: UnitedStates(), firstYear: 2030, lastYear: 2031)).TestId("unbounded"),
                ScrollAxes.Horizontal)), new Size(500, 1100));
        // Source: DateEntryContainer's sizeIn(minWidth = ContainerWidth); its header and months fill the width.
        Assert.AreEqual(500f, UITest.BoundsOf(ui.FindByTestId("date-picker-inline")).Width, 0.1f);
        Assert.AreEqual(360f, UITest.BoundsOf(ui.FindByTestId("unbounded")).Width, 0.1f);
        // Source: Month's rows are arranged SpaceEvenly: in 476, seven cells of 48 with eight equal gaps.
        float gap = (500f - 24f - 7 * 48f) / 8f;
        Rect third = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-03"));
        Rect fourth = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-04"));
        // Placements land on whole pixels.
        Assert.AreEqual(12f + gap, third.X, 0.6f);
        Assert.AreEqual(third.Right + gap, fourth.X, 0.6f);
        Assert.AreEqual(48f, third.Width, 0.1f);
    }

    [TestMethod]
    [DataRow(false, 320)]
    [DataRow(true, 320)]
    [DataRow(false, 288)]
    public void ANarrowCalendarKeepsSevenDistinctDaysUnderTheirWeekdays(bool rtl, int width)
    {
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state))
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(width, 620));
        Node labels = ui.FindByTestId("date-weekdays");
        Rect week = UITest.BoundsOf(labels);
        // March 3 to 9 is a whole Sunday-first week. Hit the centre of each column from the
        // outside, including the last one which otherwise runs into the neighbouring month.
        for (int i = 0; i < 7; i++)
        {
            float centre = week.X + (rtl ? 6.5f - i : i + .5f) * week.Width / 7;
            Rect label = UITest.BoundsOf(labels.Children[i]);
            Assert.AreEqual(centre, label.X + label.Width / 2, 1, "weekday");
            Node day = ui.FindByTestId($"date-day-2024-03-0{i + 3}");
            Rect hit = UITest.BoundsOf(day);
            Assert.AreEqual(centre, hit.X + hit.Width / 2, 1, "day");
            Assert.AreEqual(48, hit.Height, .1f, "row height is independent of the width");
            Assert.IsTrue(hit.X >= week.X - .5f && hit.Right <= week.Right + .5f);
            Rect circle = UITest.BoundsOf(day.Children[0]);
            Assert.IsTrue(circle.Width <= hit.Width + .5f);
            Assert.AreEqual(circle.Width, circle.Height, .5f);
            ui.Window.Click(new Point(centre, hit.Y + 24));
            ui.RunUntilIdle();
            Assert.AreEqual(new DateOnly(2024, 3, 3 + i), state.SelectedDate);
        }
        ui.Window.Resize(new Size(360, 620), 1);
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth);
        Assert.AreEqual(48, UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-09")).Width, .1f);
    }

    [TestMethod]
    public void ResizingDuringKeyboardPagingKeepsTheDestinationMonthAndItsFocus()
    {
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        ui.Host.Clock.ReducesMotion = false;
        Assert.IsTrue(ui.Focus(ui.FindByTestId("date-day-2024-03-31")));
        ui.Press(Key.ArrowRight);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(34));
        ui.Window.Resize(new Size(320, 620), 1);
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Assert.IsTrue(ui.FindByTestId("date-day-2024-04-01").IsFocused);
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.SelectedDate);
    }

    [TestMethod]
    public void NavigationRowHasTheYearMenuButtonAndTheMonthArrowsOnly()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Assert.IsNotNull(ui.FindByText("March 2024"));
        Rect previous = UITest.BoundsOf(ui.FindByTestId("date-nav-previous-month"));
        Rect next = UITest.BoundsOf(ui.FindByTestId("date-nav-next-month"));
        Rect menu = UITest.BoundsOf(ui.FindByTestId("date-month"));
        Assert.AreEqual(12f, menu.X, 0.1f, "the row has DatePickerHorizontalPadding");
        Assert.AreEqual(360f - 12f, next.Right, 0.1f);
        Assert.AreEqual(previous.Right, next.X, 0.1f, "the arrows sit together at the end");
        Assert.AreEqual(120f + 28f, previous.Y + previous.Height / 2, 0.6f, "the row is MonthYearHeight, 56, tall");
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-nav-previous-year"));
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-nav-next-year"));
        Rect weekdays = UITest.BoundsOf(ui.FindByTestId("date-weekdays"));
        Assert.AreEqual(120f + 56f, weekdays.Y, 0.6f);
        Assert.AreEqual(48f, weekdays.Height, 0.1f);
    }

    [TestMethod]
    public void DaysAreFortyEightTargetsOfThisMonthOnly()
    {
        MaterialDatePickerState state = March(new DateOnly(2024, 3, 10));
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Rect months = UITest.BoundsOf(ui.FindByTestId("date-months"));
        Assert.AreEqual(288f, months.Height, 0.1f, "six rows of RecommendedSizeForAccessibility");
        Rect first = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-01"));
        Rect second = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-02"));
        Rect third = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-03"));
        Assert.AreEqual(48f, first.Width, 0.1f);
        Assert.AreEqual(48f, first.Height, 0.1f);
        Assert.AreEqual(months.Y, first.Y, 0.1f);
        Assert.AreEqual(first.Y + 48f, third.Y, 0.1f, "the weeks are 48 apart");
        // March 1st 2024 is a Friday: with Sunday first, the sixth of seven columns spaced evenly in 336.
        Assert.AreEqual(12f + 5 * 48f, first.X, 0.1f);
        Assert.AreEqual(first.Right, second.X, 0.1f);
        Assert.AreEqual(12f, third.X, 0.1f);
        // Source: Month composes no day outside the month: February's last day is on February's page, off to the left.
        if (TryFind(ui, "date-day-2024-02-29") is { } february)
        {
            Assert.IsTrue(UITest.BoundsOf(february).Right <= months.X + 0.1f, "the days before the first belong to the page before");
        }
        Image image = ui.Capture();
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        Assert.IsTrue(Pixel.Distance(container, image[12 + 24, (int)months.Y + 24]) <= 1, "nothing is drawn where the month has no day");
        // Source: DatePickerModalTokens.DateSelectedContainerColor, Primary, in a DateStateLayerWidth/Height circle of 40.
        Rect selected = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-10"));
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Assert.IsTrue(Pixel.Distance(primary, image[(int)selected.X + 24, (int)selected.Y + 8]) <= 2, "the selected day is a Primary circle");
        Assert.IsTrue(Pixel.Distance(primary, image[(int)selected.X + 7, (int)selected.Y + 24]) <= 2, "the circle is 40 wide");
        Assert.IsTrue(Pixel.Distance(container, image[(int)selected.X + 2, (int)selected.Y + 24]) <= 1, "and no wider");
        Assert.IsTrue(Pixel.Distance(container, image[(int)selected.X + 6, (int)selected.Y + 6]) <= 1, "its corners are round");
    }

    [TestMethod]
    public void ArrowsPageTheMonthsHorizontallyAndStopAtTheYearRange()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Rect months = UITest.BoundsOf(ui.FindByTestId("date-months"));
        Rect march = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15"));
        ui.Click(ui.FindByTestId("date-nav-next-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(64));
        Rect moving = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15"));
        Assert.IsTrue(moving.X < march.X - 1 && moving.Right > months.X, $"the month slides away to the left: {march.X} to {moving.X}");
        Assert.AreEqual(march.Y, moving.Y, 0.1f, "and only sideways");
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Assert.IsNotNull(ui.FindByText("April 2024"));
        Rect april = UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01"));
        Assert.AreEqual(12f + 48f, april.X, 0.1f, "April 1st 2024, a Monday, settles in the second column");
        ui.Click(ui.FindByTestId("date-nav-previous-month"));
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth);

        state.DisplayedMonth = new DateOnly(2060, 12, 1);
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByText("December 2060"));
        Assert.IsFalse(ui.FindByTestId("date-nav-next-month").IsEnabled, "no month follows the last year's December");
        Assert.IsTrue(ui.FindByTestId("date-nav-previous-month").IsEnabled);
        state.DisplayedMonth = new DateOnly(2000, 1, 1);
        ui.RunAnimations();
        Assert.IsFalse(ui.FindByTestId("date-nav-previous-month").IsEnabled, "no month precedes the first year's January");
    }

    [TestMethod]
    public void ATrackpadGestureTakesOverAPendingCalendarSnap()
    {
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node months = ui.FindByTestId("date-months");
        Point at = UITest.CenterOf(months);
        ui.Scroll(months, 70, 0);
        ui.Window.Scroll(new ScrollEvent(at, 125, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.IsFalse(ui.Host.Clock.IsRunning, "the calendar needs no frames while the trackpad is held");
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth, "195 of 336 points in, April fills more of it");
        ui.Window.Scroll(new ScrollEvent(at, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
    }

    [TestMethod]
    [DataRow(-40f)]
    [DataRow(40f)]
    public void ATrackpadSwipeAcrossAMonthMovesTheDaysOneWay(float step)
    {
        // A held trackpad scrolls the list, and the month it shows follows. The state's month changing under the
        // gesture must not send the list back to the month it was on.
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node months = ui.FindByTestId("date-months");
        Point at = UITest.CenterOf(months);
        // Where each month near the shown one starts, from its first day's column in a Sunday-first week.
        Dictionary<DateOnly, float> Pages()
        {
            var pages = new Dictionary<DateOnly, float>();
            for (int d = -1; d <= 1; d++)
            {
                DateOnly month = state.DisplayedMonth.AddMonths(d);
                try
                {
                    float first = UITest.BoundsOf(ui.FindByTestId($"date-day-{month:yyyy-MM}-01")).X;
                    pages[month] = first - ((int)month.DayOfWeek * 48f);
                }
                catch (UITestException)
                {
                }
            }

            return pages;
        }

        Dictionary<DateOnly, float> before = Pages();
        ui.Window.Scroll(new ScrollEvent(at, step, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        for (int i = 0; i < 14; i++)
        {
            ui.Window.Frame(TimeSpan.FromMilliseconds(16));
            Dictionary<DateOnly, float> after = Pages();
            DateOnly kept = before.Keys.First(after.ContainsKey);
            Assert.AreEqual(before[kept] - step, after[kept], 0.6f,
                $"frame {i}: {kept:MMMM} moves with the fingers, from {before[kept]} to {after[kept]}");
            before = after;
            ui.Window.Scroll(new ScrollEvent(at, step, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        }

        ui.Window.Scroll(new ScrollEvent(at, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, step < 0 ? 1 : 5, 1), state.DisplayedMonth,
            "fifteen events of 40 settle on the page two months away");
    }

    [TestMethod]
    public void ANudgeOfTheMonthsKeepsTheMonthThatFillsTheCalendar()
    {
        // Ours: the shown month is the page nearest the list's offset rather than LazyListState.firstVisibleItemIndex,
        // so a trackpad's sideways jitter at rest does not flip the title to the month a pixel of which shows.
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node months = ui.FindByTestId("date-months");
        Point at = UITest.CenterOf(months);
        ui.Window.Scroll(new ScrollEvent(at, -2, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        for (int i = 0; i < 6; i++)
        {
            ui.Window.Frame(TimeSpan.FromMilliseconds(16));
            Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth, $"event {i}: March still fills the calendar");
            Assert.IsNotNull(ui.FindByText("March 2024"));
            ui.Window.Scroll(new ScrollEvent(at, i % 2 == 0 ? 3 : -3, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        }

        ui.Window.Scroll(new ScrollEvent(at, -150, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth, "less than half of February shows");
        ui.Window.Scroll(new ScrollEvent(at, -40, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(new DateOnly(2024, 2, 1), state.DisplayedMonth, "more than half of February shows");
        ui.Window.Scroll(new ScrollEvent(at, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 2, 1), state.DisplayedMonth);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ScrollingThePageOverTheCalendarLeavesTheMonthsAlone(bool phased)
    {
        // A trackpad's vertical scroll carries some sideways noise, which is the page's and not the calendar's.
        var state = March();
        var view = ScrollView(Column(MaterialUI.DatePicker(state), Stack().Height(1200)));
        using var ui = UITest.Mount(() => view, Window);
        Point at = UITest.CenterOf(ui.FindByTestId("date-months"));
        float before = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15")).X;
        for (int i = 0; i < 10; i++)
        {
            ScrollPhase phase = !phased ? ScrollPhase.None : i == 0 ? ScrollPhase.Began : ScrollPhase.Changed;
            ui.Window.Scroll(new ScrollEvent(at, i % 2 == 0 ? 5 : 3, 10) { IsPrecise = true, Phase = phase });
            ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        }

        if (phased)
            ui.Window.Scroll(new ScrollEvent(at, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        Assert.AreEqual(100, view.ScrollOffset.Y, .1f, "the page takes the whole vertical scroll");
        Assert.AreEqual(before, UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15")).X, .1f, "the months stay");
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth);
        Assert.AreEqual(before, UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15")).X, .1f);
    }

    [TestMethod]
    public void ScrollingThePageOverTheCalendarDoesNotStopAMonthOnItsWay()
    {
        var state = March();
        var view = ScrollView(Column(MaterialUI.DatePicker(state), Stack().Height(1200)));
        using var ui = UITest.Mount(() => view, Window);
        ui.Host.Clock.ReducesMotion = false;
        Point at = UITest.CenterOf(ui.FindByTestId("date-months"));
        ui.Click(ui.FindByTestId("date-nav-next-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Scroll(new ScrollEvent(at, 3, 10) { IsPrecise = true });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(110));
        float soon = UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01")).X;
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        float rest = UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01")).X;
        Assert.AreEqual(60f, rest, .1f);
        Assert.IsLessThan(100f, soon - rest, "the arrow's month keeps moving while the page scrolls");
    }

    [TestMethod]
    public void AMonthSetDuringATrackpadGestureWhoseEndWentElsewhereIsShown()
    {
        // The end of a gesture goes to whatever is under the pointer, which may no longer be the calendar.
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Point at = UITest.CenterOf(ui.FindByTestId("date-months"));
        ui.Window.Scroll(new ScrollEvent(at, 20, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(at, 20, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.RunAnimations();
        state.DisplayedMonth = new DateOnly(2024, 8, 1);
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByText("August 2024"));
        Assert.AreEqual(12f + 4 * 48f, UITest.BoundsOf(ui.FindByTestId("date-day-2024-08-01")).X, 0.6f,
            "the calendar goes to August, whose first day is a Thursday");
    }

    [TestMethod]
    public void ScrollingSidewaysMovesTheMonthsAndSettlesOnAPage()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node months = ui.FindByTestId("date-months");
        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        ui.Scroll(months, 250, 0);
        Rect dragged = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15"));
        Assert.AreEqual(12f + 5 * 48f - 250f, dragged.X, 0.6f, "the months follow the scroll");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(dragged.X, UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15")).X, .5f,
            "an idle calendar still waits for the wheel to stop before snapping");
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth, "the nearest page is April");
        Assert.AreEqual(12f + 48f, UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01")).X, 0.1f, "and the months rest on it");
        ui.Scroll(months, -100, 0);
        ui.Window.Frame(TimeSpan.FromMilliseconds(400));
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth, "less than half a page falls back");
        Assert.AreEqual(12f + 48f, UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01")).X, 0.1f);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ATouchDragWaitsForReleaseThenSnapsToTheNearerMonth(bool rtl)
    {
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state))
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), Window);
        ui.Host.Clock.ReducesMotion = false;
        Node day = ui.FindByTestId("date-day-2024-03-15");
        float initial = UITest.BoundsOf(day).X;
        int direction = rtl ? 1 : -1;
        Point start = new(initial + 24, UITest.BoundsOf(day).Y + 24);
        Point move = new(start.X + direction * 212, start.Y);
        ui.Window.TouchDown(start);
        ui.Window.TouchMove(move);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(450));
        float moved = (UITest.BoundsOf(day).X - initial) * direction;
        Assert.IsTrue(moved is > 200 and <= 212, "no snap while the finger pauses on a day");
        ui.Window.TouchUp(move);
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Rect april = UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01"));
        Assert.AreEqual(rtl ? 252 : 60, april.X, .1f, "April settles with Monday in column two");
        Assert.IsNull(state.SelectedDate, "a drag is not a day click");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AShortFlickAdvancesOneMonthAndATapStillSelectsADay(bool rtl)
    {
        // Source: DatePickerDefaults.rememberSnapFlingBehavior, zero approach distance, and
        // LazyListSnapLayoutInfoProvider.kt, calculateFinalSnappingItem.
        var state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state))
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), Window);
        ui.Host.Clock.ReducesMotion = true;
        int direction = rtl ? 1 : -1;
        ui.Window.TouchDown(new Point(180, 300));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(12));
        ui.Window.TouchMove(new Point(180 + direction * 18, 300));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(20));
        ui.Window.TouchMove(new Point(180 + direction * 75, 300));
        ui.Window.TouchUp(new Point(180 + direction * 75, 300));
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Assert.IsNull(state.SelectedDate);
        Rect day = UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-10"));
        Point tap = new(day.X + 24, day.Y + 24);
        ui.Window.TouchDown(tap);
        ui.Window.TouchUp(tap);
        ui.RunUntilIdle();
        Assert.AreEqual(new DateOnly(2024, 4, 10), state.SelectedDate);
    }

    [TestMethod]
    public void CancellingATouchPageRestoresTheMonthAndVerticalDragsStillScrollTheParent()
    {
        var state = March();
        var view = ScrollView(Column(MaterialUI.DatePicker(state), Stack().Height(800)));
        using var ui = UITest.Mount(() => view, Window);
        Rect day = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15"));
        Point start = new(day.X + 24, day.Y + 24);
        var left = new Point(start.X - 208, start.Y);
        ui.Window.TouchDown(start);
        ui.Window.TouchMove(left);
        ui.RunUntilIdle();
        ui.Window.TouchCancel(left);
        ui.RunAnimations();
        Assert.AreEqual(day, UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-15")));
        var up = new Point(start.X, start.Y - 96);
        ui.Window.TouchDown(start);
        ui.Window.TouchMove(up);
        ui.Window.TouchUp(up);
        ui.RunUntilIdle();
        Assert.AreEqual(96, view.ScrollOffset.Y, .1f);
        Assert.IsNull(state.SelectedDate);
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth);
    }

    [TestMethod]
    public void YearsOpenAsAGridOfThreeColumnsAtTheDisplayedYear()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node menu = ui.FindByTestId("date-month");
        ui.Click(menu);
        ui.RunAnimations();
        Assert.IsFalse(ui.FindByTestId("date-nav-next-month").IsEffectivelyVisible, "the month arrows leave while the years are open");
        Assert.IsFalse(ui.FindByTestId("date-nav-previous-month").IsEffectivelyVisible);
        Rect years = UITest.BoundsOf(ui.FindByTestId("date-years"));
        // Source: YearPicker's height is RecommendedSizeForAccessibility * (MaxCalendarRows + 1) less the divider under it.
        Assert.AreEqual(48f * 7f, years.Height, 0.1f, "the years and their divider stand where the weekdays and the weeks do");
        Assert.AreEqual(120f + 56f, years.Y, 0.6f);
        Rect y2024 = UITest.BoundsOf(ui.FindByTestId("date-year-2024"));
        Rect y2025 = UITest.BoundsOf(ui.FindByTestId("date-year-2025"));
        Rect y2026 = UITest.BoundsOf(ui.FindByTestId("date-year-2026"));
        Rect y2027 = UITest.BoundsOf(ui.FindByTestId("date-year-2027"));
        Assert.AreEqual(72f, y2024.Width, 0.1f, "DatePickerModalTokens.SelectionYearContainerWidth");
        Assert.AreEqual(36f, y2024.Height, 0.1f, "DatePickerModalTokens.SelectionYearContainerHeight");
        Assert.AreEqual(y2024.Y, y2025.Y, 0.1f);
        Assert.AreEqual(y2024.Y, y2026.Y, 0.1f);
        Assert.AreEqual(y2024.X, y2027.X, 0.1f, "three years to a row");
        Assert.AreEqual(y2024.Y + 36f + 16f, y2027.Y, 0.1f, "YearsVerticalPadding, 16, between the rows");
        // Three columns of the grid's width (360 less DatePickerHorizontalPadding twice), each year centred in its own.
        Assert.AreEqual(12f + 56f - 36f, y2024.X, 0.1f);
        Assert.AreEqual(12f + 112f + 56f - 36f, y2025.X, 0.1f);
        // Source: the grid opens at index max(0, displayed year - first year - YearsInRow): one row above the year's own.
        Rect y2021 = UITest.BoundsOf(ui.FindByTestId("date-year-2021"));
        Assert.AreEqual(years.Y, y2021.Y, 0.6f, "the row above the displayed year's is the first in view");
        Assert.IsTrue(ui.FindByTestId("date-year-2024").IsFocused, "the displayed year takes the focus");

        ui.Click(ui.FindByTestId("date-year-2026"));
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2026, 3, 1), state.DisplayedMonth, "a year keeps the month");
        Assert.IsNotNull(ui.FindByText("March 2026"));
        Assert.IsTrue(ui.FindByTestId("date-nav-next-month").IsEffectivelyVisible, "and the arrows return");
        Assert.IsNull(TryFind(ui, "date-years"), "and the years leave");
    }

    [TestMethod]
    public void ArrowKeysMoveTheFocusAcrossMonthsAndEnterSelects()
    {
        MaterialDatePickerState state = March(new DateOnly(2024, 3, 30));
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Assert.IsTrue(ui.Focus(ui.FindByTestId("date-day-2024-03-30")));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.IsTrue(ui.FindByTestId("date-day-2024-03-31").IsFocused);
        Assert.AreEqual(new DateOnly(2024, 3, 30), state.SelectedDate, "moving the focus selects nothing");
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth, "past the month's last day the next month scrolls in");
        Assert.IsTrue(ui.FindByTestId("date-day-2024-04-01").IsFocused, "and its first day takes the focus");
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.IsTrue(ui.FindByTestId("date-day-2024-04-08").IsFocused);
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 4, 8), state.SelectedDate);
    }

    [TestMethod]
    public void RightToLeftMirrorsTheWeekTheArrowsAndTheKeys()
    {
        MaterialDatePickerState state = March(new DateOnly(2024, 3, 10));
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)).Direction(LayoutDirection.RightToLeft), Window);
        Rect sunday = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-10"));
        Rect monday = UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-11"));
        Assert.AreEqual(360f - 12f, sunday.Right, 0.1f, "the week starts at the right");
        Assert.AreEqual(sunday.X, monday.Right, 0.1f);
        Assert.IsTrue(UITest.BoundsOf(ui.FindByTestId("date-nav-next-month")).X < UITest.BoundsOf(ui.FindByTestId("date-nav-previous-month")).X);
        Assert.IsTrue(ui.Focus(ui.FindByTestId("date-day-2024-03-10")));
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        Assert.IsTrue(ui.FindByTestId("date-day-2024-03-11").IsFocused, "left is the next day");
        ui.Click(ui.FindByTestId("date-nav-next-month"));
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Rect april = UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01"));
        Assert.AreEqual(360f - 12f - 48f, april.Right, 0.1f, "the next month rests mirrored on its page");
    }

    [TestMethod]
    public void TodayIsOutlinedAndADayThatCannotBeChosenIsDimmedAndRefusesTheClick()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly other = today.Day > 15 ? today.AddDays(-7) : today.AddDays(7);
        DateOnly refused = today.Day > 15 ? today.AddDays(-8) : today.AddDays(8);
        var state = new MaterialDatePickerState(isDateEnabled: date => date != refused, dateFormat: UnitedStates());
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Image image = ui.Capture();
        Rect cell = UITest.BoundsOf(ui.FindByTestId($"date-day-{today:yyyy-MM-dd}"));
        // Source: DatePickerModalTokens.DateTodayContainerOutlineColor, Primary, DateTodayContainerOutlineWidth, 1,
        // round the 40 circle; DateTodayLabelTextColor, Primary.
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        Assert.IsTrue(Closest(image, new Rect(cell.X + 23, cell.Y + 3, 2, 3), primary) <= 40, "today has a Primary outline at the circle's edge");
        Assert.IsTrue(Pixel.Distance(container, image[(int)cell.X + 24, (int)cell.Y + 8]) <= 1, "and no fill");
        Rect plain = UITest.BoundsOf(ui.FindByTestId($"date-day-{other:yyyy-MM-dd}"));
        Assert.IsTrue(Pixel.Distance(container, image[(int)plain.X + 24, (int)plain.Y + 4]) <= 1, "another day has no outline");

        // Source: DatePickerDefaults.colors, disabledDayContentColor: DateUnselectedLabelTextColor (OnSurface) at
        // DatePickerModalTokens.DateUnselectedDisabledLabelTextOpacity, 0.38.
        Rect dimmed = UITest.BoundsOf(ui.FindByTestId($"date-day-{refused:yyyy-MM-dd}"));
        Pixel onSurface = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSurface));
        float plainInk = Closest(image, plain, onSurface);
        float dimmedInk = Closest(image, dimmed, onSurface);
        float full = Pixel.Distance(container, onSurface);
        Assert.IsTrue(plainInk <= full * 0.15f, $"an enabled day is written in OnSurface: {plainInk} of {full}");
        Assert.AreEqual(full * 0.62f, dimmedInk, full * 0.08f, $"a disabled day's label has 0.38 of it: {dimmedInk} of {full}");
        Assert.IsFalse(ui.FindByTestId($"date-day-{refused:yyyy-MM-dd}").IsEnabled);
        ui.Click(ui.FindByTestId($"date-day-{refused:yyyy-MM-dd}"));
        Assert.IsNull(state.SelectedDate);
        ui.Click(ui.FindByTestId($"date-day-{other:yyyy-MM-dd}"));
        Assert.AreEqual(other, state.SelectedDate);
    }

    /// <summary>How far the pixel of <paramref name="area"/> nearest to <paramref name="colour"/> is from it.</summary>
    private static Pixel Over(Color top, float opacity, Color bottom) => Pixel.Of(new Color(
        top.R * opacity + bottom.R * (1 - opacity),
        top.G * opacity + bottom.G * (1 - opacity),
        top.B * opacity + bottom.B * (1 - opacity),
        1));

    [TestMethod]
    public void ADisabledSelectedDayAndYearKeepTheirContainerAtThirtyEightPercent()
    {
        // Source: DatePickerDefaults.colors: disabledSelectedDayContainerColor is DateSelectedContainerColor and
        // disabledSelectedYearContainerColor is SelectionYearSelectedContainerColor, each Primary at DisabledAlpha, 0.38.
        var chosen = new DateOnly(2024, 3, 12);
        bool locked = false;
        var state = new MaterialDatePickerState(chosen, isDateEnabled: date => !locked || date != chosen,
            dateFormat: UnitedStates(), firstYear: 2000, lastYear: 2060, isYearEnabled: year => !locked || year != 2024);
        locked = true;
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node day = ui.FindByTestId("date-day-2024-03-12");
        Assert.IsFalse(day.IsEnabled);
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Color container = MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh);
        Pixel expected = Over(primary, 0.38f, container);
        Rect cell = UITest.BoundsOf(day);
        Pixel drawn = ui.Capture()[(int)cell.X + 24, (int)cell.Y + 8];
        Assert.IsTrue(Pixel.Distance(expected, drawn) <= 2, $"the disabled selected day is Primary at 0.38: {drawn}");

        ui.Click(ui.FindByTestId("date-month"));
        ui.RunAnimations();
        Node year = ui.FindByTestId("date-year-2024");
        Assert.IsFalse(year.IsEnabled);
        Rect pill = UITest.BoundsOf(year);
        drawn = ui.Capture()[(int)pill.X + 36, (int)pill.Y + 4];
        Assert.IsTrue(Pixel.Distance(expected, drawn) <= 2, $"the disabled selected year is Primary at 0.38: {drawn}");
    }

    [TestMethod]
    public void TheYearMenuButtonIsAFortyHighPillInAFortyEightHighTarget()
    {
        MaterialDatePickerState state = March();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        // Source: Button.kt, ButtonDefaults.MinHeight, 40; Surface.kt, minimumInteractiveComponentSize, 48, centred in
        // MonthsNavigation's 56-high row.
        Node menu = ui.FindByTestId("date-month");
        Rect target = UITest.BoundsOf(menu);
        Assert.AreEqual(48f, target.Height, 0.1f);
        Rect row = UITest.BoundsOf(ui.FindByTestId("date-nav-next-month"));
        Assert.AreEqual(row.Y + row.Height / 2, target.Y + target.Height / 2, 0.1f, "the target is centred in the row");
        Rect pill = UITest.BoundsOf(menu.Children[0]);
        Assert.AreEqual(40f, pill.Height, 0.1f);
        Assert.AreEqual(target.Y + 4f, pill.Y, 0.1f, "the pill is centred in its target");
        Assert.AreEqual(target.Width, pill.Width, 0.1f);
        ui.Window.Click(new Point(target.X + target.Width / 2, target.Y + 1));
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByTestId("date-years"), "a click above the pill, inside the target, opens the years");
    }

    internal static float Closest(Image image, Rect area, Pixel colour)
    {
        float best = float.MaxValue;
        for (int y = (int)area.Y; y < (int)area.Bottom; y++)
        {
            for (int x = (int)area.X; x < (int)area.Right; x++)
            {
                best = MathF.Min(best, Pixel.Distance(image[x, y], colour));
            }
        }
        return best;
    }

    private static Node? TryFind(UITest ui, string testId)
    {
        try
        {
            return ui.FindByTestId(testId);
        }
        catch (UITestException)
        {
            return null;
        }
    }
}
