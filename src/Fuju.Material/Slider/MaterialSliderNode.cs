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
    private PopupNode? _valueLabel;
    private readonly Signal<bool> _valueLabelShown = new(false);
    private Func<string>? _valueFormat;

    private float _travel;
    private float _dragOrigin;
    private double _pressFraction;
    private bool _dragged;
    private double _intermediate = double.NaN;
    private bool _held;
    // The key whose press last moved the slider; its release ends the change.
    private NamedKey? _adjustingKey;
    private Action? _finished;
    private Action<DragEventArgs>? _dragHandler;
    private readonly RangeBehaviour _range;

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
        _range = (RangeBehaviour)SemanticBehaviour!;
        SemanticBehaviour = new MaterialSliderSemantics(value, () => minimum, () => maximum, setValue, Finish,
            minimum, maximum, steps, orientation);
        this.OnControlKeyDown(OnKey, first: true);
        this.OnKeyUp(OnKeyUp);
        if (name is not null)
            this.AccessibleName(name);

        // Source: Slider.kt, SliderImpl, isInsetFocusRing: read once, as the ripples read the theme configuration.
        bool insetRing = MaterialRipple.DefaultFocusIndicator == MaterialFocusIndicator.InsetRing;
        _thumb = new MaterialSliderThumb(_metrics);
        _thumb.Style(MaterialSliderStyles.Thumb);
        _track = new MaterialSliderTrack(Changed, () => _steps, () => false,
            () => _orientation == Orientation.Vertical, () => _topToBottom, () => _centered, () => _metrics,
            () => new MaterialSliderIconStyle(IconSize, IconEdgeMargin, _insetIconMargin, IconMinimumSize),
            () => _insetIcon?.Invoke(CurrentValue))
        {
            PaintsFirst = true,
            FirstNarrowed = () => _held || MaterialSlider.IsNarrowed(this, _thumb, dragging: true, sliderHoldsFocus: true),
            FirstRinged = () => insetRing && IsFocusVisible,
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
        // Source: Slider.kt, SliderImpl gives draggable the track's orientation so a swipe
        // across it can pan the page. Fuju reports the first touch displacement in Started.
        this.Style(MaterialSliderStyles.Root).Cursor(CursorShape.PointingHand).Draggable(FollowDrag, axis: orientation);
        Binding<double>.Start(this, value, static (node, _) => ((MaterialSliderNode)node).Changed());
    }

    /// <summary>The value's range and keyboard steps, as core's <c>.Adjustable</c> describes them.</summary>
    /// <remarks>Assistive technology adjusts the slider through its own ticks, counted from the minimum.</remarks>
    public RangeBehaviour Range => _range;

    /// <summary>
    /// Runs when a change of value ends: a drag or a tap is released, a key that moved the slider comes up, or assistive
    /// technology sets or steps the value. Each value along the way still goes to the setter, or each step to the
    /// <c>.OnStep(...)</c> handler that takes it.
    /// </summary>
    /// <param name="onValueChangeFinished">The callback, or <see langword="null"/> for none.</param>
    // Source: Slider.kt, onValueChangeFinished: called by onDragStopped, the tap's onTap, slideOnKeyEvents on the key's
    // KeyUp and sliderSemantics' setProgress.
    public MaterialSliderNode OnValueChangeFinished(Action? onValueChangeFinished)
    {
        _finished = onValueChangeFinished;
        return this;
    }

    private void Finish() => _finished?.Invoke();

    /// <summary>
    /// Calls a handler through each drag of the value by the pointer, a tap on the track included, so that an application
    /// can take the values of one drag as one change (one step to undo, one edit). The values themselves go to the setter:
    /// <see cref="DragPhase.Started"/> comes before the first of them, and every other phase after the value it set. Each
    /// drag that started ends once, with <see cref="DragPhase.Ended"/> or <see cref="DragPhase.Cancelled"/>, after
    /// <see cref="OnValueChangeFinished"/>.
    /// </summary>
    /// <remarks>
    /// A press that changes nothing starts and ends a drag too, with no value between; a finger that scrolls the page
    /// around the slider starts none. A cancelled drag keeps the last value it set. The keys and assistive technology drag
    /// nothing. <c>.Draggable(...)</c> would replace the slider's own drag. Several handlers run in the order they were
    /// added.
    /// </remarks>
    /// <param name="handler">Receives every step of the drag; the argument is reused between calls.</param>
    // Ours: Fuju's own slider reports its drags this way, so an application can change its design and keep its handler.
    public MaterialSliderNode OnDrag(Action<DragEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _dragHandler += handler;
        return this;
    }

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
    /// Shows the value in a label beside the handle while the slider is pressed, dragged or focused: a popup above the
    /// handle (before it, for a vertical slider's, when there is no room above), which takes no room in the layout and
    /// no input, as the reference's <c>Label</c> does. The label is one line in the inverse surface role.
    /// </summary>
    /// <param name="format">Reads the text of the label; <see langword="null"/> removes the label.</param>
    public MaterialSliderNode ValueLabel(Func<string>? format)
    {
        _valueFormat = format;
        if (format is not null && _valueLabel is null)
        {
            // Source: Label.kt, Label, which the reference's slider samples wrap the thumb in: MaterialLabel places it.
            _valueLabel = MaterialLabel.Attach(this, _thumb, () => _valueLabelShown.Value && _valueFormat is not null, () =>
            {
                TextNode label = UI.Text(() => _valueFormat?.Invoke() ?? "");
                label.Wrapping = TextWrapping.NoWrap;
                // Source: Tooltip.kt, PlainTooltip, sizeIn(minWidth = TooltipMinWidth, minHeight = TooltipMinHeight).
                label.Style(MaterialSliderStyles.ValueLabel).MaxLines(1).MinWidth(40).MinHeight(24);
                label.AccessibilityHidden(); // The handle already reports its value.
                return label;
            });
        }

        RefreshValueLabel();
        return this;
    }

    /// <summary>Opens or closes the value label as the interaction changes.</summary>
    private void RefreshValueLabel() => _valueLabelShown.Value = ShowsValueLabel;

    /// <summary>
    /// Whether the value label is on show: the slider is pressed or dragged, as Label.kt's HandleInteractions shows it,
    /// or holds a key or the keyboard focus.
    /// </summary>
    // Ours: Label.kt shows the label for a press, a drag and a hover of the handle. The keyboard reaches the slider, and
    // a keyboard user must see the value a pointer user sees, so the focus shows it too; a hover alone does not, since
    // the label would cover what is above every slider the pointer crosses.
    private bool ShowsValueLabel =>
        _valueFormat is not null && IsEffectivelyEnabled &&
        (_held || IsFocusVisible || GetInteraction() is { IsPressed: true } or { IsKeyPressed: true });

    private void OnKey(KeyEventArgs e)
    {
        if (e.Handled || e.Target != this)
            return;
        bool vertical = _orientation == Orientation.Vertical;
        // Source: Slider.kt, SliderImpl, reverseDirection.
        bool reverse = vertical ? !_topToBottom : IsRightToLeft;
        double? step = SliderMath.KeyStep(e, _minimum, _maximum, _steps, vertical, reverse, IsRightToLeft);
        // Ours: a handler (.OnStep) takes a step as Fuju's own controls hand it over, before the value is read, limited
        // and snapped.
        if (step is not { } amount || !InvokeStep(amount))
        {
            double value = Math.Clamp(Reactive.Untracked(_value), _minimum, _maximum);
            if (SliderMath.KeyTarget(e, step, value, _minimum, _maximum) is not { } target)
                return;
            _set(Snap(target));
        }

        _adjustingKey = e.Key.Named;
        e.Handled = true;
    }

    // Source: Slider.kt, slideOnKeyEvents: KeyUp of a key the slider takes calls onValueChangeFinished, once however
    // often the key repeated.
    private void OnKeyUp(KeyEventArgs e)
    {
        if (_adjustingKey != e.Key.Named)
            return;
        _adjustingKey = null;
        Finish();
    }

    private double CurrentValue => Math.Clamp(
        double.IsNaN(_intermediate) ? Reactive.Untracked(_value) : _intermediate, _minimum, _maximum);

    private double CurrentFraction => (_maximum > _minimum) ? (CurrentValue - _minimum) / (_maximum - _minimum) : 0;

    /// <summary>Lays the handle out again and repaints the track when the value changed.</summary>
    private void Changed()
    {
        if (!IsMounted)
            return;

        InvalidateOwnLayout();
        _track.InvalidatePaint();
    }

    private float Along(double fraction) =>
        MaterialSliderGeometry.Along((float)fraction, _steps, _travel, _metrics.TrackCorner);

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        bool vertical = _orientation == Orientation.Vertical;
        float extent = vertical
            ? (constraints.HasBoundedHeight ? constraints.MaxHeight : MaterialSliderMetrics.DefaultLength)
            : (constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSliderMetrics.DefaultLength);

        Size own = constraints.Constrain(vertical
            ? new Size(MathF.Max(_metrics.HandleLength, MaterialSliderMetrics.MinimumTarget), extent)
            : new Size(extent, _metrics.TargetHeight));
        float span = vertical ? own.Height : own.Width;
        float travel = MathF.Max(0, span - MaterialSliderMetrics.HandleWidth);

        bool resized = travel != _travel;
        _travel = travel;
        float target = Along(CurrentFraction);
        if (resized)
            _track.SnapTo(target, target);
        else if (_dragged)
            _track.Follow(target, target);
        else
            _track.GlideTo(target, target);
        float position = _track.Positions(_travel).Start;
        float along = (MaterialSliderMetrics.HandleWidth / 2) + (vertical && !_topToBottom ? _travel - position : position);
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, _thumb))
            {
                float width = vertical ? _metrics.HandleLength : MaterialSliderMetrics.HandleWidth;
                float height = vertical ? MaterialSliderMetrics.HandleWidth : _metrics.HandleLength;
                MaterialSliderGeometry.Place(child,
                    vertical ? (own.Width - width) / 2 : along - (width / 2),
                    vertical ? along - (height / 2) : (own.Height - height) / 2,
                    width, height);
            }
            else if (ReferenceEquals(child.Node, _track))
            {
                MaterialSliderGeometry.Place(child, 0, 0, own.Width, own.Height);
            }
        }

        return own;
    }

    /// <summary>Moves the value with the pointer and reports the drag around it.</summary>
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
            _pressFraction = PointFraction(e.StartPosition);
            _dragged = false;
            SetHeld(true);
        }

        if (e.Phase is DragPhase.Started or DragPhase.Moved)
        {
            float delta = IsVertical ? e.Total.Y * (_topToBottom ? 1 : -1) : IsRightToLeft ? -e.Total.X : e.Total.X;
            if (!_dragged)
            {
                // Source: Draggable.kt, sendDragEvent. A slider starts at the press and gets only motion past the slop.
                if (!MaterialPointerSlop.Passed(delta, e.PointerType, out _dragOrigin))
                    return;
                _dragged = true;
                float press = Along(_pressFraction);
                _track.Grab(press, press);
            }

            SetFraction(_pressFraction + ((delta - _dragOrigin) / MathF.Max(_travel, 1)));
            return;
        }

        // Source: Slider.kt, sliderTapModifier invokes onTap only on a successful release. onDragStopped and onTap
        // both end the change.
        bool tap = !_dragged && MaterialSlider.IsTapRelease(e);
        if (tap)
            SetFraction(_pressFraction);

        _intermediate = double.NaN;
        if (_dragged || tap)
            Finish();
        _dragged = false;
        SetHeld(false);
        InvalidateOwnLayout();
    }

    /// <summary>Notes that the pointer holds the slider, from its press until its release wherever it has moved to.</summary>
    // Source: Slider.kt, SliderImpl and Label.kt, HandleInteractions: a DragInteraction lasts until the drag stops, so
    // the handle stays narrow and the label stays up while the pointer is outside the slider. Fuju's pressed state ends
    // when the pointer leaves the node, so the drag's own phases say it here.
    private void SetHeld(bool held)
    {
        if (_held == held)
            return;
        _held = held;
        RefreshValueLabel();
        _track.InvalidatePaint();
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

    private void SetFraction(double fraction)
    {
        // Source: Slider.kt, SliderState.dispatchRawDeltaInternal snaps first and reports only
        // a change of value, even if several positions inside one tick were visited.
        double target = Snap(_minimum + (Math.Clamp(fraction, 0, 1) * (_maximum - _minimum)));
        if (_dragged)
            _intermediate = target;
        if (target != Reactive.Untracked(_value))
            _set(target);
        if (_dragged)
        {
            float along = Along(CurrentFraction);
            _track.Follow(along, along);
        }

        Changed();
    }

    private double Snap(double value) => SliderMath.Snap(value, _minimum, _maximum, _steps);

    internal static void Validate(double minimum, double maximum, int steps)
    {
        if (!double.IsFinite(minimum) || !double.IsFinite(maximum) || maximum <= minimum)
            throw new ArgumentOutOfRangeException(nameof(maximum));
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
    }
}
