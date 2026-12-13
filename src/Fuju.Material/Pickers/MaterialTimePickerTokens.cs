using Fuju.Animation;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 TimePicker roles and geometry transcribed from TimePickerTokens.kt.</summary>
public static class MaterialTimePickerTokens
{
    // Source: androidx.compose.material3 1.5.0, commit 919e948eaa351c590e7e6fc89d4014fad7a6e78c,
    // tokens/TimePickerTokens.kt and TimePicker.kt. Clock dial size 256, selected selector 48, track 2, center 8.
    /// <summary>Clock dial diameter in logical pixels.</summary>
    public const float DialSize = 256;
    /// <summary>Selected dial handle diameter in logical pixels.</summary>
    public const float SelectorSize = 48;
    /// <summary>Dial selector line width in logical pixels.</summary>
    public const float SelectorTrackWidth = 2;
    /// <summary>Dial selector centre diameter in logical pixels.</summary>
    public const float SelectorCenterSize = 8;
    /// <summary>Time segment width in logical pixels.</summary>
    public const float TimeSegmentWidth = 96;
    /// <summary>Time segment height in logical pixels.</summary>
    public const float TimeSegmentHeight = 80;
    /// <summary>Input time field height from TimeInputTokens.kt.</summary>
    public const float TimeInputFieldHeight = 72;
    /// <summary>Input field separator width from TimePicker.kt.</summary>
    public const float DisplaySeparatorWidth = 24;
    /// <summary>A time scroll picker's field width: TimeScrollImpl sizes each ScrollField 100 dp wide.</summary>
    public const float ScrollFieldWidth = 100;
    /// <summary>A time scroll picker's field height beside its toggle column: UncontainedTimeFieldHeight in TimePicker.kt.</summary>
    public const float ScrollFieldHeight = 136;
    /// <summary>
    /// A time scroll picker's option height beside its toggle column: UncontainedScrollFieldItemHeight in TimePicker.kt, 8 dp
    /// more than the default so that the 16 dp taller field cuts its neighbours off as the default field does.
    /// </summary>
    public const float ScrollFieldItemHeight = 60;
    /// <summary>A time scroll picker's separator width: VibrantSeparatorWidth in TimePicker.kt.</summary>
    public const float ScrollSeparatorWidth = 16;
    /// <summary>
    /// A time scroll picker's field height with no toggle column beside it, as in the dialog: VibrantTimeFieldHeight in
    /// TimePicker.kt. Its options are ScrollFieldDefaults.ItemHeight, 52, tall.
    /// </summary>
    public const float ScrollFieldContainedHeight = 120;
    /// <summary>A time scroll picker's option height with no toggle column beside it: ScrollFieldDefaults.ItemHeight.</summary>
    public const float ScrollFieldContainedItemHeight = 52;
    /// <summary>A time scroll picker's period pair width: VibrantPeriodToggleWidth in TimePicker.kt.</summary>
    public const float ScrollPeriodWidth = 56;
    /// <summary>A time scroll picker's period pair height: VibrantPeriodToggleHeight in TimePicker.kt.</summary>
    public const float ScrollPeriodHeight = 120;
    /// <summary>
    /// The gap between a time scroll picker's period items, and between the wheels and the pair: VibrantPeriodTogglePadding
    /// in TimePicker.kt.
    /// </summary>
    public const float ScrollPeriodGap = 8;
    /// <summary>Period choice interactive target height required by Time pickers accessibility.</summary>
    public const float PeriodHitTargetHeight = 48;
    /// <summary>Input period selector's outer interactive height for two disjoint minimum targets.</summary>
    public const float PeriodInputHeight = 100;
    /// <summary>Input period selector visual height from TimeInputTokens.kt.</summary>
    public const float PeriodInputVisualHeight = 72;
    /// <summary>Updated AM/PM toggle item spacing from TimePicker.kt.</summary>
    public const float PeriodToggleGap = 4;
    /// <summary>Vertical AM/PM selector width in logical pixels.</summary>
    public const float PeriodWidth = 52;
    /// <summary>Vertical AM/PM selector outer interactive height for two disjoint minimum targets.</summary>
    public const float PeriodHeight = 100;
    /// <summary>Vertical AM/PM selector visual height from TimePickerTokens.kt.</summary>
    public const float PeriodVisualHeight = 80;
    /// <summary>Horizontal AM/PM selector width in logical pixels.</summary>
    public const float PeriodHorizontalWidth = 216;
    /// <summary>Horizontal AM/PM selector height in logical pixels.</summary>
    public const float PeriodHorizontalHeight = 38;
    // Source: TimePicker.kt, OuterCircleToSizeRatio, 101.dp / ClockDialContainerSize: CircularLayout puts each label's
    // centre, and selectorPos the handle's, that far from the dial's centre.
    /// <summary>Outer clock label radius in logical pixels.</summary>
    public const float DialLabelRadius = 101;

