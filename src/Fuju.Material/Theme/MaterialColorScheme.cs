// The values transcribed here are from material-color-utilities, Copyright 2025 Google LLC, licensed
// under the Apache License 2.0.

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
public sealed class MaterialColorScheme
{
    private MaterialColorScheme(
        Color seed, bool isDark, double contrastLevel, MaterialDynamicScheme scheme, MaterialColorSpec2025 spec)
    {
        Seed = seed;
        IsDark = isDark;
        ContrastLevel = contrastLevel;
        Primary = Colour(spec.Primary().GetArgb(scheme));
        OnPrimary = Colour(spec.OnPrimary().GetArgb(scheme));
        PrimaryContainer = Colour(spec.PrimaryContainer().GetArgb(scheme));
        OnPrimaryContainer = Colour(spec.OnPrimaryContainer().GetArgb(scheme));
        PrimaryFixed = Colour(spec.PrimaryFixed().GetArgb(scheme));
        PrimaryFixedDim = Colour(spec.PrimaryFixedDim().GetArgb(scheme));
        OnPrimaryFixed = Colour(spec.OnPrimaryFixed().GetArgb(scheme));
        OnPrimaryFixedVariant = Colour(spec.OnPrimaryFixedVariant().GetArgb(scheme));
        Secondary = Colour(spec.Secondary().GetArgb(scheme));
        OnSecondary = Colour(spec.OnSecondary().GetArgb(scheme));
        SecondaryContainer = Colour(spec.SecondaryContainer().GetArgb(scheme));
        OnSecondaryContainer = Colour(spec.OnSecondaryContainer().GetArgb(scheme));
        SecondaryFixed = Colour(spec.SecondaryFixed().GetArgb(scheme));
        SecondaryFixedDim = Colour(spec.SecondaryFixedDim().GetArgb(scheme));
        OnSecondaryFixed = Colour(spec.OnSecondaryFixed().GetArgb(scheme));
        OnSecondaryFixedVariant = Colour(spec.OnSecondaryFixedVariant().GetArgb(scheme));
        Tertiary = Colour(spec.Tertiary().GetArgb(scheme));
        OnTertiary = Colour(spec.OnTertiary().GetArgb(scheme));
        TertiaryContainer = Colour(spec.TertiaryContainer().GetArgb(scheme));
        OnTertiaryContainer = Colour(spec.OnTertiaryContainer().GetArgb(scheme));
        TertiaryFixed = Colour(spec.TertiaryFixed().GetArgb(scheme));
        TertiaryFixedDim = Colour(spec.TertiaryFixedDim().GetArgb(scheme));
        OnTertiaryFixed = Colour(spec.OnTertiaryFixed().GetArgb(scheme));
        OnTertiaryFixedVariant = Colour(spec.OnTertiaryFixedVariant().GetArgb(scheme));
        Error = Colour(spec.Error().GetArgb(scheme));
        OnError = Colour(spec.OnError().GetArgb(scheme));
        ErrorContainer = Colour(spec.ErrorContainer().GetArgb(scheme));
        OnErrorContainer = Colour(spec.OnErrorContainer().GetArgb(scheme));
        Background = Colour(spec.Background().GetArgb(scheme));
        OnBackground = Colour(spec.OnBackground().GetArgb(scheme));
        Surface = Colour(spec.Surface().GetArgb(scheme));
        OnSurface = Colour(spec.OnSurface().GetArgb(scheme));
        SurfaceVariant = Colour(spec.SurfaceVariant().GetArgb(scheme));
        OnSurfaceVariant = Colour(spec.OnSurfaceVariant().GetArgb(scheme));
        SurfaceTint = Colour(spec.SurfaceTint().GetArgb(scheme));
        InverseSurface = Colour(spec.InverseSurface().GetArgb(scheme));
        InverseOnSurface = Colour(spec.InverseOnSurface().GetArgb(scheme));
        InversePrimary = Colour(spec.InversePrimary().GetArgb(scheme));
        Outline = Colour(spec.Outline().GetArgb(scheme));
        OutlineVariant = Colour(spec.OutlineVariant().GetArgb(scheme));
        Scrim = Colour(spec.Scrim().GetArgb(scheme));
        SurfaceBright = Colour(spec.SurfaceBright().GetArgb(scheme));
        SurfaceDim = Colour(spec.SurfaceDim().GetArgb(scheme));
        SurfaceContainerLowest = Colour(spec.SurfaceContainerLowest().GetArgb(scheme));
        SurfaceContainerLow = Colour(spec.SurfaceContainerLow().GetArgb(scheme));
        SurfaceContainer = Colour(spec.SurfaceContainer().GetArgb(scheme));
        SurfaceContainerHigh = Colour(spec.SurfaceContainerHigh().GetArgb(scheme));
        SurfaceContainerHighest = Colour(spec.SurfaceContainerHighest().GetArgb(scheme));
    }

    /// <summary>The seed colour the scheme was generated from, opaque.</summary>
    public Color Seed { get; }

    /// <summary>Whether the scheme is the dark or the light one.</summary>
    public bool IsDark { get; }

    /// <summary>The contrast level, from -1 (lowest) to 1 (highest); 0 is the standard design.</summary>
    public double ContrastLevel { get; }

    /// <summary>The primary role.</summary>
    public Color Primary { get; }

    /// <summary>Text and icons on <see cref="Primary"/>.</summary>
    public Color OnPrimary { get; }

    /// <summary>A quieter primary fill.</summary>
    public Color PrimaryContainer { get; }

    /// <summary>Text and icons on <see cref="PrimaryContainer"/>.</summary>
    public Color OnPrimaryContainer { get; }

    /// <summary>The fixed primary role.</summary>
    public Color PrimaryFixed { get; }

