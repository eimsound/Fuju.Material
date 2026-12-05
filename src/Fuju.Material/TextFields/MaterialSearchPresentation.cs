using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>Animates the visible panel's viewport geometry; the outer overlay remains full-screen and modal.</summary>
internal sealed class MaterialSearchPresentation : Layout
{
    private Effect? _effect;
    private float _progress;
    internal MaterialSearchPresentation(Node content, AnimationClock clock)
    {
        Progress = Animated.Create(0, clock);
        content.Opacity(() => Math.Clamp(Progress.Value, 0, 1));
        AddChild(content);
    }
    internal Animated<float> Progress { get; }
    protected override void OnMount()
    {
        // The overlay is already mounted by ShowOverlay; bind the animation to that window's clock.
        _effect = Effect.Start(() => { _progress = Progress.Value; InvalidateLayout(); InvalidatePaint(); });
    }
    protected override void OnUnmount() { _effect?.Dispose(); _effect = null; Progress.Stop(); }
    internal void Stop() { _effect?.Dispose(); _effect = null; Progress.Stop(); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size viewport = constraints.Constrain(new Size(constraints.MaxWidth, constraints.MaxHeight));
        float h = viewport.Height * Math.Clamp(_progress, 0, 1);
        children[0].Measure(new Constraints(viewport.Width, viewport.Width, h, h));
        children[0].Place(0, 0);
        return viewport;
    }
}
