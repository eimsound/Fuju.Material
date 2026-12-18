using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

internal static class MaterialTabRowStyles
{
    /// <summary>A tab's content colour and how it gets there.</summary>
    internal static Style Tab(ColorToken content, bool selected)
    {
        // Source: Tab.kt, TabTransition: the content colour fades in over MotionSchemeKeyTokens.DefaultEffects when the
        // tab becomes selected and out over FastEffects when it stops being so.
        // Ours: Tab.kt draws a disabled tab exactly as an enabled one. It is dimmed to StateTokens' disabled content
        // opacity here so that a tab that cannot be selected does not look as if it could.
        var style = new Style().Foreground(content)
            .Transition(StyleProperties.Foreground, selected ? MaterialMotionTokens.EffectsDefault : MaterialMotionTokens.EffectsFast)
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));
        style.Freeze();
        return style;
    }
}
