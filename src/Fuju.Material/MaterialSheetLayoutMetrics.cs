namespace Fuju.Material;

/// <summary>
/// The measurements the bottom and side sheet layouts share, in logical pixels: nothing a caller varies, so they stay
/// constants rather than public metrics.
/// </summary>
internal static class MaterialSheetLayoutMetrics
{
    /// <summary>The tallest a sheet grows; a taller window leaves the rest to the page or the scrim.</summary>
    public const float MaximumHeight = 720;

    /// <summary>The square target of a drag handle, and the height of the header row that holds it.</summary>
    public const float HandleSize = 48;

    /// <summary>How far a sheet's controls sit from its edges.</summary>
    public const float EdgeInset = 16;

    /// <summary>The corner radius of a bottom sheet, square where it meets the bottom edge.</summary>
    public const float CornerRadius = 28;

    /// <summary>The corner radius of a side sheet.</summary>
    public const float SideCornerRadius = 16;
}
