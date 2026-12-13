using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The baseline light and dark schemes, built from the role table with any role replaced.</summary>
public sealed partial class MaterialColorScheme
{
    /// <summary>The role tokens a baseline theme resolves, in <see cref="MaterialColorRole"/> order.</summary>
    private static readonly ColorToken[] s_roleTokens =
    [
        MaterialColors.Primary, MaterialColors.OnPrimary,
        MaterialColors.PrimaryContainer, MaterialColors.OnPrimaryContainer,
        MaterialColors.PrimaryFixed, MaterialColors.PrimaryFixedDim,
        MaterialColors.OnPrimaryFixed, MaterialColors.OnPrimaryFixedVariant,
        MaterialColors.Secondary, MaterialColors.OnSecondary,
        MaterialColors.SecondaryContainer, MaterialColors.OnSecondaryContainer,
        MaterialColors.SecondaryFixed, MaterialColors.SecondaryFixedDim,
        MaterialColors.OnSecondaryFixed, MaterialColors.OnSecondaryFixedVariant,
        MaterialColors.Tertiary, MaterialColors.OnTertiary,
        MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer,
        MaterialColors.TertiaryFixed, MaterialColors.TertiaryFixedDim,
        MaterialColors.OnTertiaryFixed, MaterialColors.OnTertiaryFixedVariant,
        MaterialColors.Error, MaterialColors.OnError,
        MaterialColors.ErrorContainer, MaterialColors.OnErrorContainer,
        MaterialColors.Background, MaterialColors.OnBackground,
        MaterialColors.Surface, MaterialColors.OnSurface,
        MaterialColors.SurfaceVariant, MaterialColors.OnSurfaceVariant,
        MaterialColors.SurfaceTint, MaterialColors.InverseSurface,
        MaterialColors.InverseOnSurface, MaterialColors.InversePrimary,
        MaterialColors.Outline, MaterialColors.OutlineVariant,
        MaterialColors.Scrim, MaterialColors.SurfaceBright,
        MaterialColors.SurfaceDim, MaterialColors.SurfaceContainerLowest,
        MaterialColors.SurfaceContainerLow, MaterialColors.SurfaceContainer,
        MaterialColors.SurfaceContainerHigh, MaterialColors.SurfaceContainerHighest,
    ];

    private readonly Color[] _roles;

    private Color Role(MaterialColorRole role) => _roles[(int)role];

    /// <summary>The seed colour the scheme was generated from, opaque.</summary>
    public Color Seed { get; }

    /// <summary>Whether the scheme is the dark or the light one.</summary>
    public bool IsDark { get; }

    /// <summary>The contrast level, from -1 (lowest) to 1 (highest); 0 is the standard design.</summary>
    public double ContrastLevel { get; }

    /// <summary>The primary role.</summary>
    public Color Primary => Role(MaterialColorRole.Primary);

    /// <summary>Text and icons on <see cref="Primary"/>.</summary>
    public Color OnPrimary => Role(MaterialColorRole.OnPrimary);

    /// <summary>A quieter primary fill.</summary>
    public Color PrimaryContainer => Role(MaterialColorRole.PrimaryContainer);

    /// <summary>Text and icons on <see cref="PrimaryContainer"/>.</summary>
    public Color OnPrimaryContainer => Role(MaterialColorRole.OnPrimaryContainer);

    /// <summary>The fixed primary role.</summary>
    public Color PrimaryFixed => Role(MaterialColorRole.PrimaryFixed);

    /// <summary>The dimmer fixed primary role.</summary>
    public Color PrimaryFixedDim => Role(MaterialColorRole.PrimaryFixedDim);

    /// <summary>Text on <see cref="PrimaryFixed"/>.</summary>
    public Color OnPrimaryFixed => Role(MaterialColorRole.OnPrimaryFixed);

    /// <summary>Text of the lighter emphasis on <see cref="PrimaryFixed"/>.</summary>
    public Color OnPrimaryFixedVariant => Role(MaterialColorRole.OnPrimaryFixedVariant);

    /// <summary>The secondary role.</summary>
    public Color Secondary => Role(MaterialColorRole.Secondary);

    /// <summary>Text and icons on <see cref="Secondary"/>.</summary>
    public Color OnSecondary => Role(MaterialColorRole.OnSecondary);

    /// <summary>A quieter secondary fill.</summary>
    public Color SecondaryContainer => Role(MaterialColorRole.SecondaryContainer);

