using Fuju.Accessibility;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>
/// The layout a search header uses: a leading slot, and the field beside it. The arrangement itself is
/// <see cref="MaterialSearchLayout"/>'s, shared with the closed bar's pill, so both put the field in the same place.
/// </summary>
internal sealed class MaterialSearchHeaderLayout : Layout
{
    private readonly Node _lead;

    internal MaterialSearchHeaderLayout(Node lead, Node field)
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
