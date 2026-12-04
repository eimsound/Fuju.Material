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
    /// <summary>Displays an interactive clock dial.</summary>
    Clock,
    /// <summary>Displays validated hour and minute text fields.</summary>
    Input
}
/// <summary>The active clock hand.</summary>
public enum MaterialTimePickerPart : byte
{
    /// <summary>The hour hand or field.</summary>
    Hour,
    /// <summary>The minute hand or field.</summary>
    Minute
}

/// <summary>Observable, validated time state shared by the clock and keyboard presentations.</summary>
public sealed class MaterialTimePickerState
{
    private readonly Signal<TimeOnly> _time;
    private readonly Signal<int> _segment = new((int)MaterialTimePickerPart.Hour);
    private readonly Signal<int> _mode = new((int)MaterialTimePickerDisplayMode.Clock);
    private readonly Signal<string> _hourText, _minuteText;
    private readonly Signal<bool> _valid = new(true);

    /// <summary>Creates a state with a 24-hour or localized 12-hour display.</summary>
    public MaterialTimePickerState(TimeOnly initialTime = default, bool use24HourClock = false, CultureInfo? culture = null, DateTimeFormatInfo? timeFormat = null)
    {
        Use24HourClock = use24HourClock;
        Culture = culture ?? CultureInfo.CurrentCulture;
        TimeFormat = CloneTimeFormat(timeFormat ?? Culture.DateTimeFormat);
        _time = new(initialTime);
        _hourText = new(FormatHour(initialTime));
        _minuteText = new(FormatDigits(initialTime.Minute, 2));
    }
    /// <summary>Current selected time, in 24-hour canonical form.</summary>
    public TimeOnly Time { get => _time.Value; set => SetTime(value); }
    /// <summary>True for a 00–23 dial without AM/PM.</summary>
    public bool Use24HourClock { get; }
    /// <summary>Formatting culture used for input digits and period labels.</summary>
    public CultureInfo Culture { get; }
    /// <summary>AM and PM labels. Empty invariant designators use the explicit English defaults.</summary>
    public DateTimeFormatInfo TimeFormat { get; }
    /// <summary>AM designator with an English fallback when globalization data has no label.</summary>
    public string AmDesignator => string.IsNullOrWhiteSpace(TimeFormat.AMDesignator) ? "AM" : TimeFormat.AMDesignator;
    /// <summary>PM designator with an English fallback when globalization data has no label.</summary>
    public string PmDesignator => string.IsNullOrWhiteSpace(TimeFormat.PMDesignator) ? "PM" : TimeFormat.PMDesignator;
    /// <summary>Selected clock hand.</summary>
    public MaterialTimePickerPart Segment { get => (MaterialTimePickerPart)_segment.Value; set => _segment.Value = (int)value; }
    /// <summary>Clock face or validated text entry.</summary>
    public MaterialTimePickerDisplayMode Mode { get => (MaterialTimePickerDisplayMode)_mode.Value; set => _mode.Value = (int)value; }
    /// <summary>Whether both text fields currently form a valid time.</summary>
    public bool IsInputValid => _valid.Value;
    /// <summary>Hour text, retaining partially typed values.</summary>
    public string HourText => _hourText.Value;
    /// <summary>Minute text, retaining partially typed values.</summary>
    public string MinuteText => _minuteText.Value;

