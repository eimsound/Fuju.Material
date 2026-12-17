using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The field row of an expanded search: a 48 dp leading slot and the field beside it, laid out as the collapsed bar lays
/// them out so nothing jumps as the field moves from one to the other.
/// </summary>
/// <remarks>
/// Ours: SearchBarDefaults.InputField accepts a caller's leading icon. When none is supplied
/// for the expanded view, show the samples' Back button and return to the glyph on collapse.
/// </remarks>
internal sealed class MaterialSearchHeader : MaterialSearchLayout
{
    private readonly bool _paintsContainer;

    internal MaterialSearchHeader(Node? expandedIcon, Func<bool> expanded, Action onBack, bool paintsContainer)
        : base(expandedIcon is null ? DefaultLead(expanded, onBack)
            : Stack(expandedIcon).AlignItems(Align.Center).Foreground(MaterialSearchBarDefaults.LeadingIconColor))
    {
        _paintsContainer = paintsContainer;
    }

    private static Node DefaultLead(Func<bool> expanded, Action onBack)
    {
        Node search = Stack(Icon(Glyphs.Search).Width(24).Height(24)).Width(MaterialSearchBarDefaults.IconSlot)
            .AlignItems(Align.Center).AlignSelf(Align.Stretch)
            .Foreground(MaterialSearchBarDefaults.LeadingIconColor).AccessibilityHidden();
        Node back = MaterialIconButton.Standard(static () => MaterialText.Back, Glyphs.Back, onBack).AlignSelf(Align.Center)
            .TestId("material-search-back");
        StackLayout lead = Stack(search, back).Width(MaterialSearchBarDefaults.IconSlot).AlignItems(Align.Center)
            .AlignSelf(Align.Stretch);
        // The slot keeps its width as the icon swaps, so the field's text does not jump when the search opens.
        Binding<bool>.Start(lead, expanded, static (node, open) =>
        {
            var stack = (Node)node;
            stack.Children[0].IsVisible = !open;
            stack.Children[1].IsVisible = open;
        });
        return lead;
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (!_paintsContainer || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;
        // Source: SearchBar.kt, DockedSearchBarLayout (the input field's own background in searchBarShape when there is a
        // dropdown) and SearchBarDefaults.containedColors (the input field keeps collapsedContainedSearchBarColor).
        context.FillQuad(new Rect(0, 0, Bounds.Width, Bounds.Height),
            context.Theme.Get(MaterialSearchBarDefaults.ContainerColor), default, default,
            new CornerRadii(MaterialSearchBarDefaults.DockedCorner));
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(
            constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialSearchBarDefaults.MinWidth,
            MaterialSearchBarDefaults.InputFieldHeight));
        PlaceInput(children, size);
        return size;
    }
}
