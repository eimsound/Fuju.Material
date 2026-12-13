using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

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
        _heightEffect = Effect.Start(OnHeightFrame);
        _hiddenEffect = Effect.Start(OnHiddenFrame);
    }

    private void OnHeightFrame()
    {
        if (_height is null)
            return;
        _heightProgress = _height.Value;
        InvalidateLayout();
    }

    private void OnHiddenFrame()
    {
        if (_hidden is null)
            return;
        _hiddenProgress = _hidden.Value;
        InvalidateLayout();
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
        // Each child is measured once. Given a height, the content fills it and the panel takes its stop's share of it;
        // in an unbounded column, where there is nothing to take a share of, both keep their own heights and the panel
        // sits under the content.
        bool boundedWidth = constraints.HasBoundedWidth;
        bool boundedHeight = constraints.HasBoundedHeight;
        Size content = children[0].Measure(new Constraints(
            boundedWidth ? constraints.MaxWidth : 0, boundedWidth ? constraints.MaxWidth : float.PositiveInfinity,
            boundedHeight ? constraints.MaxHeight : 0, boundedHeight ? constraints.MaxHeight : float.PositiveInfinity));
        float width = boundedWidth ? constraints.MaxWidth : Math.Max(content.Width, _maxWidth);
        float panelWidth = Math.Min(constraints.Constrain(new Size(width, 0)).Width, _maxWidth);
        children[0].Place(0, 0);
        if (!boundedHeight)
        {
            Size panel = children[1].Measure(new Constraints(panelWidth, panelWidth, 0, float.PositiveInfinity));
            Size natural = constraints.Constrain(new Size(width, content.Height + panel.Height));
            _expanded = _peek = panel.Height;
            children[1].Place((natural.Width - panelWidth) / 2, Math.Max(0, natural.Height - panel.Height));
            return natural;
        }

        Size size = constraints.Constrain(new Size(width, constraints.MaxHeight));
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
