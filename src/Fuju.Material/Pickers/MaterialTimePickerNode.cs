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
    private readonly MaterialClockOptions _options;
    private readonly Signal<UiLocale> _locale = new(UiLocale.System);
    private UiLocale? _pendingLocale;
    private bool _partialHour;
    private bool _partialMinute;
    private bool _periodFocused;
    private bool _24 => _options.Use24 ?? _locale.Value.Use24HourClock;
    private bool CanShowPeriod => _options.Use24 != true;
    /// <summary>How many hours one turn of the dial marks.</summary>
    private const int Hours = 12;

    private readonly MaterialTimePickerState? _state;
    private readonly Signal<byte> _segment = new(0);
    private readonly Signal<byte> _mode = new(0);
    private readonly Layout _face;
    private readonly MaterialTimePickerDial _dial;
    private MaterialTimePickerDialNumber[] _hourNumbers = [];
    private MaterialTimePickerDialNumber[] _minuteNumbers = [];
    private MaterialTimePickerDialNumber? _focusedFor;
    private bool _dialFocusable;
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
    private bool _editingInput;
    private int _syncedHour;
    private int _syncedMinute;
    private readonly bool _inlineToggles;
    private readonly MaterialTimePickerClockHeaderLayout _header;
    private readonly MaterialTimePickerAdaptiveLayout _clock;

    internal MaterialTimePickerNode(MaterialTimePickerState state, string? name, bool inlineToggles = true)
        : this(() => state.Time, time => state.Time = time, state.Options, name, state, inlineToggles)
    {
    }

    internal MaterialTimePickerNode(Func<TimeOnly> get, Action<TimeOnly> set, MaterialClockOptions options,
        string? name, MaterialTimePickerState? state = null, bool inlineToggles = true)
    {
        _inlineToggles = inlineToggles;
        _get = get;
        _set = set;
        _options = options;
        _state = state;
        // Ours: a caller can supply a draft through SetInput before constructing the picker.
        // Keep an invalid one under the clock that rejected it until it is corrected or cancelled.
        if (state is { Mode: MaterialTimePickerDisplayMode.Input, IsInputValid: false })
        {
            _locale.Value = UiLocale.System.With24HourClock(state.Use24HourClock);
            _inputValid.Value = false;
        }

        // Source: ClockDisplayNumbers sets TimeSelectorLabelTextFont, displayLarge, and shows the time the picker holds,
        // not what the text fields are part way through.
        _hourText = Text(() => FormatHour(_get())).TextStyle(MaterialTypography.DisplayLarge).MaxLines(1);
        _minuteText = Text(() => FormatDigits(_get().Minute, 2)).TextStyle(MaterialTypography.DisplayLarge).MaxLines(1);
        _hour = BuildSegment(_hourText, MaterialTimePickerPart.Hour);
        _minute = BuildSegment(_minuteText, MaterialTimePickerPart.Minute);
        _selector = Canvas(PaintSelector);
        _dial = CreateDial();
        // Source: TimePicker.kt, ClockDialNode clears keyboard focus when the pointer takes over.
        _dial.OnPointerPressed(_ => _dialFocusable = false);
        _face = _dial.Style(MaterialTimePickerStyles.Dial);

        // Source: ClockDisplayNumbers lays the hour, the separator and the minute out left to right in every direction.
        Node numbers = Row(_hour,
                BuildSeparator(MaterialTypography.DisplayLarge, MaterialTimePickerTokens.TimeSegmentHeight)
                    .TestId("time-picker-clock-separator"),
                _minute)
            .Direction(LayoutDirection.LeftToRight);
        _header = new MaterialTimePickerClockHeaderLayout(numbers, CanShowPeriod ? BuildPeriodToggle() : null);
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

        // Source: TimePicker.kt: the picker itself takes no focus and no keys; its selectors, its numbers and its toggles
        // do. A press on the dial therefore leaves nothing focused, as ClockDialNode's clearFocus does.
        this.Role(SemanticRole.Group).DefaultName(() => name ?? MaterialText.TimePickerName);
        Binding<UiLocale>.Start(this, static () => UiLocale.Current, static (node, locale) =>
            ((MaterialTimePickerNode)node).OnLocale(locale));
        Binding<TimeOnly>.Start(this, get, static (n, _) => ((MaterialTimePickerNode)n).Refresh());
        if (state is not null)
        {
            Binding<int>.Start(this, () => (int)state.Mode,
                static (n, value) => ((MaterialTimePickerNode)n).OnBoundMode(value));
            Binding<int>.Start(this, () => (int)state.Segment,
                static (n, value) => ((MaterialTimePickerNode)n).OnBoundSegment(value));
        }
    }

    // Ours: each mounted picker resolves the same caller-owned time independently. A language change
    // reaches the labels immediately. The current input keeps its parser until it becomes a valid value.
    private void OnLocale(UiLocale locale)
    {
        if (ReferenceEquals(_locale.Peek(), locale))
        {
            _pendingLocale = null;
            return;
        }
        if (Mode == MaterialTimePickerDisplayMode.Input && (_partialHour || _partialMinute || !_inputValid.Peek()))
        {
            _pendingLocale = locale;
            return;
        }
        _pendingLocale = null;
        bool changed = _24 != (_options.Use24 ?? locale.Use24HourClock);
        Node? focus = WindowHost?.FocusedNode;
        int dialIndex = focus is MaterialTimePickerDialNumber number ? Array.IndexOf(_hourNumbers, number) : -1;
        bool losingPeriod = _periodFocused && changed;
        _locale.Value = locale;
        TimeOnly time = _get();
        if (changed)
        {
            if (_hourScrollField is { } hours)
            {
                hours.FirstOptionValue = _24 ? 0 : 1;
                hours.ChangeOptions(_24 ? 24 : 12, HourWheelIndex(time));
            }
            if (dialIndex >= 0)
            {
                // Keep the hour reached with the arrow keys, even if it has not been selected yet.
                int index = dialIndex % Hours + (_24 && time.Hour >= Hours ? Hours : 0);
                _focusedFor = SelectedDialNumber();
                _hourNumbers[index].Focus();
            }
            else if (losingPeriod)
                FocusModeEntry(Mode);
        }
        else
            _hourScrollField?.RefreshLabels();
        _minuteScrollField?.RefreshLabels();
        _hourField.LengthLimit = _minuteField.LengthLimit = Localize("00").Length;
        _hourDraft.Value = FormatHour(time);
        _minuteDraft.Value = FormatDigits(time.Minute, 2);
        _partialHour = _partialMinute = false;
        _inputValid.Value = true;
        Refresh();
    }

    private void FinishEdit()
    {
        if (_pendingLocale is { } locale && !_editingInput)
            OnLocale(locale);
    }

    /// <summary>Builds the hours' and the minutes' numbers around the selector and the dial that moves its hand over them.</summary>
    private MaterialTimePickerDial CreateDial()
    {
        _hourNumbers = new MaterialTimePickerDialNumber[_options.Use24 == false ? Hours : 2 * Hours];
        _minuteNumbers = new MaterialTimePickerDialNumber[Hours];
        for (int i = 0; i < _hourNumbers.Length; i++)
            _hourNumbers[i] = BuildDialNumber(i, MaterialTimePickerPart.Hour);
        for (int i = 0; i < _minuteNumbers.Length; i++)
            _minuteNumbers[i] = BuildDialNumber(i, MaterialTimePickerPart.Minute);
        return new MaterialTimePickerDial(_selector, _hourNumbers, _minuteNumbers, () => _24, _get, () => (int)Segment,
            SelectHour, SelectMinute, () => Segment = MaterialTimePickerPart.Minute)
            // Ours: keep twelve at the top and three on the right in every writing direction.
            .Direction(LayoutDirection.LeftToRight);
    }

    /// <summary>One ClockText: the hour, 0 to 23, or the minute at a place round the dial, 0 to 11.</summary>
    private MaterialTimePickerDialNumber BuildDialNumber(int place, MaterialTimePickerPart part)
    {
        bool minute = part == MaterialTimePickerPart.Minute;
        // Source: TimePicker.kt, ClockText: text = value.toLocalString(), whose minDigits is 1, so the dial reads 0, 5, 10
        // for minutes and 0 to 23 for a 24-hour clock's hours, with no leading zero; ClockFace sets ClockDialLabelTextFont,
        // bodyLarge. The values are Minutes, Hours and ExtraHours.
        int Value() => minute ? place * 5 : _24 ? place : place % Hours == 0 ? Hours : place % Hours;
        TextNode text = Text(() => FormatDigits(Value(), 1)).TextStyle(MaterialTypography.BodyLarge).MaxLines(1)
            .Style(() => IsDialNumberSelected(place, part)
                ? MaterialTimePickerStyles.DialLabelSelected
                : MaterialTimePickerStyles.DialLabel)
            .AccessibilityHidden();
        // Ours: a number is a radio button to assistive technology, as the selectors and the period items are; ClockText
        // sets no role, only selected, an onClick and its description, inside a selectableGroup.
        return new MaterialTimePickerDialNumber(text,
                () => Segment == part && Mode == MaterialTimePickerDisplayMode.Picker && (place < Hours || _24),
                () => IsDialNumberSelected(place, part),
                () => NumberDescription(part, Value()),
                forward => MoveDialFocus(place, part, forward),
                LeaveDial,
                switchToMinute => _dial.Choose(place, minute, switchToMinute, snap: true))
            .Role(SemanticRole.RadioButton);
    }

    /// <summary>The number the hand is on, on the dial that is shown.</summary>
    private MaterialTimePickerDialNumber SelectedDialNumber() => Segment == MaterialTimePickerPart.Minute
        ? _minuteNumbers[ClosestMinutePlace(_get().Minute)]
        : _hourNumbers[_24 ? _get().Hour : _get().Hour % Hours];

    // Source: TimePicker.kt, ClockText.isTheSelectedValue: closestMinute = (round(state.minute / 5f) * 5).toInt() % 60.
    private static int ClosestMinutePlace(int minute) => (int)MathF.Round(minute / 5f, MidpointRounding.AwayFromZero) % Hours;

    // Source: TimePicker.kt. A selector's click sets isDialFocusable (ClockDisplayNumbers.onActivate), and the selected
    // number's LaunchedEffect(state.isDialFocusable) then asks for focus; a selector that takes focus clears it.
    private void ActivateDial()
    {
        _dialFocusable = true;
        _focusedFor = null;
        FocusSelectedDialNumber();
    }

    /// <summary>
    /// Moves focus to the selected number when it has become another one, while the dial may take focus: ClockText's
    /// LaunchedEffect runs for each number that becomes the selected one of the dial shown.
    /// </summary>
    // Ours: only when focus is on the dial or nowhere, as after a press on the dial, which clears it; Compose asks for it
    // wherever focus is, which would take it from a control outside the picker when a caller sets the time.
    private void FocusSelectedDialNumber()
    {
        if (!_dialFocusable || !IsMounted || Mode != MaterialTimePickerDisplayMode.Picker)
            return;
        MaterialTimePickerDialNumber selected = SelectedDialNumber();
        if (ReferenceEquals(selected, _focusedFor))
            return;
        _focusedFor = selected;
        Node? focused = WindowHost?.FocusedNode;
        bool free = focused is null || focused == _hour || focused == _minute
            || (focused is MaterialTimePickerDialNumber && focused.Parent == _dial);
        if (free && selected.IsMounted)
            selected.Focus();
    }

    // Source: TimePicker.kt, ClockFace's focusProperties: focus goes round the outer ring and, on a 24-hour clock's hours,
    // from its last number to the inner ring's first and from the inner ring's last back to the outer ring's first.
    private void MoveDialFocus(int place, MaterialTimePickerPart part, bool forward)
    {
        MaterialTimePickerDialNumber[] ring = part == MaterialTimePickerPart.Minute ? _minuteNumbers : _hourNumbers;
        int count = _24 ? ring.Length : Hours;
        ring[(place + (forward ? 1 : count - 1)) % count].Focus();
    }

    // Source: TimePicker.kt, ClockText.onKeyEvent. Shift+Tab goes back to the selector of the part shown and the dial
    // stops taking focus. Tab goes from the hours to the minute selector; from the minutes it goes to the period toggle,
    // or on a 24-hour clock to what follows the minute selector, which is where Tab from the minute selector goes here.
    private bool LeaveDial(bool backward)
    {
        if (backward)
        {
            _dialFocusable = false;
            (Segment == MaterialTimePickerPart.Hour ? _hour : _minute).Focus();
            return true;
        }

        bool fromHours = Segment == MaterialTimePickerPart.Hour;
        _minute.Focus();
        return fromHours;
    }

    /// <summary>Builds the text-entry page: its two fields, their frames, the period and the mode toggles.</summary>
    private Node CreateInputBranch()
    {
        _syncedHour = _get().Hour;
        _syncedMinute = _get().Minute;
        _hourDraft = new(_inputValid.Peek() ? FormatHour(_get()) : _state!.HourText);
        _minuteDraft = new(_inputValid.Peek() ? FormatDigits(_get().Minute, 2) : _state!.MinuteText);
        TextNode hourMetric = Text(() => _hourDraft.Value).TextStyle(MaterialTypography.DisplayMedium).MaxLines(1)
            .Foreground(Color.Transparent).AccessibilityHidden().TestId("time-picker-hour-metric");
        TextNode minuteMetric = Text(() => _minuteDraft.Value).TextStyle(MaterialTypography.DisplayMedium).MaxLines(1)
            .Foreground(Color.Transparent).AccessibilityHidden().TestId("time-picker-minute-metric");
        var hourTextWidth = new Signal<float>(0);
        var minuteTextWidth = new Signal<float>(0);

        // Source: TimePickerTextField describes its fields with the material3 strings m3c_time_picker_hour_text_field and
        // m3c_time_picker_minute_text_field.
        // Source: TimePicker.kt, TimeInputImpl sets KeyboardType.Number on both TimePickerTextFields.
        _hourField = TextField(() => _hourDraft.Value, OnHourInput)
            .InputPurpose(TextInputPurpose.Number).Direction(LayoutDirection.LeftToRight)
            .DefaultName(static () => MaterialText.TimePickerHourTextField).MaxLength(2).ClearButton(false)
            .TextStyle(MaterialTypography.DisplayMedium)
            .Width(MaterialTimePickerTokens.TimeSegmentWidth)
            .Height(MaterialTimePickerTokens.TimeInputFieldHeight);
        _minuteField = TextField(() => _minuteDraft.Value, OnMinuteInput)
            .InputPurpose(TextInputPurpose.Number).Direction(LayoutDirection.LeftToRight)
            .DefaultName(static () => MaterialText.TimePickerMinuteTextField).MaxLength(2).ClearButton(false)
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
            else
            {
                // Ours: leaving a valid single digit commits it, even when it could begin a second digit.
                _partialHour = false;
                FinishEdit();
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
            else
            {
                // Ours: leaving a valid single digit commits it, even when it could begin a second digit.
                _partialMinute = false;
                FinishEdit();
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
            CanShowPeriod ? BuildPeriodToggle(PeriodForm.Input) : null,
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
        string Error() => hour
            ? _24 ? MaterialText.TimePicker24HourError : MaterialText.TimePickerHourError
            : MaterialText.TimePickerMinuteError;
        string suffix = hour ? "hour" : "minute";
        TextNode label = Text(() => hour ? MaterialText.TimePickerHour : MaterialText.TimePickerMinute).TextStyle(MaterialTypography.BodySmall).Wrap()
            .Foreground(MaterialColors.OnSurfaceVariant)
            .Visible(() => Valid())
            .AccessibilityHidden()
            .TestId($"time-picker-input-{suffix}-label");
        TextNode errorText = Text(Error).TextStyle(MaterialTypography.BodySmall).Wrap()
            .Foreground(MaterialColors.Error)
            .Visible(() => !Valid())
            .Semantics(s => s.LiveRegion(LiveRegion.Polite, atomic: true))
            .AccessibleName(Error)
            .TestId($"time-picker-input-{suffix}-error");
        // Source: SupportingText: SupportLabelTop puts the text 7 pixels under the field, as wide as the field
        // (fillMaxWidth in a Column of the field's width), and minLines = 2 keeps two of its lines' height, so a range
        // that wraps moves nothing.
        return Stack(label, errorText).Width(MaterialTimePickerTokens.TimeSegmentWidth)
            .MinHeight(SupportingTextTop + 2 * SupportingTextLineHeight)
            .Padding(new Insets(0, SupportingTextTop, 0, 0));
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
    public bool IsInputValid => _inputValid.Value;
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
            FinishEdit();
            Refresh();
            FocusModeEntryAfterSwitch(value);
        }
    }
    /// <summary>Changes canonical time and synchronizes both editable fields.</summary>
    public void SetTime(TimeOnly value)
    {
        _set(value);
        _partialHour = _partialMinute = false;
        _hourDraft.Value = FormatHour(value);
        _minuteDraft.Value = FormatDigits(value.Minute, 2);
        _inputValid.Value = true;
        FinishEdit();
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
    // Source: TimePicker.kt shows the hour with toLocalString(minDigits = 2) on either clock, in the readout and the field.
    private string FormatHour(TimeOnly time)
    {
        int hour = _24 ? time.Hour : time.Hour % 12 == 0 ? 12 : time.Hour % 12;
        return FormatDigits(hour, 2);
    }

    // Source: the material3 strings m3c_time_picker_hour_selection and m3c_time_picker_minute_selection, which TimeSelector
    // and TimeScrollImpl's fields are described by.
    private static string SelectionName(MaterialTimePickerPart part) =>
        part == MaterialTimePickerPart.Hour ? MaterialText.TimePickerHourSelection : MaterialText.TimePickerMinuteSelection;

    /// <summary>The hour as the clock shows it, hourForDisplay, or the minute.</summary>
    private int DisplayedValue(MaterialTimePickerPart part)
    {
        TimeOnly time = _get();
        if (part == MaterialTimePickerPart.Minute)
            return time.Minute;
        return _24 ? time.Hour : time.Hour % 12 == 0 ? 12 : time.Hour % 12;
    }

    // Source: TimePicker.kt, numberContentDescription, with the material3 strings m3c_time_picker_minute_suffix,
    // m3c_time_picker_hour_24h_suffix and m3c_time_picker_hour_suffix.
    private string NumberDescription(MaterialTimePickerPart part, int number)
    {
        string digits = FormatDigits(number, 1);
        return part == MaterialTimePickerPart.Minute ? MaterialText.TimePickerMinuteSuffix(digits)
            : _24 ? MaterialText.TimePicker24HourSuffix(digits) : MaterialText.TimePickerHourSuffix(digits);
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
        Localize(value.ToString(digits == 2 ? "00" : "0", CultureInfo.InvariantCulture));

    private string Localize(string text) => _options.Digits is { } digits
        ? MaterialDigits.Localize(text, digits)
        : _locale.Value.Dates.LocalizeDigits(text);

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
        // Source: TimePickerTextField's cursorBrush, colorScheme.primary. Ours: Compose fades the brush out over the top
        // and bottom tenth of the line; Fuju's caret is one colour over the line.
        field.Foreground(foreground).CaretColor(MaterialColors.Primary).Background(Color.Transparent)
            .Border(0, Color.Transparent);
    }
    private const float SupportingTextTop = 7;
    // Source: TimeInputTokens.TimeFieldSupportingTextFont, bodySmall, whose line is 16 high.
    private const float SupportingTextLineHeight = 16;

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

        return NamePeriodGroup(new MaterialTimePickerPeriodLayout(Period(true), Period(false), width, visualHeight, gap))
            .Visible(() => !_24);
    }

    // Source: TimePicker.kt, PeriodToggleImpl: the pair is a selectableGroup described by the material3 string
    // m3c_time_picker_period_toggle_description.
    private static T NamePeriodGroup<T>(T group) where T : Node =>
        group.Role(SemanticRole.RadioGroup).DefaultName(static () => MaterialText.TimePickerPeriodToggle);

    /// <summary>
    /// SideControlColumn: the period items and the form toggle in one column beside the wheels of a picker that shows its own
    /// toggle. Each period is SideControlItem's ToggleButton, 40 tall and at least 40 wide with 4 pixels either side of its
    /// label, a circle that becomes a 12-pixel rounded square when checked.
    /// </summary>
    private MaterialTimePickerSideControlLayout BuildSideControlColumn(Node toggle)
    {
        if (!CanShowPeriod)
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
            height, Align.Center).Visible(() => !_24);
        return new MaterialTimePickerSideControlLayout(Item(true), Item(false), toggle)
            .Semantics(s =>
            {
                if (!_24)
                    s.Role(SemanticRole.RadioGroup).Name(MaterialText.TimePickerPeriodToggle);
            });
    }

    // Source: PeriodToggleImpl: PeriodSelectorLabelTextFont, in bold while its period is the current one.
    private TextNode PeriodLabel(bool morning) =>
        Text(() => morning ? AmDesignator : PmDesignator).TextStyle(() => IsPeriod(morning)
            ? MaterialTypography.TitleMediumEmphasized : MaterialTypography.TitleMedium);

    private bool IsPeriod(bool morning) => morning ? _get().Hour < 12 : _get().Hour >= 12;

    // Ours: each period is a radio button, and the arrow keys move the choice between the two, as a radio group's do on
    // the desktop. PeriodToggleImpl's items are ToggleButtons, whose role is Role.Checkbox, marked selected; a click on the
    // checked one changes nothing, which a checkbox's role does not say.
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
            .AccessibleName(() => morning ? AmDesignator : PmDesignator)
            .TestId($"time-picker-period-{suffix}-{(morning ? "am" : "pm")}")
            .OnFocusChanged(focused => _periodFocused = focused)
            .OnControlKeyDown(OnPeriodKeyDown);

    /// <summary>
    /// The scrolling form: two wheels, hours on the left and minutes on the right, with the period beside them on a 12-hour
    /// clock — TimeScroll's layout. The wheels and the clock read and write the same time, so switching forms keeps it.
    /// </summary>
    private Node BuildScrollBranch()
    {
        _hourScroll = new MaterialScrollFieldState(_24 ? 24 : 12, HourWheelIndex(_get()));
        _minuteScroll = new MaterialScrollFieldState(60, _get().Minute);
        _hourScroll.SelectedChanged += index => CommitWheelTime(MaterialTimePickerPart.Hour, index);
        _minuteScroll.SelectedChanged += index => CommitWheelTime(MaterialTimePickerPart.Minute, index);
        // Source: TimeScrollImpl: beside a side control column the fields are UncontainedTimeFieldHeight, 136, with
        // 60-pixel options; on their own, as in the dialog, VibrantTimeFieldHeight, 120, with ScrollFieldDefaults' 52.
        float fieldHeight = _inlineToggles ? MaterialTimePickerTokens.ScrollFieldHeight
            : MaterialTimePickerTokens.ScrollFieldContainedHeight;
        float itemHeight = _inlineToggles ? MaterialTimePickerTokens.ScrollFieldItemHeight
            : MaterialTimePickerTokens.ScrollFieldContainedItemHeight;
        MaterialScrollFieldNode hours = _hourScrollField = MaterialUI.ScrollField(_hourScroll, HourWheelLabel,
                SelectionName(MaterialTimePickerPart.Hour), itemHeight, fieldHeight)
            .AccessibleName(static () => SelectionName(MaterialTimePickerPart.Hour))
            .Semantics(s => s.Value(NumberDescription(MaterialTimePickerPart.Hour, DisplayedValue(MaterialTimePickerPart.Hour))))
            .Width(MaterialTimePickerTokens.ScrollFieldWidth).TestId("time-picker-scroll-hour");
        hours.FirstOptionValue = _24 ? 0 : 1;
        MaterialScrollFieldNode minutes = _minuteScrollField =
            MaterialUI.ScrollField(_minuteScroll, index => FormatDigits(index, 2),
                SelectionName(MaterialTimePickerPart.Minute), itemHeight, fieldHeight)
            .AccessibleName(static () => SelectionName(MaterialTimePickerPart.Minute))
            .Semantics(s => s.Value(NumberDescription(MaterialTimePickerPart.Minute, DisplayedValue(MaterialTimePickerPart.Minute))))
            .Width(MaterialTimePickerTokens.ScrollFieldWidth).TestId("time-picker-scroll-minute");
        // Source: TimeScrollImpl pads a SideControlColumn by PeriodTogglePaddingSmall, 4, and the period pair by
        // VibrantPeriodTogglePadding, 8.
        Node? side = _inlineToggles
            ? Stack(BuildSideControlColumn(BuildScrollToggle(MaterialTimePickerDisplayMode.Input)))
                .Padding(new Insets(MaterialTimePickerTokens.PeriodToggleGap, 0, 0, 0))
            : !CanShowPeriod ? null
            : Stack(BuildPeriodToggle(PeriodForm.Scroll)).Visible(() => !_24)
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

    // Source: TimePicker.kt, TimeScrollImpl writes only the part the user changed. The other
    // wheel may be turning past an option that was never selected.
    private void CommitWheelTime(MaterialTimePickerPart part, int index)
    {
        if (_syncingScroll)
            return;
        TimeOnly time = _get();
        if (part == MaterialTimePickerPart.Minute)
            SetTime(new TimeOnly(time.Hour, index));
        else
        {
            int hour = _24 ? index : ((index + 1) % 12) + (time.Hour >= 12 ? 12 : 0);
            SetTime(new TimeOnly(hour, time.Minute));
        }
    }

    /// <summary>Moves the wheels to a time supplied by the dial, the text fields or the caller.</summary>
    private void SyncScrollFields()
    {
        if (_hourScroll is null || _minuteScroll is null)
            return;
        TimeOnly time = _get();
        // Ours: retarget either spring immediately. The minute guard in TimeScrollImpl would
        // lose the caller's last change if it arrived while the first one was animating.
        _syncingScroll = true;
        try
        {
            int hour = HourWheelIndex(time);
            if (_hourScroll.TargetIndex != hour)
                _hourScroll.ScrollToOption(hour);
            if (_minuteScroll.TargetIndex != time.Minute)
                _minuteScroll.ScrollToOption(time.Minute);
        }
        finally
        {
            _syncingScroll = false;
        }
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
        string Name() => toInput ? MaterialText.TimePickerToggleKeyboard : MaterialText.TimePickerToggleTouch;
        return MaterialIconButton.Standard(Name, toInput ? MaterialTimePickerIcons.Keyboard : MaterialTimePickerIcons.Schedule,
                () => Mode = targetMode)
            .TestId(toInput ? "time-picker-mode-toggle-input" : "time-picker-mode-toggle-picker");
    }

    /// <summary>
    /// TimePickerDialogDefaults.ScrollDisplayModeToggle: the keyboard while the wheels are shown, the swipe-vertical glyph while
    /// text input is — the pair Input and Scroll switch between.
    /// </summary>
    private Node BuildScrollToggle(MaterialTimePickerDisplayMode targetMode)
    {
        bool toInput = targetMode == MaterialTimePickerDisplayMode.Input;
        string Name() => toInput ? MaterialText.TimePickerToggleKeyboard : MaterialText.TimePickerToggleScroll;
        return MaterialIconButton.Standard(Name, toInput ? MaterialTimePickerIcons.Keyboard : MaterialTimePickerIcons.SwipeVertical,
                () => Mode = targetMode)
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
        int displayedHour = ParseInput(digits);
        int count = MaterialDigits.Normalize(digits)!.Length;
        bool completeHour = count == 2 && IsValidDisplayedHour(displayedHour);
        bool oneDigitTwelveHour = !_24 && count == 1 && displayedHour is >= 2 and <= 9;
        _partialHour = !completeHour && !oneDigitTwelveHour;
        FinishEdit();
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
        _partialMinute = MaterialDigits.Normalize(digits)!.Length != 2;
        FinishEdit();
    }
    private string FilterDigits(string value)
    {
        string? digits = MaterialDigits.Normalize(value);
        if (digits is null)
        {
            var result = new System.Text.StringBuilder(2);
            for (int i = 0; i < value.Length; i++)
            {
                int digit = CharUnicodeInfo.GetDecimalDigitValue(value, i);
                if (digit >= 0)
                    result.Append((char)('0' + digit));
                if (char.IsSurrogatePair(value, i))
                    i++;
            }
            digits = result.ToString();
        }
        return Localize(digits.Length > 2 ? digits[..2] : digits);
    }
    private static int ParseInput(string text) => MaterialTimePickerState.TryParseDigits(text, out int value) ? value : -1;
    private bool IsValidDisplayedHour(int hour) => hour >= 0 && hour <= (_24 ? 23 : 12);
    // Source: TimePicker.kt, PeriodToggleImpl uses Strings.TimePickerAM and Strings.TimePickerPM.
    private string AmDesignator => string.IsNullOrWhiteSpace(_options.Format?.AMDesignator)
        ? MaterialText.TimePickerAM : _options.Format.AMDesignator;
    private string PmDesignator => string.IsNullOrWhiteSpace(_options.Format?.PMDesignator)
        ? MaterialText.TimePickerPM : _options.Format.PMDesignator;
    /// <summary>
    /// Whether a dial label is the one the hand points at. TimePicker.kt draws that number in the selected label role,
    /// OnPrimary over the primary handle, and the rest in OnSurface.
    /// </summary>
    private bool IsDialNumberSelected(int place, MaterialTimePickerPart part) => part == MaterialTimePickerPart.Hour
        ? place % 12 == _get().Hour % 12 && (!_24 || (place >= 12) == (_get().Hour >= 12))
        // Ours: the number nearest the hand takes the selected role whole (closestMinute = round(minute / 5f) * 5 % 60, as
        // ClockText.isTheSelectedValue reckons it for focus). drawSelector instead recolours the pixels of a number the
        // handle covers, by blend mode, so a number half under the handle is half in each colour there.
        : place == ClosestMinutePlace(_get().Minute);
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

    // Source: TimePicker.kt, PeriodToggleImpl: onClick = { if (state.isPm && state.isHourInputValid) state.hour -= 12 }, and
    // the reverse for PM. A period that is already the current one, or an hour field that holds no valid hour, changes
    // nothing, and only the hour changes: a minute field's text stays as it was typed.
    private void SetPeriod(bool pm)
    {
        TimeOnly time = _get();
        if ((time.Hour >= 12) == pm || !IsHourInputValid())
            return;
        var value = new TimeOnly(time.Hour % 12 + (pm ? 12 : 0), time.Minute);
        _set(value);
        Refresh();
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
    private Node BuildSegment(TextNode text, MaterialTimePickerPart part)
    {
        StackLayout visual = Stack(text).AlignItems(Align.Center).Width(96).Height(80)
            .Style(() => Segment == part ? MaterialTimePickerStyles.Segment : MaterialTimePickerStyles.UnselectedSegment);
        // The selector's Surface clips to its own shape; a Full clip would draw the state layer as a stadium over the
        // rounded container and read as a shadow.
        var ripple = new MaterialRipple(MaterialTimePickerTokens.Selected, MaterialCorners.Small)
        {
            ContentColorSource = () => Segment == part ? MaterialTimePickerTokens.SelectedText : MaterialTimePickerTokens.UnselectedText,
        };
        // Source: TimePicker.kt, TimeSelector: role RadioButton, described by TimePickerHourSelection or
        // TimePickerMinuteSelection, selected while its part is the one being chosen, and its text described by
        // numberContentDescription.
        return ripple.Wrap(visual).Clickable(() =>
            {
                Select(part);
                ActivateDial();
            })
            .OnFocusChanged(focused =>
            {
                if (focused)
                    _dialFocusable = false;
            })
            .AccessibleName(() => SelectionName(part))
            .Role(SemanticRole.RadioButton)
            .Semantics(s => s.Selected(Segment == part).Value(NumberDescription(part, DisplayedValue(part))))
            .TestId(part == MaterialTimePickerPart.Hour ? "time-picker-segment-hour" : "time-picker-segment-minute");
    }

    private void ValidateInput()
    {
        _editingInput = true;
        try
        {
            ValidateInputCore();
            // The time this edit set is the fields' own: nothing is written back into them for it.
            _syncedHour = _get().Hour;
            _syncedMinute = _get().Minute;
        }
        finally
        {
            _editingInput = false;
        }

        UpdateInputAppearance();
    }

    private void ValidateInputCore()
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

    private void Refresh()
    {
        _dial.Retarget();
        FocusSelectedDialNumber();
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
    // Source: TimePicker.kt, TimeInputImpl: LaunchedEffect(timePickerState.hour) rewrites the hour field's text and
    // LaunchedEffect(timePickerState.minute) the minute field's, each only for a change of its own part that did not come
    // from the field's own edit (userOverride). So a minute left out of range stays as typed when the period changes.
    private void SyncInputDrafts()
    {
        TimeOnly time = _get();
        bool replaced = false;
        if (time.Hour != _syncedHour)
        {
            _syncedHour = time.Hour;
            string hour = FormatHour(time);
            if (!_editingInput)
            {
                replaced = true;
                _partialHour = false;
                _hourDraft.Value = hour;
                _inputValid.Value = IsMinuteInputValid();
            }
        }

        if (time.Minute != _syncedMinute)
        {
            _syncedMinute = time.Minute;
            string minute = FormatDigits(time.Minute, 2);
            if (!_editingInput)
            {
                replaced = true;
                _partialMinute = false;
                _minuteDraft.Value = minute;
                _inputValid.Value = IsHourInputValid();
            }
        }
        if (replaced)
            FinishEdit();
    }

    private void OnBoundMode(int value)
    {
        if (_mode.Value == value)
            return;
        _mode.Value = (byte)value;
        FinishEdit();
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
    protected override void DescribeSemantics(SemanticsBuilder semantics)
    {
        UiDateFormats dates = _locale.Value.Dates;
        DateTimeFormatInfo format = _options.Format ?? dates.Format;
        string pattern = _options.Format is not null && MaterialTimePickerState.Uses24HourClock(format) == _24
            ? format.ShortTimePattern : dates.TimePattern(_24);
        semantics.Value(Localize(_get().ToString(pattern, format)));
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
