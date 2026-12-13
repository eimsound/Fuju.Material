// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

namespace Fuju.Material;

/// <summary>
/// Material's state-layer opacities and the compositing they describe: a state layer is the component's content colour
/// at one of these alphas, drawn over whatever is underneath it, never an opaque colour worked out in advance.
/// </summary>
/// <remarks>
/// <para>
/// Hover 0.08, focus 0.10, pressed 0.10 and dragged 0.16 are androidx.compose.material3 1.5.0's <c>StateTokens.kt</c>.
/// A contained component's disabled content is 0.38 and its disabled container 0.10 (<c>FilledButtonTokens.kt</c>).
/// </para>
/// <para>
/// <see cref="Over"/> keeps the colour's own alpha and multiplies it by the state's, which is what Compose's
/// <c>Color.copy(alpha = alpha * state)</c> does. The renderer then blends the translucent result over the pixels
/// already drawn, so a state layer over an image or another colour shows it through. <see cref="MaterialRipple"/>
/// composites its state layer and ripple the same way, but replaces the content colour's alpha with the state's, as
/// material3-ripple's <c>color.copy(alpha = alpha)</c> does.
/// </para>
/// </remarks>
public static class MaterialStateLayer
{
    // Source: androidx.compose.material3 1.5.0, tokens/StateTokens.kt and tokens/FilledButtonTokens.kt
    // (MaterialTokens.md, "State layers").

    /// <summary>The hover state layer's opacity, 0.08.</summary>
    public const float Hover = 0.08f;

    /// <summary>The focus state layer's opacity, 0.10.</summary>
    public const float Focus = 0.10f;

    /// <summary>The press indication's opacity, 0.10: the ripple's alpha at its fullest.</summary>
    public const float Pressed = 0.10f;

    /// <summary>The dragged state layer's opacity, 0.16.</summary>
    public const float Dragged = 0.16f;

    /// <summary>The opacity of disabled content, 0.38.</summary>
    public const float Disabled = 0.38f;

    /// <summary>The opacity of a disabled contained component's fill, 0.10.</summary>
    public const float DisabledContainer = 0.10f;

    /// <summary>
    /// <paramref name="color"/> at <paramref name="opacity"/>, keeping the colour's own alpha: the value of a state
    /// layer, drawn over what is underneath rather than blended into it here.
    /// </summary>
    /// <param name="color">The role colour of the layer, usually the component's content colour.</param>
    /// <param name="opacity">One of the constants of this class.</param>
    public static Color Over(Color color, float opacity) => color.WithAlpha(color.A * Math.Clamp(opacity, 0, 1));
}
