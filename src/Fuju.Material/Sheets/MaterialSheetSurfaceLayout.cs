using Fuju.Graphics;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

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
    /// Ours: the reference shapes a sheet with corners — Bend.kt and the sheet tokens — so a polygon sheet has no counterpart
    /// there. Nothing is drawn outside the outline, so the sheet's content stays in its padding; clipping to a path waits on
    /// eimsound/Fuju#2.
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
    protected override void PaintContent(PaintContext context) => MaterialSheetShape.Paint(context, Bounds.Size, _path, _shape);
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = Math.Min(_maxWidth, constraints.HasBoundedWidth ? constraints.MaxWidth : _maxWidth);
        float maxHeight = Math.Min(MaterialSheetLayoutMetrics.MaximumHeight, constraints.HasBoundedHeight ? constraints.MaxHeight : MaterialSheetLayoutMetrics.MaximumHeight);
        float insideWidth = Math.Max(0, width - 2 * MaterialSheetLayoutMetrics.EdgeInset);
        float handleHeight = _hasHandle ? Math.Min(MaterialSheetLayoutMetrics.HandleSize, maxHeight) : 0;
        float scrollHeight = Math.Max(0, maxHeight - handleHeight - 2 * MaterialSheetLayoutMetrics.EdgeInset);
        children[ScrollIndex].Measure(new Constraints(insideWidth, insideWidth, 0, scrollHeight));
        float height = Math.Min(maxHeight, handleHeight + children[ScrollIndex].Size.Height + 2 * MaterialSheetLayoutMetrics.EdgeInset);
        Size size = constraints.Constrain(new Size(width, height));
        if (_hasHandle)
        {
            children[HandleIndex].Measure(Constraints.Tight(new Size(Math.Min(insideWidth, MaterialSheetLayoutMetrics.HandleSize), handleHeight)));
            children[HandleIndex].Place((width - children[HandleIndex].Size.Width) / 2, 0);
        }

        children[ScrollIndex].Place(MaterialSheetLayoutMetrics.EdgeInset, Math.Min(size.Height, MaterialSheetLayoutMetrics.EdgeInset + handleHeight));
        return size;
    }
}
