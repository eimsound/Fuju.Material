using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The pill a search sits in while it is closed: the container, a 48 dp leading slot with the search glyph, and the field
/// beside it. A bar in the page paints its own through this, and an app bar's search slot draws the same one, so a closed
/// search looks the same wherever it stands.
/// </summary>
internal sealed class MaterialSearchPill : Layout
{
    internal MaterialSearchPill(Node lead, Node field)
    {
        Lead = lead;
        Field = field;
        AddChild(lead);
        AddChild(field);
    }

    /// <summary>The leading slot, which holds the search glyph.</summary>
    internal Node Lead { get; }

    /// <summary>The field in the pill.</summary>
    internal Node Field { get; }

    /// <summary>The search glyph in a 48 dp slot, which the pill places before its field.</summary>
    internal static Node CreateLead() => Stack(Icon(Glyphs.Search).Width(24).Height(24))
        .Width(MaterialSearchBarDefaults.IconSlot).AlignItems(Align.Center)
        .AccessibilityHidden().TestId("material-search-glyph");

    /// <summary>Takes the field out, leaving the slot behind so the pill keeps its shape.</summary>
    internal void ReleaseField()
    {
        if (Field.Parent == this)
            Detach(Field);
        ReplaceChildren([Lead]);
    }

    /// <summary>Puts a field back in the pill.</summary>
    internal void RestoreField(Node field)
    {
        AddChild(field);
        InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0)
            return;
        context.FillQuad(new Rect(0, 0, Bounds.Width, Bounds.Height),
            context.Theme.Get(MaterialSearchBarDefaults.ContainerColor), default, default,
            new CornerRadii(MaterialSearchBarDefaults.DockedCorner));
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints) =>
        MaterialSearchLayout.Arrange(children, constraints, Lead, fillsHeight: false);
}
