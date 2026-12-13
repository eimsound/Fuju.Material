using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class DatePickerPage : Component
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);
    private static readonly DateOnly Initial = new(Today.Year, Today.Month, Today.Day == 15 ? 16 : 15);
    private readonly MaterialDatePickerState _single = new(Initial);
    private readonly MaterialDateRangePickerState _range = CreateRange();
    private readonly MaterialDatePickerState _input = new(displayMode: MaterialDatePickerDisplayMode.Input);
    private readonly MaterialDateRangePickerState _modalRange = new();
    private readonly MaterialDatePickerState _docked = new(Initial);
    private readonly MaterialDatePickerState _modal = new(Initial);
    [State] private partial bool DockedOpen { get; set; }
    [State] private partial bool RightToLeft { get; set; }
    [State] private partial string Result { get; set; } = "Initial date: " + Initial.ToString("D");
    [State] private partial string SingleSelection { get; set; } = "Selected: " + Initial.ToString("D");
    [State] private partial string RangeSelection { get; set; } = $"Range: {Today.AddDays(-3).ToString("d")} – {Today.AddDays(4).ToString("d")}";

    public DatePickerPage()
    {
        _single.SelectionChanged += date => SingleSelection = "Selected: " + (date?.ToString("D", _single.DateFormat) ?? "none");
        _range.SelectionChanged += (start, end) => RangeSelection = $"Range: {start?.ToString("d", _range.DateFormat) ?? "—"} – {end?.ToString("d", _range.DateFormat) ?? "choose end"}";
        _modal.SelectionChanged += date => Result = date == Initial
            ? "Cancelled: draft restored"
            : "Draft: " + (date?.ToString("D", _modal.DateFormat) ?? "none");
        _docked.SelectionChanged += date => Result = date == Initial
            ? "Cancelled: draft restored"
            : "Draft: " + (date?.ToString("D", _docked.DateFormat) ?? "none");
    }

    private static MaterialDateRangePickerState CreateRange()
        => Reactive.Untracked(() =>
        {
            var state = new MaterialDateRangePickerState(Today.AddDays(-3), Today.AddDays(4));
            state.DisplayedMonth = Today;
            return state;
        });

    private void OpenModal()
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The date picker needs an active window.");
        MaterialUI.DatePickerDialog(host, _modal,
            value => Result = value is { } date ? "Confirmed: " + date.ToString("D", _modal.DateFormat) : "Confirmed without a date",
            () => Result = "Cancelled");
    }

    private void OpenRangeModal()
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The date picker needs an active window.");
        MaterialUI.DateRangePickerDialog(host, _modalRange,
            (start, end) => Result = $"Confirmed: {start.ToString("d", _modalRange.DateFormat)} – {end.ToString("d", _modalRange.DateFormat)}",
            () => Result = "Cancelled");
    }

    // The pickers fill the width they are given, and the range picker's months the height: the examples give them the
    // dialog's 360 by 568.
    private Node Sized(Node picker, float? height = null)
    {
        Node box = Stack(picker).Width(360)
            .Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        return height is { } value ? box.Height(value) : box;
    }

    protected override Node Build()
    {
        Node anchor = MaterialUI.FilledTonalButton("Choose a date", () => DockedOpen = !DockedOpen, Icons.CalendarToday)
            .TestId("date-docked-anchor");
        MaterialUI.DockedDatePicker(anchor, () => DockedOpen, () => DockedOpen = false, _docked,
            value => Result = value is { } date ? "Docked: " + date.ToString("D", _docked.DateFormat) : "Docked: none");
        return Sections(
            Example("Single date: calendar, years and text input", Column(
                MaterialUI.FilledTonalToggleButton("Right to left", () => RightToLeft, value => RightToLeft = value),
                Sized(MaterialUI.DatePicker(_single)),
                Text(() => SingleSelection)
                    .TextStyle(MaterialTypography.BodyLarge).TestId("date-single-selection"))
                .Gap(8).AlignItems(Align.Start)),
            Example("Opening in the text input form", Sized(MaterialUI.DatePicker(_input))),
            Example("Date range", Column(
                Sized(MaterialUI.DateRangePicker(_range), 568),
                Text(() => RangeSelection)
                    .TextStyle(MaterialTypography.BodyLarge).TestId("date-range-selection"))
                .Gap(8).AlignItems(Align.Start)),
            Example("Docked picker with commit or cancel", Column(anchor,
                Text(() => Result).TestId("date-docked-result")).Gap(8).AlignItems(Align.Start)),
            Example("Modal picker draft", Column(
                MaterialUI.FilledTonalButton("Open date picker dialog", OpenModal, Icons.CalendarToday)
                    .TestId("open-date-picker-dialog"),
                MaterialUI.FilledTonalButton("Open date range picker dialog", OpenRangeModal, Icons.DateRange)
                    .TestId("open-date-range-picker-dialog"),
                Text(() => Result).TestId("date-picker-dialog-result"))
                .Gap(8).AlignItems(Align.Start)));
    }
}
