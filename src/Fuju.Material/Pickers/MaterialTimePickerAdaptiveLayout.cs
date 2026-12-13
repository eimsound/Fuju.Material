
namespace Fuju.Material;

/// <summary>The dial page: the time header beside or above the dial, with the form toggle under both.</summary>
internal sealed class MaterialTimePickerAdaptiveLayout : Layout
{
    private const float HeaderDialGap = 16;
    private const float ToggleGap = 8;

    private readonly Node _header;
    private readonly Node _dial;
    private readonly Node _toggle;

    public MaterialTimePickerAdaptiveLayout(Node header, Node dial, Node toggle)
    {
        _header = header;
        _dial = dial;
        _toggle = toggle;
        AddChild(header);
        AddChild(dial);
        AddChild(toggle);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float maxWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : 640;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        LayoutChild header = children[0];
        LayoutChild dial = children[1];
        LayoutChild toggle = children[2];
        header.Measure(Constraints.Loose(new Size(maxWidth, 220)));
        dial.Measure(Constraints.Loose(new Size(MaterialTimePickerTokens.DialSize, MaterialTimePickerTokens.DialSize)));
        toggle.Measure(Constraints.Loose(new Size(maxWidth, 48)));

        bool sideBySide = maxWidth >= header.Size.Width + HeaderDialGap + dial.Size.Width;
        if (sideBySide)
        {
            // Ours: a short page shrinks the dial to the height left above the toggle, as the stacked page does, rather
            // than drawing past the page's bottom.
            float roomForDial = MathF.Max(0, maxHeight - ToggleGap - toggle.Size.Height);
            if (dial.Size.Height > roomForDial)
                dial.Measure(Constraints.Loose(new Size(roomForDial, roomForDial)));
            float contentWidth = header.Size.Width + HeaderDialGap + dial.Size.Width;
            float upperHeight = MathF.Max(header.Size.Height, dial.Size.Height);
            float width = MathF.Max(contentWidth, toggle.Size.Width);
            float height = upperHeight + ToggleGap + toggle.Size.Height;
            Size size = constraints.Constrain(new Size(width, height));
            float left = (size.Width - contentWidth) / 2;
            header.Place(left, (upperHeight - header.Size.Height) / 2);
            dial.Place(left + header.Size.Width + HeaderDialGap, (upperHeight - dial.Size.Height) / 2);
            toggle.Place((size.Width - toggle.Size.Width) / 2, upperHeight + ToggleGap);
            return size;
        }

        float availableDial = MathF.Max(0, maxHeight - header.Size.Height - toggle.Size.Height - HeaderDialGap - ToggleGap);
        float dialSide = MathF.Min(MaterialTimePickerTokens.DialSize, MathF.Min(maxWidth, availableDial));
        dial.Measure(Constraints.Loose(new Size(dialSide, dialSide)));
        float stackedWidth = MathF.Max(header.Size.Width, MathF.Max(dial.Size.Width, toggle.Size.Width));
        float stackedHeight = header.Size.Height + HeaderDialGap + dial.Size.Height + ToggleGap + toggle.Size.Height;
        Size stacked = constraints.Constrain(new Size(stackedWidth, stackedHeight));
        header.Place((stacked.Width - header.Size.Width) / 2, 0);
        dial.Place((stacked.Width - dial.Size.Width) / 2, header.Size.Height + HeaderDialGap);
        toggle.Place((stacked.Width - toggle.Size.Width) / 2, header.Size.Height + HeaderDialGap + dial.Size.Height + ToggleGap);
        return stacked;
    }
}