    /// <summary>Sets a canonical time and refreshes its editable representation.</summary>
    public void SetTime(TimeOnly value)
    {
        _time.Value = value;
        _hourText.Value = FormatHour(value);
        _minuteText.Value = FormatDigits(value.Minute, 2);
        _valid.Value = true;
    }
    /// <summary>Updates and validates editable fields; valid values immediately update the canonical time.</summary>
    public void SetInput(string hour, string minute)
    {
        _hourText.Value = hour; _minuteText.Value = minute;
        bool hOk = TryParseDigits(hour, out int h);
        bool mOk = TryParseDigits(minute, out int m);
        int max = Use24HourClock ? 23 : 12, min = Use24HourClock ? 0 : 1;
        _valid.Value = hOk && mOk && h >= min && h <= max && m is >= 0 and <= 59;
        if (_valid.Value)
        {
            int hour24 = Use24HourClock ? h : (h % 12) + (_time.Value.Hour >= 12 ? 12 : 0);
            _time.Value = new TimeOnly(hour24, m);
        }
    }
    internal void SetHour(int hour)
    {
        int h24 = Use24HourClock ? hour : (hour % 12) + (_time.Value.Hour >= 12 ? 12 : 0);
        SetTime(new TimeOnly(h24, _time.Value.Minute));
        if (Segment == MaterialTimePickerPart.Hour) Segment = MaterialTimePickerPart.Minute;
    }
    internal void SetMinute(int minute) => SetTime(new TimeOnly(_time.Value.Hour, Math.Clamp(minute, 0, 59)));
    /// <summary>Toggles between AM and PM without changing the displayed 12-hour value.</summary>
    public void TogglePeriod() => SetTime(_time.Value.AddHours(12));
    /// <summary>Sets AM or PM while retaining the 12-hour clock value.</summary>
    public void SetPeriod(bool pm)
    {
        int hour = _time.Value.Hour % 12 + (pm ? 12 : 0);
        SetTime(new TimeOnly(hour, _time.Value.Minute));
    }
    internal string FormatHour(TimeOnly t) => FormatDigits(Use24HourClock ? t.Hour : (t.Hour % 12 == 0 ? 12 : t.Hour % 12), Use24HourClock ? 2 : 1);
    internal string FormatDigits(int value, int minimumDigits) => FormatWithDigits(value, minimumDigits, Culture.NumberFormat.NativeDigits);
    internal static string FormatWithDigits(int value, int minimumDigits, string[] nativeDigits)
    {
        string ascii = value.ToString(minimumDigits == 2 ? "00" : "0", CultureInfo.InvariantCulture);
        if (nativeDigits.Length != 10 || nativeDigits[0] == "0") return ascii;
        var result = new System.Text.StringBuilder(ascii.Length);
        foreach (char digit in ascii) result.Append(nativeDigits[digit - '0']);
        return result.ToString();
    }
    internal static bool TryParseDigits(string text, out int value)
    {
        value = 0;
        if (text.Length == 0) return false;
        foreach (char digit in text)
        {
            int numeric = (int)char.GetNumericValue(digit);
            if (numeric is < 0 or > 9 || char.GetUnicodeCategory(digit) != UnicodeCategory.DecimalDigitNumber) return false;
            value = value * 10 + numeric;
        }
        return true;
    }
    private static DateTimeFormatInfo CloneTimeFormat(DateTimeFormatInfo format) => (DateTimeFormatInfo)format.Clone();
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
    private readonly Func<TimeOnly> _get; private readonly Action<TimeOnly> _set; private readonly bool _24; private readonly CultureInfo _culture; private readonly DateTimeFormatInfo _timeFormat;
    private readonly MaterialTimePickerState? _state; private readonly Signal<byte> _segment = new(0), _mode = new(0);
    private readonly Layout _face; private readonly MaterialTimePickerDial _dial; private readonly TextNode[] _labels = new TextNode[24]; private readonly int[] _values = new int[24];
    private readonly CanvasNode _selector; private readonly Node _hour, _minute; private readonly TextNode _hourText, _minuteText;
    private readonly TextEditorNode _hourField, _minuteField;
    private readonly MaterialTimePickerCenteredEditor _hourInputFrame, _minuteInputFrame;
    private readonly Signal<string> _hourDraft, _minuteDraft;
    private readonly Signal<bool> _inputValid = new(true);