    /// <summary>Text and icons on <see cref="SecondaryContainer"/>.</summary>
    public Color OnSecondaryContainer => Role(MaterialColorRole.OnSecondaryContainer);

    /// <summary>The fixed secondary role.</summary>
    public Color SecondaryFixed => Role(MaterialColorRole.SecondaryFixed);

    /// <summary>The dimmer fixed secondary role.</summary>
    public Color SecondaryFixedDim => Role(MaterialColorRole.SecondaryFixedDim);

    /// <summary>Text on <see cref="SecondaryFixed"/>.</summary>
    public Color OnSecondaryFixed => Role(MaterialColorRole.OnSecondaryFixed);

    /// <summary>Text of the lighter emphasis on <see cref="SecondaryFixed"/>.</summary>
    public Color OnSecondaryFixedVariant => Role(MaterialColorRole.OnSecondaryFixedVariant);

    /// <summary>The tertiary role.</summary>
    public Color Tertiary => Role(MaterialColorRole.Tertiary);

    /// <summary>Text and icons on <see cref="Tertiary"/>.</summary>
    public Color OnTertiary => Role(MaterialColorRole.OnTertiary);

    /// <summary>A quieter tertiary fill.</summary>
    public Color TertiaryContainer => Role(MaterialColorRole.TertiaryContainer);

    /// <summary>Text and icons on <see cref="TertiaryContainer"/>.</summary>
    public Color OnTertiaryContainer => Role(MaterialColorRole.OnTertiaryContainer);

    /// <summary>The fixed tertiary role.</summary>
    public Color TertiaryFixed => Role(MaterialColorRole.TertiaryFixed);

    /// <summary>The dimmer fixed tertiary role.</summary>
    public Color TertiaryFixedDim => Role(MaterialColorRole.TertiaryFixedDim);

    /// <summary>Text on <see cref="TertiaryFixed"/>.</summary>
    public Color OnTertiaryFixed => Role(MaterialColorRole.OnTertiaryFixed);

    /// <summary>Text of the lighter emphasis on <see cref="TertiaryFixed"/>.</summary>
    public Color OnTertiaryFixedVariant => Role(MaterialColorRole.OnTertiaryFixedVariant);

    /// <summary>The error role.</summary>
    public Color Error => Role(MaterialColorRole.Error);

    /// <summary>Text and icons on <see cref="Error"/>.</summary>
    public Color OnError => Role(MaterialColorRole.OnError);

    /// <summary>A quieter error fill.</summary>
    public Color ErrorContainer => Role(MaterialColorRole.ErrorContainer);

    /// <summary>Text and icons on <see cref="ErrorContainer"/>.</summary>
    public Color OnErrorContainer => Role(MaterialColorRole.OnErrorContainer);

    /// <summary>The background role.</summary>
    public Color Background => Role(MaterialColorRole.Background);

    /// <summary>Text and icons on <see cref="Background"/>.</summary>
    public Color OnBackground => Role(MaterialColorRole.OnBackground);

    /// <summary>The surface role.</summary>
    public Color Surface => Role(MaterialColorRole.Surface);

    /// <summary>Text and icons on <see cref="Surface"/>.</summary>
    public Color OnSurface => Role(MaterialColorRole.OnSurface);

    /// <summary>The surface-variant role.</summary>
    public Color SurfaceVariant => Role(MaterialColorRole.SurfaceVariant);

    /// <summary>Text and icons on <see cref="SurfaceVariant"/>.</summary>
    public Color OnSurfaceVariant => Role(MaterialColorRole.OnSurfaceVariant);

    /// <summary>The surface tint.</summary>
    public Color SurfaceTint => Role(MaterialColorRole.SurfaceTint);

    /// <summary>The inverse surface.</summary>
    public Color InverseSurface => Role(MaterialColorRole.InverseSurface);

    /// <summary>Text and icons on <see cref="InverseSurface"/>.</summary>
    public Color InverseOnSurface => Role(MaterialColorRole.InverseOnSurface);

    /// <summary>The primary role against <see cref="InverseSurface"/>.</summary>
    public Color InversePrimary => Role(MaterialColorRole.InversePrimary);

    /// <summary>The outline role.</summary>
    public Color Outline => Role(MaterialColorRole.Outline);

    /// <summary>The weaker outline role.</summary>
    public Color OutlineVariant => Role(MaterialColorRole.OutlineVariant);

    /// <summary>The scrim role.</summary>
    public Color Scrim => Role(MaterialColorRole.Scrim);

    /// <summary>The brightest surface role.</summary>
    public Color SurfaceBright => Role(MaterialColorRole.SurfaceBright);

