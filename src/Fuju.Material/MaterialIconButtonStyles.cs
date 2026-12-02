using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Shared lazily-created styles for Material icon buttons.</summary>
/// <remarks>Role pairings follow IconButtonDefaults.kt and the StandardIconButtonTokens, FilledIconButtonTokens,
/// FilledTonalIconButtonTokens and OutlinedIconButtonTokens at the pinned AndroidX revision.</remarks>
internal static class MaterialIconButtonStyles
{
    private static readonly Style?[] s_styles = new Style?[5 * 5 * 2 * 2 * 2];

    public static Style For(MaterialButtonVariant variant, MaterialIconButtonSize size, MaterialIconButtonShape shape, bool toggle, bool checkedState)
    {
        int index = ((((int)variant * 5 + (int)size) * 2 + (int)shape) * 2 + (toggle ? 1 : 0)) * 2 + (checkedState ? 1 : 0);
        return s_styles[index] ??= Build(variant, size, shape, toggle, checkedState);
    }

    public static ColorToken Content(MaterialButtonVariant variant, bool toggle, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Text => toggle && isChecked ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant,
        MaterialButtonVariant.Filled when toggle && !isChecked => MaterialColors.OnSurfaceVariant,
        MaterialButtonVariant.FilledTonal when toggle && isChecked => MaterialColors.OnSecondary,
        MaterialButtonVariant.Outlined when toggle && isChecked => MaterialColors.InverseOnSurface,
        MaterialButtonVariant.Outlined => MaterialColors.OnSurfaceVariant,
        MaterialButtonVariant.FilledTonal => MaterialColors.OnSecondaryContainer,
        _ => MaterialColors.OnPrimary,
    };

    public static ColorToken Container(MaterialButtonVariant variant, bool toggle, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Filled when !toggle || isChecked => MaterialColors.Primary,
        MaterialButtonVariant.Filled when toggle => MaterialColors.SurfaceContainer,
        MaterialButtonVariant.FilledTonal when toggle && !isChecked => MaterialColors.SecondaryContainer,
        MaterialButtonVariant.FilledTonal when toggle && isChecked => MaterialColors.Secondary,
        MaterialButtonVariant.FilledTonal => MaterialColors.SecondaryContainer,
        MaterialButtonVariant.Outlined when toggle && isChecked => MaterialColors.InverseSurface,
        _ => default,
    };

    public static ColorToken DisabledFill(MaterialButtonVariant variant, bool toggle) => variant switch
    {
        MaterialButtonVariant.Filled or MaterialButtonVariant.FilledTonal => MaterialColors.OnSurface,
        MaterialButtonVariant.Outlined when toggle => MaterialColors.OnSurface,
        _ => default,
    };

    private static Style Build(MaterialButtonVariant variant, MaterialIconButtonSize size, MaterialIconButtonShape shape, bool toggle, bool isChecked)
    {
        MaterialIconButtonMetrics m = MaterialIconButtonMetrics.For(size);
        float rest = shape == MaterialIconButtonShape.Round
            ? toggle && isChecked ? m.SelectedRoundCorner : m.Height / 2
            : toggle && isChecked ? m.Height / 2 : m.SquareCorner;
        ColorToken container = Container(variant, toggle, isChecked);
        // Source: IconButtonDefaults.shapeForInteraction uses MotionSchemeKeyTokens.DefaultEffects.
        var style = new Style().Foreground(Content(variant, toggle, isChecked)).CornerRadius(rest)
            .Transition(StyleProperties.CornerRadii, MaterialMotion.EffectsDefault)
            .Pressed(s => s.CornerRadius(m.PressedCorner));
        if (container.IsDefined) style.Background(container);
        if (variant == MaterialButtonVariant.Outlined && !(toggle && isChecked))
            style.Border(m.OutlineWidth, MaterialColors.OutlineVariant);
        style.Disabled(static s => s.Background(Color.Transparent).Foreground(MaterialColors.OnSurface).Opacity(MaterialStateLayer.Disabled));
        style.Freeze();
        return style;
    }
}
