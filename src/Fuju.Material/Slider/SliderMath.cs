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

    /// <summary>
    /// What a key does to a slider's value, as Slider.kt's slideOnKeyEvents and rangeSliderOnKeyEvents do: the value the
    /// key asks for, clamped to <paramref name="low"/>..<paramref name="high"/> and not yet snapped, or
    /// <see langword="null"/> for a key that is not the slider's.
    /// </summary>
    /// <param name="e">The key press.</param>
    /// <param name="value">The value now.</param>
    /// <param name="minimum">The range's start.</param>
    /// <param name="maximum">The range's end.</param>
    /// <param name="steps">The interior stops; zero is continuous.</param>
    /// <param name="vertical">Whether the slider runs vertically.</param>
    /// <param name="reverse">Slider.kt's reverseDirection: a horizontal slider in right-to-left layout, or a vertical one that grows upwards.</param>
    /// <param name="rightToLeft">Whether the layout is right-to-left, for the arrows across a vertical slider.</param>
    /// <param name="low">The least value the key may reach: the range's start, or the other handle of a range slider.</param>
    /// <param name="high">The greatest value the key may reach.</param>
    public static double? KeyTarget(KeyEventArgs e, double value, double minimum, double maximum, int steps, bool vertical,
        bool reverse, bool rightToLeft, double low, double high)
    {
        // Ours: keys held with Control, Alt or Meta are left for shortcuts, as core's controls leave them.
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            return null;

        double delta = KeyDelta(minimum, maximum, steps);
        int sign = reverse ? -1 : 1;
        int page = KeyPage(steps);
        double target;
        switch (e.Key.Named)
        {
            case NamedKey.Home:
                target = low;
                break;
            case NamedKey.End:
                target = high;
                break;
            case NamedKey.ArrowRight when !vertical:
                target = value + (sign * delta);
                break;
            case NamedKey.ArrowLeft when !vertical:
                target = value - (sign * delta);
                break;
            case NamedKey.ArrowUp when vertical:
                target = value - (sign * delta);
                break;
            case NamedKey.ArrowDown when vertical:
                target = value + (sign * delta);
                break;
            // Source: Slider.kt, slideOnKeyEvents: a horizontal slider's pages do not turn with the layout direction; a
            // vertical one's follow its arrows.
            case NamedKey.PageUp:
                target = vertical ? value - (page * sign * delta) : value + (page * delta);
                break;
            case NamedKey.PageDown:
                target = vertical ? value + (page * sign * delta) : value - (page * delta);
                break;
            // Ours: Slider.kt leaves the arrows across the slider unhandled, for focus movement. Core's Adjustable takes
            // them, as WinUI's slider does, and cannot be told to leave them; so that they do not step on its grid counted
            // from zero, they move by the same delta here, in the directions Adjustable gives them.
            case NamedKey.ArrowUp:
                target = value + delta;
                break;
            case NamedKey.ArrowDown:
                target = value - delta;
                break;
            case NamedKey.ArrowRight:
                target = value + ((rightToLeft ^ !reverse) ? -delta : delta);
                break;
            case NamedKey.ArrowLeft:
                target = value + ((rightToLeft ^ !reverse) ? delta : -delta);
                break;
            default:
                return null;
        }

        return Math.Clamp(target, low, high);
    }
}
