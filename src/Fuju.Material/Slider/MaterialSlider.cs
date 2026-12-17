using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive continuous, discrete and range sliders, horizontal or vertical, in five sizes.</summary>
public static class MaterialSlider
{
    /// <summary>Creates a horizontal slider. <paramref name="steps"/> counts permitted interior values; zero is continuous.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">
    /// A geometry of the caller's own; it replaces <paramref name="size"/> entirely, so a slider can keep a size's track
    /// and ask for a different handle, <c>For(size).With(handleLength: 60)</c>.
    /// </param>
    internal static MaterialSliderNode Create(Func<double> value, Action<double> setValue, double minimum = 0,
        double maximum = 1, int steps = 0, string? name = null, MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        new(value, setValue, minimum, maximum, steps, name, Orientation.Horizontal, topToBottom: true,
            centered: false, metrics ?? MaterialSliderMetrics.For(size));

    /// <summary>Creates a horizontal slider whose active track extends from the physical midpoint to its handle.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    internal static MaterialSliderNode Centered(Func<double> value, Action<double> setValue, double minimum = -1,
        double maximum = 1, int steps = 0, string? name = null, MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        new(value, setValue, minimum, maximum, steps, name, Orientation.Horizontal, topToBottom: true,
            centered: true, metrics ?? MaterialSliderMetrics.For(size));

    /// <summary>Creates a vertical slider, the size of a handle long.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="topToBottom">Whether the minimum is at the top, as Compose's <c>topToBottom</c>: the value grows downwards, and the up arrow lowers it.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    internal static MaterialSliderNode CreateVertical(Func<double> value, Action<double> setValue, double minimum = 0,
        double maximum = 1, int steps = 0, string? name = null, bool topToBottom = true,
        MaterialSliderSize size = MaterialSliderSize.XSmall, MaterialSliderMetrics? metrics = null) =>
        new(value, setValue, minimum, maximum, steps, name, Orientation.Vertical, topToBottom, centered: false,
            metrics ?? MaterialSliderMetrics.For(size));

    /// <summary>Creates a horizontal range slider with two ordered handles, which may meet and never cross.</summary>
    /// <param name="start">Reads the lower value.</param>
    /// <param name="setStart">Writes the lower value.</param>
    /// <param name="end">Reads the upper value.</param>
    /// <param name="setEnd">Writes the upper value.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="startName">Accessible name of the lower handle.</param>
    /// <param name="endName">Accessible name of the upper handle.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    internal static MaterialRangeSliderNode Range(Func<double> start, Action<double> setStart, Func<double> end,
        Action<double> setEnd, double minimum = 0, double maximum = 1, int steps = 0, string? startName = null,
        string? endName = null, MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        new(start, setStart, end, setEnd, minimum, maximum, steps, startName, endName, metrics ?? MaterialSliderMetrics.For(size));

    // Source: Slider.kt, sliderTapModifier and TapGestureDetector.kt, waitForUpOrCancellation.
    // Ours: both sliders keep capture beyond their edges. A press released outside is not a tap.
    internal static bool IsTapRelease(DragEventArgs e) =>
        e.Phase == DragPhase.Ended && e.Position.X >= 0 && e.Position.X < e.Node.Bounds.Width &&
        e.Position.Y >= 0 && e.Position.Y < e.Node.Bounds.Height;

    /// <summary>
    /// Whether a handle draws its narrow form: its own press, held key or visible focus, or the drag of the slider it
    /// belongs to, which the core reports on the control rather than on the part. A single slider takes the keyboard
    /// focus itself, so its focus narrows its handle too.
    /// </summary>
    // Source: Slider.kt, ThumbContent: the handle halves its width while a Focus, Press or Drag interaction is on.
    internal static bool IsNarrowed(Node slider, Node thumb, bool dragging, bool sliderHoldsFocus = false) =>
        thumb.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true } or { IsFocusVisible: true } ||
        (dragging && slider.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true }) ||
        (sliderHoldsFocus && slider.GetInteraction() is { IsFocusVisible: true });
}

