using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive radio button metrics and lazy styles.</summary>
public static class MaterialRadioButtonStyles
{
    // Source: androidx.compose.material3 1.5.0, commit 919e948eaa351c590e7e6fc89d4014fad7a6e78c,
    // tokens/RadioButtonTokens.kt and RadioButton.kt.
    /// <summary>The visible radio circle side.</summary>
    public const float CircleSize = 20;
    /// <summary>The selected dot's diameter.</summary>
    public const float DotRadius = 6;
    /// <summary>The circle outline width.</summary>
    public const float StrokeWidth = 2;
    /// <summary>The unbounded indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;
    private static Style? s_root;
    /// <summary>Label and focus style.</summary>
    public static Style Root => s_root ??= Freeze(new Style().Foreground(MaterialColors.OnSurface).CornerRadius(MaterialShapes.Full).Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant)));
    private static Style Freeze(Style style) { style.Freeze(); return style; }
}
