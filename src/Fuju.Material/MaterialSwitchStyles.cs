using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 switch metrics and lazy styles.</summary>
public static class MaterialSwitchStyles
{
    // Source: androidx.compose.material3 1.5.0, commit 919e948eaa351c590e7e6fc89d4014fad7a6e78c,
    // tokens/SwitchTokens.kt and Switch.kt.
    /// <summary>The track width.</summary>
    public const float TrackWidth = 52;
    /// <summary>The track height.</summary>
    public const float TrackHeight = 32;
    /// <summary>The thumb indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The unselected handle size.</summary>
    public const float UnselectedHandleSize = 16;
    /// <summary>The selected and icon handle size.</summary>
    public const float SelectedHandleSize = 24;
    /// <summary>The pressed handle size.</summary>
    public const float PressedHandleSize = 28;
    /// <summary>The track outline width.</summary>
    public const float TrackOutlineWidth = 2;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;
    /// <summary>The unselected thumb's start offset, centered within the track.</summary>
    public const float UncheckedOffset = 8;
    /// <summary>The selected thumb's start offset.</summary>
    public const float CheckedOffset = 24;
    /// <summary>The pressed unselected thumb's start offset.</summary>
    public const float PressedUncheckedOffset = 2;
    /// <summary>The pressed selected thumb's start offset.</summary>
    public const float PressedCheckedOffset = 22;
    /// <summary>The disabled track opacity.</summary>
    public const float DisabledTrackOpacity = 0.12f;
    private static Style? s_root;
    /// <summary>Label and focus style for the switch's interactive row.</summary>
    public static Style Root => s_root ??= Freeze(new Style().Foreground(MaterialColors.OnSurface).CornerRadius(MaterialShapes.Full).Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant)));
    private static Style Freeze(Style style) { style.Freeze(); return style; }
}
