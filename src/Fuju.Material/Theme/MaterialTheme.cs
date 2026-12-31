using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The Material themes: Fuju <see cref="Theme"/>s whose windows and core-drawn roles follow Material aliases and whose
/// <see cref="MaterialColors"/> roles resolve to Material's palette, ready for <see cref="AppTheme"/>
/// and for the <c>.Theme(...)</c> modifier.
/// </summary>
/// <remarks>
/// <para>
/// A Material theme is an ordinary Fuju theme, so it applies the way any theme does:
/// <c>AppTheme.Light = MaterialTheme.Light; AppTheme.Dark = MaterialTheme.Dark;</c> makes every window follow the
/// system in Material's static Expressive light and dark palettes, and <c>.Theme(MaterialTheme.Dark)</c> makes one
/// subtree dark. <see cref="Expressive(Color, ThemeVariant, double)"/> makes a theme from a seed colour instead.
/// </para>
/// <para>
/// The theme starts from the core's built-in theme and links shared core roles to Material role tokens. Every
/// <see cref="MaterialColors"/> role resolves from its own canonical value, so a Material control uses
/// <see cref="MaterialColors.Primary"/> and <see cref="MaterialColors.OnPrimary"/> rather than the theme's accent. Controls
/// of another design shown inside a Material theme still look as that design draws them: the design systems are separate
/// and neither restyles the other's components. The static roles do not follow <see cref="AppTheme.Accent"/>; a theme
/// changes one explicitly with <see cref="Theme.With"/>, and <see cref="Expressive(Color, ThemeVariant, double)"/> generates
/// all of them from a seed.
/// </para>
/// <para>
/// High contrast is Material's roles mapped to the user's system colours; <see cref="HighContrast"/> keeps the core's
/// high-contrast text and window values and lets <see cref="MaterialColors"/> take the system roles. Setting
/// <see cref="AppTheme.HighContrast"/> to it means the application no longer follows the system's high-contrast
/// palette (as with any explicit high-contrast theme); leave that setting alone to follow the system's colours.
/// <see cref="Expressive(Color, ThemeVariant, double)"/> keeps that behaviour: high contrast returns
/// <see cref="HighContrast"/> and ignores the seed, so the system's forced colours are never replaced by HCT.
/// </para>
/// <para>
/// A subtree that changes variant uses <c>.Theme(MaterialTheme.Dark)</c> rather than <c>.Theme(ThemeVariant.Dark)</c>:
/// a forced variant keeps the fixed text and window values a theme carries as overrides, as it does for any
/// theme built with <see cref="Theme.With"/>.
/// </para>
/// <para>
/// A theme built from one of these keeps core-drawn roles linked to their Material aliases, so an override of a Material
/// role also changes the corresponding core role. An application can still set a core role directly to override that
/// link.
/// </para>
/// </remarks>
public static class MaterialTheme
{
    private static Theme? s_light;
    private static Theme? s_dark;
    private static Theme? s_highContrast;

    /// <summary>Material's static Expressive light theme: the corrected light colour roles and Material's light surface and text.</summary>
    public static Theme Light => s_light ??= Apply(Theme.Light);

    /// <summary>Material's static dark theme: the baseline dark colour roles and Material's dark surface and text.</summary>
    public static Theme Dark => s_dark ??= Apply(Theme.Dark);

    /// <summary>
    /// Material's high-contrast theme: the core's high-contrast text and window colours, with every Material role taking
    /// a system colour. <see cref="AppTheme.HighContrast"/> should normally stay unset so that the system's own
    /// high-contrast palette is used.
    /// </summary>
    public static Theme HighContrast => s_highContrast ??= Theme.HighContrast;

