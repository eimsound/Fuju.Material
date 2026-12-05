// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The Material 3 elevation levels as theme tokens, in logical pixels: 0, 1, 3, 6, 8 and 12.
/// </summary>
/// <remarks>
/// <para>
/// The values are androidx.compose.material3 1.5.0's <c>ElevationTokens.kt</c>. In Compose a level is a length that a
/// component hands to the platform's shadow; here it is a <see cref="MetricToken"/>, so it is themeable and can be read
/// where a shadow is decided. Fuju's own shadow tokens (<see cref="Theming.ElevationToken"/>) cannot be defined outside
/// the core, so this package does not offer <c>MaterialElevation.Level3</c> as an <see cref="Theming.ElevationToken"/>;
/// a control that casts a shadow writes the <c>Elevation</c> it wants and says where it came from. Material surfaces
/// most often separate themselves by surface-container tone rather than by shadow, so the first controls need no
/// shadow at all.
/// </para>
/// </remarks>
public static class MaterialElevation
{
    // Source: androidx.compose.material3 1.5.0, tokens/ElevationTokens.kt (MaterialTokens.md, "Elevation").

    /// <summary>Level 0: 0. Filled and outlined buttons at rest.</summary>
    public static readonly MetricToken Level0 = MetricToken.Define(0);

    /// <summary>Level 1: 1.</summary>
    public static readonly MetricToken Level1 = MetricToken.Define(1);

    /// <summary>Level 2: 3.</summary>
    public static readonly MetricToken Level2 = MetricToken.Define(3);

    /// <summary>Level 3: 6.</summary>
    public static readonly MetricToken Level3 = MetricToken.Define(6);

    /// <summary>Level 4: 8.</summary>
    public static readonly MetricToken Level4 = MetricToken.Define(8);

    /// <summary>Level 5: 12.</summary>
    public static readonly MetricToken Level5 = MetricToken.Define(12);
}
