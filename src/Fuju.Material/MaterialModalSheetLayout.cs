using Fuju.Animation;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class MaterialModalSheetLayout : Layout
{
    private readonly SheetEdge _edge; private readonly float _maxWidth; private readonly WindowHost _host;
    public readonly Animated<float> Progress;

    /// <summary>How far the sheet is pulled from its edge while a drag holds it, in logical pixels.</summary>
    public readonly Animated<float> Pull;

    /// <summary>
    /// Pulls the sheet to a distance from its edge: a drag follows the pointer exactly, and a release springs it back,
    /// as a dragged sheet does in Material.
    /// </summary>
    /// <param name="offset">The distance in logical pixels; zero is the sheet's own place.</param>
    /// <param name="animate">Whether to spring there instead of snapping.</param>
    public void PullTo(float offset, bool animate)
    {
        if (animate)
        {
            _ = Pull.AnimateTo(offset, MaterialMotion.SpatialFast);
            return;
        }

        Pull.SnapTo(offset);
        InvalidateOwnLayout();
    }
    public MaterialModalSheetLayout(SheetEdge edge, float maxWidth, bool? rightToLeft, WindowHost host)
    { _edge = edge; _maxWidth = maxWidth; _host = host; Progress = Animated.Create(0, host.Clock); Pull = Animated.Create(0, host.Clock); if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight); Binding<float>.Start(this, () => Progress.Value, static (node, _) => ((MaterialModalSheetLayout)node).InvalidateLayout()); Binding<float>.Start(this, () => Pull.Value, static (node, _) => ((MaterialModalSheetLayout)node).InvalidateLayout()); }
    public void SetChildren(Node scrim, Node panel) { AddChild(scrim); AddChild(panel); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? Math.Min(constraints.MaxWidth, _host.Size.Width) : _host.Size.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, _host.Size.Height) : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));
        children[0].Measure(Constraints.Tight(size)); children[0].Place(0, 0);
        float panelWidth = Math.Min(size.Width, _maxWidth);
        float panelHeight = _edge == SheetEdge.Side ? size.Height : Math.Min(size.Height, MaterialSheetLayoutMetrics.MaximumHeight);
        children[1].Measure(new Constraints(panelWidth, panelWidth, 0, panelHeight));
        panelHeight = children[1].Size.Height;
        float progress = Math.Clamp(Progress.Value, 0, 1);
        float pull = MathF.Max(0, Pull.Value);
        if (_edge == SheetEdge.Bottom)
            children[1].Place((size.Width - panelWidth) / 2,
                size.Height - panelHeight + size.Height * (1 - progress) + pull);
        else
        {
            float x = size.Width - panelWidth + panelWidth * (1 - progress) + (IsRightToLeft ? -pull : pull);
            children[1].Place(x, (size.Height - panelHeight) / 2);
        }
        return size;
    }
}

internal sealed class MaterialStandardSideLayout : Layout
{
    private readonly float _maxPanelWidth;
    public MaterialStandardSideLayout(Node content, Node panel, float maxPanelWidth, bool? rightToLeft) { _maxPanelWidth = maxPanelWidth; AddChild(content); AddChild(panel); if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : children[0].Measure(constraints).Width + _maxPanelWidth;
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight : Math.Max(children[0].Measure(constraints).Height, children[1].Measure(constraints).Height);
        Size size = constraints.Constrain(new Size(width, height));
        // The reference has no side sheet, so this shape is ours: a standard side sheet may take at most half the
        // window, so the page it belongs to stays usable beside it.
        float panelWidth = Math.Min(_maxPanelWidth, size.Width / 2);
        float contentWidth = Math.Max(0, size.Width - panelWidth);
        children[0].Measure(new Constraints(contentWidth, contentWidth, size.Height, size.Height)); children[0].Place(0, 0);
        // A side sheet spans the height it is given, as the spec anchors it to the edge; its content scrolls inside.
        children[1].Measure(new Constraints(panelWidth, panelWidth, size.Height, size.Height)); children[1].Place(contentWidth, 0);
        return size;
    }
}
