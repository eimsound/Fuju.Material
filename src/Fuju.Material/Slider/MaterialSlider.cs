using System.Numerics;
using Fuju.Animation;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive continuous, discrete and range sliders, horizontal or vertical, in five sizes.</summary>
public static class MaterialSlider
{
    /// <summary>Creates a horizontal slider. <paramref name="steps"/> counts permitted interior values; zero is continuous.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">
    /// A geometry of the caller's own; it replaces <paramref name="size"/> entirely, so a slider can keep a size's track
    /// and ask for a different handle, <c>For(size).With(handleLength: 60)</c>.
    /// </param>
    public static MaterialSliderNode Create(Func<double> value, Action<double> setValue, double minimum = 0,
        double maximum = 1, int steps = 0, string? name = null, MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        new(value, setValue, minimum, maximum, steps, name, Orientation.Horizontal, topToBottom: true,
            centered: false, metrics ?? MaterialSliderMetrics.For(size));

    /// <summary>Creates a horizontal slider whose active track extends from the physical midpoint to its handle.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    public static MaterialSliderNode Centered(Func<double> value, Action<double> setValue, double minimum = -1,
        double maximum = 1, int steps = 0, string? name = null, MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        new(value, setValue, minimum, maximum, steps, name, Orientation.Horizontal, topToBottom: true,
            centered: true, metrics ?? MaterialSliderMetrics.For(size));

    /// <summary>Creates a vertical slider, the size of a handle long.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="topToBottom">Whether the minimum is at the top, as Compose's <c>topToBottom</c>: the value grows downwards, and the up arrow lowers it.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    public static MaterialSliderNode CreateVertical(Func<double> value, Action<double> setValue, double minimum = 0,
        double maximum = 1, int steps = 0, string? name = null, bool topToBottom = true,
        MaterialSliderSize size = MaterialSliderSize.XSmall, MaterialSliderMetrics? metrics = null) =>
        new(value, setValue, minimum, maximum, steps, name, Orientation.Vertical, topToBottom, centered: false,
            metrics ?? MaterialSliderMetrics.For(size));

    /// <summary>Creates a horizontal range slider with two ordered handles and a non-crossing minimum separation.</summary>
    /// <param name="start">Reads the lower value.</param>
    /// <param name="setStart">Writes the lower value.</param>
    /// <param name="end">Reads the upper value.</param>
    /// <param name="setEnd">Writes the upper value.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="startName">Accessible name of the lower handle.</param>
    /// <param name="endName">Accessible name of the upper handle.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    public static MaterialRangeSliderNode Range(Func<double> start, Action<double> setStart, Func<double> end,
        Action<double> setEnd, double minimum = 0, double maximum = 1, int steps = 0, string? startName = "Start",
        string? endName = "End", MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        new(start, setStart, end, setEnd, minimum, maximum, steps, startName, endName, metrics ?? MaterialSliderMetrics.For(size));

    /// <summary>
    /// Whether a handle draws its narrow form: its own press, held key or visible focus, or the drag of the slider it
    /// belongs to, which the core reports on the control rather than on the part.
    /// </summary>
    internal static bool IsNarrowed(Node slider, Node thumb, bool dragging) =>
        thumb.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true } or { IsFocusVisible: true } ||
        (dragging && slider.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true });
}

/// <summary>
/// A Material slider: the size's track, its 4 dp wide handle and its stop marks, with an 8 dp gap on each side of the
/// handle. Horizontal sliders are at least 48 dp tall; vertical ones are a handle long.
/// </summary>
public sealed class MaterialSliderNode : Layout
{
    private readonly Func<double> _value;
    private readonly Action<double> _set;
    private readonly double _minimum;
    private readonly double _maximum;
    private readonly int _steps;
    private readonly Orientation _orientation;
    private readonly bool _topToBottom;
    private readonly bool _centered;
    private readonly MaterialSliderMetrics _metrics;
    private readonly MaterialSliderTrack _track;
    private readonly Node _thumb;
    /// <summary>The inset icon's side, in logical pixels: the official spec's 24 dp inset icon.</summary>
    private const float IconSize = 24;

    /// <summary>The smallest inset icon worth drawing; below it the track cannot hold one.</summary>
    private const float IconMinimumSize = 12;

    /// <summary>The margin between an inset icon and the track's edges, in logical pixels.</summary>
    private const float IconEdgeMargin = 4;

    private Func<double, VectorPath?>? _insetIcon;
    private float _insetIconMargin = MaterialSliderMetrics.InsetIconMargin;
    private Node? _valueLabel;
    private Func<string>? _valueFormat;

    private float _travel;
    private float _painted = float.NaN;
    private double _dragFraction;
    private double _pressFraction;
    private bool _dragged;
    private double _intermediate = double.NaN;

