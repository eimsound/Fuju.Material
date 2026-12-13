using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A search bar in an app bar row, with the bar's navigation and actions beside it, which is the reference's
/// <c>AppBarWithSearch</c> (its <c>TopSearchBar</c> is the same thing under a deprecated name) with an
/// <c>ExpandedFullScreenSearchBar</c>: the bar's surface grows from where it stands in the row until it covers the window.
/// </summary>
/// <remarks>
/// The bar in the row behaves as every collapsed search bar does: a press, Down, typing, or focus that did not arrive by
/// keyboard expands it. Ours: the row is this package's search app bar, which has no scroll behaviour of its own.
/// </remarks>
public sealed class MaterialTopSearchBarNode : Layout
{
    private readonly MaterialSearchExpansion _search;

    internal MaterialTopSearchBarNode(Func<string> query, Action<string> onQueryChanged, string accessibleName,
        Func<Node> results, Node? navigation, Node? actions)
    {
        ArgumentNullException.ThrowIfNull(results);
        _search = new MaterialSearchExpansion(MaterialSearchForm.FullScreen, query, onQueryChanged, accessibleName,
            onSubmit: null, new MaterialSearchResults(query, results), state: null, hasBar: true,
            "material-full-screen-search-results");
        _search.Overlay.TestId("material-full-screen-search");
        AddChild(MaterialAppBar.Search(_search.Pill!, navigation, actions, accessibleName + " app bar"));
    }

    /// <summary>The search editor, the same node in the app bar's row and in the expanded search.</summary>
    public TextEditorNode Field => _search.Field;

    /// <summary>The results the expanded search shows.</summary>
    public ScrollViewNode Results => _search.Results;

    /// <summary>The search's expansion, which the caller may drive.</summary>
    public MaterialSearchBarState State => _search.State;

    /// <summary>Whether the search is expanded, or expanding.</summary>
    public bool IsExpanded => _search.IsExpanded;

    /// <summary>Expands the search over the window.</summary>
    public void Expand() => _search.Expand();

    /// <summary>Collapses it, returning the page.</summary>
    public void Collapse() => _search.Collapse();

    /// <inheritdoc/>
    protected override void OnMount()
    {
        if (WindowHost is { } host)
            _search.Attach(host);
    }

    /// <inheritdoc/>
    protected override void OnUnmount() => _search.Detach();

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return constraints.Constrain(size);
    }
}
