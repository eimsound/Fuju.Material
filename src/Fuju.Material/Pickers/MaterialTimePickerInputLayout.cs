using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The text-entry page: the hour and minute fields with the period and the form toggle in a side column, as
/// TimeInputImpl lays them out. The side column starts at the fields' top; when the page is too narrow it drops under
/// them. Without a period the toggle sits on the fields' bottom edge.
/// </summary>
internal sealed class MaterialTimePickerInputLayout : Layout
{
    private const float FieldGap = 8;
    private const float SideGap = 16;
    private const float StackGap = 8;

    private readonly Node _hour;
    private readonly Node _separator;
    private readonly Node _minute;
    private readonly Node _period;
    private readonly bool _hasPeriod;
    private readonly Node _toggle;

    public MaterialTimePickerInputLayout(Node hour, Node separator, Node minute, Node? period, Node toggle)
    {
        _hour = hour;
        _separator = separator;
        _minute = minute;
        _hasPeriod = period is not null;
        _period = period ?? Spacer();
        _toggle = toggle;
        AddChild(hour);
        AddChild(separator);
        AddChild(minute);
        AddChild(_period);
        AddChild(toggle);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild hour = children[0], separator = children[1], minute = children[2];
        LayoutChild period = children[3], toggle = children[4];
        hour.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        separator.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.DisplaySeparatorWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        minute.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        period.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.PeriodWidth, MaterialTimePickerTokens.PeriodInputHeight)));
        // The toggles are a row of two icon buttons, wider than the period: measured at the period's width they would
        // draw past the width the page reports, and past a dialog sized to it.
        toggle.Measure(Constraints.Loose(new Size(float.PositiveInfinity, 200)));

        float fieldHeight = MaterialTimePickerTokens.TimeInputFieldHeight;
        float fieldsWidth = hour.Size.Width + (FieldGap * 2) + separator.Size.Width + minute.Size.Width;
        float sideWidth = MathF.Max(_hasPeriod ? period.Size.Width : 0, toggle.Size.Width);
        float sideHeight = _hasPeriod ? period.Size.Height + SideGap + toggle.Size.Height : toggle.Size.Height;
        float rowWidth = fieldsWidth + SideGap + sideWidth;
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : rowWidth;
        bool sideBySide = maxWidth >= rowWidth;

        if (sideBySide)
        {
            // The period's visual group is centred in its 100 dp hit group, so the fields line up with that visual
            // group's top rather than with the hit group's.
            float fieldY = _hasPeriod ? MathF.Max(0, (period.Size.Height - fieldHeight) / 2) : 0;
            float height = MathF.Max(fieldY + fieldHeight, sideHeight);
            Size size = constraints.Constrain(new Size(rowWidth, height));
            PlaceFields(hour, separator, minute, 0, fieldY);
            float sideX = fieldsWidth + SideGap;
            PlaceSide(period, toggle, sideX, fieldHeight, 0);
            return size;
        }

        float stackedWidth = MathF.Max(fieldsWidth, sideWidth);
        float stackedHeight = fieldHeight + StackGap + sideHeight;
        Size stacked = constraints.Constrain(new Size(stackedWidth, stackedHeight));
        float fieldX = (stacked.Width - fieldsWidth) / 2;
        PlaceFields(hour, separator, minute, fieldX, 0);
        float sideY = fieldHeight + StackGap;
        PlaceSide(period, toggle, (stacked.Width - sideWidth) / 2, fieldHeight, sideY);
        return stacked;
    }

    private void PlaceFields(LayoutChild hour, LayoutChild separator, LayoutChild minute, float x, float y)
    {
        hour.Place(x, y);
        x += hour.Size.Width + FieldGap;
        separator.Place(x, y);
        x += separator.Size.Width + FieldGap;
        minute.Place(x, y);
    }

    private void PlaceSide(LayoutChild period, LayoutChild toggle, float x, float fieldHeight, float y)
    {
        // Ours: the column keeps to its start edge, so the first toggle sits under the period and the second runs on past it.
        if (_hasPeriod)
        {
            period.Place(x, y);
            toggle.Place(x, y + period.Size.Height + SideGap);
            return;
        }

        // Without a period the toggle sits on the fields' bottom edge, as the reference places it.
        toggle.Place(x, y + MathF.Max(0, fieldHeight - toggle.Size.Height));
    }
}