    internal MaterialTimePickerNode(MaterialTimePickerState state, string name) : this(() => state.Time, t => state.Time = t, state.Use24HourClock, state.Culture, state.TimeFormat, name, state) { }
    internal MaterialTimePickerNode(Func<TimeOnly> get, Action<TimeOnly> set, bool use24, CultureInfo culture, DateTimeFormatInfo timeFormat, string name, MaterialTimePickerState? state = null)
    {
        _get=get; _set=set; _24=use24; _culture=culture; _timeFormat=(DateTimeFormatInfo)timeFormat.Clone(); _state=state;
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
        Node inputToggle = BuildModeToggle(MaterialTimePickerDisplayMode.Clock);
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
        AddChild(Stack(Show(() => Mode == MaterialTimePickerDisplayMode.Clock, () => clockBranch, () => input)).AlignItems(Align.Center));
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
    public MaterialTimePickerPart Segment { get => _state?.Segment ?? (MaterialTimePickerPart)_segment.Value; set { if(_state is not null)_state.Segment=value; _segment.Value=(byte)value; Refresh(); } }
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
    public void ToggleMode() => Mode = Mode == MaterialTimePickerDisplayMode.Clock ? MaterialTimePickerDisplayMode.Input : MaterialTimePickerDisplayMode.Clock;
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
    private string FormatHour(TimeOnly time) => MaterialTimePickerState.FormatWithDigits(_24 ? time.Hour : (time.Hour % 12 == 0 ? 12 : time.Hour % 12), _24 ? 2 : 1, _culture.NumberFormat.NativeDigits);
    private string FormatDigits(int value, int digits) => MaterialTimePickerState.FormatWithDigits(value, digits, _culture.NumberFormat.NativeDigits);
    private static Insets CenterTextInsets(float textWidth)
    {
        float inset = MathF.Max(0, (Material3TimePickerTokens.TimeSegmentWidth - textWidth) / 2);
        return new Insets(inset, 0, inset, 0);
    }
    private bool IsHourInputValid() => MaterialTimePickerState.TryParseDigits(_hourDraft.Value, out int hour) && hour >= (_24 ? 0 : 1) && hour <= (_24 ? 23 : 12);
    private bool IsMinuteInputValid() => MaterialTimePickerState.TryParseDigits(_minuteDraft.Value, out int minute) && minute is >= 0 and <= 59;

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
    private Node BuildPeriodToggle(bool input = false)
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

    private Node BuildModeToggle(MaterialTimePickerDisplayMode targetMode)
    {
        bool toInput = targetMode == MaterialTimePickerDisplayMode.Input;
        string name = toInput ? "Switch to text input" : "Switch to clock input";
        return MaterialIconButton.Standard(name, toInput ? MaterialTimePickerIcons.Keyboard : MaterialTimePickerIcons.Schedule,
                () => Mode = targetMode, MaterialIconButtonSize.Small)
            .TestId(toInput ? "time-picker-mode-toggle-input" : "time-picker-mode-toggle-clock");
    }
    private bool FocusModeEntry(MaterialTimePickerDisplayMode mode) => mode == MaterialTimePickerDisplayMode.Input ? _hourField.Focus() : _hour.Focus();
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
    private void Select(MaterialTimePickerPart value) { Segment=value; }
    private void SelectValue(int value)
    {
        if(Segment==MaterialTimePickerPart.Hour) { int h=_24?value:(value%12)+(_get().Hour>=12?12:0); SetTime(new TimeOnly(h,_get().Minute)); Segment=MaterialTimePickerPart.Minute; }
        else SetTime(new TimeOnly(_get().Hour,(value%12)*5));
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
        var ripple = new MaterialRipple(Material3TimePickerTokens.Selected, MaterialShapes.Small)
        {
            ContentColorSource = () => Segment == part ? Material3TimePickerTokens.SelectedText : Material3TimePickerTokens.UnselectedText,
        };
        return ripple.Wrap(visual).Clickable(() => Select(part)).AccessibleName(name).Role(SemanticRole.RadioButton)
            .TestId(part == MaterialTimePickerPart.Hour ? "time-picker-segment-hour" : "time-picker-segment-minute");
    }

    private void ValidateInput()
    {
        if(_state is not null){_state.SetInput(_hourDraft.Value,_minuteDraft.Value);_inputValid.Value=_state.IsInputValid;}
        else
        {
            bool hourOk=MaterialTimePickerState.TryParseDigits(_hourDraft.Value,out int h), minuteOk=MaterialTimePickerState.TryParseDigits(_minuteDraft.Value,out int m);
            _inputValid.Value=hourOk&&minuteOk&&h>=(_24?0:1)&&h<=(_24?23:12)&&m is >=0 and <=59;
            if(_inputValid.Value){int h24=_24?h:(h%12)+(_get().Hour>=12?12:0);_set(new TimeOnly(h24,m));}
        }
        UpdateInputAppearance();
    }
    private void Refresh()
    {
        _dial.Retarget();
        if (IsMounted)
        {
            InvalidateOwnLayout();
            InvalidatePaint();
            InvalidateSemantics();
        }
    }
    private void OnBoundMode(int value)
    {
        if (_mode.Value == value) return;
        _mode.Value = (byte)value;
        Refresh();
        FocusModeEntryAfterSwitch((MaterialTimePickerDisplayMode)value);
    }
    private void OnBoundSegment(int value)
    {
        if (_segment.Value == value) return;
        _segment.Value = (byte)value;
        Refresh();
    }
    /// <inheritdoc/>
    protected override void DescribeSemantics(SemanticsBuilder semantics) => semantics.Value(_get().ToString(_24?"HH:mm":"h:mm tt",_culture));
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
        float cx=c.Size.Width/2, cy=c.Size.Height/2; int val=Segment==MaterialTimePickerPart.Hour?(_24?_get().Hour:(_get().Hour%12==0?12:_get().Hour%12)):_get().Minute/5*5;
        float index=_dial.HandIndex;
        float angle=index*MathF.PI/6-MathF.PI/2;
        float scale = c.Size.Width / Material3TimePickerTokens.DialSize;
        float r = _dial.HandRadius * scale;
        float x=cx+MathF.Cos(angle)*r,y=cy+MathF.Sin(angle)*r;
        c.DrawLine(new Point(cx, cy), new Point(x, y), c.Resolve(Material3TimePickerTokens.Selected), Material3TimePickerTokens.SelectorTrackWidth * scale);
        c.FillCircle(new Point(x, y), Material3TimePickerTokens.SelectorSize / 2 * scale, c.Resolve(Material3TimePickerTokens.Selected));
        c.FillCircle(new Point(cx, cy), Material3TimePickerTokens.SelectorCenterSize / 2 * scale, c.Resolve(Material3TimePickerTokens.Selected));
    }

