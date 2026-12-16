using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The text-entry page as TimeInputImpl lays it out: the hour field, the separator and the minute field side by side
/// with nothing between them, each field over its supporting text, and the period PeriodTogglePaddingSmall past them,
/// all keeping to the top. The picker's own form toggles, when it shows them, sit under the period as SideControlColumn
/// puts its toggle. When the page is too narrow the period and the toggles drop under the fields.
/// </summary>
internal sealed class MaterialTimePickerInputLayout : Layout
{
    // Source: TimePicker.kt. VerticalPeriodToggle is padded PeriodTogglePaddingSmall from the fields; SideControlColumn
    // leaves 16 between the PM item and its toggle.
    private const float PeriodPadding = 4;
    private const float ToggleGap = 16;
    // Ours: the gap above the period and the toggles when they drop under the fields.
    private const float StackGap = 8;

    private readonly Node? _period;
    private bool HasPeriod => _period is { IsVisible: true };
    private readonly bool _hasToggle;

    public MaterialTimePickerInputLayout(Node hour, Node separator, Node minute, Node? period, Node? toggle)
    {
        _period = period;
        _hasToggle = toggle is not null;
        AddChild(hour);
        AddChild(separator);
        AddChild(minute);
        if (period is not null)
            AddChild(period);
        AddChild(toggle ?? Spacer());
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild hour = children[0], separator = children[1], minute = children[2];
        LayoutChild period = HasPeriod ? children[3] : default, toggle = children[children.Count - 1];
        var loose = Constraints.Loose(new Size(float.PositiveInfinity, float.PositiveInfinity));
        hour.Measure(loose);
        separator.Measure(loose);
        minute.Measure(loose);
        Size periodSize = HasPeriod ? period.Measure(loose) : default;
        Size toggleSize = _hasToggle ? toggle.Measure(loose) : default;
        if (!_hasToggle)
            toggle.Measure(Constraints.Tight(default));

        // Source: TimePicker.kt, TimeInputImpl forces the two fields to Ltr. Fuju mirrors placements
        // after Arrange. Reverse just the fields here so the period and toggles still follow the layout.
        if (children.Direction == LayoutDirection.RightToLeft)
        {
            LayoutChild first = hour;
            hour = minute;
            minute = first;
        }
        float fieldHeight = MaterialTimePickerTokens.TimeInputFieldHeight;
        float fieldsWidth = hour.Size.Width + separator.Size.Width + minute.Size.Width;
        float fieldsHeight = MathF.Max(hour.Size.Height, MathF.Max(separator.Size.Height, minute.Size.Height));
        float sideWidth = MathF.Max(periodSize.Width, toggleSize.Width);
        float sideHeight = periodSize.Height + (HasPeriod && _hasToggle ? ToggleGap : 0) + toggleSize.Height;
        bool hasSide = HasPeriod || _hasToggle;
        float rowWidth = fieldsWidth + (hasSide ? PeriodPadding + sideWidth : 0);
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : rowWidth;

        if (maxWidth >= rowWidth)
        {
            PlaceFields(hour, separator, minute, 0);
            float sideX = fieldsWidth + PeriodPadding;
            float sideBottom = PlaceSide(period, toggle, periodSize, toggleSize, sideX, 0, fieldHeight);
            return constraints.Constrain(new Size(rowWidth, MathF.Max(fieldsHeight, sideBottom)));
        }

        float stackedWidth = MathF.Max(fieldsWidth, sideWidth);
        float fieldX = (stackedWidth - fieldsWidth) / 2;
        PlaceFields(hour, separator, minute, fieldX);
        float sideY = fieldsHeight + StackGap;
        float bottom = PlaceSide(period, toggle, periodSize, toggleSize, (stackedWidth - sideWidth) / 2, sideY, fieldHeight);
        return constraints.Constrain(new Size(stackedWidth, MathF.Max(fieldsHeight, bottom)));
    }

    private static void PlaceFields(LayoutChild hour, LayoutChild separator, LayoutChild minute, float x)
    {
        hour.Place(x, 0);
        separator.Place(x + hour.Size.Width, 0);
        minute.Place(x + hour.Size.Width + separator.Size.Width, 0);
    }

    /// <summary>Places the period and the toggles in their column and returns the column's bottom.</summary>
    private float PlaceSide(LayoutChild period, LayoutChild toggle, Size periodSize, Size toggleSize, float x, float y,
        float fieldHeight)
    {
        if (HasPeriod)
        {
            period.Place(x, y);
            if (!_hasToggle)
                return y + periodSize.Height;
            // Ours: the column keeps to its start edge, so the first toggle sits under the period and the second runs on.
            toggle.Place(x, y + periodSize.Height + ToggleGap);
            return y + periodSize.Height + ToggleGap + toggleSize.Height;
        }

        if (!_hasToggle)
            return y;
        // Source: SideControlColumn aligns a lone toggle with the bottom of the fields.
        float toggleY = y + MathF.Max(0, fieldHeight - toggleSize.Height);
        toggle.Place(x, toggleY);
        return toggleY + toggleSize.Height;
    }
}
