using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// Material 3's search, in the four forms the reference offers: a bar in the page that grows into a search view
/// (<see cref="SearchBar"/>), one that stays put with its table in its own container (<see cref="DockedSearchBar"/>), one
/// whose table hangs beneath it (<see cref="DockedSearchBarWithGap"/>), and a field in an app bar row
/// (<see cref="TopSearchBar"/>).
/// </summary>
public static class MaterialSearchBar
{
    /// <summary>
    /// Creates a bar whose table drops out of it, which is SearchBar.kt's <c>ExpandedDockedSearchBarWithGap</c>. Named
    /// <c>Create</c> before the factories took the reference's names; <see cref="DockedSearchBarWithGap"/> is the same call.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds expanded results. Arrow keys move among tab stops, and Enter invokes the active result's click action.</param>
    /// <param name="state">
    /// The bar's expansion, if the caller drives it; without one the bar expands when its field is focused, as it always
    /// has.
    /// </param>
    public static MaterialSearchBarNode Create(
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
    /// The height of a docked bar while it is collapsed, from SearchBarTokens.ContainerHeight: only its field.
    /// </summary>
    public const float DockedHeight = MaterialSearchBarDefaults.InputFieldHeight;

    /// <summary>
    /// The height of a search's header while it is open, from SearchViewTokens.FullScreenHeaderContainerHeight: a docked
    /// bar's grows to it as it opens, and an expanded search keeps it.
    /// </summary>
    public const float HeaderHeight = MaterialSearchBarDefaults.HeaderHeight;

    /// <summary>The shortest a search bar's results table gets, from SearchBar.kt's DockedExpandedTableMinHeight.</summary>
    public const float ResultsMinHeight = MaterialSearchBarDefaults.ResultsMinHeight;

    /// <summary>
    /// Creates the reference's <c>SearchBar</c>: a field in the page that grows into a search view filling the window, one
    /// field node throughout, and shrinks back to itself when it closes.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the results the search view shows.</param>
    /// <param name="state">The search's expansion, if the caller drives it.</param>
    public static MaterialSearchBarMorphNode SearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        new(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's <c>DockedSearchBar</c>: the field, a divider and a bounded results table in one container.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the table's rows; the arrow keys move through their tab stops.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialDockedSearchBarNode DockedSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        Docked(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's docked dropdown, <c>ExpandedDockedSearchBarWithGap</c>: the field with its own surface and a
    /// table hanging <see cref="MaterialSearchBarDefaults.DropdownGap"/> below it.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the dropdown's rows.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialSearchBarNode DockedSearchBarWithGap(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Action<string> onSubmit,
        Func<Node> results,
        MaterialSearchBarState? state = null) =>
        Create(query, onQueryChanged, accessibleName, onSubmit, results, state);

    /// <summary>
    /// Creates the reference's <c>TopSearchBar</c>: a search field in an app bar row, with the bar's navigation and actions
    /// beside it. Pressing the field opens the search view the results are shown in.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="results">Builds the results the search view shows.</param>
    /// <param name="navigation">The app bar's leading slot, or <see langword="null"/>.</param>
    /// <param name="actions">The app bar's trailing slot, or <see langword="null"/>.</param>
    public static MaterialTopSearchBarNode TopSearchBar(
        Func<string> query,
        Action<string> onQueryChanged,
        string accessibleName,
        Func<Node> results,
        Node? navigation = null,
        Node? actions = null) =>
        new(query, onQueryChanged, accessibleName, results, navigation, actions);

    /// <summary>
    /// Creates the single-surface docked search bar: the field, a divider and a bounded results table in one container,
    /// which is SearchBar.kt's <c>DockedSearchBar</c>.
    /// </summary>
    /// <param name="query">The current query.</param>
    /// <param name="onQueryChanged">Receives each edited query.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="onSubmit">Receives the query when Enter is pressed.</param>
    /// <param name="results">Builds the table's rows; the arrow keys move through their tab stops.</param>
    /// <param name="state">The bar's expansion, if the caller drives it.</param>
    public static MaterialDockedSearchBarNode Docked(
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
