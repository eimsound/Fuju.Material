using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The full-window modal layer; its host makes it the input and focus root until dismissal.</summary>
internal sealed class MaterialNavigationDrawerOverlay : Layout
{
    private readonly MaterialModalNavigationDrawerNode _owner;
    private readonly Node _scrim, _sheet;
    private readonly MaterialNavigationEntry[] _entries;
    private readonly MaterialSafeDrawing _bars;
    private readonly Func<int> _selected;
    private readonly List<Node> _destinations;
    public readonly Animated<float> Progress;

    public MaterialNavigationDrawerOverlay(MaterialModalNavigationDrawerNode owner, AnimationClock clock, MaterialNavigationEntry[] entries,
        Func<int> selected, Action<int> select, Node? header, string? name, List<Node> destinations)
    {
        _owner = owner;
        _entries = entries;
        _selected = selected;
        _destinations = destinations;
        Progress = Animated.Create(0, clock);
        // Ours: the layer covers the whole window, so the sheet reaches under the window's bars and keeps its
        // destinations clear of them, as ModalDrawerSheet does in an edge-to-edge window.
        _bars = new MaterialSafeDrawing(this, InvalidateLayout, keyboard: false);
        // Source: NavigationDrawer.kt, ModalNavigationDrawer: the Scrim's alpha is the fraction of the way open, its
        // description Strings.CloseDrawer, and it dismisses only while gestures are enabled.
        _scrim = Stack().Background(MaterialNavigationDrawerStyles.Scrim)
            .Opacity(() => Math.Clamp(Progress.Value, 0, 1) * MaterialColors.ScrimOpacity)
            .Clickable(() => { if (owner.GesturesEnabled) owner.SetOpen(false); })
            .Role(SemanticRole.Button).DefaultName(static () => MaterialText.CloseDrawer);
        _sheet = MaterialNavigationDrawer.Sheet(selected, select, entries, header, true, name, destinations);
        AddChild(_scrim); AddChild(_sheet);
        if (!entries.Any(static entry => entry.IsEnabled))
            this.Focusable();
        this.OnControlKeyDown(OnKeyDown, first: true);
        if (owner.GesturesEnabled)
            this.Draggable(owner.OnDrag, MaterialNavigationDrawerStyles.DragSlop, axis: Orientation.Horizontal);
        Binding<float>.Start(this, () => Progress.Value,
            static (node, _) => ((MaterialNavigationDrawerOverlay)node).InvalidateLayout());
        this.FocusScope(contain: true).TestId("modal-navigation-overlay")
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(MaterialText.NavigationMenu).Modal(_owner.IsOpen));
    }

    public Node Scrim => _scrim;
    public Node Sheet => _sheet;

    /// <summary>The sheet's width as last laid out: the distance between the closed and the open anchor.</summary>
    public float DrawerWidth => _sheet.Bounds.Width;

    public void FocusSelectedDestination()
    {
        int selected = _selected();
        Node? target = (uint)selected < (uint)_destinations.Count && _entries[selected].IsEnabled
            ? _destinations[selected]
            : _destinations.Where((_, index) => _entries[index].IsEnabled).FirstOrDefault();
        (target ?? this).Focus();
    }

    public void OnClosing()
    {
        // Release modal focus/input ownership as soon as the caller closes, while the
        // passive overlay remains painted for its exit animation.
        _owner.WindowHost?.SetOverlayPassive(this);
        _owner.RestoreFocus();
        InvalidateSemantics();
    }

    protected override void OnMount() => _bars.Mount();

    protected override void OnUnmount() => _bars.Unmount();

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(constraints.MaxWidth, constraints.MaxHeight));
        children[0].Measure(new Constraints(size.Width, size.Width, size.Height, size.Height));
        children[0].Place(0, 0);
        float drawerWidth = Math.Min(MaterialNavigationDrawer.ContainerWidth, size.Width);
        // Source: ModalDrawerSheet pads its column, not its Surface, so the inset comes out of the sheet's width.
        _bars.PadSheet(children[1].Node);
        children[1].Measure(new Constraints(drawerWidth, drawerWidth, size.Height, size.Height));
        // Source: NavigationDrawer.kt, DrawerState.animateTo: "an animation may overshoot ... We respect the user's
        // intention and allow the overshoot", so the open spring may carry the sheet past its anchor.
        float progress = Math.Max(0, Progress.Value);
        // LayoutChild.Place takes a logical start offset and mirrors the placement for RTL layouts.
        float x = (progress - 1) * drawerWidth;
        children[1].Place(x, 0);
        return size;
    }

    // Ours: the reference closes on Escape's release (onKeyEvent, KeyEventType.KeyUp); a desktop window dismisses on the
    // press, as Fuju's dialogs and menus do.
    private void OnKeyDown(KeyEventArgs e)
    {
        if (_owner.IsOpen && e.Key == Key.Escape)
        {
            _owner.SetOpen(false);
            e.Handled = true;
        }
    }
}
