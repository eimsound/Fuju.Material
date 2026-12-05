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
/// <summary>
/// The header's own layout, which is what SearchBar.kt's <c>SearchBarLayout</c> does for the input field: the leading slot
/// takes its width at the header's full height, and the field is measured at the collapsed height (56 dp) and centred, so
/// the glyph and the text share one centre whatever height the header has.
/// </summary>
internal sealed class SearchHeaderLayout : Layout
{
    private const int LeadIndex = 0, FieldIndex = 1;

    internal SearchHeaderLayout(Node lead, Node field)
    {
        ArgumentNullException.ThrowIfNull(lead);
        ArgumentNullException.ThrowIfNull(field);
        AddChild(lead);
        AddChild(field);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth
            ? constraints.MaxWidth
            : MaterialSearchHeader.SlotWidth + 200;
        float height = constraints.HasBoundedHeight
            ? Math.Max(MaterialSearchHeader.CollapsedHeight, constraints.MaxHeight)
            : MaterialSearchHeader.CollapsedHeight;
        Size size = constraints.Constrain(new Size(width, height));

        children[LeadIndex].Measure(Constraints.Tight(new Size(MaterialSearchHeader.SlotWidth, size.Height)));
        children[LeadIndex].Place(MaterialSearchBarTokens.IconOffset, 0);
        float fieldWidth = Math.Max(0, size.Width - MaterialSearchHeader.SlotWidth -
            MaterialSearchBarTokens.IconOffset - MaterialSearchBarTokens.FieldEndInset);
        children[FieldIndex].Measure(Constraints.Tight(new Size(fieldWidth, MaterialSearchHeader.CollapsedHeight)));
        children[FieldIndex].Place(MaterialSearchBarTokens.IconOffset + MaterialSearchHeader.SlotWidth,
            Math.Max(0, (size.Height - MaterialSearchHeader.CollapsedHeight) / 2));
        return size;
    }
}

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

        // The slot and both of its occupants fill the header's height, so the glyph is centred in whatever height the
        // header has — 56 closed, 72 open — instead of in a slot of its own smaller height.
        Node search = Stack(Icon(Glyphs.Search).Width(24).Height(24)).Width(SlotWidth)
            .AlignItems(Align.Center).AlignSelf(Align.Stretch).AccessibilityHidden();
        Node back = MaterialIconButton.Standard("Back", Glyphs.Back, onBack).AlignSelf(Align.Stretch)
            .TestId("material-search-back");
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
        // Source: SearchBar.kt, SearchBarLayout: the input field is measured at the collapsed height (56) and placed inside
        // the surface with the vertical padding that grows with the expansion, the leading icon's slot beside it.
        return new SearchHeaderLayout(lead, field);
    }
}
