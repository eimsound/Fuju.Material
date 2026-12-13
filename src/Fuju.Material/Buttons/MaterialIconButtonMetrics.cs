

namespace Fuju.Material;

internal readonly struct MaterialIconButtonMetrics(
    float height,
    float icon,
    float narrowInset,
    float standardInset,
    float wideInset,
    float squareCorner,
    float pressedCorner,
    float selectedRoundCorner,
    float outlineWidth)
{
    public float Height { get; } = height;
    public float Icon { get; } = icon;
    public float NarrowInset { get; } = narrowInset;
    public float StandardInset { get; } = standardInset;
    public float WideInset { get; } = wideInset;
    public float SquareCorner { get; } = squareCorner;
    public float PressedCorner { get; } = pressedCorner;
    public float SelectedRoundCorner { get; } = selectedRoundCorner;
    public float OutlineWidth { get; } = outlineWidth;

    // Source: AndroidX Compose Material 3 1.5.0 at revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c,
    // IconButtonDefaults.kt and XSmallIconButtonTokens.kt through XLargeIconButtonTokens.kt. The outline is 1 for
    // every size: IconButtonDefaults.outlinedIconButtonBorder and outlinedIconButtonVibrantBorder read
    // SmallIconButtonTokens.OutlinedOutlineWidth whatever the button's size, not the Large and XLarge token files' 2 and 3.
    public static MaterialIconButtonMetrics For(MaterialIconButtonSize size) => size switch
    {
        MaterialIconButtonSize.XSmall => new(32, 20, 4, 6, 10, 12, 8, 12, 1),
        MaterialIconButtonSize.Small => new(40, 24, 4, 8, 14, 12, 8, 12, 1),
        MaterialIconButtonSize.Medium => new(56, 24, 12, 16, 24, 16, 12, 16, 1),
        MaterialIconButtonSize.Large => new(96, 32, 16, 32, 48, 28, 16, 28, 1),
        _ => new(136, 40, 32, 48, 72, 28, 16, 28, 1),
    };
}