    /// <summary>
    /// A theme carrying a colour scheme's roles, from Compose's <c>MaterialTheme(colorScheme = ...)</c>: the scheme may be a
    /// baseline one with a role replaced (<see cref="MaterialColorScheme.Light"/>), one generated from a seed
    /// (<see cref="MaterialColorScheme.Expressive"/>), or one the caller assembled itself.
    /// </summary>
    /// <param name="scheme">The colour scheme to draw with.</param>
    public static Theme With(MaterialColorScheme scheme)
    {
        ArgumentNullException.ThrowIfNull(scheme);
        return Apply(scheme.IsDark ? Theme.Dark : Theme.Light, scheme);
    }

    /// <summary>
    /// A theme generated from a seed as Material You generates one — the TonalSpot scheme, which keeps the seed's hue in the
    /// primary and secondary roles and turns it only a little elsewhere — applied to every Material colour role and to the
    /// window and text roles. What a desktop's system accent colour looks like it should become.
    /// </summary>
    /// <param name="seed">The seed colour; its alpha is ignored.</param>
    /// <param name="variant">Light or dark. High contrast ignores the seed and returns <see cref="HighContrast"/>.</param>
    /// <param name="contrast">The design contrast level from -1 to 1; 0 is the standard design.</param>
    public static Theme Dynamic(Color seed, ThemeVariant variant, double contrast = 0)
    {
        if (variant == ThemeVariant.HighContrast)
            return HighContrast;
        return Apply(variant == ThemeVariant.Dark ? Theme.Dark : Theme.Light,
            MaterialColorScheme.TonalSpot(seed, variant == ThemeVariant.Dark, contrast));
    }

    /// <summary>The Material theme of a variant, as <see cref="AppTheme"/> would resolve it.</summary>
    /// <param name="variant">Light, dark or high contrast.</param>
    public static Theme For(ThemeVariant variant) => variant switch
    {
        ThemeVariant.Light => Light,
        ThemeVariant.Dark => Dark,
        _ => HighContrast,
    };

    /// <summary>
    /// A Material theme generated from a seed colour with HCT: the SPEC_2025, phone-platform Expressive scheme of
    /// <see cref="MaterialColorScheme.Expressive(Color, bool, double)"/>, applied to every Material colour role and to
    /// the window and text roles. The same seed, variant and contrast always give the same theme.
    /// </summary>
    /// <param name="seed">The seed colour; its alpha is ignored.</param>
    /// <param name="variant">Light or dark. High contrast ignores the seed and returns <see cref="HighContrast"/>, so a
    /// desktop application keeps the system's forced colours.</param>
    /// <param name="contrast">The design contrast level from -1 to 1; 0 is the standard design.</param>
    public static Theme Expressive(Color seed, ThemeVariant variant, double contrast = 0)
    {
        if (variant == ThemeVariant.HighContrast)
            return HighContrast;
        MaterialColorScheme scheme = MaterialColorScheme.Expressive(seed, variant == ThemeVariant.Dark, contrast);
        Theme theme = variant == ThemeVariant.Dark ? Theme.Dark : Theme.Light;
        return Apply(theme, scheme);
    }

