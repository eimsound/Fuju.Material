// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The Material 3 type scale as theme tokens: font size, line height and weight, using the platform's interface sans.</summary>
/// <remarks>
/// <para>
/// The roles are androidx.compose.material3 1.5.0's <c>TypeScaleTokens.kt</c>: display, headline, title, body and label,
/// each large, medium and small. An emphasized role keeps its size and line height and takes the heavier weight the
/// Expressive type scale gives it (medium for display, headline, title and body; bold for label, and for title medium
/// and small). <c>MaterialTokens.md</c> records the size, line height and weight values.
/// </para>
/// <para>
/// The Fuju release this package builds against has no letter-spacing property on text styles, so the upstream
/// tracking values are not applied.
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

    /// <summary>Display large: 57 px, 64 line height, weight 400. <c>displayLarge</c>.</summary>
    public static readonly TextStyleToken DisplayLarge = TextStyleToken.Define(new TextStyle(FontFamily.System, 57, 64));

    /// <summary>Display large emphasized: 57/64, weight 500.</summary>
    public static readonly TextStyleToken DisplayLargeEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 57, 64, 500));

    /// <summary>Display medium: 45/52, weight 400.</summary>
    public static readonly TextStyleToken DisplayMedium = TextStyleToken.Define(new TextStyle(FontFamily.System, 45, 52));

    /// <summary>Display medium emphasized: 45/52, weight 500.</summary>
    public static readonly TextStyleToken DisplayMediumEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 45, 52, 500));

    /// <summary>Display small: 36/44, weight 400.</summary>
    public static readonly TextStyleToken DisplaySmall = TextStyleToken.Define(new TextStyle(FontFamily.System, 36, 44));

    /// <summary>Display small emphasized: 36/44, weight 500.</summary>
    public static readonly TextStyleToken DisplaySmallEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 36, 44, 500));

    /// <summary>Headline large: 32/40, weight 400.</summary>
    public static readonly TextStyleToken HeadlineLarge = TextStyleToken.Define(new TextStyle(FontFamily.System, 32, 40));

    /// <summary>Headline large emphasized: 32/40, weight 500.</summary>
    public static readonly TextStyleToken HeadlineLargeEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 32, 40, 500));

    /// <summary>Headline medium: 28/36, weight 400.</summary>
    public static readonly TextStyleToken HeadlineMedium = TextStyleToken.Define(new TextStyle(FontFamily.System, 28, 36));

    /// <summary>Headline medium emphasized: 28/36, weight 500.</summary>
    public static readonly TextStyleToken HeadlineMediumEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 28, 36, 500));

    /// <summary>Headline small: 24/32, weight 400.</summary>
    public static readonly TextStyleToken HeadlineSmall = TextStyleToken.Define(new TextStyle(FontFamily.System, 24, 32));

    /// <summary>Headline small emphasized: 24/32, weight 500.</summary>
    public static readonly TextStyleToken HeadlineSmallEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 24, 32, 500));

    /// <summary>Title large: 22/28, weight 400.</summary>
    public static readonly TextStyleToken TitleLarge = TextStyleToken.Define(new TextStyle(FontFamily.System, 22, 28));

    /// <summary>Title large emphasized: 22/28, weight 500.</summary>
    public static readonly TextStyleToken TitleLargeEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 22, 28, 500));

    /// <summary>Title medium: 16/24, weight 500.</summary>
    public static readonly TextStyleToken TitleMedium = TextStyleToken.Define(new TextStyle(FontFamily.System, 16, 24, 500));

    /// <summary>Title medium emphasized: 16/24, weight 700.</summary>
    public static readonly TextStyleToken TitleMediumEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 16, 24, 700));

    /// <summary>Title small: 14/20, weight 500.</summary>
    public static readonly TextStyleToken TitleSmall = TextStyleToken.Define(new TextStyle(FontFamily.System, 14, 20, 500));

    /// <summary>Title small emphasized: 14/20, weight 700.</summary>
    public static readonly TextStyleToken TitleSmallEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 14, 20, 700));

    /// <summary>Body large: 16/24, weight 400.</summary>
    public static readonly TextStyleToken BodyLarge = TextStyleToken.Define(new TextStyle(FontFamily.System, 16, 24));

    /// <summary>Body large emphasized: 16/24, weight 500.</summary>
    public static readonly TextStyleToken BodyLargeEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 16, 24, 500));

    /// <summary>Body medium: 14/20, weight 400.</summary>
    public static readonly TextStyleToken BodyMedium = TextStyleToken.Define(new TextStyle(FontFamily.System, 14, 20));

    /// <summary>Body medium emphasized: 14/20, weight 500.</summary>
    public static readonly TextStyleToken BodyMediumEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 14, 20, 500));

    /// <summary>Body small: 12/16, weight 400.</summary>
    public static readonly TextStyleToken BodySmall = TextStyleToken.Define(new TextStyle(FontFamily.System, 12, 16));

    /// <summary>Body small emphasized: 12/16, weight 500.</summary>
    public static readonly TextStyleToken BodySmallEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 12, 16, 500));

    /// <summary>Label large: 14/20, weight 500. A filled button's label.</summary>
    public static readonly TextStyleToken LabelLarge = TextStyleToken.Define(new TextStyle(FontFamily.System, 14, 20, 500));

    /// <summary>Label large emphasized: 14/20, weight 700.</summary>
    public static readonly TextStyleToken LabelLargeEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 14, 20, 700));

    /// <summary>Label medium: 12/16, weight 500.</summary>
    public static readonly TextStyleToken LabelMedium = TextStyleToken.Define(new TextStyle(FontFamily.System, 12, 16, 500));

    /// <summary>Label medium emphasized: 12/16, weight 700.</summary>
    public static readonly TextStyleToken LabelMediumEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 12, 16, 700));

    /// <summary>Label small: 11/16, weight 500.</summary>
    public static readonly TextStyleToken LabelSmall = TextStyleToken.Define(new TextStyle(FontFamily.System, 11, 16, 500));

    /// <summary>Label small emphasized: 11/16, weight 700.</summary>
    public static readonly TextStyleToken LabelSmallEmphasized = TextStyleToken.Define(new TextStyle(FontFamily.System, 11, 16, 700));
}
