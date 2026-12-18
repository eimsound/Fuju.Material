using System.Text;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A picker's column: its header over its content, at least 360 wide, on the container colour. Source: DatePicker.kt,
/// DateEntryContainer.
/// </summary>
internal sealed class MaterialDatePickerContainer : Layout
{
    public MaterialDatePickerContainer(Node header, Node content)
    {
        AddChild(header);
        AddChild(content);
        // Source: DateEntryContainer's background(colors.containerColor); tokens/DatePickerModalTokens.kt, ContainerColor.
        this.Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: DateEntryContainer's sizeIn(minWidth = ContainerWidth); the months list fills the width offered.
        float width = float.IsFinite(constraints.MaxWidth)
            ? constraints.MaxWidth
            : MathF.Max(constraints.MinWidth, MaterialDatePickerTokens.ContainerWidth);
        LayoutChild header = children[0];
        LayoutChild content = children[1];
        Size headerSize = header.Measure(new Constraints(width, width, 0, float.PositiveInfinity));
        float room = float.IsFinite(constraints.MaxHeight)
            ? MathF.Max(0, constraints.MaxHeight - headerSize.Height)
            : float.PositiveInfinity;
        Size contentSize = content.Measure(new Constraints(width, width, 0, room));
        header.Place(0, 0);
        content.Place(0, headerSize.Height);
        return new Size(width, headerSize.Height + contentSize.Height);
    }
}

/// <summary>
/// The title over the headline's row and the divider, the title at the top and the rest at the bottom of at least the
/// header's minimum height. Source: DatePicker.kt, DatePickerHeader (a column arranged SpaceBetween) and
/// DateEntryContainer's headline row.
/// </summary>
internal sealed class MaterialDatePickerHeader : Layout
{
    private readonly bool _range;
    private readonly Node? _title;
    private readonly Node? _headline;
    private readonly Node? _toggle;

    /// <summary>The header, or <see langword="null"/> when it would have nothing in it.</summary>
    /// <remarks>Source: DatePicker.kt, DateEntryContainer: the divider is shown only with a title, a headline or a
    /// mode toggle.</remarks>
    public static Node? Create(Node? title, Node? headline, Node? toggle, bool range) =>
        title is null && headline is null && toggle is null ? null : new MaterialDatePickerHeader(title, headline, toggle, range);

    private MaterialDatePickerHeader(Node? title, Node? headline, Node? toggle, bool range)
    {
        _range = range;
        _title = title;
        _headline = headline;
        _toggle = toggle;
        if (title is not null)
            AddChild(title);
        if (headline is not null)
            AddChild(headline);
        if (toggle is not null)
            AddChild(toggle);
        // Source: DateEntryContainer, HorizontalDivider(color = colors.dividerColor).
        AddChild(MaterialDivider.Horizontal());
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int index = 0;
        int titleAt = _title is null ? -1 : index++;
        int headlineAt = _headline is null ? -1 : index++;
        int toggleAt = _toggle is null ? -1 : index++;
        float width = constraints.MaxWidth;
        var full = new Constraints(width, width, 0, float.PositiveInfinity);
        Size toggle = toggleAt >= 0 ? children[toggleAt].Measure(new Constraints(0, width, 0, float.PositiveInfinity)) : default;
        float beforeToggle = MathF.Max(0, width - toggle.Width);
        // Source: DatePicker.kt, DateEntryContainer places the toggle beside the headline.
        // Ours: keep every digit of the selected day. If the single date needs the full row,
        // put the toggle at the end of the title instead. A range already breaks between dates, and without a title
        // the headline keeps to the space before the toggle, as its weight(1f) does there.
        Size headline = headlineAt >= 0
            ? children[headlineAt].Measure(new Constraints(0, _range || titleAt < 0 ? beforeToggle : width, 0,
                float.PositiveInfinity))
            : default;
        bool besideTitle = toggleAt >= 0 && titleAt >= 0 && !_range && headline.Width > beforeToggle;
        float titleWidth = besideTitle ? beforeToggle : width;
        Size title = titleAt >= 0 ? children[titleAt].Measure(new Constraints(titleWidth, titleWidth, 0, float.PositiveInfinity)) : default;
        LayoutChild rule = children[children.Count - 1];
        Size divider = rule.Measure(full);
        float first = besideTitle ? MathF.Max(title.Height, toggle.Height) : title.Height;
        float last = besideTitle ? headline.Height : MathF.Max(headline.Height, toggle.Height);
        // Source: DatePicker.kt, DatePickerHeader: the minimum height applies only with a title.
        float minimum = titleAt < 0 ? 0 : _range ? MaterialDatePickerTokens.RangeHeaderMinHeight : MaterialDatePickerTokens.HeaderMinHeight;
        float height = MathF.Max(minimum, first + last + divider.Height);
        float y = height - divider.Height - last;
        if (titleAt >= 0)
            children[titleAt].Place(0, 0);
        if (headlineAt >= 0)
            children[headlineAt].Place(0, y + (last - headline.Height) / 2);
        // Source: DateEntryContainer: the toggle sits at the row's end, with or without a headline.
        if (toggleAt >= 0)
            children[toggleAt].Place(beforeToggle, besideTitle ? 0 : y + (last - toggle.Height) / 2);
        rule.Place(0, height - divider.Height);
        return new Size(width, height);
    }
}

