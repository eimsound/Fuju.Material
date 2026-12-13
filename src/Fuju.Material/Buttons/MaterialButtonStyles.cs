// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The button treatments' colour pairs, disabled colours, borders and elevations, as the shared styles a Material
/// button applies to its drawn surface.
/// </summary>
/// <remarks>
/// The values are androidx.compose.material3 1.5.0's <c>ButtonDefaults</c> and <c>ToggleButtonDefaults</c> colour
/// sets and the button tokens they read (<c>FilledButtonTokens.kt</c>, <c>ElevatedButtonTokens.kt</c>,
/// <c>FilledTonalButtonTokens.kt</c> for the momentary tonal button and <c>TonalButtonTokens.kt</c> for the tonal
/// toggle, <c>OutlinedButtonTokens.kt</c> and <c>TextButtonTokens.kt</c>). The state layers are
/// not here: <see cref="MaterialRipple"/> draws them in the content colour, and the disabled container fill is drawn
/// there too so that it follows a theme's override of the roles.
/// </remarks>
public static class MaterialButtonStyles
{
    // Source: androidx.compose.material3 1.5.0, ButtonDefaults.buttonColors, elevatedButtonColors,
    // filledTonalButtonColors, outlinedButtonColors and textButtonColors, and ToggleButtonDefaults.colors with its
    // Elevated/FilledTonal/Outlined counterparts.
    private const float ElevatedDisabledContainerOpacity = 0.10f;
    private const float FilledDisabledContainerOpacity = 0.10f;
    private const float FilledTonalDisabledContainerOpacity = 0.12f;
    // Source: ToggleButton.kt, defaultFilledTonalToggleButtonColors: TonalButtonTokens.DisabledContainerOpacity, where
    // the momentary tonal button reads FilledTonalButtonTokens (0.12).
    private const float FilledTonalToggleDisabledContainerOpacity = 0.10f;
    private const float OutlinedToggleDisabledContainerOpacity = 0.10f;

