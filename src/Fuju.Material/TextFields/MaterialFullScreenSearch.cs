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
    public const float HeaderHeight = MaterialSearchBarDefaults.HeaderHeight;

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
