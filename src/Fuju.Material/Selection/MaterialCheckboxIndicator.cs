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
    private readonly ColorFade _box = new(), _border = new(), _mark = new();
    private readonly DelayedOffSnap _offSnap;
    private bool? _shown;

    public MaterialCheckboxIndicator(Func<bool?> state, Func<bool> invalid)
    {
        _state = state;
        _invalid = invalid;
        bool? value = state();
        _shown = value;
        _progress = Animated.Create(value == false ? 0 : 1);
        _centerShift = Animated.Create(value is null ? 1 : 0);
        CanvasNode canvas = Canvas(Paint)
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

    private void Paint(CanvasContext context)
    {
        bool? value = _state();
        bool disabled = context.IsDisabled;
        bool invalid = _invalid();
        Color box, border, mark;
        // Source: Checkbox.kt, CheckboxDefaults.defaultCheckboxColors; CheckboxColors.boxColor, borderColor and
        // checkmarkColor(state), which the flag's default reads: the mark keeps the checked colour on a disabled box.
        // Ours: Checkbox.kt has no error parameter. An invalid checkbox takes the roles CheckboxTokens.kt names for
        // one: SelectedErrorContainerColor, SelectedErrorIconColor and UnselectedErrorOutlineColor.
        if (disabled)
        {
            Color faded = context.Resolve(MaterialColors.OnSurface);
            border = faded.WithAlpha(faded.A * (value == false
                ? MaterialCheckbox.DisabledContentOpacity
                : MaterialCheckbox.DisabledContainerOpacity));
            box = value == false ? Color.Transparent : border;
        }
        else if (value == false)
        {
            box = Color.Transparent;
            border = context.Resolve(invalid ? MaterialColors.Error : MaterialColors.OnSurfaceVariant);
        }
        else
        {
            box = border = context.Resolve(invalid ? MaterialColors.Error : MaterialColors.Primary);
        }

        mark = value == false
            ? Color.Transparent
            : context.Resolve(invalid && !disabled ? MaterialColors.OnError : MaterialColors.OnPrimary);

        // Source: Checkbox.kt, CheckboxImpl: the mark's colour always animates; the box and the border take a disabled
        // colour at once.
        MaterialCheckbox.Paint(context, _box.Read(box, !disabled), _border.Read(border, !disabled), _mark.Read(mark),
            _progress.Value, _centerShift.Value);
    }

    private void Retarget(bool? value)
    {
        _offSnap.Cancel();
        bool? previous = _shown;
        _shown = value;
        if (previous != value)
        {
            // Source: Checkbox.kt, colorAnimationSpecForState: the box leaves faster than it arrives.
            Spring fade = (value == false ? MaterialMotionTokens.EffectsFast : MaterialMotionTokens.EffectsDefault).At(this);
            _box.Restart(fade);
            _border.Restart(fade);
            _mark.Restart(fade);
        }

        if (value == false && (_progress.Value > 0 || _centerShift.Value > 0))
        {
            if (WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion)
            {
                _offSnap.Start(host, MaterialCheckbox.UncheckDelay);
                return;
            }

            _progress.SnapTo(0);
            _centerShift.SnapTo(0);
            return;
        }

        float progress = value == false ? 0 : 1;
        float shift = value is null ? 1 : 0;
        if (_progress.Target != progress)
            _ = _progress.AnimateTo(progress, MaterialMotionTokens.SpatialDefault.At(this));
        // Source: Checkbox.kt, checkCenterGravitationShiftFraction: from unchecked the mark is already the check or
        // the line it is drawn as (snap()), and only between checked and indeterminate does one become the other.
        if (previous == false)
            _centerShift.SnapTo(shift);
        else if (_centerShift.Target != shift)
            _ = _centerShift.AnimateTo(shift, MaterialMotionTokens.SpatialDefault.At(this));
    }

    private void FinishDelayedOff()
    {
        if (_state() == false)
        {
            _progress.SnapTo(0);
            _centerShift.SnapTo(0);
        }
    }

    protected override void OnUnmount() => _offSnap.Cancel();

    private sealed class DelayedOffSnap(MaterialCheckboxIndicator owner) : MaterialDelay
    {
        protected override void Elapsed() => owner.FinishDelayedOff();
    }
}