/// <summary>
/// Shows the form of the display mode and animates from one to the other.
/// </summary>
/// <remarks>
/// Source: DatePicker.kt, SwitchableDateEntryContent's AnimatedContent: to the input, the field slides in from its own
/// height below and fades in while the calendar fades out and slides 48 up; to the calendar, it slides in from 48 above
/// and fades in while the field slides out by its height and fades; the height follows on a clipping SizeTransform.
/// Slides and size are on DefaultSpatial, the fade in on DefaultEffects, the fade out on FastEffects.
/// DateRangePicker.kt's SwitchableDateEntryContent is a Crossfade on FastEffects instead.
/// </remarks>
internal sealed class MaterialDatePickerModeSwitcher : Layout
{
    private readonly Func<bool, Node> _build;
    private readonly bool _crossfade;
    private bool _input;
    private Node _current;
    private Node? _outgoing;
    private Animated<float>? _spatial, _fadeIn, _fadeOut;
    private Effect? _frame;

    public MaterialDatePickerModeSwitcher(IMaterialDatePickerCalendarSource source,
        Func<bool, Node> build, bool crossfade)
    {
        _build = build;
        _crossfade = crossfade;
        _input = Reactive.Untracked(() => source.DisplayMode == MaterialDatePickerDisplayMode.Input);
        _current = build(_input);
        AddChild(_current);
        this.Clip();
        Binding<bool>.Start(this, () => source.DisplayMode == MaterialDatePickerDisplayMode.Input,
            static (node, input) => ((MaterialDatePickerModeSwitcher)node).Show(input));
    }

    private void Show(bool input)
    {
        if (input == _input)
        {
            return;
        }
        _input = input;
        DropOutgoing();
        _outgoing = _current;
        _current = _build(input);
        AddChild(_current);
        AnimationClock? clock = WindowHost?.Clock;
        if (clock is null || clock.ReducesMotion || _spatial is null)
        {
            DropOutgoing();
            InvalidateLayout();
            return;
        }
        _spatial.SnapTo(0);
        _fadeIn!.SnapTo(0);
        _fadeOut!.SnapTo(1);
        _current.Opacity(0);
        _ = _spatial.AnimateTo(1, MaterialMotionTokens.SpatialDefault.At(this));
        _ = _fadeIn.AnimateTo(1, _crossfade ? MaterialMotionTokens.EffectsFast.At(this) : MaterialMotionTokens.EffectsDefault.At(this));
        _ = _fadeOut.AnimateTo(0, MaterialMotionTokens.EffectsFast.At(this));
        InvalidateLayout();
    }

    private void DropOutgoing()
    {
        if (_outgoing is null)
        {
            return;
        }
        int index = IndexOfChild(_outgoing);
        if (index >= 0)
        {
            RemoveChildAt(index);
        }
        _outgoing = null;
        _current.Opacity(1);
    }

    protected override void OnMount()
    {
        AnimationClock? clock = WindowHost?.Clock;
        _spatial = Animated.Create(1f, clock);
        _fadeIn = Animated.Create(1f, clock);
        _fadeOut = Animated.Create(0f, clock);
        _frame = Effect.Start(() =>
        {
            float spatial = _spatial.Value, fadeIn = _fadeIn.Value, fadeOut = _fadeOut.Value;
            Reactive.Untracked(() => { OnFrame(spatial, fadeIn, fadeOut); return 0; });
        });
    }

    protected override void OnUnmount()
    {
        _frame?.Dispose();
        _frame = null;
        _spatial?.Stop();
        _fadeIn?.Stop();
        _fadeOut?.Stop();
        _spatial = _fadeIn = _fadeOut = null;
        DropOutgoing();
    }

