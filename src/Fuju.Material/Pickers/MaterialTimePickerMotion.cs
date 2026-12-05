using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The motion a time picker's form switch shares, from TimePicker.kt's display-mode transitions.</summary>
internal static class MaterialTimePickerMotion
{
    /// <summary>The form switch: the incoming form fades in on ModeTransitionEnter and the outgoing one fades out on ModeTransitionExit.</summary>
    internal static Node WithModeTransition(this Node node) => node
        .Enter(static s => s.Opacity(0), MaterialTimePickerTokens.ModeTransition)
        .EnterTiming(StyleProperties.Opacity, MaterialTimePickerTokens.ModeTransitionEnter)
        .Exit(static s => s.Opacity(0), MaterialTimePickerTokens.ModeTransition)
        .ExitTiming(StyleProperties.Opacity, MaterialTimePickerTokens.ModeTransitionExit);
}
