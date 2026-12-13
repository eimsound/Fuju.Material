using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

internal sealed class ModalRailOverlay : Layout
{
    private readonly WindowHost _host;
    private readonly float _desiredWidth;
    private Effect? _effect;
    private float _progress;
    public ModalRailOverlay(Node scrim, Node panel, WindowHost host, float desiredWidth, bool? rightToLeft)
    {
        _host = host; _desiredWidth = desiredWidth;
        Progress = Animated.Create(0, host.Clock);
        scrim.Opacity(() => Progress.Value * MaterialColors.ScrimOpacity);
        if (rightToLeft is { } rtl)
        {
            this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        }
        AddChild(scrim); AddChild(panel);
        Binding<float>.Start(this, () => Progress.Value, static (node, _) => ((ModalRailOverlay)node).InvalidateLayout());
    }
    internal Animated<float> Progress { get; }
    protected override void OnMount() => _effect = Effect.Start(() => { _progress = Progress.Value; InvalidateLayout(); InvalidatePaint(); });
    protected override void OnUnmount() { _effect?.Dispose(); _effect = null; Progress.Stop(); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? Math.Min(constraints.MaxWidth, _host.Size.Width) : _host.Size.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, _host.Size.Height) : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));
        children[0].Measure(Constraints.Tight(size)); children[0].Place(0, 0);
        float panelWidth = Math.Min(size.Width, _desiredWidth);
        children[1].Measure(Constraints.Tight(new Size(panelWidth, size.Height)));
        children[1].Place((Math.Clamp(_progress, 0, 1) - 1) * panelWidth, 0);
        return size;
    }
}
