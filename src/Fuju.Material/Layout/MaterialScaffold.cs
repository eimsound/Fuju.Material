using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Where a scaffold puts its floating action button across the window.</summary>
public enum MaterialFabPosition : byte
{
    /// <summary>At the logical start, as Compose's <c>FabPosition.Start</c>.</summary>
    Start = 0,

    /// <summary>At the logical end, above the bottom bar: Compose's default.</summary>
    End = 1,

    /// <summary>Centred, as Compose's <c>FabPosition.Center</c>.</summary>
    Center = 2,

    /// <summary>At the logical end, over the bottom bar rather than above it.</summary>
    EndOverlay = 3,
}

/// <summary>
/// A Material scaffold: the app's content between a top bar and a bottom bar, with a floating action button and a
/// snackbar placed over it, as Scaffold.kt lays them out.
/// </summary>
/// <remarks>
/// Ours: Composed places the content at the window's origin and hands it the bars' heights as padding, so content can
/// scroll under a bar. The bars here are opaque window furniture and Fuju clips a child to its parent, so the content is
/// laid out in the space the bars leave instead; the geometry the FAB and the snackbar use is Compose's — 16 dp from the
/// edge and above the bottom bar, the snackbar centred above whichever of the two comes last.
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
            AddChild(value);
        InvalidateOwnLayout();
        return this;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size window = constraints.Constrain(
            new Size(constraints.HasBoundedWidth ? constraints.MaxWidth : 0, constraints.HasBoundedHeight ? constraints.MaxHeight : 0));
        float width = window.Width;
        float height = window.Height;
        var loose = new Constraints(0, width, 0, height);

        float top = _topBar is { } topBar ? Measure(children, topBar, loose).Height : 0;
        float bottom = _bottomBar is { } bottomBar ? Measure(children, bottomBar, loose).Height : 0;
        Size fabSize = _fab is { } fabNode ? Measure(children, fabNode, loose) : default;
        float snackbarCap = MathF.Min(MathF.Max(0, width - (2 * MaterialScaffold.SnackbarInset)), MaterialScaffold.SnackbarMaxWidth);
        Size snackbar = _snackbar is { } bar
            ? Measure(children, bar, new Constraints(0, snackbarCap, 0, height))
            : default;
        Size content = Measure(children, _content, new Constraints(0, width, 0, MathF.Max(0, height - top - bottom)));

        BarsPadding = new Insets(0, top, 0, bottom);

        // The FAB sits 16 dp from the window's edge and above the bottom bar; over it for EndOverlay.
        float fabLeft = _fabPosition switch
        {
            MaterialFabPosition.Start => IsRightToLeft ? width - MaterialScaffold.FabSpacing - fabSize.Width : MaterialScaffold.FabSpacing,
            MaterialFabPosition.Center => (width - fabSize.Width) / 2,
            MaterialFabPosition.EndOverlay => IsRightToLeft ? MaterialScaffold.FabSpacing : width - MaterialScaffold.FabSpacing - fabSize.Width,
            _ => IsRightToLeft ? MaterialScaffold.FabSpacing : width - MaterialScaffold.FabSpacing - fabSize.Width,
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
                Place(child, 0, 0, width, top);
            else if (ReferenceEquals(node, _bottomBar))
                Place(child, 0, height - bottom, width, bottom);
            else if (ReferenceEquals(node, _fab))
                Place(child, fabLeft, fabTop, fabSize.Width, fabSize.Height);
            else if (ReferenceEquals(node, _snackbar))
                Place(child, snackbarLeft, height - snackbarBottom, snackbar.Width, snackbar.Height);
            else
                Place(child, 0, top, width, MathF.Max(0, height - top - bottom));
        }

        _ = content;
        return window;
    }

    private static Size Measure(LayoutChildren children, Node node, Constraints constraints)
    {
        for (int i = 0; i < children.Count; i++)
            if (ReferenceEquals(children[i].Node, node))
                return children[i].Measure(constraints);
        return default;
    }

    private static void Place(LayoutChild child, float x, float y, float width, float height)
    {
        child.Measure(Constraints.Tight(new Size(MathF.Max(0, width), MathF.Max(0, height))));
        child.Place(x, y);
    }
}

/// <summary>Material 3's scaffold, as Fuju builds one.</summary>
public static class MaterialScaffold
{
    /// <summary>The gap between the floating action button and the window's edge or the bar under it, in logical pixels.</summary>
    public const float FabSpacing = 16;

    /// <summary>The inset a snackbar keeps from the window's edges, from SnackbarHost's 12 dp padding.</summary>
    public const float SnackbarInset = 12;

    /// <summary>The width a snackbar stops growing at, from Snackbar.kt's <c>ContainerMaxWidth</c>.</summary>
    public const float SnackbarMaxWidth = 600;

    /// <summary>Creates a scaffold around the app's content; add its bars, button and snackbar to it.</summary>
    /// <param name="content">The content, laid out in the space the bars leave.</param>
    internal static MaterialScaffoldNode Create(Node content) => new(content);
}
