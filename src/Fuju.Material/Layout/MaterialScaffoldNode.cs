using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// A Material scaffold: the app's content between a top bar and a bottom bar, with a floating action button and a
/// snackbar placed over it, as Scaffold.kt lays them out.
/// </summary>
/// <remarks>
/// <para>
/// Ours: Compose places the content at the scaffold's origin, under the bars, and hands it the bars' heights as padding
/// for the content to apply. The content here is laid out in the space the bars leave instead, which is what content
/// that applies that padding to itself comes to under an opaque bar, and what a collapsing top bar needs in Fuju: the
/// bar takes the scroll before the content does (<see cref="MaterialAppBarScrollBehavior"/>), so the content keeps its
/// offset while its box grows by what the bar gave up, as a Compose list's does when its padding shrinks. The geometry
/// of the floating action button and the snackbar is Scaffold.kt's: 16 dp from the edge and above the bottom bar, the
/// snackbar centred above whichever of the two comes last. <see cref="BarsPadding"/> reports the bars' heights.
/// </para>
/// <para>
/// The slots are kept in one order whatever order they were given in: top bar, content, snackbar, bottom bar, button.
/// Scaffold.kt paints content, top bar, snackbar, bottom bar and button in that order and moves focus through top bar,
/// content, snackbar, button and bottom bar. Ours: a Fuju node's children are painted and tabbed through in one order,
/// so the button, which must be painted over the bottom bar it may overlap, is also reached after it.
/// </para>
/// </remarks>
public sealed class MaterialScaffoldNode : Layout
{

    private readonly Node _content;
    private Node? _topBar;
    private Node? _bottomBar;
    private Node? _fab;
    private Node? _snackbar;
    private MaterialFabPosition _fabPosition = MaterialFabPosition.End;
    private MaterialSafeDrawing? _insets;
    private bool? _paddedRightToLeft;
    private Insets _topBarOwnPadding;
    private Insets _bottomBarOwnPadding;

    internal MaterialScaffoldNode(Node content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _content = content;
        AddChild(content);
        // Source: Scaffold.kt, Scaffold: a Surface of `containerColor = MaterialTheme.colorScheme.background` whose
        // content colour is contentColorFor(containerColor), OnBackground.
        this.Background(MaterialColors.Background).Foreground(MaterialColors.OnBackground);
    }

    /// <summary>The bar at the top of the window, or <see langword="null"/>.</summary>
    public Node? TopBar => _topBar;

    /// <summary>The bar at the bottom of the window, or <see langword="null"/>.</summary>
    public Node? BottomBar => _bottomBar;

    /// <summary>The floating action button, or <see langword="null"/>.</summary>
    public Node? FloatingActionButton => _fab;

    /// <summary>The snackbar the slot currently shows, or <see langword="null"/>.</summary>
    public Node? ShownSnackbar => _snackbar;

    /// <summary>Puts a bar at the top of the window; <see langword="null"/> removes it.</summary>
    /// <param name="bar">The bar, such as a <see cref="MaterialAppBar"/> factory's node.</param>
    public MaterialScaffoldNode WithTopBar(Node? bar) => Slot(ref _topBar, bar);

    /// <summary>Puts a bar at the bottom of the window; <see langword="null"/> removes it.</summary>
    /// <param name="bar">The bar, such as a navigation bar.</param>
    public MaterialScaffoldNode WithBottomBar(Node? bar) => Slot(ref _bottomBar, bar);

    /// <summary>Puts a floating action button over the content; <see langword="null"/> removes it.</summary>
    /// <param name="fab">The button.</param>
    /// <param name="position">Where it sits across the window.</param>
    public MaterialScaffoldNode WithFab(Node? fab, MaterialFabPosition position = MaterialFabPosition.End)
    {
        _fabPosition = position;
        Slot(ref _fab, fab);
        InvalidateOwnLayout();
        return this;
    }

    /// <summary>
    /// Reads the snackbar to show over the content, above the bottom bar and the floating action button. The function is
    /// tracked, so a host that shows and hides a snackbar lays the scaffold out again.
    /// </summary>
    /// <param name="snackbar">Reads the snackbar's node, or <see langword="null"/> for none.</param>
    public MaterialScaffoldNode WithSnackbar(Func<Node?> snackbar)
    {
        ArgumentNullException.ThrowIfNull(snackbar);
        Binding<Node?>.Start(this, snackbar, static (node, value) => ((MaterialScaffoldNode)node).Slot(ref ((MaterialScaffoldNode)node)._snackbar, value));
        return this;
    }

