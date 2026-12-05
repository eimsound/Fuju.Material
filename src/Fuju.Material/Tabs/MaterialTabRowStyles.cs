using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


internal static class MaterialTabRowStyles
{
    private static Style? s_primaryTabSelected, s_primaryTabIdle, s_secondaryTabSelected, s_secondaryTabIdle;
    private static Style? s_primaryIndicator, s_secondaryIndicator;
    // Source: ColorLightTokens/ColorDarkTokens.kt Primary and StateTokens.kt hover/pressed alpha.
    private static readonly ColorToken s_primaryHover = ColorToken.Define(
        Color.Hex(0x6750A4).WithAlpha(MaterialStateLayer.Hover), // Source: ColorLightTokens.kt Primary.
        Color.Hex(0xD0BCFF).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent); // Ours: as above.
    // Source: ColorLightTokens/ColorDarkTokens.kt Primary and StateTokens.kt pressed alpha.
    private static readonly ColorToken s_primaryPressed = ColorToken.Define(
        Color.Hex(0x6750A4).WithAlpha(MaterialStateLayer.Pressed), // Source: ColorLightTokens.kt Primary.
        Color.Hex(0xD0BCFF).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent); // Ours: as above.
    // Source: ColorLightTokens/ColorDarkTokens.kt OnSurfaceVariant and StateTokens.kt hover alpha.
    private static readonly ColorToken s_secondaryHover = ColorToken.Define(
        Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Hover), // Source: ColorLightTokens.kt OnSurfaceVariant.
        Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent); // Ours: as above.
    // Source: ColorLightTokens/ColorDarkTokens.kt OnSurfaceVariant and StateTokens.kt pressed alpha.
    private static readonly ColorToken s_secondaryPressed = ColorToken.Define(
        Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Pressed), // Source: ColorLightTokens.kt OnSurfaceVariant.
        Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent); // Ours: as above.

    internal static Style Tab(bool selected, MaterialTabKind kind) => kind == MaterialTabKind.Primary
        ? selected ? s_primaryTabSelected ??= BuildTab(s_primaryHover, s_primaryPressed) : s_primaryTabIdle ??= BuildTab(s_secondaryHover, s_secondaryPressed)
        : selected ? s_secondaryTabSelected ??= BuildTab(s_secondaryHover, s_secondaryPressed) : s_secondaryTabIdle ??= BuildTab(s_secondaryHover, s_secondaryPressed);

    internal static Style Indicator(ColorToken color, bool primary) => primary
        ? s_primaryIndicator ??= BuildIndicator(color)
        : s_secondaryIndicator ??= BuildIndicator(color);

    private static Style BuildTab(ColorToken hover, ColorToken pressed)
    {
        var style = new Style().CornerRadius(0).FocusVisible(static s => s.FocusVisual())
            .Transition(StyleProperties.Background, MaterialMotion.EffectsFast)
            .Hover(s => s.Background(hover)).Pressed(s => s.Background(pressed))
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));
        style.Freeze();
        return style;
    }

    private static Style BuildIndicator(ColorToken color)
    {
        var style = new Style().Background(color).CornerRadius(MaterialCorners.Full);
        style.Freeze();
        return style;
    }
}
