using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive loading indicators with progress-driven or continuous shape morphing.</summary>
public static class MaterialLoadingIndicator
{
    /// <summary>An uncontained shape-morphing indicator driven by progress from zero to one.</summary>
    /// <param name="progress">The progress to show, from 0 to 1.</param>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">
    /// The shapes to morph through, from <see cref="MaterialShapes"/> or a polygon of the caller's own; the default is the
    /// reference's circle into a soft burst.
    /// </param>
    internal static MaterialLoadingIndicatorNode Determinate(
        Func<double> progress,
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(progress, false, name, shapes);

    /// <summary>A contained shape-morphing indicator driven by progress from zero to one.</summary>
    /// <param name="progress">The progress to show, from 0 to 1.</param>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's circle into a soft burst.</param>
    internal static MaterialLoadingIndicatorNode ContainedDeterminate(
        Func<double> progress,
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(progress, true, name, shapes);

    /// <summary>An uncontained indicator that loops through the Material shape sequence.</summary>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's seven.</param>
    internal static MaterialLoadingIndicatorNode Indeterminate(
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(null, false, name, shapes);

    /// <summary>A contained indicator that loops through the Material shape sequence.</summary>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's seven.</param>
    internal static MaterialLoadingIndicatorNode ContainedIndeterminate(
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(null, true, name, shapes);

    /// <summary>
    /// The sequence a looping indicator runs through, from LoadingIndicator.kt's <c>indeterminateIndicatorPolygons</c>:
    /// soft burst, nine-sided cookie, pentagon, pill, sunny, four-sided cookie and oval.
    /// </summary>
    public static IReadOnlyList<MaterialPolygon> DefaultShapes { get; } =
    [
        MaterialShapes.SoftBurst, MaterialShapes.Cookie9Sided, MaterialShapes.Pentagon, MaterialShapes.Pill,
        MaterialShapes.Sunny, MaterialShapes.Cookie4Sided, MaterialShapes.Oval,
    ];

    /// <summary>The sequence a determinate indicator morphs through, from the same source's determinate polygons.</summary>
    public static IReadOnlyList<MaterialPolygon> DefaultDeterminateShapes { get; } =
    [
        // Source: LoadingIndicatorDefaults.DeterminateIndicatorPolygons rotates the circle by 360/20 so its vertices
        // line up with the soft burst it morphs into.
        MaterialShapes.Circle.Rotated(18), MaterialShapes.SoftBurst,
    ];
}

