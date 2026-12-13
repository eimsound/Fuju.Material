using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;


/// <summary>A Material range slider with independently adjustable start and end handle semantics.</summary>
public sealed class MaterialRangeSliderNode : Layout
{
    private readonly Func<double> _start;
    private readonly Func<double> _end;
    private readonly Action<double> _setStart;
    private readonly Action<double> _setEnd;
    private readonly double _minimum;
    private readonly double _maximum;
    private readonly int _steps;
    private readonly MaterialSliderMetrics _metrics;
    private readonly MaterialSliderTrack _track;
    private readonly Node _startThumb;
    private readonly Node _endThumb;

    private float _travel;
    private bool _dragStart;
    private bool _dragging;
    private double _dragFraction;
    private float _paintedLow = float.NaN;
    private float _paintedHigh = float.NaN;
    private double _pressFraction;
    private bool _dragged;
    private bool _undecided;

    // Ours: Slider.kt takes the pointer's slop here, which for a mouse is 0.125 dp (DragGestureDetector.kt, mouseSlop):
    // too little for a press to land on two handles that have met. A press inside both drawn handles, half their width
    // from each centre, is on both.
    private const float CaptureSlop = MaterialSliderMetrics.HandleWidth / 2;

    internal MaterialRangeSliderNode(Func<double> start, Action<double> setStart, Func<double> end, Action<double> setEnd,
        double minimum, double maximum, int steps, string? startName, string? endName, MaterialSliderMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(setStart);
        ArgumentNullException.ThrowIfNull(end);
        ArgumentNullException.ThrowIfNull(setEnd);
        MaterialSliderNode.Validate(minimum, maximum, steps);

        _start = start;
        _end = end;
        _setStart = setStart;
        _setEnd = setEnd;
        _minimum = minimum;
        _maximum = maximum;
        _steps = steps;
        _metrics = metrics;

        // Source: Slider.kt, rangeSliderOnKeyEvents. Core's Adjustable gives each handle its focus and its range semantics;
        // the handle's own key handler runs first, for the reference's stepping, pages and limits.
        double delta = SliderMath.KeyDelta(minimum, maximum, steps);
        double page = SliderMath.KeyPage(steps) * delta;
        _startThumb = new MaterialSliderThumb(_metrics)
            .Adjustable(start, v => SetStart(SliderMath.Snap(v, minimum, maximum, steps)), minimum, maximum, delta, page)
            .AccessibleName(startName ?? "Start");
        _endThumb = new MaterialSliderThumb(_metrics)
            .Adjustable(end, v => SetEnd(SliderMath.Snap(v, minimum, maximum, steps)), minimum, maximum, delta, page)
            .AccessibleName(endName ?? "End");
        _startThumb.OnControlKeyDown(e => OnKey(e, start: true), first: true);
        _endThumb.OnControlKeyDown(e => OnKey(e, start: false), first: true);

        _track = new MaterialSliderTrack(() => (LowFraction, HighFraction), () => _steps, () => true, () => false,
            () => true, null, () => _metrics, static () => default, static () => null)
        {
            PaintsFirst = true,
            PaintsSecond = true,
            FirstNarrowed = () => MaterialSlider.IsNarrowed(this, _startThumb, _dragging && _dragStart),
            SecondNarrowed = () => MaterialSlider.IsNarrowed(this, _endThumb, _dragging && !_dragStart),
        };

        this.AddInteractionFollower(_track);
        _startThumb.AddInteractionFollower(_track);
        _endThumb.AddInteractionFollower(_track);
        AddChild(_track);
        AddChild(_startThumb);
        AddChild(_endThumb);
        this.Cursor(CursorShape.PointingHand).Draggable(OnDrag);
        Binding<double>.Start(this, start, static (node, _) => ((MaterialRangeSliderNode)node).Changed());
        Binding<double>.Start(this, end, static (node, _) => ((MaterialRangeSliderNode)node).Changed());
    }

    /// <summary>The start thumb node and its slider semantics.</summary>
    public Node StartThumb => _startThumb;

    /// <summary>The end thumb node and its slider semantics.</summary>
    public Node EndThumb => _endThumb;

    /// <summary>The geometry this slider was built with.</summary>
    public MaterialSliderMetrics Metrics => _metrics;

    private double Low => Math.Clamp(Reactive.Untracked(_start), _minimum, _maximum);

    private double High => Math.Clamp(Reactive.Untracked(_end), _minimum, _maximum);

    private double LowFraction => (_maximum > _minimum) ? (Low - _minimum) / (_maximum - _minimum) : 0;

    private double HighFraction => (_maximum > _minimum) ? (High - _minimum) / (_maximum - _minimum) : 0;

    // Source: Slider.kt, RangeSliderState.startValue and endValue: each value is kept on its own side of the other, and
    // the two may be equal.
    private void SetStart(double value) => _setStart(Math.Clamp(value, _minimum, High));

    private void SetEnd(double value) => _setEnd(Math.Clamp(value, Low, _maximum));

    private void OnKey(KeyEventArgs e, bool start)
    {
        if (e.Handled || e.Target != (start ? _startThumb : _endThumb))
            return;
        double low = Low;
        double high = High;
        // Source: Slider.kt, rangeSliderOnKeyEvents: the start handle moves within the range's start and the end value,
        // the end handle within the start value and the range's end; Home and End go to those limits.
        if (SliderMath.KeyTarget(e, start ? low : high, _minimum, _maximum, _steps, vertical: false,
                reverse: IsRightToLeft, IsRightToLeft, start ? _minimum : low, start ? high : _maximum) is not { } target)
            return;
        double snapped = SliderMath.Snap(target, _minimum, _maximum, _steps);
        if (start)
            SetStart(snapped);
        else
            SetEnd(snapped);
        e.Handled = true;
    }

