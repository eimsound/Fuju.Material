using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The reference's <c>SearchBar</c> with an <c>ExpandedDockedSearchBarWithGap</c>: a bar that stays where it is, with a
/// dropdown of results opening a small gap under it, over a scrim.
/// </summary>
/// <remarks>
/// Source: SearchBar.kt, ExpandedDockedSearchBarWithGap and DockedSearchBarLayout: a window-wide popup draws
/// SearchBarDefaults.dockedDropdownScrimColor at the expansion's progress, and a press on it collapses the search; the
/// field keeps its own container, and the dropdown, 2 dp under it and cornered 12 dp, fades on a short tween while its
/// content slides in from half its height above. The bar and its dropdown together take at most half the window. It runs
/// on the springs of <c>rememberSearchBarWithGapState</c>: the default spatial one out, the fast one back.
/// </remarks>
public sealed class MaterialSearchBarNode : Layout
{
    private readonly MaterialSearchExpansion _search;

    internal MaterialSearchBarNode(Func<string> query, Action<string> onQueryChanged, string name, Action<string> onSubmit,
        Func<Node> results, MaterialSearchBarState? state = null)
    {
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        _search = new MaterialSearchExpansion(MaterialSearchForm.DockedWithGap, query, onQueryChanged, name, onSubmit,
            results(), state, hasBar: true, "material-search-dropdown-results");
        Positional = _search.Pill!.TestId("material-search-field");
        AddChild(Positional);
    }

    /// <summary>The search editor, the same node whether the search is collapsed or expanded.</summary>
    public TextEditorNode Field => _search.Field;

    /// <summary>The collapsed bar, which the dropdown opens under.</summary>
    public Node Positional { get; }

    /// <summary>The results the dropdown shows.</summary>
    public ScrollViewNode Results => _search.Results;

    /// <summary>The search's expansion, which the caller may drive.</summary>
    public MaterialSearchBarState State => _search.State;

    /// <summary>Whether the search is expanded, or expanding.</summary>
    public bool IsExpanded => _search.IsExpanded;

    /// <summary>Expands the search, if it is enabled and in a window.</summary>
    public void Expand() => _search.Expand();

    /// <summary>Collapses it to its bar.</summary>
    public void Collapse() => _search.Collapse();

    /// <summary>Empties the query, telling the caller.</summary>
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
