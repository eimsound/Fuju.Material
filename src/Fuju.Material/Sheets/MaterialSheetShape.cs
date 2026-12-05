using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Draws a sheet as one of the shape family's polygons.</summary>
internal static class MaterialSheetShape
{
    /// <summary>
    /// Fills the sheet's outline in the surface-container role. Nothing is drawn outside it; clipping content to the
    /// outline waits on eimsound/Fuju#2.
    /// </summary>
    internal static void Paint(PaintContext context, Size size, PathBuilder path, MaterialPolygon? shape)
    {
        if (shape is not { } polygon || size.Width <= 0 || size.Height <= 0)
            return;
        path.Clear();
        polygon.AddTo(path, new Rect(0, 0, size.Width, size.Height));
        // The container role the styled surface would have painted; the shape is ours, so is the fill.
        context.FillPath(path, default, 1, context.Theme.Get(MaterialColors.SurfaceContainerLow));
    }
}
