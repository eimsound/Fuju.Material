using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates a caller-dismissed full-screen Material search overlay.</summary>
public static class MaterialFullScreenSearch
{
    /// <summary>How far a shown search expands.</summary>
    public enum Expansion
    {
        /// <summary>The search covers the window, its surface reaching every edge (SearchBar.kt's expanded full-screen bar).</summary>
        FullScreen,

        /// <summary>
        /// The search keeps the window's margins: it grows into a rounded container inset from every edge, over the dimmed
        /// page, which is SearchBar.kt's <c>ExpandedFullScreenContainedSearchBar</c>.
        /// </summary>
        Contained,
    }

    /// <summary>The margin a contained search keeps from the window's edges, from SearchBarVerticalPadding and its peers.</summary>
    public const float ContainedMargin = 16;

    /// <summary>
    /// The height of an expanded search's header, from SearchViewTokens.FullScreenHeaderContainerHeight: taller than the
    /// 56 dp field, because the search view is its own surface rather than a field in a bar.
    /// </summary>
    public const float HeaderHeight = 72;

    /// <summary>The corner a contained search's container takes, from SearchViewTokens' container shape.</summary>
    public const float ContainedCorner = 28;

    /// <summary>Shows a full-window search editor and scrollable results. Escape closes and restores prior focus.</summary>
    /// <param name="host">The window to show it in.</param>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="results">Builds the results, in the search's own scrolling viewport.</param>
    /// <param name="expansion">Whether the search covers the window or keeps its margins.</param>
    public static MaterialFullScreenSearchSession Show(WindowHost host, Func<string> query,
        Action<string> onQueryChanged, Func<Node> results, Expansion expansion = Expansion.FullScreen)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentNullException.ThrowIfNull(results);
        return new MaterialFullScreenSearchSession(host, query, onQueryChanged, results, expansion);
    }
}

