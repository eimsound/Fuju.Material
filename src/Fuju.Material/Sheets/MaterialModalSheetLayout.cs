using Fuju.Animation;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The overlay layout of a modal sheet: a scrim under the sheet and the distance the sheet has moved from its edge.</summary>
internal sealed class MaterialModalSheetLayout : Layout
{
    private readonly SheetEdge _edge;
    private readonly float _maxWidth;
    private readonly WindowHost _host;

    /// <summary>How far the sheet is open, from zero (gone) to one (in place).</summary>
    public readonly Animated<float> Progress;

    /// <summary>How far the sheet is pulled from its edge while a drag holds it, in logical pixels.</summary>
    public readonly Animated<float> Pull;

    /// <summary>Creates the overlay around a sheet at the given edge.</summary>
    /// <param name="edge">The edge the sheet is anchored to.</param>
    /// <param name="maxWidth">The sheet's maximum width.</param>
    /// <param name="rightToLeft">Whether the sheet is mirrored; <see langword="null"/> follows the host.</param>
    /// <param name="host">The window the overlay covers.</param>
    public MaterialModalSheetLayout(SheetEdge edge, float maxWidth, bool? rightToLeft, WindowHost host)
    {
        _edge = edge;
        _maxWidth = maxWidth;
        _host = host;
        Progress = Animated.Create(0, host.Clock);
        Pull = Animated.Create(0, host.Clock);
        if (rightToLeft is { } rtl)
            this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        InvalidateLayoutWhen(Progress);
        InvalidateLayoutWhen(Pull);
    }

    /// <summary>Puts the scrim and the sheet under the overlay.</summary>
    public void SetChildren(Node scrim, Node panel)
    {
        AddChild(scrim);
        AddChild(panel);
    }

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

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth
            ? Math.Min(constraints.MaxWidth, _host.Size.Width)
            : _host.Size.Width;
        float height = constraints.HasBoundedHeight
            ? Math.Min(constraints.MaxHeight, _host.Size.Height)
            : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));

        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);

        float panelWidth = Math.Min(size.Width, _maxWidth);
        float maximumHeight = _edge == SheetEdge.Side
            ? size.Height
            : Math.Min(size.Height, MaterialSheetLayoutMetrics.MaximumHeight);
        children[1].Measure(new Constraints(panelWidth, panelWidth, 0, maximumHeight));

        float panelHeight = children[1].Size.Height;
        float progress = Math.Clamp(Progress.Value, 0, 1);
        float pull = MathF.Max(0, Pull.Value);
        if (_edge == SheetEdge.Bottom)
        {
            children[1].Place(
                (size.Width - panelWidth) / 2,
                size.Height - panelHeight + (size.Height * (1 - progress)) + pull);
        }
        else
        {
            float x = size.Width - panelWidth + (panelWidth * (1 - progress)) + (IsRightToLeft ? -pull : pull);
            children[1].Place(x, (size.Height - panelHeight) / 2);
        }

        return size;
    }

    /// <summary>Lays the overlay out again whenever the given animation moves.</summary>
    private void InvalidateLayoutWhen(Animated<float> animation) =>
        Binding<float>.Start(this, () => animation.Value,
            static (node, _) => ((MaterialModalSheetLayout)node).InvalidateLayout());
}
