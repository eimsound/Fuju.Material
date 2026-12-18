using System.Globalization;
using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The clock face: the hours' numbers and the minutes' around a selector, whose hand points at the chosen value. Both sets
/// are always there; the one the dial does not show is transparent, so that turning the dial cross-fades them.
/// </summary>
internal sealed class MaterialTimePickerDial : Layout, IAnimator
{
    /// <summary>How many hours the outer ring marks.</summary>
    private const int Hours = 12;

    /// <summary>The angle between two adjacent labels: a full turn over twelve hours.</summary>
    private const double DegreesPerHour = 30;

    private readonly Node _selector;
    private readonly MaterialTimePickerDialNumber[] _hours;
    private readonly MaterialTimePickerDialNumber[] _minutes;
    private readonly Func<bool> _use24;
    private readonly Func<TimeOnly> _time;
    private readonly Func<int> _segment;
    private readonly Action<int> _setHour;
    private readonly Action<int> _setMinute;
    private readonly Action _switchToMinute;
    private bool _dragged;
    private bool _following;
    private float _pointerIndex;
    private bool _switchPending;
    private TimeSpan? _switchAt;
    private Track _hand;
    private AnimationClock? _clock;
    private bool _registered;

    // Source: TimePicker.kt, AnalogTimePickerState.onTap: delay(100) between the hand reaching a tapped hour and the dial
    // turning to minutes.
    private static readonly TimeSpan SwitchDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>Creates the dial around its selector and its labels.</summary>
    /// <param name="selector">The canvas that draws the hand.</param>
    /// <param name="hours">The hours' numbers: the outer ring's twelve, then the inner ring's twelve on a 24-hour clock.</param>
    /// <param name="minutes">The minutes' twelve numbers.</param>
    /// <param name="use24">Whether the dial shows a 24-hour clock.</param>
    /// <param name="time">The time the picker holds.</param>
    /// <param name="segment">Which of the hour and the minute the dial shows.</param>
    /// <param name="setHour">Takes the hour the pointer chose: 0 to 23 on a 24-hour dial, 0 to 11 otherwise.</param>
    /// <param name="setMinute">Takes the minute the pointer chose.</param>
    /// <param name="switchToMinute">Turns the dial to minutes once an hour has been chosen.</param>
    public MaterialTimePickerDial(Node selector, MaterialTimePickerDialNumber[] hours,
        MaterialTimePickerDialNumber[] minutes, Func<bool> use24,
        Func<TimeOnly> time, Func<int> segment, Action<int> setHour, Action<int> setMinute, Action switchToMinute)
    {
        _selector = selector;
        _hours = hours;
        _minutes = minutes;
        _use24 = use24;
        _time = time;
        _segment = segment;
        _setHour = setHour;
        _setMinute = setMinute;
        _switchToMinute = switchToMinute;
        AddChild(selector);
        foreach (MaterialTimePickerDialNumber number in hours)
            AddChild(number);
        foreach (MaterialTimePickerDialNumber number in minutes)
            AddChild(number);
        _hand.SnapTo(new Vector4(TargetIndex, TargetRadius, 0, 0));
        this.Draggable(OnDrag);
    }

    // Source: TimePicker.kt, ClockDialNode handles taps and drags across the entire dial. The individual
    // numbers take keyboard and accessibility actions only, even where the two rings overlap.
    protected override Node? HitTestChildren(float x, float y) => null;

    /// <summary>Where the hand points, in hours or five-minute steps.</summary>
    public float HandIndex => _hand.Value.X;

    /// <summary>How far from the centre the hand's tip is.</summary>
    public float HandRadius => _hand.Value.Y;

