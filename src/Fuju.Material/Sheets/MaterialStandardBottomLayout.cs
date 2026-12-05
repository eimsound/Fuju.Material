using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class MaterialStandardBottomPanel : Layout
{
    private const int HandleIndex = 0, BodyIndex = 1;
    private readonly MaterialBottomSheetState _state;
    private readonly PathBuilder _path = new();
    private MaterialPolygon? _shape;

    public MaterialStandardBottomPanel(Node body, Node handle, MaterialBottomSheetState state)
    {
        _state = state;
        AddChild(handle);
        AddChild(body);
        handle.OnControlKeyDown(OnHandleKey, first: true);
        handle.TestId("material-bottom-sheet-handle");
    }

    /// <summary>Draws the panel as a polygon from the shape family instead of rounding its top pair.</summary>
    /// <remarks>
    /// Ours: the reference shapes a sheet with corners, so a polygon sheet has no counterpart there. The panel still clips to
    /// its box, which holds the shape whole; clipping content to the outline waits on eimsound/Fuju#2.
    /// </remarks>
    internal MaterialPolygon? Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            InvalidatePaint();
        }
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        Size size = Bounds.Size;
        if (_shape is not { } shape || !(size.Width > 0) || !(size.Height > 0))
            return;
        _path.Clear();
        shape.AddTo(_path, new Rect(0, 0, size.Width, size.Height));
        context.FillPath(_path, default, 1, context.Theme.Get(MaterialColors.SurfaceContainerLow));
    }

    /// <summary>
    /// The keyboard's half of the handle's gesture, which is ours rather than the reference's — Compose draws the
    /// handle as a decoration: the arrow in the sheet's direction expands it and the opposite one collapses it, while
    /// Enter and Space switch stops.
    /// </summary>
    private void OnHandleKey(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down)
            return;

        switch (e.Key.Named)
        {
            case NamedKey.ArrowUp:
                _state.SetExpanded(true);
                break;
            case NamedKey.ArrowDown:
                _state.SetExpanded(false);
                break;
            case NamedKey.Enter:
                _state.Toggle();
                break;
            default:
                if (e.Key != Key.Space)
                    return;
                _state.Toggle();
                break;
        }

        e.Handled = true;
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // The panel is content-sized when nothing bounds its height — a gallery column does not — and takes what it is
        // given when something does, up to its own maximum. Reading MaxHeight without that check made the panel
        // infinite in an unbounded column and pushed it out of the window.
        Size body = children[BodyIndex].Measure(constraints);
        float rowHeight = Math.Min(MaterialSheetLayoutMetrics.HandleSize, constraints.HasBoundedHeight ? constraints.MaxHeight : MaterialSheetLayoutMetrics.HandleSize);
        float naturalHeight = Math.Min(MaterialSheetLayoutMetrics.MaximumHeight, rowHeight + body.Height);
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : body.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, naturalHeight) : naturalHeight;
        Size size = constraints.Constrain(new Size(width, height));
        // The handle is a centred square target, and the strip beside it belongs to the sheet: a caller that wants a
        // close action puts one in the content, where the reference leaves it too.
        rowHeight = Math.Min(MaterialSheetLayoutMetrics.HandleSize, height);
        children[HandleIndex].Measure(Constraints.Tight(new Size(Math.Min(MaterialSheetLayoutMetrics.HandleSize, width), rowHeight)));
        children[HandleIndex].Place((width - children[HandleIndex].Size.Width) / 2, 0);
        float bodyHeight = Math.Max(0, height - rowHeight);
        children[BodyIndex].Measure(new Constraints(width, width, 0, bodyHeight));
        children[BodyIndex].Place(0, rowHeight);
        return size;
    }
}

/// <summary>Reserves vertical room for a standard bottom sheet while keeping the primary content usable.</summary>
internal sealed class MaterialStandardBottomLayout : Layout
{
    /// <summary>The shortest the expanded stop gets, so a short region still leaves the handle somewhere to go.</summary>
    private const float MinimumExpanded = 144;

    private readonly float _maxWidth;
    private readonly MaterialBottomSheetState _state;
    private readonly MaterialSheetMetrics _metrics;
    private float _heightProgress;
    private Animated<float>? _height;
    private Effect? _heightEffect;
    private float _hiddenProgress;
    private Animated<float>? _hidden;
    private Effect? _hiddenEffect;
    private bool _dragging;
    private float _peek;
    private float _expanded;

    /// <summary>How tall the sheet is between its two stops, which is what a drag's travel is a share of.</summary>
    private float Range => MathF.Max(1, _expanded - _peek);

    public MaterialStandardBottomLayout(Node content, Node panel, float maxWidth, MaterialBottomSheetState state, Node handle, MaterialSheetMetrics metrics)
    {
        _maxWidth = maxWidth;
        _state = state;
        _metrics = metrics;
        AddChild(content);
        AddChild(panel);
        AttachHandleDrag(handle);
    }

