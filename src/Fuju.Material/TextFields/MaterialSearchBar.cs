using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// Material 3's search, in the forms of SearchBar.kt's state-driven API: a collapsed bar and one of its expanded
/// surfaces. <c>SearchBar</c> grows over the window, <c>DockedSearchBar</c> grows downward where it stands,
/// <c>DockedSearchBarWithGap</c> opens a dropdown under itself, and <c>TopSearchBar</c> is the bar in an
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

    // Keep the original factories' required arguments when adapting them to the slot API.
    internal static MaterialSearchInput Input(Func<string> query, Action<string> onQueryChanged, string accessibleName,
        Action<string> onSubmit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(onSubmit);
        return new MaterialSearchInput(query, onQueryChanged, accessibleName, onSubmit);
    }
}
