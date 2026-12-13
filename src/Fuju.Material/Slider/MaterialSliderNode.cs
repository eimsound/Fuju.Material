using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;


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

        // Source: Slider.kt, slideOnKeyEvents. Core's Adjustable gives the slider its focus and its range semantics; its
        // own keys step on a grid counted from zero and take no Page Up or Page Down, so the slider's handler runs first.
        this.Adjustable(value, v => setValue(Snap(v)), minimum, maximum, SliderMath.KeyDelta(minimum, maximum, steps),
            SliderMath.KeyPage(steps) * SliderMath.KeyDelta(minimum, maximum, steps), orientation,
            reversed: vertical && topToBottom);
        this.OnControlKeyDown(OnKey, first: true);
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
            FirstNarrowed = () => MaterialSlider.IsNarrowed(this, _thumb, dragging: true, sliderHoldsFocus: true),
        };

        this.AddInteractionFollower(_track);
        _thumb.AddInteractionFollower(_track);
        // The value label follows press, held keys, focus and the handle's own focus; the follower covers the pointer and
        // key states, and focus has its own callback because leaving focus is not an interaction-state change.
        _track.InteractionChanged = RefreshValueLabel;
        this.OnFocusChanged(_ =>
        {
            RefreshValueLabel();
            _track.InvalidatePaint(); // The handle narrows while the slider has the keyboard focus.
        });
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

    private void OnKey(KeyEventArgs e)
    {
        if (e.Handled || e.Target != this)
            return;
        bool vertical = _orientation == Orientation.Vertical;
        // Source: Slider.kt, SliderImpl, reverseDirection.
        bool reverse = vertical ? !_topToBottom : IsRightToLeft;
        double value = Math.Clamp(Reactive.Untracked(_value), _minimum, _maximum);
        if (SliderMath.KeyTarget(e, value, _minimum, _maximum, _steps, vertical, reverse, IsRightToLeft, _minimum,
                _maximum) is not { } target)
            return;
        _set(Snap(target));
        e.Handled = true;
    }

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
                // Measured above, at the size it is placed at.
                child.Place(Math.Clamp(centred, 0, MathF.Max(0, own.Width - labelSize.Width)), 0);
                continue;
            }

            if (ReferenceEquals(child.Node, _thumb))
            {
                float width = vertical ? _metrics.HandleLength : MaterialSliderMetrics.HandleWidth;
                float height = vertical ? MaterialSliderMetrics.HandleWidth : _metrics.HandleLength;
                float cross = labelRow + (((own.Height - labelRow) - height) / 2);
                MaterialSliderGeometry.Place(child,
                    vertical ? (own.Width - width) / 2 : along - (width / 2),
                    vertical ? labelRow + along - (height / 2) : cross,
                    width, height);
                continue;
            }

            // The track occupies what the label's row leaves.
            MaterialSliderGeometry.Place(child, 0, labelRow, own.Width, own.Height - labelRow);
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
        // Source: Slider.kt, SliderState.dispatchRawDeltaInternal: every drag delta goes through calculateSnappedValue, so
        // a discrete slider's handle steps from stop to stop under the pointer.
        _intermediate = Snap(_minimum + (Math.Clamp(fraction, 0, 1) * (_maximum - _minimum)));
        _set(_intermediate);
        InvalidateOwnLayout();
        _track.InvalidatePaint();
    }

    private double Snap(double value) => SliderMath.Snap(value, _minimum, _maximum, _steps);

    internal static void Validate(double minimum, double maximum, int steps)
    {
        if (!double.IsFinite(minimum) || !double.IsFinite(maximum) || maximum <= minimum)
            throw new ArgumentOutOfRangeException(nameof(maximum));
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
    }
}
