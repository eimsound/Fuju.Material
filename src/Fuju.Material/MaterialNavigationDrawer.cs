// Dimensions and semantic behavior follow androidx.compose.material3 1.5.0, revision
// 919e948eaa351c590e7e6fc89d4014fad7a6e78c; see NavigationDrawer.kt and tokens/NavigationDrawerTokens.kt.
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 navigation drawer dimensions and styles.</summary>
public static class MaterialNavigationDrawerStyles
{
    /// <summary>Permanent drawer surface role.</summary>
    public static readonly ColorToken PermanentContainer = MaterialColors.Surface;
    /// <summary>Modal drawer surface role.</summary>
    public static readonly ColorToken ModalContainer = MaterialColors.SurfaceContainerLow;
    /// <summary>Selected destination indicator.</summary>
    public static readonly ColorToken ActiveIndicator = MaterialColors.SecondaryContainer;
    /// <summary>Selected icon and label.</summary>
    public static readonly ColorToken ActiveContent = MaterialColors.OnSecondaryContainer;
    /// <summary>Inactive icon and label.</summary>
    public static readonly ColorToken InactiveContent = MaterialColors.OnSurfaceVariant;
    /// <summary>Modal light-dismiss scrim.</summary>
    public static readonly ColorToken Scrim = MaterialColors.Scrim;
    // Source: NavigationDrawerTokens.kt, inactive hover icons and labels onSurface; StateTokens.kt defines 0.08.
    /// <summary>Inactive destination hover layer, in NavigationDrawerTokens' inactive hover colour.</summary>
    public static readonly ColorToken HoverLayer = ColorToken.Define(Color.Hex(0x1D1B20).WithAlpha(MaterialStateLayer.Hover), Color.Hex(0xE6E0E9).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);
    // Source: NavigationDrawerTokens.kt, inactive pressed icons and labels onSurface; StateTokens.kt defines 0.10.
    /// <summary>Inactive destination pressed layer, in NavigationDrawerTokens' inactive pressed colour.</summary>
    public static readonly ColorToken PressedLayer = ColorToken.Define(Color.Hex(0x1D1B20).WithAlpha(MaterialStateLayer.Pressed), Color.Hex(0xE6E0E9).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);
    /// <summary>Active destination hover layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSecondaryContainer; StateTokens.kt defines 0.08.
    public static readonly ColorToken ActiveHoverLayer = ColorToken.Define(Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Hover), Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);
    /// <summary>Active destination pressed layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSecondaryContainer; StateTokens.kt defines 0.10.
    public static readonly ColorToken ActivePressedLayer = ColorToken.Define(Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Pressed), Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);
    private static Style? s_indicator;
    private static Style? s_disabled;
    private static Style? s_activeItem, s_item, s_container;

    /// <summary>The drawer's container shape: <c>CornerLargeEnd</c>, the end corners rounded by 16.</summary>
    public static Style Container => s_container ??= Freeze(new Style().CornerRadius(RelativeCornerRadii.End(16)));

    // Source: NavigationDrawerTokens.ModalContainerElevation, ElevationTokens.Level1. Ours: Fuju's two soft layers
    // approximate the platform shadow at that elevation, as the cards and buttons do.
    private static readonly Elevation ModalLevel1 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)),
        new Shadow(1, 3, new Color(0, 0, 0, 0.15f)));

    private static Style? s_modalContainer;

    /// <summary>The modal sheet's container: the end corners, and the Level1 elevation only a modal drawer has.</summary>
    public static Style ModalContainerElevation => s_modalContainer ??=
        Freeze(new Style().CornerRadius(RelativeCornerRadii.End(16)).Shadow(ModalLevel1));
    /// <summary>Active pill indicator.</summary>
    public static Style Indicator => s_indicator ??= Freeze(new Style().Background(ActiveIndicator).CornerRadius(MaterialShapes.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault));
    /// <summary>Disabled destination opacity.</summary>
    public static Style Disabled => s_disabled ??= Freeze(new Style().Disabled(static s => s.Opacity(MaterialStateLayer.Disabled)));
    /// <summary>Destination pill hover and pressed treatment for the current selection state.</summary>
    public static Style Item(bool selected) => selected
        ? s_activeItem ??= Freeze(new Style().Background(ActiveIndicator).CornerRadius(MaterialShapes.Full)
            .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
            .Hover(s => s.Background(ActiveHoverLayer)).Pressed(s => s.Background(ActivePressedLayer)))
        : s_item ??= Freeze(new Style().CornerRadius(MaterialShapes.Full).Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
            .Hover(s => s.Background(HoverLayer)).Pressed(s => s.Background(PressedLayer)));
    private static Style Freeze(Style s) { s.Freeze(); return s; }
}

