using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// A vertical drag handle, from DragHandle.kt's <c>VerticalDragHandle</c>: a capsule a user drags sideways to resize or
/// move what it belongs to, such as the boundary between two panes.
/// </summary>
/// <remarks>
/// <para>
/// The handle is 4 by 48 at rest and 12 by 52 while it is pressed or dragged, in the outline role at rest and the
/// on-surface role then, and it changes at once: the reference animates none of it. It is centred in a box of at
/// least 48 by 48, the reference's minimum interactive size, and a press anywhere in that box presses it.
/// </para>
/// <para>
/// The handle reports the drag to the caller and does nothing with it itself. It has no role, no name and no keys, as
/// the reference's has none: a caller that resizes a pane with it gives the node the semantics and the keys of what it
/// resizes.
/// </para>
/// </remarks>
public sealed class MaterialVerticalDragHandleNode : Layout
{
    // Source: InteractiveComponentSize.kt, minimumInteractiveComponentSize: 48.dp each way.
    private const float MinimumInteractiveSize = 48;

    // Ours: a press that moves less than this is not a drag. The reference's draggable takes its touch slop from the
    // platform's view configuration; this is the distance the package's sheets use.
    private const float Slop = 4;

    private readonly MaterialDragHandleSizes _sizes;
    private readonly MaterialDragHandleColors _colors;
    private readonly MaterialDragHandleShapes _shapes;
    private readonly Func<bool>? _isDragged;
    private readonly Action<DragEventArgs>? _onDrag;
    private readonly MaterialRipple _ripple;
    private readonly Bar _bar;
    private readonly Node _surface;
    private bool _pressed;
    private bool _dragging;
    private bool _externallyDragged;

    internal MaterialVerticalDragHandleNode(Action<DragEventArgs>? onDrag, Func<bool>? isDragged,
        MaterialDragHandleSizes sizes, MaterialDragHandleColors colors, MaterialDragHandleShapes shapes)
    {
        Validate(sizes.Size, nameof(sizes));
        Validate(sizes.PressedSize, nameof(sizes));
        Validate(sizes.DraggedSize, nameof(sizes));
        _sizes = sizes;
        _colors = colors;
        _shapes = shapes;
        _isDragged = isDragged;
        _onDrag = onDrag;
        _bar = new Bar(this);
        // Source: DragHandle.kt, VerticalDragHandle: indication(interactionSource, ripple()) inside the layer clipped to
        // the handle's shape, so the indication is the handle's size and shape and is drawn in LocalContentColor.
        _ripple = new MaterialRipple(MaterialColors.OnSurface)
        {
            Shape = () => new CornerRadii(_bar.Corner),
            ContentColorSource = static () => default,
            KeyboardRipple = false,
        };
        _surface = _ripple.Wrap(_bar, this);
        AddChild(_surface);
        AddInteractionFollower(new PressObserver(this));
        this.OnPointerPressed(e => _pressOrigin = e.Position);
        // Source: DragHandle.kt, VerticalDragHandle: isDragged is collected from the interaction source the caller's
        // draggable reports to. Here the handle reports the drag itself.
        // Source: DragHandle.kt, VerticalDragHandle signals horizontal motion. The pane owns the drag.
        // Ours: take that axis only when a handler was supplied. A passive handle leaves the
        // gesture to its parent, and a vertical touch or pen stroke can always scroll the page.
        if (onDrag is not null)
            this.Draggable(OnDrag, threshold: Slop, axis: Orientation.Horizontal);
        if (isDragged is not null)
            Binding<bool>.Start(this, isDragged, static (node, value) => ((MaterialVerticalDragHandleNode)node).SetExternallyDragged(value));
        this.TestId("material-vertical-drag-handle");
    }

    private Point _pressOrigin;

    /// <summary>Whether the handle is pressed.</summary>
    public bool IsHandlePressed => _pressed;

    /// <summary>Whether the handle is dragged: by its own drag, or because the caller says so.</summary>
    public bool IsHandleDragged => _dragging || _externallyDragged;

