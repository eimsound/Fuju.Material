using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Controls a modal expanded navigation rail.</summary>
public sealed class MaterialModalNavigationRailSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly ModalRailOverlay _overlay;
    private readonly Node? _returnFocus;
    private bool _closed, _closing;
    private int _generation;
    private MaterialModalNavigationRailSession(WindowHost host, ModalRailOverlay overlay)
    { _host = host; _overlay = overlay; _returnFocus = host.FocusedNode ?? host.LastFocused; }
    /// <summary>Whether the modal rail accepts interaction. Returns false as soon as dismissal starts and remains false after dismissal completes.</summary>
    public bool IsOpen => !_closed && !_closing;
    /// <summary>Starts dismissal once. The modal overlay retains input ownership until its exit transition completes, then is removed and focus returns to the opener.</summary>
    public void Close()
    {
        if (_closed || _closing) return;
        _closing = true;
        int generation = ++_generation;
        if (_host.Clock.ReducesMotion) { CompleteClose(generation); return; }
        _ = FinishClose(generation);
    }
    private async Task FinishClose(int generation)
    {
        bool finished = await _overlay.Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (finished) CompleteClose(generation);
    }
    private void CompleteClose(int generation)
    {
        if (_closed || generation != _generation || !_closing) return;
        _closed = true; _closing = false;
        _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
    }
    /// <summary>Reverses an in-progress dismissal while retaining the same mounted rail. Throws after dismissal has completed.</summary>
    public void Reopen()
    {
        if (_closed) throw new InvalidOperationException("A completed modal rail cannot be reopened.");
        if (!_closing) return;
        _generation++; _closing = false;
        if (_host.Clock.ReducesMotion) _overlay.Progress.SnapTo(1);
        else _ = _overlay.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }
    /// <inheritdoc/>
    public void Dispose()
    {
        if (_closed) return;
        _closed = true; _closing = false; _generation++;
        _overlay.Progress.Stop(); _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
    }
    internal static MaterialModalNavigationRailSession Show(WindowHost host, Func<int> selected, Action<int> select,
        MaterialNavigationRailEntry[] entries, float width, string name, bool? rightToLeft)
    {
        ArgumentNullException.ThrowIfNull(host);
        Node rail = MaterialNavigationRail.Create(selected, select, entries, MaterialNavigationRailMode.Expanded, width, accessibleName: name);
        MaterialModalNavigationRailSession? session = null;
        Node scrim = Stack().Background(MaterialColors.Scrim).Opacity(.32f).Clickable(() => session?.Close())
            .Focusable(false).TabStop(false).AccessibilityHidden()
            .TestId("material-modal-navigation-rail-scrim");
        Node close = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(48).Padding(new Insets(16, 8))
            .Clickable(() => session?.Close()).Focusable().Role(SemanticRole.Button).AccessibleName("Close navigation");
        ColumnLayout panel = Column(close, rail.Grow()).AlignItems(Align.Stretch).Background(MaterialColors.SurfaceContainerLow)
            .Width(Math.Clamp(width, MaterialNavigationRail.ExpandedWidth, MaterialNavigationRail.ExpandedMaximumWidth))
            .TestId("material-modal-navigation-rail-panel");
        var overlay = new ModalRailOverlay(scrim, panel, host, Math.Clamp(width, MaterialNavigationRail.ExpandedWidth,
            MaterialNavigationRail.ExpandedMaximumWidth), rightToLeft);
        overlay.FocusScope(contain: true).Role(SemanticRole.Dialog).Semantics(s => s.Name(name).Modal(true));
        void KeyDown(KeyEventArgs e) { if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape) { session?.Close(); e.Handled = true; } }
        overlay.OnControlKeyDown(KeyDown, first: true);
        session = new MaterialModalNavigationRailSession(host, overlay);
        host.ShowOverlay(overlay, modal: true);
        if (host.Clock.ReducesMotion) overlay.Progress.SnapTo(1);
        else _ = overlay.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        close.Focus();
        return session;
    }
}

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
        scrim.Opacity(() => Progress.Value * .32f);
        if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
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
