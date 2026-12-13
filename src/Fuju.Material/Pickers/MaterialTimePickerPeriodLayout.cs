namespace Fuju.Material;

/// <summary>
/// The AM/PM pair as VerticalPeriodToggle and HorizontalPeriodToggle lay out the updated toggle: two items split the
/// toggle's size with PeriodTogglePaddingSmall between them, stacked or side by side. The pair is as large as its visible
/// items; each item's at-least-48-pixel target reaches past that edge, as ToggleButton's minimum interactive size does,
/// rather than spreading the items apart.
/// </summary>
internal sealed class MaterialTimePickerPeriodLayout : Layout
{
    private readonly float _verticalWidth;
    private readonly float _verticalHeight;
    private readonly float _gap;
    private bool _horizontal;

    /// <param name="am">The morning item; its container keeps to the end of its target, next to the gap.</param>
    /// <param name="pm">The afternoon item; its container keeps to the start of its target, next to the gap.</param>
    /// <param name="verticalWidth">The stacked pair's width: PeriodSelectorVerticalContainerWidth.</param>
    /// <param name="verticalHeight">The stacked pair's height, 80 on the clock and 72 beside the text fields.</param>
    /// <param name="gap">The gap between the items: PeriodTogglePaddingSmall, or VibrantPeriodTogglePadding beside wheels.</param>
    public MaterialTimePickerPeriodLayout(Node am, Node pm, float verticalWidth, float verticalHeight,
        float gap = MaterialTimePickerTokens.PeriodToggleGap)
    {
        _verticalWidth = verticalWidth;
        _verticalHeight = verticalHeight;
        _gap = gap;
        AddChild(am);
        AddChild(pm);
    }

    /// <summary>
    /// Whether the pair sits side by side, 216 by 38, under the clock's numbers, as HorizontalClockDisplay places it;
    /// otherwise it is stacked beside them. The clock page sets it before it measures the pair.
    /// </summary>
    internal bool Horizontal
    {
        get => _horizontal;
        set
        {
            if (_horizontal == value)
                return;
            _horizontal = value;
            InvalidateOwnLayout();
        }
    }

    /// <summary>The item's container height on either axis: the stacked height less the gap, halved.</summary>
    internal float ItemHeight => (_verticalHeight - _gap) / 2;

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild am = children[0], pm = children[1];
        float gap = _gap;
        Size size = Horizontal
            ? new Size(MaterialTimePickerTokens.PeriodHorizontalWidth, MaterialTimePickerTokens.PeriodHorizontalHeight)
            : new Size(_verticalWidth, _verticalHeight);
        // Source: TimePicker.kt's updated measure policies give each item half the toggle less the gap.
        float itemWidth = Horizontal ? (size.Width - gap) / 2 : size.Width;
        float itemHeight = Horizontal ? size.Height : (size.Height - gap) / 2;
        var item = new Constraints(itemWidth, itemWidth, 0, float.PositiveInfinity);
        am.Measure(item);
        pm.Measure(item);
        // The targets are at least 48 tall: the morning one reaches above the pair and the afternoon one below it.
        float amOverhang = MathF.Max(0, am.Size.Height - itemHeight);
        if (Horizontal)
        {
            am.Place(0, -amOverhang);
            pm.Place(itemWidth + gap, 0);
        }
        else
        {
            am.Place(0, -amOverhang);
            pm.Place(0, itemHeight + gap);
        }

        return constraints.Constrain(size);
    }
}
