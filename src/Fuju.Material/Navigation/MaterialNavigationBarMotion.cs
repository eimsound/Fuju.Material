using System.Numerics;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The bar's row of destinations, which is also where the destinations' springs are resolved.</summary>
/// <remarks>
/// A destination's indicator owns its own motion and ticks it, so this only lays the bar out; it stays a node of its own
/// so the bar has one root to hand back.
/// </remarks>
internal sealed class MaterialNavigationBarMotionHost : Layout
{
    public MaterialNavigationBarMotionHost(Node content)
    {
        ArgumentNullException.ThrowIfNull(content);
        AddChild(content);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size measured = children[0].Measure(constraints);
        Size size = constraints.Constrain(measured);
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }
}

internal sealed class MaterialNavigationBarIndicatorNode : Layout
{
    private readonly float _height;
    private readonly Func<bool> _chosen;
    private Animated<float>? _progress;
    private Effect? _effect;

    public MaterialNavigationBarIndicatorNode(float height, int index, Func<bool> selected)
    {
        ArgumentNullException.ThrowIfNull(selected);
        _height = height;
        _chosen = selected;
        // The indicator follows its own destination directly: one animation drives both the pill's width and its
        // opacity, and a selection change always reaches it, whether or not anything else in the bar is ticking.
        Node active = Stack().TestId($"navigation-indicator-{index}").Opacity(() => _progress?.Value ?? (_chosen() ? 1 : 0))
            .Style(MaterialNavigationBarStyles.Indicator);
        AddChild(active);
        Binding<bool>.Start(this, selected,
            static (node, chosen) => ((MaterialNavigationBarIndicatorNode)node).Choose(chosen));
    }

    /// <summary>How far this destination's indicator is drawn, from 0 (not chosen) to 1 (chosen).</summary>
    public float ProgressValue => _progress?.Value ?? (_chosen() ? 1 : 0);

    public float TargetValue => _chosen() ? 1 : 0;

    private void Choose(bool chosen)
    {
        float target = chosen ? 1 : 0;
        if (_progress is null)
        {
            InvalidateLayout();
            return;
        }

        if (WindowHost?.Clock.ReducesMotion == true)
            _progress.SnapTo(target);
        else
            _ = _progress.AnimateTo(target, MaterialMotion.SpatialFast);
    }

    protected override void OnMount()
    {
        _progress = Animated.Create(_chosen() ? 1 : 0, WindowHost?.Clock);
        _effect = Effect.Start(() =>
        {
            _ = _progress.Value;
            InvalidateLayout();
        });
    }

    protected override void OnUnmount()
    {
        _effect?.Dispose();
        _effect = null;
        _progress?.Stop();
        _progress = null;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(56, _height));
        float width = 56 * Math.Clamp(ProgressValue, 0, 1);
        children[0].Measure(Constraints.Tight(new Size(width, size.Height)));
        children[0].Place((size.Width - width) / 2, 0);
        return size;
    }
}