/// <summary>Creates permanent, dismissible and modal Material 3 navigation drawers.</summary>
public static class MaterialNavigationDrawer
{
    // The reference's measurements for this control: fixed values, so they sit here rather than in the styles,
    // which draw with them. Each names the token it comes from.
    /// <summary>Modal and permanent drawer preferred width, bounded by available width.</summary>
    public const float ContainerWidth = 360;
    /// <summary>Destination active indicator width, bounded by the drawer width.</summary>
    public const float IndicatorWidth = 336;
    /// <summary>Destination active indicator height.</summary>
    public const float IndicatorHeight = 56;
    /// <summary>Drawer destination icon size.</summary>
    public const float IconSize = 24;

    /// <summary>Creates a permanent drawer and its content in a responsive horizontal layout.</summary>
    public static Node CreatePermanent(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        Node content, Node? header = null, string accessibleName = "Primary navigation")
    {
        ArgumentNullException.ThrowIfNull(content);
        Node sheet = Reactive.Untracked(() => Sheet(selectedIndex, onSelected, entries, header, false, accessibleName));
        return Row(sheet, content.Grow()).AlignItems(Align.Stretch);
    }

    /// <summary>Creates a host that shows the page and opens a modal drawer overlay when <paramref name="isOpen"/> becomes true.</summary>
    /// <remarks>The window's modal overlay owns pointer and keyboard input while open, moves focus into the drawer, and restores the previous focus when dismissed.</remarks>
    public static MaterialModalNavigationDrawerNode CreateModal(Func<bool> isOpen, Action<bool> onOpenChanged,
        Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries, Node content,
        Node? header = null, string accessibleName = "Primary navigation") =>
        new(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName);

    /// <summary>Creates a non-modal drawer that shares the page viewport and pushes its content as it opens.</summary>
    public static MaterialDismissibleNavigationDrawerNode CreateDismissible(Func<bool> isOpen, Action<bool> onOpenChanged,
        Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries, Node content,
        Node? header = null, string accessibleName = "Primary navigation") =>
        new(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName);

    internal static Node Sheet(Func<int> selected, Action<int> select, MaterialNavigationEntry[] entries,
        Node? header, bool modal, string name, List<Node>? destinations = null)
    {
        ArgumentNullException.ThrowIfNull(selected); ArgumentNullException.ThrowIfNull(select); ArgumentNullException.ThrowIfNull(entries); ArgumentException.ThrowIfNullOrWhiteSpace(name);
        RadioGroup group = RadioGroup.Vertical();
        ColumnLayout body = Column().AlignItems(Align.Stretch).Padding(new Insets(12, 0));
        if (header is not null) body.Add(header.Padding(new Insets(16, 12)));
        for (int i = 0; i < entries.Length; i++)
        {
            MaterialNavigationEntry entry = entries[i] ?? throw new ArgumentException("Destinations cannot be null.", nameof(entries));
            int index = i;
            Node icon = entry.Icon is { } path ? Icon(path).Width(MaterialNavigationDrawer.IconSize).Height(MaterialNavigationDrawer.IconSize) : Stack().Width(MaterialNavigationDrawer.IconSize).Height(MaterialNavigationDrawer.IconSize);
            // NavigationDrawer.kt: the item is the indicator — a full-width pill at least 56 tall, 16 from the icon and
            // 24 after the label — rather than a fixed-width pill beside the label.
            Node row = MaterialNavigationItem.Destination(
                Row(icon, Text(entry.Label).TextStyle(MaterialTypography.LabelLarge).Grow())
                    .AlignItems(Align.Center).Gap(12).Padding(new Insets(16, 0, 24, 0))
                    .MinHeight(MaterialNavigationDrawer.IndicatorHeight)
                    .Foreground(selected() == index ? MaterialNavigationDrawerStyles.ActiveContent : MaterialNavigationDrawerStyles.InactiveContent),
                new MaterialNavigationItemLook
                {
                    Item = MaterialNavigationDrawerStyles.Item(selected() == index),
                    Disabled = MaterialNavigationDrawerStyles.Disabled,
                },
                () => selected() == index, () => select(index), () => entry.IsEnabled, entry.Label);
            Node member = group.Add(row, () => selected() == index, () => select(index), isEnabled: () => entry.IsEnabled);
            member.TestId($"navigation-drawer-entry-{index}");
            destinations?.Add(member);
            body.Add(member);
        }
        ScrollViewNode scroll = ScrollView(body, ScrollAxes.Vertical).ScrollBars(false);
        scroll.Focusable(false);
        return Column(scroll).AlignItems(Align.Stretch).Width(MaterialNavigationDrawer.ContainerWidth)
            .Style(modal ? MaterialNavigationDrawerStyles.ModalContainerElevation : MaterialNavigationDrawerStyles.Container)
            .Background(modal ? MaterialNavigationDrawerStyles.ModalContainer : MaterialNavigationDrawerStyles.PermanentContainer)

            .Role(SemanticRole.Navigation).Semantics(s => s.Name(name));
    }
}

