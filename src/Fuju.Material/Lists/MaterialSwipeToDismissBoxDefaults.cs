

namespace Fuju.Material;

/// <summary>Default values for <see cref="MaterialSwipeToDismissBox"/>, from SwipeToDismissBoxDefaults.</summary>
public static class MaterialSwipeToDismissBoxDefaults
{
    /// <summary>
    /// How far a row has to be dragged before letting go dismisses it, from SwipeToDismissBoxDefaults.positionalThreshold:
    /// 56 dp.
    /// </summary>
    public const float PositionalThreshold = 56;

    /// <summary>
    /// How fast a drag has to be, in logical pixels per second, to dismiss whatever its distance, from SwipeToDismissBox.kt's
    /// <c>DismissVelocityThreshold</c>: 125 dp per second.
    /// </summary>
    public const float DismissVelocityThreshold = 125;

    /// <summary>The settle's duration, from AnchoredDraggableDefaults.SnapAnimationSpec's <c>tween()</c>: 300 ms.</summary>
    // Source: compose foundation AnchoredDraggableDefaults.SnapAnimationSpec, tween()'s default 300 ms.
    public const float SettleMilliseconds = 300;
}
