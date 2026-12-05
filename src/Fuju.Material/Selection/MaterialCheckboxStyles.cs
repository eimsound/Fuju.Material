using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive checkbox styles, created once and shared. The checkbox's measurements are on
/// <see cref="MaterialCheckbox"/>.</summary>
public static class MaterialCheckboxStyles
{
    // Source: androidx.compose.material3 1.5.0, commit 919e948eaa351c590e7e6fc89d4014fad7a6e78c,
    // tokens/CheckboxTokens.kt and Checkbox.kt.
    private static Style? s_root;
    /// <summary>Label and focus style.</summary>
    public static Style Root => s_root ??= Freeze(new Style().Foreground(MaterialColors.OnSurface).CornerRadius(MaterialCorners.Full).Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant)));
    private static Style Freeze(Style style) { style.Freeze(); return style; }
}