/// <summary>A non-modal, caller-controlled standard drawer. Compose 1.5.0 uses a 360dp maximum drawer width.</summary>
public sealed class MaterialDismissibleNavigationDrawerNode : Layout
{
    private readonly Func<bool> _open;
    private readonly Action<bool> _change;
    private readonly Func<int> _selected;
    private readonly Node _sheet;
    private readonly List<Node> _destinations = new();
    private Animated<float>? _progress;
    private Effect? _effect;
    private float _frame;
    private Node? _opener;
    private bool _isOpen;

    internal MaterialDismissibleNavigationDrawerNode(Func<bool> open, Action<bool> change, Func<int> selected,
        Action<int> select, MaterialNavigationEntry[] entries, Node content, Node? header, string name)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(content);
        _open = open;
        _change = change;
        _selected = selected;
        AddChild(Stack(content).AlignItems(Align.Stretch));
        _sheet = MaterialNavigationDrawer.Sheet(selected, select, entries, header, false, name, _destinations);
        AddChild(_sheet);
        _isOpen = open();
        ApplyInteractivity();
        Binding<bool>.Start(this, open, static (n, _) => ((MaterialDismissibleNavigationDrawerNode)n).Update());
        this.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down || e.Handled || !_isOpen || e.Key.Named != NamedKey.Escape) return;
            _change(false);
            e.Handled = true;
        }, first: true);
        this.Clip();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        WindowHost host = WindowHost!;
        _isOpen = _open();
        Animated<float> progress = Animated.Create(_isOpen ? 1f : 0f, host.Clock);
        _progress = progress;
        _frame = progress.Value;
        ApplyInteractivity();
        _effect = Effect.Start(() =>
        {
            _frame = Math.Clamp(progress.Value, 0, 1);
            _sheet.Visible(_isOpen || _frame > 0.001f);
            InvalidateLayout();
        });
        if (!_isOpen) return;
        _opener = host.FocusedNode;
        FocusDestination();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _effect?.Dispose();
        _effect = null;
        _progress?.Stop();
        _progress = null;
        _opener = null;
    }

    private void Update()
    {
        if (_progress is null) return;
        bool opening = _open();
        if (opening == _isOpen) return;
        bool focusWasInDrawer = FocusIsInDrawer();
        _isOpen = opening;
        if (opening) _opener = WindowHost?.FocusedNode;
        ApplyInteractivity();
        if (opening)
            FocusDestination();
        else if (focusWasInDrawer && _opener is { IsMounted: true, IsFocusable: true } opener)
            opener.Focus();

        float target = opening ? 1 : 0;
        if (WindowHost!.Clock.ReducesMotion)
            _progress.SnapTo(target);
        else
            _ = _progress.AnimateTo(target, opening ? MaterialMotion.SpatialDefault : MaterialMotion.EffectsFast);
    }

    private void ApplyInteractivity()
    {
        _sheet.Visible(_isOpen || _frame > 0.001f).Enabled(_isOpen).AccessibilityHidden(!_isOpen);
    }

    private bool FocusIsInDrawer()
    {
        for (Node? node = WindowHost?.FocusedNode; node is not null; node = node.Parent)
            if (node == _sheet) return true;
        return false;
    }

    private void FocusDestination()
    {
        int index = _selected();
        if ((uint)index < (uint)_destinations.Count && _destinations[index].Focus()) return;
        foreach (Node destination in _destinations)
            if (destination.Focus()) return;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float minWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : constraints.MinWidth;
        float minHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : constraints.MinHeight;
        LayoutChild page = children[0];
        Size size = page.Measure(new Constraints(minWidth, constraints.MaxWidth, minHeight, constraints.MaxHeight));
        float width = Math.Min(MaterialNavigationDrawer.ContainerWidth, size.Width);
        page.Place(_frame * width, 0);
        if (children.Count > 1)
        {
            LayoutChild sheet = children[1];
            sheet.Measure(Constraints.Tight(new Size(width, size.Height)));
            sheet.Place((_frame - 1) * width, 0);
        }
        return size;
    }
}

