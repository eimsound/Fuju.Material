using Fuju;
using Fuju.Material;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class TimePickerPage : Component
{
    [State] private partial bool? Use24Hour { get; set; }
    [State] private partial TimeOnly? Confirmed { get; set; }
    [State] private partial bool Cancelled { get; set; }
    private readonly MaterialTimePickerState _time = new(new TimeOnly(21, 30)) { Mode = MaterialTimePickerDisplayMode.Input };
    private readonly MaterialTimePickerState _alarm = new(new TimeOnly(7, 15));
    private readonly MaterialTimePickerState _scroll = new(new TimeOnly(21, 30)) { Mode = MaterialTimePickerDisplayMode.Scroll };

    private static string Format(TimeOnly time)
    {
        UiDateFormats dates = UiLocale.Current.Dates;
        return dates.LocalizeDigits(time.ToString("t", dates.Format));
    }

    private void OpenDialog()
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The time picker needs an active window.");
        MaterialUI.TimePickerDialog(host, _time, value =>
        {
            Confirmed = value;
            Cancelled = false;
        }, () => Cancelled = true);
    }

    private void OpenAlarm(MaterialTimePickerDisplayMode mode)
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The picker needs an active window.");
        _alarm.Mode = mode;
        MaterialUI.VibrantTimePickerDialog(host, _alarm);
    }

    protected override Node Build() => Sections(
        Example("Clock and keyboard input", Column(
            Wrap(
                MaterialUI.FilledTonalToggleButton("System", () => Use24Hour is null, _ => Use24Hour = null),
                MaterialUI.FilledTonalToggleButton("12 hour", () => Use24Hour == false, _ => Use24Hour = false),
                MaterialUI.FilledTonalToggleButton("24 hour", () => Use24Hour == true, _ => Use24Hour = true))
                .Gap(8, 8),
            MaterialUI.TimePicker(_time).AlignSelf(Align.Center).TestId("time-picker-inline"),
            Text(() => "Selected: " + Format(_time.Time)).TextStyle(MaterialTypography.BodyLarge))
            .Gap(12).AlignItems(Align.Start)),
        Example("The scrolling wheel", Column(
            Text("Turn either wheel past its last option to return to the first. Switch the clock above to keep "
                    + "the selected time and change the hour labels.").Wrap().Foreground(MaterialColors.OnSurfaceVariant),
            MaterialUI.TimePicker(_scroll).AlignSelf(Align.Center).TestId("time-picker-scroll"),
            Text(() => "Wheel: " + Format(_scroll.Time)).TextStyle(MaterialTypography.BodyLarge))
            .Gap(12).AlignItems(Align.Start)),
        Example("Vibrant time picker dialog", Column(
            Text(() => "Alarm set for " + Format(_alarm.Time)).TextStyle(MaterialTypography.TitleLarge),
            Wrap(
                MaterialUI.FilledButton("Use dial", () => OpenAlarm(MaterialTimePickerDisplayMode.Picker), Icons.Schedule)
                    .TestId("vibrant-clock"),
                MaterialUI.FilledTonalButton("Use wheels", () => OpenAlarm(MaterialTimePickerDisplayMode.Scroll))
                    .TestId("vibrant-wheels"))
                .Gap(8, 8)).Gap(16).AlignItems(Align.Start),
            "Set the alarm on a clock or scroll the numbers. Switch to text input in either dialog."),
        Example("Confirm or cancel a dialog draft", Column(
            MaterialUI.FilledTonalButton("Open time picker dialog", OpenDialog, Icons.Schedule),
            Text(() => Cancelled ? "Cancelled" : Confirmed is { } time ? "Confirmed: " + Format(time) : "No time confirmed")
                .TestId("time-picker-result"))
            .Gap(12).AlignItems(Align.Start)))
        .Provide(UiLocale.Key, () => UiLocale.System.With24HourClock(Use24Hour));
}
