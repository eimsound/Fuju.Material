using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Time input mode presented by <see cref="MaterialTimePickerNode"/>.</summary>
public enum MaterialTimePickerDisplayMode : byte
{
    /// <summary>Displays the clock dial, which is TimePicker.kt's <c>Picker</c> mode.</summary>
    Picker,
    /// <summary>Displays validated hour and minute text fields.</summary>
    Input,

    /// <summary>Displays two scrolling wheels, one for hours and one for minutes, as TimeScroll does.</summary>
    Scroll
}
/// <summary>The active clock hand.</summary>
public enum MaterialTimePickerPart : byte
{
    /// <summary>The hour hand or field.</summary>
    Hour,
    /// <summary>The minute hand or field.</summary>
    Minute
}

/// <summary>Material 3 clock dial and validated keyboard time entry.</summary>
public static class MaterialTimePicker
{
    /// <summary>Creates a picker backed by caller-owned observable state.</summary>
    public static MaterialTimePickerNode Create(MaterialTimePickerState state, string accessibleName = "Select time") => new(state, accessibleName);
    /// <summary>Creates a picker backed by caller-owned time getter and setter.</summary>
    public static MaterialTimePickerNode Create(Func<TimeOnly> time, Action<TimeOnly> setTime, bool use24HourClock = false, CultureInfo? culture = null, DateTimeFormatInfo? timeFormat = null, string accessibleName = "Select time")
    {
        ArgumentNullException.ThrowIfNull(time); ArgumentNullException.ThrowIfNull(setTime);
        CultureInfo resolvedCulture = culture ?? CultureInfo.CurrentCulture;
        return new MaterialTimePickerNode(time, setTime, use24HourClock, resolvedCulture, timeFormat ?? resolvedCulture.DateTimeFormat, accessibleName);
    }
}

/// <summary>A Material time picker control with dial, text mode, keyboard and pointer support.</summary>
public sealed class MaterialTimePickerNode : Layout
{
    private readonly Func<TimeOnly> _get;
    private readonly Action<TimeOnly> _set;
    private readonly bool _24;
    private readonly CultureInfo _culture;
    private readonly DateTimeFormatInfo _timeFormat;
    private readonly MaterialTimePickerState? _state;
    private readonly Signal<byte> _segment = new(0);
    private readonly Signal<byte> _mode = new(0);
    private readonly Layout _face;
    private readonly MaterialTimePickerDial _dial;
    private readonly TextNode[] _labels = new TextNode[24];
    private readonly int[] _values = new int[24];
    private readonly CanvasNode _selector;
    private readonly Node _hour;
    private readonly Node _minute;
    private readonly TextNode _hourText;
    private readonly TextNode _minuteText;
    private readonly TextEditorNode _hourField;
    private readonly TextEditorNode _minuteField;
    private readonly MaterialTimePickerCenteredEditor _hourInputFrame;
    private readonly MaterialTimePickerCenteredEditor _minuteInputFrame;
    private readonly Signal<string> _hourDraft;
    private readonly Signal<string> _minuteDraft;
    private readonly Signal<bool> _inputValid = new(true);
    private MaterialScrollFieldState? _hourScroll;
    private MaterialScrollFieldNode? _hourScrollField;
    private MaterialScrollFieldNode? _minuteScrollField;
    private MaterialScrollFieldState? _minuteScroll;
    private bool _syncingScroll;

    internal MaterialTimePickerNode(MaterialTimePickerState state, string name)
        : this(() => state.Time, time => state.Time = time, state.Use24HourClock, state.Culture, state.TimeFormat, name, state)
    {
    }