/// <summary>A caller-controlled modal drawer over a page, with a dismissible scrim and Escape handling.</summary>
public sealed class MaterialModalNavigationDrawerNode : Layout
{
    private readonly Func<bool> _isOpen;
    private readonly Action<bool> _onOpenChanged;
    private readonly Func<int> _selected;
    private readonly Action<int> _onSelected;
    private readonly MaterialNavigationEntry[] _entries;
    private readonly Node? _header;
    private readonly string _accessibleName;
    private Node? _content;
    private WindowHost? _host;
    private Node? _returnFocus;
    private Node? _lastPageFocus;
    private MaterialNavigationDrawerOverlay? _overlay;
    private bool _closing;

    internal MaterialModalNavigationDrawerNode(Func<bool> isOpen, Action<bool> onOpenChanged, Func<int> selected, Action<int> select,
        MaterialNavigationEntry[] entries, Node content, Node? header, string name)
    {
        ArgumentNullException.ThrowIfNull(isOpen); ArgumentNullException.ThrowIfNull(onOpenChanged); ArgumentNullException.ThrowIfNull(selected); ArgumentNullException.ThrowIfNull(select); ArgumentNullException.ThrowIfNull(entries); ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _isOpen = isOpen; _onOpenChanged = onOpenChanged; _selected = selected; _onSelected = select;
        _entries = entries; _content = content; _header = header; _accessibleName = name;
        TrackPageFocus(content);
        Binding<bool>.Start(this, isOpen, static (node, _) => ((MaterialModalNavigationDrawerNode)node).OnOpenStateChanged());
        AddChild(content);
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _host = WindowHost;
        OnOpenStateChanged();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (_overlay is { } overlay)
        {
            overlay.Progress.Stop();
            _host?.RemoveOverlay(overlay);
        }
        _overlay = null;
        _host = null;
    }

    /// <summary>Whether the caller currently reports this drawer as open.</summary>
    public bool IsOpen => _isOpen();
    /// <summary>The current full-window scrim node, or null when no modal overlay is mounted.</summary>
    public Node? DismissLayer => _overlay is { IsMounted: true } overlay ? overlay.Scrim : null;
    /// <summary>The current modal drawer surface, or null when no modal overlay is mounted.</summary>
    public Node? DrawerSurface => _overlay is { IsMounted: true } overlay ? overlay.Sheet : null;
    /// <summary>Requests the parent state owner to open or close the drawer.</summary>
    public void SetOpen(bool open) { if (IsMounted && _isOpen() != open) _onOpenChanged(open); }

    internal void RestoreFocus()
    {
        Node? target = _returnFocus ?? _lastPageFocus;
        if (target is { IsMounted: true, IsFocusable: true } && target.Focus())
            _returnFocus = null;
    }

    private void TrackPageFocus(Node node)
    {
        node.OnFocusChanged(focused => { if (focused) _lastPageFocus = node; });
        foreach (Node child in node.Children)
            TrackPageFocus(child);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size child = children[0].Measure(constraints);
        Size size = constraints.Constrain(new Size(float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : child.Width,
            float.IsFinite(constraints.MaxHeight) ? constraints.MaxHeight : child.Height));
        children[0].Place(0, 0);
        return size;
    }

