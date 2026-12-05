using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class MaterialTimePickerClockHeaderLayout : Layout
{
    private readonly Node _hour, _minute, _period;
    private readonly bool _hasPeriod;

    public MaterialTimePickerClockHeaderLayout(Node hour, Node minute, Node? period)
    {
        _hour = hour;
        _minute = minute;
        _hasPeriod = period is not null;
        _period = period ?? Spacer();
        AddChild(hour);
        AddChild(minute);
        AddChild(_period);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 400;
        LayoutChild hour = children[0], minute = children[1], period = children[2];
        hour.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeSegmentHeight)));
        minute.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeSegmentHeight)));
        period.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.PeriodWidth, MaterialTimePickerTokens.PeriodHeight)));
        const float gap = 8;
        float fieldsWidth = hour.Size.Width + gap + minute.Size.Width;
        float horizontalWidth = fieldsWidth + (_hasPeriod ? gap + period.Size.Width : 0);
        bool horizontal = maxWidth >= horizontalWidth;
        if (horizontal)
        {
            float height = MathF.Max(MathF.Max(hour.Size.Height, minute.Size.Height), period.Size.Height);
            Size size = constraints.Constrain(new Size(horizontalWidth, height));
            float yHour = (size.Height - hour.Size.Height) / 2;
            float yMinute = (size.Height - minute.Size.Height) / 2;
            if (IsRightToLeft)
            {
                period.Place(0, (size.Height - period.Size.Height) / 2);
                minute.Place(period.Size.Width + gap, yMinute);
                hour.Place(period.Size.Width + gap + minute.Size.Width + gap, yHour);
            }
            else
            {
                hour.Place(0, yHour);
                minute.Place(hour.Size.Width + gap, yMinute);
                period.Place(fieldsWidth + gap, (size.Height - period.Size.Height) / 2);
            }
            return size;
        }

        float heightStacked = MathF.Max(hour.Size.Height, minute.Size.Height) + gap + period.Size.Height;
        Size stacked = constraints.Constrain(new Size(MathF.Max(fieldsWidth, period.Size.Width), heightStacked));
        float fieldStart = (stacked.Width - fieldsWidth) / 2;
        float fieldY = 0;
        float periodX = (stacked.Width - period.Size.Width) / 2;
        if (IsRightToLeft)
        {
            minute.Place(fieldStart, fieldY);
            hour.Place(fieldStart + minute.Size.Width + gap, fieldY);
        }
        else
        {
            hour.Place(fieldStart, fieldY);
            minute.Place(fieldStart + hour.Size.Width + gap, fieldY);
        }
        period.Place(periodX, MathF.Max(hour.Size.Height, minute.Size.Height) + gap);
        return stacked;
    }
}
