using Fuju.Accessibility;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>A scrim that obscures what is behind a modal surface: Scrim.kt's Scrim, as large as its parent allows.</summary>
internal sealed class MaterialScrim(bool interactive) : Layout
{
    /// <summary>Creates a scrim.</summary>
    /// <remarks>
    /// Source: Scrim.kt, Scrim: `fillMaxSize`, `drawRect(color, alpha = alpha().coerceIn(0f, 1f))`, and with an
    /// <c>onClick</c> a tap and a click action described by <c>contentDescription</c>; without one, neither. The color
    /// is ScrimDefaults.color, ScrimTokens.ContainerColor (Scrim) at ContainerOpacity (0.32).
    /// Ours: a Fuju colour token carries no opacity of its own, so the default role is drawn at 0.32 and a caller's role
    /// as it is. A scrim that can be clicked is a button that takes no focus, named "Dismiss" when it has no
    /// description, where Compose's has no name.
    /// </remarks>
    internal static Node Create(Action? onClick, string? contentDescription, Func<float>? alpha, ColorToken? color)
    {
        if (contentDescription is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(contentDescription);
        float opacity = color is null ? MaterialColors.ScrimOpacity : 1;
        Node scrim = new MaterialScrim(interactive: onClick is not null).Background(color ?? MaterialColors.Scrim);
        if (alpha is not null)
            scrim.Opacity(() => Math.Clamp(alpha(), 0, 1) * opacity);
        else
            scrim.Opacity(opacity);
        if (onClick is null)
            return scrim.AccessibilityHidden();
        return scrim.Clickable(onClick)
            .Focusable(false).TabStop(false)
            .Role(SemanticRole.Button)
            .DefaultName(() => contentDescription ?? MaterialText.SnackbarDismiss);
    }

    /// <inheritdoc/>
    // Source: Scrim.kt: without onClick the scrim has no pointerInput, so a tap reaches what is behind it.
    protected override bool HitsContent(float x, float y) => interactive;

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints) => new(
        float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : constraints.MinWidth,
        float.IsFinite(constraints.MaxHeight) ? constraints.MaxHeight : constraints.MinHeight);
}
