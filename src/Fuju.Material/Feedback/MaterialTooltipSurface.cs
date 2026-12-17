using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The optional caret on a tooltip, outside the measured surface.</summary>
internal abstract class MaterialTooltipSurface : Layout
{
    private readonly ColorToken _container;
    private readonly MetricToken _corner;
    private Effect? _watch;
    private PathBuilder? _path;
    private PopupSide _side;
    private float _centre;
    internal bool ShowCaret { get; }

    protected MaterialTooltipSurface(bool showCaret, ColorToken container, MetricToken corner)
    {
        ShowCaret = showCaret;
        _container = container;
        _corner = corner;
        // Source: internal/BasicTooltip.kt, the popup is an assertive live region.
        this.Role(SemanticRole.Tooltip).LiveRegion(LiveRegion.Assertive);
    }

    // Source: Tooltip.kt, layoutCaret. Use the final physical side and content bounds
    // after both the window and the platform have had a chance to adjust the popup.
    internal void Follow(PopupNode popup, MaterialTooltipPlacement placement)
    {
        _watch = Effect.Start(() =>
        {
            _side = popup.Side;
            Rect bounds = popup.Placement;
            _centre = placement.Centre - (_side is PopupSide.Above or PopupSide.Below ? bounds.X : bounds.Y);
            InvalidatePaint();
        });
    }

    protected override void OnUnmount()
    {
        _watch?.Dispose();
        _watch = null;
    }

    protected override void PaintContent(PaintContext context)
    {
        if (_watch is null)
            return;
        // Source: Tooltip.kt, TooltipDefaults.caretSize and DefaultTooltipCaretShape.
        const float half = 8, length = 8;
        bool vertical = _side is PopupSide.Above or PopupSide.Below;
        bool after = _side is PopupSide.Above or PopupSide.Left;
        Size size = Bounds.Size;
        float edge = vertical ? size.Width : size.Height;
        // Ours: on a shortened edge, keep the base inside the rounded container.
        float inset = Math.Min(edge / 2, context.Theme.Get(_corner) + half);
        float centre = Math.Clamp(_centre, inset, edge - inset);
        float at = after ? (vertical ? size.Height : size.Width) : 0;
        float end = at + (after ? length : -length);
        PathBuilder path = _path ??= new PathBuilder();
        path.Clear();
        if (vertical)
            path.MoveTo(centre - half, at).LineTo(centre, end).LineTo(centre + half, at).Close();
        else
            path.MoveTo(at, centre - half).LineTo(end, centre).LineTo(at, centre + half).Close();
        context.FillPath(path, default, 1, context.Theme.Get(_container));
    }
}