    internal MaterialSliderNode(Func<double> value, Action<double> setValue, double minimum, double maximum, int steps,
        string? name, Orientation orientation, bool topToBottom, bool centered, MaterialSliderMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(setValue);
        Validate(minimum, maximum, steps);

        _value = value;
        _set = setValue;
        _minimum = minimum;
        _maximum = maximum;
        _steps = steps;
        _orientation = orientation;
        _topToBottom = topToBottom;
        _centered = centered;
        _metrics = metrics;
        bool vertical = orientation == Orientation.Vertical;

        this.Adjustable(value, v => setValue(Snap(v)), minimum, maximum, Change, Change, orientation,
            reversed: vertical && topToBottom);
        if (name is not null)
            this.AccessibleName(name);

        _thumb = new MaterialSliderThumb(_metrics);
        _thumb.Style(MaterialSliderStyles.Thumb);
        _track = new MaterialSliderTrack(() => (CurrentFraction, CurrentFraction), () => _steps, () => false,
            () => _orientation == Orientation.Vertical, () => _topToBottom, () => _centered, () => _metrics,
            () => new MaterialSliderIconStyle(IconSize, IconEdgeMargin, _insetIconMargin, IconMinimumSize),
            () => _insetIcon?.Invoke(CurrentValue))
        {
            PaintsFirst = true,
            FirstNarrowed = () => MaterialSlider.IsNarrowed(this, _thumb, dragging: true),
        };

        this.AddInteractionFollower(_track);
        _thumb.AddInteractionFollower(_track);
        // The value label follows press, held keys, focus and the handle's own focus; the follower covers the pointer and
        // key states, and focus has its own callback because leaving focus is not an interaction-state change.
        _track.InteractionChanged = RefreshValueLabel;
        this.OnFocusChanged(_ => RefreshValueLabel());
        AddChild(_track);
        AddChild(_thumb);
        this.Style(MaterialSliderStyles.Root).Cursor(CursorShape.PointingHand).Draggable(OnDrag);
        Binding<double>.Start(this, value, static (node, _) => ((MaterialSliderNode)node).Changed());
    }

    /// <summary>The adjustable range behaviour.</summary>
    public RangeBehaviour Range => (RangeBehaviour)SemanticBehaviour!;

    /// <summary>The thumb node.</summary>
    public Node Thumb => _thumb;

    /// <summary>Whether the slider runs vertically.</summary>
    public bool IsVertical => _orientation == Orientation.Vertical;

    /// <summary>The geometry this slider was built with.</summary>
    public MaterialSliderMetrics Metrics => _metrics;

    /// <summary>Draws one icon at the slider's leading end, whatever the value.</summary>
    /// <param name="icon">The icon, such as a volume glyph on a volume slider, or <see langword="null"/> for none.</param>
    /// <param name="margin">The distance from the track's own end, in logical pixels.</param>
    public MaterialSliderNode InsetIcon(VectorPath? icon, float margin = MaterialSliderMetrics.InsetIconMargin) =>
        InsetIconForValue(icon is null ? null : _ => icon, margin);

    /// <summary>
    /// Draws the icon a value asks for inside the track at the end the value grows from — a volume slider shows a quieter
    /// glyph at the low stages and a louder one higher up, so the icon reports the state the value is in. The glyph is
    /// 24 px square with a 4 px margin from the track's edges, drawn above the track and never hidden or moved: a handle
    /// that reaches it passes underneath, where it takes the OnPrimary role, while on the inactive track it keeps
    /// OnSecondaryContainer. A range or centered slider has no single end the value grows from and draws none.
    /// </summary>
    /// <param name="iconForValue">Reads the icon for the current value, or <see langword="null"/> for none.</param>
    /// <param name="margin">The distance from the track's own end, in logical pixels.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="margin"/> is negative or not finite.</exception>
    public MaterialSliderNode InsetIconForValue(Func<double, VectorPath?>? iconForValue,
        float margin = MaterialSliderMetrics.InsetIconMargin)
    {
        if (!float.IsFinite(margin) || margin < 0)
            throw new ArgumentOutOfRangeException(nameof(margin), margin, "The margin must be a finite, non-negative length.");
        _insetIcon = iconForValue;
        _insetIconMargin = margin;
        _track.InvalidatePaint();
        return this;
    }

    /// <summary>
    /// Shows the value in a label above the handle while the slider is pressed, dragged or focused, in the inverse
    /// surface role the official spec gives it. The label's row is reserved above the track only while it is shown, and
    /// the label is one line, trimmed to the slider's width.
    /// </summary>
    /// <param name="format">Reads the text of the label; <see langword="null"/> removes the label.</param>
    /// <exception cref="InvalidOperationException">The slider is vertical, where a label above the handle has no room.</exception>
    public MaterialSliderNode ValueLabel(Func<string>? format)
    {
        if (format is not null && _orientation == Orientation.Vertical)
            throw new InvalidOperationException(
                "A vertical slider has no room for a value label above its handle; use a horizontal slider.");
        _valueFormat = format;
        if (format is null)
        {
            if (_valueLabel is not null)
            {
                RemoveChildAt(IndexOfChild(_valueLabel));
                _valueLabel = null;
            }

            InvalidateOwnLayout();
            return this;
        }

        if (_valueLabel is null)
        {
            var label = new TextNode { Wrapping = TextWrapping.NoWrap };
            label.Style(MaterialSliderStyles.ValueLabel).MaxLines(1);
            label.IsVisible = false;
            label.AccessibilityHidden(); // The handle already reports its value.
            _valueLabel = label;
            AddChild(label);
        }

        RefreshValueLabel();
        return this;
    }

