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
    private readonly ColorFade _color = new();

    public MaterialRadioIndicator(Func<bool> selected)
    {
        _selected = selected;
        _dotRadius = Animated.Create(selected() ? MaterialRadioButton.DotRadius : 0);
        CanvasNode canvas = Canvas(Paint)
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

    private void Paint(CanvasContext context)
    {
        bool disabled = context.IsDisabled;
        // Source: RadioButton.kt, RadioButtonDefaults.defaultRadioButtonColors.
        Color color = context.Resolve(disabled ? MaterialColors.OnSurface
            : _selected() ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant);
        if (disabled)
            color = color.WithAlpha(color.A * 0.38f);
        // Source: RadioButton.kt, RadioButtonImpl: the colour animates while enabled and is taken at once when not.
        MaterialRadioButton.Paint(context, _color.Read(color, !disabled), _dotRadius.Value);
    }

    private void Retarget(bool selected)
    {
        if ((_dotRadius.Target > 0) != selected)
            _color.Restart(MaterialMotionTokens.EffectsDefault.At(this));
        float target = selected ? MaterialRadioButton.DotRadius : 0;
        if (_dotRadius.Target != target)
            _ = _dotRadius.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this));
    }
}
