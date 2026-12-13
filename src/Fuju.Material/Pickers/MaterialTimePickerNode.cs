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

/// <summary>A Material time picker control with dial, text mode, keyboard and pointer support.</summary>
public sealed class MaterialTimePickerNode : Layout
{
    private readonly Func<TimeOnly> _get;
    private readonly Action<TimeOnly> _set;
    private readonly bool _24;
    private readonly CultureInfo _culture;
    /// <summary>How many hours one turn of the dial marks.</summary>
    private const int Hours = 12;

    private readonly DateTimeFormatInfo _timeFormat;
    private readonly MaterialTimePickerState? _state;
    private readonly Signal<byte> _segment = new(0);
    private readonly Signal<byte> _mode = new(0);
    private readonly Layout _face;
    private readonly MaterialTimePickerDial _dial;
    private readonly TextNode[] _labels = new TextNode[24];
    private readonly CanvasNode _selector;
    private readonly Node _hour;
    private readonly Node _minute;
    private readonly TextNode _hourText;
    private readonly TextNode _minuteText;
    private TextEditorNode _hourField = null!;
    private TextEditorNode _minuteField = null!;
    private MaterialTimePickerCenteredEditor _hourInputFrame = null!;
    private MaterialTimePickerCenteredEditor _minuteInputFrame = null!;
    private Signal<string> _hourDraft = null!;
    private Signal<string> _minuteDraft = null!;
    private readonly Signal<bool> _inputValid = new(true);
    private MaterialScrollFieldState? _hourScroll;
    private MaterialScrollFieldNode? _hourScrollField;
    private MaterialScrollFieldNode? _minuteScrollField;
    private MaterialScrollFieldState? _minuteScroll;
    private bool _syncingScroll;
    private readonly bool _inlineToggles;
    private readonly MaterialTimePickerClockHeaderLayout _header;
    private readonly MaterialTimePickerAdaptiveLayout _clock;

    internal MaterialTimePickerNode(MaterialTimePickerState state, string name, bool inlineToggles = true)
        : this(() => state.Time, time => state.Time = time, state.Use24HourClock, state.Culture,
            state.TimeFormat, name, state, inlineToggles)
    {
    }

    internal MaterialTimePickerNode(Func<TimeOnly> get, Action<TimeOnly> set, bool use24, CultureInfo culture,
        DateTimeFormatInfo timeFormat, string name, MaterialTimePickerState? state = null, bool inlineToggles = true)
    {
        _inlineToggles = inlineToggles;
        _get = get;
        _set = set;
        _24 = use24;
        _culture = culture;
        _timeFormat = (DateTimeFormatInfo)timeFormat.Clone();
        _state = state;

        // Source: ClockDisplayNumbers sets TimeSelectorLabelTextFont, displayLarge, and shows the time the picker holds,
        // not what the text fields are part way through.
        _hourText = Text(() => FormatHour(_get())).TextStyle(MaterialTypography.DisplayLarge).MaxLines(1);
        _minuteText = Text(() => FormatDigits(_get().Minute, 2)).TextStyle(MaterialTypography.DisplayLarge).MaxLines(1);
        _hour = BuildSegment(_hourText, MaterialTimePickerPart.Hour, "Hour");
        _minute = BuildSegment(_minuteText, MaterialTimePickerPart.Minute, "Minute");
        _selector = Canvas(PaintSelector);
        _dial = CreateDial();
        _face = _dial.Style(MaterialTimePickerStyles.Dial);

        // Source: ClockDisplayNumbers lays the hour, the separator and the minute out left to right in every direction.
        Node numbers = Row(_hour,
                BuildSeparator(MaterialTypography.DisplayLarge, MaterialTimePickerTokens.TimeSegmentHeight)
                    .TestId("time-picker-clock-separator"),
                _minute)
            .Direction(LayoutDirection.LeftToRight);
        _header = new MaterialTimePickerClockHeaderLayout(numbers, _24 ? null : BuildPeriodToggle());
        // A dialog's picker, which shows no toggle of its own, takes its form from the window as TimePickerDialog's does.
        _clock = new MaterialTimePickerAdaptiveLayout(
            _header, _face, inlineToggles ? BuildModeToggle(MaterialTimePickerDisplayMode.Input) : null)
        {
            FollowsWindowOrientation = !inlineToggles,
        };
        var clock = _clock;
        Node clockBranch = clock.WithModeTransition();
        Node input = CreateInputBranch();
        Node scrollBranch = BuildScrollBranch();

        // One branch at a time, each shown by its own condition: a branch that was swapped out and back keeps its nodes,
        // which a single Show with three arms cannot promise.
        AddChild(Stack(
            Show(() => Mode == MaterialTimePickerDisplayMode.Picker, () => clockBranch,
                static () => Spacer().Width(0).Height(0)),
            Show(() => Mode == MaterialTimePickerDisplayMode.Input, () => input,
                static () => Spacer().Width(0).Height(0)),
            Show(() => Mode == MaterialTimePickerDisplayMode.Scroll, () => scrollBranch,
                static () => Spacer().Width(0).Height(0)))
            .AlignItems(Align.Center));

        this.Role(SemanticRole.Group).AccessibleName(name).Focusable().TabStop(true).OnControlKeyDown(OnKey);
        Binding<TimeOnly>.Start(this, get, static (n, _) => ((MaterialTimePickerNode)n).Refresh());
        if (state is not null)
        {
            Binding<int>.Start(this, () => (int)state.Mode,
                static (n, value) => ((MaterialTimePickerNode)n).OnBoundMode(value));
            Binding<int>.Start(this, () => (int)state.Segment,
                static (n, value) => ((MaterialTimePickerNode)n).OnBoundSegment(value));
        }
    }

