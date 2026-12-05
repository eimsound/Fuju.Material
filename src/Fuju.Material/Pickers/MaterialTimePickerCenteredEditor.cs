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

internal sealed class MaterialTimePickerCenteredEditor : Layout
{
    private readonly Signal<float> _textWidth;

    public MaterialTimePickerCenteredEditor(TextEditorNode editor, TextNode metric, Signal<float> textWidth)
    {
        AddChild(metric);
        _textWidth = textWidth;
        AddChild(editor);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight));
        LayoutChild metric = children[0], editor = children[1];
        metric.Measure(Constraints.Loose(size));
        _textWidth.Value = metric.Size.Width;
        metric.Place(0, 0);
        editor.Measure(Constraints.Tight(size));
        editor.Place(0, 0);
        return size;
    }
}
