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
    private double _pressFraction;
    private bool _dragged;
    private bool _undecided;
    // The key whose press last moved the slider; its release ends the change.
    private NamedKey? _adjustingKey;
    private Action? _finished;
    private Action<DragEventArgs>? _dragHandler;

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
            .DefaultName(() => startName ?? MaterialText.SliderRangeStart);
        _endThumb = new MaterialSliderThumb(_metrics)
            .Adjustable(end, v => SetEnd(SliderMath.Snap(v, minimum, maximum, steps)), minimum, maximum, delta, page)
            .DefaultName(() => endName ?? MaterialText.SliderRangeEnd);
        // Each handle reaches only its own side of the other.
        _startThumb.SemanticBehaviour = new MaterialSliderSemantics(start, () => minimum, () => Math.Clamp(end(), minimum, maximum),
            SetStart, Finish, minimum, maximum, steps, Orientation.Horizontal);
        _endThumb.SemanticBehaviour = new MaterialSliderSemantics(end, () => Math.Clamp(start(), minimum, maximum), () => maximum,
            SetEnd, Finish, minimum, maximum, steps, Orientation.Horizontal);
        _startThumb.OnControlKeyDown(e => OnKey(e, start: true), first: true);
        _endThumb.OnControlKeyDown(e => OnKey(e, start: false), first: true);
        _startThumb.OnKeyUp(OnKeyUp);
        _endThumb.OnKeyUp(OnKeyUp);

        // Source: Slider.kt, RangeSliderImpl, isInsetFocusRing: read once, as the ripples read the theme configuration.
        bool insetRing = MaterialRipple.DefaultFocusIndicator == MaterialFocusIndicator.InsetRing;
        _track = new MaterialSliderTrack(Changed, () => _steps, () => true, () => false,
            () => true, null, () => _metrics, static () => default, static () => null)
        {
            PaintsFirst = true,
            PaintsSecond = true,
            FirstNarrowed = () => _dragged ? _dragStart : MaterialSlider.IsNarrowed(this, _startThumb, _dragStart),
            SecondNarrowed = () => _dragged ? !_dragStart : MaterialSlider.IsNarrowed(this, _endThumb, !_dragStart),
            FirstRinged = () => insetRing && _startThumb.IsFocusVisible,
            SecondRinged = () => insetRing && _endThumb.IsFocusVisible,
        };

        this.AddInteractionFollower(_track);
        _startThumb.AddInteractionFollower(_track);
        _endThumb.AddInteractionFollower(_track);
        // A handle narrows, and may be ringed, while it has the keyboard focus; losing it repaints too.
        _startThumb.OnFocusChanged(_ => _track.InvalidatePaint());
        _endThumb.OnFocusChanged(_ => _track.InvalidatePaint());
        AddChild(_track);
        AddChild(_startThumb);
        AddChild(_endThumb);
        // Source: Slider.kt, rangeSliderPressDragModifier shows the nearest thumb pressed
        // before the gesture chooses between a horizontal drag and a vertical scroll.
        this.OnPointerPressed(e =>
        {
            if (!_dragged && e.Button == PointerButton.Primary)
                SelectThumb(e.Position.X, e.PointerType);
        });
        this.Cursor(CursorShape.PointingHand).Draggable(FollowDrag, axis: Orientation.Horizontal);
        Binding<double>.Start(this, start, static (node, _) => ((MaterialRangeSliderNode)node).Changed());
        Binding<double>.Start(this, end, static (node, _) => ((MaterialRangeSliderNode)node).Changed());
    }

    /// <summary>The start thumb node and its slider semantics. It takes its own steps: <c>StartThumb.OnStep(...)</c>.</summary>
    public Node StartThumb => _startThumb;

    /// <summary>The end thumb node and its slider semantics. It takes its own steps: <c>EndThumb.OnStep(...)</c>.</summary>
    public Node EndThumb => _endThumb;

    /// <summary>The geometry this slider was built with.</summary>
    public MaterialSliderMetrics Metrics => _metrics;

    /// <summary>
    /// Runs when a change of either value ends: a drag or a tap is released, a key that moved a handle comes up, or
    /// assistive technology sets or steps a value. Each value along the way still goes to its setter, or each step to the
    /// <c>.OnStep(...)</c> handler of its handle.
    /// </summary>
    /// <param name="onValueChangeFinished">The callback, or <see langword="null"/> for none.</param>
    // Source: Slider.kt, RangeSlider's onValueChangeFinished: called when the drag ends, by rangeSliderOnKeyEvents on
    // KeyUp and by the handles' setProgress.
    public MaterialRangeSliderNode OnValueChangeFinished(Action? onValueChangeFinished)
    {
        _finished = onValueChangeFinished;
        return this;
    }

    private void Finish() => _finished?.Invoke();

    /// <summary>
    /// Calls a handler through each drag of a handle by the pointer, a tap on the track included, as
    /// <see cref="MaterialSliderNode.OnDrag"/> does. The values go to the setter of the one handle the drag moves; where
    /// both are under the pointer, its direction decides which.
    /// </summary>
    /// <param name="handler">Receives every step of the drag; the argument is reused between calls.</param>
    public MaterialRangeSliderNode OnDrag(Action<DragEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _dragHandler += handler;
        return this;
    }

    private void OnKeyUp(KeyEventArgs e)
    {
        if (_adjustingKey != e.Key.Named)
            return;
        _adjustingKey = null;
        Finish();
    }

    private double Low => Math.Clamp(Reactive.Untracked(_start), _minimum, _maximum);

    private double High => Math.Clamp(Reactive.Untracked(_end), _minimum, _maximum);

    private double LowFraction => (_maximum > _minimum) ? (Low - _minimum) / (_maximum - _minimum) : 0;

    private double HighFraction => (_maximum > _minimum) ? (High - _minimum) / (_maximum - _minimum) : 0;

    // Source: Slider.kt, RangeSliderState.startValue and endValue: each value is kept on its own side of the other, and
    // the two may be equal.
    private void SetStart(double value)
    {
        double next = Math.Clamp(value, _minimum, High);
        if (next != Low)
            _setStart(next);
    }

    private void SetEnd(double value)
    {
        double next = Math.Clamp(value, Low, _maximum);
        if (next != High)
            _setEnd(next);
    }

    private void OnKey(KeyEventArgs e, bool start)
    {
        Node thumb = start ? _startThumb : _endThumb;
        if (e.Handled || e.Target != thumb)
            return;
        double? step = SliderMath.KeyStep(e, _minimum, _maximum, _steps, vertical: false, reverse: IsRightToLeft,
            IsRightToLeft);
        // Ours: a handle's handler (.OnStep) takes a step as Fuju's own controls hand it over, before a value is read,
        // limited and snapped.
        if (step is not { } amount || !thumb.InvokeStep(amount))
        {
            double low = Low;
            double high = High;
            // Source: Slider.kt, rangeSliderOnKeyEvents: the start handle moves within the range's start and the end
            // value, the end handle within the start value and the range's end; Home and End go to those limits.
            if (SliderMath.KeyTarget(e, step, start ? low : high, start ? _minimum : low, start ? high : _maximum)
                is not { } target)
                return;
            double snapped = SliderMath.Snap(target, _minimum, _maximum, _steps);
            if (start)
                SetStart(snapped);
            else
                SetEnd(snapped);
        }

        _adjustingKey = e.Key.Named;
        e.Handled = true;
    }

    /// <summary>Lays the handles out again and repaints the track when a value changed.</summary>
    private void Changed()
    {
        if (!IsMounted)
            return;

        InvalidateOwnLayout();
        _track.InvalidatePaint();
    }

    private float Axis(double fraction) =>
        MaterialSliderGeometry.Along((float)Math.Clamp(fraction, 0, 1), _steps, _travel, _metrics.TrackCorner);

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size own = constraints.Constrain(new Size(
            constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSliderMetrics.DefaultLength,
            _metrics.TargetHeight));
        float travel = MathF.Max(0, own.Width - MaterialSliderMetrics.HandleWidth);

        bool resized = travel != _travel;
        _travel = travel;
        if (resized)
            _track.SnapTo(Axis(LowFraction), Axis(HighFraction));
        else if (_dragged)
            _track.Follow(Axis(LowFraction), Axis(HighFraction));
        else
            _track.GlideTo(Axis(LowFraction), Axis(HighFraction));
        (float low, float high) = _track.Positions(_travel);
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            Node node = child.Node;
            float? center = ReferenceEquals(node, _startThumb) ? low : ReferenceEquals(node, _endThumb) ? high : null;
            if (center is { } along)
            {
                MaterialSliderGeometry.Place(child, along,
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

    private void SelectThumb(float x, PointerType pointer)
    {
        if (IsRightToLeft)
            x = Bounds.Width - x;
        x -= MaterialSliderMetrics.HandleWidth / 2;
        (float a, float b) = _track.Positions(_travel);
        float toStart = MathF.Abs(x - a);
        float toEnd = MathF.Abs(x - b);

        // Source: Slider.kt, rangeSliderPressDragModifier selects the nearer thumb, then uses
        // the direction of the first drag if both are within the pointer's slop.
        _dragStart = toStart != toEnd ? toStart < toEnd : a > x;
        // Ours: count a mouse press inside both drawn handles as a press on both.
        float slop = MathF.Max(MaterialPointerSlop.For(pointer), MaterialSliderMetrics.HandleWidth / 2);
        _undecided = toStart <= slop && toEnd <= slop;
    }

    /// <summary>Moves a handle with the pointer and reports the drag around it.</summary>
    private void FollowDrag(DragEventArgs e)
    {
        DragPhase phase = e.Phase;
        if (phase == DragPhase.Started)
            _dragHandler?.Invoke(e);
        MoveWithPointer(e);
        // An application that took the slider away in between cancelled the drag, and has heard of that already.
        if (phase != DragPhase.Started && e.Phase == phase)
            _dragHandler?.Invoke(e);
    }

    private void MoveWithPointer(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started)
        {
            SelectThumb(e.StartPosition.X, e.PointerType);
            _pressFraction = PointFraction(e.StartPosition.X);
        }

        if (e.Phase is DragPhase.Started or DragPhase.Moved)
        {
            float delta = IsRightToLeft ? -e.Total.X : e.Total.X;
            if (!_dragged)
            {
                if (delta == 0)
                    return;
                if (_undecided)
                    _dragStart = delta < 0;
                _dragged = true;
                // Neither handle passes the other, so the press counts from where its handle can go.
                if (_dragStart)
                    _track.Grab(Axis(Math.Min(_pressFraction, HighFraction)), Axis(HighFraction));
                else
                    _track.Grab(Axis(LowFraction), Axis(Math.Max(_pressFraction, LowFraction)));
            }

            // Source: Slider.kt, rangeSliderPressDragModifier includes the entire initial
            // offset in totalDragOffset, including the part that crossed the threshold.
            SetFraction(_pressFraction + (delta / MathF.Max(_travel, 1)));
            return;
        }

        bool tap = !_dragged && MaterialSlider.IsTapRelease(e);
        if (tap)
            SetFraction(_pressFraction);
        if (_dragged || tap)
            Finish();
        _dragged = false;
        _track.InvalidatePaint();
    }

    private double PointFraction(float x)
    {
        double fraction = Math.Clamp(
            (x - (MaterialSliderMetrics.HandleWidth / 2)) / MathF.Max(_travel, 1), 0, 1);
        return IsRightToLeft ? 1 - fraction : fraction;
    }

    private void SetFraction(double fraction)
    {
        // Source: Slider.kt, RangeSliderState.onDrag keeps the handles ordered and only
        // reports a change if snapping and bounding the result gave a new range.
        double value = _minimum + (Math.Clamp(fraction, 0, 1) * (_maximum - _minimum));
        double snapped = SliderMath.Snap(value, _minimum, _maximum, _steps);
        if (_dragStart)
            SetStart(snapped);
        else
            SetEnd(snapped);
        if (_dragged)
            _track.Follow(Axis(LowFraction), Axis(HighFraction));
        Changed();
    }
}