    private void OnOpenStateChanged()
    {
        InvalidateLayout();
        if (_host is not { } host || !IsMounted)
            return;

        if (_isOpen())
        {
            MaterialNavigationDrawerOverlay overlay;
            if (_overlay is { } previous)
            {
                previous.Progress.Stop();
                if (previous.IsMounted)
                    host.RemoveOverlay(previous);
                overlay = previous;
            }
            else
            {
                var destinations = new List<Node>(_entries.Length);
                overlay = new MaterialNavigationDrawerOverlay(this, host.Clock, _entries, _selected, _onSelected,
                    _header, _accessibleName, destinations);
                _overlay = overlay;
            }
            _closing = false;
            _returnFocus = host.FocusedNode ?? _lastPageFocus;
            host.ShowOverlay(overlay, modal: true);
            overlay.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
            overlay.FocusSelectedDestination();
        }
        else if (_overlay is { } current && !_closing)
        {
            _closing = true;
            current.OnClosing();
            _ = FinishClose(current);
        }
    }

    private async Task FinishClose(MaterialNavigationDrawerOverlay overlay)
    {
        bool reached = await overlay.Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (reached && _closing && ReferenceEquals(_overlay, overlay))
        {
            _host?.RemoveOverlay(overlay);
            RestoreFocus();
            _closing = false;
        }
    }
}

/// <summary>The full-window modal layer; its host makes it the input and focus root until dismissal.</summary>
internal sealed class MaterialNavigationDrawerOverlay : Layout
{
    // Source: NavigationDrawer.kt ModalNavigationDrawer scrim uses the standard 0.32 alpha.
    private const float ScrimOpacity = 0.32f;
    private readonly MaterialModalNavigationDrawerNode _owner;
    private readonly Node _scrim, _sheet;
    private readonly MaterialNavigationEntry[] _entries;
    private readonly Func<int> _selected;
    private readonly List<Node> _destinations;
    public readonly Animated<float> Progress;

    public MaterialNavigationDrawerOverlay(MaterialModalNavigationDrawerNode owner, AnimationClock clock, MaterialNavigationEntry[] entries,
        Func<int> selected, Action<int> select, Node? header, string name, List<Node> destinations)
    {
        _owner = owner;
        _entries = entries;
        _selected = selected;
        _destinations = destinations;
        Progress = Animated.Create(0, clock);
        _scrim = Stack().Background(MaterialNavigationDrawerStyles.Scrim).Opacity(() => Progress.Value * ScrimOpacity)
            .Clickable(() => owner.SetOpen(false)).Role(SemanticRole.Button).AccessibleName("Dismiss navigation drawer");
        _sheet = MaterialNavigationDrawer.Sheet(selected, select, entries, header, true, name, destinations);
        AddChild(_scrim); AddChild(_sheet);
        if (!entries.Any(static entry => entry.IsEnabled))
            this.Focusable();
        this.OnControlKeyDown(OnKeyDown, first: true);
        Binding<float>.Start(this, () => Progress.Value,
            static (node, _) => ((MaterialNavigationDrawerOverlay)node).InvalidateLayout());
        this.Direction(owner.ResolvedDirection).FocusScope(contain: true).TestId("modal-navigation-overlay")
            .Role(SemanticRole.Dialog).Semantics(s => s.Name("Navigation drawer").Modal(_owner.IsOpen));
    }

    public Node Scrim => _scrim;
    public Node Sheet => _sheet;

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

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(constraints.MaxWidth, constraints.MaxHeight));
        children[0].Measure(new Constraints(size.Width, size.Width, size.Height, size.Height));
        children[0].Place(0, 0);
        float drawerWidth = Math.Min(MaterialNavigationDrawer.ContainerWidth, size.Width);
        children[1].Measure(new Constraints(drawerWidth, drawerWidth, size.Height, size.Height));
        float progress = Math.Clamp(Progress.Value, 0, 1);
        // LayoutChild.Place takes a logical start offset and mirrors the placement for RTL layouts.
        float x = (progress - 1) * drawerWidth;
        children[1].Place(x, 0);
        return size;
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        if (_owner.IsOpen && e.Key == Key.Escape)
        {
            _owner.SetOpen(false);
            e.Handled = true;
        }
    }
}
