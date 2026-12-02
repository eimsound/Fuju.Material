using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive checkbox metrics and lazy styles.</summary>
public static class MaterialCheckboxStyles
{
    // Source: androidx.compose.material3 1.5.0, commit 919e948eaa351c590e7e6fc89d4014fad7a6e78c,
    // tokens/CheckboxTokens.kt and Checkbox.kt.
    /// <summary>The visible container side.</summary>
    public const float BoxSize = 18;
    /// <summary>The unbounded indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The checkbox stroke width.</summary>
    public const float StrokeWidth = 2;
    /// <summary>The checkbox's rounded corner size.</summary>
    public const float CornerRadius = 2;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;
    /// <summary>The disabled selected container opacity.</summary>
    public const float DisabledContainerOpacity = 0.38f;
    /// <summary>The disabled outline opacity.</summary>
    public const float DisabledContentOpacity = 0.38f;
    /// <summary>The checked path's cross point y fraction.</summary>
    public const float CheckCrossY = 0.65f;
    /// <summary>The checked path's start x fraction.</summary>
    public const float CheckLeftX = 0.25f;
    /// <summary>The checked path's end x fraction.</summary>
    public const float CheckRightX = 0.75f;
    /// <summary>Delay before the checkmark snaps away when unchecked.</summary>
    // Source: Checkbox.kt, SnapAnimationDelay.
    public static readonly TimeSpan UncheckDelay = TimeSpan.FromMilliseconds(100);
    private static Style? s_root;
    /// <summary>Label and focus style.</summary>
    public static Style Root => s_root ??= Freeze(new Style().Foreground(MaterialColors.OnSurface).CornerRadius(MaterialShapes.Full).Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant)));
    private static Style Freeze(Style style) { style.Freeze(); return style; }
}
