using Fuju.Platform;

namespace Fuju.Material;

/// <summary>The distance a pointer travels before a drag takes over from a press.</summary>
internal static class MaterialPointerSlop
{
    // Ours: follow a Fuju scroller's threshold for both a finger and a pen (Scroller.Touch.cs, TouchSlop).
    internal const float Touch = 8;

    // Source: DragGestureDetector.kt, ViewConfiguration.pointerSlop scales touchSlop by mouseSlop / defaultTouchSlop.
    internal static float For(PointerType pointer) => pointer == PointerType.Mouse ? Touch * (0.125f / 18) : Touch;

    /// <summary>
    /// Whether a drag that has moved <paramref name="total"/> along its axis has passed the slop for
    /// <paramref name="pointer"/>, and if so the point it counts from: the slop in the direction of travel.
    /// </summary>
    // Source: DragGestureDetector.kt, TouchSlopDetector.getPostSlopOffset: once past the slop, a drag hands on only the
    // movement beyond it, so what it moves starts from where the slop ran out.
    internal static bool Passed(float total, PointerType pointer, out float origin)
    {
        float slop = For(pointer);
        origin = MathF.CopySign(slop, total);
        return MathF.Abs(total) >= slop;
    }
}
