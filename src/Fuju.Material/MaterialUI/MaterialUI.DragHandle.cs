namespace Fuju.Material;

public static partial class MaterialUI
{
    /// <summary>
    /// A vertical drag handle: a capsule dragged sideways to resize or move what it belongs to. It grows and darkens
    /// while it is pressed or dragged.
    /// </summary>
    /// <param name="onDrag">
    /// Receives horizontal drags after 4 logical pixels with a mouse or 8 with a finger or pen.
    /// Vertical gestures can scroll the surrounding page. With <see langword="null"/> the caller
    /// owns the gesture and can show a drag through <paramref name="isDragged"/>.
    /// </param>
    /// <param name="isDragged">
    /// Whether something other than the handle's own pointer drag is dragging what it belongs to, such as a key held
    /// to resize a pane; the handle then shows its dragged look. Tracked.
    /// </param>
    /// <param name="sizes">The handle's sizes; <see cref="MaterialDragHandleSizes.Vertical"/> when omitted.</param>
    /// <param name="colors">The handle's colours; <see cref="MaterialDragHandleColors.Vertical"/> when omitted.</param>
    /// <param name="shapes">The handle's shapes; <see cref="MaterialDragHandleShapes.Vertical"/> when omitted.</param>
    public static MaterialVerticalDragHandleNode VerticalDragHandle(
        Action<DragEventArgs>? onDrag = null,
        Func<bool>? isDragged = null,
        MaterialDragHandleSizes? sizes = null,
        MaterialDragHandleColors? colors = null,
        MaterialDragHandleShapes? shapes = null) =>
        new(onDrag, isDragged, sizes ?? MaterialDragHandleSizes.Vertical, colors ?? MaterialDragHandleColors.Vertical,
            shapes ?? MaterialDragHandleShapes.Vertical);
}
