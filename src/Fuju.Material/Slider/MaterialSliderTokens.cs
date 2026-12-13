using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The Material 3 Expressive slider's colours in each interaction state.</summary>
public static class MaterialSliderTokens
{
    /// <summary>Active track and thumb: SliderTokens.ActiveTrackColor and HandleColor, primary.</summary>
    public static readonly ColorToken Active = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.Highlight);
    /// <summary>Inactive track and stop marks: SliderTokens.InactiveTrackColor, secondary container.</summary>
    public static readonly ColorToken Inactive = ColorToken.DefineAlias(MaterialColors.SecondaryContainer, HighContrastRole.ButtonFace);

    // Source: Slider.kt, SliderDefaults.defaultSliderColors: the disabled colours are the on-surface role at the
    // SliderTokens opacities, 0.38 for the active track and the handle and 0.12 for the inactive track, and the handle's
    // is composited over the surface, so the track does not show through it.
    // A colour alias cannot carry an opacity, so each token is the on-surface role itself and <see cref="Resolve"/> applies
    // the opacity where the slider paints; a theme's or a dynamic scheme's OnSurface carries through.
    // Ours: in high contrast the three are the system GrayText role, opaque.
    /// <summary>The disabled active segment's role, drawn at <see cref="DisabledActiveOpacity"/>; GrayText in high contrast.</summary>
    public static readonly ColorToken DisabledActive = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.GrayText);
    /// <summary>The disabled handle's role, drawn at <see cref="DisabledHandleOpacity"/> over the surface; GrayText in high contrast.</summary>
    public static readonly ColorToken DisabledHandle = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.GrayText);
    /// <summary>The disabled inactive segment's and stop marks' role, drawn at <see cref="DisabledInactiveOpacity"/>; GrayText in high contrast.</summary>
    public static readonly ColorToken DisabledInactive = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.GrayText);

    /// <summary>The opacity of the disabled active track, from <c>SliderTokens.DisabledActiveTrackOpacity</c>.</summary>
    public const float DisabledActiveOpacity = 0.38f;
    /// <summary>The opacity of the disabled handle, from <c>SliderTokens.DisabledHandleOpacity</c>.</summary>
    public const float DisabledHandleOpacity = 0.38f;
    /// <summary>The opacity of the disabled inactive track, from <c>SliderTokens.DisabledInactiveTrackOpacity</c>.</summary>
    public const float DisabledInactiveOpacity = 0.12f;

    /// <summary>A disabled colour as the slider draws it in a theme: the role at its opacity, or opaque in high contrast.</summary>
    internal static Color Resolve(Theme theme, ColorToken token, float opacity)
    {
        Color color = theme.Get(token);
        return theme.Variant == ThemeVariant.HighContrast ? color : color.WithAlpha(color.A * opacity);
    }

    /// <summary>The disabled handle's colour: its role at its opacity over the surface, so it is opaque.</summary>
    internal static Color ResolveHandle(Theme theme)
    {
        Color over = Resolve(theme, DisabledHandle, DisabledHandleOpacity);
        Color surface = theme.Get(MaterialColors.Surface);
        float a = over.A;
        return new Color(
            (over.R * a) + (surface.R * (1 - a)),
            (over.G * a) + (surface.G * (1 - a)),
            (over.B * a) + (surface.B * (1 - a)),
            a + (surface.A * (1 - a)));
    }
}