    /// <summary>Builds the twelve labels around the selector and the dial that moves its hand over them.</summary>
    private MaterialTimePickerDial CreateDial()
    {
        for (int i = 0; i < _labels.Length; i++)
        {
            int value = i;
            // Source: ClockFace sets ClockDialLabelTextFont, bodyLarge.
            _labels[i] = Text(() => DialLabel(value)).TextStyle(MaterialTypography.BodyLarge).MaxLines(1)
                .Visible(() => value < Hours || (_24 && Segment == MaterialTimePickerPart.Hour))
                .Style(() => IsDialLabelSelected(value)
                    ? MaterialTimePickerStyles.DialLabelSelected
                    : MaterialTimePickerStyles.DialLabel);
            _labels[i].AccessibleName(LabelFor(value));
        }

        return new MaterialTimePickerDial(_selector, _labels, () => _24, _get, () => (int)Segment, SelectHour, SelectMinute,
            () => Segment = MaterialTimePickerPart.Minute);
    }

    /// <summary>Builds the text-entry page: its two fields, their frames, the period and the mode toggles.</summary>
    private Node CreateInputBranch()
    {
        _hourDraft = new(_state?.HourText ?? HourString());
        _minuteDraft = new(_state?.MinuteText ?? FormatDigits(_get().Minute, 2));
        TextNode hourMetric = Text(() => _hourDraft.Value).TextStyle(MaterialTypography.DisplayMedium).MaxLines(1)
            .Foreground(Color.Transparent).AccessibilityHidden().TestId("time-picker-hour-metric");
        TextNode minuteMetric = Text(() => _minuteDraft.Value).TextStyle(MaterialTypography.DisplayMedium).MaxLines(1)
            .Foreground(Color.Transparent).AccessibilityHidden().TestId("time-picker-minute-metric");
        var hourTextWidth = new Signal<float>(0);
        var minuteTextWidth = new Signal<float>(0);

        _hourField = TextField(() => _hourDraft.Value, OnHourInput)
            .AccessibleName("Hour").MaxLength(2).ClearButton(false)
            .TextStyle(MaterialTypography.DisplayMedium)
            .Width(MaterialTimePickerTokens.TimeSegmentWidth)
            .Height(MaterialTimePickerTokens.TimeInputFieldHeight);
        _minuteField = TextField(() => _minuteDraft.Value, OnMinuteInput)
            .AccessibleName("Minute").MaxLength(2).ClearButton(false)
            .TextStyle(MaterialTypography.DisplayMedium)
            .Width(MaterialTimePickerTokens.TimeSegmentWidth)
            .Height(MaterialTimePickerTokens.TimeInputFieldHeight);
        FrameField(_hourField, hourTextWidth);
        FrameField(_minuteField, minuteTextWidth);
        _hourField.OnPointerPressed(e =>
        {
            if (e.Button == PointerButton.Primary)
                WindowHost?.Clock.Add(new SelectAllNextFrame(_hourField));
        });
        _minuteField.OnPointerPressed(e =>
        {
            if (e.Button == PointerButton.Primary)
                WindowHost?.Clock.Add(new SelectAllNextFrame(_minuteField));
        });
        // Source: TimeInputImpl moves its selection to the field that takes focus, and draws the selected field as the
        // outlined text field and the other as a TimeSelector.
        _hourField.OnFocusChanged(focused =>
        {
            if (focused)
            {
                _hourField.SelectAll();
                Segment = MaterialTimePickerPart.Hour;
            }
            UpdateInputAppearance();
        });
        _minuteField.OnFocusChanged(focused =>
        {
            if (focused)
            {
                _minuteField.SelectAll();
                Segment = MaterialTimePickerPart.Minute;
            }
            UpdateInputAppearance();
        });

        _hourInputFrame = new MaterialTimePickerCenteredEditor(_hourField, hourMetric, hourTextWidth);
        _minuteInputFrame = new MaterialTimePickerCenteredEditor(_minuteField, minuteMetric, minuteTextWidth);
        UpdateInputAppearance();

        Node? inputToggle = _inlineToggles
            ? Row(
                BuildModeToggle(MaterialTimePickerDisplayMode.Picker),
                BuildScrollToggle(MaterialTimePickerDisplayMode.Scroll)).Gap(4).AlignItems(Align.Center)
            : null;
        Node inputRow = new MaterialTimePickerInputLayout(
            Column(_hourInputFrame, BuildSupportingText(MaterialTimePickerPart.Hour)),
            BuildSeparator(MaterialTypography.DisplayMedium, MaterialTimePickerTokens.TimeInputFieldHeight)
                .TestId("time-picker-input-separator"),
            Column(_minuteInputFrame, BuildSupportingText(MaterialTimePickerPart.Minute)),
            _24 ? null : BuildPeriodToggle(PeriodForm.Input),
            inputToggle);
        return inputRow.WithModeTransition();
    }

