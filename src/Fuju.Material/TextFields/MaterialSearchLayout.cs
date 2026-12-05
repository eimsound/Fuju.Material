using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// How a search lays its leading slot and its field out, which is what SearchBar.kt's <c>SearchBarLayout</c> does for the
/// input field: the slot takes its 48 dp at the container's full height, and the field is measured at the collapsed height
/// and centred, so the glyph and the text share one centre whatever height the container has.
/// </summary>
internal static class MaterialSearchLayout
{
    /// <summary>
    /// Measures and places a leading slot and the field beside it, and returns the container's size. The slot is told by
    /// identity rather than by position, and a container without a field — a pill whose field has gone up into a search
    /// view — is still laid out, so the bar keeps its place in the page.
    /// </summary>
    /// <param name="children">The laid-out children.</param>
    /// <param name="constraints">The constraints the container is measured with.</param>
    /// <param name="lead">The leading slot, which is placed first.</param>
    /// <param name="fillsHeight">
    /// Whether the container takes the height it is given, as a search header does when the search is open, or the field's
    /// own height, as a closed pill does.
    /// </param>
    internal static Size Arrange(LayoutChildren children, Constraints constraints, Node lead, bool fillsHeight = true)
    {
        float width = constraints.HasBoundedWidth
            ? constraints.MaxWidth
            : MaterialSearchBarDefaults.IconSlot + 200;
        float height = fillsHeight && constraints.HasBoundedHeight
            ? Math.Max(MaterialSearchBarDefaults.InputFieldHeight, constraints.MaxHeight)
            : MaterialSearchBarDefaults.InputFieldHeight;
        Size size = constraints.Constrain(new Size(width, height));

        float left = MaterialSearchBarDefaults.IconOffset + MaterialSearchBarDefaults.IconSlot;
        for (int i = 0; i < children.Count; i++)
        {
            if (ReferenceEquals(children[i].Node, lead))
            {
                children[i].Measure(Constraints.Tight(new Size(MaterialSearchBarDefaults.IconSlot, size.Height)));
                children[i].Place(MaterialSearchBarDefaults.IconOffset, 0);
            }
            else
            {
                children[i].Measure(Constraints.Tight(new Size(Math.Max(0, size.Width - left),
                    MaterialSearchBarDefaults.InputFieldHeight)));
                children[i].Place(left, Math.Max(0, (size.Height - MaterialSearchBarDefaults.InputFieldHeight) / 2));
            }
        }

        return size;
    }
}
