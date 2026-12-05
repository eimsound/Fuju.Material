using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive linear and circular progress indicators.</summary>
/// <remarks>Flat and wavy forms support determinate and indeterminate progress. A determinate value is a fraction from zero to one.</remarks>
public static class MaterialProgress
{
    /// <summary>A flat linear indicator, 240 by 4 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    internal static MaterialProgressNode Linear(Func<double>? progress = null) => new(progress, circular: false, wavy: false);

    /// <summary>A flat circular indicator, 40 by 40 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    internal static MaterialProgressNode Circular(Func<double>? progress = null) => new(progress, circular: true, wavy: false);

    /// <summary>A wavy linear indicator, 240 by 10 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    internal static MaterialProgressNode LinearWavy(Func<double>? progress = null) => new(progress, circular: false, wavy: true);

    /// <summary>A wavy circular indicator, 48 by 48 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    internal static MaterialProgressNode CircularWavy(Func<double>? progress = null) => new(progress, circular: true, wavy: true);
}

