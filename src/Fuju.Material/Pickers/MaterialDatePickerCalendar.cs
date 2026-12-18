using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// What one picker's calendar parts share: its state, the day cells now built, and how a day outside the months in view is
/// brought to the keyboard.
/// </summary>
internal sealed class MaterialDatePickerCalendarContext(IMaterialDatePickerCalendarSource source, string testPrefix)
{
    private readonly Dictionary<DateOnly, MaterialDatePickerDay> _cells = [];

    public IMaterialDatePickerCalendarSource Source { get; } = source;

    /// <summary>"date" or "range": the prefix of the parts' test ids.</summary>
    public string TestPrefix { get; } = testPrefix;

    /// <summary>The day the keyboard is on, or was last on.</summary>
    public DateOnly? FocusedDate { get; set; }

    /// <summary>Shows a day's month and then gives the day the focus; set by the months list.</summary>
    public Action<DateOnly>? Reveal { get; set; }

    /// <summary>Moves by a number of months; set by the single picker's pager, for PageUp and PageDown.</summary>
    public Action<int>? Page { get; set; }

    public void Register(MaterialDatePickerDay cell) => _cells[cell.Date] = cell;

    /// <summary>
    /// Gives a day the focus: now when its cell exists, or in the frame after the layout that builds its month.
    /// </summary>
    public void FocusWhenBuilt(DateOnly date, AnimationClock? clock)
    {
        if (CellFor(date) is { } cell)
        {
            cell.Focus();
        }
        else
        {
            clock?.Add(new FocusWaiter(this, date));
        }
    }

    private sealed class FocusWaiter(MaterialDatePickerCalendarContext context, DateOnly date) : IAnimator
    {
        private int _frames;

        public bool Tick(TimeSpan now, bool reduceMotion)
        {
            if (context.CellFor(date) is { } cell)
            {
                cell.Focus();
                return false;
            }
            return ++_frames < 30;
        }
    }

    public void Unregister(MaterialDatePickerDay cell)
    {
        if (_cells.TryGetValue(cell.Date, out MaterialDatePickerDay? current) && ReferenceEquals(current, cell))
        {
            _cells.Remove(cell.Date);
        }
    }

    public MaterialDatePickerDay? CellFor(DateOnly date) => _cells.GetValueOrDefault(date);

    /// <summary>
    /// Arrow keys move the focus a day or a week, over days that cannot be selected and into the next month.
    /// </summary>
    /// <remarks>
    /// Source: DatePicker.kt, dayOnKeyEvent: left and right go to the previous and next day, mirrored right to left, and
    /// from a month's first or last enabled day the list scrolls to the neighbouring month. Ours: up and down move a
    /// week, where the reference leaves them to the platform's directional focus search, and PageUp and PageDown turn
    /// the month.
    /// </remarks>
    public void HandleKey(KeyEventArgs e, bool isRightToLeft)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled)
        {
            return;
        }
        int delta = e.Key.Named switch
        {
            NamedKey.ArrowLeft => isRightToLeft ? 1 : -1,
            NamedKey.ArrowRight => isRightToLeft ? -1 : 1,
            NamedKey.ArrowUp => -MaterialDatePickerTokens.DaysInWeek,
            NamedKey.ArrowDown => MaterialDatePickerTokens.DaysInWeek,
            _ => 0,
        };
        if (delta == 0)
        {
            if (Page is not null && e.Key.Named is NamedKey.PageUp or NamedKey.PageDown)
            {
                Page(e.Key.Named == NamedKey.PageUp ? -1 : 1);
                e.Handled = true;
            }
            return;
        }
        if (FocusedDate is not { } current || CellFor(current) is not { IsFocused: true })
        {
            return;
        }
        DateOnly candidate = current;
        for (int i = 0; i < 366; i++)
        {
            int dayNumber = candidate.DayNumber + delta;
            if (dayNumber < 0 || dayNumber > DateOnly.MaxValue.DayNumber)
            {
                return;
            }
            candidate = DateOnly.FromDayNumber(dayNumber);
            if (candidate.Year < Source.FirstYear || candidate.Year > Source.LastYear)
            {
                return;
            }
            if (Source.IsSelectable(candidate))
            {
                e.Handled = true;
                Focus(candidate);
                return;
            }
        }
    }

    public void Focus(DateOnly date)
    {
        if (Reveal is not null)
        {
            Reveal(date);
        }
        else
        {
            CellFor(date)?.Focus();
        }
    }
}

