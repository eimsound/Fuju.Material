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

sealed partial class TimePickerPage : Component
{
    [State] private partial bool Use24Hour { get; set; }
    [State] private partial string Result { get; set; } = "No time confirmed";
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private readonly MaterialTimePickerState _state12 = new(new TimeOnly(9, 30), use24HourClock: false) { Mode = MaterialTimePickerDisplayMode.Input };
    private readonly MaterialTimePickerState _state24 = new(new TimeOnly(9, 30), use24HourClock: true) { Mode = MaterialTimePickerDisplayMode.Input };
    private MaterialTimePickerState ActiveState => Use24Hour ? _state24 : _state12;

    private readonly MaterialTimePickerState _scroll12 = new(new TimeOnly(9, 30), use24HourClock: false)
    {
        Mode = MaterialTimePickerDisplayMode.Scroll,
    };


    private void SetHourFormat(bool use24Hour)
    {
        if (Use24Hour == use24Hour)
            return;

        MaterialTimePickerState current = ActiveState;
        MaterialTimePickerState next = use24Hour ? _state24 : _state12;
        next.SetTime(current.Time);
        next.Mode = current.Mode;
        next.Segment = current.Segment;
        Use24Hour = use24Hour;
    }

    private void OpenDialog()
    {
        WindowHost host = WindowHost.Current ?? throw new InvalidOperationException("The time picker needs an active window.");
        MaterialUI.TimePickerDialog(host, ActiveState,
            value => Result = "Confirmed: " + value.ToString("t", _culture),
            () => Result = "Cancelled");
    }

    protected override Node Build() => Sections(
        Example("Clock and keyboard input", Column(
            Row(
                MaterialUI.FilledTonalToggleButton("12 hour", () => !Use24Hour, value => SetHourFormat(!value)),
                MaterialUI.FilledTonalToggleButton("24 hour", () => Use24Hour, value => SetHourFormat(value)))
                .Gap(8).AlignItems(Align.Center),
            Show(() => Use24Hour,
                () => MaterialUI.TimePicker(_state24).AlignSelf(Align.Center).TestId("time-picker-inline"),
                () => MaterialUI.TimePicker(_state12).AlignSelf(Align.Center).TestId("time-picker-inline")),
            Text(() => "Selected: " + ActiveState.Time.ToString("t", _culture)).TextStyle(MaterialTypography.BodyLarge))
            .Gap(12).AlignItems(Align.Start)),
        Example("The scrolling wheel", Column(
            Text("Material 3's third form: two wheels, hours and minutes, that snap to the option under the line and turn past "
                    + "their last option into their first.").Wrap().Foreground(MaterialColors.OnSurfaceVariant),
            MaterialUI.TimePicker(_scroll12).AlignSelf(Align.Center).TestId("time-picker-scroll"),
            Text(() => "Wheel: " + _scroll12.Time.ToString("t", _culture)).TextStyle(MaterialTypography.BodyLarge))
            .Gap(12).AlignItems(Align.Start)),
        Example("Confirm or cancel a dialog draft", Column(
            MaterialUI.FilledTonalButton("Open time picker dialog", OpenDialog, Icons.Schedule),
            Text(() => Result).TestId("time-picker-result"))
            .Gap(12).AlignItems(Align.Start)));
}
