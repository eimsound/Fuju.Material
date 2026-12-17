using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The two ways a search can expand over the window, from a bar or on its own.</summary>
public static class MaterialFullScreenSearch
{
    /// <summary>Which of the reference's two full-screen surfaces a shown search takes.</summary>
    public enum Expansion
    {
        /// <summary>
        /// The search's own surface covers the window, a divider under its field: SearchBar.kt's
        /// <c>ExpandedFullScreenSearchBar</c>.
        /// </summary>
        FullScreen,

        /// <summary>
        /// A lower surface covers the window and the field keeps its own rounded container, 8 dp in from the sides and 4 dp
        /// from the top, with no divider: SearchBar.kt's <c>ExpandedFullScreenContainedSearchBar</c>.
        /// </summary>
        Contained,
    }

    /// <summary>
    /// The padding beside a contained search's field, from SearchBar.kt's FullScreenExpandedHorizontalPadding.
    /// </summary>
    public const float ContainedMargin = MaterialSearchBarDefaults.FullScreenContainedHorizontalPadding;

    /// <summary>
    /// The height of an expanded full-screen search's field row, SearchViewTokens.FullScreenHeaderContainerHeight: the 56 dp
    /// field and SearchBarVerticalPadding above and below it.
    /// </summary>
    public const float HeaderHeight = MaterialSearchBarDefaults.HeaderHeight;

    /// <summary>
    /// The corner of a contained search's field, from SearchBarTokens.ContainerShape: the field keeps its collapsed shape.
    /// The surface behind it is square (SearchViewTokens.FullScreenContainerShape).
    /// </summary>
    public const float ContainedCorner = 28;

    internal static MaterialSearchForm Form(Expansion expansion) => expansion switch
    {
        Expansion.FullScreen => MaterialSearchForm.FullScreen,
        Expansion.Contained => MaterialSearchForm.Contained,
        _ => throw new ArgumentOutOfRangeException(nameof(expansion)),
    };
}