/// <summary>The weekday letters over the months. Source: DatePicker.kt, WeekDays.</summary>
internal sealed class MaterialDatePickerWeekDays : Layout
{
    public MaterialDatePickerWeekDays(IMaterialDatePickerCalendarSource source)
    {
        for (int i = 0; i < MaterialDatePickerTokens.DaysInWeek; i++)
        {
            int index = i;
            // Source: tokens/DatePickerModalTokens.kt, WeekdaysLabelTextFont (BodyLarge) and WeekdaysLabelTextColor
            // (OnSurface); the description is the day's full name.
            AddChild(Text(() => source.Calendar.Current.NarrowName(index))
                .TextStyle(MaterialTypography.BodyLarge)
                .Foreground(MaterialColors.OnSurface)
                .TextAlign(TextAlignment.Center)
                .AccessibleName(() => source.Calendar.Current.Name(index)));
        }
        this.TestId("date-weekdays");
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = MaterialDatePickerMonth.WidthFor(constraints);
        float cell = MaterialDatePickerTokens.CellSize;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            var (x, column) = MaterialDatePickerMonth.ColumnFor(i, width, children.Grid);
            Size size = child.Measure(new Constraints(0, column, 0, cell));
            child.Place(x + (column - size.Width) / 2, (cell - size.Height) / 2);
        }
        return new Size(width, cell);
    }
}

/// <summary>One month's days in six rows of seven. Source: DatePicker.kt, Month.</summary>
internal sealed class MaterialDatePickerMonth : Layout
{
    private readonly MaterialDatePickerCalendarContext _context;
    private readonly DateOnly _month;
    private int _offset;
    private readonly int _days;

    public MaterialDatePickerMonth(MaterialDatePickerCalendarContext context, DateOnly month)
    {
        _context = context;
        _month = month;
        // Keep the day nodes, their selection and keyboard focus when the first column changes.
        Binding<int>.Start(this, () => MaterialDatePickerFormat.DaysFromStartOfWeek(month, context.Source.Calendar.Current.FirstDay),
            static (node, offset) =>
            {
                var grid = (MaterialDatePickerMonth)node;
                grid._offset = offset;
                grid.InvalidateLayout();
                grid.InvalidatePaint();
            });
        _days = DateTime.DaysInMonth(month.Year, month.Month);
        // Source: Month leaves the cells before the first and after the last day empty.
        for (int day = 0; day < _days; day++)
        {
            AddChild(new MaterialDatePickerDay(context, month.AddDays(day)));
        }
        if (context.Source.IsRange)
        {
            Binding<int>.Start(this, () => context.Source.SelectionRevision,
                static (node, _) => ((MaterialDatePickerMonth)node).InvalidatePaint());
        }
    }

    /// <summary>The width a row of days takes: what it is offered, or seven cells when that is unbounded.</summary>
    public static float WidthFor(Constraints constraints) => float.IsFinite(constraints.MaxWidth)
        ? constraints.MaxWidth
        : MathF.Max(constraints.MinWidth, MaterialDatePickerTokens.CellSize * MaterialDatePickerTokens.DaysInWeek);

