using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// Material 3's search, in the forms of SearchBar.kt's state-driven API: a collapsed bar and one of its expanded
/// surfaces. <see cref="SearchBar"/> grows over the window, <see cref="DockedSearchBar"/> grows downward where it stands,
/// <see cref="DockedSearchBarWithGap"/> opens a dropdown under itself, and <see cref="TopSearchBar"/> is the bar in an
/// app bar row.
/// </summary>
public static class MaterialSearchBar
{
    /// <summary>The height of a collapsed bar, from SearchBarTokens.ContainerHeight; a docked search's field keeps it.</summary>
    public const float DockedHeight = MaterialSearchBarDefaults.InputFieldHeight;

    /// <summary>
    /// The height of a full-screen search's field row once expanded, SearchViewTokens.FullScreenHeaderContainerHeight: the
    /// field and SearchBarVerticalPadding above and below it.
    /// </summary>
    public const float HeaderHeight = MaterialSearchBarDefaults.HeaderHeight;

    /// <summary>
    /// The shortest an expanded docked search is, field included, from SearchBar.kt's DockedExpandedTableMinHeight.
    /// </summary>
    public const float ResultsMinHeight = MaterialSearchBarDefaults.ResultsMinHeight;

    /// <summary>
    /// Creates the reference's <c>SearchBar</c> with an <c>ExpandedFullScreenSearchBar</c>: a bar in the page whose
    /// surface grows until it covers the window, one field node throughout, and shrinks back when it collapses.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed in the field; collapsing is the caller's to do.</param>
    /// <param name="results">Builds the results the expanded search shows.</param>
    /// <param name="state">The search's expansion, if the caller drives it.</param>
    internal static MaterialSearchBarMorphNode SearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        new(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's <c>SearchBar</c> with an <c>ExpandedDockedSearchBar</c>: a bar that stays where it is and
    /// whose surface grows downward over the page, with a divider and the results under the field.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed in the field; collapsing is the caller's to do.</param>
    /// <param name="results">Builds the results; Down moves from the field through their tab stops.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    internal static MaterialDockedSearchBarNode DockedSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        Docked(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's <c>SearchBar</c> with an <c>ExpandedDockedSearchBarWithGap</c>: a bar that stays where it
    /// is, with a dropdown of results <see cref="MaterialSearchBarDefaults.DropdownGap"/> under it, over a scrim.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed in the field; collapsing is the caller's to do.</param>
    /// <param name="results">Builds the dropdown's results.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    internal static MaterialSearchBarNode DockedSearchBarWithGap(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        return new MaterialSearchBarNode(query, onQueryChanged, accessibleName, onSubmit, results, state);
    }

    /// <summary>
    /// Creates the reference's <c>AppBarWithSearch</c> (<c>TopSearchBar</c> is its deprecated name) with an
    /// <c>ExpandedFullScreenSearchBar</c>: a search bar in an app bar row, with the bar's navigation and actions beside
    /// it, whose surface grows over the window when it expands.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="results">Builds the results the expanded search shows.</param>
    /// <param name="navigation">The app bar's leading slot, or <see langword="null"/>.</param>
    /// <param name="actions">The app bar's trailing slot, or <see langword="null"/>.</param>
    internal static MaterialTopSearchBarNode TopSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Func<Node> results,
        Node? navigation = null,
        Node? actions = null) =>
        new(query, onQueryChanged, accessibleName, results, navigation, actions);

    /// <summary>
    /// Creates the docked search bar: <see cref="DockedSearchBar"/> under its earlier name.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed in the field; collapsing is the caller's to do.</param>
    /// <param name="results">Builds the results; Down moves from the field through their tab stops.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    internal static MaterialDockedSearchBarNode Docked(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(onQueryChanged);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(onSubmit);
        ArgumentNullException.ThrowIfNull(results);
        return new MaterialDockedSearchBarNode(query, onQueryChanged, accessibleName, onSubmit, results, state);
    }
}