    internal MaterialTimePickerNode(Func<TimeOnly> get, Action<TimeOnly> set, bool use24, CultureInfo culture, DateTimeFormatInfo timeFormat, string name, MaterialTimePickerState? state = null)
    {
        _get = get;
        _set = set;
        _24 = use24;
        _culture = culture;
        _timeFormat = (DateTimeFormatInfo)timeFormat.Clone();
        _state = state;
        _hourText=Text(() => HourString()).FontSize(48).MaxLines(1);
        _minuteText=Text(() => FormatDigits(_get().Minute, 2)).FontSize(48).MaxLines(1);
        _hour=BuildSegment(_hourText, MaterialTimePickerPart.Hour, "Hour");
        _minute=BuildSegment(_minuteText, MaterialTimePickerPart.Minute, "Minute");
        _selector=Canvas(c=>PaintSelector(c));
        for(int i=0;i<24;i++)
        {
            int value=i;
            _values[i]=value;
            _labels[i]=Text(()=>DialLabel(value)).FontSize(14).MaxLines(1)
                .Visible(() => value < 12 || (_24 && Segment == MaterialTimePickerPart.Hour))
                .Style(() => IsDialLabelSelected(value) ? MaterialTimePickerStyles.DialLabelSelected : MaterialTimePickerStyles.DialLabel);
            _labels[i].Clickable(()=>SelectValue(value)).AccessibleName(LabelFor(value));
        }
        _dial=new MaterialTimePickerDial(_selector,_labels,_values,()=>_24,_get,()=> (int)Segment,SelectValue);
        _face=_dial.Style(MaterialTimePickerStyles.Dial);
        _hourDraft=new(_state?.HourText ?? HourString());
        _minuteDraft=new(_state?.MinuteText ?? FormatDigits(_get().Minute, 2));
        TextNode hourMetric = Text(() => _hourDraft.Value).TextStyle(MaterialTypography.DisplayMedium).MaxLines(1)
            .Foreground(Color.Transparent).AccessibilityHidden().TestId("time-picker-hour-metric");
        TextNode minuteMetric = Text(() => _minuteDraft.Value).TextStyle(MaterialTypography.DisplayMedium).MaxLines(1)
            .Foreground(Color.Transparent).AccessibilityHidden().TestId("time-picker-minute-metric");
        var hourTextWidth = new Signal<float>(0);
        var minuteTextWidth = new Signal<float>(0);
        _hourField = TextField(() => _hourDraft.Value, OnHourInput).AccessibleName("Hour").MaxLength(2).ClearButton(false)
            .TextStyle(MaterialTypography.DisplayMedium)
            .Width(Material3TimePickerTokens.TimeSegmentWidth).Height(Material3TimePickerTokens.TimeInputFieldHeight);
        _minuteField = TextField(() => _minuteDraft.Value, OnMinuteInput).AccessibleName("Minute").MaxLength(2).ClearButton(false)
            .TextStyle(MaterialTypography.DisplayMedium)
            .Width(Material3TimePickerTokens.TimeSegmentWidth).Height(Material3TimePickerTokens.TimeInputFieldHeight);
        _hourField.Padding(() => CenterTextInsets(hourTextWidth.Value))
            .Background(Color.Transparent).Border(0, Color.Transparent)
            .Hover(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .Hover(static s => s.Background(Color.Transparent))
            .Focused(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .Focused(static s => s.Background(Color.Transparent))
            .FocusVisible(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .FocusVisible(static s => s.Background(Color.Transparent));
        _minuteField.Padding(() => CenterTextInsets(minuteTextWidth.Value))
            .Background(Color.Transparent).Border(0, Color.Transparent)
            .Hover(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .Hover(static s => s.Background(Color.Transparent))
            .Focused(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .Focused(static s => s.Background(Color.Transparent))
            .FocusVisible(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .FocusVisible(static s => s.Background(Color.Transparent));
        _hourInputFrame = new MaterialTimePickerCenteredEditor(_hourField, hourMetric, hourTextWidth);
        _minuteInputFrame = new MaterialTimePickerCenteredEditor(_minuteField, minuteMetric, minuteTextWidth);
        _hourField.OnFocusChanged(_ => UpdateInputAppearance());
        _minuteField.OnFocusChanged(_ => UpdateInputAppearance());
        UpdateInputAppearance();
        Node header = new MaterialTimePickerClockHeaderLayout(_hour, _minute, _24 ? null : BuildPeriodToggle());
        Node clockToggle = BuildModeToggle(MaterialTimePickerDisplayMode.Input);
        // Text input switches back to the dial and on to the wheels, which is the pair ScrollDisplayModeToggle serves.
        Node inputToggle = Row(BuildModeToggle(MaterialTimePickerDisplayMode.Picker),
            BuildScrollToggle(MaterialTimePickerDisplayMode.Scroll)).Gap(4).AlignItems(Align.Center);
        var clock = new MaterialTimePickerAdaptiveLayout(header, _face, clockToggle);
        Node inputRow = new MaterialTimePickerInputLayout(
                _hourInputFrame,
                Text(":").TestId("time-picker-input-separator").TextStyle(MaterialTypography.DisplayLarge).TextAlign(TextAlignment.Center)
                    .Width(Material3TimePickerTokens.DisplaySeparatorWidth).Height(Material3TimePickerTokens.TimeInputFieldHeight),
                _minuteInputFrame, _24 ? null : BuildPeriodToggle(input: true), inputToggle);
        TextNode inputError = Text(() => InputErrorText()).MaxLines(2).TextStyle(MaterialTypography.BodySmall)
            .Foreground(MaterialColors.Error).Visible(() => !IsInputValid).Semantics(s => s.LiveRegion(LiveRegion.Polite, atomic: true))
            .AccessibleName(() => InputErrorText()).TestId("time-picker-input-error").Width(280);
        Node input = Column(inputRow, inputError).AlignItems(Align.Center)
            .Enter(static s => s.Opacity(0), Material3TimePickerTokens.ModeTransition)
            .EnterTiming(StyleProperties.Opacity, Material3TimePickerTokens.ModeTransitionEnter)
            .Exit(static s => s.Opacity(0), Material3TimePickerTokens.ModeTransition)
            .ExitTiming(StyleProperties.Opacity, Material3TimePickerTokens.ModeTransitionExit);
        Node clockBranch = clock.Enter(static s => s.Opacity(0), Material3TimePickerTokens.ModeTransition)
            .EnterTiming(StyleProperties.Opacity, Material3TimePickerTokens.ModeTransitionEnter)
            .Exit(static s => s.Opacity(0), Material3TimePickerTokens.ModeTransition)
            .ExitTiming(StyleProperties.Opacity, Material3TimePickerTokens.ModeTransitionExit);
        Node scrollBranch = BuildScrollBranch();
        // One branch at a time, each shown by its own condition: a branch that was swapped out and back keeps its nodes,
        // which a single Show with three arms cannot promise.
        AddChild(Stack(
                Show(() => Mode == MaterialTimePickerDisplayMode.Picker, () => clockBranch, static () => Spacer().Width(0).Height(0)),
                Show(() => Mode == MaterialTimePickerDisplayMode.Input, () => input, static () => Spacer().Width(0).Height(0)),
                Show(() => Mode == MaterialTimePickerDisplayMode.Scroll, () => scrollBranch, static () => Spacer().Width(0).Height(0)))
            .AlignItems(Align.Center));
        this.Role(SemanticRole.Group).AccessibleName(name).Focusable().TabStop(true).OnControlKeyDown(OnKey);
        Binding<TimeOnly>.Start(this, get, static (n,_)=>((MaterialTimePickerNode)n).Refresh());
        if (state is not null)
        {
            Binding<int>.Start(this, () => (int)state.Mode, static (n, value) => ((MaterialTimePickerNode)n).OnBoundMode(value));
            Binding<int>.Start(this, () => (int)state.Segment, static (n, value) => ((MaterialTimePickerNode)n).OnBoundSegment(value));
        }
    }
    /// <summary>The current value in canonical 24-hour form.</summary>
    public TimeOnly Time => _get();
    /// <summary>Clock face node, for layout inspection or direct pointer automation.</summary>
    public Node ClockFace => _face;
    /// <summary>Hour editor, exposed for automation and focus integration.</summary>
    public TextEditorNode HourInput => _hourField;
    /// <summary>Minute editor, exposed for automation and focus integration.</summary>
    public TextEditorNode MinuteInput => _minuteField;
    /// <summary>Whether keyboard input currently parses to an in-range hour and minute.</summary>
    public bool IsInputValid => _state?.IsInputValid ?? _inputValid.Value;
    /// <summary>Currently selected hand.</summary>
    public MaterialTimePickerPart Segment
    {
        get => _state?.Segment ?? (MaterialTimePickerPart)_segment.Value;
        set
        {
            if (_state is not null)
                _state.Segment = value;
            _segment.Value = (byte)value;
            Refresh();
        }
    }
    /// <summary>Clock or text input mode.</summary>
    public MaterialTimePickerDisplayMode Mode
    {
        get => _state?.Mode ?? (MaterialTimePickerDisplayMode)_mode.Value;
        set
        {
            if (Mode == value) return;
            if (_state is not null) _state.Mode = value;
            _mode.Value = (byte)value;
            Refresh();
            FocusModeEntryAfterSwitch(value);
        }
    }
    /// <summary>Changes canonical time and synchronizes both editable fields.</summary>
    public void SetTime(TimeOnly value)
    {
        _set(value);
        _hourDraft.Value = FormatHour(value);
        _minuteDraft.Value = FormatDigits(value.Minute, 2);
        _inputValid.Value = true;
        Refresh();
    }
    /// <summary>Toggles between dial and keyboard entry, moving focus to the new mode's first control.</summary>
    public void ToggleMode() => Mode = Mode == MaterialTimePickerDisplayMode.Picker
        ? MaterialTimePickerDisplayMode.Input
        : MaterialTimePickerDisplayMode.Picker;
    internal bool FocusInitialControl() => FocusModeEntry(Mode);
    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children,Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? MathF.Min(constraints.MaxWidth, 640) : 384;
        float height = constraints.HasBoundedHeight ? MathF.Min(constraints.MaxHeight, 416) : 416;
        Size size = constraints.Constrain(new Size(width, height));
        LayoutChild content = children[0];
        content.Measure(Constraints.Loose(size));
        content.Place(MathF.Max(0, (size.Width - content.Size.Width) / 2), MathF.Max(0, (size.Height - content.Size.Height) / 2));
        return size;
    }
    private string HourString() => _state?.HourText ?? FormatHour(_get());
    private string FormatHour(TimeOnly time)
    {
        int hour = _24 ? time.Hour : time.Hour % 12 == 0 ? 12 : time.Hour % 12;
        return FormatDigits(hour, _24 ? 2 : 1);
    }

    private string FormatDigits(int value, int digits) =>
        MaterialTimePickerState.FormatWithDigits(value, digits, _culture.NumberFormat.NativeDigits);
    private static Insets CenterTextInsets(float textWidth)
    {
        float inset = MathF.Max(0, (Material3TimePickerTokens.TimeSegmentWidth - textWidth) / 2);
        return new Insets(inset, 0, inset, 0);
    }
    private bool IsHourInputValid() =>
        MaterialTimePickerState.TryParseDigits(_hourDraft.Value, out int hour)
        && hour >= (_24 ? 0 : 1)
        && hour <= (_24 ? 23 : 12);

    private bool IsMinuteInputValid() =>
        MaterialTimePickerState.TryParseDigits(_minuteDraft.Value, out int minute) && minute is >= 0 and <= 59;

    private string InputErrorText()
    {
        if (!IsHourInputValid()) return $"Enter an hour from {(_24 ? "0–23" : "1–12")}.";
        if (!IsMinuteInputValid()) return "Enter minutes from 0–59.";
        return string.Empty;
    }

    private void UpdateInputAppearance()
    {
        _hourInputFrame?.Style(MaterialTimePickerStyles.InputField(IsHourInputValid(), _hourField.IsFocused));
        ApplyInputAppearance(_hourField, IsHourInputValid());
        _minuteInputFrame?.Style(MaterialTimePickerStyles.InputField(IsMinuteInputValid(), _minuteField.IsFocused));
        ApplyInputAppearance(_minuteField, IsMinuteInputValid());
    }

    private static void ApplyInputAppearance(TextEditorNode field, bool valid)
    {
        bool focused = field.IsFocused;
        ColorToken foreground = !valid ? MaterialColors.Error : focused ? MaterialColors.OnPrimaryContainer : MaterialColors.OnSurface;
        field.Foreground(foreground).Background(Color.Transparent).Border(0, Color.Transparent);
    }
    private Node BuildPeriodToggle(bool input = false, bool scroll = false)
    {
        string am = AmDesignator, pm = PmDesignator;
        float visualHeight = input ? Material3TimePickerTokens.PeriodInputVisualHeight : Material3TimePickerTokens.PeriodVisualHeight;
        float itemHeight = (visualHeight - Material3TimePickerTokens.PeriodToggleGap) / 2;
        // TimePicker.kt: each period is a ToggleButton — the picker's own roles on the shared toggle shell, so the pill
        // gets the package's press indication, focus ring and shape morph. Its container sits against the gap the pair
        // shares, which keeps the visible group at the token's 72 or 80 pixels.
        var look = new MaterialToggleButtonLook(
            Material3TimePickerTokens.PeriodUnselected, Material3TimePickerTokens.PeriodUnselectedText,
            Material3TimePickerTokens.PeriodSelected, Material3TimePickerTokens.PeriodSelectedText,
            uncheckedCorner: itemHeight / 2,
            checkedCorner: 12,     // Source: TimePicker.kt, the updated toggle's RoundedCornerShape(12.dp).
            pressedCorner: 12);
        string suffix = input ? "input" : "clock";

        Node Period(bool morning, string label) => MaterialToggleButton.Create(
                Stack(Text(label).TextStyle(() => (morning ? _get().Hour < 12 : _get().Hour >= 12)
                        ? MaterialTypography.TitleMediumEmphasized : MaterialTypography.TitleMedium))
                    .AlignItems(Align.Center).Width(Material3TimePickerTokens.PeriodWidth).Height(itemHeight)
                    .TestId($"time-picker-period-{suffix}-visual-{(morning ? "am" : "pm")}"),
                () => morning ? _get().Hour < 12 : _get().Hour >= 12,
                _ => SetPeriod(!morning),
                name: label,
                height: itemHeight,
                look: look,
                role: SemanticRole.RadioButton,
                visualAlignment: morning ? Align.End : Align.Start)
            .TestId($"time-picker-period-{suffix}-{(morning ? "am" : "pm")}")
            .OnControlKeyDown(OnPeriodKeyDown);

        return Column(Period(true, am), Period(false, pm)).Gap(Material3TimePickerTokens.PeriodToggleGap)
            .Width(Material3TimePickerTokens.PeriodWidth)
            .Height(input ? Material3TimePickerTokens.PeriodInputHeight : Material3TimePickerTokens.PeriodHeight);
    }

    /// <summary>
    /// The scrolling form: two wheels, hours on the left and minutes on the right, with the period beside them on a 12-hour
    /// clock — TimeScroll's layout. The wheels and the clock read and write the same time, so switching forms keeps it.
    /// </summary>
    private Node BuildScrollBranch()
    {
        _hourScroll = new MaterialScrollFieldState(_24 ? 24 : 12, HourWheelIndex(_get()));
        _minuteScroll = new MaterialScrollFieldState(60, _get().Minute);
        _hourScroll.SelectedChanged += index =>
        {
            if (_syncingScroll)
                return;
            CommitWheelTime(index, _minuteScroll!.SelectedIndex);
        };
        _minuteScroll.SelectedChanged += index =>
        {
            if (_syncingScroll)
                return;
            CommitWheelTime(_hourScroll!.SelectedIndex, index);
        };
        MaterialScrollFieldNode hours = _hourScrollField = MaterialScrollFieldNode.Create(_hourScroll, HourWheelLabel, "Hour")
            .Width(Material3TimePickerTokens.TimeSegmentWidth).TestId("time-picker-scroll-hour");
        MaterialScrollFieldNode minutes = _minuteScrollField =
            MaterialScrollFieldNode.Create(_minuteScroll, index => FormatDigits(index, 2), "Minute")
            .Width(Material3TimePickerTokens.TimeSegmentWidth).TestId("time-picker-scroll-minute");
        Node body = Row(hours,
                Stack(Text(":").TextStyle(MaterialTypography.DisplayLarge).TextAlign(TextAlignment.Center))
                    .Width(Material3TimePickerTokens.DisplaySeparatorWidth)
                    .Height(MaterialScrollFieldNode.ItemHeight * MaterialScrollFieldNode.VisibleOptions)
                    .AlignItems(Align.Center)
                    .TestId("time-picker-scroll-separator"),
                minutes, _24 ? Spacer().Width(0) : BuildPeriodToggle(scroll: true))
            .AlignItems(Align.Center);
        Node branch = Column(body, BuildScrollToggle(MaterialTimePickerDisplayMode.Input))
            .AlignItems(Align.Center)
            .Enter(static s => s.Opacity(0), Material3TimePickerTokens.ModeTransition)
            .EnterTiming(StyleProperties.Opacity, Material3TimePickerTokens.ModeTransitionEnter)
            .Exit(static s => s.Opacity(0), Material3TimePickerTokens.ModeTransition)
            .ExitTiming(StyleProperties.Opacity, Material3TimePickerTokens.ModeTransitionExit);
        SyncScrollFields();
        return branch;
    }

    /// <summary>
    /// Where an hour sits on its wheel: the hour itself on a 24-hour clock, and on a 12-hour clock the position TimeScrollImpl
    /// uses, where twelve is last rather than first.
    /// </summary>
    private int HourWheelIndex(TimeOnly time)
    {
        if (_24)
            return time.Hour;
        int hour = time.Hour % 12;
        return hour == 0 ? 11 : hour - 1;
    }

    private string HourWheelLabel(int index) =>
        _24 ? FormatDigits(index, 2) : FormatDigits(index + 1, 1);

    /// <summary>Writes a wheel pair back as the picker's time, keeping the period the wheels do not show.</summary>
    private void CommitWheelTime(int hourIndex, int minute)
    {
        int hour24 = _24 ? hourIndex : ((hourIndex + 1) % 12) + (_get().Hour >= 12 ? 12 : 0);
        SetTime(new TimeOnly(hour24, Math.Clamp(minute, 0, 59)));
    }

    /// <summary>
    /// Moves the wheels to the time the picker now holds, when a clock, a field or a caller changed it. A wheel that is away
    /// keeps the option it is asked for, so it comes back on that one rather than on where it was left.
    /// </summary>
    private void SyncScrollFields()
    {
        if (_hourScroll is null || _minuteScroll is null)
            return;
        TimeOnly time = _get();
        _syncingScroll = true;
        int hour = HourWheelIndex(time);
        if (!_hourScroll.IsScrollInProgress &&
            MathF.Abs(_hourScroll.TargetPosition - _hourScroll.TargetOf(hour)) > 0.001f)
        {
            _hourScroll.ScrollToOption(hour);
        }

        if (!_minuteScroll.IsScrollInProgress &&
            MathF.Abs(_minuteScroll.TargetPosition - _minuteScroll.TargetOf(time.Minute)) > 0.001f)
        {
            _minuteScroll.ScrollToOption(time.Minute);
        }

        _syncingScroll = false;
    }

    private Node BuildModeToggle(MaterialTimePickerDisplayMode targetMode)
    {
        bool toInput = targetMode == MaterialTimePickerDisplayMode.Input;
        string name = toInput ? "Switch to text input mode" : "Switch to clock mode";
        return MaterialIconButton.Standard(name, toInput ? MaterialTimePickerIcons.Keyboard : MaterialTimePickerIcons.Schedule,
                () => Mode = targetMode, MaterialIconButtonSize.Small)
            .TestId(toInput ? "time-picker-mode-toggle-input" : "time-picker-mode-toggle-picker");
    }

    /// <summary>
    /// TimePickerDialogDefaults.ScrollDisplayModeToggle: the keyboard while the wheels are shown, the swipe-vertical glyph while
    /// text input is — the pair Input and Scroll switch between.
    /// </summary>
    private Node BuildScrollToggle(MaterialTimePickerDisplayMode targetMode)
    {
        bool toInput = targetMode == MaterialTimePickerDisplayMode.Input;
        string name = toInput ? "Switch to text input mode" : "Switch to scroll mode";
        return MaterialIconButton.Standard(name, toInput ? MaterialTimePickerIcons.Keyboard : MaterialTimePickerIcons.SwipeVertical,
                () => Mode = targetMode, MaterialIconButtonSize.Small)
            .TestId(toInput ? "time-picker-scroll-toggle-input" : "time-picker-scroll-toggle");
    }
    /// <summary>
    /// Moves focus into the form the mode names. A control that is not in that form — or not in the tree at all — is left
    /// alone: focusing it starts an indication on a node nothing shows, and that indication's animation then runs for ever.
    /// </summary>
    private bool FocusModeEntry(MaterialTimePickerDisplayMode mode)
    {
        Node? entry = mode switch
        {
            MaterialTimePickerDisplayMode.Input => _hourField,
            MaterialTimePickerDisplayMode.Scroll => _hourScrollField,
            _ => _hour,
        };
        return entry is { IsMounted: true } && entry.Focus();
    }
    private void FocusModeEntryAfterSwitch(MaterialTimePickerDisplayMode mode)
    {
        if (!IsMounted || FocusModeEntry(mode))
            return;

        // Show mounts the new branch during layout; retry on the UI queue once that tree exists.
        WindowHost?.Clock.Add(new DeferredFocus(() =>
        {
            if (!IsMounted || Mode != mode)
                return false;
            return !FocusModeEntry(mode);
        }));
    }
    private void OnHourInput(string value)
    {
        _hourDraft.Value = FilterDigits(value);
        ValidateInput();
        int displayedHour = ParseInput(_hourDraft.Value);
        bool completeHour = _hourDraft.Value.Length == 2 && IsValidDisplayedHour(displayedHour);
        bool oneDigitTwelveHour = !_24 && _hourDraft.Value.Length == 1 && displayedHour is >= 2 and <= 9;
        if ((completeHour || oneDigitTwelveHour) && IsInputValid)
        {
            Segment = MaterialTimePickerPart.Minute;
            _minuteField.Focus();
        }
    }
    private void OnMinuteInput(string value)
    {
        _minuteDraft.Value = FilterDigits(value);
        ValidateInput();
    }
    private static string FilterDigits(string value)
    {
        var result = new System.Text.StringBuilder(value.Length);
        foreach (char c in value)
            if (char.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber) result.Append(c);
        return result.ToString();
    }
    private static int ParseInput(string text) => MaterialTimePickerState.TryParseDigits(text, out int value) ? value : -1;
    private bool IsValidDisplayedHour(int hour) => _24 ? hour is >= 0 and <= 23 : hour is >= 1 and <= 12;
    private string AmDesignator => string.IsNullOrWhiteSpace(_timeFormat.AMDesignator) ? "AM" : _timeFormat.AMDesignator;
    private string PmDesignator => string.IsNullOrWhiteSpace(_timeFormat.PMDesignator) ? "PM" : _timeFormat.PMDesignator;
    private string LabelFor(int v) => FormatDigits(_24 ? v : v % 12 == 0 ? 12 : v % 12, _24 ? 2 : 1);
    private string DialLabel(int v) => Segment == MaterialTimePickerPart.Minute ? FormatDigits(v % 12 * 5, 2) : LabelFor(v);

    /// <summary>
    /// Whether a dial label is the one the hand points at. TimePicker.kt draws that number in the selected label role,
    /// OnPrimary over the primary handle, and the rest in OnSurface.
    /// </summary>
    private bool IsDialLabelSelected(int value) => Segment == MaterialTimePickerPart.Hour
        ? value % 12 == _get().Hour % 12 && (!_24 || (value >= 12) == (_get().Hour >= 12))
        : value % 12 == _get().Minute / 5; // a minute label's index is its fifth, as the hand's own index is
    private void Select(MaterialTimePickerPart value) => Segment = value;

    private void SelectValue(int value)
    {
        if (Segment == MaterialTimePickerPart.Hour)
        {
            int hour = _24 ? value : (value % 12) + (_get().Hour >= 12 ? 12 : 0);
            SetTime(new TimeOnly(hour, _get().Minute));
            Segment = MaterialTimePickerPart.Minute;
            return;
        }

        SetTime(new TimeOnly(_get().Hour, (value % 12) * 5));
    }
    private void SetPeriod(bool pm)
    {
        int hour = _get().Hour % 12 + (pm ? 12 : 0);
        SetTime(new TimeOnly(hour, _get().Minute));
    }
    private void OnPeriodKeyDown(KeyEventArgs e)
    {
        if (!IsEffectivelyEnabled || e.Key.Named is not (NamedKey.ArrowUp or NamedKey.ArrowDown or NamedKey.ArrowLeft or NamedKey.ArrowRight))
            return;
        SetPeriod(e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowRight);
        e.Handled = true;
    }
    /// <summary>
    /// One of the clock's two selectable readouts: TimePicker.kt's TimeSelector is a Surface with its own container role,
    /// so it keeps the picker's styles and takes the package's shared ripple for its press indication and focus ring.
    /// </summary>
    private Node BuildSegment(TextNode text, MaterialTimePickerPart part, string name)
    {
        StackLayout visual = Stack(text).AlignItems(Align.Center).Width(96).Height(80)
            .Style(() => Segment == part ? MaterialTimePickerStyles.Segment : MaterialTimePickerStyles.UnselectedSegment);
        // The selector's Surface clips to its own shape; a Full clip would draw the state layer as a stadium over the
        // rounded container and read as a shadow.
        var ripple = new MaterialRipple(Material3TimePickerTokens.Selected, MaterialCorners.Small)
        {
            ContentColorSource = () => Segment == part ? Material3TimePickerTokens.SelectedText : Material3TimePickerTokens.UnselectedText,
        };
        return ripple.Wrap(visual).Clickable(() => Select(part)).AccessibleName(name).Role(SemanticRole.RadioButton)
            .TestId(part == MaterialTimePickerPart.Hour ? "time-picker-segment-hour" : "time-picker-segment-minute");
    }

    private void ValidateInput()
    {
        if (_state is not null)
        {
            _state.SetInput(_hourDraft.Value, _minuteDraft.Value);
            _inputValid.Value = _state.IsInputValid;
        }
        else
        {
            bool hourParsed = MaterialTimePickerState.TryParseDigits(_hourDraft.Value, out int hour);
            bool minuteParsed = MaterialTimePickerState.TryParseDigits(_minuteDraft.Value, out int minute);
            int minimumHour = _24 ? 0 : 1;
            int maximumHour = _24 ? 23 : 12;
            _inputValid.Value = hourParsed && minuteParsed && hour >= minimumHour && hour <= maximumHour
                && minute is >= 0 and <= 59;
            if (_inputValid.Value)
            {
                int canonicalHour = _24 ? hour : (hour % 12) + (_get().Hour >= 12 ? 12 : 0);
                _set(new TimeOnly(canonicalHour, minute));
            }
        }

        UpdateInputAppearance();
    }

    private void Refresh()
    {
        _dial.Retarget();
        SyncScrollFields();
        if (IsMounted)
        {
            InvalidateOwnLayout();
            InvalidatePaint();
            InvalidateSemantics();
        }
    }
    private void OnBoundMode(int value)
    {
        if (_mode.Value == value)
            return;
        _mode.Value = (byte)value;
        Refresh();
        // A wheel that was away could not animate to what the picker holds, so it takes that option as it comes back: laying it
        // out is what puts the numbers on it.
        if (value == (int)MaterialTimePickerDisplayMode.Scroll)
        {
            _hourScrollField?.Relayout();
            _minuteScrollField?.Relayout();
        }

        FocusModeEntryAfterSwitch((MaterialTimePickerDisplayMode)value);
    }
    private void OnBoundSegment(int value)
    {
        if (_segment.Value == value) return;
        _segment.Value = (byte)value;
        Refresh();
    }
    /// <inheritdoc/>
    protected override void DescribeSemantics(SemanticsBuilder semantics) =>
        semantics.Value(_get().ToString(_24 ? "HH:mm" : "h:mm tt", _culture));
    private void OnKey(KeyEventArgs e)
    {
        if(e.Target!=this||!IsEffectivelyEnabled)return;
        if(e.Key.Named is NamedKey.ArrowUp or NamedKey.ArrowRight){ Adjust(1);e.Handled=true; }
        else if(e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowLeft){ Adjust(-1);e.Handled=true; }
        else if(e.Key.Named==NamedKey.Tab&&Segment==MaterialTimePickerPart.Hour){Segment=MaterialTimePickerPart.Minute; e.Handled=true;}
        else if(e.Key.Named==NamedKey.Enter){ToggleMode();e.Handled=true;}
    }
    private void Adjust(int delta)
    {
        if(Segment==MaterialTimePickerPart.Hour) SetTime(_get().AddHours(delta));
        else SetTime(_get().AddMinutes(delta));
    }
    private void PaintSelector(CanvasContext c)
    {
        float cx = c.Size.Width / 2;
        float cy = c.Size.Height / 2;
        float index = _dial.HandIndex;
        float angle=index*MathF.PI/6-MathF.PI/2;
        float scale = c.Size.Width / Material3TimePickerTokens.DialSize;
        float r = _dial.HandRadius * scale;
        float x=cx+MathF.Cos(angle)*r,y=cy+MathF.Sin(angle)*r;
        Color selector = c.Resolve(Material3TimePickerTokens.Selected);
        c.DrawLine(new Point(cx, cy), new Point(x, y), selector, Material3TimePickerTokens.SelectorTrackWidth * scale);
        c.FillCircle(new Point(x, y), Material3TimePickerTokens.SelectorSize / 2 * scale, selector);
        c.FillCircle(new Point(cx, cy), Material3TimePickerTokens.SelectorCenterSize / 2 * scale, selector);
    }

    private sealed class DeferredFocus(Func<bool> retry) : IAnimator
    {
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion) => retry();
    }
}