    /// <summary>
    /// Lays the handles out again, repaints the track, and moves a handle over when its value changed from somewhere
    /// else; a drag of this slider is drawn where it is so that the handle follows the pointer.
    /// </summary>
    private void Changed()
    {
        if (!IsMounted)
            return;

        InvalidateOwnLayout();
        _track.InvalidatePaint();

        float low = (float)LowFraction;
        float high = (float)HighFraction;
        if (!_dragging)
        {
            float fromLow = _track.Painted(first: true, _paintedLow);
            float fromHigh = _track.Painted(first: false, _paintedHigh);
            if (float.IsFinite(fromLow) && MathF.Abs(low - fromLow) > 0.0005f)
                _track.Glide(first: true, fromLow, low);
            if (float.IsFinite(fromHigh) && MathF.Abs(high - fromHigh) > 0.0005f)
                _track.Glide(first: false, fromHigh, high);
        }

        _paintedLow = low;
        _paintedHigh = high;
    }

    private float Axis(double fraction) =>
        MaterialSliderGeometry.Along((float)Math.Clamp(fraction, 0, 1), _steps, _travel, _metrics.TrackCorner);

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size own = constraints.Constrain(new Size(
            constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSliderMetrics.DefaultLength,
            _metrics.TargetHeight));
        _travel = MathF.Max(0, own.Width - MaterialSliderMetrics.HandleWidth);

        // The first layout fixes where the handles are, so that a later change of a value has somewhere to glide from.
        if (!float.IsFinite(_paintedLow))
            _paintedLow = (float)LowFraction;
        if (!float.IsFinite(_paintedHigh))
            _paintedHigh = (float)HighFraction;

        float low = (MaterialSliderMetrics.HandleWidth / 2) + Axis(LowFraction);
        float high = (MaterialSliderMetrics.HandleWidth / 2) + Axis(HighFraction);
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            Node node = child.Node;
            float? center = ReferenceEquals(node, _startThumb) ? low : ReferenceEquals(node, _endThumb) ? high : null;
            if (center is { } along)
            {
                MaterialSliderGeometry.Place(child, along - (MaterialSliderMetrics.HandleWidth / 2),
                    (own.Height - _metrics.HandleLength) / 2,
                    MaterialSliderMetrics.HandleWidth, _metrics.HandleLength);
            }
            else
            {
                MaterialSliderGeometry.Place(child, 0, 0, own.Width, own.Height);
            }
        }

        return own;
    }

    private void OnDrag(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started)
        {
            float x = e.StartPosition.X;
            float a = (MaterialSliderMetrics.HandleWidth / 2) + Axis(LowFraction);
            float b = (MaterialSliderMetrics.HandleWidth / 2) + Axis(HighFraction);
            if (IsRightToLeft)
            {
                a = Bounds.Size.Width - a;
                b = Bounds.Size.Width - b;
            }

            // Source: Slider.kt, rangeSliderPressDragModifier: the nearer handle takes the press; at equal distances the
            // start handle takes one before it and the end handle one on or after it.
            float toStart = MathF.Abs(x - a);
            float toEnd = MathF.Abs(x - b);
            _dragStart = toStart != toEnd ? toStart < toEnd : (IsRightToLeft ? a < x : a > x);
            _undecided = toStart <= CaptureSlop && toEnd <= CaptureSlop;
            _dragging = true;
            _dragged = false;
            _pressFraction = PointFraction(x);
            return;
        }

        if (e.Phase == DragPhase.Moved)
        {
            if (!_dragged)
            {
                // Source: Slider.kt, rangeSliderPressDragModifier, shouldUpdateCapturedThumb: when the press was within
                // the slop of both handles, the direction of the drag picks the one that can move that way.
                if (_undecided)
                    _dragStart = IsRightToLeft ? e.Total.X >= 0 : e.Total.X < 0;
                _dragged = true;
                _dragFraction = _pressFraction;
                Move(_dragFraction);
            }

            Move(_dragFraction + ((IsRightToLeft ? -e.Total.X : e.Total.X) / MathF.Max(_travel, 1)));
            return;
        }

        if (!_dragged)
            Click(_dragStart);

        _dragging = false;
        InvalidateOwnLayout();
    }

    private double PointFraction(float x)
    {
        double fraction = Math.Clamp(
            (x - (MaterialSliderMetrics.HandleWidth / 2)) / MathF.Max(_travel, 1), 0, 1);
        return IsRightToLeft ? 1 - fraction : fraction;
    }

    /// <summary>
    /// A click takes the nearest handle to the value at once, and that handle moves over to it rather than appearing
    /// there.
    /// </summary>
    private void Click(bool start)
    {
        double fraction = Math.Clamp(_pressFraction, 0, 1);
        double value = SliderMath.Snap(_minimum + (fraction * (_maximum - _minimum)), _minimum, _maximum, _steps);
        if (start)
            SetStart(value);
        else
            SetEnd(value);
    }

    private void Move(double fraction)
    {
        double value = _minimum + (Math.Clamp(fraction, 0, 1) * (_maximum - _minimum));
        if (_dragStart)
            SetStart(SliderMath.Snap(value, _minimum, _maximum, _steps));
        else
            SetEnd(SliderMath.Snap(value, _minimum, _maximum, _steps));
        InvalidateOwnLayout();
        _track.InvalidatePaint();
    }
}
