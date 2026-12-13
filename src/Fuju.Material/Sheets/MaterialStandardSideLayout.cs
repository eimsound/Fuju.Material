using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A standard side sheet beside the page: the page takes the rest of the row, and the sheet at most half of it.</summary>
internal sealed class MaterialStandardSideLayout : Layout
{
    private readonly float _maxPanelWidth;

    /// <summary>Creates the layout around the page and the sheet.</summary>
    /// <param name="content">The page the sheet belongs to.</param>
    /// <param name="panel">The sheet's own surface.</param>
    /// <param name="maxPanelWidth">The sheet's maximum width.</param>
    /// <param name="rightToLeft">Whether the sheet sits at the start edge; <see langword="null"/> follows the layout direction.</param>
    public MaterialStandardSideLayout(Node content, Node panel, float maxPanelWidth, bool? rightToLeft)
    {
        _maxPanelWidth = maxPanelWidth;
        AddChild(content);
        AddChild(panel);
        if (rightToLeft is { } rtl)
            this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Each side is measured once at its final width. A bounded layout gives both its height; an unbounded one is as
        // tall as the taller of the two.
        // The reference has no side sheet, so this shape is ours: a standard side sheet may take at most half the
        // window, so the page it belongs to stays usable beside it.
        bool boundedWidth = constraints.HasBoundedWidth;
        bool boundedHeight = constraints.HasBoundedHeight;
        float panelWidth = boundedWidth ? Math.Min(_maxPanelWidth, constraints.MaxWidth / 2) : _maxPanelWidth;
        float contentWidth = Math.Max(0, constraints.MaxWidth - panelWidth);
        float minHeight = boundedHeight ? constraints.MaxHeight : 0;
        float maxHeight = boundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        Size content = children[0].Measure(boundedWidth
            ? new Constraints(contentWidth, contentWidth, minHeight, maxHeight)
            : new Constraints(0, float.PositiveInfinity, minHeight, maxHeight));
        // A side sheet spans the height it is given, as the spec anchors it to the edge; its content scrolls inside.
        Size panel = children[1].Measure(new Constraints(panelWidth, panelWidth, minHeight, maxHeight));
        Size size = constraints.Constrain(new Size(
            boundedWidth ? constraints.MaxWidth : content.Width + panelWidth,
            boundedHeight ? constraints.MaxHeight : Math.Max(content.Height, panel.Height)));
        children[0].Place(0, 0);
        children[1].Place(size.Width - panelWidth, 0);
        return size;
    }
}
