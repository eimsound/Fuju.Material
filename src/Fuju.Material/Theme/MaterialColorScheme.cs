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
    /// A scheme whose roles are the baseline light ones, with any role replaced, from Compose's <c>lightColorScheme</c>:
    /// every parameter is optional and defaults to the baseline.
    /// </summary>
    /// <param name="primary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="primaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="primaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="primaryFixedDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimaryFixedVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondaryFixedDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondaryFixedVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiaryFixedDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiaryFixedVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="error">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onError">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="errorContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onErrorContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="background">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onBackground">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSurface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSurfaceVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceTint">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="inverseSurface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="inverseOnSurface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="inversePrimary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="outline">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="outlineVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="scrim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceBright">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerLowest">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerLow">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerHigh">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerHighest">The role to replace, or <see langword="null"/> for the baseline one.</param>
    public static MaterialColorScheme Light(
        Color? primary = null,
        Color? onPrimary = null,
        Color? primaryContainer = null,
        Color? onPrimaryContainer = null,
        Color? primaryFixed = null,
        Color? primaryFixedDim = null,
        Color? onPrimaryFixed = null,
        Color? onPrimaryFixedVariant = null,
        Color? secondary = null,
        Color? onSecondary = null,
        Color? secondaryContainer = null,
        Color? onSecondaryContainer = null,
        Color? secondaryFixed = null,
        Color? secondaryFixedDim = null,
        Color? onSecondaryFixed = null,
        Color? onSecondaryFixedVariant = null,
        Color? tertiary = null,
        Color? onTertiary = null,
        Color? tertiaryContainer = null,
        Color? onTertiaryContainer = null,
        Color? tertiaryFixed = null,
        Color? tertiaryFixedDim = null,
        Color? onTertiaryFixed = null,
        Color? onTertiaryFixedVariant = null,
        Color? error = null,
        Color? onError = null,
        Color? errorContainer = null,
        Color? onErrorContainer = null,
        Color? background = null,
        Color? onBackground = null,
        Color? surface = null,
        Color? onSurface = null,
        Color? surfaceVariant = null,
        Color? onSurfaceVariant = null,
        Color? surfaceTint = null,
        Color? inverseSurface = null,
        Color? inverseOnSurface = null,
        Color? inversePrimary = null,
        Color? outline = null,
        Color? outlineVariant = null,
        Color? scrim = null,
        Color? surfaceBright = null,
        Color? surfaceDim = null,
        Color? surfaceContainerLowest = null,
        Color? surfaceContainerLow = null,
        Color? surfaceContainer = null,
        Color? surfaceContainerHigh = null,
        Color? surfaceContainerHighest = null)
    {
        Fuju.Theming.Theme baseline = MaterialTheme.Light;
        return new MaterialColorScheme(
            baseline.Get(MaterialColors.Primary),
            false,
            0,
            [
                primary ?? baseline.Get(MaterialColors.Primary),
                onPrimary ?? baseline.Get(MaterialColors.OnPrimary),
                primaryContainer ?? baseline.Get(MaterialColors.PrimaryContainer),
                onPrimaryContainer ?? baseline.Get(MaterialColors.OnPrimaryContainer),
                primaryFixed ?? baseline.Get(MaterialColors.PrimaryFixed),
                primaryFixedDim ?? baseline.Get(MaterialColors.PrimaryFixedDim),
                onPrimaryFixed ?? baseline.Get(MaterialColors.OnPrimaryFixed),
                onPrimaryFixedVariant ?? baseline.Get(MaterialColors.OnPrimaryFixedVariant),
                secondary ?? baseline.Get(MaterialColors.Secondary),
                onSecondary ?? baseline.Get(MaterialColors.OnSecondary),
                secondaryContainer ?? baseline.Get(MaterialColors.SecondaryContainer),
                onSecondaryContainer ?? baseline.Get(MaterialColors.OnSecondaryContainer),
                secondaryFixed ?? baseline.Get(MaterialColors.SecondaryFixed),
                secondaryFixedDim ?? baseline.Get(MaterialColors.SecondaryFixedDim),
                onSecondaryFixed ?? baseline.Get(MaterialColors.OnSecondaryFixed),
                onSecondaryFixedVariant ?? baseline.Get(MaterialColors.OnSecondaryFixedVariant),
                tertiary ?? baseline.Get(MaterialColors.Tertiary),
                onTertiary ?? baseline.Get(MaterialColors.OnTertiary),
                tertiaryContainer ?? baseline.Get(MaterialColors.TertiaryContainer),
                onTertiaryContainer ?? baseline.Get(MaterialColors.OnTertiaryContainer),
                tertiaryFixed ?? baseline.Get(MaterialColors.TertiaryFixed),
                tertiaryFixedDim ?? baseline.Get(MaterialColors.TertiaryFixedDim),
                onTertiaryFixed ?? baseline.Get(MaterialColors.OnTertiaryFixed),
                onTertiaryFixedVariant ?? baseline.Get(MaterialColors.OnTertiaryFixedVariant),
                error ?? baseline.Get(MaterialColors.Error),
                onError ?? baseline.Get(MaterialColors.OnError),
                errorContainer ?? baseline.Get(MaterialColors.ErrorContainer),
                onErrorContainer ?? baseline.Get(MaterialColors.OnErrorContainer),
                background ?? baseline.Get(MaterialColors.Background),
                onBackground ?? baseline.Get(MaterialColors.OnBackground),
                surface ?? baseline.Get(MaterialColors.Surface),
                onSurface ?? baseline.Get(MaterialColors.OnSurface),
                surfaceVariant ?? baseline.Get(MaterialColors.SurfaceVariant),
                onSurfaceVariant ?? baseline.Get(MaterialColors.OnSurfaceVariant),
                surfaceTint ?? baseline.Get(MaterialColors.SurfaceTint),
                inverseSurface ?? baseline.Get(MaterialColors.InverseSurface),
                inverseOnSurface ?? baseline.Get(MaterialColors.InverseOnSurface),
                inversePrimary ?? baseline.Get(MaterialColors.InversePrimary),
                outline ?? baseline.Get(MaterialColors.Outline),
                outlineVariant ?? baseline.Get(MaterialColors.OutlineVariant),
                scrim ?? baseline.Get(MaterialColors.Scrim),
                surfaceBright ?? baseline.Get(MaterialColors.SurfaceBright),
                surfaceDim ?? baseline.Get(MaterialColors.SurfaceDim),
                surfaceContainerLowest ?? baseline.Get(MaterialColors.SurfaceContainerLowest),
                surfaceContainerLow ?? baseline.Get(MaterialColors.SurfaceContainerLow),
                surfaceContainer ?? baseline.Get(MaterialColors.SurfaceContainer),
                surfaceContainerHigh ?? baseline.Get(MaterialColors.SurfaceContainerHigh),
                surfaceContainerHighest ?? baseline.Get(MaterialColors.SurfaceContainerHighest),
            ]);
    }

    /// <summary>The baseline dark scheme, with any role replaced, from Compose's <c>darkColorScheme</c>.</summary>
    /// <param name="primary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="primaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="primaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="primaryFixedDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onPrimaryFixedVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="secondaryFixedDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSecondaryFixedVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiaryContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="tertiaryFixedDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiaryFixed">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onTertiaryFixedVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="error">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onError">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="errorContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onErrorContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="background">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onBackground">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSurface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="onSurfaceVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceTint">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="inverseSurface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="inverseOnSurface">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="inversePrimary">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="outline">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="outlineVariant">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="scrim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceBright">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceDim">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerLowest">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerLow">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainer">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerHigh">The role to replace, or <see langword="null"/> for the baseline one.</param>
    /// <param name="surfaceContainerHighest">The role to replace, or <see langword="null"/> for the baseline one.</param>
    public static MaterialColorScheme Dark(
        Color? primary = null,
        Color? onPrimary = null,
        Color? primaryContainer = null,
        Color? onPrimaryContainer = null,
        Color? primaryFixed = null,
        Color? primaryFixedDim = null,
        Color? onPrimaryFixed = null,
        Color? onPrimaryFixedVariant = null,
        Color? secondary = null,
        Color? onSecondary = null,
        Color? secondaryContainer = null,
        Color? onSecondaryContainer = null,
        Color? secondaryFixed = null,
        Color? secondaryFixedDim = null,
        Color? onSecondaryFixed = null,
        Color? onSecondaryFixedVariant = null,
        Color? tertiary = null,
        Color? onTertiary = null,
        Color? tertiaryContainer = null,
        Color? onTertiaryContainer = null,
        Color? tertiaryFixed = null,
        Color? tertiaryFixedDim = null,
        Color? onTertiaryFixed = null,
        Color? onTertiaryFixedVariant = null,
        Color? error = null,
        Color? onError = null,
        Color? errorContainer = null,
        Color? onErrorContainer = null,
        Color? background = null,
        Color? onBackground = null,
        Color? surface = null,
        Color? onSurface = null,
        Color? surfaceVariant = null,
        Color? onSurfaceVariant = null,
        Color? surfaceTint = null,
        Color? inverseSurface = null,
        Color? inverseOnSurface = null,
        Color? inversePrimary = null,
        Color? outline = null,
        Color? outlineVariant = null,
        Color? scrim = null,
        Color? surfaceBright = null,
        Color? surfaceDim = null,
        Color? surfaceContainerLowest = null,
        Color? surfaceContainerLow = null,
        Color? surfaceContainer = null,
        Color? surfaceContainerHigh = null,
        Color? surfaceContainerHighest = null)
    {
        Fuju.Theming.Theme baseline = MaterialTheme.Dark;
        return new MaterialColorScheme(
            baseline.Get(MaterialColors.Primary),
            true,
            0,
            [
                primary ?? baseline.Get(MaterialColors.Primary),
                onPrimary ?? baseline.Get(MaterialColors.OnPrimary),
                primaryContainer ?? baseline.Get(MaterialColors.PrimaryContainer),
                onPrimaryContainer ?? baseline.Get(MaterialColors.OnPrimaryContainer),
                primaryFixed ?? baseline.Get(MaterialColors.PrimaryFixed),
                primaryFixedDim ?? baseline.Get(MaterialColors.PrimaryFixedDim),
                onPrimaryFixed ?? baseline.Get(MaterialColors.OnPrimaryFixed),
                onPrimaryFixedVariant ?? baseline.Get(MaterialColors.OnPrimaryFixedVariant),
                secondary ?? baseline.Get(MaterialColors.Secondary),
                onSecondary ?? baseline.Get(MaterialColors.OnSecondary),
                secondaryContainer ?? baseline.Get(MaterialColors.SecondaryContainer),
                onSecondaryContainer ?? baseline.Get(MaterialColors.OnSecondaryContainer),
                secondaryFixed ?? baseline.Get(MaterialColors.SecondaryFixed),
                secondaryFixedDim ?? baseline.Get(MaterialColors.SecondaryFixedDim),
                onSecondaryFixed ?? baseline.Get(MaterialColors.OnSecondaryFixed),
                onSecondaryFixedVariant ?? baseline.Get(MaterialColors.OnSecondaryFixedVariant),
                tertiary ?? baseline.Get(MaterialColors.Tertiary),
                onTertiary ?? baseline.Get(MaterialColors.OnTertiary),
                tertiaryContainer ?? baseline.Get(MaterialColors.TertiaryContainer),
                onTertiaryContainer ?? baseline.Get(MaterialColors.OnTertiaryContainer),
                tertiaryFixed ?? baseline.Get(MaterialColors.TertiaryFixed),
                tertiaryFixedDim ?? baseline.Get(MaterialColors.TertiaryFixedDim),
                onTertiaryFixed ?? baseline.Get(MaterialColors.OnTertiaryFixed),
                onTertiaryFixedVariant ?? baseline.Get(MaterialColors.OnTertiaryFixedVariant),
                error ?? baseline.Get(MaterialColors.Error),
                onError ?? baseline.Get(MaterialColors.OnError),
                errorContainer ?? baseline.Get(MaterialColors.ErrorContainer),
                onErrorContainer ?? baseline.Get(MaterialColors.OnErrorContainer),
                background ?? baseline.Get(MaterialColors.Background),
                onBackground ?? baseline.Get(MaterialColors.OnBackground),
                surface ?? baseline.Get(MaterialColors.Surface),
                onSurface ?? baseline.Get(MaterialColors.OnSurface),
                surfaceVariant ?? baseline.Get(MaterialColors.SurfaceVariant),
                onSurfaceVariant ?? baseline.Get(MaterialColors.OnSurfaceVariant),
                surfaceTint ?? baseline.Get(MaterialColors.SurfaceTint),
                inverseSurface ?? baseline.Get(MaterialColors.InverseSurface),
                inverseOnSurface ?? baseline.Get(MaterialColors.InverseOnSurface),
                inversePrimary ?? baseline.Get(MaterialColors.InversePrimary),
                outline ?? baseline.Get(MaterialColors.Outline),
                outlineVariant ?? baseline.Get(MaterialColors.OutlineVariant),
                scrim ?? baseline.Get(MaterialColors.Scrim),
                surfaceBright ?? baseline.Get(MaterialColors.SurfaceBright),
                surfaceDim ?? baseline.Get(MaterialColors.SurfaceDim),
                surfaceContainerLowest ?? baseline.Get(MaterialColors.SurfaceContainerLowest),
                surfaceContainerLow ?? baseline.Get(MaterialColors.SurfaceContainerLow),
                surfaceContainer ?? baseline.Get(MaterialColors.SurfaceContainer),
                surfaceContainerHigh ?? baseline.Get(MaterialColors.SurfaceContainerHigh),
                surfaceContainerHighest ?? baseline.Get(MaterialColors.SurfaceContainerHighest),
            ]);
    }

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

    private static MaterialColorScheme FromScheme(Color seed, bool dark, MaterialDynamicScheme scheme) =>
        new(seed.WithAlpha(1), dark, scheme.ContrastLevel, scheme, new MaterialColorSpec2025());

    private static int ToArgb(Color color) =>
        MaterialColorMath.ArgbFromRgb(
            (int)MathF.Round(color.R * 255),
            (int)MathF.Round(color.G * 255),
            (int)MathF.Round(color.B * 255));

    private MaterialColorScheme(Color seed, bool isDark, double contrastLevel, Color[] roles)
    {
        Seed = seed;
        IsDark = isDark;
        ContrastLevel = contrastLevel;
        (Primary, OnPrimary, PrimaryContainer, OnPrimaryContainer, PrimaryFixed, PrimaryFixedDim, OnPrimaryFixed,
            OnPrimaryFixedVariant, Secondary, OnSecondary, SecondaryContainer, OnSecondaryContainer, SecondaryFixed,
            SecondaryFixedDim, OnSecondaryFixed, OnSecondaryFixedVariant, Tertiary, OnTertiary, TertiaryContainer,
            OnTertiaryContainer, TertiaryFixed, TertiaryFixedDim, OnTertiaryFixed, OnTertiaryFixedVariant, Error, OnError,
            ErrorContainer, OnErrorContainer, Background, OnBackground, Surface, OnSurface, SurfaceVariant,
            OnSurfaceVariant, SurfaceTint, InverseSurface, InverseOnSurface, InversePrimary, Outline, OutlineVariant, Scrim,
            SurfaceBright, SurfaceDim, SurfaceContainerLowest, SurfaceContainerLow, SurfaceContainer, SurfaceContainerHigh,
            SurfaceContainerHighest) = (roles[0], roles[1], roles[2], roles[3], roles[4], roles[5], roles[6], roles[7],
            roles[8], roles[9], roles[10], roles[11], roles[12], roles[13], roles[14], roles[15], roles[16], roles[17],
            roles[18], roles[19], roles[20], roles[21], roles[22], roles[23], roles[24], roles[25], roles[26], roles[27],
            roles[28], roles[29], roles[30], roles[31], roles[32], roles[33], roles[34], roles[35], roles[36], roles[37],
            roles[38], roles[39], roles[40], roles[41], roles[42], roles[43], roles[44], roles[45], roles[46], roles[47]);
    }

    private static Color Colour(int argb) =>
        Color.Rgba((byte)((argb >> 16) & 255), (byte)((argb >> 8) & 255), (byte)(argb & 255), (byte)((argb >> 24) & 255));
}
