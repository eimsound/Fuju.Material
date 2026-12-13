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

    /// <summary>How much of the window the bars take from the content, after the last layout.</summary>
    public Insets BarsPadding { get; private set; }

    private MaterialScaffoldNode Slot(ref Node? slot, Node? value)
    {
        if (ReferenceEquals(slot, value))
            return this;
        if (slot is not null)
            RemoveChildAt(IndexOfChild(slot));
        slot = value;
        if (value is not null)
            InsertChild(IndexFor(value), value);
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
        Size window = constraints.Constrain(
            new Size(constraints.HasBoundedWidth ? constraints.MaxWidth : 0, constraints.HasBoundedHeight ? constraints.MaxHeight : 0));
        float width = window.Width;
        float height = window.Height;
        var loose = new Constraints(0, width, 0, height);
        // Each slot is measured once, at the size it is placed at: the bars as wide as the window, the content in the room
        // between them, and the FAB and the snackbar at their own sizes.
        var bar = new Constraints(width, width, 0, height);

        float top = _topBar is { } topBar ? Measure(children, topBar, bar).Height : 0;
        float bottom = _bottomBar is { } bottomBar ? Measure(children, bottomBar, bar).Height : 0;
        Size fabSize = _fab is { } fabNode ? Measure(children, fabNode, loose) : default;
        float snackbarCap = MathF.Min(MathF.Max(0, width - (2 * MaterialScaffold.SnackbarInset)), MaterialScaffold.SnackbarMaxWidth);
        Size snackbar = _snackbar is { } snackbarNode
            ? Measure(children, snackbarNode, new Constraints(0, snackbarCap, 0, height))
            : default;
        _ = Measure(children, _content, Constraints.Tight(new Size(width, MathF.Max(0, height - top - bottom))));

        BarsPadding = new Insets(0, top, 0, bottom);

        // The FAB sits 16 dp from the window's edge and above the bottom bar; over it for EndOverlay. Positions are from the
        // start edge: the layout mirrors them in right-to-left.
        float fabLeft = _fabPosition switch
        {
            MaterialFabPosition.Start => MaterialScaffold.FabSpacing,
            MaterialFabPosition.Center => (width - fabSize.Width) / 2,
            _ => width - MaterialScaffold.FabSpacing - fabSize.Width,
        };
        float fabBottomOffset = fabSize.Height > 0
            ? (_fabPosition == MaterialFabPosition.EndOverlay || _bottomBar is null
                ? fabSize.Height + MaterialScaffold.FabSpacing
                : bottom + fabSize.Height + MaterialScaffold.FabSpacing)
            : 0;
        float fabTop = height - fabBottomOffset;

        // The snackbar is centred, above whichever of the FAB and the bar comes last.
        float snackbarBottom = snackbar.Height > 0
            ? MaterialScaffold.SnackbarInset + snackbar.Height + (fabSize.Height > 0 ? fabBottomOffset : bottom)
            : 0;
        float snackbarLeft = (width - snackbar.Width) / 2;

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
                child.Place(0, top);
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
