using Fuju.Accessibility;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The header a search shows above its results: SearchBar.kt's expanded search leads with Back — which dismisses it — and
/// its height is <c>SearchViewTokens.FullScreenHeaderContainerHeight</c>, 72 dp, taller than the 56 dp field it holds.
/// </summary>
/// <remarks>
/// The same header serves a search that fills the window and one docked on a surface: only where the results go differs.
/// While a bar is closed its leading slot shows the search glyph instead, which is the icon SearchBarDefaults.InputField
/// draws; the slot keeps its 48 dp width either way.
/// </remarks>
internal static class MaterialSearchHeader
{
    /// <summary>The header's height, from SearchViewTokens.FullScreenHeaderContainerHeight.</summary>
    internal const float Height = 72;

    /// <summary>The leading slot's width, a 48 dp icon target.</summary>
    internal const float SlotWidth = 48;

    /// <summary>
    /// Builds the header around a field: the search glyph while <paramref name="expanded"/> is false, Back while it is
    /// true, and the field growing beside it.
    /// </summary>
    /// <param name="field">The search editor, which the header lays out after its leading slot.</param>
    /// <param name="expanded">Whether the search is open; tracked.</param>
    /// <param name="onBack">What Back does.</param>
    internal static Node Create(TextEditorNode field, Func<bool> expanded, Action onBack)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(expanded);
        ArgumentNullException.ThrowIfNull(onBack);

        Node search = Stack(Icon(Glyphs.Search).Width(24).Height(24)).Width(SlotWidth).Height(Height)
            .AlignItems(Align.Center).AccessibilityHidden();
        Node back = MaterialIconButton.Standard("Back", Glyphs.Back, onBack).TestId("material-search-back");
        StackLayout lead = Stack(search, back).Width(SlotWidth).Height(Height).AlignItems(Align.Center);
        // The slot keeps its width as the icon swaps, so the field's text does not jump when the search opens.
        Binding<bool>.Start(lead, expanded, static (node, open) =>
        {
            var stack = (Node)node;
            stack.Children[0].IsVisible = !open;
            stack.Children[1].IsVisible = open;
        });

        // The header's own height is FullScreenHeaderContainerHeight, padding included, so the row is fixed at it.
        return Row(lead, field.Grow()).AlignItems(Align.Center).Height(Height).Padding(new Insets(4, 0, 4, 8));
    }
}
