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
    private MaterialPolygon? _shape;

    public MaterialSheetSurfaceLayout(ScrollViewNode scroll, Node? handle, float maxWidth)
    {
        _maxWidth = maxWidth;
        _hasHandle = handle is not null;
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
    protected override void PaintContent(PaintContext context) => MaterialSheetShape.Paint(context, Bounds.Size, _path, _shape);

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: BottomSheet.kt, BottomSheetImpl: a Column of the drag handle and the content, with no padding of its
        // own besides the window insets, which a desktop window has none of. Each child is measured once.
        float width = Math.Min(_maxWidth, constraints.HasBoundedWidth ? constraints.MaxWidth : _maxWidth);
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        float handleHeight = _hasHandle ? Math.Min(MaterialSheetLayoutMetrics.HandleSize, maxHeight) : 0;
        Size scroll = children[ScrollIndex].Measure(new Constraints(width, width, 0, Math.Max(0, maxHeight - handleHeight)));
        Size size = constraints.Constrain(new Size(width, handleHeight + scroll.Height));
        if (_hasHandle)
        {
            // Source: SheetDefaults.kt, DragHandleWithTooltip: the handle is centred in a full-width Box.
            Size handle = children[HandleIndex].Measure(new Constraints(0, width, handleHeight, handleHeight));
            children[HandleIndex].Place((width - handle.Width) / 2, 0);
        }

        children[ScrollIndex].Place(0, handleHeight);
        return size;
    }
}