    /// <summary>The size the handle is drawn at now.</summary>
    // Source: DragHandle.kt, VerticalDragHandle: `when { isDragged -> draggedSize; isPressed -> pressedSize; else -> size }`,
    // and the same order for the shape and the colour.
    public Size HandleSize => IsHandleDragged ? _sizes.DraggedSize : _pressed ? _sizes.PressedSize : _sizes.Size;

    /// <summary>The colour role the handle is drawn in now.</summary>
    public ColorToken HandleColor => IsHandleDragged ? _colors.DraggedColor : _pressed ? _colors.PressedColor : _colors.Color;

    /// <summary>The corner radius token the handle is drawn with now.</summary>
    public MetricToken HandleShape => IsHandleDragged ? _shapes.DraggedShape : _pressed ? _shapes.PressedShape : _shapes.Shape;

    private static void Validate(Size size, string name)
    {
        if (!(size.Width >= 0) || !(size.Height >= 0) || !float.IsFinite(size.Width) || !float.IsFinite(size.Height))
            throw new ArgumentOutOfRangeException(name, size, "A drag handle's size must be finite and not negative.");
    }

    private void SetExternallyDragged(bool value)
    {
        if (_externallyDragged == value)
            return;
        _externallyDragged = value;
        LookChanged();
    }

    private void OnPressChanged()
    {
        // Source: DragHandle.kt, pressable: pressed from the first down until the up or the cancellation.
        bool pressed = IsEffectivelyEnabled && GetInteraction().IsPressed;
        if (pressed == _pressed)
            return;
        _pressed = pressed;
        if (pressed)
        {
            Rect surface = _surface.Bounds;
            _ripple.Press(new Point(_pressOrigin.X - surface.X, _pressOrigin.Y - surface.Y));
        }
        else
        {
            _ripple.Release();
        }

        LookChanged();
    }

    private void OnDrag(DragEventArgs e)
    {
        bool dragging = e.Phase is DragPhase.Started or DragPhase.Moved;
        if (dragging != _dragging)
        {
            _dragging = dragging;
            LookChanged();
        }

        _onDrag?.Invoke(e);
    }

    private void LookChanged()
    {
        InvalidateLayout();
        _bar.InvalidatePaint();
        _ripple.InvalidateOverlays();
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: DragHandle.kt, VerticalDragHandle: the handle is measured with Constraints.fixed(its size) whatever it
        // is offered, inside minimumInteractiveComponentSize, which is at least 48 each way and centres it. The one
        // child is measured once.
        Size handle = HandleSize;
        children[0].Measure(new Constraints(handle.Width, handle.Width, handle.Height, handle.Height));
        Size size = constraints.Constrain(new Size(
            MathF.Max(MinimumInteractiveSize, handle.Width), MathF.Max(MinimumInteractiveSize, handle.Height)));
        children[0].Place((size.Width - handle.Width) / 2, (size.Height - handle.Height) / 2);
        return size;
    }

    private sealed class PressObserver(MaterialVerticalDragHandleNode owner) : Node
    {
        protected override void OnStateSourceChanged() => owner.OnPressChanged();
    }

    /// <summary>The handle itself: a rounded rectangle in the state's colour, as large as it is measured.</summary>
    private sealed class Bar(MaterialVerticalDragHandleNode owner) : Node
    {
        internal float Corner { get; private set; }

        protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) =>
            constraints.Constrain(owner.HandleSize);

        protected override void PaintContent(PaintContext context)
        {
            Size size = Bounds.Size;
            // Source: DragHandle.kt, VerticalDragHandle: graphicsLayer { shape = ...; clip = true } around drawRect. A
            // corner token larger than half the shorter side is that half, as a CornerSize is.
            Corner = MathF.Min(context.Theme.Get(owner.HandleShape), MathF.Min(size.Width, size.Height) / 2);
            context.FillQuad(new Rect(0, 0, size.Width, size.Height), context.Theme.Get(owner.HandleColor), default, default,
                new CornerRadii(Corner));
        }
    }
}
