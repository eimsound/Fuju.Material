using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using static Fuju.Material.MaterialMath;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class MaterialCheckboxIndicator : Layout
{
    private readonly Func<bool?> _state;
    private readonly Func<bool> _invalid;
    private readonly Animated<float> _progress;
    private readonly Animated<float> _centerShift;
    private readonly DelayedOffSnap _offSnap;

    public MaterialCheckboxIndicator(Func<bool?> state, Func<bool> invalid)
    {
        _state = state;
        _invalid = invalid;
        bool? value = state();
        _progress = Animated.Create(value == false ? 0 : 1);
        _centerShift = Animated.Create(value is null ? 1 : 0);
        CanvasNode canvas = Canvas(context => MaterialCheckbox.Paint(context, _state, _progress.Value, _centerShift.Value, _invalid()))
            .Width(MaterialCheckbox.StateLayerSize).Height(MaterialCheckbox.StateLayerSize);
        AddChild(canvas);
        _offSnap = new DelayedOffSnap(this);
        Binding<bool?>.Start(this, state, static (node, value) => ((MaterialCheckboxIndicator)node).Retarget(value));
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialCheckbox.StateLayerSize, MaterialCheckbox.StateLayerSize));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }

    private void Retarget(bool? value)
    {
        if (value == false && (_progress.Value > 0 || _centerShift.Value > 0))
        {
            if (WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion)
            {
                host.WakeAt(_offSnap, host.Clock.Now + MaterialCheckbox.UncheckDelay);
                return;
            }

            _progress.SnapTo(0);
            _centerShift.SnapTo(0);
            return;
        }

        float progress = value == false ? 0 : 1;
        float shift = value is null ? 1 : 0;
        if (_progress.Target != progress)
            _ = _progress.AnimateTo(progress, MaterialMotion.SpatialDefault);
        if (_centerShift.Target != shift)
            _ = _centerShift.AnimateTo(shift, MaterialMotion.SpatialDefault);
    }

    private void FinishDelayedOff()
    {
        if (_state() == false)
        {
            _progress.SnapTo(0);
            _centerShift.SnapTo(0);
        }
    }

    private sealed class DelayedOffSnap(MaterialCheckboxIndicator owner) : IAnimator
    {
        public bool Tick(TimeSpan now, bool reduceMotion)
        {
            owner.FinishDelayedOff();
            return false;
        }
    }
}