    private void OnFrame(float spatial, float fadeIn, float fadeOut)
    {
        if (_outgoing is null)
        {
            return;
        }
        if (spatial == 1 && fadeIn == 1 && fadeOut == 0)
        {
            DropOutgoing();
        }
        else
        {
            _current.Opacity(Math.Clamp(fadeIn, 0, 1));
            _outgoing.Opacity(Math.Clamp(fadeOut, 0, 1));
        }
        InvalidateLayout();
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.MaxWidth;
        var each = new Constraints(width, width, 0, constraints.MaxHeight);
        Size current = default, outgoing = default;
        int currentIndex = -1, outgoingIndex = -1;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, _current))
            {
                current = child.Measure(each);
                currentIndex = i;
            }
            else
            {
                outgoing = child.Measure(each);
                outgoingIndex = i;
            }
        }
        if (outgoingIndex < 0)
        {
            children[currentIndex].Place(0, 0);
            return new Size(width, current.Height);
        }
        if (_crossfade)
        {
            // Source: Crossfade stacks the two forms in a Box: the taller one sets the height until the other has gone.
            children[currentIndex].Place(0, 0);
            children[outgoingIndex].Place(0, 0);
            return new Size(width, MathF.Max(current.Height, outgoing.Height));
        }
        float t = _spatial?.Value ?? 1;
        float parallax = -MaterialDatePickerTokens.ModeParallax;
        bool toInput = _input;
        float enterFrom = toInput ? current.Height : parallax;
        float exitTo = toInput ? parallax : outgoing.Height;
        children[currentIndex].Place(0, enterFrom * (1 - t));
        children[outgoingIndex].Place(0, exitTo * t);
        return new Size(width, MathF.Max(0, outgoing.Height + (current.Height - outgoing.Height) * t));
    }
}

/// <summary>Parts both pickers build their header and content from.</summary>
internal static class MaterialDatePickerParts
{
    /// <summary>Source: DatePicker.kt, DisplayModeToggleButton, in DatePickerModeTogglePadding (end 12, bottom 12).</summary>
    public static Node ModeToggle(IMaterialDatePickerCalendarSource source, string testPrefix)
    {
        Node Button(Func<string> name, VectorPath icon, MaterialDatePickerDisplayMode to) =>
            MaterialIconButton.Standard(name, icon, () => source.DisplayMode = to)
                .ToolTip(() => Text(name).Wrap())
                .TestId($"{testPrefix}-mode-toggle");
        return Stack(Show(() => source.DisplayMode == MaterialDatePickerDisplayMode.Picker,
                () => Button(static () => MaterialText.DatePickerSwitchToInputMode, MaterialDatePickerIcons.Edit, MaterialDatePickerDisplayMode.Input),
                () => Button(static () => MaterialText.DatePickerSwitchToCalendarMode, MaterialDatePickerIcons.DateRange, MaterialDatePickerDisplayMode.Picker)))
            .Padding(start: 0, top: 0, end: 12, bottom: 12);
    }

    /// <summary>What a typed date is refused for, or an empty string. Source: DateInput.kt, DateInputValidator.validate.</summary>
    public static string Validate(IMaterialDatePickerCalendarSource source, MaterialDateInputFormat format, DateOnly? date, int identifier,
        MaterialCalendar calendar, MaterialText.Snapshot strings)
    {
        if (date is not { } value)
        {
            return strings.DateInputInvalidForPattern(format.PatternWithDelimiters.ToUpperInvariant());
        }
        if (value.Year < source.FirstYear || value.Year > source.LastYear)
        {
            return strings.DateInputInvalidYearRange(
                calendar.Number(source.FirstYear),
                calendar.Number(source.LastYear));
        }
        if (!source.IsYearSelectable(value.Year) || !source.IsSelectable(value))
        {
            return strings.DateInputInvalidNotAllowed(calendar.Headline(value));
        }
        if (identifier == MaterialDatePickerInput.StartDate && value > (source.End ?? DateOnly.MaxValue) ||
            identifier == MaterialDatePickerInput.EndDate && value < (source.Start ?? DateOnly.MinValue))
        {
            return strings.DateRangeInputInvalidRangeInput;
        }
        return string.Empty;
    }
}