    /// <summary>
    /// SupportingText under a time field: "Hour" or "Minute" in TimeFieldSupportingTextFont and its colour while the
    /// field holds a valid value, which says nothing to assistive technology, and the range the value must fall in, in
    /// the error colour and announced, while it does not.
    /// </summary>
    private Node BuildSupportingText(MaterialTimePickerPart part)
    {
        bool hour = part == MaterialTimePickerPart.Hour;
        bool Valid() => hour ? IsHourInputValid() : IsMinuteInputValid();
        string error = hour ? (_24 ? "Hour must be 0–23" : "Hour must be 1–12") : "Minute must be 0–59";
        string suffix = hour ? "hour" : "minute";
        TextNode label = Text(hour ? "Hour" : "Minute").TextStyle(MaterialTypography.BodySmall)
            .Foreground(MaterialColors.OnSurfaceVariant)
            .Visible(() => Valid())
            .AccessibilityHidden()
            .TestId($"time-picker-input-{suffix}-label");
        TextNode errorText = Text(error).TextStyle(MaterialTypography.BodySmall)
            .Foreground(MaterialColors.Error)
            .Visible(() => !Valid())
            .Semantics(s => s.LiveRegion(LiveRegion.Polite, atomic: true))
            .AccessibleName(error)
            .TestId($"time-picker-input-{suffix}-error");
        // Source: SupportLabelTop puts the text 7 pixels under the field, as wide as the field.
        return Stack(label, errorText).Width(MaterialTimePickerTokens.TimeSegmentWidth).Padding(new Insets(0, 7, 0, 0));
    }

