using System.Numerics;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Owns the destination springs so they use the mounted window's animation clock.</summary>
internal sealed class MaterialNavigationBarMotionHost : Layout, IAnimator
{
    private readonly IReadOnlyList<MaterialNavigationBarItemMotion> _motions;
    private readonly IReadOnlyList<MaterialNavigationBarIndicatorNode> _indicators;
    private readonly Func<int> _selected;
    private Scope? _selectionScope;
    private AnimationClock? _clock;
    private bool _hasTarget;

    public MaterialNavigationBarMotionHost(Node content, IReadOnlyList<MaterialNavigationBarItemMotion> motions,
        IReadOnlyList<MaterialNavigationBarIndicatorNode> indicators, Func<int> selected)
    {
        _motions = motions;
        _indicators = indicators;
        _selected = selected;
        AddChild(content);
    }

    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        _selectionScope = new Scope(Scope.Current, this);
        _selectionScope.Run(() => Effect.Start(() => ApplySelection()));
        ApplySelection();
    }

    protected override void OnUnmount()
    {
        _selectionScope?.Dispose();
        _selectionScope = null;
        _clock?.Remove(this);
        _clock = null;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size measured = children[0].Measure(constraints);
        Size size = constraints.Constrain(measured);
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }

    internal void ApplySelection()
    {
        int index = Math.Clamp(_selected(), 0, _motions.Count - 1);
        bool animate = _hasTarget && _clock is { } clock && !clock.ReducesMotion;
        for (int i = 0; i < _motions.Count; i++)
        {
            MaterialNavigationBarItemMotion motion = _motions[i];
            float target = i == index ? 1 : 0;
            if (MathF.Abs(motion.Progress.Target.X - target) < 0.0001f)
                continue;
            if (animate)
            {
                motion.Progress.StartSpring(motion.Progress.Value, new Vector4(target), MaterialMotion.SpatialFast);
                motion.LabelProgress.StartSpring(motion.LabelProgress.Value, new Vector4(target), MaterialMotion.EffectsDefault);
            }
            else
            {
                motion.Progress.SnapTo(new Vector4(target));
                motion.LabelProgress.SnapTo(new Vector4(target));
            }
        }
        _hasTarget = true;
        if (animate)
            _clock!.Add(this);
        InvalidateMotionLayout();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = false;
        foreach (MaterialNavigationBarItemMotion motion in _motions)
        {
            running |= motion.Progress.Advance(now, reduceMotion);
            running |= motion.LabelProgress.Advance(now, reduceMotion);
        }
        InvalidateMotionLayout();
        return running;
    }

    private void InvalidateMotionLayout()
    {
        foreach (MaterialNavigationBarIndicatorNode indicator in _indicators)
            indicator.RefreshLayout();
        InvalidateLayout();
        InvalidatePaint();
    }
}

internal sealed class MaterialNavigationBarItemMotion
{
    public MaterialNavigationBarItemMotion(float selected)
    {
        Vector4 initial = new(selected);
        Progress.SnapTo(initial);
        LabelProgress.SnapTo(initial);
    }

    public Track Progress;
    public Track LabelProgress;
}

internal sealed class MaterialNavigationBarIndicatorNode : Layout
{
    private readonly MaterialNavigationBarItemMotion _motion;
    private readonly float _height;

    public MaterialNavigationBarIndicatorNode(MaterialNavigationBarItemMotion motion, float height, int index)
    {
        _motion = motion;
        _height = height;
        Node active = Stack().TestId($"navigation-indicator-{index}").Opacity(() => _motion.LabelProgress.Value.X)
            .Style(MaterialNavigationBarStyles.Indicator);
        AddChild(active);
    }

    public float ProgressValue => _motion.Progress.Value.X;
    public float TargetValue => _motion.Progress.Target.X;

    public void RefreshLayout() => InvalidateLayout();

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(56, _height));
        float width = 56 * Math.Clamp(_motion.Progress.Value.X, 0, 1);
        children[0].Measure(Constraints.Tight(new Size(width, size.Height)));
        children[0].Place((size.Width - width) / 2, 0);
        return size;
    }
}