    /// <summary>
    /// How much of the window the bars take from the content, after the last layout. With
    /// <see cref="WithWindowInsets"/>, a side without a bar reports the window's safe area there, so this is the
    /// padding Scaffold.kt hands its content.
    /// </summary>
    public Insets BarsPadding { get; private set; }

    /// <summary>Whether the scaffold keeps its parts clear of the window's safe area; see
    /// <see cref="WithWindowInsets"/>.</summary>
    public bool KeepsClearOfWindowInsets => _insets is not null;

    /// <summary>
    /// Keeps the scaffold's parts clear of the window's safe area, for a scaffold that fills a window made with
    /// <see cref="Window.EdgeToEdge"/>: the top bar and the bottom bar reach under the system bars with their content
    /// padded clear of them, the content sits between them and clear of the sides, and the floating action button and
    /// the snackbar stay above the bottom of the safe area.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Source: Scaffold.kt, <c>contentWindowInsets</c> (<c>ScaffoldDefaults.contentWindowInsets</c>, the system bars),
    /// which the content gets on a side without a bar, and which places the button and the snackbar; and AppBar.kt and
    /// NavigationBar.kt, whose bars pad themselves by the system bars at the top or at the bottom and at their sides.
    /// </para>
    /// <para>
    /// Ours: the scaffold adds the window's insets to the padding each bar has of its own, so any bar, not only
    /// Material's, reaches under the system bars with its background. A bar that keeps clear of the safe area itself
    /// would be padded twice. An on-screen keyboard is left to the content, as the source's defaults leave it. A window
    /// that is not edge to edge already lays the page out inside the safe area; leave this off there.
    /// </para>
    /// </remarks>
    /// <param name="enabled">Whether the scaffold keeps clear of the window's insets.</param>
    public MaterialScaffoldNode WithWindowInsets(bool enabled = true)
    {
        if (enabled == _insets is not null)
            return this;
        if (enabled)
        {
            _insets = new MaterialSafeDrawing(this, OnInsetsChanged, keyboard: false);
            _topBarOwnPadding = _topBar?.ContentPadding ?? default;
            _bottomBarOwnPadding = _bottomBar?.ContentPadding ?? default;
            if (IsMounted)
                _insets.Mount();
        }
        else
        {
            _insets!.Unmount();
            _insets = null;
        }

        PadBars();
        InvalidateOwnLayout();
        return this;
    }

    /// <inheritdoc/>
    protected override void OnMount() => _insets?.Mount();

    /// <inheritdoc/>
    protected override void OnUnmount() => _insets?.Unmount();

    private void OnInsetsChanged()
    {
        PadBars();
        InvalidateOwnLayout();
    }

    /// <summary>Gives the bars their own padding and, while the scaffold keeps clear of the window's insets, the
    /// insets on their sides of the window.</summary>
    private void PadBars()
    {
        _paddedRightToLeft = IsRightToLeft;
        Edges edges = _insets?.Edges ?? default;
        float start = _insets?.Start ?? 0;
        float end = _insets?.End ?? 0;
        if (_topBar is { } top)
        {
            Insets own = _topBarOwnPadding;
            top.ContentPadding = new Insets(own.Start + start, own.Top + edges.Top, own.End + end, own.Bottom);
        }

        if (_bottomBar is { } bottom)
        {
            Insets own = _bottomBarOwnPadding;
            bottom.ContentPadding = new Insets(own.Start + start, own.Top, own.End + end, own.Bottom + edges.Bottom);
        }
    }

    private MaterialScaffoldNode Slot(ref Node? slot, Node? value)
    {
        if (ReferenceEquals(slot, value))
            return this;
        if (slot is not null)
        {
            // A bar given back leaves with the padding it came with.
            if (_insets is not null && ReferenceEquals(slot, _topBar))
                slot.ContentPadding = _topBarOwnPadding;
            else if (_insets is not null && ReferenceEquals(slot, _bottomBar))
                slot.ContentPadding = _bottomBarOwnPadding;
            RemoveChildAt(IndexOfChild(slot));
        }

        slot = value;
        if (value is not null)
        {
            if (_insets is not null && ReferenceEquals(value, _topBar))
                _topBarOwnPadding = value.ContentPadding;
            else if (_insets is not null && ReferenceEquals(value, _bottomBar))
                _bottomBarOwnPadding = value.ContentPadding;
            InsertChild(IndexFor(value), value);
        }

        if (_insets is not null)
            PadBars();
        InvalidateOwnLayout();
        return this;
    }

