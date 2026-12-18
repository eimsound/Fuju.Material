using Fuju.Platform;

namespace Fuju.Material;

/// <summary>
/// The part of the window a modal layer's content keeps clear of: the window's safe area and an on-screen keyboard,
/// the larger of the two on each edge, as Compose's <c>WindowInsets.safeDrawing</c> has it.
/// </summary>
/// <remarks>
/// Ours: Fuju shrinks only the page above a keyboard. A modal layer covers the whole window, so its scrim still does,
/// and only what it shows is kept clear. The edges are physical; <see cref="Start"/> and <see cref="End"/> read them for
/// the node's own direction, which can differ from the window's.
/// </remarks>
internal sealed class MaterialSafeDrawing
{
    private readonly Node _owner;
    private readonly Action _changed;
    private readonly bool _keyboard;
    private Effect? _watch;

    /// <summary>The cleared edges, in the window's physical left, top, right and bottom.</summary>
    internal Edges Edges { get; private set; }

    /// <param name="owner">The node whose window and direction are read.</param>
    /// <param name="changed">Lays the owner out again.</param>
    /// <param name="keyboard">Whether an on-screen keyboard is kept clear of too, or only the safe area, as Compose's
    /// <c>WindowInsets.systemBars</c> has it.</param>
    internal MaterialSafeDrawing(Node owner, Action changed, bool keyboard = true)
    {
        _owner = owner;
        _changed = changed;
        _keyboard = keyboard;
    }

    /// <summary>The start edge in the owner's direction.</summary>
    internal float Start => _owner.IsRightToLeft ? Edges.Right : Edges.Left;

    /// <summary>The end edge in the owner's direction.</summary>
    internal float End => _owner.IsRightToLeft ? Edges.Left : Edges.Right;

    /// <summary>The window's bars at the start, top and bottom, in the owner's direction, which a navigation sheet pads its
    /// content by.</summary>
    // Source: NavigationDrawer.kt, DrawerDefaults.windowInsets and WideNavigationRail.kt,
    // WideNavigationRailDefaults.windowInsets: systemBarsForVisualComponents.only(Vertical + Start).
    internal Insets StartAndVertical => new(Start, Edges.Top, 0, Edges.Bottom);

    /// <summary>
    /// Pads <paramref name="sheet"/> by <see cref="StartAndVertical"/>, so that its container still reaches under the
    /// window's bars while its content keeps clear of them. Call it before measuring the sheet.
    /// </summary>
    internal void PadSheet(Node sheet)
    {
        Insets padding = StartAndVertical;
        if (sheet.ContentPadding != padding)
            sheet.Padding(padding);
    }

    /// <summary>Starts following the window once the owner is mounted; the owner lays out again on a change.</summary>
    internal void Mount()
    {
        if (_watch is null && _owner.WindowHost?.AppWindow is { } window)
            _watch = Effect.Start(() => Update(window));
    }

    internal void Unmount()
    {
        _watch?.Dispose();
        _watch = null;
    }

    // Source: WindowInsets.safeDrawing (system bars, display cutout and ime, each side the largest), which
    // BottomSheetDefaults.modalWindowInsets and the search bar's fullScreenWindowInsets build on.
    private void Update(AppWindow window)
    {
        Edges safe = window.SafeAreaInsets.Resolve(window.Direction);
        Edges keyboard = _keyboard ? window.KeyboardInsets.Resolve(window.Direction) : default;
        var edges = new Edges(Math.Max(safe.Left, keyboard.Left), Math.Max(safe.Top, keyboard.Top),
            Math.Max(safe.Right, keyboard.Right), Math.Max(safe.Bottom, keyboard.Bottom));
        if (edges == Edges)
            return;
        Edges = edges;
        _changed();
    }
}

/// <summary>Keeps its one child clear of the window's safe area and keyboard, centred in what is left or filling it.</summary>
internal sealed class MaterialSafeDrawingBox : Layout
{
    private readonly MaterialSafeDrawing _insets;
    private readonly bool _fill;

    /// <param name="content">The content kept clear.</param>
    /// <param name="fill">Whether the content fills what is left, or is centred in it at its own size.</param>
    internal MaterialSafeDrawingBox(Node content, bool fill)
    {
        _insets = new MaterialSafeDrawing(this, InvalidateLayout);
        _fill = fill;
        AddChild(content);
    }

    /// <inheritdoc/>
    protected override void OnMount() => _insets.Mount();

    /// <inheritdoc/>
    protected override void OnUnmount() => _insets.Unmount();

    /// <summary>Only the content is hit: a press around it reaches the scrim underneath.</summary>
    protected override bool HitsContent(float x, float y) => false;

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Edges edges = _insets.Edges;
        float start = _insets.Start, end = _insets.End;
        Size size = constraints.Constrain(new Size(
            constraints.HasBoundedWidth ? constraints.MaxWidth : 0,
            constraints.HasBoundedHeight ? constraints.MaxHeight : 0));
        float width = Math.Max(0, size.Width - start - end);
        float height = Math.Max(0, size.Height - edges.Top - edges.Bottom);
        Size child = children[0].Measure(_fill
            ? Constraints.Tight(new Size(width, height))
            : new Constraints(0, width, 0, height));
        children[0].Place(start + (width - child.Width) / 2, edges.Top + (height - child.Height) / 2);
        return size;
    }
}