    private sealed class DeferredFocus(Func<bool> retry) : IAnimator
    {
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion) => retry();
    }
}

/// <summary>Composable confirm/cancel dialog content. Place the returned node in <c>WindowHost.Current.ShowOverlay(node, true)</c>.</summary>
public static class MaterialTimePickerDialog
{
    /// <summary>Builds Material surface content with an isolated draft; Confirm commits and Cancel leaves caller state untouched.</summary>
    public static Node Create(MaterialTimePickerState state, Action<TimeOnly> onConfirm, Action onCancel, string title="Select time")
    {
        ArgumentNullException.ThrowIfNull(state);ArgumentNullException.ThrowIfNull(onConfirm);ArgumentNullException.ThrowIfNull(onCancel);
        var draft=new MaterialTimePickerState(state.Time,state.Use24HourClock,state.Culture,state.TimeFormat);
        var picker=MaterialTimePicker.Create(draft,title);
        Node confirm=Text("OK").Clickable(()=>{if(!picker.IsInputValid)return;state.SetTime(draft.Time);onConfirm(draft.Time);}).Role(SemanticRole.Button).AccessibleName("Confirm time").Enabled(()=>picker.IsInputValid);
        Node cancel=Text("Cancel").Clickable(onCancel).Role(SemanticRole.Button).AccessibleName("Cancel time");
        return Column(Text(title).FontSize(20),picker,Row(Spacer().Grow(),cancel,confirm).AlignItems(Align.Center).Gap(16))
            .AlignItems(Align.Center).Gap(16).Padding(24).Background(Material3TimePickerTokens.Surface).CornerRadius(28)
            .TestId("material-time-picker-dialog").Role(SemanticRole.Dialog).Semantics(s=>s.Name(title).Modal(true));
    }

    /// <summary>Shows a modal picker with an isolated draft, committing only when Confirm is invoked.</summary>
    public static MaterialTimePickerDialogSession Show(WindowHost host, MaterialTimePickerState state,
        Action<TimeOnly>? onConfirm = null, Action? onCancel = null, string title = "Select time")
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(state);
        var session = new MaterialTimePickerDialogSession(host, state, onConfirm, onCancel, title);
        session.Show();
        return session;
    }
}

/// <summary>A shown time picker dialog whose private draft is committed by Confirm and discarded by Cancel.</summary>
public sealed class MaterialTimePickerDialogSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly MaterialTimePickerState _target;
    private readonly Action<TimeOnly>? _onConfirm;
    private readonly Action? _onCancel;
    private readonly Node? _previousFocus;
    private readonly Node _root;
    private bool _closed;

    internal MaterialTimePickerDialogSession(WindowHost host, MaterialTimePickerState target,
        Action<TimeOnly>? onConfirm, Action? onCancel, string title)
    {
        _host = host;
        _target = target;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _previousFocus = host.FocusedNode ?? host.LastFocused;
        Draft = new MaterialTimePickerState(target.Time, target.Use24HourClock, target.Culture, target.TimeFormat);
        Picker = MaterialTimePicker.Create(Draft, title);
        Node confirm = Text("OK").Clickable(Confirm).Role(SemanticRole.Button).AccessibleName("Confirm time").Enabled(() => Picker.IsInputValid);
        Node cancel = Text("Cancel").Clickable(Cancel).Role(SemanticRole.Button).AccessibleName("Cancel time");
        _root = Column(Text(title).FontSize(20), Picker, Row(Spacer().Grow(), cancel, confirm)
                .AlignItems(Align.Center).Gap(16))
            .AlignItems(Align.Center).Gap(16).Padding(24).Background(Material3TimePickerTokens.Surface).CornerRadius(28)
            .TestId("material-time-picker-dialog").Role(SemanticRole.Dialog).Semantics(s=>s.Name(title).Modal(true))
            .Focusable().TabStop(false).FocusScope(contain: true);
        if (host.Root is { } content)
            _root.Direction(content.ResolvedDirection);
    }

    /// <summary>Private editable time, kept separate from the caller's selected value until confirmation.</summary>
    public MaterialTimePickerState Draft { get; }
    /// <summary>Picker controls in this session.</summary>
    public MaterialTimePickerNode Picker { get; }
    /// <summary>True once the overlay has been removed.</summary>
    public bool IsClosed => _closed;

    internal void Show()
    {
        _host.ShowOverlay(_root, modal: true);
        Picker.FocusInitialControl();
    }

    /// <summary>Commits a valid draft, invokes the callback, removes the overlay, and returns focus.</summary>
    public void Confirm()
    {
        if (_closed || !Picker.IsInputValid)
            return;
        TimeOnly value = Draft.Time;
        _target.SetTime(value);
        Close();
        _onConfirm?.Invoke(value);
    }

    /// <summary>Discards the draft, invokes the cancel callback, removes the overlay, and returns focus.</summary>
    public void Cancel()
    {
        if (_closed)
            return;
        Close();
        _onCancel?.Invoke();
    }

    /// <summary>Disposes the session as a cancellation.</summary>
    public void Dispose() => Cancel();

    private void Close()
    {
        _closed = true;
        _host.RemoveOverlay(_root);
        if (_previousFocus is { IsMounted: true } previous &&
            (_host.FocusedNode is null || _host.FocusedNode == previous))
            previous.Focus();
    }
}