    // Source: TimePicker.kt, InnerCircleToSizeRatio, 69.dp / ClockDialContainerSize.
    /// <summary>Inner 24-hour label radius in logical pixels.</summary>
    public const float DialInnerRadius = 69;

    // Source: TimePicker.kt, MaxDistance.
    /// <summary>How near the dial's centre a pointer chooses the inner ring of a 24-hour dial, in logical pixels.</summary>
    public const float DialInnerMaxDistance = 74;
    /// <summary>Clock/input crossfade timing from Material motion.</summary>
    // Ours: the pinned Compose Crossfade resolves DefaultEffects through an effects spring. Fuju's Show enter/exit
    // contract is duration based, so use the matching standard decelerate/accelerate opacity timing below.
    public static readonly MotionToken ModeTransition =
        MotionToken.Define(Animation.Motion.Milliseconds(250, MaterialMotion.StandardDecelerate)); // Source: TimePicker.kt Crossfade.
    /// <summary>Compose Crossfade enter timing approximation (DefaultEffects).</summary>
    public static readonly Animation.Motion ModeTransitionEnter =
        Animation.Motion.Milliseconds(250, MaterialMotion.StandardDecelerate); // Source: pinned TimePicker.kt Crossfade; duration approximation of DefaultEffects.
    /// <summary>Compose Crossfade exit timing approximation (FastEffects).</summary>
    public static readonly Animation.Motion ModeTransitionExit =
        Animation.Motion.Milliseconds(167, MaterialMotion.StandardAccelerate); // Source: pinned TimePicker.kt Crossfade; duration approximation of FastEffects.
    /// <summary>Clock dial surface role.</summary>
    public static readonly ColorToken Dial = ColorToken.DefineAlias(MaterialColors.SurfaceContainerHighest, HighContrastRole.ButtonFace);
    /// <summary>Selected indicator role.</summary>
    public static readonly ColorToken Selected = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.Highlight);
    /// <summary>Text on the selected indicator.</summary>
    public static readonly ColorToken SelectedText = ColorToken.DefineAlias(MaterialColors.OnPrimary, HighContrastRole.HighlightText);
    /// <summary>Unselected dial label role.</summary>
    public static readonly ColorToken UnselectedText = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.WindowText);
    /// <summary>Selected hour and minute segment background role.</summary>
    public static readonly ColorToken SegmentSelected = ColorToken.DefineAlias(MaterialColors.PrimaryContainer, HighContrastRole.Highlight);
    /// <summary>Selected hour and minute segment foreground role.</summary>
    public static readonly ColorToken SegmentSelectedText = ColorToken.DefineAlias(MaterialColors.OnPrimaryContainer, HighContrastRole.HighlightText);
    /// <summary>Selected AM/PM background role.</summary>
    public static readonly ColorToken PeriodSelected = ColorToken.DefineAlias(MaterialColors.PrimaryContainer, HighContrastRole.Highlight);
    /// <summary>Selected AM/PM foreground role.</summary>
    public static readonly ColorToken PeriodSelectedText = ColorToken.DefineAlias(MaterialColors.OnPrimaryContainer, HighContrastRole.HighlightText);
    /// <summary>Unselected AM/PM background role for the updated timepicker toggle.</summary>
    public static readonly ColorToken PeriodUnselected = ColorToken.DefineAlias(MaterialColors.SurfaceContainerLowest, HighContrastRole.ButtonFace);
    /// <summary>Unselected AM/PM text role for the updated timepicker toggle.</summary>
    public static readonly ColorToken PeriodUnselectedText = ColorToken.DefineAlias(MaterialColors.OnSurfaceVariant, HighContrastRole.WindowText);
    /// <summary>Time picker container role.</summary>
    public static readonly ColorToken Surface = ColorToken.DefineAlias(MaterialColors.SurfaceContainerHigh, HighContrastRole.Window);
}
