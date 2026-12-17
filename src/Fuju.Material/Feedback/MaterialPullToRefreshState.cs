using Fuju.Animation;

namespace Fuju.Material;

/// <summary>
/// The distance a refresh indicator has travelled, as in PullToRefresh.kt's <c>PullToRefreshState</c>.
/// One box owns the state's animation clock while mounted. Moving the indicator never requests a refresh.
/// </summary>
public sealed class MaterialPullToRefreshState
{
    // Source: PullToRefresh.kt, PullToRefreshStateImpl.animateToThreshold and animateToHidden use
    // Animatable.animateTo's Float spring (Spring.StiffnessMedium, DampingRatioNoBouncy, Float threshold).
    private static readonly Spring Settle = new(1500, 1, .01f);

    private readonly Signal<Animated<float>?> _motion = new(null);
    private readonly Signal<float> _rest = new(0);
    private readonly Signal<bool> _refreshing = new(false);

    /// <summary>Zero when hidden, one at the threshold, greater than one on an overpull. Tracked.</summary>
    public float DistanceFraction => _motion.Value?.Value ?? _rest.Value;

    /// <summary>Whether the indicator is moving under its spring.</summary>
    public bool IsAnimating => _motion.Value?.IsRunning == true;

    /// <summary>Whether the application is refreshing the box's content. Tracked.</summary>
    public bool IsRefreshing => _refreshing.Value;

    /// <summary>Moves the indicator to the threshold without calling the refresh handler.</summary>
    public void AnimateToThreshold() => AnimateTo(1);

    /// <summary>Moves the indicator back out of view.</summary>
    public void AnimateToHidden() => AnimateTo(0);

    /// <summary>Puts the indicator at a nonnegative multiple of its resting distance, stopping its spring.</summary>
    public void SnapTo(float fraction)
    {
        if (!float.IsFinite(fraction) || fraction < 0)
            throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "A pull distance must be finite and nonnegative.");
        if (_motion.Peek() is { } motion)
            motion.SnapTo(fraction);
        else
            _rest.Value = fraction;
    }

    private void AnimateTo(float target)
    {
        if (_motion.Peek() is { } motion && motion.Clock?.ReducesMotion == false)
            _ = motion.AnimateTo(target, Settle);
        else
            SnapTo(target);
    }

    internal void Attach(AnimationClock clock, bool refreshing)
    {
        // Source: PullToRefreshModifierNode.onAttach, put an existing refresh straight at the threshold.
        if (_motion.Peek() is not null)
            throw new InvalidOperationException("A pull-to-refresh state can drive only one mounted box.");
        _refreshing.Value = refreshing;
        _motion.Value = Animated.Create(refreshing ? 1f : 0f, clock);
    }

    internal void SetRefreshing(bool refreshing)
    {
        if (_refreshing.Peek() == refreshing)
            return;
        _refreshing.Value = refreshing;
        AnimateTo(refreshing ? 1 : 0);
    }

    internal void Detach()
    {
        _motion.Peek()?.Stop();
        _rest.Value = 0;
        _motion.Value = null;
        _refreshing.Value = false;
    }
}
