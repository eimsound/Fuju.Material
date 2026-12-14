using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The sizes of a drag handle at rest, while it is pressed and while it is dragged, in logical pixels.</summary>
public readonly struct MaterialDragHandleSizes : IEquatable<MaterialDragHandleSizes>
{
    /// <summary>Creates the three values.</summary>
    /// <param name="size">The handle at rest.</param>
    /// <param name="pressedSize">The handle while it is pressed.</param>
    /// <param name="draggedSize">The handle while it is dragged.</param>
    public MaterialDragHandleSizes(Size size, Size pressedSize, Size draggedSize)
    {
        Size = size;
        PressedSize = pressedSize;
        DraggedSize = draggedSize;
    }

    /// <summary>A vertical drag handle's sizes: 4 by 48 at rest, 12 by 52 pressed and dragged.</summary>
    // Source: DragHandle.kt, VerticalDragHandleDefaults.sizes; DragHandleTokens.kt, Width and Height, PressedWidth and
    // PressedHeight, DraggedWidth and DraggedHeight.
    public static MaterialDragHandleSizes Vertical { get; } = new(new Size(4, 48), new Size(12, 52), new Size(12, 52));

    /// <summary>The handle at rest.</summary>
    public Size Size { get; }

    /// <summary>The handle while it is pressed.</summary>
    public Size PressedSize { get; }

    /// <summary>The handle while it is dragged.</summary>
    public Size DraggedSize { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialDragHandleSizes other) =>
        Size.Equals(other.Size) && PressedSize.Equals(other.PressedSize) && DraggedSize.Equals(other.DraggedSize);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialDragHandleSizes other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Size, PressedSize, DraggedSize);

    /// <summary>Whether two sets are the same.</summary>
    public static bool operator ==(MaterialDragHandleSizes left, MaterialDragHandleSizes right) => left.Equals(right);

    /// <summary>Whether two sets differ.</summary>
    public static bool operator !=(MaterialDragHandleSizes left, MaterialDragHandleSizes right) => !left.Equals(right);
}

/// <summary>The colour roles of a drag handle at rest, while it is pressed and while it is dragged.</summary>
public readonly struct MaterialDragHandleColors : IEquatable<MaterialDragHandleColors>
{
    /// <summary>Creates the three values.</summary>
    /// <param name="color">The handle at rest.</param>
    /// <param name="pressedColor">The handle while it is pressed.</param>
    /// <param name="draggedColor">The handle while it is dragged.</param>
    public MaterialDragHandleColors(ColorToken color, ColorToken pressedColor, ColorToken draggedColor)
    {
        Color = color;
        PressedColor = pressedColor;
        DraggedColor = draggedColor;
    }

    /// <summary>A vertical drag handle's colours: outline at rest, on-surface pressed and dragged.</summary>
    // Source: DragHandle.kt, VerticalDragHandleDefaults.colors; DragHandleTokens.kt, Color, PressedColor, DraggedColor.
    public static MaterialDragHandleColors Vertical { get; } = new(MaterialColors.Outline, MaterialColors.OnSurface, MaterialColors.OnSurface);

    /// <summary>The handle at rest.</summary>
    public ColorToken Color { get; }

    /// <summary>The handle while it is pressed.</summary>
    public ColorToken PressedColor { get; }

    /// <summary>The handle while it is dragged.</summary>
    public ColorToken DraggedColor { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialDragHandleColors other) =>
        Color.Equals(other.Color) && PressedColor.Equals(other.PressedColor) && DraggedColor.Equals(other.DraggedColor);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialDragHandleColors other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Color, PressedColor, DraggedColor);

    /// <summary>Whether two sets are the same.</summary>
    public static bool operator ==(MaterialDragHandleColors left, MaterialDragHandleColors right) => left.Equals(right);

    /// <summary>Whether two sets differ.</summary>
    public static bool operator !=(MaterialDragHandleColors left, MaterialDragHandleColors right) => !left.Equals(right);
}

/// <summary>The corner radii of a drag handle at rest, while it is pressed and while it is dragged.</summary>
public readonly struct MaterialDragHandleShapes : IEquatable<MaterialDragHandleShapes>
{
    /// <summary>Creates the three values.</summary>
    /// <param name="shape">The handle at rest.</param>
    /// <param name="pressedShape">The handle while it is pressed.</param>
    /// <param name="draggedShape">The handle while it is dragged.</param>
    public MaterialDragHandleShapes(MetricToken shape, MetricToken pressedShape, MetricToken draggedShape)
    {
        Shape = shape;
        PressedShape = pressedShape;
        DraggedShape = draggedShape;
    }

    /// <summary>A vertical drag handle's shapes: fully rounded at rest, the medium corner pressed and dragged.</summary>
    // Source: DragHandle.kt, VerticalDragHandleDefaults.shapes; DragHandleTokens.kt, Shape (CornerFull), PressedShape and
    // DraggedShape (CornerMedium).
    public static MaterialDragHandleShapes Vertical { get; } = new(MaterialCorners.Full, MaterialCorners.Medium, MaterialCorners.Medium);

    /// <summary>The handle at rest.</summary>
    public MetricToken Shape { get; }

    /// <summary>The handle while it is pressed.</summary>
    public MetricToken PressedShape { get; }

    /// <summary>The handle while it is dragged.</summary>
    public MetricToken DraggedShape { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialDragHandleShapes other) =>
        Shape.Equals(other.Shape) && PressedShape.Equals(other.PressedShape) && DraggedShape.Equals(other.DraggedShape);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialDragHandleShapes other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Shape, PressedShape, DraggedShape);

    /// <summary>Whether two sets are the same.</summary>
    public static bool operator ==(MaterialDragHandleShapes left, MaterialDragHandleShapes right) => left.Equals(right);

    /// <summary>Whether two sets differ.</summary>
    public static bool operator !=(MaterialDragHandleShapes left, MaterialDragHandleShapes right) => !left.Equals(right);
}
