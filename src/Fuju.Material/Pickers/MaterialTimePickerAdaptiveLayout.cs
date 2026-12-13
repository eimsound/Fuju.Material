namespace Fuju.Material;

/// <summary>
/// The clock page: VerticalTimePicker's readout over the dial, or HorizontalTimePicker's readout beside it, with the
/// picker's own form toggle under either when it shows one.
/// </summary>
internal sealed class MaterialTimePickerAdaptiveLayout : Layout
{
    // Source: TimePicker.kt. ClockDisplayBottomMargin separates the readout from the dial in both forms (as a height in the
    // vertical picker and as a width in the horizontal one); ClockFaceBottomMargin follows the vertical picker's dial.
    private const float DisplayDialGap = 36;
    private const float DialBottomMargin = 24;
    // Source: ClockFaceSizeModifier. The horizontal picker's dial is 256 when it is offered TimePickerMaxHeight, 238 when it
    // is offered TimePickerMidHeight and ClockDialMinContainerSize below that.
    private const float MaxHeightForFullDial = 384;
    private const float MidHeightForMidDial = 330;
    private const float MidDialSize = 238;
    private const float MinDialSize = 200;

    private readonly MaterialTimePickerClockHeaderLayout _header;
    private readonly bool _hasToggle;

    public MaterialTimePickerAdaptiveLayout(MaterialTimePickerClockHeaderLayout header, Node dial, Node? toggle)
    {
        _header = header;
        _hasToggle = toggle is not null;
        AddChild(header);
        AddChild(dial);
        if (toggle is not null)
            AddChild(toggle);
    }

    /// <summary>
    /// Whether the form follows the window's orientation, as TimePickerDefaults.layoutType follows the screen's: a dialog's
    /// picker is horizontal in a window wider than it is tall. Otherwise it follows the room it is offered.
    /// </summary>
    internal bool FollowsWindowOrientation { get; init; }

    /// <summary>Whether the last layout chose the horizontal picker.</summary>
    internal bool IsHorizontal { get; private set; }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : float.PositiveInfinity;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        LayoutChild header = children[0];
        LayoutChild dial = children[1];
        Size toggle = _hasToggle ? children[2].Measure(Constraints.Loose(new Size(maxWidth, float.PositiveInfinity))) : default;
        // Ours: the toggle sits under the picker, after the vertical picker's bottom margin; Compose's picker has none, and
        // its dialog puts the toggle in its actions.
        float toggleBlock = _hasToggle ? DialBottomMargin + toggle.Height : 0;

        // Source: TimePickerDefaults.layoutType is horizontal when the screen is wider than tall; a dialog's picker follows
        // the window that way. Ours: a picker in a page is horizontal when it is offered the horizontal form's width and no
        // more height than width, as a landscape window or a page that scrolls offers it. Either needs the room for the
        // readout beside the smallest dial. The readout's widths are the tokens', so the form is chosen before the readout
        // is measured once.
        float numbersWidth = 2 * MaterialTimePickerTokens.TimeSegmentWidth + MaterialTimePickerTokens.DisplaySeparatorWidth;
        float rowWidth = _header.HasPeriod
            ? numbersWidth + MaterialTimePickerClockHeaderLayout.VerticalPeriodPadding + MaterialTimePickerTokens.PeriodWidth
            : numbersWidth;
        bool landscape = FollowsWindowOrientation && WindowHost is { } host
            ? host.Size.Height < host.Size.Width
            : float.IsPositiveInfinity(maxHeight) || maxWidth > maxHeight;
        bool horizontal = maxWidth >= numbersWidth + DisplayDialGap + MinDialSize && landscape;
        IsHorizontal = horizontal;
        // Ours: a page too narrow for VerticalClockDisplay's row takes HorizontalClockDisplay's column, which is as wide as
        // the numbers alone, rather than drawing the period past the page's edge.
        _header.Horizontal = horizontal || rowWidth > maxWidth;
        header.Measure(Constraints.Loose(new Size(float.PositiveInfinity, float.PositiveInfinity)));
        if (horizontal)
        {
            float pickerHeight = maxHeight - toggleBlock;
            float side = pickerHeight >= MaxHeightForFullDial ? MaterialTimePickerTokens.DialSize
                : pickerHeight >= MidHeightForMidDial ? MidDialSize
                : MinDialSize;
            // Ours: a page shorter than the smallest dial, or too narrow for the readout and the full dial, shrinks the
            // dial to what is left rather than drawing past it.
            side = MathF.Max(0, MathF.Min(side, MathF.Min(pickerHeight, maxWidth - header.Size.Width - DisplayDialGap)));
            dial.Measure(Constraints.Tight(new Size(side, side)));
            float contentWidth = header.Size.Width + DisplayDialGap + dial.Size.Width;
            float upperHeight = MathF.Max(header.Size.Height, dial.Size.Height);
            float width = MathF.Max(contentWidth, toggle.Width);
            Size size = constraints.Constrain(new Size(width, upperHeight + toggleBlock));
            float left = (size.Width - contentWidth) / 2;
            // HorizontalTimePicker centres both vertically in its row.
            header.Place(left, (upperHeight - header.Size.Height) / 2);
            dial.Place(left + header.Size.Width + DisplayDialGap, (upperHeight - dial.Size.Height) / 2);
            if (_hasToggle)
                children[2].Place((size.Width - toggle.Width) / 2, upperHeight + DialBottomMargin);
            return size;
        }

        // Ours: a page too short or too narrow for ClockDialContainerSize shrinks the dial rather than drawing past it.
        float room = maxHeight - header.Size.Height - DisplayDialGap - DialBottomMargin - toggle.Height;
        float dialSide = MathF.Max(0, MathF.Min(MaterialTimePickerTokens.DialSize, MathF.Min(maxWidth, room)));
        dial.Measure(Constraints.Tight(new Size(dialSide, dialSide)));
        float stackedWidth = MathF.Max(header.Size.Width, MathF.Max(dial.Size.Width, toggle.Width));
        float dialY = header.Size.Height + DisplayDialGap;
        float stackedHeight = dialY + dial.Size.Height + DialBottomMargin + toggle.Height;
        Size stacked = constraints.Constrain(new Size(stackedWidth, stackedHeight));
        // VerticalTimePicker centres its children horizontally.
        header.Place((stacked.Width - header.Size.Width) / 2, 0);
        dial.Place((stacked.Width - dial.Size.Width) / 2, dialY);
        if (_hasToggle)
            children[2].Place((stacked.Width - toggle.Width) / 2, dialY + dial.Size.Height + DialBottomMargin);
        return stacked;
    }
}
