using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The parts every search builds the same way: its editor, and the walk that moves through its results.
/// </summary>
internal static class MaterialSearchField
{
    /// <summary>
    /// The editable field of a search: the search input role, the input's text colour, the "Search" placeholder, a clear
    /// button and the 56 dp height. It has no surface of its own — no pill, no outline — because every search in this
    /// package puts it inside one: a bar's pill, a docked bar's container, or a search view's header.
    /// </summary>
    internal static TextEditorNode CreateFlat(Func<string> query, Action<string> onChanged, string name)
    {
        TextEditorNode field = TextField(query, onChanged)
            .Role(SemanticRole.SearchInput)
            .AccessibleName(name)
            .ClearButton(true)
            .TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialSearchBarDefaults.InputTextColor)
            .Background(Color.Transparent)
            .CornerRadius(0)
            // A search field has no outline: its surface is its shape, where the core field's frame draws one.
            .Border(0, Color.Transparent)
            .Padding(MaterialSearchBarDefaults.FlatPadding)
            .MinHeight(MaterialSearchBarDefaults.InputFieldHeight);
        field.PlaceholderText = "Search";
        return field;
    }

    /// <summary>Moves keyboard focus to a result, brings it into view, and wraps around the list.</summary>
    internal static Node? Move(Node? active, int step, Node resultsRoot, Action<Node> bring)
    {
        var candidates = new List<Node>();
        Collect(resultsRoot, candidates);
        if (candidates.Count == 0)
            return null;
        int index = active is null ? -1 : candidates.IndexOf(active);
        int next = index < 0
            ? (step > 0 ? 0 : candidates.Count - 1)
            : (index + step + candidates.Count) % candidates.Count;
        Node result = candidates[next];
        result.Focus();
        bring(result);
        return result;
    }

    /// <summary>Whether a node is still a mounted, usable result under the given root.</summary>
    internal static bool Contains(Node? node, Node root) =>
        node is { IsMounted: true, IsTabStop: true, IsEffectivelyEnabled: true } &&
        (ReferenceEquals(node, root) || IsDescendantOf(node, root));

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
