// Adapted from AppBar.kt and FloatingToolbar.kt,
// Copyright 2020-2024 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using System.Numerics;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Motion shared by top bars, bottom bars and floating toolbars. Zero is shown, the limit is collapsed.</summary>
/// <remarks>The snap takes the spring of <paramref name="snap"/> in the theme of the node the last input came through.</remarks>
internal sealed class AppBarMotion(IAnimator owner, ThemeToken<Spring> snap)
{
    // Ours: a wheel has no lift event. Wait for a pause and for the scroller to finish gliding.
    private static readonly TimeSpan WheelPause = TimeSpan.FromMilliseconds(100);

    private readonly Signal<float> _offset = new(0);
    private readonly Signal<float> _limit = new(0);
    private AnimationClock? _clock;
    private Node? _node;
    private Track _track;
    private Animation _animation;
    private TimeSpan? _lastScroll;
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

    private void UseClock(Node? node)
    {
        AnimationClock? clock = node?.WindowHost?.Clock;
        if (clock is not null)
            _node = node;
        if (clock is null || ReferenceEquals(clock, _clock))
            return;
        _clock?.Remove(owner);
        _track.Stop();
        _clock = clock;
    }

    internal void Hold(Node? node)
    {
        UseClock(node);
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

    // Ours: the old page may disappear before the trackpad reports its end phase.
    internal void EndInput()
    {
        if (!Held && !_trackpad)
            return;
        Held = _trackpad = false;
        Settle(0);
    }

    internal void Wheel(ScrollEventArgs e, Node? node)
    {
        UseClock(node);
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

    internal float Follow(float delta, Node? node)
    {
        UseClock(node);
        _track.Stop();
        float moved = MoveBy(delta);
        ScheduleSettle();
        return moved;
    }

    private void ScheduleSettle()
    {
        if (_clock is null || Held)
            return;
        // Ours: date the wheel movement on the frame that presents it, even after a long pause.
        _lastScroll = null;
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
        bool coast = MathF.Abs(velocity) > 1 && MaterialFling.Start(ref _track, Offset, velocity) != 0;
        if (_clock is { ReducesMotion: false } clock)
        {
            if (coast)
                _animation = Animation.Decay;
            else
                StartSnap();
            clock.Add(owner);
        }
        else
        {
            // Ours: reduced motion skips the frames but keeps the destination of a flick.
            _offset.Value = SnapTarget(coast ? _track.Target.X : Offset);
            _track.Stop();
        }

        // Ours: the velocity pass is synchronous. Reserve the speed here so the same
        // release does not also start the scroller's overscroll animation.
        return coast ? velocity : 0;
    }

    private static Vector4 At(float offset) => new(offset, 0, 0, 0);

    private float SnapTarget(float offset) => offset > Limit * .5f ? 0 : Limit;

    private void StartSnap()
    {
        _animation = Animation.Snap;
        _track.StartSpring(At(Offset), At(SnapTarget(Offset)), snap.At(_node));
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
                    _offset.Value = SnapTarget(offset);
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
        _lastScroll ??= now;
        if (now - _lastScroll.Value < WheelPause)
            return true;
        Settle(0);
        return _track.IsActive;
    }
}
