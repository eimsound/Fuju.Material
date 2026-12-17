using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The reference's <c>SearchBar</c> with an <c>ExpandedFullScreenSearchBar</c>: a bar in the page whose surface grows
/// until it covers the window, and shrinks back to the bar when it collapses.
/// </summary>
/// <remarks>
/// <para>
/// Source: SearchBar.kt, FullScreenSearchBarLayout: the surface's bounds run from the bar's to the window's with the
/// expansion's progress, its corner from 28 dp to square, the field keeps its 56 dp height and gains 8 dp above and
/// below, and a divider and the results, whose opacity is the progress, fill the rest. There is no scrim and no shadow.
/// The expansion runs on the springs of <c>rememberSearchBarState</c>: the slow spatial one out, the default one back.
/// </para>
/// <para>
/// In the contained form the field keeps its rounded container and the surface behind it fades in.
/// Source: SearchBar.kt, ExpandedFullScreenContainedSearchBar.
/// </para>
/// <para>
/// The bar expands when it is pressed, when Down is pressed in it, when text is typed in it, and when focus reaches it
/// other than by keyboard; Escape, Back and the state collapse it. Enter hands the query to the caller and leaves the
/// expansion alone, as the reference's <c>onSearch</c> does.
/// </para>
/// </remarks>
public sealed class MaterialSearchBarMorphNode : Layout
{
    private readonly MaterialSearchExpansion _search;

    internal MaterialSearchBarMorphNode(MaterialSearchInput input, Func<Node> results,
        MaterialSearchBarState? state, MaterialSearchForm form)
    {
        _search = new MaterialSearchExpansion(form, input, results, state, hasBar: true,
            "material-search-results");
        AddChild(_search.Pill!);
    }

    /// <summary>The search editor, the same node whether the search is collapsed or expanded.</summary>
    public TextEditorNode Field => _search.Field;

    /// <summary>The results the search shows while it is expanded.</summary>
    public ScrollViewNode Results => _search.Results;

    /// <summary>The search's expansion, which the caller may drive.</summary>
    public MaterialSearchBarState State => _search.State;

    /// <summary>Whether the search is expanded, or expanding.</summary>
    public bool IsExpanded => _search.IsExpanded;

    /// <summary>How far the search has grown, from 0 at the bar to 1 covering the window.</summary>
    public float Progress => Math.Clamp(_search.State.RawProgress, 0, 1);

    /// <summary>Expands the search over the window.</summary>
    public void Expand() => _search.Expand();

    /// <summary>Collapses it, returning the field to the page.</summary>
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
