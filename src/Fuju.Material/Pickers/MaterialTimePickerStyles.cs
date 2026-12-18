using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;

namespace Fuju.Material;

/// <summary>Lazy shared styles for Material time selection.</summary>
public static class MaterialTimePickerStyles
{
    private static Style? s_dial, s_dialLabel, s_dialLabelSelected, s_segment, s_unselectedSegment;
    private static Style? s_period, s_selectedPeriod, s_periodInput, s_periodInputSelected;
    private static readonly Style?[] s_input = new Style?[8];

    /// <summary>256 dp high-contrast aware clock face.</summary>
    public static Style Dial => s_dial ??= Freeze(new Style()
        .Background(MaterialTimePickerTokens.Dial)
        .CornerRadius(MaterialCorners.Full));

    /// <summary>A dial number the hand is not on, in the clock dial's unselected label role.</summary>
    public static Style DialLabel => s_dialLabel ??= Freeze(new Style()
        .Foreground(MaterialTimePickerTokens.UnselectedText));

    /// <summary>The dial number the hand is on, drawn on the primary handle (TimePickerTokens.ClockDialSelectedLabelTextColor).</summary>
    public static Style DialLabelSelected => s_dialLabelSelected ??= Freeze(new Style()
        .Foreground(MaterialTimePickerTokens.SelectedText));

    /// <summary>80 dp time segment selected with the primary container.</summary>
    public static Style Segment => s_segment ??= Freeze(new Style()
        .Background(MaterialTimePickerTokens.SegmentSelected)
        .Foreground(MaterialTimePickerTokens.SegmentSelectedText)
        .CornerRadius(MaterialCorners.Small));

    /// <summary>Unselected hour/minute selector surface.</summary>
    public static Style UnselectedSegment => s_unselectedSegment ??= Freeze(new Style()
        .Background(MaterialTimePickerTokens.Dial)
        .Foreground(MaterialTimePickerTokens.UnselectedText)
        .CornerRadius(MaterialCorners.Small));

    /// <summary>Unselected AM/PM selector.</summary>
    public static Style UnselectedPeriod => Period(false, 19);

    /// <summary>Selected AM/PM selector.</summary>
    public static Style SelectedPeriod => Period(true, 19);

    /// <summary>
    /// The AM/PM selector's resting or selected style. TimePicker.kt's period toggle is two ToggleButtons whose shape
    /// morphs on MotionSchemeKeyTokens.FastSpatial between the unselected circle — half the pill's height — and the
    /// checked 12 dp rounded corner; the colours themselves swap at once, as its colours carry no animation.
    /// </summary>
    public static Style Period(bool selected, float unselectedRadius) => (selected, unselectedRadius == 17) switch
    {
        (true, true) => s_periodInputSelected ??= BuildPeriod(true, unselectedRadius),
        (false, true) => s_periodInput ??= BuildPeriod(false, unselectedRadius),
        (true, false) => s_selectedPeriod ??= BuildPeriod(true, unselectedRadius == 17 ? unselectedRadius : 19),
        _ => s_period ??= BuildPeriod(false, unselectedRadius == 17 ? unselectedRadius : 19),
    };

    /// <summary>
    /// A time field's container: TimeSelector's for the field that is not selected, and the outlined text field's for the
    /// one that is, from TimeInputDefaults.colors. The outline is Outline, 2 pixels while focused and 1 otherwise; out of
    /// range, the container is ErrorContainer and the outline Error.
    /// </summary>
    public static Style InputField(bool isValid, bool isSelected, bool isFocused)
    {
        int key = (isValid ? 1 : 0) | (isSelected ? 2 : 0) | (isFocused ? 4 : 0);
        return s_input[key] ??= Freeze(BuildInputField(isValid, isSelected, isFocused));
    }

    private static Style BuildInputField(bool isValid, bool isSelected, bool isFocused)
    {
        var style = new Style().CornerRadius(MaterialCorners.Small);
        if (!isSelected)
            return isValid
                ? style.Background(MaterialColors.SurfaceContainerHighest).Foreground(MaterialColors.OnSurface)
                : style.Background(MaterialColors.ErrorContainer).Foreground(MaterialColors.OnErrorContainer);
        ColorToken container = !isValid ? MaterialColors.ErrorContainer
            : isFocused ? MaterialTimePickerTokens.SegmentSelected : MaterialColors.SurfaceContainerHighest;
        return style.Background(container)
            .Foreground(isValid ? MaterialTimePickerTokens.SegmentSelectedText : MaterialColors.Error)
            .BorderWidth(isFocused ? 2 : 1)
            .BorderColor(isValid ? MaterialColors.Outline : MaterialColors.Error);
    }

    private static Style BuildPeriod(bool selected, float unselectedRadius) => Freeze(new Style()
        .Background(selected ? MaterialTimePickerTokens.PeriodSelected : MaterialTimePickerTokens.PeriodUnselected)
        .Foreground(selected ? MaterialTimePickerTokens.PeriodSelectedText : MaterialTimePickerTokens.PeriodUnselectedText)
        .CornerRadius(selected ? 12f : unselectedRadius)
        .Transition(StyleProperties.CornerRadii, MaterialMotionTokens.SpatialFast));
}