    // Source: DatePicker.kt, Month and WeekDays use SpaceEvenly with 48 dp targets.
    // Ours: a parent may constrain the picker below 360. Share its inner width across the seven
    // columns, rounding their shared edges once so headings, hit targets and adjacent months agree.
    internal static (float X, float Width) ColumnFor(int index, float width, PixelGrid grid)
    {
        const int days = MaterialDatePickerTokens.DaysInWeek;
        const float cell = MaterialDatePickerTokens.CellSize;
        if (width >= cell * days)
        {
            float gap = (width - cell * days) / (days + 1);
            return (gap + index * (cell + gap), cell);
        }
        float left = grid.Round(index * width / days);
        return (left, grid.Round((index + 1) * width / days) - left);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = WidthFor(constraints);
        float cell = MaterialDatePickerTokens.CellSize;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            int index = _offset + i;
            var (x, column) = ColumnFor(index % MaterialDatePickerTokens.DaysInWeek, width, children.Grid);
            child.Measure(new Constraints(column, column, cell, cell));
            child.Place(x, index / MaterialDatePickerTokens.DaysInWeek * cell);
        }
        return new Size(width, MaterialDatePickerTokens.MonthHeight);
    }

    /// <summary>The strip behind a selected range's days. Source: DateRangePicker.kt, SelectedRangeInfo and drawRangeBackground.</summary>
    protected override void PaintContent(PaintContext context)
    {
        IMaterialDatePickerCalendarSource source = _context.Source;
        if (!source.IsRange || source.Start is not { } start || source.End is not { } end)
        {
            return;
        }
        DateOnly monthEnd = _month.AddDays(_days - 1);
        if (start > monthEnd || end < _month)
        {
            return;
        }
        bool firstIsSelectionStart = start >= _month;
        bool lastIsSelectionEnd = end <= monthEnd;
        int startItem = firstIsSelectionStart ? _offset + start.Day - 1 : _offset;
        int endItem = lastIsSelectionEnd ? _offset + end.Day - 1 : _offset + _days - 1;
        int x1 = startItem % MaterialDatePickerTokens.DaysInWeek, y1 = startItem / MaterialDatePickerTokens.DaysInWeek;
        int x2 = endItem % MaterialDatePickerTokens.DaysInWeek, y2 = endItem / MaterialDatePickerTokens.DaysInWeek;

        float width = Bounds.Size.Width;
        const float row = MaterialDatePickerTokens.CellSize;
        float item = Math.Min(row, width / MaterialDatePickerTokens.DaysInWeek);
        float layer = Math.Min(item, MaterialDatePickerTokens.DaySize);
        float verticalPadding = (row - layer) / 2;
        float space = (width - MaterialDatePickerTokens.DaysInWeek * item) / MaterialDatePickerTokens.DaysInWeek;
        float startX = x1 * (item + space) + (firstIsSelectionStart ? item / 2 : 0) + space / 2;
        float startY = y1 * row + verticalPadding;
        float endX = x2 * (item + space) + (lastIsSelectionEnd ? item / 2 : item) + space / 2;
        float endY = y2 * row + verticalPadding;
        bool rtl = IsRightToLeft;
        if (rtl)
        {
            startX = width - startX;
            endX = width - endX;
        }

        // Source: tokens/DatePickerModalTokens.kt, RangeSelectionActiveIndicatorContainerColor.
        Color color = context.Theme.Get(MaterialColors.SecondaryContainer);
        Fill(context, startX, startY, y1 == y2 ? endX - startX : rtl ? -startX : width - startX, layer, color);
        if (y1 != y2)
        {
            for (int y = y2 - y1 - 1; y >= 1; y--)
            {
                Fill(context, 0, startY + y * row, width, layer, color);
            }
            Fill(context, rtl ? width : 0, endY, rtl ? endX - width : endX, layer, color);
        }
    }

    private static void Fill(PaintContext context, float x, float y, float width, float height, Color color)
    {
        if (width < 0)
        {
            x += width;
            width = -width;
        }
        if (width > 0)
        {
            context.FillRect(new Rect(x, y, width, height), color);
        }
    }
}