/// <summary>
/// One date typed as digits into an outlined field: delimiters appear by themselves, every change is checked, and what
/// is wrong with a complete date is the field's supporting text. Source: DateInput.kt, DateInputTextField,
/// DateInputTransformation and DateOutputTransformation.
/// </summary>
/// <remarks>
/// The field's value is the digits in the interface's numbering system. The delimiters are only shown, so the caret, a
/// deletion and assistive technology move across them as in the reference.
/// </remarks>
internal sealed class MaterialDatePickerInput
{
    public const int SingleDate = 0;
    public const int StartDate = 1;
    public const int EndDate = 2;

    private readonly IMaterialDatePickerCalendarSource _source;
    private readonly int _identifier;
    private readonly Action<DateOnly?> _onDate;
    private readonly Signal<string> _text = new(string.Empty);
    private readonly Signal<string> _error = new(string.Empty);
    private MaterialDateInputFormat _format = null!;
    private MaterialCalendar _calendar;
    private UiLocale _locale = UiLocale.System;
    private string _digits = string.Empty;
    private bool _editing;
    private DateOnly? _selected;

    public MaterialTextFieldNode Field { get; }

    /// <summary>What is wrong with the typed date, or an empty string, tracked.</summary>
    public string Error => _error.Value;

    public MaterialDatePickerInput(IMaterialDatePickerCalendarSource source, Func<string> label, int identifier,
        Func<DateOnly?> date, Action<DateOnly?> onDate, string testId)
    {
        _source = source;
        _identifier = identifier;
        _onDate = onDate;
        _selected = Reactive.Untracked(date);
        // Source: DateInput.kt, DateInputTextField sets KeyboardType.Number, DateInputTransformation and
        // DateOutputTransformation.
        Field = MaterialTextField.Outlined(() => _text.Value, OnChanged).InputPurpose(TextInputPurpose.Number);
        Field.Editor.InputTransformation(Accept).OutputTransformation(ShowDelimiters);
        Field.TestId(testId);
        Binding<string>.Start(Field, () => _error.Value, static (node, error) => ((MaterialTextFieldNode)node).ErrorText = error);
        Binding<UiLocale>.Start(Field, static () => UiLocale.Current, (_, locale) =>
        {
            _locale = locale;
            Field.LabelText = label();
            if (!_editing)
                Present(_selected);
            else
            {
                DescribePattern();
                if (_error.Peek().Length > 0)
                    _error.Value = Validate(MaterialDatePickerFormat.ParseInput(_digits, _format));
            }
        });
        // Source: DateInputTextField's LaunchedEffect(initialDateMillis): a date chosen elsewhere replaces the text.
        Binding<DateOnly?>.Start(Field, date, (_, selected) =>
        {
            if (_selected == selected)
                return;
            _selected = selected;
            if (selected.HasValue || !_editing)
                Present(selected);
        });
    }

    // Ours: a draft has the parser with which the user started typing. Accepting a complete date or clearing
    // the field ends that edit. Reformat the date itself, never parse an earlier draft with the new pattern.
    private void Present(DateOnly? date)
    {
        _editing = false;
        _calendar = new MaterialCalendar(_source.Calendar, _locale);
        _format = MaterialDatePickerFormat.InputFormat(_calendar.Format);
        _digits = date is { } value ? MaterialDatePickerFormat.InputDigits(value, _format) : string.Empty;
        _text.Value = _calendar.Digits(_digits);
        _error.Value = string.Empty;
        DescribePattern();
        Field.Editor.InvalidateOutput();
    }

    private void DescribePattern()
    {
        // Source: DateInputContent: the placeholder is the pattern in upper case, and the label is read with it.
        string pattern = _format.PatternWithDelimiters.ToUpperInvariant();
        Field.PlaceholderText = pattern;
        Field.Editor.LengthLimit = _calendar.Digits("01234567").Length;
        Field.Editor.AccessibleName($"{Field.LabelText}, {pattern}");
    }

    // Source: DateInputTransformation reverts a change that is too long or holds anything but digits.
    private void Accept(TextFieldEdit edit)
    {
        if (MaterialDigits.Normalize(edit.Text) is not { } raw || raw.Length > _format.PatternWithoutDelimiters.Length)
            edit.Reject();
    }

    // Source: DateOutputTransformation inserts each delimiter once the digits reach its place. The reference inserts
    // the second into text that holds the first; here both index the digits.
    private void ShowDelimiters(TextOutputBuffer buffer)
    {
        int first = _format.PatternWithDelimiters.IndexOf(_format.Delimiter);
        int second = _format.PatternWithDelimiters.LastIndexOf(_format.Delimiter) - 1;
        int digits = CountDigits(buffer.Text);
        string delimiter = _format.Delimiter.ToString();
        if (first < 0 || first > digits)
            return;
        buffer.Insert(IndexOfDigit(buffer.Text, first), delimiter);
        if (second > first && second <= digits)
            buffer.Insert(IndexOfDigit(buffer.Text, second), delimiter);
    }

