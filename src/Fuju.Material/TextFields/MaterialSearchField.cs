using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>The parts both search bar presentations build the same way.</summary>
internal static class MaterialSearchField
{
    /// <summary>
    /// The editable field of a search bar: a full-round surface on the container role, the search input role, a clear
    /// button, and the "Search" placeholder.
    /// </summary>
    internal static TextEditorNode Create(Func<string> query, Action<string> onChanged, string name) =>
        Create(query, onChanged, name, flat: false);

    /// <summary>
    /// The same field with no surface of its own, for a search view whose container is already the surface. It is the one
    /// field every search in this package uses: a bar in the page draws the pill, the search view draws the container, and
    /// the field between them is identical — same type, role, clear button and 56 dp height, 16 dp in at the start.
    /// </summary>
    internal static TextEditorNode CreateFlat(Func<string> query, Action<string> onChanged, string name) =>
        Create(query, onChanged, name, flat: true);

    private static TextEditorNode Create(Func<string> query, Action<string> onChanged, string name, bool flat)
    {
        TextEditorNode field = TextField(query, onChanged)
            .Role(SemanticRole.SearchInput)
            .AccessibleName(name)
            .ClearButton(true)
            .TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialSearchBarDefaults.InputTextColor)
            // A search field has no outline: its surface is its shape, where the core field's frame draws one.
            .Border(0, Color.Transparent)
            .MinHeight(MaterialSearchBarDefaults.InputFieldHeight);
        field = flat
            ? field.Background(Color.Transparent).CornerRadius(0).Padding(MaterialSearchBarDefaults.FlatPadding)
            : field.Background(MaterialSearchBarDefaults.ContainerColor).CornerRadius(MaterialShapes.Full).Padding(new Insets(MaterialSearchBarDefaults.ContentPadding));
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
