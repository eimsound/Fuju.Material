using Fuju.Accessibility;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The parts every search builds the same way: its editor, and the walk that moves through its results.
/// </summary>
internal sealed class MaterialSearchField
{
    internal MaterialSearchField(MaterialSearchInput input, Action<string> onChanged)
    {
        // Source: SearchBar.kt, SearchBarDefaults.InputField and inputFieldColors. A caller's
        // trailing slot takes the clear button's place, with its own padding outside the editor.
        Editor = TextField(input.Query, onChanged)
            .InputPurpose(TextInputPurpose.Search)
            .Role(SemanticRole.SearchInput)
            .DefaultName(() => input.AccessibleName ?? MaterialText.SearchBarSearch)
            .ClearButton(input.TrailingIcon is null && !input.ReadOnly)
            .TextStyle(MaterialTypography.BodyLarge)
            .Foreground(MaterialSearchBarDefaults.InputTextColor)
            // Source: inputFieldColors' cursorColor, FilledTextFieldTokens.CaretColor.
            .CaretColor(MaterialColors.Primary)
            .Background(Color.Transparent)
            .CornerRadius(0)
            .Border(0, Color.Transparent)
            .Padding(input.TrailingIcon is null ? MaterialSearchBarDefaults.FlatPadding : default(Insets))
            .MinHeight(MaterialSearchBarDefaults.InputFieldHeight);
        Editor.IsReadOnly = input.ReadOnly;
        Binding<string>.Start(Editor, input.Placeholder ?? DefaultHint,
            static (node, text) => ((TextEditorNode)node).PlaceholderText = text);

        // Source: TextFieldImpl.kt, CommonDecorationBox. Affixes on a field with no label are
        // always in place. Wrapping each slot leaves the caller's own styles and bindings intact.
        if (input.Prefix is { } prefix)
            Prefix = Stack(prefix).Style(MaterialTextFieldStyles.StandardAffix).Clip();
        if (input.Suffix is { } suffix)
            Suffix = Stack(suffix).Style(MaterialTextFieldStyles.StandardAffix).Clip();
        if (input.TrailingIcon is { } icon)
            Trailing = Stack(icon).AlignItems(Align.Center).Foreground(MaterialColors.OnSurfaceVariant);
    }

    internal TextEditorNode Editor { get; }
    internal Node? Prefix { get; }
    internal Node? Suffix { get; }
    internal Node? Trailing { get; }

    private static string DefaultHint() => MaterialText.SearchBarSearch;

    /// <summary>Gathers the mounted, enabled tab stops under a node, in tree order.</summary>
    internal static void Collect(Node node, List<Node> candidates)
    {
        if (!node.IsMounted || !node.IsEffectivelyVisible || !node.IsEffectivelyEnabled)
            return;
        if (node.IsTabStop)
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
