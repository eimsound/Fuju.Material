using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 calendar and text-entry date picker. Source: DatePicker.kt and DateInput.kt.</summary>
public static class MaterialDatePicker
{
    /// <summary>Creates a date picker for caller-owned state. It may be embedded in a dialog or used inline.</summary>
    internal static Node Create(MaterialDatePickerState state, bool showModeToggle = true,
        MaterialDatePickerSlots slots = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        IMaterialDatePickerCalendarSource source = state;
        var content = new MaterialDatePickerModeSwitcher(source, input => input ? Input(state) : Calendar(state), crossfade: false);
        return new MaterialDatePickerContainer(Header(state, showModeToggle, slots) ?? Stack(), content)
            .TestId("date-picker-inline");
    }

    // Ours: the six calendar rows keep their touch targets. Allow the single picker to
    // scroll above the actions when the window is short. A range already scrolls its months.
    internal static Node DialogContent(MaterialDatePickerState state, MaterialDatePickerSlots slots = default) =>
        ScrollView(Create(state, slots: slots), ScrollAxes.Vertical).ScrollBars(false);

    /// <summary>Source: DatePicker's title, headline and mode toggle, in DateEntryContainer's header.</summary>
    private static Node? Header(MaterialDatePickerState state, bool showModeToggle, MaterialDatePickerSlots slots)
    {
        IMaterialDatePickerCalendarSource source = state;
        Node? toggle = showModeToggle ? MaterialDatePickerParts.ModeToggle(source, "date") : null;
        return MaterialDatePickerHeader.Create(
            slots.Title is { } title ? slots.TitleOf(title) : DefaultTitle(state),
            slots.Headline is { } headline ? slots.HeadlineOf(headline, MaterialTypography.HeadlineLarge) : DefaultHeadline(state),
            toggle, range: false);
    }

    private static Node DefaultTitle(MaterialDatePickerState state)
    {
        // Source: DatePickerDefaults.DatePickerTitle in DatePickerTitlePadding (start 24, end 12, top 16);
        // tokens/DatePickerModalTokens.kt, HeaderSupportingTextFont and HeaderSupportingTextColor.
        Node title = Text(() => state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                ? MaterialText.DatePickerTitle
                : MaterialText.DateInputTitle)
            .TextStyle(MaterialTypography.LabelLarge).Wrap()
            .Foreground(MaterialColors.OnSurfaceVariant)
            .TestId("date-title");
        return Stack(title).AlignItems(Align.Start).Padding(start: 24, top: 16, end: 12, bottom: 0);
    }

    private static Node DefaultHeadline(MaterialDatePickerState state)
    {
        IMaterialDatePickerCalendarSource source = state;
        // Source: DatePickerDefaults.DatePickerHeadline in DatePickerHeadlinePadding (start 24, end 12, bottom 12): one
        // line, a polite live region described with the date in full; HeaderHeadlineFont and HeaderHeadlineColor.
        Node headline = Text(() =>
            {
                _ = source.SelectionRevision;
                return state.SelectedDate is { } date
                    ? source.Calendar.Current.Headline(date)
                    : state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                        ? MaterialText.DatePickerHeadline
                        : MaterialText.DateInputHeadline;
            })
            .TextStyle(MaterialTypography.HeadlineLarge)
            .Foreground(MaterialColors.OnSurfaceVariant)
            // Ours: let even a date longer than the entire row wrap in a narrow window.
            .Wrap()
            .LiveRegion()
            .AccessibleName(() =>
            {
                _ = source.SelectionRevision;
                bool picker = state.DisplayMode == MaterialDatePickerDisplayMode.Picker;
                string verbose = state.SelectedDate is { } date
                    ? source.Calendar.Current.Description(date)
                    : picker ? MaterialText.DatePickerNoSelectionDescription : MaterialText.DateInputNoInputDescription;
                return picker
                    ? MaterialText.DatePickerHeadlineDescription(verbose)
                    : MaterialText.DateInputHeadlineDescription(verbose);
            })
            .TestId("date-headline");
        return Stack(headline).AlignItems(Align.Start).Padding(start: 24, top: 0, end: 12, bottom: 12);
    }

