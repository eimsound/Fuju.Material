using Fuju.Accessibility;

namespace Fuju.Material;

/// <summary>
/// A slider handle as assistive technology sees it: its value, the part of the range it may reach, and the actions that
/// move it on the slider's own ticks.
/// </summary>
/// <remarks>
/// Ours: it replaces the <see cref="RangeBehaviour"/> that core's <c>.Adjustable</c> attaches, whose steps are counted
/// from zero, so that assistive technology, the keyboard and the pointer all land on the ticks counted from the
/// minimum, and a range slider's handle reports only the part of the track it can move in.
/// </remarks>
internal sealed class MaterialSliderSemantics : ISemanticBehaviour
{
    private readonly Func<double> _value;
    private readonly Func<double> _low;
    private readonly Func<double> _high;
    private readonly Action<double> _write;
    private readonly Action _finished;
    private readonly double _minimum;
    private readonly double _maximum;
    private readonly int _steps;
    private readonly Orientation _orientation;

    /// <param name="value">Reads the handle's value, tracked.</param>
    /// <param name="low">Reads the least value the handle may take, tracked: the range's start, or the other handle.</param>
    /// <param name="high">Reads the greatest value the handle may take, tracked.</param>
    /// <param name="write">Writes a snapped value that differs from the current one.</param>
    /// <param name="finished">Ends the change, as the reference's onValueChangeFinished.</param>
    /// <param name="minimum">The range's start.</param>
    /// <param name="maximum">The range's end.</param>
    /// <param name="steps">The interior ticks; zero is continuous.</param>
    /// <param name="orientation">The slider's axis.</param>
    internal MaterialSliderSemantics(Func<double> value, Func<double> low, Func<double> high, Action<double> write,
        Action finished, double minimum, double maximum, int steps, Orientation orientation)
    {
        _value = value;
        _low = low;
        _high = high;
        _write = write;
        _finished = finished;
        _minimum = minimum;
        _maximum = maximum;
        _steps = steps;
        _orientation = orientation;
    }

    private double Delta => SliderMath.KeyDelta(_minimum, _maximum, _steps);

    // Source: Slider.kt, sliderSemantics, rangeSliderStartThumbSemantics and rangeSliderEndThumbSemantics:
    // progressSemantics over the range the handle can reach (the start of the track to the end value for the start
    // handle, the start value to the end of the track for the end one) and a setProgress action.
    void ISemanticBehaviour.Describe(SemanticsBuilder semantics)
    {
        if (semantics.CurrentRole == SemanticRole.None)
            semantics.Role(SemanticRole.Slider);
        double low = _low(), high = _high();
        double value = Math.Clamp(_value(), low, high);
        semantics.Range(value, low, high, Delta, SliderMath.KeyPage(_steps) * Delta).Orientation(_orientation);
        if (!semantics.Node.IsEffectivelyEnabled)
        {
            semantics.ReadOnly();
            return;
        }

        // Ours: offer a step only where it can move the handle, so a handle at its limit is not announced as adjustable
        // that way. setProgress itself refuses a target that leaves the value where it is. A handler that takes the
        // steps (.OnStep) adds them to a value of its own, so it is offered both, as the arrow keys give it both.
        bool taken = semantics.Node.TakesSteps;
        SemanticActions actions = SemanticActions.SetValue;
        if (taken || value < high)
            actions |= SemanticActions.Increment;
        if (taken || value > low)
            actions |= SemanticActions.Decrement;
        semantics.Actions(actions);
    }

    bool ISemanticBehaviour.Perform(Node node, in SemanticActionRequest request)
    {
        // Ours: the reference's platform derives a step from setProgress; here a step is the arrow key's, one tick or one
        // percent of a continuous range.
        double? step = request.Action switch
        {
            SemanticAction.Increment => Delta,
            SemanticAction.Decrement => -Delta,
            _ => null,
        };
        // Ours: a handler (.OnStep) takes a step as Fuju's own controls hand it over, before the value is read, limited
        // and snapped.
        if (step is { } amount && node.InvokeStep(amount))
        {
            _finished();
            return true;
        }

        double value = Reactive.Untracked(_value);
        double target;
        if (step is { } by)
            target = value + by;
        else if (request.Action == SemanticAction.SetValue && double.IsFinite(request.Number))
            target = request.Number;
        else
            return false;

        // Source: Slider.kt, sliderSemantics' setProgress: coerce into the reachable range, take the nearest tick, and
        // return false when that leaves the value as it is ("consistent with AbsSeekbar.java"); otherwise report the
        // value and then onValueChangeFinished.
        double low = Reactive.Untracked(_low), high = Reactive.Untracked(_high);
        double resolved = Math.Clamp(SliderMath.Snap(Math.Clamp(target, low, high), _minimum, _maximum, _steps), low, high);
        if (resolved == value)
            return false;
        _write(resolved);
        _finished();
        return true;
    }
}
