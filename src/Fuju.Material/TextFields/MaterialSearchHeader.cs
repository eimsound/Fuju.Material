using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The field row of an expanded search: a 48 dp leading slot and the field beside it, laid out as the collapsed bar lays
/// them out so nothing jumps as the field moves from one to the other.
/// </summary>
/// <remarks>
/// Ours: the leading slot. The reference's <c>SearchBarDefaults.InputField</c> takes whatever leading icon its caller
/// passes; this package has no slot for one, so it shows what the reference's samples pass: the search glyph while the bar
/// is collapsing or collapsed, and a Back button, which collapses it, while it is expanded.
/// </remarks>
internal sealed class MaterialSearchHeader : Layout
{
    private readonly Node _lead;
    private readonly bool _paintsContainer;
    private Node? _field;

    /// <summary>Creates the row.</summary>
    /// <param name="expanded">Whether the search is heading for expanded; tracked.</param>
    /// <param name="onBack">What Back does.</param>
    /// <param name="paintsContainer">
    /// Whether the row draws the field's own container, as it does where the expanded surface is not the field's
    /// background: over a contained search's lower surface, and above a dropdown.
    /// </param>
    internal MaterialSearchHeader(Func<bool> expanded, Action onBack, bool paintsContainer)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        ArgumentNullException.ThrowIfNull(onBack);
        _paintsContainer = paintsContainer;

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
        _lead = lead;
        AddChild(lead);
    }

    /// <summary>Takes the field into the row.</summary>
    internal void Take(Node field)
    {
        if (ReferenceEquals(_field, field))
            return;
        _field = field;
        AddChild(field);
        InvalidateLayout();
    }

    /// <summary>Lets the field go, so the collapsed bar can have it back.</summary>
    internal void Release()
    {
        if (_field is not { } field)
            return;
        _field = null;
        if (field.Parent == this)
            Detach(field);
        ReplaceChildren([_lead]);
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
        MaterialSearchLayout.Place(children, size, _lead);
        return size;
    }
}