    /// <summary>Source: DatePicker.kt, DatePickerContent: the navigation row over the weekdays and the months, with the years over those.</summary>
    private static Node Calendar(MaterialDatePickerState state)
    {
        IMaterialDatePickerCalendarSource source = state;
        var context = new MaterialDatePickerCalendarContext(source, "date");
        var yearsOpen = new Signal<bool>(false);
        var pager = new MaterialDatePickerPager(context);
        Node days = Column(new MaterialDatePickerWeekDays(source), pager)
            .Padding(MaterialDatePickerTokens.HorizontalPadding, 0);
        var overlay = new MaterialDatePickerYearOverlay(days, () => yearsOpen.Value,
            () => new MaterialDatePickerYears(source, year =>
            {
                // Source: onYearSelected closes the years and scrolls to the same month of the chosen year.
                yearsOpen.Value = false;
                pager.JumpTo(new DateOnly(year, state.DisplayedMonth.Month, 1));
            }));
        return Column(Navigation(state, pager, yearsOpen), overlay);
    }

    /// <summary>Source: DatePicker.kt, MonthsNavigation and YearPickerMenuButton.</summary>
    private static Node Navigation(MaterialDatePickerState state, MaterialDatePickerPager pager, Signal<bool> yearsOpen)
    {
        IMaterialDatePickerCalendarSource source = state;
        string MonthYear()
        {
            _ = source.MonthRevision;
            return source.Calendar.Current.MonthYear(state.DisplayedMonth);
        }

        // Source: YearPickerMenuButton: a TextButton (ButtonDefaults.TextButtonContentPadding, 12 by 8; LabelLarge) in a
        // circle, its text, ButtonDefaults.IconSpacing (8) and ArrowDropDown, turned half round while the years are open.
        // The text and the arrows are navigationContentColor, OnSurfaceVariant.
        Node label = Text(MonthYear).TextStyle(MaterialTypography.LabelLarge).LiveRegion().TestId("date-month-label");
        Node arrow = Icon(() => yearsOpen.Value ? MaterialDatePickerIcons.ArrowDropUp : MaterialDatePickerIcons.ArrowDropDown)
            .Width(24).Height(24);
        // Source: Button.kt, Button: the content row has defaultMinSize(ButtonDefaults.MinWidth, 58, and MinHeight, 40).
        Node content = Row(label, Spacer().Width(8), arrow).AlignItems(Align.Center).Justify(Justify.Center)
            .Padding(12, 8).MinWidth(58).MinHeight(40).Foreground(MaterialColors.OnSurfaceVariant);
        // Source: Surface.kt, the clickable Surface a Button is: minimumInteractiveComponentSize() lays the 40-high
        // container out in a 48-high target. Ours: the whole target takes the click for every pointer, as this package's
        // buttons do, where Compose widens the hit area for touch only.
        Node yearButton = new MaterialDatePickerMenuTarget(content)
            .Clickable(() => yearsOpen.Value = !yearsOpen.Value).ClicksOnEnter()
            .Role(SemanticRole.Button)
            .AccessibleName(() => MonthYear() + ", " + (yearsOpen.Value
                ? MaterialText.DatePickerSwitchToDaySelection
                : MaterialText.DatePickerSwitchToYearSelection))
            .Semantics(s => s.Expanded(yearsOpen.Value))
            .TestId("date-month");

        // Source: MonthsNavigation's IconButtonWithTooltip pair, auto-mirrored, enabled while a month lies that way, and
        // composed only while the years are closed.
        Node previous = Arrow(static () => MaterialText.DatePickerSwitchToPreviousMonth, MaterialDatePickerIcons.KeyboardArrowLeft,
            () => pager.Page(-1), () => { _ = source.MonthRevision; return pager.PreviousAvailable; }, "date-nav-previous-month");
        Node next = Arrow(static () => MaterialText.DatePickerSwitchToNextMonth, MaterialDatePickerIcons.KeyboardArrowRight,
            () => pager.Page(1), () => { _ = source.MonthRevision; return pager.NextAvailable; }, "date-nav-next-month");
        Node arrows = Row(previous, next).Visible(() => !yearsOpen.Value);

        // Source: MonthsNavigation: a row MonthYearHeight tall in DatePickerHorizontalPadding, arranged SpaceBetween.
        return Row(yearButton, Spacer().Grow(), arrows).AlignItems(Align.Center)
            .Height(MaterialDatePickerTokens.MonthYearHeight)
            .Padding(MaterialDatePickerTokens.HorizontalPadding, 0);
    }

