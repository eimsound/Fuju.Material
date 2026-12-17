// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The Material 3 type scale as theme tokens: font size, line height, weight and tracking, using the platform's interface sans.</summary>
/// <remarks>
/// <para>
/// The roles are androidx.compose.material3 1.5.0's <c>TypeScaleTokens.kt</c>: display, headline, title, body and label,
/// each large, medium and small. An emphasized role keeps its size and line height and takes the heavier weight the
/// Expressive type scale gives it (medium for display, headline, title and body; bold for label, and for title medium
/// and small). Each role has its own tracking, expressed in ems so it scales with the font size.
/// </para>
/// <para>
/// The family is <see cref="FontFamily.System"/>, as Compose's <c>FontFamily.SansSerif</c> is the platform's sans.
/// A theme can set a role to another family or size: <c>.Theme(t =&gt; t.With(b =&gt; b.Set(MaterialTypography.BodyLarge, ...)))</c>.
/// </para>
/// </remarks>
public static class MaterialTypography
{
    // Source: androidx.compose.material3 1.5.0, tokens/TypeScaleTokens.kt and tokens/TypefaceTokens.kt
    // (MaterialTokens.md, "Typography").
    // Source: TypographyTokens.kt sets letterSpacing in sp. Divide by the font size in sp to get Fuju's ems.
    private static TextStyleToken Role(float size, float lineHeight, int weight, float tracking) =>
        TextStyleToken.Define(new TextStyle(FontFamily.System, size, lineHeight, weight, LetterSpacing: tracking / size));

    /// <summary>Display large: 57 px, 64 line height, weight 400. <c>displayLarge</c>.</summary>
    public static readonly TextStyleToken DisplayLarge = Role(57, 64, 400, -0.2f);

    /// <summary>Display large emphasized: 57/64, weight 500.</summary>
    public static readonly TextStyleToken DisplayLargeEmphasized = Role(57, 64, 500, 0f);

    /// <summary>Display medium: 45/52, weight 400.</summary>
    public static readonly TextStyleToken DisplayMedium = Role(45, 52, 400, 0f);

    /// <summary>Display medium emphasized: 45/52, weight 500.</summary>
    public static readonly TextStyleToken DisplayMediumEmphasized = Role(45, 52, 500, 0f);

    /// <summary>Display small: 36/44, weight 400.</summary>
    public static readonly TextStyleToken DisplaySmall = Role(36, 44, 400, 0f);

    /// <summary>Display small emphasized: 36/44, weight 500.</summary>
    public static readonly TextStyleToken DisplaySmallEmphasized = Role(36, 44, 500, 0f);

    /// <summary>Headline large: 32/40, weight 400.</summary>
    public static readonly TextStyleToken HeadlineLarge = Role(32, 40, 400, 0f);

    /// <summary>Headline large emphasized: 32/40, weight 500.</summary>
    public static readonly TextStyleToken HeadlineLargeEmphasized = Role(32, 40, 500, 0f);

    /// <summary>Headline medium: 28/36, weight 400.</summary>
    public static readonly TextStyleToken HeadlineMedium = Role(28, 36, 400, 0f);

    /// <summary>Headline medium emphasized: 28/36, weight 500.</summary>
    public static readonly TextStyleToken HeadlineMediumEmphasized = Role(28, 36, 500, 0f);

    /// <summary>Headline small: 24/32, weight 400.</summary>
    public static readonly TextStyleToken HeadlineSmall = Role(24, 32, 400, 0f);

    /// <summary>Headline small emphasized: 24/32, weight 500.</summary>
    public static readonly TextStyleToken HeadlineSmallEmphasized = Role(24, 32, 500, 0f);

    /// <summary>Title large: 22/28, weight 400.</summary>
    public static readonly TextStyleToken TitleLarge = Role(22, 28, 400, 0f);

    /// <summary>Title large emphasized: 22/28, weight 500.</summary>
    public static readonly TextStyleToken TitleLargeEmphasized = Role(22, 28, 500, 0f);

    /// <summary>Title medium: 16/24, weight 500.</summary>
    public static readonly TextStyleToken TitleMedium = Role(16, 24, 500, 0.2f);

    /// <summary>Title medium emphasized: 16/24, weight 700.</summary>
    public static readonly TextStyleToken TitleMediumEmphasized = Role(16, 24, 700, 0.15f);

    /// <summary>Title small: 14/20, weight 500.</summary>
    public static readonly TextStyleToken TitleSmall = Role(14, 20, 500, 0.1f);

    /// <summary>Title small emphasized: 14/20, weight 700.</summary>
    public static readonly TextStyleToken TitleSmallEmphasized = Role(14, 20, 700, 0.1f);

    /// <summary>Body large: 16/24, weight 400.</summary>
    public static readonly TextStyleToken BodyLarge = Role(16, 24, 400, 0.5f);

    /// <summary>Body large emphasized: 16/24, weight 500.</summary>
    public static readonly TextStyleToken BodyLargeEmphasized = Role(16, 24, 500, 0.15f);

    /// <summary>Body medium: 14/20, weight 400.</summary>
    public static readonly TextStyleToken BodyMedium = Role(14, 20, 400, 0.2f);

    /// <summary>Body medium emphasized: 14/20, weight 500.</summary>
    public static readonly TextStyleToken BodyMediumEmphasized = Role(14, 20, 500, 0.25f);

    /// <summary>Body small: 12/16, weight 400.</summary>
    public static readonly TextStyleToken BodySmall = Role(12, 16, 400, 0.4f);

    /// <summary>Body small emphasized: 12/16, weight 500.</summary>
    public static readonly TextStyleToken BodySmallEmphasized = Role(12, 16, 500, 0.4f);

    /// <summary>Label large: 14/20, weight 500. A filled button's label.</summary>
    public static readonly TextStyleToken LabelLarge = Role(14, 20, 500, 0.1f);

    /// <summary>Label large emphasized: 14/20, weight 700.</summary>
    public static readonly TextStyleToken LabelLargeEmphasized = Role(14, 20, 700, 0.1f);

    /// <summary>Label medium: 12/16, weight 500.</summary>
    public static readonly TextStyleToken LabelMedium = Role(12, 16, 500, 0.5f);

    /// <summary>Label medium emphasized: 12/16, weight 700.</summary>
    public static readonly TextStyleToken LabelMediumEmphasized = Role(12, 16, 700, 0.5f);

    /// <summary>Label small: 11/16, weight 500.</summary>
    public static readonly TextStyleToken LabelSmall = Role(11, 16, 500, 0.5f);

    /// <summary>Label small emphasized: 11/16, weight 700.</summary>
    public static readonly TextStyleToken LabelSmallEmphasized = Role(11, 16, 700, 0.5f);
}
