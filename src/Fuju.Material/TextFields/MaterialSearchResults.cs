using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>Rebuilds caller-owned result content when the query observable changes, without replacing the editor.</summary>
internal sealed class MaterialSearchResults : Layout
{
    private readonly Func<Node> _factory;
    private Node _content;
    internal MaterialSearchResults(Func<string> query, Func<Node> factory)
    {
        _factory = factory;
        _content = factory();
        AddChild(_content);
        Binding<string>.Start(this, query, static (node, _) => ((MaterialSearchResults)node).Refresh());
    }
    private void Refresh()
    {
        RemoveChildAt(0);
        _content = _factory();
        AddChild(_content);
        InvalidateLayout();
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return constraints.Constrain(size);
    }
}