    private static Theme Apply(Theme theme, MaterialColorScheme scheme)
    {
        return theme.With(b => b
            .Set(MaterialColors.Primary, scheme.Primary)
            .Set(MaterialColors.OnPrimary, scheme.OnPrimary)
            .Set(MaterialColors.PrimaryContainer, scheme.PrimaryContainer)
            .Set(MaterialColors.OnPrimaryContainer, scheme.OnPrimaryContainer)
            .Set(MaterialColors.PrimaryFixed, scheme.PrimaryFixed)
            .Set(MaterialColors.PrimaryFixedDim, scheme.PrimaryFixedDim)
            .Set(MaterialColors.OnPrimaryFixed, scheme.OnPrimaryFixed)
            .Set(MaterialColors.OnPrimaryFixedVariant, scheme.OnPrimaryFixedVariant)
            .Set(MaterialColors.Secondary, scheme.Secondary)
            .Set(MaterialColors.OnSecondary, scheme.OnSecondary)
            .Set(MaterialColors.SecondaryContainer, scheme.SecondaryContainer)
            .Set(MaterialColors.OnSecondaryContainer, scheme.OnSecondaryContainer)
            .Set(MaterialColors.SecondaryFixed, scheme.SecondaryFixed)
            .Set(MaterialColors.SecondaryFixedDim, scheme.SecondaryFixedDim)
            .Set(MaterialColors.OnSecondaryFixed, scheme.OnSecondaryFixed)
            .Set(MaterialColors.OnSecondaryFixedVariant, scheme.OnSecondaryFixedVariant)
            .Set(MaterialColors.Tertiary, scheme.Tertiary)
            .Set(MaterialColors.OnTertiary, scheme.OnTertiary)
            .Set(MaterialColors.TertiaryContainer, scheme.TertiaryContainer)
            .Set(MaterialColors.OnTertiaryContainer, scheme.OnTertiaryContainer)
            .Set(MaterialColors.TertiaryFixed, scheme.TertiaryFixed)
            .Set(MaterialColors.TertiaryFixedDim, scheme.TertiaryFixedDim)
            .Set(MaterialColors.OnTertiaryFixed, scheme.OnTertiaryFixed)
            .Set(MaterialColors.OnTertiaryFixedVariant, scheme.OnTertiaryFixedVariant)
            .Set(MaterialColors.Error, scheme.Error)
            .Set(MaterialColors.OnError, scheme.OnError)
            .Set(MaterialColors.ErrorContainer, scheme.ErrorContainer)
            .Set(MaterialColors.OnErrorContainer, scheme.OnErrorContainer)
            .Set(MaterialColors.Background, scheme.Background)
            .Set(MaterialColors.OnBackground, scheme.OnBackground)
            .Set(MaterialColors.Surface, scheme.Surface)
            .Set(MaterialColors.OnSurface, scheme.OnSurface)
            .Set(MaterialColors.SurfaceVariant, scheme.SurfaceVariant)
            .Set(MaterialColors.OnSurfaceVariant, scheme.OnSurfaceVariant)
            .Set(MaterialColors.SurfaceTint, scheme.SurfaceTint)
            .Set(MaterialColors.InverseSurface, scheme.InverseSurface)
            .Set(MaterialColors.InverseOnSurface, scheme.InverseOnSurface)
            .Set(MaterialColors.InversePrimary, scheme.InversePrimary)
            .Set(MaterialColors.Outline, scheme.Outline)
            .Set(MaterialColors.OutlineVariant, scheme.OutlineVariant)
            .Set(MaterialColors.Scrim, scheme.Scrim)
            .Set(MaterialColors.SurfaceBright, scheme.SurfaceBright)
            .Set(MaterialColors.SurfaceDim, scheme.SurfaceDim)
            .Set(MaterialColors.SurfaceContainerLowest, scheme.SurfaceContainerLowest)
            .Set(MaterialColors.SurfaceContainerLow, scheme.SurfaceContainerLow)
            .Set(MaterialColors.SurfaceContainer, scheme.SurfaceContainer)
            .Set(MaterialColors.SurfaceContainerHigh, scheme.SurfaceContainerHigh)
            .Set(MaterialColors.SurfaceContainerHighest, scheme.SurfaceContainerHighest)
            // The core's disabled text is the scheme's on-surface at 0.38; an alias cannot carry the alpha.
            .Set(MaterialCoreColors.ForegroundDisabled, scheme.OnSurface.WithAlpha(MaterialStateLayer.Disabled))
            // Source: MaterialTheme.kt, rememberTextSelectionColors(colorScheme): the scheme's primary at 0.4.
            .Set(MaterialCoreColors.SelectionBackground, scheme.Primary.WithAlpha(MaterialCoreColors.SelectionBackgroundOpacity)))
            .With(b => MaterialDisabledColors.Set(b, scheme))
            .With(b => MaterialCoreColors.SetLayers(b, scheme))
            .With(MaterialDesign.SetCoreTokens);
    }

    private static Theme Apply(Theme theme)
    {
        return theme.With(MaterialDesign.SetCoreTokens);
    }
}
