using System.Runtime.CompilerServices;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

internal static class MaterialMenuStyles
{
    private static readonly ConditionalWeakTable<PopupNode, VariantBox> s_variants = new();
    internal sealed class VariantBox(MaterialMenus.Variant value) { internal MaterialMenus.Variant Value { get; } = value; }
    internal static void Register(PopupNode popup, MaterialMenus.Variant variant)
    {
        s_variants.Remove(popup);
        s_variants.Add(popup, new VariantBox(variant));
    }
    internal static bool TryGet(PopupNode popup, out MaterialMenus.Variant variant)
    {
        if (s_variants.TryGetValue(popup, out var box)) { variant = box.Value; return true; }
        variant = default; return false;
    }
    private static Style? s_standard, s_vibrant;
    internal static Style Standard => s_standard ??= Make(MaterialColors.SurfaceContainerLow, MaterialColors.OnSurface);
    internal static Style Vibrant => s_vibrant ??= Make(MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer);
    private static Style Make(ColorToken background, ColorToken foreground)
    {
        var style = new Style().Background(background).Foreground(foreground).CornerRadius(MaterialCorners.Medium).Elevation(ThemeElevation.Popup);
        style.Freeze();
        return style;
    }
}