    /// <summary>The dimmer fixed primary role.</summary>
    public Color PrimaryFixedDim { get; }

    /// <summary>Text on <see cref="PrimaryFixed"/>.</summary>
    public Color OnPrimaryFixed { get; }

    /// <summary>Text of the lighter emphasis on <see cref="PrimaryFixed"/>.</summary>
    public Color OnPrimaryFixedVariant { get; }

    /// <summary>The secondary role.</summary>
    public Color Secondary { get; }

    /// <summary>Text and icons on <see cref="Secondary"/>.</summary>
    public Color OnSecondary { get; }

    /// <summary>A quieter secondary fill.</summary>
    public Color SecondaryContainer { get; }

    /// <summary>Text and icons on <see cref="SecondaryContainer"/>.</summary>
    public Color OnSecondaryContainer { get; }

    /// <summary>The fixed secondary role.</summary>
    public Color SecondaryFixed { get; }

    /// <summary>The dimmer fixed secondary role.</summary>
    public Color SecondaryFixedDim { get; }

    /// <summary>Text on <see cref="SecondaryFixed"/>.</summary>
    public Color OnSecondaryFixed { get; }

    /// <summary>Text of the lighter emphasis on <see cref="SecondaryFixed"/>.</summary>
    public Color OnSecondaryFixedVariant { get; }

    /// <summary>The tertiary role.</summary>
    public Color Tertiary { get; }

    /// <summary>Text and icons on <see cref="Tertiary"/>.</summary>
    public Color OnTertiary { get; }

    /// <summary>A quieter tertiary fill.</summary>
    public Color TertiaryContainer { get; }

    /// <summary>Text and icons on <see cref="TertiaryContainer"/>.</summary>
    public Color OnTertiaryContainer { get; }

    /// <summary>The fixed tertiary role.</summary>
    public Color TertiaryFixed { get; }

    /// <summary>The dimmer fixed tertiary role.</summary>
    public Color TertiaryFixedDim { get; }

    /// <summary>Text on <see cref="TertiaryFixed"/>.</summary>
    public Color OnTertiaryFixed { get; }

    /// <summary>Text of the lighter emphasis on <see cref="TertiaryFixed"/>.</summary>
    public Color OnTertiaryFixedVariant { get; }

    /// <summary>The error role.</summary>
    public Color Error { get; }

    /// <summary>Text and icons on <see cref="Error"/>.</summary>
    public Color OnError { get; }

    /// <summary>A quieter error fill.</summary>
    public Color ErrorContainer { get; }

    /// <summary>Text and icons on <see cref="ErrorContainer"/>.</summary>
    public Color OnErrorContainer { get; }

    /// <summary>The background role.</summary>
    public Color Background { get; }

    /// <summary>Text and icons on <see cref="Background"/>.</summary>
    public Color OnBackground { get; }

    /// <summary>The surface role.</summary>
    public Color Surface { get; }

    /// <summary>Text and icons on <see cref="Surface"/>.</summary>
    public Color OnSurface { get; }

    /// <summary>The surface-variant role.</summary>
    public Color SurfaceVariant { get; }

    /// <summary>Text and icons on <see cref="SurfaceVariant"/>.</summary>
    public Color OnSurfaceVariant { get; }

    /// <summary>The surface tint.</summary>
    public Color SurfaceTint { get; }

    /// <summary>The inverse surface.</summary>
    public Color InverseSurface { get; }

    /// <summary>Text and icons on <see cref="InverseSurface"/>.</summary>
    public Color InverseOnSurface { get; }

    /// <summary>The primary role against <see cref="InverseSurface"/>.</summary>
    public Color InversePrimary { get; }

    /// <summary>The outline role.</summary>
    public Color Outline { get; }

    /// <summary>The weaker outline role.</summary>
    public Color OutlineVariant { get; }

    /// <summary>The scrim role.</summary>
    public Color Scrim { get; }

    /// <summary>The brightest surface role.</summary>
    public Color SurfaceBright { get; }

    /// <summary>The dimmest surface role.</summary>
    public Color SurfaceDim { get; }

    /// <summary>The lowest surface container.</summary>
    public Color SurfaceContainerLowest { get; }

    /// <summary>A low surface container.</summary>
    public Color SurfaceContainerLow { get; }

    /// <summary>The default surface container.</summary>
    public Color SurfaceContainer { get; }

    /// <summary>A high surface container.</summary>
    public Color SurfaceContainerHigh { get; }

    /// <summary>The highest surface container.</summary>
    public Color SurfaceContainerHighest { get; }

    /// <summary>
    /// Generates the SPEC_2025, phone-platform Expressive scheme for a seed, a mode and a contrast level.
    /// </summary>
    /// <param name="seed">The seed colour; its alpha is ignored.</param>
    /// <param name="dark">Whether to generate the dark or the light scheme.</param>
    /// <param name="contrastLevel">The design contrast level from -1 to 1; 0 is the standard design.</param>
    public static MaterialColorScheme Expressive(Color seed, bool dark, double contrastLevel = 0)
    {
        var scheme = MaterialDynamicScheme.Expressive(ToArgb(seed), dark, contrastLevel);
        return new MaterialColorScheme(seed.WithAlpha(1), dark, scheme.ContrastLevel, scheme, new MaterialColorSpec2025());
    }

    private static int ToArgb(Color color) =>
        MaterialColorMath.ArgbFromRgb(
            (int)MathF.Round(color.R * 255),
            (int)MathF.Round(color.G * 255),
            (int)MathF.Round(color.B * 255));

    private static Color Colour(int argb) =>
        Color.Rgba((byte)((argb >> 16) & 255), (byte)((argb >> 8) & 255), (byte)(argb & 255), (byte)((argb >> 24) & 255));
}
