using Fuju.Accessibility;
using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The years of the range, three to a row, over the calendar: it opens scrolled to a row before the displayed year, with
/// the displayed year focused. Source: DatePicker.kt, YearPicker and Year, and DatePickerContent's AnimatedVisibility.
/// </summary>
internal sealed class MaterialDatePickerYears : Layout, IAnimator
{
    private readonly IMaterialDatePickerCalendarSource _source;
    private readonly ScrollViewNode _scroll;
    private readonly Node? _displayed;
    private readonly int _displayedYear;
    private AnimationClock? _clock;

    public MaterialDatePickerYears(IMaterialDatePickerCalendarSource source, Action<int> onYearSelected)
    {
        _source = source;
        _displayedYear = source.DisplayedMonth.Year;
        int currentYear = MaterialDatePickerFormat.Today.Year;
        var grid = new YearGrid();
        for (int year = source.FirstYear; year <= source.LastYear; year++)
        {
            Node cell = Year(source, year, year == _displayedYear, year == currentYear, onYearSelected);
            if (year == _displayedYear)
            {
                _displayed = cell;
            }
            grid.Add(cell);
        }
        // Source: YearPicker's background(colors.containerColor), inside its horizontal padding.
        _scroll = ScrollView(grid, ScrollAxes.Vertical).ScrollBars(false).Background(MaterialColors.SurfaceContainerHigh);
        AddChild(_scroll);
        // Source: the divider composed under the years, DatePickerContent.
        AddChild(MaterialDivider.Horizontal());
        this.Role(SemanticRole.Group).DefaultName(static () => MaterialText.DatePickerYearPickerPaneTitle).TestId("date-years");
    }

    private static Node Year(IMaterialDatePickerCalendarSource source, int year, bool selected, bool current, Action<int> onSelected)
    {
        string YearText() => source.Calendar.Current.Number(year);
        // Source: tokens/DatePickerModalTokens.kt, SelectionYearLabelTextFont.
        TextNode label = Text(YearText)
            .TextStyle(MaterialTypography.BodyLarge)
            .TextAlign(TextAlignment.Center)
            .AccessibilityHidden()
            .Style(MaterialDatePickerStyles.YearText(selected, current));
        Node content = Stack(label)
            .Width(MaterialDatePickerTokens.YearWidth).Height(MaterialDatePickerTokens.YearHeight)
            .AlignItems(Align.Center);
        // Source: DatePickerDefaults.colors, disabledSelectedYearContainerColor: SelectionYearSelectedContainerColor at
        // DisabledAlpha (0.38), drawn as the ripple's disabled fill.
        var ripple = new MaterialRipple(selected ? MaterialColors.OnPrimary : MaterialColors.OnSurface, MaterialCorners.Full)
        {
            DisabledFill = selected ? MaterialColors.Primary : default,
            DisabledFillOpacity = MaterialStateLayer.Disabled,
        };
        Node cell = ripple.Wrap(content)
            .Style(MaterialDatePickerStyles.YearContainer(selected, current))
            .Clickable(() => onSelected(year)).ClicksOnEnter()
            .Role(SemanticRole.Button)
            .DefaultName(() => MaterialText.DatePickerNavigateToYearDescription(YearText()))
            .Semantics(s => s.Selected(selected))
            .TestId($"date-year-{year}");
        label.InteractionStateFrom(cell);
        // Source: YearPicker, enabled = selectableDates.isSelectableYear(selectedYear).
        cell.IsEnabled = source.IsYearSelectable(year);
        return cell;
    }

    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        _clock?.Add(this);
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
    }

    /// <summary>
    /// In the frame after the first layout: the list starts a row before the displayed year
    /// (initialFirstVisibleItemIndex = displayedYear - yearRange.first - YearsInRow), and that year takes the focus
    /// (LaunchedEffect(currentYearFocusRequester)).
    /// </summary>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (!IsMounted)
        {
            return false;
        }
        int firstVisible = Math.Max(0, _displayedYear - _source.FirstYear - MaterialDatePickerTokens.YearsInRow);
        int row = firstVisible / MaterialDatePickerTokens.YearsInRow;
        _scroll.ScrollTo(0, row * (MaterialDatePickerTokens.YearHeight + MaterialDatePickerTokens.YearsVerticalPadding));
        if (_displayed is { IsEffectivelyEnabled: true })
        {
            _displayed.Focus();
        }
        return false;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.MaxWidth;
        float padding = MaterialDatePickerTokens.HorizontalPadding;
        Size divider = children[1].Measure(new Constraints(width, width, 0, float.PositiveInfinity));
        // Source: DatePickerContent: the years are as tall as the weekdays and the month, less the divider under them.
        float height = MaterialDatePickerTokens.CellSize * (MaterialDatePickerTokens.MaxCalendarRows + 1) - divider.Height;
        float inner = MathF.Max(0, width - padding * 2);
        children[0].Measure(new Constraints(inner, inner, height, height));
        children[0].Place(padding, 0);
        children[1].Place(0, height);
        return new Size(width, height + divider.Height);
    }

    /// <summary>Source: YearPicker's LazyVerticalGrid: GridCells.Fixed(YearsInRow), rows YearsVerticalPadding apart, each year 72 by 36 in its column.</summary>
    private sealed class YearGrid : Layout
    {
        public void Add(Node year) => AddChild(year);

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float width = constraints.MaxWidth;
            int columns = MaterialDatePickerTokens.YearsInRow;
            float column = width / columns;
            float pitch = MaterialDatePickerTokens.YearHeight + MaterialDatePickerTokens.YearsVerticalPadding;
            var year = new Constraints(MaterialDatePickerTokens.YearWidth, MaterialDatePickerTokens.YearWidth,
                MaterialDatePickerTokens.YearHeight, MaterialDatePickerTokens.YearHeight);
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                child.Measure(year);
                child.Place(i % columns * column + (column - MaterialDatePickerTokens.YearWidth) / 2, i / columns * pitch);
            }
            int rows = (children.Count + columns - 1) / columns;
            return new Size(width, MathF.Max(0, rows * pitch - MaterialDatePickerTokens.YearsVerticalPadding));
        }
    }
}

