using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A search bar in an app bar row, with the bar's navigation and actions beside it, which is the reference's
/// <c>AppBarWithSearch</c> (its <c>TopSearchBar</c> is the same thing under a deprecated name) with an
/// <c>ExpandedFullScreenSearchBar</c>: the bar's surface grows from where it stands in the row until it covers the window.
/// </summary>
/// <remarks>
/// The bar in the row behaves as every collapsed search bar does: a press, Down, typing, or focus that did not arrive by
/// keyboard expands it. The row follows the scroll behaviour shared with the content below it.
/// </remarks>
public sealed class MaterialTopSearchBarNode : Layout
{
    private readonly MaterialSearchExpansion _search;

    internal MaterialTopSearchBarNode(MaterialSearchInput input, Func<Node> results,
        Node? navigation, Node? actions, MaterialSearchBarState? state,
        MaterialAppBarScrollBehavior? scrollBehavior, MaterialSearchForm form)
    {
        _search = new MaterialSearchExpansion(form, input, results, state, hasBar: true,
            "material-full-screen-search-results");
        _search.Overlay.TestId(form == MaterialSearchForm.Contained
            ? "material-contained-search"
            : "material-full-screen-search");
        AddChild(MaterialAppBar.Search(_search.Pill!, navigation, actions, scrollBehavior: scrollBehavior));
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

    /// <summary>Empties the query and notifies its owner.</summary>
    public void ClearQuery() => _search.ClearQuery();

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
