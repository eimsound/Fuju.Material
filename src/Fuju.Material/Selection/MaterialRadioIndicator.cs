using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Controls;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class MaterialRadioIndicator : Layout
{
    private readonly Func<bool> _selected;
    private readonly Animated<float> _dotRadius;

    public MaterialRadioIndicator(Func<bool> selected)
    {
        _selected = selected;
        _dotRadius = Animated.Create(selected() ? MaterialRadioButton.DotRadius : 0);
        CanvasNode canvas = Canvas(context => MaterialRadioButton.Paint(context, _selected, _dotRadius.Value))
            .Width(MaterialRadioButton.StateLayerSize).Height(MaterialRadioButton.StateLayerSize);
        AddChild(canvas);
        Binding<bool>.Start(this, selected, static (node, value) => ((MaterialRadioIndicator)node).Retarget(value));
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialRadioButton.StateLayerSize, MaterialRadioButton.StateLayerSize));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }

    private void Retarget(bool selected)
    {
        float target = selected ? MaterialRadioButton.DotRadius : 0;
        if (_dotRadius.Target != target)
            _ = _dotRadius.AnimateTo(target, MaterialMotion.SpatialFast);
    }
}
