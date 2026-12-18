using Fuju.Graphics;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A modal sheet's surface: its drag handle, when it has one, above its content.</summary>
internal sealed class MaterialSheetSurfaceLayout : Layout
{
    private const int ScrollIndex = 0, HandleIndex = 1;
    private readonly float _maxWidth;
    private readonly bool _hasHandle;
    private readonly PathBuilder _path = new();
    private readonly MaterialSafeDrawing? _insets;
    private readonly SheetEdge _edge;
    private MaterialPolygon? _shape;

    /// <param name="scroll">The scrolling content.</param>
    /// <param name="handle">The drag handle, if the sheet has one.</param>
    /// <param name="maxWidth">The sheet's maximum width.</param>
    /// <param name="modalEdge">
    /// The edge a modal sheet is anchored to. A modal sheet's surface reaches the window's edges and keeps its content
    /// clear of the window's bars and keyboard; a standard sheet is inside a page that already does.
    /// </param>
    public MaterialSheetSurfaceLayout(ScrollViewNode scroll, Node? handle, float maxWidth, SheetEdge? modalEdge = null)
    {
        _maxWidth = maxWidth;
        _hasHandle = handle is not null;
        if (modalEdge is { } edge)
        {
            _edge = edge;
            _insets = new MaterialSafeDrawing(this, InvalidateLayout);
        }
        AddChild(scroll);
        if (handle is not null)
            AddChild(handle);
    }

    /// <summary>
    /// Draws the sheet as a polygon from the shape family instead of a rounded edge.
    /// </summary>
    /// <remarks>
    /// Ours: the reference shapes a sheet with corners, so a polygon sheet has no counterpart there. The sheet and its
    /// content are clipped to the outline, drawing and hit testing alike.
    /// </remarks>
    internal MaterialPolygon? Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            ClipShape = value?.ToShape();
            InvalidatePaint();
        }
    }

    /// <inheritdoc/>
    protected override void OnMount() => _insets?.Mount();

    /// <inheritdoc/>
    protected override void OnUnmount() => _insets?.Unmount();

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context) => MaterialSheetShape.Paint(context, Bounds.Size, _path, _shape);

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: BottomSheet.kt, BottomSheetImpl: a Column of the drag handle and the content, with no padding of its
        // own besides the window insets, which a desktop window has none of. Each child is measured once.
        float width = Math.Min(_maxWidth, constraints.HasBoundedWidth ? constraints.MaxWidth : _maxWidth);
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        // Source: ModalBottomSheet.kt, contentWindowInsets = BottomSheetDefaults.modalWindowInsets: safeDrawing's top
        // and bottom, the keyboard among them, pad the content inside the surface, so the surface runs on behind a
        // keyboard. Ours: the reference has no side sheet; a modal one pads its top, bottom and window-side edge.
        float top = 0, bottom = 0, end = 0;
        if (_insets is { } insets)
        {
            bottom = insets.Edges.Bottom;
            if (_edge == SheetEdge.Side)
            {
                top = insets.Edges.Top;
                end = insets.End;
            }
        }

        float contentWidth = Math.Max(0, width - end);
        float handleHeight = _hasHandle ? Math.Min(MaterialSheetLayoutMetrics.HandleSize, maxHeight) : 0;
        Size scroll = children[ScrollIndex].Measure(new Constraints(contentWidth, contentWidth, 0,
            Math.Max(0, maxHeight - handleHeight - top - bottom)));
        Size size = constraints.Constrain(new Size(width, top + handleHeight + scroll.Height + bottom));
        if (_hasHandle)
        {
            // Source: SheetDefaults.kt, DragHandleWithTooltip: the handle is centred in a full-width Box.
            Size handle = children[HandleIndex].Measure(new Constraints(0, contentWidth, handleHeight, handleHeight));
            children[HandleIndex].Place((contentWidth - handle.Width) / 2, top);
        }

        children[ScrollIndex].Place(0, top + handleHeight);
        return size;
    }
}
