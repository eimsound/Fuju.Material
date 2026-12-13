namespace Fuju.Material;

/// <summary>
/// The measurements the bottom and side sheet layouts share, in logical pixels: nothing a caller varies, so they stay
/// constants rather than public metrics.
/// </summary>
internal static class MaterialSheetLayoutMetrics
{
    /// <summary>The height of a drag handle's row: its 4 dp bar with 22 dp above and below.</summary>
    // Source: SheetBottomTokens.DockedDragHandleHeight (4.dp) and SheetDefaults.kt, DragHandleVerticalPadding (22.dp).
    public const float HandleSize = 48;

    /// <summary>The corner radius of a bottom sheet, square where it meets the bottom edge.</summary>
    // Source: SheetBottomTokens.DockedContainerShape: CornerExtraLargeTop, 28 dp.
    public const float CornerRadius = 28;

    /// <summary>The corner radius of a side sheet.</summary>
    // Ours: the reference has no side sheet; 16 dp is the large corner the official side sheet spec gives it.
    public const float SideCornerRadius = 16;
}