    /// <summary>
    /// Selects the field's text after the click has placed the caret, as TimePicker.kt's fields do: a click on a time
    /// field replaces its value rather than inserting into it.
    /// </summary>
    private sealed class SelectAllNextFrame(TextEditorNode field) : IAnimator
    {
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            field.SelectAll();
            return false;
        }
    }

    /// <summary>The core editor's own frame is hidden, so the field looks like the picker's segment rather than a text box.</summary>
    private static void FrameField(TextEditorNode field, Signal<float> textWidth)
    {
        field.Padding(() => CenterTextInsets(textWidth.Value))
            .Background(Color.Transparent).Border(0, Color.Transparent)
            .Hover(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .Hover(static s => s.Background(Color.Transparent))
            .Focused(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .Focused(static s => s.Background(Color.Transparent))
            .FocusVisible(static s => s.BorderWidth(0).BorderColor(Color.Transparent))
            .FocusVisible(static s => s.Background(Color.Transparent));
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
            if (Mode == value)
            {
                return;
            }
            if (_state is not null)
            {
                _state.Mode = value;
            }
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
        // As TimePicker, TimeInput and TimeScroll are, the picker is as large as the form it shows: a dialog around it grows
        // and shrinks with the form rather than leaving a short form floating in the tallest one's space.
        float width = constraints.HasBoundedWidth ? MathF.Min(constraints.MaxWidth, 640) : 384;
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        LayoutChild content = children[0];
        content.Measure(Constraints.Loose(new Size(width, height)));
        Size size = constraints.Constrain(content.Size);
        content.Place(MathF.Max(0, (size.Width - content.Size.Width) / 2), MathF.Max(0, (size.Height - content.Size.Height) / 2));
        return size;
    }
    private string HourString() => _state?.HourText ?? FormatHour(_get());
    // Source: TimePicker.kt shows the hour with toLocalString(minDigits = 2) on either clock, in the readout and the field.
    private string FormatHour(TimeOnly time)
    {
        int hour = _24 ? time.Hour : time.Hour % 12 == 0 ? 12 : time.Hour % 12;
        return FormatDigits(hour, 2);
    }

    /// <summary>
    /// DisplaySeparator: a ":" in the readout's or the fields' text style and TimeFieldSeparatorColor, centred in a
    /// DisplaySeparatorWidth box as tall as the numbers and raised 4 pixels. It says nothing to assistive technology.
    /// </summary>
    private static Node BuildSeparator(TextStyleToken style, float height,
        float width = MaterialTimePickerTokens.DisplaySeparatorWidth) =>
        Stack(Text(":").TextStyle(style).Foreground(MaterialColors.OnSurface).TextAlign(TextAlignment.Center)
                .Translate(0, -4))
            .AlignItems(Align.Center)
            .Width(width).Height(height)
            .AccessibilityHidden();

    private string FormatDigits(int value, int digits) =>
        MaterialTimePickerState.FormatWithDigits(value, digits, _culture.NumberFormat.NativeDigits);
    private static Insets CenterTextInsets(float textWidth)
    {
        float inset = MathF.Max(0, (MaterialTimePickerTokens.TimeSegmentWidth - textWidth) / 2);
        return new Insets(inset, 0, inset, 0);
    }
    private bool IsHourInputValid() =>
        MaterialTimePickerState.TryParseHourField(_hourDraft.Value, _24, out int hour)
        && hour >= 0 // Source: TimePicker.kt, isValidHour: a 12-hour clock's typed 0 is its twelve.
        && hour <= (_24 ? 23 : 12);

    private bool IsMinuteInputValid() =>
        MaterialTimePickerState.TryParseMinuteField(_minuteDraft.Value, out int minute) && minute is >= 0 and <= 59;

    private void UpdateInputAppearance()
    {
        if (_hourInputFrame is null)
            return;
        ApplyInputAppearance(_hourInputFrame, _hourField, IsHourInputValid(), Segment == MaterialTimePickerPart.Hour);
        ApplyInputAppearance(_minuteInputFrame, _minuteField, IsMinuteInputValid(), Segment == MaterialTimePickerPart.Minute);
    }

    /// <summary>
    /// TimePickerTextField's look: the selected field is the outlined text field and the other a TimeSelector, each in the
    /// error colours while its value is out of range.
    /// </summary>
    private static void ApplyInputAppearance(MaterialTimePickerCenteredEditor frame, TextEditorNode field, bool valid,
        bool selected)
    {
        bool focused = field.IsFocused;
        frame.Style(MaterialTimePickerStyles.InputField(valid, selected, focused));
        // Source: the selected field's text is timeSelectorContentColor(true), or the error colour; a TimeSelector's is its
        // content colour, OnErrorContainer when invalid.
        ColorToken foreground = selected
            ? valid ? MaterialColors.OnPrimaryContainer : MaterialColors.Error
            : valid ? MaterialColors.OnSurface : MaterialColors.OnErrorContainer;
        field.Foreground(foreground).Background(Color.Transparent).Border(0, Color.Transparent);
    }
    private enum PeriodForm
    {
        Clock,
        Input,
        Scroll,
    }

    private MaterialTimePickerPeriodLayout BuildPeriodToggle(PeriodForm form = PeriodForm.Clock)
    {
        // Source: PeriodSelectorVerticalContainerHeight, 80, on the clock; TimeInputTokens.PeriodSelectorContainerHeight, 72,
        // beside the text fields; VibrantPeriodToggleWidth by VibrantPeriodToggleHeight, 56 by 120, with
        // VibrantPeriodTogglePadding, 8, between the items beside the wheels.
        (float width, float visualHeight, float gap) = form switch
        {
            PeriodForm.Input => (MaterialTimePickerTokens.PeriodWidth, MaterialTimePickerTokens.PeriodInputVisualHeight,
                MaterialTimePickerTokens.PeriodToggleGap),
            PeriodForm.Scroll => (MaterialTimePickerTokens.ScrollPeriodWidth, MaterialTimePickerTokens.ScrollPeriodHeight,
                MaterialTimePickerTokens.ScrollPeriodGap),
            _ => (MaterialTimePickerTokens.PeriodWidth, MaterialTimePickerTokens.PeriodVisualHeight,
                MaterialTimePickerTokens.PeriodToggleGap),
        };
        float itemHeight = (visualHeight - gap) / 2;
        // TimePicker.kt: each period is a ToggleButton — the picker's own roles on the shared toggle shell, so the pill
        // gets the package's press indication, focus ring and shape morph. Its container sits against the gap the pair
        // shares, which keeps the visible group at the token's 72 or 80 pixels.
        var look = new MaterialToggleButtonLook(
            MaterialTimePickerTokens.PeriodUnselected, MaterialTimePickerTokens.PeriodUnselectedText,
            MaterialTimePickerTokens.PeriodSelected, MaterialTimePickerTokens.PeriodSelectedText,
            uncheckedCorner: itemHeight / 2,
            checkedCorner: 12,     // Source: TimePicker.kt, the updated toggle's RoundedCornerShape(12.dp).
            pressedCorner: 12);
        string suffix = form switch { PeriodForm.Input => "input", PeriodForm.Scroll => "scroll", _ => "clock" };
        Node Period(bool morning) => BuildPeriodItem(morning, suffix, look,
            Stack(PeriodLabel(morning)).AlignItems(Align.Center).Height(itemHeight),
            itemHeight, morning ? Align.End : Align.Start);

        return new MaterialTimePickerPeriodLayout(Period(true), Period(false), width, visualHeight, gap);
    }

    /// <summary>
    /// SideControlColumn: the period items and the form toggle in one column beside the wheels of a picker that shows its own
    /// toggle. Each period is SideControlItem's ToggleButton, 40 tall and at least 40 wide with 4 pixels either side of its
    /// label, a circle that becomes a 12-pixel rounded square when checked.
    /// </summary>
    private Node BuildSideControlColumn(Node toggle)
    {
        if (_24)
            return new MaterialTimePickerSideControlLayout(null, null, toggle);
        const float height = MaterialTimePickerSideControlLayout.ItemHeight;
        var look = new MaterialToggleButtonLook(
            MaterialTimePickerTokens.PeriodUnselected, MaterialTimePickerTokens.PeriodUnselectedText,
            MaterialTimePickerTokens.PeriodSelected, MaterialTimePickerTokens.PeriodSelectedText,
            uncheckedCorner: height / 2,
            checkedCorner: 12,
            pressedCorner: 12);
        Node Item(bool morning) => BuildPeriodItem(morning, "side", look,
            Stack(PeriodLabel(morning)).AlignItems(Align.Center).Height(height)
                .Padding(new Insets(4, 0)).MinWidth(height),
            height, Align.Center);
        return new MaterialTimePickerSideControlLayout(Item(true), Item(false), toggle);
    }

    // Source: PeriodToggleImpl: PeriodSelectorLabelTextFont, in bold while its period is the current one.
    private TextNode PeriodLabel(bool morning) =>
        Text(morning ? AmDesignator : PmDesignator).TextStyle(() => IsPeriod(morning)
            ? MaterialTypography.TitleMediumEmphasized : MaterialTypography.TitleMedium);

    private bool IsPeriod(bool morning) => morning ? _get().Hour < 12 : _get().Hour >= 12;

    private Node BuildPeriodItem(bool morning, string suffix, MaterialToggleButtonLook look, Node visual, float height,
        Align alignment) =>
        MaterialToggleButton.Create(
                visual.TestId($"time-picker-period-{suffix}-visual-{(morning ? "am" : "pm")}"),
                () => IsPeriod(morning),
                _ => SetPeriod(!morning),
                name: morning ? AmDesignator : PmDesignator,
                height: height,
                look: look,
                role: SemanticRole.RadioButton,
                visualAlignment: alignment)
            .TestId($"time-picker-period-{suffix}-{(morning ? "am" : "pm")}")
            .OnControlKeyDown(OnPeriodKeyDown);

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
        // Source: TimeScrollImpl: beside a side control column the fields are UncontainedTimeFieldHeight, 136, with
        // 60-pixel options; on their own, as in the dialog, VibrantTimeFieldHeight, 120, with ScrollFieldDefaults' 52.
        float fieldHeight = _inlineToggles ? MaterialTimePickerTokens.ScrollFieldHeight
            : MaterialTimePickerTokens.ScrollFieldContainedHeight;
        float itemHeight = _inlineToggles ? MaterialTimePickerTokens.ScrollFieldItemHeight
            : MaterialTimePickerTokens.ScrollFieldContainedItemHeight;
        MaterialScrollFieldNode hours = _hourScrollField = MaterialUI.ScrollField(_hourScroll, HourWheelLabel, "Hour",
                itemHeight, fieldHeight)
            .Width(MaterialTimePickerTokens.ScrollFieldWidth).TestId("time-picker-scroll-hour");
        MaterialScrollFieldNode minutes = _minuteScrollField =
            MaterialUI.ScrollField(_minuteScroll, index => FormatDigits(index, 2), "Minute", itemHeight, fieldHeight)
            .Width(MaterialTimePickerTokens.ScrollFieldWidth).TestId("time-picker-scroll-minute");
        // Source: TimeScrollImpl pads a SideControlColumn by PeriodTogglePaddingSmall, 4, and the period pair by
        // VibrantPeriodTogglePadding, 8.
        Node? side = _inlineToggles
            ? Stack(BuildSideControlColumn(BuildScrollToggle(MaterialTimePickerDisplayMode.Input)))
                .Padding(new Insets(MaterialTimePickerTokens.PeriodToggleGap, 0, 0, 0))
            : _24 ? null
            : Stack(BuildPeriodToggle(PeriodForm.Scroll))
                .Padding(new Insets(MaterialTimePickerTokens.ScrollPeriodGap, 0, 0, 0));
        // The wheels always read hours then minutes from left to right, as TimeScrollImpl provides LayoutDirection.Ltr.
        Node numbers = Row(hours,
                BuildSeparator(MaterialTypography.DisplayLarge, fieldHeight, MaterialTimePickerTokens.ScrollSeparatorWidth)
                    .TestId("time-picker-scroll-separator"),
                minutes)
            .AlignItems(Align.Start)
            .Direction(LayoutDirection.LeftToRight);
        Node body = (side is null ? Row(numbers) : Row(numbers, side)).AlignItems(Align.Start);
        Node branch = body.WithModeTransition();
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

    // Source: TimeScrollImpl draws each hour with ScrollFieldDefaults.Item, which formats it with two digits on either clock.
    private string HourWheelLabel(int index) => FormatDigits(_24 ? index : index + 1, 2);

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

    /// <summary>
    /// The toggle TimePickerDialog puts at the start of its actions, for a picker that shows none of its own:
    /// TimePickerDialogDefaults.DisplayModeToggle between the clock and text input, or ScrollDisplayModeToggle between the
    /// wheels and text input. Text input offers whichever of the two forms the picker last showed.
    /// </summary>
    internal Node BuildDialogModeToggle()
    {
        var other = new Signal<byte>((byte)(Mode == MaterialTimePickerDisplayMode.Scroll
            ? MaterialTimePickerDisplayMode.Scroll
            : MaterialTimePickerDisplayMode.Picker));
        bool InputFrom(MaterialTimePickerDisplayMode form) =>
            Mode == MaterialTimePickerDisplayMode.Input && other.Value == (byte)form;
        Node toggle = Stack(
            BuildModeToggle(MaterialTimePickerDisplayMode.Input).Visible(() => Mode == MaterialTimePickerDisplayMode.Picker),
            BuildScrollToggle(MaterialTimePickerDisplayMode.Input).Visible(() => Mode == MaterialTimePickerDisplayMode.Scroll),
            BuildModeToggle(MaterialTimePickerDisplayMode.Picker).Visible(() => InputFrom(MaterialTimePickerDisplayMode.Picker)),
            BuildScrollToggle(MaterialTimePickerDisplayMode.Scroll).Visible(() => InputFrom(MaterialTimePickerDisplayMode.Scroll)));
        Binding<int>.Start(toggle, () => (int)Mode, (_, mode) =>
        {
            if (mode != (int)MaterialTimePickerDisplayMode.Input)
                other.Value = (byte)mode;
        });
        return toggle;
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
        // A time set by the dial, the wheels or the caller writes the draft first and the field then reports that same text:
        // that is not an edit, so nothing is validated or advanced for it.
        string digits = FilterDigits(value);
        if (string.Equals(digits, _hourDraft.Value, StringComparison.Ordinal))
            return;
        _hourDraft.Value = digits;
        ValidateInput();
        int displayedHour = ParseInput(_hourDraft.Value);
        bool completeHour = _hourDraft.Value.Length == 2 && IsValidDisplayedHour(displayedHour);
        bool oneDigitTwelveHour = !_24 && _hourDraft.Value.Length == 1 && displayedHour is >= 2 and <= 9;
        // Source: TimePicker.kt, TimeInputTransformation.transformInput: shouldAutoAdvance is decided where the reader's own
        // edit is transformed, so a time set by the dial, the wheels or the caller, which also rewrites this field's text,
        // moves neither the selection nor the focus.
        if ((completeHour || oneDigitTwelveHour) && IsInputValid && _hourField.IsFocused)
        {
            Segment = MaterialTimePickerPart.Minute;
            _minuteField.Focus();
        }
    }
    private void OnMinuteInput(string value)
    {
        string digits = FilterDigits(value);
        if (string.Equals(digits, _minuteDraft.Value, StringComparison.Ordinal))
            return;
        _minuteDraft.Value = digits;
        ValidateInput();
    }
    private static string FilterDigits(string value)
    {
        var result = new System.Text.StringBuilder(value.Length);
        foreach (char c in value)
            if (char.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber)
            {
                result.Append(c);
            }
        return result.ToString();
    }
    private static int ParseInput(string text) => MaterialTimePickerState.TryParseDigits(text, out int value) ? value : -1;
    private bool IsValidDisplayedHour(int hour) => hour >= 0 && hour <= (_24 ? 23 : 12);
    private string AmDesignator => string.IsNullOrWhiteSpace(_timeFormat.AMDesignator) ? "AM" : _timeFormat.AMDesignator;
    private string PmDesignator => string.IsNullOrWhiteSpace(_timeFormat.PMDesignator) ? "PM" : _timeFormat.PMDesignator;
    // Source: TimePicker.kt, ClockText: text = value.toLocalString(), whose minDigits is 1, so the dial reads 0, 5, 10 for
    // minutes and 0 to 23 for a 24-hour clock's hours, with no leading zero.
    private string LabelFor(int v) => FormatDigits(_24 ? v : v % 12 == 0 ? 12 : v % 12, 1);

    private string DialLabel(int v) => Segment == MaterialTimePickerPart.Minute ? FormatDigits(v % 12 * 5, 1) : LabelFor(v);

    /// <summary>
    /// Whether a dial label is the one the hand points at. TimePicker.kt draws that number in the selected label role,
    /// OnPrimary over the primary handle, and the rest in OnSurface.
    /// </summary>
    private bool IsDialLabelSelected(int value) => Segment == MaterialTimePickerPart.Hour
        ? value % 12 == _get().Hour % 12 && (!_24 || (value >= 12) == (_get().Hour >= 12))
        // Ours: the number nearest the hand takes the selected role whole (closestMinute = round(minute / 5f) * 5 % 60, as
        // ClockText.isTheSelectedValue reckons it for focus). drawSelector instead recolours the pixels of a number the
        // handle covers, by blend mode, so a number half under the handle is half in each colour there.
        : value % 12 == (int)MathF.Round(_get().Minute / 5f, MidpointRounding.AwayFromZero) % 12;
    private void Select(MaterialTimePickerPart value) => Segment = value;

    /// <summary>Takes the hour the dial's pointer chose: 0 to 23 on a 24-hour dial, 0 to 11 otherwise, in the current period.</summary>
    private void SelectHour(int value)
    {
        int hour = _24 ? value : (value % 12) + (_get().Hour >= 12 ? 12 : 0);
        if (hour != _get().Hour)
            SetTime(new TimeOnly(hour, _get().Minute));
    }

    private void SelectMinute(int minute)
    {
        if (minute != _get().Minute)
            SetTime(new TimeOnly(_get().Hour, minute));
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
        var ripple = new MaterialRipple(MaterialTimePickerTokens.Selected, MaterialCorners.Small)
        {
            ContentColorSource = () => Segment == part ? MaterialTimePickerTokens.SelectedText : MaterialTimePickerTokens.UnselectedText,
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
            bool hourParsed = MaterialTimePickerState.TryParseHourField(_hourDraft.Value, _24, out int hour);
            bool minuteParsed = MaterialTimePickerState.TryParseMinuteField(_minuteDraft.Value, out int minute);
            int minimumHour = 0; // Source: TimePicker.kt, isValidHour: a 12-hour clock's typed 0 is its twelve.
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
        SyncInputDrafts();
        UpdateInputAppearance();
        if (IsMounted)
        {
            InvalidateOwnLayout();
            InvalidatePaint();
            InvalidateSemantics();
        }
    }
    /// <summary>
    /// Writes the picker's time into the text fields when a caller, the dial or the wheels changed it. A field the reader
    /// is typing in keeps its text, so a partially typed value is not rewritten under them.
    /// </summary>
    private void SyncInputDrafts()
    {
        if (_hourField.IsFocused || _minuteField.IsFocused)
            return;
        string hour = FormatHour(_get());
        string minute = FormatDigits(_get().Minute, 2);
        if (!string.Equals(_hourDraft.Value, hour, StringComparison.Ordinal))
            _hourDraft.Value = hour;
        if (!string.Equals(_minuteDraft.Value, minute, StringComparison.Ordinal))
            _minuteDraft.Value = minute;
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
        if (_segment.Value == value)
        {
            return;
        }
        _segment.Value = (byte)value;
        Refresh();
    }
    /// <inheritdoc/>
    protected override void DescribeSemantics(SemanticsBuilder semantics) =>
        semantics.Value(_get().ToString(_24 ? "HH:mm" : "h:mm tt", _culture));
    private void OnKey(KeyEventArgs e)
    {
        if(e.Target!=this||!IsEffectivelyEnabled)
        {
            return;
        }
        if(e.Key.Named is NamedKey.ArrowUp or NamedKey.ArrowRight){ Adjust(1);e.Handled=true; }
        else if(e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowLeft){ Adjust(-1);e.Handled=true; }
        else if(e.Key.Named==NamedKey.Tab&&Segment==MaterialTimePickerPart.Hour){Segment=MaterialTimePickerPart.Minute; e.Handled=true;}
        else if(e.Key.Named==NamedKey.Enter){ToggleMode();e.Handled=true;}
    }
    private void Adjust(int delta)
    {
        if(Segment==MaterialTimePickerPart.Hour)
        {
            SetTime(_get().AddHours(delta));
        }
        else SetTime(_get().AddMinutes(delta));
    }
    private void PaintSelector(CanvasContext c)
    {
        float cx = c.Size.Width / 2;
        float cy = c.Size.Height / 2;
        float index = _dial.HandIndex;
        float angle=index*MathF.PI/6-MathF.PI/2;
        float scale = c.Size.Width / MaterialTimePickerTokens.DialSize;
        float r = _dial.HandRadius * scale;
        float x=cx+MathF.Cos(angle)*r,y=cy+MathF.Sin(angle)*r;
        Color selector = c.Resolve(MaterialTimePickerTokens.Selected);
        c.DrawLine(new Point(cx, cy), new Point(x, y), selector, MaterialTimePickerTokens.SelectorTrackWidth * scale);
        c.FillCircle(new Point(x, y), MaterialTimePickerTokens.SelectorSize / 2 * scale, selector);
        c.FillCircle(new Point(cx, cy), MaterialTimePickerTokens.SelectorCenterSize / 2 * scale, selector);
    }

    private sealed class DeferredFocus(Func<bool> retry) : IAnimator
    {
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion) => retry();
    }
}
