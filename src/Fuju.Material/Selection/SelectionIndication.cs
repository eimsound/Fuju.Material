using Fuju.Animation;

namespace Fuju.Material;

/// <summary>What the checkbox, the radio button and the switch share: the label, unbounded ripple and colour fade.</summary>
internal static class SelectionIndication
{
    // Ours: the optional label and control share one target. In a bounded row, wrap the text in
    // the space after the indicator. With no width limit, the row keeps its natural width.
    internal static TextNode Label(string text) => UI.Text(text).Padding(start: 8).Wrap().Grow();

    /// <summary>
    /// The ripple of a 40 px state layer around a control drawn inside it, following the row that takes the input.
    /// </summary>
    // Source: Checkbox.kt, CheckboxImpl; RadioButton.kt, RadioButtonImpl; Switch.kt, SwitchImpl: each asks for
    // ripple(bounded = false, radius = StateLayerSize / 2) with no colour, which is the content colour where the control
    // stands. The row's own foreground is OnSurface, so that is the colour here.
    internal static MaterialRipple Create(float stateLayerSize, float extent, Func<CornerRadii>? focusRingShape = null,
        bool followsFocus = true) =>
        new(MaterialColors.OnSurface, MaterialCorners.Full)
        {
            Bounded = false,
            Radius = stateLayerSize / 2,
            UnboundedExtent = extent,
            FocusRingShape = focusRingShape,
            FollowsFocus = followsFocus,
        };

    /// <summary>
    /// Starts the ripple when the row is pressed, by the pointer or by a key, and ends it when the press does. The
    /// ripple was wrapped around a node that is not the row, so it attaches no press handling of its own.
    /// </summary>
    internal static void FollowPress(MaterialRipple ripple, Node source)
    {
        bool shown = false;
        ripple.InteractionChanged = () =>
        {
            bool pressed = source.IsEffectivelyEnabled &&
                source.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
            if (pressed == shown)
                return;
            shown = pressed;
            if (pressed)
                ripple.Press(default); // An unbounded ripple starts at its centre.
            else
                ripple.Release();
        };
    }

    /// <summary>One colour over another, both straight alpha.</summary>
    // Source: Color.kt, Color.compositeOver.
    internal static Color Over(Color color, Color background)
    {
        float a = color.A;
        float outA = a + (background.A * (1 - a));
        if (!(outA > 0))
            return Color.Transparent;
        return new Color(
            ((color.R * a) + (background.R * background.A * (1 - a))) / outA,
            ((color.G * a) + (background.G * background.A * (1 - a))) / outA,
            ((color.B * a) + (background.B * background.A * (1 - a))) / outA,
            outA);
    }

    // Ours: the fade runs in premultiplied sRGB, as Fuju's own animated colours do, where animateColorAsState runs in
    // Oklab.
    internal static Color Mix(Color from, Color to, float amount)
    {
        float t = Math.Clamp(amount, 0, 1);
        float a = from.A + ((to.A - from.A) * t);
        if (!(a > 0))
            return Color.Transparent;
        float r = (from.R * from.A) + (((to.R * to.A) - (from.R * from.A)) * t);
        float g = (from.G * from.A) + (((to.G * to.A) - (from.G * from.A)) * t);
        float b = (from.B * from.A) + (((to.B * to.A) - (from.B * from.A)) * t);
        return new Color(r / a, g / a, b / a, a);
    }
}

/// <summary>
/// A colour that fades from what was last painted to the colour its state asks for, as <c>animateColorAsState</c> does.
/// The target is resolved from the theme each time it is painted, so only the fade's progress is kept.
/// </summary>
internal sealed class ColorFade
{
    private readonly Animated<float> _progress = Animated.Create(1f);
    private Color _from;
    private Color _shown;
    private bool _painted;

    /// <summary>Starts a fade from the colour on show to whatever the next paint asks for.</summary>
    public void Restart(Spring motion)
    {
        if (!_painted)
            return;
        _from = _shown;
        _progress.SnapTo(0);
        _ = _progress.AnimateTo(1, motion);
    }

    /// <summary>The colour to paint now. Reading it is tracked by the canvas that paints.</summary>
    /// <param name="target">The colour the state asks for.</param>
    /// <param name="animate">Whether a running fade applies; a disabled control takes its colour at once.</param>
    public Color Read(Color target, bool animate = true)
    {
        float progress = _progress.Value;
        Color color = !_painted || !animate || progress >= 1 ? target : SelectionIndication.Mix(_from, target, progress);
        _shown = color;
        _painted = true;
        return color;
    }
}
