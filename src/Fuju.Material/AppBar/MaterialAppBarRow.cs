using Fuju.Accessibility;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// An adaptive row or column of app bar actions, as AppBarRow.kt and AppBarColumn.kt build them: the items sit along the
/// axis while they fit, and the ones that do not are gathered behind an overflow indicator that offers them in a menu.
/// </summary>
/// <remarks>
/// The reference measures its items and keeps as many as fit, at most <c>maxItemCount - 1</c> with the last place taken by
/// the overflow indicator. This does the same in one layout: it measures each item, keeps what the length allows, and
/// renders the rest into the menu the indicator opens.
/// </remarks>
public static class MaterialAppBarRow
{
    /// <summary>The indicator's own size, which is what an item of an app bar row takes.</summary>
    public const float ItemSize = 48;

    /// <summary>Builds a row of app bar actions that overflows at its end.</summary>
    /// <param name="items">The actions, in reading order.</param>
    /// <param name="maxItems">
    /// The most items that may show, the overflow indicator included; <see cref="int.MaxValue"/> for as many as fit.
    /// </param>
    /// <param name="accessibleName">The row's name, which its overflow menu also names.</param>
    internal static Node Row(MaterialAppBarItem[] items, int maxItems = int.MaxValue, string accessibleName = "Actions") =>
        Build(items, maxItems, accessibleName, vertical: false);

    /// <summary>Builds a column of app bar actions, which overflows at its end the same way.</summary>
    /// <param name="items">The actions, in reading order.</param>
    /// <param name="maxItems">The most items that may show, the overflow indicator included.</param>
    /// <param name="accessibleName">The column's name, which its overflow menu also names.</param>
    internal static Node Column(MaterialAppBarItem[] items, int maxItems = int.MaxValue, string accessibleName = "Actions") =>
        Build(items, maxItems, accessibleName, vertical: true);

    private static Node Build(MaterialAppBarItem[] items, int maxItems, string name, bool vertical)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxItems, 1);
        foreach (MaterialAppBarItem item in items)
            ArgumentNullException.ThrowIfNull(item);
        return new OverflowLayout(items, maxItems, name, vertical).Role(SemanticRole.Toolbar).AccessibleName(name);
    }
}