    /// <summary>The dimmest surface role.</summary>
    public Color SurfaceDim => Role(MaterialColorRole.SurfaceDim);

    /// <summary>The lowest surface container.</summary>
    public Color SurfaceContainerLowest => Role(MaterialColorRole.SurfaceContainerLowest);

    /// <summary>A low surface container.</summary>
    public Color SurfaceContainerLow => Role(MaterialColorRole.SurfaceContainerLow);

    /// <summary>The default surface container.</summary>
    public Color SurfaceContainer => Role(MaterialColorRole.SurfaceContainer);

    /// <summary>A high surface container.</summary>
    public Color SurfaceContainerHigh => Role(MaterialColorRole.SurfaceContainerHigh);

    /// <summary>The highest surface container.</summary>
    public Color SurfaceContainerHighest => Role(MaterialColorRole.SurfaceContainerHighest);

    /// <summary>
    /// A scheme whose roles are <see cref="MaterialTheme.Light"/>'s, with any role replaced, as Compose's
    /// <c>lightColorScheme</c> takes its roles.
    /// </summary>
    /// <remarks>
    /// Each parameter replaces the role of the same name; <see langword="null"/> keeps the default role, except that the
    /// surface tint follows <paramref name="primary"/> as <c>lightColorScheme</c>'s <c>surfaceTint = primary</c> does.
    /// The defaults are <c>expressiveLightColorScheme</c>'s, whose four on-container roles are tone 30 where
    /// <c>lightColorScheme</c>'s own are tone 10.
    /// </remarks>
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
        Color? surfaceContainerHighest = null) =>
        Baseline(MaterialTheme.Light, false,
        [
            primary, onPrimary, primaryContainer, onPrimaryContainer,
            primaryFixed, primaryFixedDim, onPrimaryFixed, onPrimaryFixedVariant,
            secondary, onSecondary, secondaryContainer, onSecondaryContainer,
            secondaryFixed, secondaryFixedDim, onSecondaryFixed, onSecondaryFixedVariant,
            tertiary, onTertiary, tertiaryContainer, onTertiaryContainer,
            tertiaryFixed, tertiaryFixedDim, onTertiaryFixed, onTertiaryFixedVariant,
            error, onError, errorContainer, onErrorContainer,
            background, onBackground, surface, onSurface,
            // Source: ColorScheme.kt, lightColorScheme and darkColorScheme: `surfaceTint: Color = primary`.
            surfaceVariant, onSurfaceVariant, surfaceTint ?? primary, inverseSurface,
            inverseOnSurface, inversePrimary, outline, outlineVariant,
            scrim, surfaceBright, surfaceDim, surfaceContainerLowest,
            surfaceContainerLow, surfaceContainer, surfaceContainerHigh, surfaceContainerHighest,
        ]);

    /// <summary>The baseline dark scheme, with any role replaced, from Compose's <c>darkColorScheme</c>.</summary>
    /// <remarks>
    /// Each parameter replaces the role of the same name; <see langword="null"/> keeps the baseline role, except that
    /// the surface tint follows <paramref name="primary"/> as <c>darkColorScheme</c>'s <c>surfaceTint = primary</c> does.
    /// </remarks>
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
        Color? surfaceContainerHighest = null) =>
        Baseline(MaterialTheme.Dark, true,
        [
            primary, onPrimary, primaryContainer, onPrimaryContainer,
            primaryFixed, primaryFixedDim, onPrimaryFixed, onPrimaryFixedVariant,
            secondary, onSecondary, secondaryContainer, onSecondaryContainer,
            secondaryFixed, secondaryFixedDim, onSecondaryFixed, onSecondaryFixedVariant,
            tertiary, onTertiary, tertiaryContainer, onTertiaryContainer,
            tertiaryFixed, tertiaryFixedDim, onTertiaryFixed, onTertiaryFixedVariant,
            error, onError, errorContainer, onErrorContainer,
            background, onBackground, surface, onSurface,
            // Source: ColorScheme.kt, lightColorScheme and darkColorScheme: `surfaceTint: Color = primary`.
            surfaceVariant, onSurfaceVariant, surfaceTint ?? primary, inverseSurface,
            inverseOnSurface, inversePrimary, outline, outlineVariant,
            scrim, surfaceBright, surfaceDim, surfaceContainerLowest,
            surfaceContainerLow, surfaceContainer, surfaceContainerHigh, surfaceContainerHighest,
        ]);
}
