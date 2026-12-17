// Adapted from AppBar.kt, FloatingToolbar.kt, FlingCalculator.kt and SplineBasedDecay.kt,
// Copyright 2020-2024 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using System.Numerics;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;

namespace Fuju.Material;

/// <summary>Motion shared by top bars, bottom bars and floating toolbars. Zero is shown, the limit is collapsed.</summary>
internal sealed class AppBarMotion(IAnimator owner, Spring snap)
{
    // Ours: a wheel has no lift event. Wait for a pause and for the scroller to finish gliding.
    private static readonly TimeSpan WheelPause = TimeSpan.FromMilliseconds(100);

    private readonly Signal<float> _offset = new(0);
    private readonly Signal<float> _limit = new(0);
    private AnimationClock? _clock;
    private Track _track;
    private Animation _animation;
    private TimeSpan _lastScroll;
    private bool _trackpad;

    private enum Animation : byte { Wheel, Decay, Snap }

    internal float Limit
    {
        get => _limit.Value;
        set => _limit.Value = MathF.Min(0, value);
    }

    internal float Offset => Math.Clamp(_offset.Value, Limit, 0);
    internal float Fraction => Limit == 0 ? 0 : Offset / Limit;
    internal float WheelTarget => _track.IsActive && _animation == Animation.Wheel ? _track.Target.X : Offset;
    internal bool Held { get; private set; }

    private void UseClock(AnimationClock? clock)
    {
        if (clock is null || ReferenceEquals(clock, _clock))
            return;
        _clock?.Remove(owner);
        _track.Stop();
        _clock = clock;
    }

    internal void Hold(AnimationClock? clock)
    {
        UseClock(clock);
        _track.Stop();
        Held = true;
    }

    internal float MoveBy(float delta)
    {
        float from = Offset;
        float to = Math.Clamp(from + delta, Limit, 0);
        _offset.Value = to;
        return to - from;
    }

    internal float Release(float velocity)
    {
        if (!Held)
            return 0;
        Held = false;
        return Settle(velocity);
    }

    internal void Wheel(ScrollEventArgs e, AnimationClock? clock)
    {
        UseClock(clock);
        if (e.Phase is ScrollPhase.MayBegin or ScrollPhase.Began or ScrollPhase.Changed && !e.IsMomentum)
            _trackpad = true;
        else if (e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled)
            _trackpad = false;
        ScheduleSettle();
    }

    internal void WheelTo(float to, bool glide)
    {
        if (glide && _clock is { ReducesMotion: false } clock)
        {
            // Ours: discrete notches glide over the same curve as Fuju's scroller.
            float from = Offset;
            _animation = Animation.Wheel;
            _track.StartTween(At(from), At(to),
                new Motion(Scroller.SmoothScrollDuration(to - from), Scroller.SmoothScrollEasing));
            clock.Add(owner);
            return;
        }
        _track.Stop();
        _offset.Value = to;
        ScheduleSettle();
    }

    internal void Follow(float delta, AnimationClock? clock)
    {
        UseClock(clock);
        _track.Stop();
        MoveBy(delta);
        ScheduleSettle();
    }

    private void ScheduleSettle()
    {
        if (_clock is null || Held)
            return;
        _lastScroll = _clock.Now;
        if (!_trackpad && !AtRest)
            _clock.Add(owner);
    }

    // Source: AppBar.kt, settleAppBar and settleAppBarBottom, and FloatingToolbar.kt,
    // settleFloatingToolbar. Near zero the fraction may be inexact. A partial bar first
    // coasts with any leftover speed, then snaps to the closer end.
    private bool AtRest => Fraction is < .01f or 1;

    private float Settle(float velocity)
    {
        if (AtRest)
            return 0;
        if (_clock is not { ReducesMotion: false } clock)
        {
            _offset.Value = Fraction < .5f ? 0 : Limit;
            return 0;
        }

        if (MathF.Abs(velocity) > 1 && StartDecay(velocity))
        {
            // Ours: the velocity pass is synchronous. Reserve the speed here so the same
            // release does not also start the scroller's overscroll animation.
            clock.Add(owner);
            return velocity;
        }
        StartSnap();
        clock.Add(owner);
        return 0;
    }

    private static Vector4 At(float offset) => new(offset, 0, 0, 0);

    private void StartSnap()
    {
        _animation = Animation.Snap;
        _track.StartSpring(At(Offset), At(Fraction < .5f ? 0 : Limit), snap);
    }

    // Source: SplineBasedDecay.kt, computeSplineInfo. Ours: evaluate the same cubic directly
    // with Fuju's easing instead of interpolating between a hundred tabulated samples.
    private const float Inflection = .35f;
    // Source: SplineBasedDecay.kt, P1, StartTension, P2 and EndTension.
    private static readonly Easing Spline = Easing.CubicBezier(.5f * Inflection, .5f, Inflection, 1);
    private static readonly double DecelerationRate = Math.Log(.78) / Math.Log(.9);

    private bool StartDecay(float velocity)
    {
        // Source: FlingCalculator.kt, flingInfo and computeDeceleration. Android's
        // SplineBasedFloatDecayAnimationSpec uses ViewConfiguration.java's SCROLL_FRICTION.
        // Both speed and distance here are in logical pixels, so density cancels out.
        const float friction = 9.80665f * 39.37f * 160 * .84f * .015f;
        double seconds = Math.Pow(Inflection * Math.Abs(velocity) / friction, 1 / (DecelerationRate - 1));
        if (!(seconds > 0 && seconds < TimeSpan.MaxValue.TotalSeconds))
            return false;
        float distance = (float)(Inflection * velocity * seconds);
        var duration = TimeSpan.FromMilliseconds((long)(seconds * 1000));
        _animation = Animation.Decay;
        _track.StartTween(At(Offset), At(Offset + distance), new Motion(duration, Spline));
        return true;
    }

    internal bool Tick(TimeSpan now, bool reduceMotion, Scroller? scroller)
    {
        if (Held)
            return false;
        if (_track.IsActive)
        {
            bool running = _track.Advance(now, reduceMotion);
            float offset = Math.Clamp(_track.Value.X, Limit, 0);
            _offset.Value = offset;
            if (_animation == Animation.Decay && (offset == Limit || offset == 0))
            {
                _track.Stop();
                return false;
            }
            if (running)
                return true;
            if (_animation == Animation.Decay)
            {
                if (reduceMotion)
                    _offset.Value = Fraction < .5f ? 0 : Limit;
                else
                    StartSnap();
                return _track.IsActive;
            }
            if (_animation == Animation.Snap)
                return false;
            _lastScroll = now;
        }

        if (AtRest || _trackpad)
            return false;
        if (scroller is { IsScrollAnimating: true })
            _lastScroll = now;
        if (now - _lastScroll < WheelPause)
            return true;
        Settle(0);
        return _track.IsActive;
    }
}
