using Fuju.Animation;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Shared lazily-created styles for Material icon buttons.</summary>
/// <remarks>
/// Role pairings follow IconButtonDefaults.kt and the StandardIconButtonTokens, FilledIconButtonTokens,
/// FilledTonalIconButtonTokens and OutlinedIconButtonTokens of androidx.compose.material3 1.5.0. A momentary standard or
/// outlined icon button has no content role of its own: <c>iconButtonColors()</c> and <c>outlinedIconButtonColors()</c>
/// read <c>LocalContentColor</c>, so it takes the foreground it inherits, and the outlined one's border is that colour
/// too (<c>outlinedIconButtonBorder</c>). The standard and outlined toggles take the Vibrant sets, which are the default
/// arguments of the <c>IconToggleButton</c> and <c>OutlinedIconToggleButton</c> overloads that take
/// <c>IconToggleButtonShapes</c>, the ones whose shapes these buttons morph between.
/// </remarks>
public static class MaterialIconButtonStyles
{
    // Source: Compose internal/Elevation.kt DefaultIncomingSpec/DefaultOutgoingSpec.
    private static readonly Motion ElevationIn = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt DefaultIncomingSpec.
    private static readonly Motion ElevationOut =
        Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0.00f, 0.60f, 1.00f)); // Source: internal/Elevation.kt DefaultOutgoingSpec/OutgoingSpecEasing.

    // Source: IconButtonDefaults.kt, outlinedIconButtonVibrantBorder(enabled = false): OutlinedIconButtonTokens.OutlineColor
    // (outlineVariant) at OutlinedIconButtonTokens.DisabledOpacity (0.38).
    // Ours: the alpha is fixed here because a Fuju colour token cannot follow another token at an opacity; a theme's
    // override of the outline-variant role therefore does not carry into the disabled outline.
    private static readonly ColorToken DisabledOutline = ColorToken.Define(
        Color.Hex(0xCAC4D0).WithAlpha(0.38f),
        Color.Hex(0x49454F).WithAlpha(0.38f),
        HighContrastRole.GrayText);

    private static readonly Style?[] s_styles = new Style?[5 * 5 * 2 * 2 * 2];

    /// <summary>The shared style of one treatment, size, shape and checked state.</summary>
    public static Style For(MaterialButtonVariant variant, MaterialIconButtonSize size, MaterialIconButtonShape shape, bool toggle, bool checkedState)
    {
        int index = ((((int)variant * 5 + (int)size) * 2 + (int)shape) * 2 + (toggle ? 1 : 0)) * 2 + (checkedState ? 1 : 0);
        return s_styles[index] ??= Build(variant, size, shape, toggle, checkedState);
    }

    /// <summary>
    /// The icon and state-layer role of a treatment, or no token for a momentary standard or outlined button, which takes
    /// the foreground it inherits.
    /// </summary>
    public static ColorToken Content(MaterialButtonVariant variant, bool toggle, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Elevated => isChecked ? MaterialColors.OnPrimary : MaterialColors.Primary,
        // Source: IconButtonDefaults.kt, defaultIconButtonColors(localContentColor) and
        // defaultOutlinedIconButtonColors(localContentColor): contentColor = LocalContentColor.current.
        MaterialButtonVariant.Text or MaterialButtonVariant.Outlined when !toggle => default,
        // Source: IconButtonDefaults.kt, defaultIconToggleButtonVibrantColors and
        // defaultOutlinedIconToggleButtonVibrantColors.
        MaterialButtonVariant.Text => isChecked ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant,
        MaterialButtonVariant.Filled when toggle && !isChecked => MaterialColors.OnSurfaceVariant,
        MaterialButtonVariant.FilledTonal when toggle && isChecked => MaterialColors.OnSecondary,
        MaterialButtonVariant.Outlined when toggle && isChecked => MaterialColors.InverseOnSurface,
        MaterialButtonVariant.Outlined => MaterialColors.OnSurfaceVariant,
        MaterialButtonVariant.FilledTonal => MaterialColors.OnSecondaryContainer,
        _ => MaterialColors.OnPrimary,
    };

    /// <summary>The container role of a treatment, or no token for a transparent one.</summary>
    public static ColorToken Container(MaterialButtonVariant variant, bool toggle, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Elevated => isChecked ? MaterialColors.Primary : MaterialColors.SurfaceContainerLow,
        MaterialButtonVariant.Filled when !toggle || isChecked => MaterialColors.Primary,
        MaterialButtonVariant.Filled when toggle => MaterialColors.SurfaceContainer,
        MaterialButtonVariant.FilledTonal when toggle && !isChecked => MaterialColors.SecondaryContainer,
        MaterialButtonVariant.FilledTonal when toggle && isChecked => MaterialColors.Secondary,
        MaterialButtonVariant.FilledTonal => MaterialColors.SecondaryContainer,
        MaterialButtonVariant.Outlined when toggle && isChecked => MaterialColors.InverseSurface,
        _ => default,
    };

    /// <summary>The role a disabled treatment's fill is drawn in, or no token for a transparent one.</summary>
    public static ColorToken DisabledFill(MaterialButtonVariant variant, bool toggle) => variant switch
    {
        MaterialButtonVariant.Elevated or MaterialButtonVariant.Filled or MaterialButtonVariant.FilledTonal => MaterialColors.OnSurface,
        // Source: IconButtonDefaults.kt, defaultOutlinedIconToggleButtonVibrantColors and defaultIconButtonColors:
        // disabledContainerColor = Color.Transparent for the outlined and standard treatments, toggles included.
        _ => default,
    };

    private static Style Build(MaterialButtonVariant variant, MaterialIconButtonSize size, MaterialIconButtonShape shape, bool toggle, bool isChecked)
    {
        MaterialIconButtonMetrics m = MaterialIconButtonMetrics.For(size);
        float rest = shape == MaterialIconButtonShape.Round
            ? toggle && isChecked ? m.SelectedRoundCorner : m.Height / 2
            : toggle && isChecked ? m.Height / 2 : m.SquareCorner;
        ColorToken container = Container(variant, toggle, isChecked);
        // Source: IconButtonDefaults.shapeForInteraction. The pressed shape is the node's morph (IconButtonMorph), not a
        // state style: a state corner radius would override the animated shape a split button or a connected group sets
        // on this surface, so the container and the state layer would no longer share one outline.
        ColorToken content = Content(variant, toggle, isChecked);
        var style = new Style().CornerRadius(rest);
        if (content.IsDefined)
        {
            style.Foreground(content);
        }
        if (container.IsDefined)
        {
            style.Background(container);
        }
        if (variant == MaterialButtonVariant.Elevated)
        {
            // Source: ElevatedButtonTokens level 1, hovered level 2, pressed level 1. Ours: desktop two-layer shadow approximation.
            Elevation level1 = new(
                new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: desktop shadow layers approximate token level 1.
                new Shadow(1, 3, new Color(0, 0, 0, 0.15f))); // Ours: as above.
            Elevation level2 = new(
                new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: desktop shadow layers approximate token level 2.
                new Shadow(2, 6, new Color(0, 0, 0, 0.15f))); // Ours: as above.
            style.Shadow(level1)
                .Transition(StyleProperties.Shadow, ElevationOut)
                .Hover(s => s.Shadow(level2).Transition(StyleProperties.Shadow, ElevationIn))
                .Pressed(s => s.Shadow(level1).Transition(StyleProperties.Shadow, ElevationIn));
        }
        // Source: IconButtonDefaults.kt, outlinedIconToggleButtonVibrantBorder(enabled, checked): none while checked,
        // else OutlinedIconButtonTokens.OutlineColor, at DisabledOpacity while disabled. The momentary outlined button's
        // border is its content colour and is drawn with its content (MaterialIconButton).
        bool tokenBorder = variant == MaterialButtonVariant.Outlined && toggle && !isChecked;
        if (tokenBorder)
            style.Border(m.OutlineWidth, MaterialColors.OutlineVariant);
        // Source: IconButtonDefaults.kt: disabledContainerColor is transparent or drawn by the ripple's disabled fill, and
        // disabledContentColor is FilledIconButtonTokens/StandardIconButtonTokens/OutlinedIconButtonTokens.DisabledColor
        // (onSurface) at 0.38, or LocalContentColor at 0.38 where the content colour is inherited.
        style.Disabled(s =>
        {
            s.Background(Color.Transparent).Shadow(default);
            if (content.IsDefined)
                s.Foreground(MaterialColors.OnSurface);
            if (tokenBorder)
                s.BorderColor(DisabledOutline);
        });
        style.Freeze();
        return style;
    }
}