/// <summary>One day: a 48 by 48 target around a 40 by 40 circle where space permits. Source: DatePicker.kt, Day.</summary>
internal sealed class MaterialDatePickerDay : Layout
{
    private readonly MaterialDatePickerCalendarContext _context;
    private readonly MaterialRipple _ripple;
    private readonly Node _visual;
    private readonly bool _today;
    private bool _pressed;
    private bool _keyboardPress;
    private Point? _pointerOrigin;

    public DateOnly Date { get; }

    public MaterialDatePickerDay(MaterialDatePickerCalendarContext context, DateOnly date)
    {
        _context = context;
        Date = date;
        _today = date == MaterialDatePickerFormat.Today;
        IMaterialDatePickerCalendarSource source = context.Source;

        // Source: tokens/DatePickerModalTokens.kt, DateLabelTextFont.
        TextNode label = Text(() => source.Calendar.Current.Number(date.Day))
            .TextStyle(MaterialTypography.BodyLarge)
            .TextAlign(TextAlignment.Center)
            .AccessibilityHidden()
            .Style(() => MaterialDatePickerStyles.DayLabel(IsSelected(), InRange(), _today));
        label.InteractionStateFrom(this);
        Node content = Stack(label)
            .Width(MaterialDatePickerTokens.DaySize).Height(MaterialDatePickerTokens.DaySize)
            .AlignItems(Align.Center);
        // Source: Surface.kt gives a clickable surface's ripple its content colour: the role on the container.
        _ripple = new MaterialRipple(MaterialColors.OnSurface, MaterialCorners.Full)
        {
            ContentColorSource = () => IsSelected() ? MaterialColors.OnPrimary : MaterialColors.OnSurface,
            // Source: DatePickerDefaults.colors, disabledSelectedDayContainerColor: DateSelectedContainerColor at
            // DisabledAlpha (0.38). An alias cannot carry the alpha, so the ripple's disabled fill draws it.
            DisabledFill = MaterialColors.Primary,
            DisabledFillOpacity = MaterialStateLayer.Disabled,
            DisabledFillShown = IsSelected,
        };
        _visual = _ripple.Wrap(content, this)
            .Style(() =>
            {
                _ = source.SelectionRevision;
                return MaterialDatePickerStyles.DayContainer(source.Start == date, source.End == date, _today);
            });
        _visual.InteractionStateFrom(this);
        AddChild(_visual);

        this.Clickable(() => source.Pick(date)).ClicksOnEnter()
            .Role(SemanticRole.Button)
            .AccessibleName(Describe)
            .Semantics(s => s.Selected(source.Start == date || source.End == date))
            .TestId($"{context.TestPrefix}-day-{date:yyyy-MM-dd}");
        this.OnFocusChanged(focused =>
        {
            if (focused)
            {
                context.FocusedDate = date;
            }
        });
        // The day takes the arrows itself: they would otherwise reach the months' list, which scrolls with them.
        this.OnControlKeyDown(e => context.HandleKey(e, IsRightToLeft), first: true);
        this.OnPointerPressed(e =>
        {
            if (!e.Handled && e.Button == PointerButton.Primary)
            {
                _pointerOrigin = new Point(e.Position.X - _visual.Bounds.X, e.Position.Y - _visual.Bounds.Y);
            }
        });
        this.OnKeyDown(e =>
        {
            if (!e.Handled && !e.IsRepeat && (e.Key == Key.Space || e.Key == Key.Enter))
            {
                _keyboardPress = true;
            }
        });
        AddInteractionFollower(new PressObserver(this));
        // Source: Month disables a day whose year or date the state's SelectableDates refuses.
        Binding<bool>.Start(this, () =>
        {
            _ = source.SelectionRevision;
            return source.IsSelectable(date);
        }, static (node, enabled) => ((Node)node).IsEnabled = enabled);
        Binding<bool>.Start(this, IsSelected, static (node, _) => ((Node)node).InvalidateSemantics());
    }

    private bool IsSelected()
    {
        _ = _context.Source.SelectionRevision;
        return _context.Source.Start == Date || _context.Source.End == Date;
    }

