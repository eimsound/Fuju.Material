using Fuju.Accessibility;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The parts every search builds the same way: its editor, and the walk that moves through its results.
/// </summary>
internal static class MaterialSearchField
{
    /// <summary>
    /// The editable field of a search: the search input role, the input's text colour, a clear button and the 56 dp
    /// height. It has no surface of its own (no pill, no outline) because every search in this package puts it inside
    /// one: the collapsed bar, or the expanded surface's field row.
    /// </summary>
    /// <remarks>
    /// Ours: the "Search" placeholder and the clear button. The reference's <c>SearchBarDefaults.InputField</c> has neither
    /// unless its caller passes a placeholder and a trailing icon; this package has no slots for them.
    /// </remarks>
    internal static TextEditorNode CreateFlat(Func<string> query, Action<string> onChanged, string? name)
    {
        TextEditorNode field = TextField(query, onChanged)
            // Source: SearchBar.kt, SearchBarDefaults.InputField requests ImeAction.Search.
            .InputPurpose(TextInputPurpose.Search)
            .Role(SemanticRole.SearchInput)
            .DefaultName(() => name ?? MaterialText.SearchBarSearch)
            .ClearButton(true)
            .TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialSearchBarDefaults.InputTextColor)
            .Background(Color.Transparent)
            .CornerRadius(0)
            // A search field has no outline: its surface is its shape, where the core field's frame draws one.
            .Border(0, Color.Transparent)
            .Padding(MaterialSearchBarDefaults.FlatPadding)
            .MinHeight(MaterialSearchBarDefaults.InputFieldHeight);
        Binding<string>.Start(field, static () => MaterialText.SearchBarSearch,
            static (node, text) => ((TextEditorNode)node).PlaceholderText = text);
        return field;
    }

    /// <summary>Gathers the mounted, enabled tab stops under a node, in tree order.</summary>
    internal static void Collect(Node node, List<Node> candidates)
    {
        if (node.IsMounted && node.IsEffectivelyEnabled && node.IsTabStop)
            candidates.Add(node);
        foreach (Node child in node.Children)
            Collect(child, candidates);
    }

    internal static bool IsDescendantOf(Node node, Node ancestor)
    {
        for (Node? current = node; current is not null; current = current.Parent)
            if (ReferenceEquals(current, ancestor))
                return true;
        return false;
    }
}