internal sealed class MaterialTimePickerClockHeaderLayout : Layout
{
    private readonly Node _hour, _minute, _period;
    private readonly bool _hasPeriod;

    public MaterialTimePickerClockHeaderLayout(Node hour, Node minute, Node? period)
    {
        _hour = hour;
        _minute = minute;
        _hasPeriod = period is not null;
        _period = period ?? Spacer();
        AddChild(hour);
        AddChild(minute);
        AddChild(_period);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 400;
        LayoutChild hour = children[0], minute = children[1], period = children[2];
        hour.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.TimeSegmentWidth, Material3TimePickerTokens.TimeSegmentHeight)));
        minute.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.TimeSegmentWidth, Material3TimePickerTokens.TimeSegmentHeight)));
        period.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.PeriodWidth, Material3TimePickerTokens.PeriodHeight)));
        const float gap = 8;
        float fieldsWidth = hour.Size.Width + gap + minute.Size.Width;
        float horizontalWidth = fieldsWidth + (_hasPeriod ? gap + period.Size.Width : 0);
        bool horizontal = maxWidth >= horizontalWidth;
        if (horizontal)
        {
            float height = MathF.Max(MathF.Max(hour.Size.Height, minute.Size.Height), period.Size.Height);
            Size size = constraints.Constrain(new Size(horizontalWidth, height));
            float yHour = (size.Height - hour.Size.Height) / 2;
            float yMinute = (size.Height - minute.Size.Height) / 2;
            if (IsRightToLeft)
            {
                period.Place(0, (size.Height - period.Size.Height) / 2);
                minute.Place(period.Size.Width + gap, yMinute);
                hour.Place(period.Size.Width + gap + minute.Size.Width + gap, yHour);
            }
            else
            {
                hour.Place(0, yHour);
                minute.Place(hour.Size.Width + gap, yMinute);
                period.Place(fieldsWidth + gap, (size.Height - period.Size.Height) / 2);
            }
            return size;
        }

        float heightStacked = MathF.Max(hour.Size.Height, minute.Size.Height) + gap + period.Size.Height;
        Size stacked = constraints.Constrain(new Size(MathF.Max(fieldsWidth, period.Size.Width), heightStacked));
        float fieldStart = (stacked.Width - fieldsWidth) / 2;
        float fieldY = 0;
        float periodX = (stacked.Width - period.Size.Width) / 2;
        if (IsRightToLeft)
        {
            minute.Place(fieldStart, fieldY);
            hour.Place(fieldStart + minute.Size.Width + gap, fieldY);
        }
        else
        {
            hour.Place(fieldStart, fieldY);
            minute.Place(fieldStart + hour.Size.Width + gap, fieldY);
        }
        period.Place(periodX, MathF.Max(hour.Size.Height, minute.Size.Height) + gap);
        return stacked;
    }
}

internal sealed class MaterialTimePickerAdaptiveLayout : Layout
{
    private readonly Node _header, _dial, _toggle;