    /// <summary>
    /// The year menu button's target: the 40-high pill centred in a target at least 48 high, which takes the press and
    /// shows it on the pill. Source: Surface.kt, minimumInteractiveComponentSize on a clickable Surface.
    /// </summary>
    private sealed class MaterialDatePickerMenuTarget : Layout
    {
        private readonly MaterialRipple _ripple;
        private readonly Node _visual;
        private bool _pressed;
        private bool _keyboardPress;
        private Point? _pointerOrigin;

        public MaterialDatePickerMenuTarget(Node content)
        {
            _ripple = new MaterialRipple(MaterialColors.OnSurfaceVariant, MaterialCorners.Full);
            _visual = _ripple.Wrap(content, this).CornerRadius(MaterialCorners.Full);
            _visual.InteractionStateFrom(this);
            AddChild(_visual);
            this.OnPointerPressed(e =>
            {
                if (!e.Handled && e.Button == PointerButton.Primary)
                {
                    _pointerOrigin = new Point(e.Position.X - _visual.Bounds.X, e.Position.Y - _visual.Bounds.Y);
                }
            });
            this.OnKeyDown(e =>
            {
                if (!e.Handled && !e.IsRepeat && (e.Key == Key.Space || e.Key == Key.Enter))
                {
                    _keyboardPress = true;
                }
            });
            AddInteractionFollower(new PressObserver(this));
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // The pill is measured once, at its own size within the room offered.
            LayoutChild visual = children[0];
            Size size = visual.Measure(new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight));
            Size own = constraints.Constrain(new Size(size.Width, MathF.Max(size.Height, MaterialButton.TouchTargetSize)));
            visual.Place((own.Width - size.Width) / 2, (own.Height - size.Height) / 2);
            return own;
        }

        private void OnInteractionStateChanged()
        {
            bool pressed = IsEffectivelyEnabled && IsPressed;
            if (pressed == _pressed)
            {
                return;
            }
            _pressed = pressed;
            if (pressed)
            {
                Point centre = new(_visual.Bounds.Width / 2, _visual.Bounds.Height / 2);
                _ripple.Press(_keyboardPress ? centre : _pointerOrigin ?? centre);
            }
            else
            {
                _ripple.Release();
            }
            _keyboardPress = false;
            _pointerOrigin = null;
        }

        private sealed class PressObserver(MaterialDatePickerMenuTarget owner) : Node
        {
            protected override void OnStateSourceChanged() => owner.OnInteractionStateChanged();
        }
    }

    private static Node Arrow(Func<string> name, VectorPath icon, Action onClick, Func<bool> enabled, string testId)
    {
        Node button = MaterialIconButton.Standard(name, icon, onClick).ToolTip(() => Text(name).Wrap()).TestId(testId);
        Binding<bool>.Start(button, enabled, static (node, value) => ((Node)node).IsEnabled = value);
        return button;
    }

    /// <summary>Source: DateInput.kt, DateInputContent.</summary>
    private static Node Input(MaterialDatePickerState state)
    {
        IMaterialDatePickerCalendarSource source = state;
        var input = new MaterialDatePickerInput(source, static () => MaterialText.DateInputLabel,
            MaterialDatePickerInput.SingleDate,
            () => { _ = source.SelectionRevision; return state.SelectedDate; },
            date => state.SelectedDate = date,
            "date-input");
        return new MaterialDatePickerInputHost(input);
    }
}
