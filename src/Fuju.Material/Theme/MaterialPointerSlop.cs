using Fuju.Platform;

namespace Fuju.Material;

/// <summary>The distance a pointer travels before a drag takes over from a press.</summary>
internal static class MaterialPointerSlop
{
    // Ours: follow a Fuju scroller's threshold for both a finger and a pen (Scroller.Touch.cs, TouchSlop).
    internal const float Touch = 8;

    // Source: DragGestureDetector.kt, ViewConfiguration.pointerSlop scales touchSlop by mouseSlop / defaultTouchSlop.
    internal static float For(PointerType pointer) => pointer == PointerType.Mouse ? Touch * (0.125f / 18) : Touch;
}