    public MaterialTimePickerAdaptiveLayout(Node header, Node dial, Node toggle)
    {
        _header = header;
        _dial = dial;
        _toggle = toggle;
        AddChild(header);
        AddChild(dial);
        AddChild(toggle);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 640;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : 416;
        LayoutChild header = children[0];
        LayoutChild dial = children[1];
        LayoutChild toggle = children[2];
        header.Measure(Constraints.Loose(new Size(maxWidth, 220)));
        toggle.Measure(Constraints.Loose(new Size(maxWidth, 48)));
        dial.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.DialSize, Material3TimePickerTokens.DialSize)));

        float verticalHeight = header.Size.Height + toggle.Size.Height + dial.Size.Height + 32;
        bool horizontal = maxWidth >= header.Size.Width + dial.Size.Width + 16 && maxHeight < verticalHeight;
        if (horizontal)
        {
            float width = header.Size.Width + 16 + dial.Size.Width;
            float height = MathF.Max(dial.Size.Height, header.Size.Height + 8 + toggle.Size.Height);
            Size size = constraints.Constrain(new Size(width, height));
            float headerX = 0;
            float dialX = size.Width - dial.Size.Width;
            float headerY = MathF.Max(0, (size.Height - header.Size.Height - toggle.Size.Height - 8) / 2);
            header.Place(headerX, headerY);
            toggle.Place(headerX, headerY + header.Size.Height + 8);
            dial.Place(dialX, MathF.Max(0, (size.Height - dial.Size.Height) / 2));
            return size;
        }

        float availableDial = MathF.Max(0, maxHeight - header.Size.Height - toggle.Size.Height - 32);
        float dialSide = MathF.Min(Material3TimePickerTokens.DialSize, MathF.Min(maxWidth, availableDial));
        dial.Measure(Constraints.Loose(new Size(dialSide, dialSide)));
        float contentWidth = MathF.Max(header.Size.Width, MathF.Max(dial.Size.Width, toggle.Size.Width));
        float contentHeight = header.Size.Height + dial.Size.Height + toggle.Size.Height + 32;
        Size verticalSize = constraints.Constrain(new Size(contentWidth, contentHeight));
        float x = MathF.Max(0, (verticalSize.Width - contentWidth) / 2);
        header.Place(x + MathF.Max(0, (contentWidth - header.Size.Width) / 2), 0);
        dial.Place(x + MathF.Max(0, (contentWidth - dial.Size.Width) / 2), header.Size.Height + 16);
        toggle.Place(x + MathF.Max(0, (contentWidth - toggle.Size.Width) / 2), header.Size.Height + dial.Size.Height + 32);
        return verticalSize;
    }
}

internal sealed class MaterialTimePickerCenteredEditor : Layout
{
    private readonly Signal<float> _textWidth;

    public MaterialTimePickerCenteredEditor(TextEditorNode editor, TextNode metric, Signal<float> textWidth)
    {
        AddChild(metric);
        _textWidth = textWidth;
        AddChild(editor);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(Material3TimePickerTokens.TimeSegmentWidth, Material3TimePickerTokens.TimeInputFieldHeight));
        LayoutChild metric = children[0], editor = children[1];
        metric.Measure(Constraints.Loose(size));
        _textWidth.Value = metric.Size.Width;
        metric.Place(0, 0);
        editor.Measure(Constraints.Tight(size));
        editor.Place(0, 0);
        return size;
    }
}

internal sealed class MaterialTimePickerInputLayout : Layout
{
    private readonly Node _hour, _separator, _minute, _period, _toggle;

    public MaterialTimePickerInputLayout(Node hour, Node separator, Node minute, Node? period, Node toggle)
    {
        _hour = hour;
        _separator = separator;
        _minute = minute;
        _period = period ?? Spacer();
        _toggle = toggle;
        AddChild(hour);
        AddChild(separator);
        AddChild(minute);
        AddChild(_period);
        AddChild(toggle);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 400;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : 200;
        LayoutChild hour = children[0], separator = children[1], minute = children[2], period = children[3], toggle = children[4];
        hour.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.TimeSegmentWidth, Material3TimePickerTokens.TimeInputFieldHeight)));
        separator.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.DisplaySeparatorWidth, Material3TimePickerTokens.TimeInputFieldHeight)));
        minute.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.TimeSegmentWidth, Material3TimePickerTokens.TimeInputFieldHeight)));
        period.Measure(Constraints.Loose(new Size(Material3TimePickerTokens.PeriodWidth, Material3TimePickerTokens.PeriodInputHeight)));
        // Keep the icon button's 40px visual while allowing its 48px minimum interactive target.
        toggle.Measure(Constraints.Loose(new Size(maxWidth, 48)));
        bool horizontal = maxWidth >= 96 + separator.Size.Width + 96 + period.Size.Width + 32;
        float rowWidth = hour.Size.Width + separator.Size.Width + minute.Size.Width + (horizontal ? period.Size.Width : 0) + 32;
        float rowHeight = horizontal
            ? MathF.Max(Material3TimePickerTokens.TimeInputFieldHeight, period.Size.Height)
            : MathF.Max(Material3TimePickerTokens.TimeInputFieldHeight, MathF.Max(hour.Size.Height, separator.Size.Height));
        float height = rowHeight + (horizontal ? 48 : period.Size.Height + 8) + toggle.Size.Height;
        Size size = constraints.Constrain(new Size(MathF.Min(maxWidth, MathF.Max(rowWidth, toggle.Size.Width)), MathF.Min(maxHeight, height)));
        float x = MathF.Max(0, (size.Width - rowWidth) / 2);
        float hourX = x;
        float separatorX = x + hour.Size.Width + 8;
        float minuteX = x + hour.Size.Width + separator.Size.Width + 16;
        float fieldY = MathF.Max(0, (rowHeight - hour.Size.Height) / 2);
        if (horizontal)
        {
            float periodX = x + hour.Size.Width + separator.Size.Width + minute.Size.Width + 24;
            period.Place(periodX, 0);
            toggle.Place(0, rowHeight + 8);
        }
        else
        {
            period.Place(MathF.Max(0, (size.Width - period.Size.Width) / 2), rowHeight + 8);
            toggle.Place(0, rowHeight + period.Size.Height + 16);
        }
        hour.Place(hourX, fieldY);
        separator.Place(separatorX, fieldY);
        minute.Place(minuteX, fieldY);
        return size;
    }
}

