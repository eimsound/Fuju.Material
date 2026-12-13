// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The Material 3 semantic colour roles as theme tokens: <see cref="Primary"/>, <see cref="OnPrimary"/>,
/// <see cref="Surface"/>, <see cref="OnSurface"/> and the rest, each with its static Expressive light and dark value and the
/// system colour it takes in high contrast.
/// </summary>
/// <remarks>
/// <para>
/// A role is always used with its pair: a component filled with <see cref="Primary"/> writes its label and icon in
/// <see cref="OnPrimary"/>, a surface in <see cref="Surface"/> holds text in <see cref="OnSurface"/>, and so on. A
/// theme may change one role for a subtree (<c>.Theme(t =&gt; t.With(b =&gt; b.Set(MaterialColors.Primary, brand)))</c>)
/// and every component that uses the role follows it.
/// </para>
/// <para>
/// The light values are androidx.compose.material3 1.5.0's <c>expressiveLightColorScheme</c>: the baseline light
/// palette with its four on-container roles at tone 30 (primary, secondary, tertiary and error). The dark values are
/// the baseline <c>darkColorScheme</c>: <c>MaterialExpressiveTheme</c> defaults only to
/// <c>expressiveLightColorScheme()</c> and has no dark scheme of its own, and that function's documentation says to use
/// <c>darkColorScheme</c> for dark mode. The dynamic
/// alternative generated from a seed colour is <see cref="MaterialColorScheme.Expressive(Color, bool, double)"/>;
/// <see cref="MaterialTheme.Expressive(Color, ThemeVariant, double)"/> applies it to a window or subtree.
/// </para>
/// <para>
/// The material design system has no high-contrast palette of its own; in high contrast each role takes the user's
/// closest system colour, as <see cref="ColorToken.Define(Color, Color, HighContrastRole)"/> requires.
/// </para>
/// <para>
/// Reading any role defines every role: the token values are one static table, which a theme created afterwards
/// resolves with its variant. That is the price of one canonical palette and is paid only by an application that uses
/// Material at all.
/// </para>
/// </remarks>
public static class MaterialColors
{
    // Source: androidx.compose.material3 1.5.0, tokens/ColorLightTokens.kt, tokens/ColorDarkTokens.kt and
    // tokens/PaletteTokens.kt (MaterialTokens.md, "Colours"). One helper keeps the palette's source in one place.
    private static Color Rgb(uint rgb) => Color.Hex(rgb);

    // Source: androidx.compose.material3 1.5.0, ColorScheme.kt's expressiveLightColorScheme (the four on-container
    // roles at PaletteTokens tone 30) and tokens/ColorLightTokens.kt, ColorDarkTokens.kt and PaletteTokens.kt
    // (MaterialTokens.md, "Colours"). The high-contrast roles are ours: Material has no high-contrast palette, so each
    // pair takes the system colours that keep it legible.

    /// <summary>The primary colour: filled buttons, selection, active indicators. <c>#6750A4</c> light, <c>#D0BCFF</c> dark.</summary>
    public static readonly ColorToken Primary = ColorToken.Define(Rgb(0x6750A4), Rgb(0xD0BCFF), HighContrastRole.Highlight);

    /// <summary>Text and icons on <see cref="Primary"/>. <c>#FFFFFF</c> light, <c>#381E72</c> dark.</summary>
    public static readonly ColorToken OnPrimary = ColorToken.Define(Rgb(0xFFFFFF), Rgb(0x381E72), HighContrastRole.HighlightText);

    /// <summary>A quieter fill for prominent elements. <c>#EADDFF</c> light, <c>#4F378B</c> dark.</summary>
    public static readonly ColorToken PrimaryContainer = ColorToken.Define(Rgb(0xEADDFF), Rgb(0x4F378B), HighContrastRole.Highlight);

    /// <summary>Text and icons on <see cref="PrimaryContainer"/>. <c>#4F378B</c> light (Expressive tone 30), <c>#EADDFF</c> dark.</summary>
    public static readonly ColorToken OnPrimaryContainer = ColorToken.Define(Rgb(0x4F378B), Rgb(0xEADDFF), HighContrastRole.HighlightText);

    /// <summary>The primary colour that keeps its value in light and dark. <c>#EADDFF</c> in both.</summary>
    public static readonly ColorToken PrimaryFixed = ColorToken.Define(Rgb(0xEADDFF), Rgb(0xEADDFF), HighContrastRole.Highlight);

