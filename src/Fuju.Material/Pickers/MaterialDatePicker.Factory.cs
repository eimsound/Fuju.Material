using System.Collections.Generic;
using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 calendar and text-entry date picker.</summary>
public static class MaterialDatePicker
{
    /// <summary>Creates a date picker surface for caller-owned state. It may be embedded in a dialog or used inline.</summary>
    internal static Node Create(MaterialDatePickerState state, bool showModeToggle = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        var inputMode = new Signal<bool>(false);
        var yearMode = new Signal<bool>(false);
        var calendarEpoch = new Signal<bool>(false);
        var navigationDirection = new Signal<int>(1);
        var input = new Signal<string>(state.SelectedDate?.ToString("d", state.DateFormat) ?? string.Empty);
        var error = new Signal<bool>(false);
        var keyboardDate = new Signal<DateOnly?>(state.SelectedDate);
        var calendarCells = new List<Node>(42);
        var view = Build(state, showModeToggle, inputMode, yearMode, calendarEpoch, navigationDirection, keyboardDate,
            calendarCells, input, error);

        Binding<string>.Start(view, () =>
        {
            _ = state.Revision;
            return state.SelectedDate?.ToString("d", state.DateFormat) ?? string.Empty;
        }, (_, value) => input.Value = value);

        void Navigate(int direction, Action move) =>
            MoveMonth(state, navigationDirection, calendarEpoch, direction, move);
        view.OnControlKeyDown(e =>
        {
            if (inputMode.Value || yearMode.Value)
                return;
            HandleKey(state, e, view.IsRightToLeft, keyboardDate, calendarCells, Navigate);
        }, first: true);
        return view;
    }

    /// <summary>Turns the month or year over, and remembers which way the calendar slid.</summary>
    private static void MoveMonth(MaterialDatePickerState state, Signal<int> navigationDirection,
        Signal<bool> calendarEpoch, int direction, Action move)
    {
        DateOnly before = state.DisplayedMonth;
        move();
        if (state.DisplayedMonth != before)
        {
            navigationDirection.Value = direction;
            calendarEpoch.Value = !calendarEpoch.Value;
        }
    }

    private static Node Build(MaterialDatePickerState state, bool showToggle, Signal<bool> inputMode,
        Signal<bool> yearMode, Signal<bool> calendarEpoch, Signal<int> navigationDirection,
        Signal<DateOnly?> keyboardDate, List<Node> calendarCells, Signal<string> input, Signal<bool> error)
    {
        void Navigate(int direction, Action move) =>
            MoveMonth(state, navigationDirection, calendarEpoch, direction, move);

        var root = Column().Gap(8).Padding(16)
            .Background(MaterialColors.SurfaceContainerHigh)
            .Foreground(MaterialColors.OnSurface)
            .CornerRadius(28)
            .TestId("date-picker-inline");
        root.Add(Header(state, yearMode, Navigate));
        if (showToggle)
        {
            // DatePicker.kt's DisplayModeToggleButton: the icon button of the mode the picker is not in, with the plain
            // tooltip that names it.
            root.Add(Show(() => inputMode.Value,
                () => ModeButton("Switch to calendar mode", MaterialDatePickerIcons.Calendar, inputMode, error),
                () => ModeButton("Switch to input mode", MaterialDatePickerIcons.Input, inputMode, error)));
        }

        root.Add(CalendarOrInput(state, inputMode, yearMode, calendarEpoch, navigationDirection, keyboardDate,
            calendarCells, input, error));
        return root;
    }

    /// <summary>The month and year controls above the calendar's page.</summary>
    private static Node Header(MaterialDatePickerState state, Signal<bool> yearMode, Action<int, Action> navigate)
    {
        static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);
        bool CanGoBackAMonth() =>
            state.MinimumDate is null || state.DisplayedMonth > FirstOfMonth(state.MinimumDate.Value);
        bool CanGoForwardAMonth() =>
            state.MaximumDate is null || state.DisplayedMonth < FirstOfMonth(state.MaximumDate.Value);
        bool CanGoBackAYear() =>
            state.MinimumDate is null || state.DisplayedMonth.Year > state.MinimumDate.Value.Year;
        bool CanGoForwardAYear() =>
            state.MaximumDate is null || state.DisplayedMonth.Year < state.MaximumDate.Value.Year;