internal sealed class MaterialTimePickerDial : Layout, IAnimator
{
    private readonly Node _selector; private readonly TextNode[] _labels; private readonly int[] _values;
    private readonly Func<bool> _use24; private readonly Func<TimeOnly> _time; private readonly Func<int> _segment; private readonly Action<int> _select;
    private Track _hand; private AnimationClock? _clock; private bool _registered;
    public MaterialTimePickerDial(Node selector,TextNode[] labels,int[] values,Func<bool> use24,Func<TimeOnly> time,Func<int> segment,Action<int> select)
    { _selector=selector;_labels=labels;_values=values;_use24=use24;_time=time;_segment=segment;_select=select;AddChild(selector);foreach(var label in labels)AddChild(label);_hand.SnapTo(new System.Numerics.Vector4(TargetIndex,TargetRadius,0,0));this.Draggable(OnDrag); }
    public float HandIndex=>_hand.Value.X;
    public float HandRadius=>_hand.Value.Y;
    public float HandTargetRadius=>_hand.Target.Y;
    protected override void OnMount(){_clock=WindowHost?.Clock;Retarget();}
    protected override void OnUnmount(){if(_registered)_clock?.Remove(this);_registered=false;_clock=null;base.OnUnmount();}
    public void Retarget()
    {
        float target=TargetIndex;float current=_hand.Value.X;float radius=TargetRadius;
        while(target-current>6)target-=12;
        while(target-current< -6)target+=12;
        if(MathF.Abs(_hand.Target.X-target)<0.001f&&MathF.Abs(_hand.Target.Y-radius)<0.001f)return;
        if(_clock?.ReducesMotion==true||_clock is null){_hand.SnapTo(new System.Numerics.Vector4(target,radius,0,0));InvalidatePaint();return;}
        _hand.StartSpring(_hand.Value,new System.Numerics.Vector4(target,radius,0,0),MaterialMotion.SpatialFast);
        if(!_registered){_registered=true;_clock.Add(this);}
    }
    private float TargetIndex=>_segment()==(int)MaterialTimePickerPart.Minute?_time().Minute/5:_time().Hour%12;
    private float TargetRadius=>_segment()==(int)MaterialTimePickerPart.Hour&&_use24()&&_time().Hour>=12
        ?Material3TimePickerTokens.DialInnerRadius:Material3TimePickerTokens.DialLabelRadius;
    bool IAnimator.Tick(TimeSpan now,bool reduceMotion){bool running=_hand.Advance(now,reduceMotion);_selector.InvalidatePaint();if(!running)_registered=false;return running;}
    private void OnDrag(DragEventArgs e)
    {
        if (!IsEffectivelyEnabled)
            return;
        if(e.Phase is not (DragPhase.Started or DragPhase.Moved))return;
        const float center=Material3TimePickerTokens.DialSize/2;Point p=e.Phase==DragPhase.Started?e.StartPosition:new Point(e.StartPosition.X+e.Total.X,e.StartPosition.Y+e.Total.Y);
        float dx=p.X-center,dy=p.Y-center;double degrees=Math.Atan2(dy,dx)*180/Math.PI+90;if(degrees<0)degrees+=360;
        int tick=(int)Math.Round(degrees/30,MidpointRounding.AwayFromZero)%12;
        if(_segment()==(int)MaterialTimePickerPart.Minute)_select(tick);
        else if(_use24()&&Math.Sqrt(dx*dx+dy*dy)<(Material3TimePickerTokens.DialInnerRadius+Material3TimePickerTokens.DialLabelRadius)/2)_select(tick+12);
        else _select(tick);
    }
    protected override Size Arrange(LayoutChildren children,Constraints constraints)
    {
        float side = MathF.Min(Material3TimePickerTokens.DialSize,
            MathF.Min(constraints.HasBoundedWidth ? constraints.MaxWidth : Material3TimePickerTokens.DialSize,
                constraints.HasBoundedHeight ? constraints.MaxHeight : Material3TimePickerTokens.DialSize));
        float c = side / 2;
        float scale = side / Material3TimePickerTokens.DialSize;
        LayoutChild selector=children[0];selector.Measure(Constraints.Tight(new Size(side,side)));selector.Place(0,0);
        int childIndex = 1;
        for(int i=0;i<_labels.Length;i++)
        {
            bool inner=_use24()&&i>=12;int value=i%12;double angle=value*Math.PI/6-Math.PI/2;float radius=(inner?Material3TimePickerTokens.DialInnerRadius:Material3TimePickerTokens.DialLabelRadius)*scale;
            if (i >= 12 && (!_use24() || _segment() != (int)MaterialTimePickerPart.Hour))
                continue;
            LayoutChild label=children[childIndex++];
            Size s=label.Measure(Constraints.Loose(new Size(36 * scale,32 * scale)));float x=c+(float)Math.Cos(angle)*radius-s.Width/2;float y=c+(float)Math.Sin(angle)*radius-s.Height/2;label.Place(x,y);
        }
        return constraints.Constrain(new Size(side,side));
    }
}

