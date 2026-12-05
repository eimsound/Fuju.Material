namespace Fuju.Material;

/// <summary>
/// The Material 3 Expressive slider size scale. The pinned Compose 1.5.0 source ships one size — the 16 dp track with a
/// 44 by 4 dp handle — which is <see cref="XSmall"/> here; the larger sizes follow the official sliders spec's
/// Expressive track heights 16/24/40/56/96 dp, handle heights 44/44/52/68/108 dp and track corner radii 8/8/12/16/28 dp.
/// </summary>
public enum MaterialSliderSize : byte
{
    /// <summary>The default: a 16 dp track, a 44 dp handle and an 8 dp track corner.</summary>
    XSmall = 0,

    /// <summary>A 24 dp track, a 44 dp handle and an 8 dp track corner.</summary>
    Small = 1,

    /// <summary>A 40 dp track, a 52 dp handle and a 12 dp track corner.</summary>
    Medium = 2,

    /// <summary>A 56 dp track, a 68 dp handle and a 16 dp track corner.</summary>
    Large = 3,

    /// <summary>A 96 dp track, a 108 dp handle and a 28 dp track corner: a hero control.</summary>
    XLarge = 4,
}

