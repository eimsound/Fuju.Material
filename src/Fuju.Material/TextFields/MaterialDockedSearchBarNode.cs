using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The reference's <c>SearchBar</c> with an <c>ExpandedDockedSearchBar</c>: a bar that stays where it is and whose
/// surface grows downward over the page, with a divider and the results under the field.
/// </summary>
/// <remarks>
/// <para>
/// Source: SearchBar.kt, ExpandedDockedSearchBar and DockedSearchBarLayoutImpl: the expanded surface is a popup at the
/// collapsed bar's top left corner and of its width, in SearchBarDefaults.dockedShape, so the page under it does not
/// move. The field keeps its 56 dp; the whole surface, field included, is at least 240 dp and at most two thirds of the
/// window tall, the maximum running from the bar's own height with the expansion's progress. A press outside the surface
/// collapses it. It runs on the springs of <c>rememberSearchBarState</c>.
/// </para>
/// <para>
/// The form that grew in the page's own flow was the reference's <c>DockedSearchBar</c>, which is deprecated there in
/// favour of this one.
/// </para>
/// </remarks>
public sealed class MaterialDockedSearchBarNode : Layout
{
    private readonly MaterialSearchExpansion _search;

    internal MaterialDockedSearchBarNode(Func<string> query, Action<string> onQueryChanged, string name,
        Action<string> onSubmit, Func<Node> results, MaterialSearchBarState? state = null)
    {
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        _search = new MaterialSearchExpansion(MaterialSearchForm.Docked, query, onQueryChanged, name, onSubmit,
            results(), state, hasBar: true, "material-docked-search-results");
        AddChild(_search.Pill!);
    }

    /// <summary>The search editor, the same node whether the search is collapsed or expanded.</summary>
    public TextEditorNode Field => _search.Field;

    /// <summary>The line between the field and the results in the expanded surface.</summary>
    public Node Divider => _search.Divider!;

    /// <summary>The results the expanded surface shows.</summary>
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
