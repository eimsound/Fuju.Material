using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The motion a time picker's form switch shares, from TimePicker.kt's display-mode transitions.</summary>
internal static class MaterialTimePickerMotion
{
    /// <summary>The form switch: the incoming form fades in as the outgoing one fades out.</summary>
    // Source: TimePicker.kt, ClockFace: Crossfade with MotionSchemeKeyTokens.DefaultEffects, both ways.
    internal static Node WithModeTransition(this Node node) => node
        .Enter(static s => s.Opacity(0), MaterialMotionTokens.EffectsDefault)
        .Exit(static s => s.Opacity(0), MaterialMotionTokens.EffectsDefault);
}
