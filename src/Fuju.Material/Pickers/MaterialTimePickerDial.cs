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

/// <summary>The clock face: twelve hour or minute labels around a selector, whose hand points at the chosen value.</summary>
internal sealed class MaterialTimePickerDial : Layout, IAnimator
{
    /// <summary>How many hours the outer ring marks.</summary>
    private const int Hours = 12;

    /// <summary>The angle between two adjacent labels: a full turn over twelve hours.</summary>
    private const double DegreesPerHour = 30;

    /// <summary>The box a label's text may take at full scale; a two-digit label fits it.</summary>
    private const float LabelWidth = 36;
    private const float LabelHeight = 32;

    private readonly Node _selector;
    private readonly TextNode[] _labels;
    private readonly Func<bool> _use24;
    private readonly Func<TimeOnly> _time;
    private readonly Func<int> _segment;
    private readonly Action<int> _select;
    private Track _hand;
    private AnimationClock? _clock;
    private bool _registered;

    /// <summary>Creates the dial around its selector and its labels.</summary>
    public MaterialTimePickerDial(Node selector, TextNode[] labels, Func<bool> use24,
        Func<TimeOnly> time, Func<int> segment, Action<int> select)
    {
        _selector = selector;
        _labels = labels;
        _use24 = use24;
        _time = time;
        _segment = segment;
        _select = select;
        AddChild(selector);
        foreach (TextNode label in labels)
            AddChild(label);
        _hand.SnapTo(new Vector4(TargetIndex, TargetRadius, 0, 0));
        this.Draggable(OnDrag);
    }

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
        base.OnUnmount();
    }

    /// <summary>Moves the hand to the selected value, taking the shorter way round the dial.</summary>
    public void Retarget()
    {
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

        _hand.StartSpring(_hand.Value, new Vector4(target, radius, 0, 0), MaterialMotion.SpatialFast);
        if (!_registered)
        {
            _registered = true;
            _clock.Add(this);
        }
    }

    private float TargetIndex =>
        _segment() == (int)MaterialTimePickerPart.Minute ? _time().Minute / 5 : _time().Hour % Hours;

    private float TargetRadius =>
        _segment() == (int)MaterialTimePickerPart.Hour && _use24() && _time().Hour >= Hours
            ? MaterialTimePickerTokens.DialInnerRadius
            : MaterialTimePickerTokens.DialLabelRadius;

    /// <inheritdoc/>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _hand.Advance(now, reduceMotion);
        _selector.InvalidatePaint();
        if (!running)
            _registered = false;
        return running;
    }

    private void OnDrag(DragEventArgs e)
    {
        if (!IsEffectivelyEnabled)
            return;
        if (e.Phase is not (DragPhase.Started or DragPhase.Moved))
            return;

        // A press selects the number under the pointer; moving the pointer continues on the numbers it passes.
        Point pointer = e.Phase == DragPhase.Started
            ? e.StartPosition
            : new Point(e.StartPosition.X + e.Total.X, e.StartPosition.Y + e.Total.Y);
        SelectAt(pointer);
    }

    /// <summary>Selects the hour or minute the pointer points at, in the segment the dial is showing.</summary>
    private void SelectAt(Point pointer)
    {
        const float centre = MaterialTimePickerTokens.DialSize / 2;
        float dx = pointer.X - centre;
        float dy = pointer.Y - centre;
        double degrees = (Math.Atan2(dy, dx) * 180 / Math.PI) + 90;
        if (degrees < 0)
            degrees += 360;
        int hour = (int)Math.Round(degrees / DegreesPerHour, MidpointRounding.AwayFromZero) % Hours;

        if (_segment() == (int)MaterialTimePickerPart.Minute)
        {
            _select(hour);
            return;
        }

        // A twenty-four-hour dial has an inner ring for 12–23; a pointer nearer the centre chooses it.
        bool inner = _use24()
            && Math.Sqrt((dx * dx) + (dy * dy)) < (MaterialTimePickerTokens.DialInnerRadius + MaterialTimePickerTokens.DialLabelRadius) / 2;
        _select(inner ? hour + Hours : hour);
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

        int child = 1;
        for (int i = 0; i < _labels.Length; i++)
        {
            // Only the inner ring's labels are drawn when the dial shows twenty-four hours.
            if (i >= Hours && (!_use24() || _segment() != (int)MaterialTimePickerPart.Hour))
                continue;
            bool inner = _use24() && i >= Hours;
            double angle = ((i % Hours) * Math.PI / 6) - (Math.PI / 2);
            float radius = (inner ? MaterialTimePickerTokens.DialInnerRadius : MaterialTimePickerTokens.DialLabelRadius) * scale;
            LayoutChild label = children[child++];
            Size size = label.Measure(Constraints.Loose(new Size(LabelWidth * scale, LabelHeight * scale)));
            label.Place(
                centre + ((float)Math.Cos(angle) * radius) - (size.Width / 2),
                centre + ((float)Math.Sin(angle) * radius) - (size.Height / 2));
        }

        return constraints.Constrain(new Size(side, side));
    }
}