    // A digit of another numbering system may take two code units.
    private static int CountDigits(string text) => text.EnumerateRunes().Count();

    private static int IndexOfDigit(string text, int digit)
    {
        int index = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            if (digit-- == 0)
                break;
            index += rune.Utf16SequenceLength;
        }
        return index;
    }

    private void OnChanged(string value)
    {
        string previous = _text.Peek();
        if (value == previous)
            return;
        string? raw = MaterialDigits.Normalize(value);
        if (raw is null || raw.Length > _format.PatternWithoutDelimiters.Length)
            return;
        _digits = raw;
        _text.Value = _calendar.Digits(raw);
        bool complete = raw.Length == _format.PatternWithoutDelimiters.Length;
        DateOnly? parsed = complete ? MaterialDatePickerFormat.ParseInput(raw, _format) : null;
        string error = complete ? Validate(parsed) : string.Empty;
        _error.Value = error;
        _selected = error.Length == 0 ? parsed : null;
        _editing = raw.Length != 0 && !_selected.HasValue;
        if (!_editing)
            Present(_selected);
        _onDate(_selected);
    }

    private string Validate(DateOnly? date) =>
        // Ours: keep the draft's pattern but describe the rejected date in the current interface language.
        MaterialDatePickerParts.Validate(_source, _format, date, _identifier,
            new MaterialCalendar(_source.Calendar, _locale), MaterialText.For(_locale));
}

/// <summary>
/// The input form's fields in their padding; the first takes the focus a moment after the form appears. Source:
/// DateInput.kt, DateInputContent and DateInputTextField; DateRangeInput.kt, DateRangeInputContent.
/// </summary>
internal sealed class MaterialDatePickerInputHost : Layout, IAnimator
{
    private readonly MaterialDatePickerInput[] _inputs;
    private AnimationClock? _clock;
    private long _focusAt = -1;

    public MaterialDatePickerInputHost(params MaterialDatePickerInput[] inputs)
    {
        _inputs = inputs;
        foreach (MaterialDatePickerInput input in inputs)
        {
            AddChild(input.Field);
            // The bottom padding depends on whether an error shows.
            Binding<bool>.Start(this, () => input.Error.Length > 0,
                static (node, _) => ((MaterialDatePickerInputHost)node).InvalidateLayout());
        }
    }

    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        _focusAt = -1;
        _clock?.Add(this);
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
    }

    /// <summary>
    /// Source: DateInputTextField's LaunchedEffect: the field asks for the focus after MotionTokens.DurationMedium2, so
    /// that the form's entrance is not disturbed.
    /// </summary>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_focusAt < 0)
        {
            _focusAt = now.Ticks + TimeSpan.FromMilliseconds(MaterialDatePickerTokens.InputFocusDelayMilliseconds).Ticks;
        }
        if (now.Ticks < _focusAt)
        {
            return true;
        }
        if (IsMounted)
        {
            _inputs[0].Field.Editor.Focus();
        }
        return false;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.MaxWidth;
        float padding = MaterialDatePickerTokens.InputHorizontalPadding;
        float spacing = MaterialDatePickerTokens.RangeInputSpacing;
        // Source: DateRangeInputContent's row gives each field weight 0.5, 8 apart; DateInputContent's field fills.
        float each = MathF.Max(0, (width - padding * 2 - spacing * (children.Count - 1)) / children.Count);
        float height = 0;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            Size size = child.Measure(new Constraints(each, each, 0, float.PositiveInfinity));
            // Source: DateInputTextField's bottom padding: InputTextNonErroneousBottomPadding, less the supporting
            // text's own padding while an error shows. Ours: the reference's field always has its supporting slot, whose
            // top padding is what a field without an error is given here.
            float bottom = _inputs[i].Error.Length > 0
                ? MaterialDatePickerTokens.InputBottomPadding - MaterialDatePickerTokens.SupportingTopPadding
                : MaterialDatePickerTokens.InputBottomPadding + MaterialDatePickerTokens.SupportingTopPadding;
            child.Place(padding + i * (each + spacing), MaterialDatePickerTokens.InputTopPadding);
            height = MathF.Max(height, MaterialDatePickerTokens.InputTopPadding + size.Height + bottom);
        }
        return new Size(width, height);
    }
}
