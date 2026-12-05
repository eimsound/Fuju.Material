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

internal sealed class MaterialTimePickerInputLayout : Layout
{
    private readonly Node _hour, _separator, _minute, _period, _toggle;

    public MaterialTimePickerInputLayout(Node hour, Node separator, Node minute, Node? period, Node toggle)
    {
        _hour = hour;
        _separator = separator;
        _minute = minute;
        _period = period ?? Spacer();
        _toggle = toggle;
        AddChild(hour);
        AddChild(separator);
        AddChild(minute);
        AddChild(_period);
        AddChild(toggle);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 400;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : 200;
        LayoutChild hour = children[0], separator = children[1], minute = children[2], period = children[3], toggle = children[4];
        hour.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        separator.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.DisplaySeparatorWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        minute.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight)));
        period.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.PeriodWidth, MaterialTimePickerTokens.PeriodInputHeight)));
        // Keep the icon button's 40px visual while allowing its 48px minimum interactive target.
        toggle.Measure(Constraints.Loose(new Size(maxWidth, 48)));
        bool horizontal = maxWidth >= 96 + separator.Size.Width + 96 + period.Size.Width + 32;
        float rowWidth = hour.Size.Width + separator.Size.Width + minute.Size.Width + (horizontal ? period.Size.Width : 0) + 32;
        float rowHeight = horizontal
            ? MathF.Max(MaterialTimePickerTokens.TimeInputFieldHeight, period.Size.Height)
            : MathF.Max(MaterialTimePickerTokens.TimeInputFieldHeight, MathF.Max(hour.Size.Height, separator.Size.Height));
        float height = rowHeight + (horizontal ? 48 : period.Size.Height + 8) + toggle.Size.Height;
        Size size = constraints.Constrain(new Size(MathF.Min(maxWidth, MathF.Max(rowWidth, toggle.Size.Width)), MathF.Min(maxHeight, height)));
        float x = MathF.Max(0, (size.Width - rowWidth) / 2);
        float hourX = x;
        float separatorX = x + hour.Size.Width + 8;
        float minuteX = x + hour.Size.Width + separator.Size.Width + 16;
        float fieldY = MathF.Max(0, (rowHeight - hour.Size.Height) / 2);
        if (horizontal)
        {
            float periodX = x + hour.Size.Width + separator.Size.Width + minute.Size.Width + 24;
            period.Place(periodX, 0);
            toggle.Place(0, rowHeight + 8);
        }
        else
        {
            period.Place(MathF.Max(0, (size.Width - period.Size.Width) / 2), rowHeight + 8);
            toggle.Place(0, rowHeight + period.Size.Height + 16);
        }
        hour.Place(hourX, fieldY);
        separator.Place(separatorX, fieldY);
        minute.Place(minuteX, fieldY);
        return size;
    }
}
