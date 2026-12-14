namespace Fuju.Material;

/// <summary>
/// A node that is at least the minimum interactive size around something smaller, and says by how much: what
/// InteractiveComponentSize.kt's <c>minimumInteractiveComponentSize</c> reports through
/// <c>MinimumInteractiveLeftAlignmentLine</c> and <c>MinimumInteractiveTopAlignmentLine</c>.
/// </summary>
internal interface IMaterialMinimumInteractiveTarget
{
    /// <summary>The drawn part, measured in the last layout.</summary>
    Node? MinimumInteractiveVisual { get; }
}

/// <summary>Reads the minimum-interactive alignment lines of a laid-out subtree.</summary>
internal static class MinimumInteractiveLines
{
    // Source: InteractiveComponentSize.kt, LocalMinimumInteractiveComponentSize.
    private const float MinimumSize = 48;

    /// <summary>
    /// The least distance from <paramref name="node"/>'s left and top edges to the drawn part of a minimum-interactive
    /// target inside it, or <see langword="false"/> when it holds none: Compose's alignment lines, which a parent
    /// inherits from its children at their positions and merges with <c>min</c>.
    /// </summary>
    internal static bool TryGet(Node node, out float left, out float top)
    {
        if (node is IMaterialMinimumInteractiveTarget target)
        {
            // Source: InteractiveComponentSize.kt, MinimumInteractiveModifierNode.updateAlignmentLines:
            // `((sizePx - placeable.width) / 2f).fastRoundToInt().coerceAtLeast(0)`, and the same for the height.
            Size visual = target.MinimumInteractiveVisual?.Bounds.Size ?? default;
            left = MathF.Max(0, MathF.Round((MinimumSize - visual.Width) / 2));
            top = MathF.Max(0, MathF.Round((MinimumSize - visual.Height) / 2));
            return true;
        }

        left = top = float.PositiveInfinity;
        bool any = false;
        foreach (Node child in node.Children)
        {
            if (!child.IsVisible || !TryGet(child, out float childLeft, out float childTop))
                continue;
            Point at = child.Bounds.Origin;
            left = MathF.Min(left, at.X + childLeft);
            top = MathF.Min(top, at.Y + childTop);
            any = true;
        }

        if (!any)
            left = top = 0;
        return any;
    }
}
