// Adapted from ExposedDropdownMenu.kt, Copyright 2022 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Accessibility;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The exposed menu's scrollable matches, in the popup window that owns the option nodes.</summary>
internal sealed class MaterialDropdownList : Layout
{
    // Source: Menu.kt, MenuVerticalMargin.
    private const float VerticalMargin = 48;
    private readonly List<Node> _rows = [];
    private readonly ScrollViewNode _scroll;
    private readonly Signal<MaterialDropdownList?> _mounted;
    private readonly Signal<List<MaterialDropdownMatch>> _items;

    internal MaterialDropdownList(PopupNode popup, Signal<MaterialDropdownList?> mounted,
        List<MaterialDropdownMatch> items, Signal<int> highlight, Action<List<MaterialDropdownMatch>, int> choose)
    {
        _mounted = mounted;
        _items = new(items);
        this.Style(MaterialMenuStyles.Container(MaterialMenuKind.ExposedDropdown)).Role(SemanticRole.ListBox);
        this.MaxHeight(() =>
        {
            _ = popup.Placement; // The anchor may have moved within the owner.
            var (above, below) = AvailableSpace(popup);
            return Math.Max(above, below);
        });
        _scroll = ScrollView(Stack(Dynamic(() => BuildRows(_items.Value, highlight, choose))).AlignItems(Align.Stretch))
            .Focusable(false);
        AddChild(_scroll);

        // Ours: the software keyboard can change how many rows fit without changing the highlighted
        // index. Reveal that row again once the new viewport has been measured.
        Effect.Start(() =>
        {
            Size viewport = _scroll.ViewportSize;
            if (Row(highlight.Value) is { } row && viewport.Height > 0)
                Scroller.BringIntoView(row);
        });
    }

    // The editor can already be expanded when the popup mounts. Track the actual list so its
    // accessibility relations also update when the platform creates or releases the window.
    protected override void OnMount() => _mounted.Value = this;

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (ReferenceEquals(_mounted.Peek(), this))
            _mounted.Value = null;
    }

    internal void Update(List<MaterialDropdownMatch> items)
    {
        _items.Value = items;
        // Ours: the positioned viewport has tight bounds. A change inside it can lay out just the
        // scroll view, so ask the popup to measure the new rows at their natural height as well.
        InvalidateLayout();
    }

    internal Node? Row(int index) => (uint)index < (uint)_rows.Count ? _rows[index] : null;

    private Node BuildRows(List<MaterialDropdownMatch> items, Signal<int> highlight,
        Action<List<MaterialDropdownMatch>, int> choose)
    {
        _rows.Clear();
        if (_scroll is { IsMounted: true })
            _scroll.ScrollTo(0, 0);
        var column = Column().AlignItems(Align.Stretch)
            .Padding(0, MaterialMenuPresenter.ClassicVerticalPadding);
        for (int i = 0; i < items.Count; i++)
        {
            int index = i;
            MaterialDropdownMatch item = items[i];
            Node row = MaterialMenuPresenter.EditableOption(item.BuildLabel(), () => highlight.Value == index)
                .Clickable(() => choose(items, index)).Focusable(false)
                .Role(SemanticRole.ListBoxOption).AccessibleName(item.Label)
                .Semantics(s => s.Selected(highlight.Value == index).PositionInSet(index + 1, items.Count));
            _rows.Add(row);
            column.Add(row);
        }

        return column;
    }

    // Source: ExposedDropdownMenu.kt, calculateMaxHeight and ExposedDropdownMenuPositionProvider.
    // Ours: use the owner window's visible area, excluding its safe and keyboard insets.
    internal static (float Above, float Below) AvailableSpace(PopupNode popup)
    {
        if (popup.WindowHost?.AppWindow is not { } window)
            return (0, float.PositiveInfinity);
        Rect anchor = popup.AnchorBounds();
        Edges safe = window.SafeAreaInsets.Resolve(window.Direction);
        Edges keyboard = window.KeyboardInsets.Resolve(window.Direction);
        float top = Math.Max(safe.Top, keyboard.Top);
        float bottom = window.Size.Height - Math.Max(safe.Bottom, keyboard.Bottom);
        if (anchor.Y > bottom || anchor.Bottom < top)
            return (0, Math.Max(0, bottom - top - 2 * VerticalMargin));
        return (Math.Max(0, anchor.Y - top - VerticalMargin), Math.Max(0, bottom - anchor.Bottom - VerticalMargin));
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: ExposedDropdownMenu.kt, exposedDropdownSize(matchAnchorWidth = true). Fuju supplies
        // the anchor width as the popup's minimum, or the actual width once the platform has placed it.
        float width = constraints.MinWidth;
        Size size = children[0].Measure(new Constraints(width, width, constraints.MinHeight, constraints.MaxHeight));
        children[0].Place(0, 0);
        return size;
    }
}