        return Row(
            BoundButton(state, "‹", "Previous month", () => navigate(-1, () => state.MoveMonth(-1)), CanGoBackAMonth),
            BoundButton(state, "−", "Previous year", () => navigate(-1, () => state.ShowYear(state.DisplayedMonth.Year - 1)), CanGoBackAYear),
            Button(
                () =>
                {
                    _ = state.Revision;
                    return state.DisplayedMonth.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", state.DateFormat);
                },
                () => yearMode.Value = !yearMode.Value,
                () => "Choose year").TestId("date-month"),
            BoundButton(state, "+", "Next year", () => navigate(1, () => state.ShowYear(state.DisplayedMonth.Year + 1)), CanGoForwardAYear),
            BoundButton(state, "›", "Next month", () => navigate(1, () => state.MoveMonth(1)), CanGoForwardAMonth))
            .Gap(4).AlignItems(Align.Center);
    }

    /// <summary>The input page, the year grid, and the calendar, each sliding in over the last.</summary>
    private static Node CalendarOrInput(MaterialDatePickerState state, Signal<bool> inputMode, Signal<bool> yearMode,
        Signal<bool> calendarEpoch, Signal<int> navigationDirection, Signal<DateOnly?> keyboardDate,
        List<Node> calendarCells, Signal<string> input, Signal<bool> error)
    {
        Node CalendarPage() => AnimatedMode(
            Calendar(state, input, calendarCells, keyboardDate),
            enterFrom: navigationDirection.Value * 48,
            exitTo: -navigationDirection.Value * 48);

        return Show(() => inputMode.Value,
            () => AnimatedMode(InputForm(state, inputMode, input, error), enterFrom: 48, exitTo: 48),
            () => Show(() => yearMode.Value,
                () => AnimatedMode(YearPicker(state, yearMode), enterFrom: 48, exitTo: -48),
                () => Show(() => calendarEpoch.Value, CalendarPage, CalendarPage)));
    }

    private static Node InputForm(MaterialDatePickerState state, Signal<bool> inputMode, Signal<string> input, Signal<bool> error)
    {
        var field = TextField(() => input.Value, value => SetInput(input, error, value))
            .AccessibleName("Date").TestId("date-input");
        field.PlaceholderText = state.DateFormat.ShortDatePattern;
        return Column(field,
            Show(() => error.Value, () => Text("Enter a valid, selectable date").Foreground(MaterialColors.Error).TestId("date-validation-error")),
            Button("Apply", () => Apply(state, inputMode, input, error), () => "Apply date").TestId("date-apply"))
            .Gap(8);
    }

    private static void SetInput(Signal<string> input, Signal<bool> error, string value)
    {
        input.Value = value;
        error.Value = false;
    }

    private static void Apply(MaterialDatePickerState state, Signal<bool> inputMode, Signal<string> input, Signal<bool> error)
    {
        if (state.TrySetText(input.Value))
        {
            error.Value = false;
            inputMode.Value = false;
            return;
        }

        error.Value = true;
    }

    private static Node Calendar(MaterialDatePickerState state, Signal<string> input, List<Node> cells, Signal<DateOnly?> keyboardDate)
    {
        cells.Clear();
        var columns = new GridTrack[] { Star, Star, Star, Star, Star, Star, Star };
        var grid = Grid(columns).Gap(2);
        for (int i = 0; i < 7; i++)
        {
            int day = ((int)state.FirstDayOfWeek + i) % 7;
            string label = state.DateFormat.GetShortestDayName((DayOfWeek)day);
            grid.Add(Text(label).TextStyle(MaterialTypography.LabelSmall).TextAlign(TextAlignment.Center).Foreground(MaterialColors.OnSurfaceVariant).MinHeight(40));
        }
        for (int i = 0; i < 42; i++)
        {
            int cell = i;
            var button = Button(() =>
                {
                    _ = state.Revision;
                    return state.TryGetCalendarDate(cell, out var d) ? d.Day.ToString(state.DateFormat) : string.Empty;
                },
                () =>
                {
                    if (!state.TryGetCalendarDate(cell, out var d) || !state.IsSelectable(d))
                    {
                        return;
                    }
                    keyboardDate.Value = d;
                    state.SelectedDate = d;
                    input.Value = d.ToString("d", state.DateFormat);
                },
                () =>
                {
                    _ = state.Revision;
                    return state.TryGetCalendarDate(cell, out var d) ? d.ToString("D", state.DateFormat) : "Unavailable date";
                }).MinHeight(40).TestId($"date-cell-{i}");
            button.OnFocusChanged(focused => { if (focused && state.TryGetCalendarDate(cell, out var date)) keyboardDate.Value = date; });
            Binding<bool>.Start(button, () =>
            {
                _ = state.Revision;
                return state.TryGetCalendarDate(cell, out var d) && d.Month == state.DisplayedMonth.Month && state.IsSelectable(d);
            }, static (node, enabled) => ((Node)node).IsEnabled = enabled);
            button.Style(() =>
            {
                _ = state.Revision;
                if (!state.TryGetCalendarDate(cell, out var d))
                {
                    return DayStyle;
                }
                if (state.SelectedDate == d)
                {
                    return SelectedDayStyle;
                }
                if (d == DateOnly.FromDateTime(DateTime.Today))
                {
                    return TodayStyle;
                }
                return d.Month == state.DisplayedMonth.Month ? DayStyle : AdjacentDayStyle;
            });
            grid.Add(button);
            cells.Add(button);
        }
        return grid;
    }

    private static Node YearPicker(MaterialDatePickerState state, Signal<bool> yearMode)
    {
        int minimum = Math.Max(1, state.MinimumDate?.Year ?? 1900);
        int maximum = Math.Min(9999, state.MaximumDate?.Year ?? 2100);
        var years = Grid([Star, Star, Star, Star]).Gap(4);
        for (int year = minimum; year <= maximum; year++)
        {
            int selectedYear = year;
            Node button = Button(year.ToString(state.DateFormat), () => { state.ShowYear(selectedYear); yearMode.Value = false; })
                .MinHeight(36).TestId($"date-year-{year}");
            button.Style(() =>
            {
                _ = state.Revision;
                return selectedYear == state.DisplayedMonth.Year ? SelectedYearStyle : YearStyle;
            });
            years.Add(button);
        }
        return ScrollView(years, ScrollAxes.Vertical).MaxHeight(288);
    }

    private static Style? s_dayStyle, s_selectedDayStyle, s_todayStyle, s_adjacentDayStyle;
    private static Style? s_yearStyle, s_selectedYearStyle;
    private static Style DayStyle => s_dayStyle ??= new Style().Foreground(MaterialColors.OnSurface).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);
    private static Style SelectedDayStyle => s_selectedDayStyle ??= new Style().Background(MaterialColors.Primary).Foreground(MaterialColors.OnPrimary).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);
    // Source: DatePickerModalTokens.DateTodayContainerOutlineColor/Width and DateTodayLabelTextColor.
    private static Style TodayStyle => s_todayStyle ??= new Style().Foreground(MaterialColors.Primary).Border(1, MaterialColors.Primary).CornerRadius(MaterialCorners.Full);
    private static Style AdjacentDayStyle => s_adjacentDayStyle ??= new Style().Foreground(MaterialColors.OnSurfaceVariant).CornerRadius(MaterialCorners.Full);
    private static Style YearStyle => s_yearStyle ??= new Style().Foreground(MaterialColors.OnSurfaceVariant).CornerRadius(MaterialCorners.Full);
    private static Style SelectedYearStyle => s_selectedYearStyle ??= new Style().Background(MaterialColors.Primary).Foreground(MaterialColors.OnPrimary).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);

    // Source: DatePicker.kt AnimatedContent uses DefaultSpatial and DefaultEffects motion with a 48 dp parallax.
    // Ours: the public Fuju enter/exit API takes duration curves, so these approximate the reference spring with its emphasized curves.
    private static readonly Motion ModeSpatialIn = Motion.Milliseconds(350, MaterialMotion.EmphasizedDecelerate); // Ours: timed desktop approximation of the reference spatial spring.
    private static readonly Motion ModeSpatialOut = Motion.Milliseconds(350, MaterialMotion.EmphasizedAccelerate); // Ours: timed desktop approximation of the reference spatial spring.
    private static readonly Motion ModeEffectsIn = Motion.Milliseconds(250, MaterialMotion.StandardDecelerate); // Ours: timed desktop approximation of DefaultEffects spring.
    private static readonly Motion ModeEffectsOut = Motion.Milliseconds(167, MaterialMotion.StandardAccelerate); // Ours: timed desktop approximation of FastEffects spring.
    private static readonly MotionToken ModeSpatial = MotionToken.Define(ModeSpatialIn);
    private static readonly MotionToken ModeEffects = MotionToken.Define(ModeEffectsIn);
    internal static Node AnimatedMode(Node content, float enterFrom, float exitTo) => content
        .Enter(s => s.Translate(0, enterFrom).Opacity(0), ModeSpatial)
        .EnterTiming(StyleProperties.Opacity, ModeEffectsIn)
        .EnterTiming(StyleProperties.Translation, ModeSpatialIn)
        .Exit(s => s.Translate(0, exitTo).Opacity(0), ModeEffects)
        .ExitTiming(StyleProperties.Opacity, ModeEffectsOut)
        .ExitTiming(StyleProperties.Translation, ModeSpatialOut);

    private static Node Button(string label, Action onClick) => Button(() => label, onClick, () => label);
    private static Node Button(string label, Action onClick, Func<string> accessibleName) => Button(() => label, onClick, accessibleName);
    private static Node ModeButton(string name, VectorPath icon, Signal<bool> inputMode, Signal<bool> error) =>
        MaterialIconButton.Standard(name, icon, () => { inputMode.Value = !inputMode.Value; error.Value = false; })
            .ToolTip(name)
            .TestId("date-mode-toggle");

    private static Node BoundButton(MaterialDatePickerState state, string label, string name, Action action, Func<bool> enabled)
    {
        Node button = Button(label, action).AccessibleName(name).TestId($"date-nav-{name.Replace(' ', '-').ToLowerInvariant()}");
        Binding<bool>.Start(button, () => { _ = state.Revision; return enabled(); }, static (node, value) => ((Node)node).IsEnabled = value);
        return button;
    }
    /// <summary>
    /// A minimal calendar button: its own geometry, with the package's shared press indication and focus ring rather than
    /// a bare clickable surface, so a calendar answers a press like every other control.
    /// </summary>
    private static Node Button(Func<string> label, Action onClick, Func<string> accessibleName)
    {
        StackLayout visual = Stack(Text(label).TextStyle(MaterialTypography.LabelLarge).TextAlign(TextAlignment.Center))
            .MinHeight(40).AlignItems(Align.Center).CornerRadius(MaterialCorners.Full);
        var ripple = new MaterialRipple(MaterialColors.OnSurface);
        return ripple.Wrap(visual).Clickable(onClick).ClicksOnEnter()
            .Role(SemanticRole.Button).AccessibleName(accessibleName);
    }

    private static void HandleKey(MaterialDatePickerState state, KeyEventArgs e, bool isRightToLeft,
        Signal<DateOnly?> keyboardDate, List<Node> cells, Action<int, Action> navigate)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled)
        {
            return;
        }
        DateOnly current = keyboardDate.Value ?? state.SelectedDate ?? state.DisplayedMonth;
        int delta = e.Key.Named switch
        {
            NamedKey.ArrowLeft => isRightToLeft ? 1 : -1,
            NamedKey.ArrowRight => isRightToLeft ? -1 : 1,
            NamedKey.ArrowUp => -7,
            NamedKey.ArrowDown => 7,
            _ => 0
        };
        if (delta != 0)
        {
            DateOnly candidate = current;
            for (int i = 0; i < 366; i++)
            {
                try { candidate = candidate.AddDays(delta); }
                catch (ArgumentOutOfRangeException) { return; }
                if (state.IsSelectable(candidate))
                {
                    keyboardDate.Value = candidate;
                    if (candidate.Year != state.DisplayedMonth.Year || candidate.Month != state.DisplayedMonth.Month)
                    {
                        state.DisplayedMonth = candidate;
                        int offset = ((int)state.DisplayedMonth.DayOfWeek - (int)state.FirstDayOfWeek + 7) % 7;
                        int index = candidate.DayNumber - state.DisplayedMonth.DayNumber + offset;
                        if ((uint)index < (uint)cells.Count) { cells[index].IsEnabled = true; cells[index].Focus(); }
                    }
                    else
                    {
                        int offset = ((int)state.DisplayedMonth.DayOfWeek - (int)state.FirstDayOfWeek + 7) % 7;
                        int index = candidate.DayNumber - state.DisplayedMonth.DayNumber + offset;
                        if ((uint)index < (uint)cells.Count)
                        {
                            cells[index].Focus();
                        }
                    }
                    e.Handled = true;
                    return;
                }
                if (state.MinimumDate is { } min && candidate < min && delta < 0 || state.MaximumDate is { } max && candidate > max && delta > 0)
                {
                    return;
                }
            }
        }
        else if (e.Key.Named is NamedKey.PageUp or NamedKey.PageDown)
        {
            int direction = e.Key.Named == NamedKey.PageUp ? -1 : 1;
            navigate(direction, () => state.MoveMonth(direction));
            e.Handled = true;
        }
    }
}
