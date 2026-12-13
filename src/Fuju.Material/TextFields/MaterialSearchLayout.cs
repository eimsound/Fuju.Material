using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// How a search lays its leading slot and its field out, in the collapsed bar and in the expanded surface's field row
/// alike, so the glyph and the text stand in the same place in both.
/// </summary>
internal static class MaterialSearchLayout
{
    /// <summary>
    /// Measures and places a leading slot and the field beside it inside a container of the given size. The slot is told
    /// by identity rather than by position, and a container without a field (a bar whose field has gone up into its
    /// expanded surface) is still laid out, so the bar keeps its place in the page.
    /// </summary>
    /// <param name="children">The laid-out children.</param>
    /// <param name="size">The container's size.</param>
    /// <param name="lead">The leading slot, which is placed first.</param>
    internal static void Place(LayoutChildren children, Size size, Node lead)
    {
        // Source: SearchBar.kt, SearchBarDefaults.InputField: the leading icon is offset by SearchBarIconOffsetX, and
        // TextFieldImpl.kt starts the text the content padding less HorizontalIconPadding (16 - 12) after the 48 dp icon.
        // Both are 4 dp, so the slot is placed 4 dp in and the field directly after it.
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
    }
}
