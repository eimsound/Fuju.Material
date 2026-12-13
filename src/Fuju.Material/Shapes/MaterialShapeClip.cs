namespace Fuju.Material;

/// <summary>
/// Holds a control's content and clips it to the control's polygon, drawing and hit testing alike, as Surface.kt clips its
/// content to its shape. The clip is this node's, so one the caller set on the content stays theirs.
/// </summary>
internal sealed class MaterialShapeClip : Layout
{
    /// <summary>Holds <paramref name="content"/>, unclipped until <see cref="SetShape"/> gives it a polygon.</summary>
    public MaterialShapeClip(Node content) => AddChild(content);

    /// <summary>Clips the content to <paramref name="shape"/> fitted to this node, or not at all.</summary>
    public void SetShape(MaterialPolygon? shape) => ClipShape = shape?.ToShape();

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return size;
    }
}
