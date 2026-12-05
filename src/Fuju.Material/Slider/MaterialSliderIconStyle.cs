

namespace Fuju.Material;

/// <summary>
/// How a slider draws its inset icon: the glyph's side, the margin from the track's edges and from its own end, and the
/// smallest size worth drawing. A slider without an icon passes <see langword="default"/>, whose zero size draws none.
/// </summary>
internal readonly struct MaterialSliderIconStyle(float size, float edgeMargin, float margin, float minimumSize)
{
    public float Size { get; } = size;
    public float EdgeMargin { get; } = edgeMargin;
    public float Margin { get; } = margin;
    public float MinimumSize { get; } = minimumSize;
}
