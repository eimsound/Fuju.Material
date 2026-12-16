namespace Fuju.Material;

/// <summary>
/// The clock's readout: ClockDisplayNumbers with the period toggle beside it, as VerticalClockDisplay lays them out, or
/// under it, as HorizontalClockDisplay does. The clock page chooses the form; a 24-hour clock has no period.
/// </summary>
internal sealed class MaterialTimePickerClockHeaderLayout : Layout
{
    // Source: TimePicker.kt. VerticalClockDisplay pads the toggle PeriodTogglePaddingSmall from the numbers, as the updated
    // toggle does; HorizontalClockDisplay pads it VibrantPeriodToggleLargePadding below them.
    internal const float VerticalPeriodPadding = 4;
    private const float HorizontalPeriodPadding = 16;

    private readonly MaterialTimePickerPeriodLayout? _period;
    private bool _horizontal;

    /// <param name="numbers">The hour, the separator and the minute, laid out left to right in every direction.</param>
    /// <param name="period">The AM/PM pair, or null on a 24-hour clock.</param>
    public MaterialTimePickerClockHeaderLayout(Node numbers, MaterialTimePickerPeriodLayout? period)
    {
        _period = period;
        AddChild(numbers);
        if (period is not null)
            AddChild(period);
    }

    /// <summary>Whether the readout has a period toggle: it does on a 12-hour clock.</summary>
    internal bool HasPeriod => _period is { IsVisible: true };

    /// <summary>Whether the readout is HorizontalClockDisplay's column, for the horizontal picker.</summary>
    internal bool Horizontal
    {
        get => _horizontal;
        set
        {
            if (_horizontal == value)
                return;
            _horizontal = value;
            if (_period is not null)
                _period.Horizontal = value;
            InvalidateOwnLayout();
        }
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild numbers = children[0];
        numbers.Measure(Constraints.Loose(new Size(float.PositiveInfinity, float.PositiveInfinity)));
        if (children.Count == 1)
        {
            numbers.Place(0, 0);
            return constraints.Constrain(numbers.Size);
        }

        LayoutChild period = children[1];
        period.Measure(Constraints.Loose(new Size(float.PositiveInfinity, float.PositiveInfinity)));
        if (_horizontal)
        {
            // HorizontalClockDisplay is a Column with no horizontal alignment: both keep to its start edge.
            float width = MathF.Max(numbers.Size.Width, period.Size.Width);
            numbers.Place(0, 0);
            period.Place(0, numbers.Size.Height + HorizontalPeriodPadding);
            return constraints.Constrain(new Size(width, numbers.Size.Height + HorizontalPeriodPadding + period.Size.Height));
        }

        // VerticalClockDisplay is a Row with no vertical alignment: both keep to its top.
        numbers.Place(0, 0);
        period.Place(numbers.Size.Width + VerticalPeriodPadding, 0);
        return constraints.Constrain(new Size(numbers.Size.Width + VerticalPeriodPadding + period.Size.Width,
            MathF.Max(numbers.Size.Height, period.Size.Height)));
    }
}
