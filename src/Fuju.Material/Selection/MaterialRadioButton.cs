using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Controls;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 Expressive radio buttons bound to a selection.</summary>
public static class MaterialRadioButton
{
    // Source: androidx.compose.material3 1.5.0, tokens/RadioButtonTokens.kt and RadioButton.kt.
    // The measurements a caller reads off the control, kept here rather than in the styles, which draw with them
    // and declare no constants of their own.
    /// <summary>The visible radio circle side.</summary>
    public const float CircleSize = 20;
    /// <summary>The selected dot's diameter.</summary>
    public const float DotRadius = 6;
    /// <summary>The circle outline width.</summary>
    public const float StrokeWidth = 2;
    /// <summary>The unbounded indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;

    /// <summary>Creates a standalone radio button.</summary>
    internal static RowLayout Create(Func<bool> isSelected, Action select, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(select);
        RowLayout target = Row().MinWidth(MaterialRadioButton.TouchTargetSize)
            .MinHeight(MaterialRadioButton.TouchTargetSize).AlignItems(Align.Center)
            .Style(MaterialRadioButtonStyles.Root).Selectable(isSelected, select);
        if (label is not null)
            target.AccessibleName(label);

        var icon = new MaterialRadioIndicator(isSelected)
            .Width(MaterialRadioButton.StateLayerSize).Height(MaterialRadioButton.StateLayerSize);
        var ripple = new MaterialRipple(MaterialColors.OnSurfaceVariant, MaterialCorners.Full)
        {
            ContentColorSource = () => isSelected() ? MaterialColors.Primary : MaterialColors.OnSurface,
        };
        Node indication = ripple.Wrap(icon, target);
        target.Add(Stack(indication).Width(MaterialRadioButton.TouchTargetSize).Height(MaterialRadioButton.TouchTargetSize).AlignItems(Align.Center));
        if (label is not null)
            target.Add(Text(label).Padding(start: 8));
        return target;
    }

    /// <summary>Adds a radio button to a Fuju radio group.</summary>
    internal static RowLayout Add(RadioGroup group, Func<bool> isSelected, Action select, string? label = null, Func<bool>? isEnabled = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(select);
        RowLayout row = Create(isSelected, select, label);
        return group.Add(row, isSelected, select, isEnabled);
    }

    internal static void Paint(CanvasContext context, Func<bool> isSelected, float dotRadius)
    {
        bool selected = isSelected();
        float left = (context.Size.Width - MaterialRadioButton.CircleSize) / 2;
        float top = (context.Size.Height - MaterialRadioButton.CircleSize) / 2;
        bool disabled = context.IsDisabled;
        Color color = context.Resolve(disabled ? MaterialColors.OnSurface : selected ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant);
        if (disabled)
            color = color.WithAlpha(color.A * 0.38f);
        var bounds = new Rect(left, top, MaterialRadioButton.CircleSize, MaterialRadioButton.CircleSize);
        context.DrawRect(bounds, Color.Transparent, color, MaterialRadioButton.StrokeWidth, new CornerRadii(MaterialRadioButton.CircleSize / 2));
        if (dotRadius > 0)
            context.FillCircle(new Point(left + (MaterialRadioButton.CircleSize / 2), top + (MaterialRadioButton.CircleSize / 2)), dotRadius - (MaterialRadioButton.StrokeWidth / 2), color);
    }
}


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