    private bool InRange()
    {
        IMaterialDatePickerCalendarSource source = _context.Source;
        _ = source.SelectionRevision;
        return source.IsRange && source.Start is { } start && source.End is { } end && Date >= start && Date <= end;
    }

    /// <summary>Source: DatePicker.kt, dayContentDescription, before the date read out in full.</summary>
    private string Describe()
    {
        IMaterialDatePickerCalendarSource source = _context.Source;
        _ = source.SelectionRevision;
        string? prefix = null;
        if (source.IsRange)
        {
            prefix = source.Start == Date ? MaterialText.DateRangePickerStartHeadline
                : source.End == Date ? MaterialText.DateRangePickerEndHeadline
                : InRange() ? MaterialText.DateRangePickerDayInRange
                : null;
        }
        if (_today)
        {
            prefix = prefix is null
                ? MaterialText.DatePickerTodayDescription
                : $"{prefix}, {MaterialText.DatePickerTodayDescription}";
        }
        string full = source.Calendar.Current.Description(Date);
        return prefix is null ? full : $"{prefix}, {full}";
    }

    protected override void OnMount() => _context.Register(this);

    protected override void OnUnmount() => _context.Unregister(this);

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild visual = children[0];
        float day = Math.Min(MaterialDatePickerTokens.DaySize, constraints.MaxWidth);
        Size size = visual.Measure(new Constraints(day, day, day, day));
        Size own = constraints.Constrain(new Size(MaterialDatePickerTokens.CellSize, MaterialDatePickerTokens.CellSize));
        visual.Place((own.Width - size.Width) / 2, (own.Height - size.Height) / 2);
        return own;
    }

    private void OnInteractionStateChanged()
    {
        bool pressed = IsEffectivelyEnabled && IsPressed;
        if (pressed == _pressed)
        {
            return;
        }
        _pressed = pressed;
        if (pressed)
        {
            Point centre = new(_visual.Bounds.Width / 2, _visual.Bounds.Height / 2);
            _ripple.Press(_keyboardPress ? centre : _pointerOrigin ?? centre);
        }
        else
        {
            _ripple.Release();
        }
        _keyboardPress = false;
        _pointerOrigin = null;
    }

    private sealed class PressObserver(MaterialDatePickerDay owner) : Node
    {
        protected override void OnStateSourceChanged() => owner.OnInteractionStateChanged();
    }
}

/// <summary>The calendar parts' styles, each built once.</summary>
internal static class MaterialDatePickerStyles
{
    private static Style? s_day, s_dayStart, s_dayEnd, s_dayToday;
    private static Style? s_label, s_labelSelected, s_labelToday, s_labelInRange;
    private static Style? s_year, s_yearSelected, s_yearCurrent;
    private static Style? s_yearLabel, s_yearLabelSelected, s_yearLabelCurrent;

    // Source: tokens/DatePickerModalTokens.kt, DateContainerShape (CornerFull); DatePickerColors.dayContainerColor is
    // transparent for a day that is not selected, and snaps.
    private static Style Day => s_day ??= new Style().CornerRadius(MaterialCorners.Full);

    // Source: DateSelectedContainerColor. Day animates the container of the first selected day only (animateChecked =
    // startDateSelected), on DefaultEffects.
    private static Style DayStart => s_dayStart ??= DisabledContainer(new Style().CornerRadius(MaterialCorners.Full)
        .Background(MaterialColors.Primary)
        .Transition(StyleProperties.Background, MaterialMotionTokens.EffectsDefault));

    private static Style DayEnd => s_dayEnd ??= DisabledContainer(new Style().CornerRadius(MaterialCorners.Full)
        .Background(MaterialColors.Primary));

    // Source: DateTodayContainerOutlineWidth and DateTodayContainerOutlineColor, on a day that is today and not selected.
    private static Style DayToday => s_dayToday ??= new Style().CornerRadius(MaterialCorners.Full)
        .Border(MaterialDatePickerTokens.TodayOutlineWidth, MaterialColors.Primary);