/// <summary>Controls a shown full-screen search overlay.</summary>
public sealed class MaterialFullScreenSearchSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly FullScreenSearchPresentation _presentation;
    private readonly Node _overlay;
    private readonly Node? _returnFocus;
    private bool _closed;
    private bool _closing;
    private int _generation;
    private Node? _activeResult;

    internal MaterialFullScreenSearchSession(WindowHost host, Func<string> query, Action<string> onQueryChanged,
        Func<Node> results, MaterialFullScreenSearch.Expansion expansion = MaterialFullScreenSearch.Expansion.FullScreen)
    {
        _host = host;
        _returnFocus = host.FocusedNode ?? host.LastFocused;
        // The search view is one surface, so its field is flat: no pill of its own and no outline, as
        // SearchBarDefaults.InputField draws it inside the expanded container.
        Field = TextField(query, onQueryChanged)
            .Role(SemanticRole.SearchInput).AccessibleName("Search")
            .ClearButton(true).TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialColors.OnSurface).Background(Color.Transparent)
            .Border(0, Color.Transparent).CornerRadius(0).Padding(new Insets(16, 0, 8, 0))
            .MinHeight(MaterialSearchBarTokens.FieldHeight);
        Field.PlaceholderText = "Search";
        Field.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down || e.Handled) return;
            if (e.Key.Named == NamedKey.ArrowDown && FocusResult(1)) e.Handled = true;
            else if (e.Key.Named == NamedKey.ArrowUp && FocusResult(-1)) e.Handled = true;
        }, first: true);
        var resultContent = new FullScreenSearchResults(query, results);
        Results = ScrollView(Column(resultContent).Padding(8).AlignItems(Align.Stretch))
            .Focusable(false).Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .TestId("material-full-screen-search-results");
        // SearchBar.kt's expanded search leads with Back, which is how it is dismissed by pointer, in a header
        // FullScreenHeaderContainerHeight (72 dp) tall.
        Node header = Row(MaterialIconButton.Standard("Back", Glyphs.Back, Close), Field.Grow())
            .AlignItems(Align.Center).MinHeight(MaterialFullScreenSearch.HeaderHeight).Padding(new Insets(4, 0, 4, 8));
        Node content = Column(header, Results.Grow())
            .Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface)
            .Elevation(MaterialSearchBarTokens.ResultsElevation)
            .Role(SemanticRole.Dialog).Semantics(s => s.Name("Search").Modal(true));
        // A contained search keeps the window's margins and grows into a rounded container over the dimmed page, where the
        // full-screen one reaches every edge and stands on its own surface.
        if (expansion == MaterialFullScreenSearch.Expansion.Contained)
        {
            // Containment: SearchViewTokens puts CornerExtraLarge on a contained search and CornerNone on a full-screen one.
            Node card = Stack(content.CornerRadius(new RelativeCornerRadii(MaterialFullScreenSearch.ContainedCorner)))
                .AlignItems(Align.Stretch).TestId("material-contained-search");
            content = Stack(card)
                .Padding(new Insets(MaterialFullScreenSearch.ContainedMargin))
                .AlignItems(Align.Stretch);
        }
        _presentation = new FullScreenSearchPresentation(content, host.Clock);
        Node blocker = Stack().Cell(0, 0).AlignSelf(Align.Stretch).Focusable(false).TabStop(false).AccessibilityHidden();
        _overlay = Grid([Star], [Star], blocker, _presentation.Cell(0, 0).AlignSelf(Align.Stretch))
            .FocusScope(contain: true).TestId("material-full-screen-search");
        _overlay.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down || e.Handled) return;
            if (e.Key.Named == NamedKey.Escape) { Close(); e.Handled = true; return; }
            if (e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowUp && IsFocusedResult(_host.FocusedNode) && FocusResult(e.Key.Named == NamedKey.ArrowDown ? 1 : -1))
                e.Handled = true;
        }, first: true);
        host.ShowOverlay(_overlay, modal: true);
        Field.Focus();
        _ = _presentation.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }

    /// <summary>The search editor.</summary>
    public TextEditorNode Field { get; }
    /// <summary>The bounded scrolling results viewport.</summary>
    public ScrollViewNode Results { get; }
    /// <summary>Whether the overlay remains open.</summary>
    public bool IsOpen => !_closed && !_closing;
    private bool FocusResult(int step)
    {
        Node? focused = _host.FocusedNode;
        if (focused is not null && !ReferenceEquals(focused, Field) && !IsDescendantOf(focused, Results)) return false;
        List<Node> candidates = [];
        CollectFocusable(Results, candidates);
        if (candidates.Count == 0) return false;
        int index = focused is null || ReferenceEquals(focused, Field) ? -1 : candidates.IndexOf(focused);
        int next = index < 0 ? (step > 0 ? 0 : candidates.Count - 1) : Math.Clamp(index + step, 0, candidates.Count - 1);
        _activeResult = candidates[next];
        _activeResult.Focus();
        Scroller.BringIntoView(_activeResult);
        return true;
    }
    private bool IsFocusedResult(Node? node) => node is not null && IsDescendantOf(node, Results);
    private static bool IsDescendantOf(Node node, Node ancestor)
    {
        for (Node? current = node; current is not null; current = current.Parent)
            if (ReferenceEquals(current, ancestor)) return true;
        return false;
    }
    private static void CollectFocusable(Node node, List<Node> candidates)
    {
        if (node.IsMounted && node.IsTabStop && node.IsEffectivelyEnabled) candidates.Add(node);
        foreach (Node child in node.Children) CollectFocusable(child, candidates);
    }
    /// <summary>Closes the overlay and restores focus to the node focused before opening.</summary>
    public void Close()
    {
        if (_closed || _closing) return;
        _closing = true;
        int generation = ++_generation;
        _ = FinishClose(generation);
    }
    /// <summary>Reverses a closing transition while retaining the same mounted editor and overlay.</summary>
    public void Reopen()
    {
        if (_closed) throw new InvalidOperationException("A completed search session cannot be reopened; open a new session from its trigger.");
        if (!_closing) return;
        _closing = false;
        _generation++;
        _ = _presentation.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        Field.Focus();
    }
    private async Task FinishClose(int generation)
    {
        bool finished = _host.Clock.ReducesMotion || await _presentation.Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (!finished || generation != _generation || !_closing) return;
        _closed = true;
        _closing = false;
        _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
    }
    /// <inheritdoc/>
    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        _closing = false;
        _generation++;
        _presentation.Stop();
        _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
    }
}

/// <summary>Animates the visible panel's viewport geometry; the outer overlay remains full-screen and modal.</summary>
internal sealed class FullScreenSearchPresentation : Layout
{
    private Effect? _effect;
    private float _progress;
    internal FullScreenSearchPresentation(Node content, AnimationClock clock)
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

/// <summary>Rebuilds caller-owned result content when the query observable changes, without replacing the editor.</summary>
internal sealed class FullScreenSearchResults : Layout
{
    private readonly Func<Node> _factory;
    private Node _content;
    internal FullScreenSearchResults(Func<string> query, Func<Node> factory)
    {
        _factory = factory;
        _content = factory();
        AddChild(_content);
        Binding<string>.Start(this, query, static (node, _) => ((FullScreenSearchResults)node).Refresh());
    }
    private void Refresh()
    {
        RemoveChildAt(0);
        _content = _factory();
        AddChild(_content);
        InvalidateLayout();
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return constraints.Constrain(size);
    }
}