    /// <summary>The dimmer fixed primary. <c>#D0BCFF</c> in both.</summary>
    public static readonly ColorToken PrimaryFixedDim = ColorToken.Define(Rgb(0xD0BCFF), Rgb(0xD0BCFF), HighContrastRole.Highlight);

    /// <summary>Text on <see cref="PrimaryFixed"/>. <c>#21005D</c> in both.</summary>
    public static readonly ColorToken OnPrimaryFixed = ColorToken.Define(Rgb(0x21005D), Rgb(0x21005D), HighContrastRole.HighlightText);

    /// <summary>Text of the lighter emphasis on <see cref="PrimaryFixed"/>. <c>#4F378B</c> in both.</summary>
    public static readonly ColorToken OnPrimaryFixedVariant = ColorToken.Define(Rgb(0x4F378B), Rgb(0x4F378B), HighContrastRole.HighlightText);

    /// <summary>The secondary colour: less prominent components. <c>#625B71</c> light, <c>#CCC2DC</c> dark.</summary>
    public static readonly ColorToken Secondary = ColorToken.Define(Rgb(0x625B71), Rgb(0xCCC2DC), HighContrastRole.Highlight);

    /// <summary>Text and icons on <see cref="Secondary"/>. <c>#FFFFFF</c> light, <c>#332D41</c> dark.</summary>
    public static readonly ColorToken OnSecondary = ColorToken.Define(Rgb(0xFFFFFF), Rgb(0x332D41), HighContrastRole.HighlightText);

    /// <summary>A quieter fill in the secondary role. <c>#E8DEF8</c> light, <c>#4A4458</c> dark.</summary>
    public static readonly ColorToken SecondaryContainer = ColorToken.Define(Rgb(0xE8DEF8), Rgb(0x4A4458), HighContrastRole.ButtonFace);

    /// <summary>Text and icons on <see cref="SecondaryContainer"/>. <c>#4A4458</c> light (Expressive tone 30), <c>#E8DEF8</c> dark.</summary>
    public static readonly ColorToken OnSecondaryContainer = ColorToken.Define(Rgb(0x4A4458), Rgb(0xE8DEF8), HighContrastRole.ButtonText);

    /// <summary>The secondary colour that keeps its value in light and dark. <c>#E8DEF8</c> in both.</summary>
    public static readonly ColorToken SecondaryFixed = ColorToken.Define(Rgb(0xE8DEF8), Rgb(0xE8DEF8), HighContrastRole.ButtonFace);

    /// <summary>The dimmer fixed secondary. <c>#CCC2DC</c> in both.</summary>
    public static readonly ColorToken SecondaryFixedDim = ColorToken.Define(Rgb(0xCCC2DC), Rgb(0xCCC2DC), HighContrastRole.ButtonFace);

    /// <summary>Text on <see cref="SecondaryFixed"/>. <c>#1D192B</c> in both.</summary>
    public static readonly ColorToken OnSecondaryFixed = ColorToken.Define(Rgb(0x1D192B), Rgb(0x1D192B), HighContrastRole.ButtonText);

    /// <summary>Text of the lighter emphasis on <see cref="SecondaryFixed"/>. <c>#4A4458</c> in both.</summary>
    public static readonly ColorToken OnSecondaryFixedVariant = ColorToken.Define(Rgb(0x4A4458), Rgb(0x4A4458), HighContrastRole.ButtonText);

    /// <summary>The tertiary colour: accents that complement the primary. <c>#7D5260</c> light, <c>#EFB8C8</c> dark.</summary>
    public static readonly ColorToken Tertiary = ColorToken.Define(Rgb(0x7D5260), Rgb(0xEFB8C8), HighContrastRole.Highlight);

    /// <summary>Text and icons on <see cref="Tertiary"/>. <c>#FFFFFF</c> light, <c>#492532</c> dark.</summary>
    public static readonly ColorToken OnTertiary = ColorToken.Define(Rgb(0xFFFFFF), Rgb(0x492532), HighContrastRole.HighlightText);

    /// <summary>A quieter fill in the tertiary role. <c>#FFD8E4</c> light, <c>#633B48</c> dark.</summary>
    public static readonly ColorToken TertiaryContainer = ColorToken.Define(Rgb(0xFFD8E4), Rgb(0x633B48), HighContrastRole.ButtonFace);

    /// <summary>Text and icons on <see cref="TertiaryContainer"/>. <c>#633B48</c> light (Expressive tone 30), <c>#FFD8E4</c> dark.</summary>
    public static readonly ColorToken OnTertiaryContainer = ColorToken.Define(Rgb(0x633B48), Rgb(0xFFD8E4), HighContrastRole.ButtonText);

