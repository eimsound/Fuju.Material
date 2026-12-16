using Fuju.Accessibility;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The items of an app bar row or column, and the overflow indicator that takes the ones that do not fit.</summary>
/// <remarks>
/// Every item is measured in every pass, so that the layout can tell which fit, and each exactly once. An item that does
/// not fit stays in the tree: it is placed past the layout's clipped end, disabled and hidden from assistive technology,
/// because a hidden child is not passed to <c>Arrange</c> and could not be measured when the bar grows again.
/// </remarks>
internal sealed class OverflowLayout : Layout
{
    /// <summary>The accessible name and tooltip of the overflow indicator.</summary>

    private readonly MaterialAppBarItem[] _items;
    private readonly Node[] _slots;
    private readonly int _maxItems;
    private readonly bool _vertical;
    private readonly Node _indicator;
    private readonly Node _indicatorSlot;
    private int _visible;

    internal OverflowLayout(MaterialAppBarItem[] items, int maxItems, bool vertical)
    {
        _items = items;
        _maxItems = maxItems;
        _vertical = vertical;
        _visible = items.Length;
        _slots = new Node[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            _slots[i] = Stack(items[i].Content ?? items[i].BarContent());
            AddChild(_slots[i]);
        }

        // Source: AppBarDsl.kt, AppBarOverflowIndicator: a standard IconButton showing Icons.Filled.MoreVert inside a
        // plain tooltip, which opens the menu and closes it when it is open.
        // Source: AppBarDsl.kt, AppBarOverflowIndicator: Strings.FloatingToolbarMoreOptions.
        _indicator = MaterialIconButton.Standard(static () => MaterialText.FloatingToolbarMoreOptions, Glyphs.More, static () => { })
            .ToolTip(static () => UI.Text(static () => MaterialText.FloatingToolbarMoreOptions).Wrap()).TestId("app-bar-overflow");
        _indicator.MenuFlyout(() => _items.Skip(Math.Clamp(_visible, 0, _items.Length)).Select(static item => item.MenuEntry()).ToArray());
        _indicatorSlot = Stack(_indicator);
        AddChild(_indicatorSlot);
        ClipsContent = true;
    }

    private static void Show(Node slot, bool shown)
    {
        if (slot.IsEnabled == shown)
            return;
        slot.Enabled(shown);
        slot.AccessibilityHidden(!shown);
    }

    // Source: AppBarDsl.kt, OverflowMeasurePolicy.measure.
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int count = _items.Length;
        if (children.Count != count + 1)
            return default;
        var loose = new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight);
        Span<Size> sizes = count <= 32 ? stackalloc Size[count] : new Size[count];
        for (int i = 0; i < count; i++)
            sizes[i] = children[i].Measure(loose);
        // Ours: Compose asks the indicator for its intrinsic size before it measures anything, and gives it the room
        // that is left when it measures it. Fuju has no intrinsic measurement, so the indicator is measured once,
        // unconstrained along the axis, and that size is both what is kept for it and what it takes.
        Size indicator = children[count].Measure(loose);
        float reserved = _vertical ? indicator.Height : indicator.Width;
        float remaining = MathF.Max(0, (_vertical ? constraints.MaxHeight : constraints.MaxWidth) - reserved);
        float used = 0, cross = 0;
        int visible = 0;
        for (int i = 0; i < count; i++)
        {
            bool last = i == count - 1;
            if (!last && i == _maxItems - 1)
                break;
            float extent = _vertical ? sizes[i].Height : sizes[i].Width;
            if (!(extent <= remaining || (last && extent <= remaining + reserved)))
                break;
            visible++;
            used += extent;
            remaining = MathF.Max(0, remaining - extent);
            cross = MathF.Max(cross, _vertical ? sizes[i].Width : sizes[i].Height);
        }

        if (visible != _visible)
        {
            _visible = visible;
            MenuBehaviour.Of(_indicator)?.Close();
        }

        bool overflows = visible < count;
        float at = 0;
        for (int i = 0; i < visible; i++)
        {
            Show(children[i].Node, true);
            if (_vertical)
                children[i].Place(0, at);
            else
                children[i].Place(at, 0);
            at += _vertical ? sizes[i].Height : sizes[i].Width;
        }

        float length = used;
        if (overflows)
        {
            length += reserved;
            cross = MathF.Max(cross, _vertical ? indicator.Width : indicator.Height);
        }

        Size size = constraints.Constrain(_vertical ? new Size(cross, length) : new Size(length, cross));
        Show(children[count].Node, overflows);
        // What does not show is placed where the clip begins.
        float outside = _vertical ? size.Height : size.Width;
        if (overflows)
        {
            if (_vertical)
                children[count].Place(0, at);
            else
                children[count].Place(at, 0);
        }
        else if (_vertical)
        {
            children[count].Place(0, outside);
        }
        else
        {
            children[count].Place(outside, 0);
        }

        for (int i = visible; i < count; i++)
        {
            Show(children[i].Node, false);
            if (_vertical)
                children[i].Place(0, outside);
            else
                children[i].Place(outside, 0);
        }

        return size;
    }
}
