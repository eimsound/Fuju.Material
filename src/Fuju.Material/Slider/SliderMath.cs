using Fuju.Input;

namespace Fuju.Material;


internal static class SliderMath
{
    /// <summary>The value on the tick nearest to <paramref name="value"/>, counted from the minimum; the value itself when continuous.</summary>
    public static double Snap(double value, double minimum, double maximum, int steps)
    {
        value = Math.Clamp(value, minimum, maximum);
        if (steps <= 0)
            return value;
        double interval = (maximum - minimum) / (steps + 1);
        // Source: Slider.kt, snapValueToTick: the ticks are counted from the start of the range, and of two equally near
        // ticks the first one found, the lower, is kept.
        return Math.Clamp(
            minimum + (Math.Ceiling(((value - minimum) / interval) - 0.5) * interval),
            minimum, maximum);
    }

    /// <summary>How far an arrow key moves the value. Source: Slider.kt, slideOnKeyEvents, <c>delta</c>.</summary>
    public static double KeyDelta(double minimum, double maximum, int steps) =>
        Math.Abs(maximum - minimum) / KeySteps(steps);

    /// <summary>How many arrow deltas Page Up and Page Down move. Source: Slider.kt, slideOnKeyEvents, <c>page</c>.</summary>
    public static int KeyPage(int steps) => Math.Clamp(KeySteps(steps) / 10, 1, 10);

    // Source: Slider.kt, slideOnKeyEvents: a continuous slider moves by one percent of its range.
    private static int KeySteps(int steps) => steps > 0 ? steps + 1 : 100;

    // Ours: keys held with Control, Alt or Meta are left for shortcuts, as core's controls leave them.
    private static bool IsShortcut(KeyEventArgs e) =>
        (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0;

    /// <summary>
    /// How far a key steps a slider's value, as Slider.kt's slideOnKeyEvents and rangeSliderOnKeyEvents do: negative
    /// towards the range's start, or <see langword="null"/> for a key that steps nothing.
    /// </summary>
    /// <param name="e">The key press.</param>
    /// <param name="minimum">The range's start.</param>
    /// <param name="maximum">The range's end.</param>
    /// <param name="steps">The interior stops; zero is continuous.</param>
    /// <param name="vertical">Whether the slider runs vertically.</param>
    /// <param name="reverse">Slider.kt's reverseDirection: a horizontal slider in right-to-left layout, or a vertical one that grows upwards.</param>
    /// <param name="rightToLeft">Whether the layout is right-to-left, for the arrows across a vertical slider.</param>
    public static double? KeyStep(KeyEventArgs e, double minimum, double maximum, int steps, bool vertical, bool reverse,
        bool rightToLeft)
    {
        if (IsShortcut(e))
            return null;

        double delta = KeyDelta(minimum, maximum, steps);
        int sign = reverse ? -1 : 1;
        int page = KeyPage(steps);
        switch (e.Key.Named)
        {
            case NamedKey.ArrowRight when !vertical:
            case NamedKey.ArrowDown when vertical:
                return sign * delta;
            case NamedKey.ArrowLeft when !vertical:
            case NamedKey.ArrowUp when vertical:
                return -(sign * delta);
            // Source: Slider.kt, slideOnKeyEvents: a horizontal slider's pages do not turn with the layout direction; a
            // vertical one's follow its arrows.
            case NamedKey.PageUp:
                return vertical ? -(page * sign * delta) : page * delta;
            case NamedKey.PageDown:
                return vertical ? page * sign * delta : -(page * delta);
            // Ours: Slider.kt leaves the arrows across the slider unhandled, for focus movement. Core's Adjustable takes
            // them, as WinUI's slider does, and cannot be told to leave them; so that they do not step on its grid counted
            // from zero, they move by the same delta here, in the directions Adjustable gives them.
            case NamedKey.ArrowUp:
                return delta;
            case NamedKey.ArrowDown:
                return -delta;
            case NamedKey.ArrowRight:
                return (rightToLeft ^ !reverse) ? -delta : delta;
            case NamedKey.ArrowLeft:
                return (rightToLeft ^ !reverse) ? delta : -delta;
            default:
                return null;
        }
    }

    /// <summary>
    /// The value a key asks for, clamped to <paramref name="low"/>..<paramref name="high"/> and not yet snapped, or
    /// <see langword="null"/> for a key that is not the slider's. Home and End ask for those limits, as Slider.kt's
    /// slideOnKeyEvents and rangeSliderOnKeyEvents do.
    /// </summary>
    /// <param name="e">The key press.</param>
    /// <param name="step">What <see cref="KeyStep"/> says of it.</param>
    /// <param name="value">The value now.</param>
    /// <param name="low">The least value the key may reach: the range's start, or the other handle of a range slider.</param>
    /// <param name="high">The greatest value the key may reach.</param>
    public static double? KeyTarget(KeyEventArgs e, double? step, double value, double low, double high)
    {
        if (step is { } amount)
            return Math.Clamp(value + amount, low, high);
        if (IsShortcut(e))
            return null;
        return e.Key.Named switch
        {
            NamedKey.Home => low,
            NamedKey.End => high,
            _ => null,
        };
    }
}