    /// <summary>The tertiary colour that keeps its value in light and dark. <c>#FFD8E4</c> in both.</summary>
    public static readonly ColorToken TertiaryFixed = ColorToken.Define(Rgb(0xFFD8E4), Rgb(0xFFD8E4), HighContrastRole.ButtonFace);

    /// <summary>The dimmer fixed tertiary. <c>#EFB8C8</c> in both.</summary>
    public static readonly ColorToken TertiaryFixedDim = ColorToken.Define(Rgb(0xEFB8C8), Rgb(0xEFB8C8), HighContrastRole.ButtonFace);

    /// <summary>Text on <see cref="TertiaryFixed"/>. <c>#31111D</c> in both.</summary>
    public static readonly ColorToken OnTertiaryFixed = ColorToken.Define(Rgb(0x31111D), Rgb(0x31111D), HighContrastRole.ButtonText);

    /// <summary>Text of the lighter emphasis on <see cref="TertiaryFixed"/>. <c>#633B48</c> in both.</summary>
    public static readonly ColorToken OnTertiaryFixedVariant = ColorToken.Define(Rgb(0x633B48), Rgb(0x633B48), HighContrastRole.ButtonText);

    /// <summary>The error colour. <c>#B3261E</c> light, <c>#F2B8B5</c> dark.</summary>
    public static readonly ColorToken Error = ColorToken.Define(Rgb(0xB3261E), Rgb(0xF2B8B5), HighContrastRole.Highlight);

    /// <summary>Text and icons on <see cref="Error"/>. <c>#FFFFFF</c> light, <c>#601410</c> dark.</summary>
    public static readonly ColorToken OnError = ColorToken.Define(Rgb(0xFFFFFF), Rgb(0x601410), HighContrastRole.HighlightText);

    /// <summary>A quieter fill for errors. <c>#F9DEDC</c> light, <c>#8C1D18</c> dark.</summary>
    public static readonly ColorToken ErrorContainer = ColorToken.Define(Rgb(0xF9DEDC), Rgb(0x8C1D18), HighContrastRole.ButtonFace);

    /// <summary>Text and icons on <see cref="ErrorContainer"/>. <c>#8C1D18</c> light (Expressive tone 30), <c>#F9DEDC</c> dark.</summary>
    public static readonly ColorToken OnErrorContainer = ColorToken.Define(Rgb(0x8C1D18), Rgb(0xF9DEDC), HighContrastRole.ButtonText);

    /// <summary>The background behind all content. <c>#FEF7FF</c> light, <c>#141218</c> dark.</summary>
    public static readonly ColorToken Background = ColorToken.Define(Rgb(0xFEF7FF), Rgb(0x141218), HighContrastRole.Window);

    /// <summary>Text and icons on <see cref="Background"/>. <c>#1D1B20</c> light, <c>#E6E0E9</c> dark.</summary>
    public static readonly ColorToken OnBackground = ColorToken.Define(Rgb(0x1D1B20), Rgb(0xE6E0E9), HighContrastRole.WindowText);

    /// <summary>The surface of components and sheets. <c>#FEF7FF</c> light, <c>#141218</c> dark.</summary>
    public static readonly ColorToken Surface = ColorToken.Define(Rgb(0xFEF7FF), Rgb(0x141218), HighContrastRole.Window);

    /// <summary>Text and icons on <see cref="Surface"/>. <c>#1D1B20</c> light, <c>#E6E0E9</c> dark.</summary>
    public static readonly ColorToken OnSurface = ColorToken.Define(Rgb(0x1D1B20), Rgb(0xE6E0E9), HighContrastRole.WindowText);

    /// <summary>A surface that stands apart from <see cref="Surface"/>. <c>#E7E0EC</c> light, <c>#49454F</c> dark.</summary>
    public static readonly ColorToken SurfaceVariant = ColorToken.Define(Rgb(0xE7E0EC), Rgb(0x49454F), HighContrastRole.ButtonFace);

    /// <summary>Text and icons on <see cref="SurfaceVariant"/>. <c>#49454F</c> light, <c>#CAC4D0</c> dark.</summary>
    public static readonly ColorToken OnSurfaceVariant = ColorToken.Define(Rgb(0x49454F), Rgb(0xCAC4D0), HighContrastRole.ButtonText);

