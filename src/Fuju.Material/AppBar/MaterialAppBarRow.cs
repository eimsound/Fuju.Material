using Fuju.Accessibility;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// An adaptive row or column of app bar actions, as AppBarRow.kt and AppBarColumn.kt build them: the items sit along the
/// axis while they fit, and the ones that do not are gathered behind an overflow indicator that offers them in a menu.
/// </summary>
/// <remarks>
/// AppBarDsl.kt's OverflowMeasurePolicy keeps room for the overflow indicator, shows the items that fit beside it (the
/// last one may take the indicator's room when everything then fits) and shows at most <c>maxItemCount - 1</c> of them
/// when there are more than that. The rest are text entries in the menu the indicator opens.
/// </remarks>
public static class MaterialAppBarRow
{
    /// <summary>The overflow indicator's size along and across the row: a standard icon button's.</summary>
    public const float ItemSize = 48;

    /// <summary>Builds a row of app bar actions that overflows at its end.</summary>
    /// <param name="items">The actions, in reading order.</param>
    /// <param name="maxItems">
    /// The most items that may show, the overflow indicator included; <see cref="int.MaxValue"/> for as many as fit.
    /// </param>
    /// <param name="accessibleName">The row's name, which its overflow menu also names.</param>
    internal static Node Row(MaterialAppBarItem[] items, int maxItems = int.MaxValue, string? accessibleName = null) =>
        Build(items, maxItems, accessibleName, vertical: false);

    /// <summary>Builds a column of app bar actions, which overflows at its end the same way.</summary>
    /// <param name="items">The actions, in reading order.</param>
    /// <param name="maxItems">The most items that may show, the overflow indicator included.</param>
    /// <param name="accessibleName">The column's name, which its overflow menu also names.</param>
    internal static Node Column(MaterialAppBarItem[] items, int maxItems = int.MaxValue, string? accessibleName = null) =>
        Build(items, maxItems, accessibleName, vertical: true);

    private static Node Build(MaterialAppBarItem[] items, int maxItems, string? name, bool vertical)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxItems, 1);
        foreach (MaterialAppBarItem item in items)
            ArgumentNullException.ThrowIfNull(item);
        // Ours: Compose gives the row no role and no name. A desktop screen reader is told it is a toolbar.
        return new OverflowLayout(items, maxItems, vertical).Role(SemanticRole.Toolbar).DefaultName(() => name ?? MaterialText.Actions);
    }
}

