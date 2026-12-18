using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

// Source: FloatingActionButton.kt, animateFloatingActionButton and FabVisibleNode. ShowHideTargetScale
// is 0.2. Scale uses FastSpatial and alpha FastEffects, each preserving its velocity on reversal.
internal sealed class MaterialAnimatedFab : Layout
{
    private readonly Func<bool> _visible;
    private readonly Align _horizontal, _vertical;
    private readonly float _targetScale;
    private readonly Spring? _scaleSpring, _alphaSpring;
    private readonly Node _layer;
    private Animated<float>? _scale, _alpha;
    private Effect? _binding, _motion;
    private bool _showing;
    private Point? _pivot;

    internal MaterialAnimatedFab(Node fab, Func<bool> visible, Align horizontalAlignment, Align verticalAlignment,
        float targetScale, Spring? scaleSpring, Spring? alphaSpring)
    {
        ArgumentNullException.ThrowIfNull(fab);
        ArgumentNullException.ThrowIfNull(visible);
        if (horizontalAlignment is not (Align.Start or Align.Center or Align.End))
            throw new ArgumentOutOfRangeException(nameof(horizontalAlignment));
        if (verticalAlignment is not (Align.Start or Align.Center or Align.End))
            throw new ArgumentOutOfRangeException(nameof(verticalAlignment));
        if (!float.IsFinite(targetScale) || targetScale < 0)
            throw new ArgumentOutOfRangeException(nameof(targetScale));

        _visible = visible;
        _horizontal = horizontalAlignment;
        _vertical = verticalAlignment;
        _targetScale = targetScale;
        _scaleSpring = scaleSpring;
        _alphaSpring = alphaSpring;
        _showing = visible();
        // Ours: keep the caller's visibility, transform and enabled bindings on the FAB itself.
        _layer = Stack(fab).Visible(_showing);
        AddChild(_layer);
    }

    protected override void OnMount()
    {
        _showing = _visible();
        float progress = _showing ? 1 : 0;
        _scale = Animated.Create(progress, WindowHost?.Clock);
        _alpha = Animated.Create(progress, WindowHost?.Clock);
        _motion = Effect.Start(Apply);
        _binding = Effect.Start(Update);
    }

    protected override void OnUnmount()
    {
        _binding?.Dispose();
        _binding = null;
        _motion?.Dispose();
        _motion = null;
        _scale?.Stop();
        _scale = null;
        _alpha?.Stop();
        _alpha = null;
    }

    private void Update()
    {
        bool show = _visible();
        if (_showing == show)
            return;
        _showing = show;
        float target = show ? 1 : 0;
        if (WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion)
        {
            _ = _scale!.AnimateTo(target, _scaleSpring ?? MaterialMotionTokens.SpatialFast.At(this));
            _ = _alpha!.AnimateTo(target, _alphaSpring ?? MaterialMotionTokens.EffectsFast.At(this));
        }
        else
        {
            _scale!.SnapTo(target);
            _alpha!.SnapTo(target);
        }
    }

    private void Apply()
    {
        float opacity = Math.Clamp(_alpha!.Value, 0, 1);
        float scale = MaterialMath.Lerp(_targetScale, 1, _scale!.Value);
        // Source: FabVisibleNode.measure returns a zero-sized layout only at zero alpha. A hidden
        // Fuju layer also leaves focus, hit testing and the accessibility tree with its child.
        _layer.IsVisible = opacity > 0;
        if (_layer.IsVisible)
        {
            _layer.GroupOpacity = opacity;
            _layer.Scale(MathF.Max(0, scale));
        }
    }

    protected override bool HitsContent(float x, float y) => false;

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        if (children.Count == 0)
            return constraints.Constrain(default);
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        // Source: FabVisibleNode aligns a one-device-pixel square and scales about its top left.
        float pixel = 1 / children.Grid.Scale;
        float x = Pivot(size.Width, _horizontal, pixel);
        if (children.Direction == LayoutDirection.RightToLeft)
            x = Pivot(size.Width, Align.End, pixel) - x;
        Point pivot = new(x, Pivot(size.Height, _vertical, pixel));
        if (_pivot != pivot)
        {
            _pivot = pivot;
            _layer.TransformOrigin(pivot);
        }
        return size;
    }

    private static float Pivot(float length, Align alignment, float pixel)
    {
        if (length <= pixel || alignment == Align.Start)
            return 0;
        float end = (length - pixel) / length;
        return alignment == Align.Center ? end / 2 : end;
    }
}
