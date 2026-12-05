// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The Material 3 corner sizes as theme tokens: none, extra small to extra extra large, the two Expressive sizes, and
/// the full (pill or circle) shape.
/// </summary>
/// <remarks>
/// <para>
/// The values are androidx.compose.material3 1.5.0's <c>ShapeTokens.kt</c>: 4, 8, 12, 16, 20, 28, 32 and 48 logical
/// pixels. They are <see cref="MetricToken"/>s, so a control uses one where it would use a Fluent metric
/// (<c>.CornerRadius(MaterialCorners.Large)</c>) and a theme can change it for a subtree.
/// </para>
/// <para>
/// <see cref="Full"/> is a value of Fuju's own: Material's <c>cornerFull</c> is a circle or a pill whose radius is half
/// the component's shortest side, and Fuju's corner radii are lengths that its renderer clamps proportionally when
/// they exceed the shape. A very large length is therefore a pill on a button and a circle on a square, and stays a
/// pill when the component grows. <see cref="MetricToken"/> can round every corner of a shape; a shape that rounds only
/// its top corners, as the filled text field does, must use <see cref="Styling.Style.CornerRadius(CornerRadii)"/> with
/// its corners written out, because Fuju has no token form for some corners only.
/// </para>
/// </remarks>
public static class MaterialCorners
{
    // Source: androidx.compose.material3 1.5.0, tokens/ShapeTokens.kt (MaterialTokens.md, "Shape"). Full is ours.

    /// <summary>No rounding: 0.</summary>
    public static readonly MetricToken None = MetricToken.Define(0);

    /// <summary><c>extraSmall</c>: 4, as the outlined text field and menus use.</summary>
    public static readonly MetricToken ExtraSmall = MetricToken.Define(4);

    /// <summary><c>small</c>: 8.</summary>
    public static readonly MetricToken Small = MetricToken.Define(8);

    /// <summary><c>medium</c>: 12.</summary>
    public static readonly MetricToken Medium = MetricToken.Define(12);

    /// <summary><c>large</c>: 16, as cards use.</summary>
    public static readonly MetricToken Large = MetricToken.Define(16);

    /// <summary><c>largeIncreased</c>: 20, an Expressive size.</summary>
    public static readonly MetricToken LargeIncreased = MetricToken.Define(20);

    /// <summary><c>extraLarge</c>: 28, as dialogs use.</summary>
    public static readonly MetricToken ExtraLarge = MetricToken.Define(28);

    /// <summary><c>extraLargeIncreased</c>: 32, an Expressive size.</summary>
    public static readonly MetricToken ExtraLargeIncreased = MetricToken.Define(32);

    /// <summary><c>extraExtraLarge</c>: 48.</summary>
    public static readonly MetricToken ExtraExtraLarge = MetricToken.Define(48);

    /// <summary>
    /// The full shape: a pill on a wide component and a circle on a square one. Ours: a length large enough for the
    /// renderer's proportional clamp to make it half the shortest side.
    /// </summary>
    public static readonly MetricToken Full = MetricToken.Define(999);
}
