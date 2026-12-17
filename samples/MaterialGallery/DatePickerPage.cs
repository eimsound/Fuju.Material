using Fuju;
using Fuju.Material;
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
    [State] private partial string? PickerLanguage { get; set; }
    [State] private partial string? PickerRegion { get; set; }
    [State] private partial bool InputOpen { get; set; }
    [State] private partial DateOnly? SingleSelection { get; set; } = Initial;
    [State] private partial DateOnly? RangeStart { get; set; } = Today.AddDays(-3);
    [State] private partial DateOnly? RangeEnd { get; set; } = Today.AddDays(4);
    private readonly Signal<Func<string>> _result = new(static () => "Initial date: " + Long(Initial));

    public DatePickerPage()
    {
        _single.SelectionChanged += date => SingleSelection = date;
        _range.SelectionChanged += (start, end) => (RangeStart, RangeEnd) = (start, end);
        _modal.SelectionChanged += Preview;
        _docked.SelectionChanged += Preview;
    }

    private void Preview(DateOnly? date) => _result.Value = () => "Draft: " + Long(date);
    private static string Long(DateOnly? date) => date is { } value ? UiLocale.Current.Dates.LongDate(value) : "none";
    private static string Short(DateOnly? date, string empty = "—") =>
        date is { } value ? UiLocale.Current.Dates.ShortDate(value) : empty;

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
            value => _result.Value = () => value.HasValue ? "Confirmed: " + Long(value) : "Confirmed without a date",
            () => _result.Value = static () => "Cancelled");
    }

    private void OpenRangeModal()
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The date picker needs an active window.");
        MaterialUI.DateRangePickerDialog(host, _modalRange,
            (start, end) => _result.Value = () => $"Confirmed: {Short(start)} – {Short(end)}",
            () => _result.Value = static () => "Cancelled");
    }

    // The pickers fill the width they are given, and the range picker's months the height: the examples give them the
    // dialog's 360 by 568.
    private Node Sized(Node picker, float? height = null)
    {
        Node box = Stack(picker).Width(360).AlignSelf(Align.Center)
            .Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.Inherit);
        return height is { } value ? box.Height(value) : box;
    }

    protected override Node Build()
    {
        Node anchor = MaterialUI.FilledTonalButton("Choose a date", () => DockedOpen = !DockedOpen, Icons.CalendarToday)
            .TestId("date-docked-anchor");
        MaterialUI.DockedDatePicker(anchor, () => DockedOpen, () => DockedOpen = false, _docked,
            value => _result.Value = () => "Docked: " + Long(value));
        return Sections(
            Example("Single date: calendar, years and text input", Column(
                Wrap(
                    MaterialUI.FilledTonalToggleButton("System language", () => PickerLanguage is null, _ => PickerLanguage = null),
                    MaterialUI.FilledTonalToggleButton("English", () => PickerLanguage == "en", _ => PickerLanguage = "en"),
                    MaterialUI.FilledTonalToggleButton("中文", () => PickerLanguage == "zh-Hans", _ => PickerLanguage = "zh-Hans"),
                    MaterialUI.FilledTonalToggleButton("Right to left", () => RightToLeft, value => RightToLeft = value))
                    .Gap(8, 8).Padding(20, 0),
                Wrap(
                    MaterialUI.FilledTonalToggleButton("System dates", () => PickerRegion is null, _ => PickerRegion = null),
                    MaterialUI.FilledTonalToggleButton("UK dates", () => PickerRegion == "en-GB", _ => PickerRegion = "en-GB"),
                    MaterialUI.FilledTonalToggleButton("US dates", () => PickerRegion == "en-US", _ => PickerRegion = "en-US"))
                    .Gap(8, 8).Padding(20, 0),
                Sized(MaterialUI.DatePicker(_single)),
                Text(() => "Selected: " + Long(SingleSelection))
                    .TextStyle(MaterialTypography.BodyLarge).Wrap().Padding(20, 0).TestId("date-single-selection"))
                .Gap(8).AlignItems(Align.Stretch), edgeToEdge: true),
            // A newly mounted input requests focus. Wait until the reader reaches this example.
            Example("Opening in the text input form", Column(
                Stack(MaterialUI.FilledTonalToggleButton("Show date input", () => InputOpen, value => InputOpen = value))
                    .Padding(20, 0),
                Show(() => InputOpen, () => Sized(MaterialUI.DatePicker(_input))))
                .Gap(8).AlignItems(Align.Stretch), edgeToEdge: true),
            Example("Date range", Column(
                Sized(MaterialUI.DateRangePicker(_range), 568),
                Text(() => $"Range: {Short(RangeStart)} – {Short(RangeEnd, "choose end")}")
                    .TextStyle(MaterialTypography.BodyLarge).Wrap().Padding(20, 0).TestId("date-range-selection"))
                .Gap(8).AlignItems(Align.Stretch), edgeToEdge: true),
            Example("Docked picker with commit or cancel", Column(anchor,
                Text(() => _result.Value()).Wrap().TestId("date-docked-result")).Gap(8).AlignItems(Align.Start)),
            Example("Modal picker draft", Column(
                MaterialUI.FilledTonalButton("Open date picker dialog", OpenModal, Icons.CalendarToday)
                    .TestId("open-date-picker-dialog"),
                MaterialUI.FilledTonalButton("Open date range picker dialog", OpenRangeModal, Icons.DateRange)
                    .TestId("open-date-range-picker-dialog"),
                Text(() => _result.Value()).Wrap().TestId("date-picker-dialog-result"))
                .Gap(8).AlignItems(Align.Start)))
            .Provide(UiLocale.Key, () => UiLocale.System.WithLanguage(PickerLanguage).WithRegion(PickerRegion));
    }
}
