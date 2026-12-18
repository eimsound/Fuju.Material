// Adapted from Menu.kt, Copyright (C) 2021 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;

namespace Fuju.Material;

/// <summary>The leading check of a selectable item with no other icon.</summary>
internal sealed class MaterialMenuCheck : Layout
{
    private readonly Animated<float> _width, _alpha;

    internal MaterialMenuCheck(IconNode icon, Func<bool> selected, float size)
    {
        float initial = Reactive.Untracked(selected) ? 1 : 0;
        _width = Animated.Create(initial);
        _alpha = Animated.Create(initial);
        this.Width(() => size * Math.Max(0, _width.Value)).Clip().AccessibilityHidden();
        AddChild(icon.Opacity(() => Math.Clamp(_alpha.Value, 0, 1)));
        Binding<bool>.Start(this, selected, static (node, value) => ((MaterialMenuCheck)node).Select(value));
    }

    // Source: Menu.kt, DropdownMenuItemContent uses AnimatedVisibility with horizontal expansion
    // on FastSpatial and opacity on FastEffects when only selectedLeadingIcon is provided.
    private void Select(bool selected)
    {
        float target = selected ? 1 : 0;
        if (target == _width.Target)
            return;
        if (WindowHost is not { IsShowing: true, Clock.ReducesMotion: false })
        {
            _width.SnapTo(target);
            _alpha.SnapTo(target);
            return;
        }

        _ = _width.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this));
        _ = _alpha.AnimateTo(target, MaterialMotionTokens.EffectsFast.At(this));
    }

    protected override void OnUnmount()
    {
        _width.Stop();
        _alpha.Stop();
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: EnterExitTransition.kt, expandHorizontally and shrinkHorizontally keep the end
        // of the full-size child aligned with the expanding clip.
        Size icon = children[0].Measure(new Constraints(0, float.PositiveInfinity, 0, constraints.MaxHeight));
        Size box = constraints.Constrain(icon);
        children[0].Place(IsRightToLeft ? 0 : box.Width - icon.Width, 0);
        return box;
    }
}
