// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The styles of the Material text fields: the label in its resting/floating, normal/error and standard/tonal forms, the
/// inner editor made transparent so the decoration shows through, and the supporting text, icons and prefix/suffix.
/// </summary>
/// <remarks>
/// Every colour is a <see cref="MaterialColors"/> role resolved when the node paints, so the baseline palette and a
/// generated <see cref="MaterialColorScheme"/> both follow. Disabled content is the role at Compose's 0.38 opacity; the
/// label's foreground changes on <see cref="MaterialMotionTokens.EffectsFast"/>, as Compose's labelContentColor does. No role
/// changes on hover: Compose's <c>TextFieldColors</c> takes none.
/// </remarks>
internal static class MaterialTextFieldStyles
{
    /// <summary>
    /// The editor without a frame of its own. The text field factory styles it first, so every property and state layer
    /// here has to set what that style sets: the transparent background and no border under hover, focus and
    /// disabled, and the Material text colours. Padding and the input colours are set by the field.
    /// </summary>
    internal static readonly Style Editor = new Style()
        .Background(Color.Transparent)
        .BorderWidth(0)
        .BorderColor(Color.Transparent)
        .CornerRadius(0)
        .Foreground(MaterialColors.OnSurface)
        .TextStyle(MaterialTypography.BodyLarge)
        .Hover(static s => s.Background(Color.Transparent).BorderWidth(0).BorderColor(Color.Transparent))
        .Focused(static s => s.Background(Color.Transparent).BorderWidth(0).BorderColor(Color.Transparent))
        .Disabled(static s => s
            .Background(Color.Transparent)
            .BorderWidth(0)
            .BorderColor(Color.Transparent)
            .Foreground(MaterialColors.OnSurface)
            .Opacity(0.38f));

    // Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt defaultTextFieldColors and
    // defaultOutlinedTextFieldColors, from tokens/FilledTextFieldTokens.kt and tokens/OutlinedTextFieldTokens.kt: label
    // LabelColor OnSurfaceVariant, FocusLabelColor Primary, ErrorLabelColor Error, disabled OnSurface at 0.38; the filled
    // and the outlined field share them. The tokens' Hover colours are not read: TextFieldColors.labelColor takes enabled,
    // isError and focused only, so the styles have no hover layer. Compose animates the label foreground on
    // MotionSchemeKeyTokens.FastEffects (internal/TextFieldImpl.kt, labelContentColor).
    internal static readonly Style FilledLabelResting = LabelStyle(floated: false, error: false);
    internal static readonly Style FilledLabelFloating = LabelStyle(floated: true, error: false);
    internal static readonly Style FilledLabelRestingError = LabelStyle(floated: false, error: true);
    internal static readonly Style FilledLabelFloatingError = LabelStyle(floated: true, error: true);
    internal static readonly Style OutlinedLabelResting = FilledLabelResting;
    internal static readonly Style OutlinedLabelFloating = FilledLabelFloating;
    internal static readonly Style OutlinedLabelRestingError = FilledLabelRestingError;
    internal static readonly Style OutlinedLabelFloatingError = FilledLabelFloatingError;

    // Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt tonalTextFieldColors and
    // tonalOutlinedTextFieldColors: LabelColor, FocusLabelColor and ErrorLabelColor are OnSurfaceVariant, OnSurfaceVariant
    // and Error; disabled label OnSurfaceVariant at 0.38. The filled and outlined tonal fields share them.
    internal static readonly Style TonalLabelResting = TonalLabelStyle(floated: false, error: false);
    internal static readonly Style TonalLabelFloating = TonalLabelStyle(floated: true, error: false);
    internal static readonly Style TonalLabelRestingError = TonalLabelStyle(floated: false, error: true);
    internal static readonly Style TonalLabelFloatingError = TonalLabelStyle(floated: true, error: true);

    // Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt default and tonal supporting colours: standard
    // unfocused/focused OnSurfaceVariant, disabled OnSurface at 0.38; tonal unfocused/focused OnBackground, disabled
    // OnBackground at 0.38; both error colours Error and text style bodySmall.
    internal static readonly Style StandardSupporting = SupportingStyle(MaterialColors.OnSurfaceVariant, MaterialColors.OnSurface);
    internal static readonly Style TonalSupporting = SupportingStyle(MaterialColors.OnBackground, MaterialColors.OnBackground);
    internal static readonly Style StandardError = ErrorStyle(MaterialColors.OnSurface);
    internal static readonly Style TonalError = ErrorStyle(MaterialColors.OnBackground);

    // Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt default and tonal icon colours: leading/trailing
    // OnSurfaceVariant, error trailing Error, disabled standard OnSurface at 0.38 and tonal OnSurfaceVariant at 0.38.
    internal static readonly Style StandardIcon = IconStyle(MaterialColors.OnSurface);
    internal static readonly Style TonalIcon = IconStyle(MaterialColors.OnSurfaceVariant);
    internal static readonly Style StandardErrorIcon = ErrorIconStyle(MaterialColors.OnSurface);
    internal static readonly Style TonalErrorIcon = ErrorIconStyle(MaterialColors.OnSurfaceVariant);

    // Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt default and tonal prefix/suffix colours: standard
    // OnSurfaceVariant in every state, disabled at 0.38; tonal OnSurfaceVariant, focused OnBackground, error
    // OnSurfaceVariant, disabled at 0.38. Both use bodyLarge. TextFieldColors.prefixColor and suffixColor test isError
    // before focused, so a focused tonal field in error keeps OnSurfaceVariant.
    internal static readonly Style StandardAffix = AffixStyle(MaterialColors.OnSurfaceVariant);
    internal static readonly Style TonalAffix = AffixStyle(MaterialColors.OnBackground);
    internal static readonly Style TonalAffixError = AffixStyle(MaterialColors.OnSurfaceVariant);

    private static Style LabelStyle(bool floated, bool error)
    {
        ColorToken resting = error ? MaterialColors.Error : MaterialColors.OnSurfaceVariant;
        ColorToken focus = error ? MaterialColors.Error : MaterialColors.Primary;
        return new Style()
            .TextStyle(floated ? MaterialTypography.BodySmall : MaterialTypography.BodyLarge)
            .Foreground(resting)
            .Focused(s => s.Foreground(focus))
            .Disabled(static s => s.Foreground(MaterialColors.OnSurface).Opacity(0.38f))
            .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsFast);
    }

    private static Style TonalLabelStyle(bool floated, bool error)
    {
        ColorToken color = error ? MaterialColors.Error : MaterialColors.OnSurfaceVariant;
        return new Style()
            .TextStyle(floated ? MaterialTypography.BodySmall : MaterialTypography.BodyLarge)
            .Foreground(color)
            .Hover(s => s.Foreground(color))
            .Focused(s => s.Foreground(color))
            .Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant).Opacity(0.38f))
            .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsFast);
    }

    private static Style SupportingStyle(ColorToken color, ColorToken disabled)
    {
        return new Style()
            .TextStyle(MaterialTypography.BodySmall)
            .Foreground(color)
            .Disabled(s => s.Foreground(disabled).Opacity(0.38f));
    }

    private static Style ErrorStyle(ColorToken disabled)
    {
        return new Style()
            .TextStyle(MaterialTypography.BodySmall)
            .Foreground(MaterialColors.Error)
            .Disabled(s => s.Foreground(disabled).Opacity(0.38f));
    }

    private static Style IconStyle(ColorToken disabled)
    {
        return new Style()
            .Foreground(MaterialColors.OnSurfaceVariant)
            .Disabled(s => s.Foreground(disabled).Opacity(0.38f));
    }

    private static Style ErrorIconStyle(ColorToken disabled)
    {
        return new Style()
            .Foreground(MaterialColors.Error)
            .Disabled(s => s.Foreground(disabled).Opacity(0.38f));
    }

    private static Style AffixStyle(ColorToken focused)
    {
        return new Style()
            .TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialColors.OnSurfaceVariant)
            .Focused(s => s.Foreground(focused))
            .Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant).Opacity(0.38f));
    }
}
