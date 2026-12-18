// Adapted from PullToRefresh.kt, Copyright 2023 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using Fuju.Accessibility;
using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Pull distances and indicator factories from <c>PullToRefreshDefaults</c>.</summary>
public static class MaterialPullToRefreshDefaults
{
    /// <summary>The distance to pass after drag resistance to request a refresh.</summary>
    // Source: PullToRefresh.kt, PullToRefreshDefaults.PositionalThreshold.
    public const float PositionalThreshold = 80;

    /// <summary>The distance of the indicator's bottom from the top at a fraction of one.</summary>
    // Source: PullToRefresh.kt, PullToRefreshDefaults.IndicatorMaxDistance.
    public const float IndicatorMaxDistance = PositionalThreshold;

    /// <summary>The default circular arrow that turns into an indeterminate spinner.</summary>
    public static Node Indicator(MaterialPullToRefreshState state) => new Faces(state, expressive: false);

    /// <summary>The Expressive contained shape that morphs with the pull and loops during a refresh.</summary>
    public static Node LoadingIndicator(MaterialPullToRefreshState state) => new Faces(state, expressive: true);

    // Source: PullToRefresh.kt, calculateVerticalOffset and ArrowValues.
    internal static float Tension(float progress)
    {
        float linear = Math.Clamp(progress - 1, 0, 2);
        return linear - linear * linear / 4;
    }

    // Source: PullToRefresh.kt, Indicator and LoadingIndicator. Both crossfade using DefaultEffects.
    private sealed class Faces : Layout
    {
        private readonly MaterialPullToRefreshState _state;
        private readonly bool _expressive;
        private readonly Signal<float> _mix;
        private Animated<float>? _fade;
        private Effect? _watch, _sample;

        public Faces(MaterialPullToRefreshState state, bool expressive)
        {
            ArgumentNullException.ThrowIfNull(state);
            _state = state;
            _expressive = expressive;
            // Source: SpinnerContainerSize and LoadingIndicatorDefaults.ContainerWidth/Height.
            float side = expressive ? 48 : 40;
            this.Width(side).Height(side).CornerRadius(MaterialCorners.Full).Clip()
                .Background(expressive ? MaterialColors.PrimaryContainer : MaterialColors.SurfaceContainerHigh);
            if (!expressive)
                this.Elevation(MaterialElevation.Level2Popup);
            // Ours: expose a single progress indicator through the crossfade, named like the gallery's
            // other loading indicators. The arrow's range ends at one even on an overpull.
            this.Role(SemanticRole.ProgressIndicator).DefaultName(static () => MaterialText.Loading)
                .Semantics(s =>
                {
                    if (!state.IsRefreshing)
                        s.Range(Math.Min(1, state.DistanceFraction), 0, 1).ReadOnly();
                });
            _mix = new Signal<float>(state.IsRefreshing ? 1 : 0);
            AddChild(Show(() => _mix.Value < 1, () =>
                Pull().AccessibilityHidden().Opacity(() => 1 - _mix.Value)));
            AddChild(Show(() => _mix.Value > 0, () =>
                Busy().AccessibilityHidden().Opacity(() => _mix.Value)));
        }

        private Node Pull()
        {
            if (!_expressive)
                return Stack(new MaterialPullToRefreshArrow(_state)).AlignItems(Align.Center);

            // Source: PullToRefreshDefaults.LoadingIndicator rotates the determinate shape on overpull.
            var shape = MaterialUI.ContainedDeterminateLoadingIndicator(() => _state.DistanceFraction);
            Binding<float>.Start(shape, () => -180 * Math.Max(0, _state.DistanceFraction - 1),
                static (node, angle) => ((Node)node).Rotate(angle));
            return shape;
        }

        private Node Busy() => _expressive
            ? MaterialUI.ContainedIndeterminateLoadingIndicator()
            : MaterialUI.CircularProgress().SetThickness(MaterialPullToRefreshArrow.Stroke)
                .SetColors(new MaterialProgressColors(MaterialColors.OnSurfaceVariant)).SetTrackVisible(false);

        protected override void OnMount()
        {
            var fade = _fade = Animated.Create(_state.IsRefreshing ? 1 : 0, WindowHost!.Clock);
            _watch = Effect.Start(() =>
            {
                float target = _state.IsRefreshing ? 1 : 0;
                if (fade.Target == target)
                    return;
                if (WindowHost!.Clock.ReducesMotion)
                    fade.SnapTo(target);
                else
                    _ = fade.AnimateTo(target, MaterialMotionTokens.EffectsDefault.At(this));
            });
            _sample = Effect.Start(() => _mix.Value = Math.Clamp(fade.Value, 0, 1));
        }

        protected override void OnUnmount()
        {
            _watch?.Dispose();
            _sample?.Dispose();
            _fade?.Stop();
            _watch = _sample = null;
            _fade = null;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = constraints.Constrain(default);
            float side = Math.Min(size.Width, size.Height);
            if (!_expressive)
                side = Math.Min(side, MaterialPullToRefreshArrow.Side);
            for (int i = 0; i < children.Count; i++)
            {
                children[i].Measure(Constraints.Tight(new Size(side, side)));
                children[i].Place((size.Width - side) / 2, (size.Height - side) / 2);
            }
            return size;
        }
    }
}
