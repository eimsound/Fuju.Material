using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The Material 3 Expressive slider's colours in each interaction state.</summary>
public static class MaterialSliderTokens
{
    /// <summary>Active track and thumb: SliderTokens.ActiveTrackColor and HandleColor, primary.</summary>
    public static readonly ColorToken Active = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.Highlight);
    /// <summary>Inactive track and stop marks: SliderTokens.InactiveTrackColor, secondary container.</summary>
    public static readonly ColorToken Inactive = ColorToken.DefineAlias(MaterialColors.SecondaryContainer, HighContrastRole.ButtonFace);

    // Source: SliderTokens.kt disabled active track/handle opacity 0.38 and disabled inactive track/stop opacity 0.12,
    // composited over surface. Fixed baseline colours keep the token opacity and map to GrayText in high contrast.
    // As in other Material controls, a theme override of OnSurface does not alter these opacity-composited values.
    /// <summary>The disabled active segment at 38 percent and the system GrayText role in high contrast.</summary>
    public static readonly ColorToken DisabledActive = Disabled(0x1D1B20, 0xE6E0E9, 0.38f);
    /// <summary>The disabled handle at 38 percent and the system GrayText role in high contrast.</summary>
    public static readonly ColorToken DisabledHandle = Disabled(0x1D1B20, 0xE6E0E9, 0.38f);
    /// <summary>The disabled inactive segment and stop marks at 12 percent and the system GrayText role in high contrast.</summary>
    public static readonly ColorToken DisabledInactive = Disabled(0x1D1B20, 0xE6E0E9, 0.12f);

    private static ColorToken Disabled(uint light, uint dark, float opacity) =>
        ColorToken.Define(Color.Hex(light).WithAlpha(opacity), Color.Hex(dark).WithAlpha(opacity), HighContrastRole.GrayText);
}
