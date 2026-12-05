using Fuju.Accessibility;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The items of an app bar row or column, and the overflow indicator that takes the ones that do not fit.</summary>
internal sealed class OverflowLayout : Layout
{
    private readonly MaterialAppBarItem[] _items;
    private readonly int _maxItems;
    private readonly string _name;
    private readonly bool _vertical;
    private readonly Node _indicator;
    private int _visible;

    internal OverflowLayout(MaterialAppBarItem[] items, int maxItems, string name, bool vertical)
    {
        _items = items;
        _maxItems = maxItems;
        _name = name;
        _vertical = vertical;
        _visible = Math.Min(items.Length, maxItems);
        foreach (MaterialAppBarItem item in items)
            AddChild(item.Content ?? IconButton(item));
        var overflow = MaterialIconButton.Standard("More actions", Glyphs.More, ShowOverflow).TestId("app-bar-overflow");
        overflow.MenuFlyout(() => Hidden()
            .Select(item => MaterialMenus.Item(item.Label, item.OnClick, item.Icon, isEnabled: item.IsEnabled))
            .ToArray());
        _indicator = overflow;
        AddChild(_indicator);
    }

    /// <summary>The items the row does not show, which the overflow menu offers.</summary>
    private IEnumerable<MaterialAppBarItem> Hidden() => _items.Skip(VisibleCount());

    private Node IconButton(MaterialAppBarItem item) =>
        MaterialIconButton.Standard(item.Label, item.Icon, item.OnClick).Enabled(item.IsEnabled ?? (static () => true));

    private int VisibleCount() => Math.Clamp(_visible, 0, _items.Length);

    private void ShowOverflow() => MenuBehaviour.Of(_indicator)?.Open();

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        bool bounded = _vertical ? constraints.HasBoundedHeight : constraints.HasBoundedWidth;
        float limit = bounded
            ? (_vertical ? constraints.MaxHeight : constraints.MaxWidth)
            : float.PositiveInfinity;
        var sizes = new Size[_items.Length];
        for (int i = 0; i < _items.Length; i++)
            sizes[i] = children[i].Measure(new Constraints(0, MaterialAppBarRow.ItemSize, 0, MaterialAppBarRow.ItemSize));

        // As many items as the length allows, keeping one place for the indicator whenever something is left over.
        int visible = Math.Min(_items.Length, _maxItems);
        float used = 0;
        for (int i = 0; i < visible; i++)
            used += _vertical ? sizes[i].Height : sizes[i].Width;
        while (visible > 0 && (used > limit || visible > _maxItems))
        {
            visible--;
            used -= _vertical ? sizes[visible].Height : sizes[visible].Width;
        }

        bool overflow = visible < _items.Length;
        float indicatorExtent = MaterialAppBarRow.ItemSize;
        while (visible > 0 && overflow && used + indicatorExtent > limit)
        {
            visible--;
            used -= _vertical ? sizes[visible].Height : sizes[visible].Width;
        }

        _visible = overflow ? Math.Min(visible, Math.Max(0, _maxItems - 1)) : visible;
        _visible = Math.Min(_visible, _items.Length);
        float extent = 0;
        float cross = 0;
        for (int i = 0; i < _visible; i++)
        {
            children[i].Measure(Constraints.Tight(sizes[i]));
            if (_vertical)
                children[i].Place(0, extent);
            else
                children[i].Place(extent, 0);
            extent += (_vertical ? sizes[i].Height : sizes[i].Width);
            cross = MathF.Max(cross, _vertical ? sizes[i].Width : sizes[i].Height);
        }

        children[_items.Length].Node.Visible(_visible < _items.Length);
        if (_visible < _items.Length)
        {
            children[_items.Length].Measure(Constraints.Tight(new Size(MaterialAppBarRow.ItemSize, MaterialAppBarRow.ItemSize)));
            if (_vertical)
                children[_items.Length].Place(0, extent);
            else
                children[_items.Length].Place(extent, 0);
            extent += MaterialAppBarRow.ItemSize;
            cross = MathF.Max(cross, MaterialAppBarRow.ItemSize);
        }

        return _vertical ? new Size(cross, extent) : new Size(extent, cross);
    }
}
