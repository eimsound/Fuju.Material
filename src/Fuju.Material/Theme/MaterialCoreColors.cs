using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Aliases from core roles to Material roles, so theme overrides of a Material role reach core-drawn parts.</summary>
public static class MaterialCoreColors
{
    /// <summary>The core's default text and icon colour.</summary>
    public static readonly ColorToken Foreground = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.WindowText);
    /// <summary>The core's secondary text colour.</summary>
    public static readonly ColorToken ForegroundSecondary = ColorToken.DefineAlias(MaterialColors.OnSurfaceVariant, HighContrastRole.ButtonText);
    /// <summary>
    /// The core's disabled text colour: on-surface at 0.38, as every Material component's disabled content is
    /// (ListTokens.ItemDisabledLabelTextColor at ItemDisabledLabelTextOpacity, and the like).
    /// </summary>
    /// <remarks>
    /// Ours: a Fuju alias follows another token's colour but cannot carry an alpha, so this is a colour of its own: the
    /// baseline scheme's on-surface at 0.38 here, and each scheme's own on-surface at 0.38 in the themes
    /// <see cref="MaterialTheme"/> makes. A subtree that sets <see cref="MaterialColors.OnSurface"/> alone, without making
    /// a theme from a scheme, keeps the disabled colour of the theme around it.
    /// </remarks>
    // Source: ColorScheme.kt expressiveLightColorScheme / darkColorScheme onSurface (ColorLightTokens.OnSurface,
    // ColorDarkTokens.OnSurface) and ListTokens.ItemDisabledLabelTextOpacity.
    public static readonly ColorToken ForegroundDisabled = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(MaterialStateLayer.Disabled), // Source: ColorLightTokens.OnSurface.
        Color.Hex(0xE6E0E9).WithAlpha(MaterialStateLayer.Disabled), // Source: ColorDarkTokens.OnSurface.
        HighContrastRole.GrayText);
    /// <summary>The window background.</summary>
    public static readonly ColorToken WindowBackground = ColorToken.DefineAlias(MaterialColors.Background, HighContrastRole.Window);
    /// <summary>The outer focus ring.</summary>
    public static readonly ColorToken FocusOuter = ColorToken.DefineAlias(MaterialColors.Secondary, HighContrastRole.WindowText);
    /// <summary>The inner focus ring.</summary>
    public static readonly ColorToken FocusInner = ColorToken.DefineAlias(MaterialColors.OnSecondary, HighContrastRole.Window);
    /// <summary>
    /// How opaque the selected-text fill is: 0.4, Compose's <c>TextSelectionBackgroundOpacity</c>.
    /// </summary>
    // Source: MaterialTheme.kt, TextSelectionBackgroundOpacity.
    public const float SelectionBackgroundOpacity = 0.4f;
    /// <summary>
    /// The selected-text fill: primary at <see cref="SelectionBackgroundOpacity"/>. The core draws the selection handles
    /// in the same colour made opaque, which is Compose's handle colour, primary.
    /// </summary>
    /// <remarks>
    /// Ours: a Fuju alias cannot carry an alpha, so this is a colour of its own: the baseline scheme's primary at 0.4
    /// here, and each scheme's own primary at 0.4 in the themes <see cref="MaterialTheme"/> makes. A subtree that sets
    /// <see cref="MaterialColors.Primary"/> alone, without making a theme from a scheme, keeps the selection colour of
    /// the theme around it.
    /// </remarks>
    // Source: MaterialTheme.kt, rememberTextSelectionColors: handleColor = colorScheme.primary and backgroundColor =
    // primary.copy(alpha = TextSelectionBackgroundOpacity); ColorLightTokens.Primary and ColorDarkTokens.Primary.
    public static readonly ColorToken SelectionBackground = ColorToken.Define(
        Color.Hex(0x6750A4).WithAlpha(SelectionBackgroundOpacity),
        Color.Hex(0xD0BCFF).WithAlpha(SelectionBackgroundOpacity),
        HighContrastRole.Highlight);
    /// <summary>The selected-text foreground: on-surface, the colour of a text field's input text.</summary>
    // Ours: Compose leaves selected text in its own colour over the translucent fill. Fuju's core repaints selected
    // text in one theme colour, so this is the role body text and a field's input text have (TextFieldDefaults.kt,
    // focusedTextColor = FilledTextFieldTokens.FocusInputColor, on-surface): on-primary would not be legible over
    // primary at 0.4.
    public static readonly ColorToken SelectionForeground = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.HighlightText);
    /// <summary>Core popup surfaces use Material's surface container.</summary>
    public static readonly ColorToken Surface = ColorToken.DefineAlias(MaterialColors.SurfaceContainer, HighContrastRole.Window);
    /// <summary>Core popup borders use Material's outline variant.</summary>
    public static readonly ColorToken SurfaceBorder = ColorToken.DefineAlias(MaterialColors.OutlineVariant, HighContrastRole.WindowText);
    /// <summary>Foreground on a core hover surface.</summary>
    public static readonly ColorToken HoverForeground = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.HighlightText);
    /// <summary>The core accent.</summary>
    public static readonly ColorToken Accent = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.Highlight);
    /// <summary>Content on the core accent.</summary>
    public static readonly ColorToken OnAccent = ColorToken.DefineAlias(MaterialColors.OnPrimary, HighContrastRole.HighlightText);
    /// <summary>Strong core borders use Material's outline.</summary>
    public static readonly ColorToken StrongBorder = ColorToken.DefineAlias(MaterialColors.Outline, HighContrastRole.Highlight);
    /// <summary>Critical status uses Material error.</summary>
    public static readonly ColorToken Critical = ColorToken.DefineAlias(MaterialColors.Error, HighContrastRole.WindowText);
    /// <summary>Caution status uses the Material tertiary role.</summary>
    public static readonly ColorToken Caution = ColorToken.DefineAlias(MaterialColors.Tertiary, HighContrastRole.WindowText);
    /// <summary>Success status uses the Material primary role.</summary>
    public static readonly ColorToken Success = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.WindowText);

    /// <summary>
    /// The fill of a core-drawn item under the pointer: on-surface at <see cref="MaterialStateLayer.Hover"/>.
    /// </summary>
    /// <remarks>Ours: of the baseline scheme here, and of each scheme's own in the themes made from one, as <see cref="ForegroundDisabled"/> is.</remarks>
    public static readonly ColorToken HoverFill = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(MaterialStateLayer.Hover), // Source: ColorLightTokens.OnSurface.
        Color.Hex(0xE6E0E9).WithAlpha(MaterialStateLayer.Hover), // Source: ColorDarkTokens.OnSurface.
        HighContrastRole.Highlight);
    /// <summary>The fill of a core-drawn item while pressed: on-surface at <see cref="MaterialStateLayer.Pressed"/>.</summary>
    public static readonly ColorToken PressedFill = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(MaterialStateLayer.Pressed), // Source: ColorLightTokens.OnSurface.
        Color.Hex(0xE6E0E9).WithAlpha(MaterialStateLayer.Pressed), // Source: ColorDarkTokens.OnSurface.
        HighContrastRole.Highlight);
    /// <summary>
    /// A selected item's container under the pointer: secondary container with its content colour over it at
    /// <see cref="MaterialStateLayer.Hover"/>, for what the core fills with one colour.
    /// </summary>
    public static readonly ColorToken SelectedHoverFill = ColorToken.Define(
        Layered(Color.Hex(0xE8DEF8), Color.Hex(0x4A4458), MaterialStateLayer.Hover), // Source: ColorLightTokens, SecondaryContainer and OnSecondaryContainer.
        Layered(Color.Hex(0x4A4458), Color.Hex(0xE8DEF8), MaterialStateLayer.Hover), // Source: ColorDarkTokens, SecondaryContainer and OnSecondaryContainer.
        HighContrastRole.ButtonFace);
    /// <summary>A selected item's container while pressed, at <see cref="MaterialStateLayer.Pressed"/>.</summary>
    public static readonly ColorToken SelectedPressedFill = ColorToken.Define(
        Layered(Color.Hex(0xE8DEF8), Color.Hex(0x4A4458), MaterialStateLayer.Pressed), // Source: ColorLightTokens, SecondaryContainer and OnSecondaryContainer.
        Layered(Color.Hex(0x4A4458), Color.Hex(0xE8DEF8), MaterialStateLayer.Pressed), // Source: ColorDarkTokens, SecondaryContainer and OnSecondaryContainer.
        HighContrastRole.ButtonFace);

    /// <summary>Sets the colours that carry an opacity from a scheme.</summary>
    internal static void SetLayers(ThemeBuilder theme, MaterialColorScheme scheme) => theme
        .Set(HoverFill, scheme.OnSurface.WithAlpha(MaterialStateLayer.Hover))
        .Set(PressedFill, scheme.OnSurface.WithAlpha(MaterialStateLayer.Pressed))
        .Set(SelectedHoverFill, Layered(scheme.SecondaryContainer, scheme.OnSecondaryContainer, MaterialStateLayer.Hover))
        .Set(SelectedPressedFill, Layered(scheme.SecondaryContainer, scheme.OnSecondaryContainer, MaterialStateLayer.Pressed));

    private static Color Layered(Color container, Color content, float opacity) => new(
        MaterialMath.Lerp(container.R, content.R, opacity), MaterialMath.Lerp(container.G, content.G, opacity),
        MaterialMath.Lerp(container.B, content.B, opacity), container.A);
}