    // Source: androidx.compose.material3 1.5.0, internal/Elevation.kt: an elevation change into hover, press, focus
    // or drag takes 120 ms on FastOutSlowInEasing; away from them 150 ms on cubic-bezier(0.4, 0, 0.6, 1). Fuju times a
    // change into a state from that state's layer and a change back from the node's own transition, so the own
    // transition is the 150 ms outgoing one and the layers carry the 120 ms incoming one. A hover's exit therefore
    // takes 150 ms where Compose uses the hovered outgoing 120 ms; the other exits match.
    private static readonly Motion ElevationIn = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
    private static readonly Motion ElevationOut =
        Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0.00f, 0.60f, 1.00f)); // Source: internal/Elevation.kt, DefaultOutgoingSpec and OutgoingSpecEasing.

    // Ours: Compose hands an elevation level (1 or 3 logical pixels) to the platform's shadow. Fuju's shadow primitive
    // draws two blurred copies of the shape, so the two-layer shadow Material shows on the desktop is described here:
    // a soft ambient shadow of 30 % black and a directional one of 15 % black, offset and blurred by the level's
    // depth. Raster parity with a real capture is not claimed.
    private static readonly Elevation Level1 = new(
        new Shadow(0, 2, Black(0.30f)),
        new Shadow(1, 3, Black(0.15f)));

    private static readonly Elevation Level2 = new(
        new Shadow(0, 2, Black(0.30f)),
        new Shadow(2, 6, Black(0.15f)));

    private static readonly Elevation NoElevation = default;

    // Source: androidx.compose.material3 1.5.0, ButtonDefaults.outlinedButtonBorder(enabled = false):
    // OutlinedButtonTokens.OutlineColor (outlineVariant) at OutlinedButtonTokens.DisabledContainerOpacity (0.10).
    // Ours: the alpha is fixed here because a Fuju colour token cannot follow another token at an opacity; a theme's
    // override of the outline role therefore does not carry into the disabled outline.
    private static readonly ColorToken DisabledOutline = ColorToken.Define(
        Color.Hex(0xCAC4D0).WithAlpha(0.10f),
        Color.Hex(0x49454F).WithAlpha(0.10f),
        HighContrastRole.GrayText);

    private static readonly Style?[] s_styles = new Style?[5 * 5 * 3];

    /// <summary>The shared style of one treatment, size and checked state.</summary>
    public static Style For(MaterialButtonVariant variant, MaterialButtonSize size, bool toggle, bool isChecked)
    {
        int kind = !toggle ? 0 : isChecked ? 2 : 1;
        int index = (((int)variant * 5) + (int)size) * 3 + kind;
        return s_styles[index] ??= Build(variant, size, toggle, isChecked);
    }

    /// <summary>The container role of a treatment, or no token for a transparent one.</summary>
    public static ColorToken Container(MaterialButtonVariant variant, bool toggle, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Elevated => isChecked ? MaterialColors.Primary : MaterialColors.SurfaceContainerLow,
        MaterialButtonVariant.Filled => isChecked || !toggle ? MaterialColors.Primary : MaterialColors.SurfaceContainer,
        MaterialButtonVariant.FilledTonal => isChecked ? MaterialColors.Secondary : MaterialColors.SecondaryContainer,
        MaterialButtonVariant.Outlined => isChecked ? MaterialColors.InverseSurface : default,
        _ => default,
    };

    /// <summary>
    /// The content role of a treatment: the label, the icon and the state layers. The text button's role is the
    /// primary colour, which is what <c>ButtonDefaults.defaultTextButtonColors</c> resolves (its token file still says
    /// <c>onSurfaceVariant</c>; upstream marks that value as awaiting correction).
    /// </summary>
    public static ColorToken Content(MaterialButtonVariant variant, bool toggle, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Elevated => isChecked ? MaterialColors.OnPrimary : MaterialColors.Primary,
        MaterialButtonVariant.Filled => isChecked || !toggle ? MaterialColors.OnPrimary : MaterialColors.OnSurfaceVariant,
        MaterialButtonVariant.FilledTonal => isChecked ? MaterialColors.OnSecondary : MaterialColors.OnSecondaryContainer,
        MaterialButtonVariant.Outlined => isChecked ? MaterialColors.InverseOnSurface : MaterialColors.OnSurfaceVariant,
        _ => MaterialColors.Primary,
    };

    /// <summary>The content role of a disabled momentary treatment, before <see cref="MaterialStateLayer.Disabled"/>.</summary>
    public static ColorToken DisabledContent(MaterialButtonVariant variant) => DisabledContent(variant, toggle: false);

    /// <summary>The content role of a disabled treatment, before <see cref="MaterialStateLayer.Disabled"/>.</summary>
    /// <remarks>
    /// Source: Button.kt, defaultFilledTonalButtonColors reads FilledTonalButtonTokens.DisabledLabelTextColor (onSurface);
    /// ToggleButton.kt, defaultFilledTonalToggleButtonColors reads TonalButtonTokens.DisabledLabelTextColor
    /// (onSurfaceVariant), as every other treatment's tokens say.
    /// </remarks>
    public static ColorToken DisabledContent(MaterialButtonVariant variant, bool toggle) => variant switch
    {
        MaterialButtonVariant.FilledTonal when !toggle => MaterialColors.OnSurface,
        _ => MaterialColors.OnSurfaceVariant,
    };

    /// <summary>
    /// The role a contained treatment's disabled fill is drawn in, or no token for a transparent treatment; see
    /// <see cref="MaterialRipple.DisabledFill"/>.
    /// </summary>
    public static ColorToken DisabledFill(MaterialButtonVariant variant, bool toggle) => variant switch
    {
        MaterialButtonVariant.Elevated or MaterialButtonVariant.Filled or MaterialButtonVariant.FilledTonal => MaterialColors.OnSurface,
        MaterialButtonVariant.Outlined when toggle => MaterialColors.OutlineVariant,
        _ => default,
    };

    /// <summary>The opacity of a contained treatment's disabled fill.</summary>
    public static float DisabledFillOpacity(MaterialButtonVariant variant, bool toggle) => variant switch
    {
        MaterialButtonVariant.Elevated => ElevatedDisabledContainerOpacity,
        MaterialButtonVariant.Filled => FilledDisabledContainerOpacity,
        MaterialButtonVariant.FilledTonal => toggle ? FilledTonalToggleDisabledContainerOpacity : FilledTonalDisabledContainerOpacity,
        MaterialButtonVariant.Outlined when toggle => OutlinedToggleDisabledContainerOpacity,
        _ => 0,
    };

    private static Style Build(MaterialButtonVariant variant, MaterialButtonSize size, bool toggle, bool isChecked)
    {
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        ColorToken container = Container(variant, toggle, isChecked);
        ColorToken content = Content(variant, toggle, isChecked);
        var style = new Style().Foreground(content);
        if (container.IsDefined)
            style.Background(container);

        if (variant == MaterialButtonVariant.Outlined)
        {
            if (toggle && isChecked)
            {
                style.Border(0, Color.Transparent)
                    .Transition(StyleProperties.BorderWidths, MaterialMotion.SpatialFast)
                    .Transition(StyleProperties.BorderColor, MaterialMotion.EffectsDefault);
            }
            else
            {
                style.Border(metrics.OutlineWidth, MaterialColors.OutlineVariant);
                if (toggle)
                {
                    style.Transition(StyleProperties.BorderWidths, MaterialMotion.SpatialFast)
                        .Transition(StyleProperties.BorderColor, MaterialMotion.EffectsDefault);
                }
            }
        }

        switch (variant)
        {
            case MaterialButtonVariant.Elevated:
                style.Shadow(Level1)
                    .Transition(StyleProperties.Shadow, ElevationOut)
                    .Hover(static s => s.Shadow(Level2).Transition(StyleProperties.Shadow, ElevationIn))
                    .Pressed(static s => s.Shadow(Level1).Transition(StyleProperties.Shadow, ElevationIn))
                    .FocusVisible(static s => s.Shadow(Level1).Transition(StyleProperties.Shadow, ElevationIn));
                break;
            case MaterialButtonVariant.Filled:
            case MaterialButtonVariant.FilledTonal:
                FilledElevation(style);
                break;
        }

        // Source: the disabled container role from each treatment's tokens; the container is drawn by the ripple at
        // its token opacity, so the surface itself is transparent while disabled. Compose snaps elevation into the
        // disabled state; a zero-duration transition does that.
        style.Disabled(s =>
        {
            s.Background(Color.Transparent)
                .Foreground(DisabledContent(variant, toggle))
                .Shadow(NoElevation)
                .Transition(StyleProperties.Shadow, Motion.Milliseconds(0)); // Ours: Compose snaps elevation into disabled.
            if (variant == MaterialButtonVariant.Outlined)
                s.BorderColor(DisabledOutline);
        });

        return style;
    }

    /// <summary>
    /// Adds the filled button's elevation per state to a style: none at rest, pressed and focused, level 1 hovered.
    /// </summary>
    /// <remarks>Source: FilledButtonTokens.kt, ContainerElevation, HoveredContainerElevation, PressedContainerElevation and FocusedContainerElevation.</remarks>
    internal static Style FilledElevation(Style style) =>
        style.Transition(StyleProperties.Shadow, ElevationOut)
            .Hover(static s => s.Shadow(Level1).Transition(StyleProperties.Shadow, ElevationIn))
            .Pressed(static s => s.Shadow(NoElevation).Transition(StyleProperties.Shadow, ElevationIn))
            .FocusVisible(static s => s.Shadow(NoElevation).Transition(StyleProperties.Shadow, ElevationIn));

    private static Color Black(float opacity) => new(0, 0, 0, opacity);
}
