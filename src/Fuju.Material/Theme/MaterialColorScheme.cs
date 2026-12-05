// The values transcribed here are from material-color-utilities, Copyright 2025 Google LLC, licensed
// under the Apache License 2.0.

using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// A deterministic Material 3 Expressive colour scheme generated from one seed colour with HCT, at a
/// contrast level, in light or dark mode.
/// </summary>
/// <remarks>
/// <para>
/// The generator is Material Color Utilities' <c>SchemeExpressive</c> at commit
/// <c>dd62982dfdefdfc9232ce8d76e122fb1c6d188ae</c>, explicitly at <c>SpecVersion.SPEC_2025</c> and
/// <c>Platform.PHONE</c>. The same seed, mode and contrast always give the same 48 ARGB role values:
/// the scheme is a pure function of them. This is the dynamic-colour counterpart of the static
/// <see cref="MaterialColors"/> presets; the static presets do not change when a dynamic scheme is
/// generated.
/// </para>
/// <para>
/// Contrast is the design system's level from -1 to 1: -1 is the lowest contrast, 0 the standard
/// design, 0.5 medium and 1 the highest. Values outside the range are clamped. The alpha of
/// <c>seed</c> is ignored; every returned role is opaque.
/// </para>
/// </remarks>
public sealed partial class MaterialColorScheme
{
    /// <summary>
    /// Generates the SPEC_2025, phone-platform Expressive scheme for a seed, a mode and a contrast level.
    /// </summary>
    /// <param name="seed">The seed colour; its alpha is ignored.</param>
    /// <param name="dark">Whether to generate the dark or the light scheme.</param>
    /// <param name="contrastLevel">The design contrast level from -1 to 1; 0 is the standard design.</param>
    public static MaterialColorScheme Expressive(Color seed, bool dark, double contrastLevel = 0) =>
        FromScheme(seed, dark, MaterialDynamicScheme.Expressive(ToArgb(seed), dark, contrastLevel));

    /// <summary>
    /// Generates the SPEC_2025, phone-platform TonalSpot scheme for a seed — Material You's own, the variant mcu recommends
    /// and the one that keeps a system colour looking like itself: the seed's hue in the primary and secondary palettes, a
    /// small turn for the tertiary, and a calm neutral.
    /// </summary>
    /// <param name="seed">The seed colour; its alpha is ignored.</param>
    /// <param name="dark">Whether to generate the dark or the light scheme.</param>
    /// <param name="contrastLevel">The design contrast level from -1 to 1; 0 is the standard design.</param>
    public static MaterialColorScheme TonalSpot(Color seed, bool dark, double contrastLevel = 0) =>
        FromScheme(seed, dark, MaterialDynamicScheme.TonalSpot(ToArgb(seed), dark, contrastLevel));

    private static MaterialColorScheme Baseline(Theme baseline, bool dark, Color?[] overrides)
    {
        var roles = new Color[(int)MaterialColorRole.Count];
        for (int i = 0; i < roles.Length; i++)
            roles[i] = overrides[i] ?? baseline.Get(s_roleTokens[i]);
        return new MaterialColorScheme(baseline.Get(MaterialColors.Primary), dark, 0, roles);
    }

    private static MaterialColorScheme FromScheme(Color seed, bool dark, MaterialDynamicScheme scheme)
    {
        var spec = new MaterialColorSpec2025();
        Color[] roles =
        [
            Colour(spec.Primary().GetArgb(scheme)),
            Colour(spec.OnPrimary().GetArgb(scheme)),
            Colour(spec.PrimaryContainer().GetArgb(scheme)),
            Colour(spec.OnPrimaryContainer().GetArgb(scheme)),
            Colour(spec.PrimaryFixed().GetArgb(scheme)),
            Colour(spec.PrimaryFixedDim().GetArgb(scheme)),
            Colour(spec.OnPrimaryFixed().GetArgb(scheme)),
            Colour(spec.OnPrimaryFixedVariant().GetArgb(scheme)),
            Colour(spec.Secondary().GetArgb(scheme)),
            Colour(spec.OnSecondary().GetArgb(scheme)),
            Colour(spec.SecondaryContainer().GetArgb(scheme)),
            Colour(spec.OnSecondaryContainer().GetArgb(scheme)),
            Colour(spec.SecondaryFixed().GetArgb(scheme)),
            Colour(spec.SecondaryFixedDim().GetArgb(scheme)),
            Colour(spec.OnSecondaryFixed().GetArgb(scheme)),
            Colour(spec.OnSecondaryFixedVariant().GetArgb(scheme)),
            Colour(spec.Tertiary().GetArgb(scheme)),
            Colour(spec.OnTertiary().GetArgb(scheme)),
            Colour(spec.TertiaryContainer().GetArgb(scheme)),
            Colour(spec.OnTertiaryContainer().GetArgb(scheme)),
            Colour(spec.TertiaryFixed().GetArgb(scheme)),
            Colour(spec.TertiaryFixedDim().GetArgb(scheme)),
            Colour(spec.OnTertiaryFixed().GetArgb(scheme)),
            Colour(spec.OnTertiaryFixedVariant().GetArgb(scheme)),
            Colour(spec.Error().GetArgb(scheme)),
            Colour(spec.OnError().GetArgb(scheme)),
            Colour(spec.ErrorContainer().GetArgb(scheme)),
            Colour(spec.OnErrorContainer().GetArgb(scheme)),
            Colour(spec.Background().GetArgb(scheme)),
            Colour(spec.OnBackground().GetArgb(scheme)),
            Colour(spec.Surface().GetArgb(scheme)),
            Colour(spec.OnSurface().GetArgb(scheme)),
            Colour(spec.SurfaceVariant().GetArgb(scheme)),
            Colour(spec.OnSurfaceVariant().GetArgb(scheme)),
            Colour(spec.SurfaceTint().GetArgb(scheme)),
            Colour(spec.InverseSurface().GetArgb(scheme)),
            Colour(spec.InverseOnSurface().GetArgb(scheme)),
            Colour(spec.InversePrimary().GetArgb(scheme)),
            Colour(spec.Outline().GetArgb(scheme)),
            Colour(spec.OutlineVariant().GetArgb(scheme)),
            Colour(spec.Scrim().GetArgb(scheme)),
            Colour(spec.SurfaceBright().GetArgb(scheme)),
            Colour(spec.SurfaceDim().GetArgb(scheme)),
            Colour(spec.SurfaceContainerLowest().GetArgb(scheme)),
            Colour(spec.SurfaceContainerLow().GetArgb(scheme)),
            Colour(spec.SurfaceContainer().GetArgb(scheme)),
            Colour(spec.SurfaceContainerHigh().GetArgb(scheme)),
            Colour(spec.SurfaceContainerHighest().GetArgb(scheme)),
        ];
        return new MaterialColorScheme(seed.WithAlpha(1), dark, scheme.ContrastLevel, roles);
    }

    private MaterialColorScheme(Color seed, bool isDark, double contrastLevel, Color[] roles)
    {
        Seed = seed;
        IsDark = isDark;
        ContrastLevel = contrastLevel;
        _roles = roles;
    }

    private static int ToArgb(Color color) =>
        MaterialColorMath.ArgbFromRgb(
            (int)MathF.Round(color.R * 255),
            (int)MathF.Round(color.G * 255),
            (int)MathF.Round(color.B * 255));

    private static Color Colour(int argb) =>
        Color.Rgba((byte)((argb >> 16) & 255), (byte)((argb >> 8) & 255), (byte)(argb & 255), (byte)((argb >> 24) & 255));
}