    /// <summary>Where a slot's node goes among the children: after the slots that come before it in the fixed order.</summary>
    private int IndexFor(Node value)
    {
        // The order of the remarks: top bar, content, snackbar, bottom bar, button.
        ReadOnlySpan<Node?> order = [_topBar, _content, _snackbar, _bottomBar, _fab];
        int index = 0;
        foreach (Node? slot in order)
        {
            if (ReferenceEquals(slot, value))
                break;
            if (slot is not null)
                index++;
        }

        return index;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // The bars' side insets are given as start and end, so a change of direction pads them again, before they are
        // measured.
        if (_insets is not null && _paddedRightToLeft != IsRightToLeft)
            PadBars();
        Size window = constraints.Constrain(
            new Size(constraints.HasBoundedWidth ? constraints.MaxWidth : 0, constraints.HasBoundedHeight ? constraints.MaxHeight : 0));
        float width = window.Width;
        float height = window.Height;
        // Source: Scaffold.kt, ScaffoldLayout: the window's insets, zero unless the scaffold keeps clear of them. The
        // button and the snackbar respect only the bottom and the sides.
        float start = _insets?.Start ?? 0;
        float end = _insets?.End ?? 0;
        float insetTop = _insets?.Edges.Top ?? 0;
        float insetBottom = _insets?.Edges.Bottom ?? 0;
        float across = MathF.Max(0, width - start - end);
        var loose = new Constraints(0, across, 0, MathF.Max(0, height - insetBottom));
        // Each slot is measured once, at the size it is placed at: the bars as wide as the window, the content in the room
        // between them, and the FAB and the snackbar at their own sizes.
        var bar = new Constraints(width, width, 0, height);

        float top = _topBar is { } topBar ? Measure(children, topBar, bar).Height : insetTop;
        float bottom = _bottomBar is { } bottomBar ? Measure(children, bottomBar, bar).Height : insetBottom;
        Size fabSize = _fab is { } fabNode ? Measure(children, fabNode, loose) : default;
        float snackbarCap = MathF.Min(MathF.Max(0, across - (2 * MaterialScaffold.SnackbarInset)), MaterialScaffold.SnackbarMaxWidth);
        Size snackbar = _snackbar is { } snackbarNode
            ? Measure(children, snackbarNode, new Constraints(0, snackbarCap, 0, height))
            : default;
        _ = Measure(children, _content, Constraints.Tight(new Size(across, MathF.Max(0, height - top - bottom))));

        BarsPadding = new Insets(start, top, end, bottom);

        // The FAB sits 16 dp from the window's edge and above the bottom bar; over it for EndOverlay. Positions are from the
        // start edge: the layout mirrors them in right-to-left.
        float fabLeft = _fabPosition switch
        {
            MaterialFabPosition.Start => MaterialScaffold.FabSpacing + start,
            MaterialFabPosition.Center => (width - fabSize.Width + start - end) / 2,
            _ => width - MaterialScaffold.FabSpacing - fabSize.Width - end,
        };
        float fabBottomOffset = fabSize.Height > 0
            ? (_fabPosition == MaterialFabPosition.EndOverlay || _bottomBar is null
                ? fabSize.Height + MaterialScaffold.FabSpacing + insetBottom
                : bottom + fabSize.Height + MaterialScaffold.FabSpacing)
            : 0;
        float fabTop = height - fabBottomOffset;

        // The snackbar is centred, above whichever of the FAB and the bar comes last.
        float snackbarBottom = snackbar.Height > 0
            ? MaterialScaffold.SnackbarInset + snackbar.Height + (fabSize.Height > 0 ? fabBottomOffset : bottom)
            : 0;
        float snackbarLeft = (width - snackbar.Width + start - end) / 2;

        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            Node node = child.Node;
            if (ReferenceEquals(node, _topBar))
                child.Place(0, 0);
            else if (ReferenceEquals(node, _bottomBar))
                child.Place(0, height - bottom);
            else if (ReferenceEquals(node, _fab))
                child.Place(fabLeft, fabTop);
            else if (ReferenceEquals(node, _snackbar))
                child.Place(snackbarLeft, height - snackbarBottom);
            else
                child.Place(start, top);
        }

        return window;
    }

    private static Size Measure(LayoutChildren children, Node node, Constraints constraints)
    {
        for (int i = 0; i < children.Count; i++)
            if (ReferenceEquals(children[i].Node, node))
                return children[i].Measure(constraints);
        return default;
    }
}
