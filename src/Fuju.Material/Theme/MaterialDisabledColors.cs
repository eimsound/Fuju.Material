using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The disabled colours Compose derives from a scheme role at an opacity: one token for each role and opacity the
/// controls use.
/// </summary>
/// <remarks>
/// Ours: a Fuju colour token cannot follow another token at an opacity, so each is a token of its own. Its light and dark
/// values are the baseline scheme's roles at the opacity, and a theme built from a <see cref="MaterialColorScheme"/>
/// sets each from that scheme (<see cref="Set"/>). A theme that overrides a single role with <see cref="Theme.With"/>
/// does not carry the change into these.
/// </remarks>
internal static class MaterialDisabledColors
{
    /// <summary>On-surface at 0.12: a disabled chip's outline (each flat chip token file's disabled outline).</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt, OnSurface.
    public static readonly ColorToken OnSurfaceOutline = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.12f), Color.Hex(0xE6E0E9).WithAlpha(0.12f), HighContrastRole.WindowText);

    /// <summary>On-surface at 0.38: a disabled segment's label and icon (SegmentedButtonDefaults.colors).</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt, OnSurface.
    public static readonly ColorToken OnSurfaceContent = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.38f), Color.Hex(0xE6E0E9).WithAlpha(0.38f), HighContrastRole.WindowText);

    /// <summary>Outline at 0.12: a disabled segment's outline (SegmentedButtonDefaults.colors).</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt, Outline.
    public static readonly ColorToken OutlineFaint = ColorToken.Define(
        Color.Hex(0x79747E).WithAlpha(0.12f), Color.Hex(0x938F99).WithAlpha(0.12f), HighContrastRole.ButtonText);

    /// <summary>Outline-variant at 0.10: a disabled outlined button's outline (ButtonDefaults.outlinedButtonBorder).</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt, OutlineVariant.
    public static readonly ColorToken OutlineVariantFaint = ColorToken.Define(
        Color.Hex(0xCAC4D0).WithAlpha(0.10f), Color.Hex(0x49454F).WithAlpha(0.10f), HighContrastRole.GrayText);

    /// <summary>Outline-variant at 0.38: a disabled outlined icon button's outline
    /// (IconButtonDefaults.outlinedIconButtonVibrantBorder).</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt, OutlineVariant.
    public static readonly ColorToken OutlineVariantDimmed = ColorToken.Define(
        Color.Hex(0xCAC4D0).WithAlpha(0.38f), Color.Hex(0x49454F).WithAlpha(0.38f), HighContrastRole.GrayText);

    /// <summary>Sets each token from <paramref name="scheme"/>'s role at its opacity.</summary>
    public static ThemeBuilder Set(ThemeBuilder builder, MaterialColorScheme scheme) => builder
        .Set(OnSurfaceOutline, scheme.OnSurface.WithAlpha(0.12f))
        .Set(OnSurfaceContent, scheme.OnSurface.WithAlpha(0.38f))
        .Set(OutlineFaint, scheme.Outline.WithAlpha(0.12f))
        .Set(OutlineVariantFaint, scheme.OutlineVariant.WithAlpha(0.10f))
        .Set(OutlineVariantDimmed, scheme.OutlineVariant.WithAlpha(0.38f));
}