/// <summary>Lazy shared styles for Material time selection.</summary>
public static class MaterialTimePickerStyles
{
    private static Style? s_dial,s_dialLabel,s_dialLabelSelected,s_segment,s_unselectedSegment,s_period,s_selectedPeriod,s_periodInput,s_periodInputSelected,s_input,s_inputFocused,s_inputError;
    /// <summary>256 dp high-contrast aware clock face.</summary>
    public static Style Dial=>s_dial??=Freeze(new Style().Background(Material3TimePickerTokens.Dial).CornerRadius(MaterialShapes.Full));
    /// <summary>A dial number the hand is not on, in the clock dial's unselected label role.</summary>
    public static Style DialLabel=>s_dialLabel??=Freeze(new Style().Foreground(Material3TimePickerTokens.UnselectedText));
    /// <summary>The dial number the hand is on, drawn on the primary handle (TimePickerTokens.ClockDialSelectedLabelTextColor).</summary>
    public static Style DialLabelSelected=>s_dialLabelSelected??=Freeze(new Style().Foreground(Material3TimePickerTokens.SelectedText));
    /// <summary>80 dp time segment selected with the primary container.</summary>
    public static Style Segment=>s_segment??=Freeze(new Style().Background(Material3TimePickerTokens.SegmentSelected).Foreground(Material3TimePickerTokens.SegmentSelectedText).CornerRadius(MaterialShapes.Small));
    /// <summary>Unselected hour/minute selector surface.</summary>
    public static Style UnselectedSegment=>s_unselectedSegment??=Freeze(new Style().Background(Material3TimePickerTokens.Dial).Foreground(Material3TimePickerTokens.UnselectedText).CornerRadius(MaterialShapes.Small));
    /// <summary>Unselected AM/PM selector.</summary>
    public static Style UnselectedPeriod=>Period(false, 19);
    /// <summary>Selected AM/PM selector.</summary>
    public static Style SelectedPeriod=>Period(true, 19);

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

    private static Style BuildPeriod(bool selected, float unselectedRadius) => Freeze(new Style()
        .Background(selected ? Material3TimePickerTokens.PeriodSelected : Material3TimePickerTokens.PeriodUnselected)
        .Foreground(selected ? Material3TimePickerTokens.PeriodSelectedText : Material3TimePickerTokens.PeriodUnselectedText)
        .CornerRadius(selected ? 12f : unselectedRadius)
        .Transition(StyleProperties.CornerRadii, MaterialMotion.SpatialFast));
    /// <summary>Input time field colors and outline for normal, focused, and invalid entry.</summary>
    public static Style InputField(bool isValid, bool isFocused) => !isValid
        ? s_inputError ??= Freeze(new Style().Background(MaterialColors.ErrorContainer).Foreground(MaterialColors.OnErrorContainer).BorderWidth(2).BorderColor(MaterialColors.Error).CornerRadius(MaterialShapes.Small))
        : isFocused
            ? s_inputFocused ??= Freeze(new Style().Background(Material3TimePickerTokens.SegmentSelected).Foreground(Material3TimePickerTokens.SegmentSelectedText).BorderWidth(2).BorderColor(MaterialColors.Primary).CornerRadius(MaterialShapes.Small))
            : s_input ??= Freeze(new Style().Background(MaterialColors.SurfaceContainerHighest).Foreground(MaterialColors.OnSurface).BorderWidth(1).BorderColor(MaterialColors.Outline).CornerRadius(MaterialShapes.Small));
    private static Style Freeze(Style s){s.Freeze();return s;}
}
