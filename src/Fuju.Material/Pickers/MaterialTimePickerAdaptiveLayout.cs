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

internal sealed class MaterialTimePickerAdaptiveLayout : Layout
{
    private readonly Node _header, _dial, _toggle;

    public MaterialTimePickerAdaptiveLayout(Node header, Node dial, Node toggle)
    {
        _header = header;
        _dial = dial;
        _toggle = toggle;
        AddChild(header);
        AddChild(dial);
        AddChild(toggle);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 640;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : 416;
        LayoutChild header = children[0];
        LayoutChild dial = children[1];
        LayoutChild toggle = children[2];
        header.Measure(Constraints.Loose(new Size(maxWidth, 220)));
        toggle.Measure(Constraints.Loose(new Size(maxWidth, 48)));
        dial.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.DialSize, MaterialTimePickerTokens.DialSize)));

        float verticalHeight = header.Size.Height + toggle.Size.Height + dial.Size.Height + 32;
        bool horizontal = maxWidth >= header.Size.Width + dial.Size.Width + 16 && maxHeight < verticalHeight;
        if (horizontal)
        {
            float width = header.Size.Width + 16 + dial.Size.Width;
            float height = MathF.Max(dial.Size.Height, header.Size.Height + 8 + toggle.Size.Height);
            Size size = constraints.Constrain(new Size(width, height));
            float headerX = 0;
            float dialX = size.Width - dial.Size.Width;
            float headerY = MathF.Max(0, (size.Height - header.Size.Height - toggle.Size.Height - 8) / 2);
            header.Place(headerX, headerY);
            toggle.Place(headerX, headerY + header.Size.Height + 8);
            dial.Place(dialX, MathF.Max(0, (size.Height - dial.Size.Height) / 2));
            return size;
        }

        float availableDial = MathF.Max(0, maxHeight - header.Size.Height - toggle.Size.Height - 32);
        float dialSide = MathF.Min(MaterialTimePickerTokens.DialSize, MathF.Min(maxWidth, availableDial));
        dial.Measure(Constraints.Loose(new Size(dialSide, dialSide)));
        float contentWidth = MathF.Max(header.Size.Width, MathF.Max(dial.Size.Width, toggle.Size.Width));
        float contentHeight = header.Size.Height + dial.Size.Height + toggle.Size.Height + 32;
        Size verticalSize = constraints.Constrain(new Size(contentWidth, contentHeight));
        float x = MathF.Max(0, (verticalSize.Width - contentWidth) / 2);
        header.Place(x + MathF.Max(0, (contentWidth - header.Size.Width) / 2), 0);
        dial.Place(x + MathF.Max(0, (contentWidth - dial.Size.Width) / 2), header.Size.Height + 16);
        toggle.Place(x + MathF.Max(0, (contentWidth - toggle.Size.Width) / 2), header.Size.Height + dial.Size.Height + 32);
        return verticalSize;
    }
}
