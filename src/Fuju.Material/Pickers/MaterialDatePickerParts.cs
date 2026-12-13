using Fuju.Accessibility;
using Fuju.Animation;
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
    private readonly float _minHeight;

    public MaterialDatePickerHeader(Node title, Node headlineRow, float minHeight)
    {
        _minHeight = minHeight;
        AddChild(title);
        AddChild(headlineRow);
        // Source: DateEntryContainer, HorizontalDivider(color = colors.dividerColor).
        AddChild(MaterialDivider.Horizontal());
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.MaxWidth;
        var loose = new Constraints(width, width, 0, float.PositiveInfinity);
        Size title = children[0].Measure(loose);
        Size row = children[1].Measure(loose);
        Size divider = children[2].Measure(loose);
        float height = MathF.Max(_minHeight, title.Height + row.Height + divider.Height);
        children[0].Place(0, 0);
        children[1].Place(0, height - divider.Height - row.Height);
        children[2].Place(0, height - divider.Height);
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
        _ = _spatial.AnimateTo(1, MaterialMotion.SpatialDefault);
        _ = _fadeIn.AnimateTo(1, _crossfade ? MaterialMotion.EffectsFast : MaterialMotion.EffectsDefault);
        _ = _fadeOut.AnimateTo(0, MaterialMotion.EffectsFast);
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
        Node Button(string name, VectorPath icon, MaterialDatePickerDisplayMode to) =>
            MaterialIconButton.Standard(name, icon, () => source.DisplayMode = to)
                .ToolTip(name)
                .TestId($"{testPrefix}-mode-toggle");
        return Stack(Show(() => source.DisplayMode == MaterialDatePickerDisplayMode.Picker,
                () => Button(MaterialDatePickerStrings.DatePickerSwitchToInputMode, MaterialDatePickerIcons.Edit, MaterialDatePickerDisplayMode.Input),
                () => Button(MaterialDatePickerStrings.DatePickerSwitchToCalendarMode, MaterialDatePickerIcons.DateRange, MaterialDatePickerDisplayMode.Picker)))
            .Padding(start: 0, top: 0, end: 12, bottom: 12);
    }

    /// <summary>The headline's row: the headline taking the room, the toggle after it, centred. Source: DateEntryContainer.</summary>
    public static Node HeadlineRow(Node headline, Node? toggle)
    {
        Node box = Stack(headline).Grow().AlignItems(Align.Start);
        return (toggle is null ? Row(box) : Row(box, toggle)).AlignItems(Align.Center);
    }

    /// <summary>What a typed date is refused for, or an empty string. Source: DateInput.kt, DateInputValidator.validate.</summary>
    public static string Validate(IMaterialDatePickerCalendarSource source, MaterialDateInputFormat format, DateOnly? date, int identifier)
    {
        if (date is not { } value)
        {
            return MaterialDatePickerStrings.DateInputInvalidForPattern(format.PatternWithDelimiters.ToUpperInvariant());
        }
        if (value.Year < source.FirstYear || value.Year > source.LastYear)
        {
            return MaterialDatePickerStrings.DateInputInvalidYearRange(
                MaterialDatePickerFormat.Number(source.FirstYear, source.DateFormat),
                MaterialDatePickerFormat.Number(source.LastYear, source.DateFormat));
        }
        if (!source.IsYearSelectable(value.Year) || !source.IsSelectable(value))
        {
            return MaterialDatePickerStrings.DateInputInvalidNotAllowed(MaterialDatePickerFormat.Headline(value, source.DateFormat));
        }
        if (identifier == MaterialDatePickerInput.StartDate && value > (source.End ?? DateOnly.MaxValue) ||
            identifier == MaterialDatePickerInput.EndDate && value < (source.Start ?? DateOnly.MinValue))
        {
            return MaterialDatePickerStrings.DateRangeInputInvalidRangeInput;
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
/// Ours: Fuju's editor has no output transformation, so the delimiters are part of the field's text; a delimiter that is
/// deleted takes the digit before it, as deleting across it does in the reference.
/// </remarks>
internal sealed class MaterialDatePickerInput
{
    public const int SingleDate = 0;
    public const int StartDate = 1;
    public const int EndDate = 2;

    private readonly IMaterialDatePickerCalendarSource _source;
    private readonly MaterialDateInputFormat _format;
    private readonly int _identifier;
    private readonly Action<DateOnly?> _onDate;
    private readonly Signal<string> _text;
    private readonly Signal<string> _error = new(string.Empty);
    private string _digits;

    public MaterialTextFieldNode Field { get; }

    /// <summary>What is wrong with the typed date, or an empty string; tracked.</summary>
    public string Error => _error.Value;

    public MaterialDatePickerInput(IMaterialDatePickerCalendarSource source, string label, int identifier,
        Func<DateOnly?> date, Action<DateOnly?> onDate, string testId)
    {
        _source = source;
        _format = MaterialDatePickerFormat.InputFormat(source.DateFormat);
        _identifier = identifier;
        _onDate = onDate;
        DateOnly? initial = Reactive.Untracked(date);
        _digits = initial is { } value ? MaterialDatePickerFormat.InputDigits(value, _format) : string.Empty;
        _text = new Signal<string>(_digits.Length == 0 ? string.Empty : MaterialDatePickerFormat.WithDelimiters(_digits, _format));

        string pattern = _format.PatternWithDelimiters.ToUpperInvariant();
        Field = MaterialTextField.Outlined(() => _text.Value, OnChanged);
        Field.LabelText = label;
        // Source: DateInputContent: the placeholder is the pattern in upper case, and the label is read with it.
        Field.PlaceholderText = pattern;
        Field.Editor.LengthLimit = _format.PatternWithDelimiters.Length;
        Field.Editor.AccessibleName($"{label}, {pattern}");
        Field.TestId(testId);
        Binding<string>.Start(Field, () => _error.Value, static (node, error) => ((MaterialTextFieldNode)node).ErrorText = error);
        // Source: DateInputTextField's LaunchedEffect(initialDateMillis): a date chosen elsewhere replaces the text.
        Binding<DateOnly?>.Start(Field, date, (_, selected) =>
        {
            if (selected is { } chosen && MaterialDatePickerFormat.InputDigits(chosen, _format) is var digits && digits != _digits)
            {
                _digits = digits;
                SetText(MaterialDatePickerFormat.WithDelimiters(digits, _format), int.MaxValue);
                _error.Value = string.Empty;
            }
        });
    }

    private void OnChanged(string value)
    {
        string previous = _text.Value;
        if (value == previous)
        {
            return;
        }
        string delimiter = _format.Delimiter.ToString();
        string raw = value.Replace(delimiter, "");
        int caret = Math.Clamp(Field.Editor.Selection.Caret, 0, value.Length);
        int digitsBeforeCaret = caret - Count(value.AsSpan(0, caret), _format.Delimiter);
        // Source: DateInputTransformation reverts a change that is too long or holds anything but digits.
        if (raw.Length > _format.PatternWithoutDelimiters.Length || !IsDigits(raw))
        {
            SetText(previous, int.MaxValue);
            return;
        }
        if (raw == _digits && value.Length < previous.Length)
        {
            // Only a delimiter went: take the digit before it, which is what the user deleted across.
            int at = 0;
            while (at < value.Length && value[at] == previous[at])
            {
                at++;
            }
            int digit = at - Count(previous.AsSpan(0, at), _format.Delimiter);
            if (digit > 0)
            {
                raw = raw.Remove(digit - 1, 1);
                digitsBeforeCaret = digit - 1;
            }
        }
        _digits = raw;
        string display = raw.Length == 0 ? string.Empty : MaterialDatePickerFormat.WithDelimiters(raw, _format);
        SetText(display, digitsBeforeCaret);
        Check(raw);
    }

    private void SetText(string display, int digitsBeforeCaret)
    {
        _text.Value = display;
        if (Field.Editor.Text == display)
        {
            return;
        }
        Field.Editor.Text = display;
        int caret = 0;
        for (int digits = 0; caret < display.Length && digits < digitsBeforeCaret; caret++)
        {
            if (display[caret] != _format.Delimiter)
            {
                digits++;
            }
        }
        // The caret goes past a delimiter that follows it, so the next digit is typed after the delimiter.
        while (caret < display.Length && display[caret] == _format.Delimiter)
        {
            caret++;
        }
        Field.Editor.Select(caret, caret);
    }

    /// <summary>Source: DateInputTransformation.transformInput and DateInputTextField's errorText.</summary>
    private void Check(string digits)
    {
        if (digits.Length < _format.PatternWithoutDelimiters.Length)
        {
            _error.Value = string.Empty;
            _onDate(null);
            return;
        }
        DateOnly? parsed = MaterialDatePickerFormat.ParseInput(digits, _format);
        string error = MaterialDatePickerParts.Validate(_source, _format, parsed, _identifier);
        _error.Value = error;
        _onDate(error.Length == 0 ? parsed : null);
    }

    private static int Count(ReadOnlySpan<char> text, char value)
    {
        int count = 0;
        foreach (char c in text)
        {
            if (c == value)
            {
                count++;
            }
        }
        return count;
    }

    private static bool IsDigits(string text)
    {
        foreach (char c in text)
        {
            if (!char.IsDigit(c))
            {
                return false;
            }
        }
        return true;
    }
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