    /// <summary>The tint that raises a surface's tone. <c>#6750A4</c> light, <c>#D0BCFF</c> dark.</summary>
    public static readonly ColorToken SurfaceTint = ColorToken.Define(Rgb(0x6750A4), Rgb(0xD0BCFF), HighContrastRole.Highlight);

    /// <summary>A surface that contrasts with <see cref="Surface"/>, for snackbars and tooltips. <c>#322F35</c> light, <c>#E6E0E9</c> dark.</summary>
    public static readonly ColorToken InverseSurface = ColorToken.Define(Rgb(0x322F35), Rgb(0xE6E0E9), HighContrastRole.ButtonFace);

    /// <summary>Text and icons on <see cref="InverseSurface"/>. <c>#F5EFF7</c> light, <c>#322F35</c> dark.</summary>
    public static readonly ColorToken InverseOnSurface = ColorToken.Define(Rgb(0xF5EFF7), Rgb(0x322F35), HighContrastRole.ButtonText);

    /// <summary>The primary colour that contrasts with <see cref="InverseSurface"/>. <c>#D0BCFF</c> light, <c>#6750A4</c> dark.</summary>
    public static readonly ColorToken InversePrimary = ColorToken.Define(Rgb(0xD0BCFF), Rgb(0x6750A4), HighContrastRole.Highlight);

    /// <summary>The outline of components such as text fields. <c>#79747E</c> light, <c>#938F99</c> dark.</summary>
    public static readonly ColorToken Outline = ColorToken.Define(Rgb(0x79747E), Rgb(0x938F99), HighContrastRole.ButtonText);

    /// <summary>A weaker outline for dividers. <c>#CAC4D0</c> light, <c>#49454F</c> dark.</summary>
    public static readonly ColorToken OutlineVariant = ColorToken.Define(Rgb(0xCAC4D0), Rgb(0x49454F), HighContrastRole.ButtonText);

    /// <summary>The scrim behind modal content. <c>#000000</c> in both; nothing in high contrast.</summary>
    public static readonly ColorToken Scrim = ColorToken.Define(Rgb(0x000000), Rgb(0x000000), HighContrastRole.Transparent);

    /// <summary>
    /// How opaque the scrim is drawn: ScrimTokens.ContainerOpacity, 0.32, which ScrimDefaults.color, the modal drawer,
    /// the modal sheet, the modal rail and the search view put on <see cref="Scrim"/>.
    /// </summary>
    public const float ScrimOpacity = 0.32f;

    /// <summary>The brightest surface tone. <c>#FEF7FF</c> light, <c>#3B383E</c> dark.</summary>
    public static readonly ColorToken SurfaceBright = ColorToken.Define(Rgb(0xFEF7FF), Rgb(0x3B383E), HighContrastRole.Window);

    /// <summary>The dimmest surface tone. <c>#DED8E1</c> light, <c>#141218</c> dark.</summary>
    public static readonly ColorToken SurfaceDim = ColorToken.Define(Rgb(0xDED8E1), Rgb(0x141218), HighContrastRole.Window);

    /// <summary>A surface container below <see cref="SurfaceContainerLow"/>. <c>#FFFFFF</c> light, <c>#0F0D13</c> dark.</summary>
    public static readonly ColorToken SurfaceContainerLowest = ColorToken.Define(Rgb(0xFFFFFF), Rgb(0x0F0D13), HighContrastRole.Window);

    /// <summary>A low surface container. <c>#F7F2FA</c> light, <c>#1D1B20</c> dark.</summary>
    public static readonly ColorToken SurfaceContainerLow = ColorToken.Define(Rgb(0xF7F2FA), Rgb(0x1D1B20), HighContrastRole.Window);

    /// <summary>The default surface container. <c>#F3EDF7</c> light, <c>#211F26</c> dark.</summary>
    public static readonly ColorToken SurfaceContainer = ColorToken.Define(Rgb(0xF3EDF7), Rgb(0x211F26), HighContrastRole.Window);

    /// <summary>A high surface container. <c>#ECE6F0</c> light, <c>#2B2930</c> dark.</summary>
    public static readonly ColorToken SurfaceContainerHigh = ColorToken.Define(Rgb(0xECE6F0), Rgb(0x2B2930), HighContrastRole.Window);

    /// <summary>The highest surface container. <c>#E6E0E9</c> light, <c>#36343B</c> dark.</summary>
    public static readonly ColorToken SurfaceContainerHighest = ColorToken.Define(Rgb(0xE6E0E9), Rgb(0x36343B), HighContrastRole.Window);
}