    /// <summary>
    /// Shows or hides the value label as the interaction changes, outside the layout pass: a node measured while it was
    /// hidden keeps its zero size for the rest of that pass, and the label's row would not appear.
    /// </summary>
    private void RefreshValueLabel()
    {
        if (_valueLabel is null)
            return;
        bool shown = ShowsValueLabel;
        if (_valueLabel.IsVisible == shown)
            return;
        _valueLabel.IsVisible = shown;
        InvalidateOwnLayout();
        _track.InvalidatePaint();
    }

    /// <summary>
    /// Whether the value label is on show: the slider is pressed, holds a key or has focus, or its handle is focus-visible.
    /// The keyboard reaches the slider rather than the handle, so its own focus counts — the reference shows the value
    /// for a focused handle, and a keyboard user must see the same feedback a pointer user gets.
    /// </summary>
    private bool ShowsValueLabel =>
        _valueLabel is not null &&
        (IsFocused || GetInteraction() is { IsPressed: true } or { IsKeyPressed: true } || _thumb.IsFocused);

    private double Change => _steps == 0 ? (_maximum - _minimum) / 100 : (_maximum - _minimum) / (_steps + 1);

    private double CurrentValue => Math.Clamp(
        double.IsNaN(_intermediate) ? Reactive.Untracked(_value) : _intermediate, _minimum, _maximum);

    private double CurrentFraction => (_maximum > _minimum) ? (CurrentValue - _minimum) / (_maximum - _minimum) : 0;

    /// <summary>
    /// Lays the handle out again and repaints the track, and moves the handle over when the value changed from
    /// somewhere else: another control sharing the value, the keyboard, or the application. A drag of this slider is
    /// the one change that is drawn where it is, since the handle has to follow the pointer.
    /// </summary>
    private void Changed()
    {
        if (!IsMounted)
            return;

        InvalidateOwnLayout();
        _track.InvalidatePaint();

        float fraction = (float)CurrentFraction;
        if (!_dragged)
        {
            float from = _track.Painted(first: true, _painted);
            if (float.IsFinite(from) && MathF.Abs(fraction - from) > 0.0005f)
                _track.Glide(first: true, from, fraction);
        }

        _painted = fraction;
    }

