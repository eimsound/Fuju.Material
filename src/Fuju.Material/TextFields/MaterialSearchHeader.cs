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
    /// <summary>
    /// The header's height while the search is open, from SearchViewTokens.FullScreenHeaderContainerHeight. A closed search
    /// is only its field, <c>SearchBarTokens.ContainerHeight</c> 56 dp, and the header grows between the two with the
    /// expansion, which is why the caller gives it a height rather than the builder fixing one.
    /// </summary>
    internal const float Height = 72;

    /// <summary>The header's height while the search is closed, from SearchBarTokens.ContainerHeight.</summary>
    internal const float CollapsedHeight = 56;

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

        Node search = Stack(Icon(Glyphs.Search).Width(24).Height(24)).Width(SlotWidth)
            .AlignItems(Align.Center).AccessibilityHidden();
        Node back = MaterialIconButton.Standard("Back", Glyphs.Back, onBack).TestId("material-search-back");
        StackLayout lead = Stack(search, back).Width(SlotWidth).AlignItems(Align.Center).AlignSelf(Align.Stretch);
        // The slot keeps its width as the icon swaps, so the field's text does not jump when the search opens.
        Binding<bool>.Start(lead, expanded, static (node, open) =>
        {
            var stack = (Node)node;
            stack.Children[0].IsVisible = !open;
            stack.Children[1].IsVisible = open;
        });

        // No vertical padding: the field's own height is the header's while it is closed, and the caller's tight height is
        // FullScreenHeaderContainerHeight once it is open.
        // Source: SearchBar.kt, SearchBarIconOffsetX: the 24 dp glyph is centred in its 48 dp slot, so the slot is offset 4
        // to put the glyph's own edge at the field's 16 dp content padding.
        return Row(lead, field.Grow()).AlignItems(Align.Center).MinHeight(CollapsedHeight)
            .Padding(new Insets(MaterialSearchBarTokens.IconOffset, 0, 0, 8));
    }
}
