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
        Size naturalContent = children[0].Measure(constraints);
        Size naturalPanel = children[1].Measure(constraints);
        float width = constraints.HasBoundedWidth
            ? constraints.MaxWidth
            : naturalContent.Width + _maxPanelWidth;
        float height = constraints.HasBoundedHeight
            ? constraints.MaxHeight
            : Math.Max(naturalContent.Height, naturalPanel.Height);
        Size size = constraints.Constrain(new Size(width, height));

        // The reference has no side sheet, so this shape is ours: a standard side sheet may take at most half the
        // window, so the page it belongs to stays usable beside it.
        float panelWidth = Math.Min(_maxPanelWidth, size.Width / 2);
        float contentWidth = Math.Max(0, size.Width - panelWidth);

        children[0].Measure(new Constraints(contentWidth, contentWidth, size.Height, size.Height));
        children[0].Place(0, 0);

        // A side sheet spans the height it is given, as the spec anchors it to the edge; its content scrolls inside.
        children[1].Measure(new Constraints(panelWidth, panelWidth, size.Height, size.Height));
        children[1].Place(contentWidth, 0);
        return size;
    }
}
