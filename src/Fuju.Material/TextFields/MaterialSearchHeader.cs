using Fuju.Accessibility;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The layout a search header uses: a leading slot, and the field beside it. The arrangement itself is
/// <see cref="MaterialSearchLayout"/>'s, shared with the closed bar's pill, so both put the field in the same place.
/// </summary>
internal sealed class SearchHeaderLayout : Layout
{
    private readonly Node _lead;

    internal SearchHeaderLayout(Node lead, Node field)
    {
        ArgumentNullException.ThrowIfNull(lead);
        ArgumentNullException.ThrowIfNull(field);
        _lead = lead;
        AddChild(lead);
        AddChild(field);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints) =>
        MaterialSearchLayout.Arrange(children, constraints, _lead);
}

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

        // The slot and both of its occupants fill the header's height, so the glyph is centred in whatever height the
        // header has — 56 closed, 72 open — instead of in a slot of its own smaller height.
        Node search = Stack(Icon(Glyphs.Search).Width(24).Height(24)).Width(MaterialSearchBarDefaults.IconSlot)
            .AlignItems(Align.Center).AlignSelf(Align.Stretch).AccessibilityHidden();
        Node back = MaterialIconButton.Standard("Back", Glyphs.Back, onBack).AlignSelf(Align.Center)
            .TestId("material-search-back");
        StackLayout lead = Stack(search, back).Width(MaterialSearchBarDefaults.IconSlot).AlignItems(Align.Center).AlignSelf(Align.Stretch);
        // The slot keeps its width as the icon swaps, so the field's text does not jump when the search opens.
        Binding<bool>.Start(lead, expanded, static (node, open) =>
        {
            var stack = (Node)node;
            stack.Children[0].IsVisible = !open;
            stack.Children[1].IsVisible = open;
        });

        // No vertical padding: the field's own height is the header's while it is closed, and the caller's tight height is
        // FullScreenHeaderContainerHeight once it is open.
        // Source: SearchBar.kt, SearchBarLayout: the input field is measured at the collapsed height (56) and placed inside
        // the surface with the vertical padding that grows with the expansion, the leading icon's slot beside it.
        return new SearchHeaderLayout(lead, field);
    }
}
