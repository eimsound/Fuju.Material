using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The full-window layer of a modal rail that hides when collapsed: the scrim, and the rail sliding in from the start edge.</summary>
internal sealed class ModalRailOverlay : Layout
{
    private readonly WindowHost _host;
    private readonly MaterialSafeDrawing _bars;
    public ModalRailOverlay(Node scrim, Node panel, WindowHost host, bool? rightToLeft)
    {
        _host = host;
        // Ours: the layer covers the whole window, so the rail reaches under the window's bars and keeps its
        // destinations clear of them, as the reference's rail does in an edge-to-edge window.
        _bars = new MaterialSafeDrawing(this, InvalidateLayout, keyboard: false);
        Progress = Animated.Create(0, host.Clock);
        ScrimAlpha = Animated.Create(0, host.Clock);
        scrim.Opacity(() => Math.Clamp(ScrimAlpha.Value, 0, 1) * MaterialColors.ScrimOpacity);
        if (rightToLeft is { } rtl)
        {
            this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        }
        AddChild(scrim); AddChild(panel);
        Binding<float>.Start(this, () => Progress.Value, static (node, _) => ((ModalRailOverlay)node).InvalidateLayout());
    }

    /// <summary>How far the rail has come in, from 0 (off the start edge) to 1; a spring carries it a little past.</summary>
    internal Animated<float> Progress { get; }

    /// <summary>The scrim's own fade, which the reference animates apart from the rail's position.</summary>
    internal Animated<float> ScrimAlpha { get; }

    /// <summary>Whether the window asks for no motion.</summary>
    internal bool ReducesMotion => _host.Clock.ReducesMotion;

    /// <summary>
    /// Whether the rail settles from a released drag, whose spring stops at its anchor (SnapFlingBehavior.kt,
    /// animateWithTarget) where an expand or a collapse may carry it a little past.
    /// </summary>
    internal bool StopsAtAnchor { get; set; }

    /// <summary>The rail's width as last laid out: the distance between its two anchors.</summary>
    internal float PanelWidth { get; private set; }

    protected override void OnMount() => _bars.Mount();

    protected override void OnUnmount() { _bars.Unmount(); Progress.Stop(); ScrimAlpha.Stop(); }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? Math.Min(constraints.MaxWidth, _host.Size.Width) : _host.Size.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, _host.Size.Height) : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));
        children[0].Measure(Constraints.Tight(size)); children[0].Place(0, 0);
        // The rail takes its own width, as ModalWideNavigationRailContent's Surface does within widthIn(max = 360), and
        // the inset at its start besides, as windowInsetsPadding comes before widthIn there.
        _bars.PadSheet(children[1].Node);
        Size panel = children[1].Measure(new Constraints(0, size.Width, size.Height, size.Height));
        PanelWidth = panel.Width;
        float progress = StopsAtAnchor ? Math.Clamp(Progress.Value, 0, 1) : Math.Max(0, Progress.Value);
        children[1].Place((progress - 1) * panel.Width, 0);
        return size;
    }
}