    public static Style DayContainer(bool isStart, bool isEnd, bool today) =>
        isStart ? DayStart : isEnd ? DayEnd : today ? DayToday : Day;

    // Source: DatePickerColors.dayContentColor: DateUnselectedLabelTextColor, animated on DefaultEffects; a disabled day
    // is the same role at DisabledAlpha.
    private static Style Label => s_label ??= Disabled(new Style().Foreground(MaterialColors.OnSurface)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));

    // Source: DateSelectedLabelTextColor.
    private static Style LabelSelected => s_labelSelected ??= Disabled(new Style().Foreground(MaterialColors.OnPrimary)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));

    // Source: DateTodayLabelTextColor.
    private static Style LabelToday => s_labelToday ??= Disabled(new Style().Foreground(MaterialColors.Primary)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));

    // Source: SelectionDateInRangeLabelTextColor; dayContentColor does not animate a day inside a range, and gives a
    // disabled one disabledDayContentColor (`inRange && !enabled`): the unselected role, on-surface, at DisabledAlpha.
    private static Style LabelInRange => s_labelInRange ??= new Style().Foreground(MaterialColors.OnSecondaryContainer)
        .Disabled(static s => s.Foreground(MaterialColors.OnSurface).Opacity(MaterialStateLayer.Disabled));

    public static Style DayLabel(bool selected, bool inRange, bool today) =>
        selected ? LabelSelected : inRange ? LabelInRange : today ? LabelToday : Label;

    // Source: SelectionYearStateLayerShape (CornerFull); DatePickerColors.yearContainerColor animates on DefaultEffects.
    private static Style Year => s_year ??= new Style().CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotionTokens.EffectsDefault);

    // Source: SelectionYearSelectedContainerColor.
    private static Style YearSelected => s_yearSelected ??= DisabledContainer(new Style().CornerRadius(MaterialCorners.Full)
        .Background(MaterialColors.Primary)
        .Transition(StyleProperties.Background, MaterialMotionTokens.EffectsDefault));

    // Source: DatePicker.kt, Year draws the day's outline around the current year when it is not selected.
    private static Style YearCurrent => s_yearCurrent ??= new Style().CornerRadius(MaterialCorners.Full)
        .Border(MaterialDatePickerTokens.TodayOutlineWidth, MaterialColors.Primary)
        .Transition(StyleProperties.Background, MaterialMotionTokens.EffectsDefault);

    public static Style YearContainer(bool selected, bool current) => selected ? YearSelected : current ? YearCurrent : Year;

    // Source: DatePickerColors.yearContentColor: SelectionYearUnselectedLabelTextColor, animated on DefaultEffects.
    private static Style YearLabel => s_yearLabel ??= Disabled(new Style().Foreground(MaterialColors.OnSurfaceVariant)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));

    // Source: SelectionYearSelectedLabelTextColor.
    private static Style YearLabelSelected => s_yearLabelSelected ??= Disabled(new Style().Foreground(MaterialColors.OnPrimary)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));

    // Source: currentYearContentColor is DateTodayLabelTextColor.
    private static Style YearLabelCurrent => s_yearLabelCurrent ??= Disabled(new Style().Foreground(MaterialColors.Primary)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));

    public static Style YearText(bool selected, bool current) =>
        selected ? YearLabelSelected : current ? YearLabelCurrent : YearLabel;

    // Source: DatePickerDefaults.colors: the disabled day and year content are the enabled role at DisabledAlpha (0.38).
    private static Style Disabled(Style style) => style.Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));

    // Source: DatePickerDefaults.colors, disabledSelectedDayContainerColor and disabledSelectedYearContainerColor: the
    // selected container at DisabledAlpha (0.38). The style drops its fill and the cell's ripple draws the role at that
    // alpha as its disabled fill, read from the theme when it paints.
    private static Style DisabledContainer(Style style) => style.Disabled(static s => s.Background(Color.Transparent));
}
