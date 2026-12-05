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
        MaterialDatePickerDialog.Show(host, _modal,
            value => Result = value is { } date ? "Confirmed: " + date.ToString("D", _modal.DateFormat) : "Confirmed without a date",
            () => Result = "Cancelled");
    }

    protected override Node Build()
    {
        Node anchor = MaterialButton.FilledTonal("Choose a date", () => DockedOpen = !DockedOpen, Icons.CalendarToday)
            .TestId("date-docked-anchor");
        MaterialDatePickerDocked.Create(anchor, () => DockedOpen, () => DockedOpen = false, _docked,
            value => Result = value is { } date ? "Docked: " + date.ToString("D", _docked.DateFormat) : "Docked: none");
        return Sections(
            Example("Single date and text input", Column(
                MaterialButton.FilledTonalToggle("Right to left", () => RightToLeft, value => RightToLeft = value),
                MaterialDatePicker.Create(_single).Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight),
                Text(() => SingleSelection)
                    .TextStyle(MaterialTypography.BodyLarge).TestId("date-single-selection"))
                .Gap(8).AlignItems(Align.Start)),
            Example("Date range", Column(
                MaterialDateRangePicker.Create(_range).Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight),
                Text(() => RangeSelection)
                    .TextStyle(MaterialTypography.BodyLarge).TestId("date-range-selection"))
                .Gap(8).AlignItems(Align.Start)),
            Example("Docked picker with commit or cancel", Column(anchor,
                Text(() => Result).TestId("date-docked-result")).Gap(8).AlignItems(Align.Start)),
            Example("Modal picker draft", Column(
                MaterialButton.FilledTonal("Open date picker dialog", OpenModal, Icons.CalendarToday)
                    .TestId("open-date-picker-dialog"),
                Text(() => Result).TestId("date-picker-dialog-result"))
                .Gap(8).AlignItems(Align.Start)));
    }
}