/// <summary>
/// The calendar with the years over it. The years grow down from the top, bottom edge first, and fade in from 0.6; they
/// shrink back and fade out. Source: DatePicker.kt, DatePickerContent's Box and AnimatedVisibility:
/// expandVertically + fadeIn(initialAlpha = 0.6f) and shrinkVertically + fadeOut, the size and the fade in on
/// DefaultEffects and the fade out on FastEffects; EnterExitTransition.kt's expandVertically expands from the bottom and clips.
/// </summary>
internal sealed class MaterialDatePickerYearOverlay : Layout
{
    private readonly Node _calendar;
    private readonly Func<Node> _buildYears;
    private readonly Signal<bool> _calendarCovered = new(false);
    private Reveal? _reveal;
    private bool _open;
    private Animated<float>? _size, _fade;
    private Effect? _frame;

    public MaterialDatePickerYearOverlay(Node calendar, Func<bool> isOpen, Func<Node> buildYears)
    {
        _calendar = calendar;
        _buildYears = buildYears;
        // Ours: the days under the open years are hidden, which keeps them out of the Tab order; the reference leaves
        // them composed and steers Tab around them with key handlers.
        calendar.Visible(() => !_calendarCovered.Value);
        AddChild(calendar);
        Binding<bool>.Start(this, isOpen, static (node, open) => ((MaterialDatePickerYearOverlay)node).Show(open));
    }

    private void Show(bool open)
    {
        if (open == _open)
        {
            return;
        }
        _open = open;
        AnimationClock? clock = WindowHost?.Clock;
        bool animate = clock is { ReducesMotion: false } && _size is not null;
        if (open)
        {
            if (_reveal is null)
            {
                _reveal = new Reveal(_buildYears());
                AddChild(_reveal);
            }
            if (animate)
            {
                _reveal.Fraction = MathF.Max(0, _size!.Value);
                // Source: fadeIn(initialAlpha = 0.6f).
                _fade!.SnapTo(MathF.Max(0.6f, _fade.Value));
                _ = _size.AnimateTo(1, MaterialMotionTokens.EffectsDefault.At(this));
                _ = _fade.AnimateTo(1, MaterialMotionTokens.EffectsDefault.At(this));
            }
            else
            {
                _size?.SnapTo(1);
                _fade?.SnapTo(1);
                _reveal.Fraction = 1;
                _reveal.Opacity(1);
                _calendarCovered.Value = true;
            }
        }
        else
        {
            _calendarCovered.Value = false;
            if (animate && _reveal is not null)
            {
                _ = _size!.AnimateTo(0, MaterialMotionTokens.EffectsDefault.At(this));
                _ = _fade!.AnimateTo(0, MaterialMotionTokens.EffectsFast.At(this));
            }
            else
            {
                _size?.SnapTo(0);
                _fade?.SnapTo(0);
                RemoveYears();
            }
        }
        InvalidateLayout();
    }

    private void RemoveYears()
    {
        if (_reveal is null)
        {
            return;
        }
        int index = IndexOfChild(_reveal);
        if (index >= 0)
        {
            RemoveChildAt(index);
        }
        _reveal = null;
    }

    protected override void OnMount()
    {
        AnimationClock? clock = WindowHost?.Clock;
        _size = Animated.Create(_open ? 1f : 0f, clock);
        _fade = Animated.Create(_open ? 1f : 0f, clock);
        _frame = Effect.Start(() =>
        {
            float size = _size.Value, fade = _fade.Value;
            Reactive.Untracked(() => { OnFrame(size, fade); return 0; });
        });
    }

    protected override void OnUnmount()
    {
        _frame?.Dispose();
        _frame = null;
        _size?.Stop();
        _fade?.Stop();
        _size = _fade = null;
    }

    private void OnFrame(float size, float fade)
    {
        if (_reveal is null)
        {
            return;
        }
        if (!_open && size == 0 && fade == 0)
        {
            RemoveYears();
            InvalidateLayout();
            return;
        }
        if (_open && size == 1 && fade == 1)
        {
            _calendarCovered.Value = true;
        }
        _reveal.Fraction = Math.Clamp(size, 0, 1);
        _reveal.Opacity(Math.Clamp(fade, 0, 1));
        _reveal.InvalidateLayout();
        InvalidateLayout();
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.MaxWidth;
        var loose = new Constraints(width, width, 0, float.PositiveInfinity);
        // Source: the years keep the height of the weekdays and the month (DatePickerContent's requiredHeight); the
        // hidden calendar still takes that room.
        float height = MaterialDatePickerTokens.CellSize * (MaterialDatePickerTokens.MaxCalendarRows + 1);
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            child.Measure(loose);
            child.Place(0, 0);
        }
        return new Size(width, height);
    }

    /// <summary>The clipped, growing bounds of the years, which stay at their bottom edge.</summary>
    private sealed class Reveal : Layout
    {
        public float Fraction { get; set; } = 1;

        public Reveal(Node years)
        {
            AddChild(years);
            this.Clip();
        }

        public new void InvalidateLayout() => base.InvalidateLayout();

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size full = children[0].Measure(constraints);
            float height = full.Height * Fraction;
            children[0].Place(0, height - full.Height);
            return new Size(full.Width, height);
        }
    }
}