    /// <summary>
    /// Dragging the handle resizes the sheet as the pointer moves and leaves it at the height it was released at, so a
    /// sheet can rest part way open; a press that stays on the handle switches between the two stops instead.
    /// </summary>
    private void AttachHandleDrag(Node handle)
    {
        var drag = new SheetDrag();
        handle.Draggable(e =>
        {
            switch (e.Phase)
            {
                case DragPhase.Started:
                    drag.Start(_state.Fraction, e.WindowPosition.Y);
                    _dragging = true;
                    break;
                case DragPhase.Moved:
                    drag.Move(e.WindowPosition.Y);
                    // The sheet is as tall as its stops allow, so a fraction of the way between them is the height the
                    // drag asks for: pulling the handle up grows the sheet as the pointer moves.
                    _state.SetFraction(drag.StartFraction - (drag.Travel / Range));
                    break;
                case DragPhase.Ended:
                    _dragging = false;
                    // Ours, against the reference: Compose settles a released drag on its nearest anchor; here the sheet
                    // keeps the height it was dragged to, so a sheet can be left part way open. A press that never moved
                    // is still a tap that switches stops.
                    if (!drag.Moved)
                        _state.Toggle();
                    break;
                case DragPhase.Cancelled:
                    _dragging = false;
                    break;
            }
        });
    }

    protected override void OnMount()
    {
        _heightProgress = _state.Fraction;
        _height = Animated.Create(_heightProgress, WindowHost?.Clock);
        _hiddenProgress = _state.Value == MaterialSheetValue.Hidden ? 1 : 0;
        _hidden = Animated.Create(_hiddenProgress, WindowHost?.Clock);
        _state.FractionChanged += SetFraction;
        _state.HiddenChanged += SetHidden;
        _heightEffect = Effect.Start(() => { _heightProgress = _height!.Value; InvalidateLayout(); });
        _hiddenEffect = Effect.Start(() => { _hiddenProgress = _hidden!.Value; InvalidateLayout(); });
    }

    protected override void OnUnmount()
    {
        _state.FractionChanged -= SetFraction;
        _state.HiddenChanged -= SetHidden;
        _heightEffect?.Dispose();
        _heightEffect = null;
        _hiddenEffect?.Dispose();
        _hiddenEffect = null;
        _height?.Stop();
        _height = null;
        _hidden?.Stop();
        _hidden = null;
    }

    /// <summary>
    /// Takes the sheet out of the way, or brings it back, by animating the height it takes: the reference slides a hidden
    /// sheet below the edge, which leaves the same nothing behind.
    /// </summary>
    private void SetHidden(bool hidden)
    {
        float target = hidden ? 1 : 0;
        if (_hidden is null)
        {
            _hiddenProgress = target;
            InvalidateLayout();
            return;
        }

        if (WindowHost?.Clock.ReducesMotion == true)
        {
            _hidden.SnapTo(target);
            _hiddenProgress = target;
            InvalidateLayout();
            return;
        }

        _ = _hidden.AnimateTo(target, MaterialMotion.SpatialDefault);
    }

    /// <summary>
    /// Draws the fraction the state now has: a drag follows it exactly, and a stop chosen by a tap, the keyboard or the
    /// application springs to it.
    /// </summary>
    private void SetFraction(float fraction)
    {
        if (_height is null)
        {
            _heightProgress = fraction;
            InvalidateLayout();
            return;
        }

        if (_dragging || WindowHost?.Clock.ReducesMotion == true)
        {
            _height.SnapTo(fraction);
            _heightProgress = fraction;
            InvalidateLayout();
            return;
        }

        _ = _height.AnimateTo(fraction, MaterialMotion.SpatialFast);
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size content = children[0].Measure(constraints);
        Size panelNatural = children[1].Measure(constraints);
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : Math.Max(content.Width, _maxWidth);
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight : content.Height + panelNatural.Height;
        Size size = constraints.Constrain(new Size(width, height));
        float panelWidth = Math.Min(size.Width, _maxWidth);
        children[0].Measure(new Constraints(size.Width, size.Width, size.Height, size.Height));
        children[0].Place(0, 0);
        float expandedHeight = Math.Min(size.Height, Math.Max(MinimumExpanded, size.Height * _metrics.ExpandedShare));
        float peekHeight = Math.Min(expandedHeight, Math.Max(0, _metrics.PeekHeight));
        _expanded = expandedHeight;
        _peek = peekHeight;
        float panelHeight = (peekHeight + (expandedHeight - peekHeight) * Math.Clamp(_heightProgress, 0, 1))
            * (1 - Math.Clamp(_hiddenProgress, 0, 1));
        children[1].Measure(Constraints.Tight(new Size(panelWidth, panelHeight)));
        children[1].Place((size.Width - panelWidth) / 2, Math.Max(0, size.Height - panelHeight));
        return size;
    }
}