    /// <summary>Where the hand's tip is heading.</summary>
    public float HandTargetRadius => _hand.Target.Y;

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        Retarget();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (_registered)
            _clock?.Remove(this);
        _registered = false;
        _clock = null;
        _switchPending = false;
        _switchAt = null;
        _following = false;
        base.OnUnmount();
    }

    /// <summary>Moves the hand to the selected value, taking the shorter way round the dial.</summary>
    public void Retarget()
    {
        if (_following)
        {
            // Source: TimePicker.kt, AnalogTimePickerState.rotateTo(animate = false): anim.snapTo(offsetAngle(angle)). While
            // it is dragged the hand points at the pointer, not at the value the pointer chose.
            _hand.SnapTo(new Vector4(_pointerIndex, TargetRadius, 0, 0));
            _selector.InvalidatePaint();
            return;
        }

        float target = TargetIndex;
        float current = _hand.Value.X;
        float radius = TargetRadius;
        while (target - current > Hours / 2f)
            target -= Hours;
        while (target - current < -Hours / 2f)
            target += Hours;
        if (MathF.Abs(_hand.Target.X - target) < 0.001f && MathF.Abs(_hand.Target.Y - radius) < 0.001f)
            return;

        if (_clock is null || _clock.ReducesMotion)
        {
            _hand.SnapTo(new Vector4(target, radius, 0, 0));
            InvalidatePaint();
            return;
        }

        // Source: TimePicker.kt, ClockFace: ClockDialModifier(..., MotionSchemeKeyTokens.DefaultSpatial.value()).
        // Ours: the hand's length takes the same spring when the hour crosses between the rings, where selectorPos changes it
        // at once.
        _hand.StartSpring(_hand.Value, new Vector4(target, radius, 0, 0), MaterialMotionTokens.SpatialDefault.At(this));
        Register();
    }

    private void Register()
    {
        if (_registered || _clock is null)
            return;
        _registered = true;
        _clock.Add(this);
    }

    // Source: TimePicker.kt, AnalogTimePickerState: minuteAngle = RadiansPerMinute * minute, so the hand points at the
    // minute itself, between two labels when it is not a multiple of five.
    private float TargetIndex =>
        _segment() == (int)MaterialTimePickerPart.Minute ? _time().Minute / 5f : _time().Hour % Hours;

    private float TargetRadius =>
        _segment() == (int)MaterialTimePickerPart.Hour && _use24() && _time().Hour >= Hours
            ? MaterialTimePickerTokens.DialInnerRadius
            : MaterialTimePickerTokens.DialLabelRadius;

    /// <inheritdoc/>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _hand.Advance(now, reduceMotion);
        _selector.InvalidatePaint();
        if (!running && _switchPending)
        {
            // Source: TimePicker.kt, AnalogTimePickerState.onTap: rotateTo runs the hand to the tapped hour, then delay(100),
            // then selection = Minute.
            _switchAt ??= now + SwitchDelay;
            if (now >= _switchAt)
            {
                _switchPending = false;
                _switchAt = null;
                _switchToMinute();
            }

            return true;
        }

        if (!running)
            _registered = false;
        return running;
    }

    // Source: TimePicker.kt, ClockDialNode: detectTapGestures' onTap rounds to an hour or to five minutes and animates the
    // hand; detectDragGestures follows the pointer to the nearest hour or the nearest single minute, and turns the dial to
    // minutes when the drag ends. A press alone changes nothing.
    // Ours: the drag starts at the pointer's first move, where detectDragGestures waits for the pointer's slop.
    private void OnDrag(DragEventArgs e)
    {
        if (!IsEffectivelyEnabled)
            return;
        switch (e.Phase)
        {
            case DragPhase.Started:
                _dragged = false;
                return;
            case DragPhase.Moved:
                if (!_dragged && e.Total.X == 0 && e.Total.Y == 0)
                    return;
                _dragged = true;
                DragTo(new Point(e.StartPosition.X + e.Total.X, e.StartPosition.Y + e.Total.Y));
                return;
            case DragPhase.Ended:
                if (!_dragged)
                {
                    Tap(e.StartPosition);
                    return;
                }

                _dragged = false;
                _following = false;
                if (_segment() == (int)MaterialTimePickerPart.Hour)
                    _switchToMinute();
                Retarget();
                return;
            default:
                _dragged = false;
                _following = false;
                Retarget();
                return;
        }
    }

    /// <summary>The pointer's direction from the dial's centre in degrees clockwise from twelve, and its distance.</summary>
    private (double Degrees, float Distance) Polar(Point pointer)
    {
        // The dial is smaller than DialSize in a short horizontal picker; its centre is the centre of what was laid out.
        float centre = Side / 2;
        float dx = pointer.X - centre;
        float dy = pointer.Y - centre;
        double degrees = (Math.Atan2(dy, dx) * 180 / Math.PI) + 90;
        if (degrees < 0)
            degrees += 360;
        return (degrees, MathF.Sqrt((dx * dx) + (dy * dy)));
    }

    private float Side => Bounds.Width > 0 ? Bounds.Width : MaterialTimePickerTokens.DialSize;

    // Source: TimePicker.kt, moveSelector: on a 24-hour dial a pointer nearer the centre than MaxDistance, 74 dp of the
    // 256 dp dial, chooses the inner ring's hours, 12 to 23.
    private bool IsInner(float distance) =>
        _use24() && distance < MaterialTimePickerTokens.DialInnerMaxDistance * Side / MaterialTimePickerTokens.DialSize;

    private void DragTo(Point pointer)
    {
        (double degrees, float distance) = Polar(pointer);
        _switchPending = false;
        _switchAt = null;
        _following = true;
        _pointerIndex = (float)(degrees / DegreesPerHour);
        if (_segment() == (int)MaterialTimePickerPart.Minute)
        {
            // Source: TimePicker.kt, AnalogTimePickerState.rotateTo and toMinute: the nearest single minute.
            _setMinute((int)Math.Round(degrees / 6, MidpointRounding.AwayFromZero) % 60);
        }
        else
        {
            int hour = (int)Math.Round(degrees / DegreesPerHour, MidpointRounding.AwayFromZero) % Hours;
            _setHour(IsInner(distance) ? hour + Hours : hour);
        }

        Retarget();
    }

    private void Tap(Point pointer)
    {
        (double degrees, float distance) = Polar(pointer);
        int step = (int)Math.Round(degrees / DegreesPerHour, MidpointRounding.AwayFromZero) % Hours;
        bool minute = _segment() == (int)MaterialTimePickerPart.Minute;
        Choose(minute ? step : IsInner(distance) ? step + Hours : step, minute, switchToMinute: true, snap: false);
    }

    /// <summary>
    /// Chooses a number of the dial that is shown, as AnalogTimePickerState.onTap does for a tap on the dial and for a
    /// number's own click.
    /// </summary>
    /// <param name="number">The hour, 0 to 23, or the minute's place round the dial, 0 to 11.</param>
    /// <param name="minute">Whether the number is a minute's.</param>
    /// <param name="switchToMinute">Whether choosing an hour turns the dial to minutes: autoSwitchToMinute.</param>
    /// <param name="snap">Whether the hand goes there at once, as a number's click does with SnapSpec.</param>
    internal void Choose(int number, bool minute, bool switchToMinute, bool snap)
    {
        _following = false;
        _switchPending = false;
        _switchAt = null;
        if (minute)
        {
            // Source: TimePicker.kt, onTap: round(angle / RadiansPerMinute / 5f) * 5f, the nearest five minutes.
            _setMinute(number * 5);
            Retarget();
            if (snap)
                SnapHand();
            return;
        }

        _setHour(number);
        Retarget();
        if (snap)
            SnapHand();
        if (!switchToMinute)
            return;
        if (_clock is null)
        {
            _switchToMinute();
            return;
        }

        _switchPending = true;
        _switchAt = null;
        Register();
    }

    // Source: TimePicker.kt, ClockText.onClockTextClick: state.onTap(..., animationSpec = SnapSpec()).
    private void SnapHand()
    {
        _hand.SnapTo(new Vector4(TargetIndex, TargetRadius, 0, 0));
        _selector.InvalidatePaint();
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size available = constraints.Constrain(new Size(
            MathF.Min(MaterialTimePickerTokens.DialSize, constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialTimePickerTokens.DialSize),
            MathF.Min(MaterialTimePickerTokens.DialSize, constraints.HasBoundedHeight ? constraints.MaxHeight : MaterialTimePickerTokens.DialSize)));
        float side = MathF.Min(available.Width, available.Height);
        float centre = side / 2;
        float scale = side / MaterialTimePickerTokens.DialSize;

        LayoutChild selector = children[0];
        selector.Measure(Constraints.Tight(new Size(side, side)));
        selector.Place(0, 0);

        // Source: TimePicker.kt, CircularLayout: each number's centre is radiusToSizeRatio of the dial's size from its
        // centre, the first at twelve o'clock and the rest clockwise; the inner ring's are the hours 12 to 23.
        float target = MaterialTimePickerDialNumber.TargetSize * scale;
        var item = Constraints.Tight(new Size(target, target));
        int child = 1;
        for (int i = 0; i < _hours.Length + _minutes.Length; i++)
        {
            int place = i < _hours.Length ? i : i - _hours.Length;
            bool inner = i < _hours.Length && place >= Hours;
            double angle = ((place % Hours) * Math.PI / 6) - (Math.PI / 2);
            float radius = (inner ? MaterialTimePickerTokens.DialInnerRadius : MaterialTimePickerTokens.DialLabelRadius) * scale;
            LayoutChild number = children[child++];
            Size size = number.Measure(item);
            number.Place(
                centre + ((float)Math.Cos(angle) * radius) - (size.Width / 2),
                centre + ((float)Math.Sin(angle) * radius) - (size.Height / 2));
        }

        return constraints.Constrain(new Size(side, side));
    }
}