    /// <summary>
    /// Where a fraction sits along the axis in this node's own, unmirrored coordinates: on the discrete inset grid when
    /// the value is between the ends, and flipped for a vertical slider that ends at the top. Fuju mirrors the handle
    /// placement for right-to-left layout itself.
    /// </summary>
    private float Axis(double fraction)
    {
        float along = MaterialSliderGeometry.Along((float)Math.Clamp(fraction, 0, 1), _steps, _travel,
            _metrics.TrackCorner);
        return _orientation == Orientation.Vertical && !_topToBottom ? _travel - along : along;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        bool vertical = _orientation == Orientation.Vertical;
        float extent = vertical
            ? (constraints.HasBoundedHeight ? constraints.MaxHeight : MaterialSliderMetrics.DefaultLength)
            : (constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSliderMetrics.DefaultLength);

        // A value label needs its own row above the track; without one nothing is reserved.
        Size labelSize = default;
        if (_valueLabel is TextNode label)
        {
            label.Content = _valueFormat?.Invoke() ?? "";
            float labelMax = constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSliderMetrics.DefaultLength;
            labelSize = Measure(children, label, new Constraints(0, labelMax, 0, float.PositiveInfinity));
        }

        float labelRow = labelSize.Height > 0 ? labelSize.Height + MaterialSliderMetrics.ValueLabelGap : 0;
        Size own = constraints.Constrain(vertical
            ? new Size(MathF.Max(_metrics.HandleLength, MaterialSliderMetrics.MinimumTarget), extent)
            : new Size(extent, _metrics.TargetHeight + labelRow));
        float span = vertical ? MathF.Max(0, own.Height - labelRow) : own.Width;
        _travel = MathF.Max(0, span - MaterialSliderMetrics.HandleWidth);

        // The first layout fixes where the handle is, so that a later change of the value has somewhere to glide from.
        if (!float.IsFinite(_painted))
            _painted = (float)CurrentFraction;

        float along = (MaterialSliderMetrics.HandleWidth / 2) + Axis(CurrentFraction);
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, _valueLabel))
            {
                float centred = (MaterialSliderMetrics.HandleWidth / 2) + along - (labelSize.Width / 2);
                Place(child, Math.Clamp(centred, 0, MathF.Max(0, own.Width - labelSize.Width)), 0,
                    labelSize.Width, labelSize.Height);
                continue;
            }

            if (ReferenceEquals(child.Node, _thumb))
            {
                float width = vertical ? _metrics.HandleLength : MaterialSliderMetrics.HandleWidth;
                float height = vertical ? MaterialSliderMetrics.HandleWidth : _metrics.HandleLength;
                float cross = labelRow + (((own.Height - labelRow) - height) / 2);
                Place(child,
                    vertical ? (own.Width - width) / 2 : along - (width / 2),
                    vertical ? labelRow + along - (height / 2) : cross,
                    width, height);
                continue;
            }

            // The track occupies what the label's row leaves.
            Place(child, 0, labelRow, own.Width, own.Height - labelRow);
        }

        return own;
    }

    /// <summary>A child measured with the constraints given, or zero when it is not a child.</summary>
    private static Size Measure(LayoutChildren children, Node node, Constraints constraints)
    {
        for (int i = 0; i < children.Count; i++)
            if (ReferenceEquals(children[i].Node, node))
                return children[i].Measure(constraints);
        return default;
    }

    private void OnDrag(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started)
        {
            // A press only notes where it landed: a drag follows the pointer from there, and a click takes the handle
            // over to it once the button comes up.
            _pressFraction = PointFraction(e.StartPosition);
            _dragged = false;
            return;
        }

        if (e.Phase == DragPhase.Moved)
        {
            if (!_dragged)
            {
                _dragged = true;
                _dragFraction = _pressFraction;
                Move(_dragFraction);
            }

            float delta = _orientation == Orientation.Vertical
                ? e.Total.Y * (_topToBottom ? 1 : -1)
                : (IsRightToLeft ? -e.Total.X : e.Total.X);
            Move(_dragFraction + (delta / MathF.Max(_travel, 1)));
            return;
        }

        if (!_dragged)
            Click();

        _intermediate = double.NaN;
        InvalidateOwnLayout();
    }

    /// <summary>
    /// A click takes the value at once, as Compose's sliding state does, and the handle moves over to it rather than
    /// appearing there.
    /// </summary>
    private void Click()
    {
        double fraction = Math.Clamp(_pressFraction, 0, 1);
        _set(Snap(_minimum + (fraction * (_maximum - _minimum))));
    }

    private double PointFraction(Point position)
    {
        bool vertical = _orientation == Orientation.Vertical;
        double fraction = Math.Clamp(
            ((vertical ? position.Y : position.X) - (MaterialSliderMetrics.HandleWidth / 2)) / MathF.Max(_travel, 1),
            0, 1);
        if (vertical)
            return _topToBottom ? fraction : 1 - fraction;
        return IsRightToLeft ? 1 - fraction : fraction;
    }

    private void Move(double fraction)
    {
        _intermediate = _minimum + (Math.Clamp(fraction, 0, 1) * (_maximum - _minimum));
        _set(Snap(_intermediate));
        InvalidateOwnLayout();
        _track.InvalidatePaint();
    }

    private double Snap(double value) => SliderMath.Snap(value, _minimum, _maximum, _steps);

    private static void Place(LayoutChild child, float x, float y, float width, float height)
    {
        child.Measure(Constraints.Tight(new Size(MathF.Max(0, width), MathF.Max(0, height))));
        child.Place(x, y);
    }

    internal static void Validate(double minimum, double maximum, int steps)
    {
        if (!double.IsFinite(minimum) || !double.IsFinite(maximum) || maximum <= minimum)
            throw new ArgumentOutOfRangeException(nameof(maximum));
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
    }
}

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

        double separation = steps == 0 ? 0 : (maximum - minimum) / (steps + 1);
        _startThumb = new MaterialSliderThumb(_metrics)
            .Adjustable(start, v => SetStart(SliderMath.Snap(v, minimum, maximum, steps)), minimum, maximum,
                Math.Max(separation, (maximum - minimum) / 100), Math.Max(separation, (maximum - minimum) / 10))
            .AccessibleName(startName ?? "Start");
        _endThumb = new MaterialSliderThumb(_metrics)
            .Adjustable(end, v => SetEnd(SliderMath.Snap(v, minimum, maximum, steps)), minimum, maximum,
                Math.Max(separation, (maximum - minimum) / 100), Math.Max(separation, (maximum - minimum) / 10))
            .AccessibleName(endName ?? "End");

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

    private double Separation => _steps == 0 ? 0 : (_maximum - _minimum) / (_steps + 1);

    private void SetStart(double value) => _setStart(Math.Clamp(value, _minimum, Math.Max(_minimum, High - Separation)));

    private void SetEnd(double value) => _setEnd(Math.Clamp(value, Math.Min(_maximum, Low + Separation), _maximum));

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
                Place(child, along - (MaterialSliderMetrics.HandleWidth / 2),
                    (own.Height - _metrics.HandleLength) / 2,
                    MaterialSliderMetrics.HandleWidth, _metrics.HandleLength);
            }
            else
            {
                Place(child, 0, 0, own.Width, own.Height);
            }
        }

        return own;
    }

    private void OnDrag(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started)
        {
            float x = e.StartPosition.X;
            float a = (MaterialSliderMetrics.HandleWidth / 2) + ((float)LowFraction * _travel);
            float b = (MaterialSliderMetrics.HandleWidth / 2) + ((float)HighFraction * _travel);
            if (IsRightToLeft)
            {
                a = Bounds.Size.Width - a;
                b = Bounds.Size.Width - b;
            }

            _dragStart = MathF.Abs(x - a) <= MathF.Abs(x - b);
            _dragging = true;
            _dragged = false;
            _pressFraction = PointFraction(x);
            return;
        }

        if (e.Phase == DragPhase.Moved)
        {
            if (!_dragged)
            {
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

    private static void Place(LayoutChild child, float x, float y, float width, float height)
    {
        child.Measure(Constraints.Tight(new Size(MathF.Max(0, width), MathF.Max(0, height))));
        child.Place(x, y);
    }
}

internal static class SliderMath
{
    public static double Snap(double value, double minimum, double maximum, int steps)
    {
        value = Math.Clamp(value, minimum, maximum);
        if (steps <= 0)
            return value;
        double interval = (maximum - minimum) / (steps + 1);
        return Math.Clamp(
            minimum + (Math.Round((value - minimum) / interval, MidpointRounding.AwayFromZero) * interval),
            minimum, maximum);
    }
}

/// <summary>
/// The geometry Compose Material 3 lays a slider out with, in the drawing order of one axis: a discrete value sits on
/// the grid inset by the track's corner size, and the stop marks sit <c>corner</c> inside the ends.
/// </summary>
internal static class MaterialSliderGeometry
{
    /// <summary>The position of a fraction along the axis, between 0 and <paramref name="length"/>.</summary>
    internal static float Along(float fraction, int steps, float length, float corner)
    {
        // Slider.kt: a discrete value between the first and the last step travels the track inside its corners.
        bool inset = steps > 0 && fraction > 0 && fraction < 1;
        return inset ? corner + (fraction * MathF.Max(0, length - (2 * corner))) : fraction * length;
    }

    /// <summary>
    /// The position of a tick along the axis. Compose spreads the ticks over the track inside its corners for every
    /// step, the first and last included, where a handle at the first or last step sits on the track's own end.
    /// </summary>
    internal static float Tick(float fraction, float length, float corner) =>
        corner + (fraction * MathF.Max(0, length - (2 * corner)));

    /// <summary>The radii of a segment: the track corner at an end of the track, the inside corner towards a handle.</summary>
    internal static CornerRadii Radii(bool startIsTrackEnd, bool endIsTrackEnd, float alongLength, float thickness,
        bool vertical, float corner, float insideCorner)
    {
        float limit = MathF.Min(alongLength, thickness) / 2;
        float start = MathF.Min(startIsTrackEnd ? corner : insideCorner, limit);
        float end = MathF.Min(endIsTrackEnd ? corner : insideCorner, limit);
        return vertical ? new CornerRadii(start, start, end, end) : new CornerRadii(start, end, end, start);
    }
}

/// <summary>
/// How a slider draws its inset icon: the glyph's side, the margin from the track's edges and from its own end, and the
/// smallest size worth drawing. A slider without an icon passes <see langword="default"/>, whose zero size draws none.
/// </summary>
internal readonly struct MaterialSliderIconStyle(float size, float edgeMargin, float margin, float minimumSize)
{
    public float Size { get; } = size;
    public float EdgeMargin { get; } = edgeMargin;
    public float Margin { get; } = margin;
    public float MinimumSize { get; } = minimumSize;
}

/// <summary>
/// Paints the track the way Compose Material 3's default track does: the inactive track breaks off 8 dp short of each
/// handle, so the surface shows through the gap, and its ends facing a handle take the 2 dp inside corner. The handles
/// are painted here too, so one picture cannot show a handle and a track taken from different values.
/// </summary>
internal sealed class MaterialSliderTrack : Node, IAnimator
{
    private readonly Func<(double Low, double High)> _fractions;
    private readonly Func<int> _steps;
    private readonly Func<bool> _range;
    private readonly Func<bool> _vertical;
    private readonly Func<bool> _topToBottom;
    private readonly Func<bool> _centered;
    private readonly Func<MaterialSliderMetrics> _metrics;
    private readonly Func<MaterialSliderIconStyle> _iconStyle;
    private readonly Func<VectorPath?> _insetIconForCurrentValue;
    private Track _glideFirst;
    private Track _glideSecond;
    private AnimationClock? _clock;

    public MaterialSliderTrack(Func<(double Low, double High)> fractions, Func<int> steps, Func<bool> range,
        Func<bool> vertical, Func<bool> topToBottom, Func<bool>? centered, Func<MaterialSliderMetrics> metrics,
        Func<MaterialSliderIconStyle> iconStyle, Func<VectorPath?>? insetIcon = null)
    {
        _iconStyle = iconStyle;
        _insetIconForCurrentValue = insetIcon ?? (static () => null);
        _fractions = fractions;
        _steps = steps;
        _range = range;
        _vertical = vertical;
        _topToBottom = topToBottom;
        _centered = centered ?? (static () => false);
        _metrics = metrics;
    }

    /// <summary>Whether the first handle is drawn for its value's end of the range.</summary>
    public bool PaintsFirst { get; set; }

    /// <summary>Whether a second handle is drawn for the other end.</summary>
    public bool PaintsSecond { get; set; }

    /// <summary>Whether the first handle is drawn in its narrow pressed or focused form.</summary>
    public Func<bool> FirstNarrowed { get; set; } = static () => false;

    /// <summary>Whether the second handle is drawn in its narrow pressed or focused form.</summary>
    public Func<bool> SecondNarrowed { get; set; } = static () => false;

    /// <summary>
    /// Moves a handle over to a fraction instead of putting it there: a clicked slider glides, a dragged one follows the
    /// pointer, so the painted handle is the value's own fraction unless a glide is running.
    /// </summary>
    public void Glide(bool first, float from, float to)
    {
        if (first)
            Glide(ref _glideFirst, from, to);
        else
            Glide(ref _glideSecond, from, to);
        InvalidatePaint();
    }

    private void Glide(ref Track glide, float from, float to)
    {
        glide.StartSpring(new Vector4(from, 0, 0, 0), new Vector4(to, 0, 0, 0), MaterialMotion.SpatialDefault);
        if (WindowHost is { } host)
        {
            _clock ??= host.Clock;
            if (!_clock.IsAnimating(this))
                _clock.Add(this);
        }
    }

    /// <summary>A frame of the click glide: the handles are drawn again where the springs put them.</summary>
    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool first = _glideFirst.Advance(now, reduceMotion);
        bool second = _glideSecond.Advance(now, reduceMotion);
        InvalidatePaint();
        if (first || second)
            return true;

        _clock?.Remove(this);
        return false;
    }

    /// <summary>The fraction a handle is painted at: a glide under way, else the value's own.</summary>
    private static float Shown(ref Track glide, float value) => glide.IsActive ? glide.Value.X : value;

    /// <summary>The fraction a handle is painted at now, for a change that has to glide from where it shows.</summary>
    public float Painted(bool first, float fraction) =>
        first ? Shown(ref _glideFirst, fraction) : Shown(ref _glideSecond, fraction);

    /// <summary>Runs when the slider's interaction state changes, for the parts the slider lays out from it.</summary>
    public Action? InteractionChanged { get; set; }

    /// <summary>A handle's press, focus or drag redraws the hands it draws, and tells the slider.</summary>
    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        InvalidatePaint();
        InteractionChanged?.Invoke();
    }

    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) =>
        constraints.Min;

    protected override void PaintContent(PaintContext context)
    {
        MaterialSliderMetrics metrics = _metrics();
        bool vertical = _vertical();
        bool range = _range();
        bool topToBottom = _topToBottom();
        int steps = _steps();
        (double low, double high) = _fractions();

        float ownLength = vertical ? Bounds.Size.Height : Bounds.Size.Width;
        float ownThickness = vertical ? Bounds.Size.Width : Bounds.Size.Height;
        float length = MathF.Max(0, ownLength - MaterialSliderMetrics.HandleWidth);
        float offset = MaterialSliderMetrics.HandleWidth / 2;
        float thickness = metrics.TrackHeight;
        float cross = (ownThickness - thickness) / 2;
        bool mirrored = !vertical && IsRightToLeft;
        float corner = metrics.TrackCorner;
        float gap = (MaterialSliderMetrics.HandleWidth / 2) + MaterialSliderMetrics.ThumbTrackGap;
        var region = new Segment(offset, cross, length, thickness, vertical);

        // A glide animates a fraction, so it is applied before the axis mapping.
        float lowAlong = Position(Shown(ref _glideFirst, (float)low), steps, length, corner, vertical, topToBottom, mirrored);
        float highAlong = range
            ? Position(Shown(ref _glideSecond, (float)high), steps, length, corner, vertical, topToBottom, mirrored)
            : lowAlong;
        float first = MathF.Min(lowAlong, highAlong);
        float second = MathF.Max(lowAlong, highAlong);
        float origin = Position(0, steps, length, corner, vertical, topToBottom, mirrored);
        float far = Position(1, steps, length, corner, vertical, topToBottom, mirrored);

        Color active = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledActive : MaterialSliderTokens.Active);
        Color inactive = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledInactive : MaterialSliderTokens.Inactive);

        // The active part runs from the end the range starts at to the handle, and stops 8 dp short of it.
        float activeStart;
        float activeEnd;
        if (range)
        {
            activeStart = first + gap;
            activeEnd = second - gap;
        }
        else if (_centered())
        {
            float middle = Position(0.5, steps, length, corner, vertical, topToBottom, mirrored);
            activeStart = MathF.Min(middle, first) + (middle <= first ? 0 : gap);
            activeEnd = MathF.Max(middle, first) - (middle <= first ? gap : 0);
        }
        else if (origin <= first)
        {
            activeStart = 0;
            activeEnd = first - gap;
        }
        else
        {
            activeStart = first + gap;
            activeEnd = length;
        }

        PaintSegment(context, activeStart, activeEnd, active, region, metrics);
        if (range)
        {
            PaintSegment(context, 0, first - gap, inactive, region, metrics);
            PaintSegment(context, second + gap, length, inactive, region, metrics);
        }
        else if (_centered())
        {
            PaintSegment(context, 0, activeStart, inactive, region, metrics);
            PaintSegment(context, activeEnd, length, inactive, region, metrics);
        }
        else if (origin <= first)
        {
            PaintSegment(context, first + gap, length, inactive, region, metrics);
        }
        else
        {
            PaintSegment(context, 0, first - gap, inactive, region, metrics);
        }

        // A stop mark belongs to an end of the *value* range, and is drawn only while that end is long enough to hold it:
        // Slider.kt draws each stop indicator inside the branch that paints the inactive segment it marks, so a handle at
        // an end takes the mark away. The two ends are the fractions 0 and 1, which right-to-left layout swaps in the
        // drawing, so both the space in front of an end and the mark's own place are taken from the drawing position of
        // that fraction rather than from the track's left or right side.
        float rangeStart = origin;
        float rangeEnd = far;
        float middleOfTrack = (rangeStart + rangeEnd) / 2;
        float startSpace = MathF.Abs(rangeStart - first) - gap;
        float endSpace = MathF.Abs(rangeEnd - second) - gap;
        if ((range || _centered()) && startSpace > corner)
            PaintDot(context, rangeStart + (MathF.Sign(middleOfTrack - rangeStart) * corner), active, region);
        if (endSpace > corner)
            PaintDot(context, rangeEnd + (MathF.Sign(middleOfTrack - rangeEnd) * corner), active, region);

        // Ticks: the discrete grid inset by the corner, skipping the ends the stops stand at and the gaps beside a handle.
        if (steps > 0)
        {
            Color activeTick = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledInactive : MaterialSliderTokens.Inactive);
            Color inactiveTick = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledActive : MaterialSliderTokens.Active);
            for (int i = 0; i <= steps + 1; i++)
            {
                if (i == steps + 1 || (range && i == 0))
                    continue;
                float tick = TickPosition(i / (double)(steps + 1), length, corner, vertical, topToBottom, mirrored);
                if (MathF.Abs(tick - first) <= gap || (range && MathF.Abs(tick - second) <= gap))
                    continue;
                bool selected = activeEnd - activeStart > 0.01f && tick > activeStart - 0.01f && tick < activeEnd + 0.01f;
                PaintDot(context, tick, selected ? activeTick : inactiveTick, region);
            }
        }

        Color handle = context.Theme.Get(context.IsDisabled ? MaterialSliderTokens.DisabledHandle : MaterialSliderTokens.Active);
        // Each handle follows its own value, whichever side of the track right-to-left layout puts it on; a glide under
        // way moves the handle over to the value a click asked for.
        if (PaintsFirst)
            PaintHandle(context, lowAlong, FirstNarrowed(), handle, region, metrics);
        if (PaintsSecond)
            PaintHandle(context, highAlong, SecondNarrowed(), handle, region, metrics);

        // An inset icon sits inside the track at the end the value grows from, with a margin from the track's own end
        // and edges: a volume glyph at a slider's low end, as the official sliders page shows it. It reports the value's
        // stage (the caller picks the glyph), keeps its place, and takes the role of whatever it lies on: OnPrimary over
        // the active track or a handle that has arrived, OnSecondaryContainer on the inactive track.
        MaterialSliderIconStyle style = _iconStyle();
        if (_insetIconForCurrentValue() is { } inset && !range && !_centered() && style.Size > 0)
        {
            // The caller's margin is the distance from the track's own end; the glyph keeps a smaller margin from the
            // track's edges so that a large end margin moves the icon without shrinking it.
            float size = MathF.Min(style.Size, thickness - (2 * style.EdgeMargin));
            if (size >= style.MinimumSize)
            {
                float margin = style.Margin;
                float direction = origin <= 0.01f ? 1 : -1;
                float startEdge = origin + (direction * margin);
                float left = MathF.Min(startEdge, startEdge + (direction * size));
                float across = cross + ((thickness - size) / 2);
                float middle = left + (size / 2);
                // Whatever direction layout draws it in, the icon lies under the fill when its middle is inside the active
                // segment's own span, which is already in drawing order.
                bool underFill = middle >= activeStart - 0.01f && middle <= activeEnd + 0.01f;
                // A handle standing on the icon counts as well, so the glyph never sits unreadable under one.
                float reach = (size / 2) + (MaterialSliderMetrics.HandleWidth / 2);
                bool underHandle = MathF.Abs(lowAlong - middle) <= reach || MathF.Abs(highAlong - middle) <= reach;
                // Ours: the reference has no inset icon, so its disabled ink follows the package's disabled content — the
                // on-surface role at the 38 percent the disabled track and handle use, not the 12 percent of a track.
                ColorToken ink = context.IsDisabled
                    ? MaterialSliderTokens.DisabledActive
                    : underFill || underHandle ? MaterialColors.OnPrimary : MaterialColors.OnSecondaryContainer;
                context.FillPath(inset, vertical ? new Point(across, left) : new Point(left, across),
                    size / style.Size, context.Theme.Get(ink));
            }
        }
    }

    /// <summary>Where a tick sits along the axis in drawing order, mirrored for right-to-left layout.</summary>
    private static float TickPosition(double fraction, float length, float corner, bool vertical, bool topToBottom,
        bool mirrored)
    {
        float along = MaterialSliderGeometry.Tick((float)Math.Clamp(fraction, 0, 1), length, corner);
        if (vertical && !topToBottom)
            along = length - along;
        return mirrored ? length - along : along;
    }

    /// <summary>Where a fraction sits along the axis in drawing order, mirrored for right-to-left layout.</summary>
    private static float Position(double fraction, int steps, float length, float corner, bool vertical,
        bool topToBottom, bool mirrored)
    {
        float along = MaterialSliderGeometry.Along((float)Math.Clamp(fraction, 0, 1), steps, length, corner);
        if (vertical && !topToBottom)
            along = length - along;
        return mirrored ? length - along : along;
    }

    /// <summary>Where the track lies inside the slider node: its start, its thickness axis and its length.</summary>
    private readonly struct Segment(float offset, float cross, float length, float thickness, bool vertical)
    {
        public float Offset { get; } = offset;
        public float Cross { get; } = cross;
        public float Length { get; } = length;
        public float Thickness { get; } = thickness;
        public bool Vertical { get; } = vertical;
    }

    private static void PaintSegment(PaintContext context, float start, float end, Color color, in Segment region,
        MaterialSliderMetrics metrics)
    {
        if (end - start <= 0.01f)
            return;
        Rect rect = region.Vertical
            ? new Rect(region.Cross, region.Offset + start, region.Thickness, end - start)
            : new Rect(region.Offset + start, region.Cross, end - start, region.Thickness);
        context.FillQuad(rect, color, default, default, MaterialSliderGeometry.Radii(
            start <= 0.01f, end >= region.Length - 0.01f, rect.Width, rect.Height, region.Vertical,
            metrics.TrackCorner, MaterialSliderMetrics.InsideCorner));
    }

    private static void PaintHandle(PaintContext context, float along, bool narrowed, Color color, in Segment region,
        MaterialSliderMetrics metrics)
    {
        // Compose's default handle swaps its width with no animation: SliderDefaults.Thumb sizes a spacer to half the
        // width while an interaction is on, so the pill is drawn at whichever width the state asks for now.
        float thickness = narrowed ? MaterialSliderMetrics.FocusHandleWidth : MaterialSliderMetrics.HandleWidth;
        float length = metrics.HandleLength;
        Rect rect = region.Vertical
            ? new Rect(region.Cross + ((region.Thickness - length) / 2), region.Offset + along - (thickness / 2),
                length, thickness)
            : new Rect(region.Offset + along - (thickness / 2), region.Cross + ((region.Thickness - length) / 2),
                thickness, length);
        context.FillQuad(rect, color, default, default, new CornerRadii(thickness / 2));
    }

    private static void PaintDot(PaintContext context, float along, Color color, in Segment region)
    {
        const float Size = MaterialSliderMetrics.StopSize;
        Rect rect = region.Vertical
            ? new Rect(region.Cross + ((region.Thickness - Size) / 2), region.Offset + along - (Size / 2), Size, Size)
            : new Rect(region.Offset + along - (Size / 2), region.Cross + ((region.Thickness - Size) / 2), Size, Size);
        context.FillQuad(rect, color, default, default, new CornerRadii(Size / 2));
    }
}

/// <summary>
/// The handle's hit area, focus ring and semantics. The pill itself is painted by the track node, with the segments
/// that break off around it, so a frame cannot show a handle and a track taken from different values.
/// </summary>
internal sealed class MaterialSliderThumb(MaterialSliderMetrics metrics) : Node
{
    /// <summary>The geometry this handle belongs to.</summary>
    public MaterialSliderMetrics Metrics { get; } = metrics;

    /// <summary>Whether the handle runs down the slider rather than across it.</summary>
    public bool IsVertical { get; init; }

    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) =>
        constraints.Constrain(IsVertical
            ? new Size(Metrics.HandleLength, MaterialSliderMetrics.HandleWidth)
            : new Size(MaterialSliderMetrics.HandleWidth, Metrics.HandleLength));
}
