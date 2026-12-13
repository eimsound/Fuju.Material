using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A standard bottom sheet over its page, from BottomSheetScaffold.kt's layout: the page fills the region and the sheet
/// is placed over its bottom edge, showing as much of itself as its state has it show.
/// </summary>
internal sealed class MaterialStandardBottomLayout : Layout
{
    private readonly float _maxWidth;
    private readonly MaterialBottomSheetState _state;
    private readonly MaterialSheetMetrics _metrics;
    private Effect? _effect;

    public MaterialStandardBottomLayout(Node content, Node panel, float maxWidth, MaterialBottomSheetState state, MaterialSheetMetrics metrics)
    {
        _maxWidth = maxWidth;
        _state = state;
        _metrics = metrics;
        AddChild(content);
        AddChild(panel);
        // Ours: the reference's scaffold fills its window, so the part of a sheet below its bottom edge is off screen;
        // this one can be a region of a page, and clips what hangs below it.
        this.Clip();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // Source: BottomSheetScaffold.kt, StandardBottomSheet: isHiddenAnchorAvailable = ... || !state.skipHiddenState.
        _state.HiddenIsAnchor = !_state.SkipHiddenState;
        _state.Attach(WindowHost?.Clock, InvalidateLayout);
        _effect = Effect.Start(() =>
        {
            _ = _state.Visible;
            InvalidateLayout();
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _effect?.Dispose();
        _effect = null;
        _state.Detach();
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Each child is measured once. Given a height, the page fills it and the sheet lies over its bottom edge; in an
        // unbounded column, where there is no edge to lie over, both keep their own heights and the sheet sits open
        // under the page.
        bool boundedWidth = constraints.HasBoundedWidth;
        bool boundedHeight = constraints.HasBoundedHeight;
        Size content = children[0].Measure(new Constraints(
            boundedWidth ? constraints.MaxWidth : 0, boundedWidth ? constraints.MaxWidth : float.PositiveInfinity,
            boundedHeight ? constraints.MaxHeight : 0, boundedHeight ? constraints.MaxHeight : float.PositiveInfinity));
        float width = boundedWidth ? constraints.MaxWidth : Math.Max(content.Width, _maxWidth);
        // Source: BottomSheetScaffold.kt, StandardBottomSheet: widthIn(max = sheetMaxWidth).fillMaxWidth().
        float panelWidth = Math.Min(constraints.Constrain(new Size(width, 0)).Width, _maxWidth);
        children[0].Place(0, 0);
        float peek = Math.Max(0, _metrics.PeekHeight);
        if (!boundedHeight)
        {
            Size open = children[1].Measure(new Constraints(panelWidth, panelWidth, peek, float.PositiveInfinity));
            Size natural = constraints.Constrain(new Size(width, content.Height + open.Height));
            _state.SetAnchors(float.NaN, open.Height > 0 ? open.Height : float.NaN);
            children[1].Place((natural.Width - panelWidth) / 2, Math.Max(0, natural.Height - open.Height));
            return natural;
        }

        Size size = constraints.Constrain(new Size(width, constraints.MaxHeight));
        // Source: BottomSheetScaffold.kt, StandardBottomSheet: requiredHeightIn(min = peekHeight), measured with the
        // layout's loose constraints, so the sheet is as tall as its content, at least its peek height and at most the
        // region.
        float minimum = Math.Min(peek, size.Height);
        Size panel = children[1].Measure(new Constraints(panelWidth, panelWidth, minimum, size.Height));
        // Source: BottomSheetScaffold.kt, draggableAnchors: PartiallyExpanded at layoutHeight - peekHeight, unless the
        // peek height is zero or the sheet is exactly that tall; Expanded at layoutHeight - sheetHeight.
        bool partial = peek > 0 && peek != panel.Height;
        _state.SetAnchors(
            partial ? Math.Min(peek, panel.Height) : float.NaN,
            panel.Height > 0 ? panel.Height : float.NaN);
        children[1].Place((size.Width - panelWidth) / 2, size.Height - _state.Visible);
        return size;
    }
}
