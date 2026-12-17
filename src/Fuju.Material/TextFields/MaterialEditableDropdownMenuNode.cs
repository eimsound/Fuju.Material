// Adapted from ExposedDropdownMenu.kt and ExposedDropdownMenuSamples.kt, Copyright 2022 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A Material 3 editable exposed dropdown. Typing filters the options, Up and Down visit matches, Enter
/// accepts one and Escape dismisses the menu without changing the draft.
/// </summary>
/// <remarks>
/// Both the editor and the trailing button open the menu. Keyboard navigation exposes the active option
/// as the editor's active descendant, leaving focus and the input method on the editor. The text can be
/// any value, including one outside the list.
/// </remarks>
public sealed class MaterialEditableDropdownMenuNode : Layout, ISemanticBehaviour
{
    private static readonly List<MaterialDropdownMatch> s_empty = [];

    private readonly Func<string> _text;
    private readonly Action<string> _onChanged;
    private readonly IReadOnlyList<string> _options;
    private readonly Action<int>? _onSelected;
    private readonly Func<string, string, bool>? _matches;
    private readonly Signal<bool> _expanded = new(false);
    private readonly Signal<int> _highlight = new(-1);
    private readonly Signal<MaterialDropdownList?> _list = new(null);
    private List<MaterialDropdownMatch> _items = s_empty;
    private Effect? _filter;
    private bool _pressed;

    internal MaterialEditableDropdownMenuNode(MaterialTextFieldVariant variant, Func<string> text,
        Action<string> onChanged, IReadOnlyList<string> options, string? label, string? name, string? testId,
        Action<int>? onSelected, Func<string, string, bool>? matches)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(onChanged);
        ArgumentNullException.ThrowIfNull(options);
        _text = text;
        _onChanged = onChanged;
        _options = options;
        _onSelected = onSelected;
        _matches = matches;
        Field = variant switch
        {
            MaterialTextFieldVariant.Filled => MaterialTextField.Filled(text, Edit),
            MaterialTextFieldVariant.Outlined => MaterialTextField.Outlined(text, Edit),
            _ => throw new ArgumentOutOfRangeException(nameof(variant)),
        };
        if (!string.IsNullOrWhiteSpace(label))
            Field.Label(label);
        if (!string.IsNullOrWhiteSpace(name))
            Editor.AccessibleName(name);

        // Source: ExposedDropdownMenu.kt, expandable, PrimaryEditable. The press also belongs to the editor.
        // Ours: leave a drag to select text, a multi-click and an input method's composition alone.
        Editor.OnPointerPressed(e => _pressed = e.Button == PointerButton.Primary && e.ClickCount <= 1);
        Editor.OnPointerCanceled(_ => _pressed = false);
        Editor.OnPointerReleased(e =>
        {
            if (_pressed && e.Button == PointerButton.Primary && Editor.Selection.Anchor == Editor.Selection.Caret)
                Toggle();
            _pressed = false;
        });
        Editor.OnFocusChanged(focused =>
        {
            if (!focused)
                Close();
        });
        Editor.OnControlKeyDown(OnKey, first: true);
        Editor.Role(SemanticRole.EditableComboBox).DefaultName(static () => MaterialText.Option).Semantics(this);
        SemanticStandIn = Editor;

        // Source: ExposedDropdownMenu.kt, expandable, SecondaryEditable. A separate, named toggle for a
        // person choosing an option with assistive technology without typing a query.
        var chevron = new MaterialChevron();
        Field.SetSlot(leading: false, chevron, MaterialText.ToggleDropdownMenu, Toggle);
        chevron.Role(SemanticRole.Button).Focusable(false)
            .AccessibleName(static () => MaterialText.ToggleDropdownMenu)
            .Semantics(s => s.StateDescription(IsExpanded ? MaterialText.MenuExpanded : MaterialText.MenuCollapsed));
        chevron.Bind(() => IsExpanded);
        if (!string.IsNullOrEmpty(testId))
        {
            this.TestId(testId);
            chevron.TestId(testId + "-chevron");
        }
        AddChild(Field);

        // Source: ExposedDropdownMenu.android.kt, popupPropertiesForAnchorType, PrimaryEditable.
        // Ours: the editor handles navigation through an active descendant, even when using the toggle.
        var look = AppTheme.Design.Popups;
        Popup = ShowPopup(() => _expanded.Value, BuildMenu, new PopupOptions
        {
            Anchor = Field,
            Direction = PopupDirection.Below,
            UseAlternatePlacement = PreferAbove,
            AlternateDirection = PopupDirection.Above,
            MatchesAnchorWidth = true,
            TakesKeyboard = false,
            Margin = look.ShadowMargin,
            Backdrop = look.MenuBackdrop,
            Dismissed = Close,
        });
        AttachFragment(Popup);
    }

    /// <summary>The decorated text field. Its trailing slot belongs to the dropdown toggle.</summary>
    public MaterialTextFieldNode Field { get; }

    /// <summary>The single-line editor holding the user's draft.</summary>
    public TextEditorNode Editor => Field.Editor;

    /// <summary>The popup anchored to the field.</summary>
    public PopupNode Popup { get; }

    /// <summary>Whether the dropdown is expanded with at least one match. Tracked.</summary>
    public bool IsExpanded => _expanded.Value && !Popup.IsUnavailable;

    /// <summary>The highlighted option's original index or -1 when none is highlighted. Tracked.</summary>
    public int HighlightedIndex
    {
        get
        {
            int index = _highlight.Value;
            return (uint)index < (uint)_items.Count ? _items[index].Index : -1;
        }
    }

    /// <summary>Focuses the editor and shows matching options as they become available.</summary>
    public void Open()
    {
        if (!Editor.IsMounted || !Editor.IsEffectivelyEnabled || !Editor.IsEffectivelyVisible || Editor.IsComposing)
            return;
        if (!Editor.IsFocused && !Editor.Focus())
            return;
        Refresh();
    }

    /// <summary>Dismisses the menu, keeping the current text.</summary>
    public void Close()
    {
        _filter?.Dispose();
        _filter = null;
        _highlight.Value = -1;
        _expanded.Value = false;
        _items = s_empty;
    }

    private void Toggle()
    {
        if (IsExpanded)
            Close();
        else
            Open();
    }

    private void Edit(string value)
    {
        // Ours: the owner's text can change through a selection or a model update. Only a new draft
        // should notify the owner and ask for matches.
        if (value == Reactive.Untracked(_text))
            return;
        _onChanged(value);
        if (Editor.IsFocused)
            Refresh();
    }

    // Source: ExposedDropdownMenuSamples.kt, EditableExposedDropdownMenuSample. Remember the request
    // to show the menu even while there are no matches. Ours: re-read a setter's accepted text even
    // if it is a plain variable. Track the options and the predicate only for the lifetime of that request.
    private void Refresh()
    {
        _filter?.Dispose();
        _filter = Effect.Start(() =>
        {
            _items = MaterialDropdownMatch.Filter(_options, _text(), _matches);
            _highlight.Value = -1;
            _expanded.Value = _items.Count != 0;
            // Ours: an exiting popup keeps its last nonempty rows while it fades out.
            if (_items.Count != 0 && Popup.IsOpen)
                _list.Peek()?.Update(_items);
        });
    }

    private void Choose(List<MaterialDropdownMatch> items, int index)
    {
        if (!ReferenceEquals(items, _items) || !Editor.IsEffectivelyEnabled || Editor.IsComposing)
            return;
        MaterialDropdownMatch match = items[index];
        // Source: ExposedDropdownMenuSamples.kt, setTextAndPlaceCursorAtEnd.
        Close();
        _onChanged(match.Label);
        Editor.Text = Reactive.Untracked(_text);
        Editor.Select(Editor.Text.Length, Editor.Text.Length);
        _onSelected?.Invoke(match.Index);
    }

    // Source: ExposedDropdownMenu.kt, expandable, onPreviewKeyEvent. Enter toggles, Space edits, and
    // Up, Down or Tab enter the list. Ours: another Tab leaves the control in the usual tab order.
    private void OnKey(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down || e.Handled || Editor.IsComposing || !IsEffectivelyEnabled ||
            (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta | KeyModifiers.Shift)) != 0)
            return;

        int current = _highlight.Peek();
        switch (e.Key.Named)
        {
            case NamedKey.Escape when _filter is not null:
                Close();
                break;
            case NamedKey.Enter:
                if (current >= 0)
                    Choose(_items, current);
                else
                    Toggle();
                break;
            case NamedKey.Tab when IsExpanded && current < 0:
            case NamedKey.ArrowDown:
            case NamedKey.ArrowUp:
                if (!IsExpanded)
                    Open();
                if (!IsExpanded)
                    return;
                int count = _items.Count;
                _highlight.Value = e.Key.Named == NamedKey.ArrowUp
                    ? (current <= 0 ? count - 1 : current - 1)
                    : (current + 1) % count;
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    // Source: ExposedDropdownMenu.kt, ExposedDropdownMenuPositionProvider. Try below first, then
    // above when the content will not fit below and the other side leaves more room.
    private bool PreferAbove()
    {
        if (!_expanded.Value)
            return false;
        float height = Popup.Placement.Height;
        var (above, below) = MaterialDropdownList.AvailableSpace(Popup);
        return height > below && above > below;
    }

    private Node BuildMenu()
    {
        var list = new MaterialDropdownList(Popup, _list, _items, _highlight, Choose);
        return AppTheme.Design.Popups.AnimateMenu(list, Popup);
    }

    void ISemanticBehaviour.Describe(SemanticsBuilder semantics)
    {
        bool expanded = IsExpanded;
        semantics.Expanded(expanded).HasPopup(PopupKind.ListBox)
            .Actions(expanded ? SemanticActions.Collapse : SemanticActions.Expand);
        if (expanded && _list.Value is { } list)
        {
            semantics.Controls(list);
            if (list.Row(_highlight.Value) is { } row)
                semantics.ActiveDescendant(row);
        }
    }

    bool ISemanticBehaviour.Perform(Node node, in SemanticActionRequest request)
    {
        if (!node.IsEffectivelyEnabled)
            return false;
        switch (request.Action)
        {
            case SemanticAction.Expand:
                Open();
                return true;
            case SemanticAction.Collapse:
                Close();
                return true;
            default:
                return false;
        }
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        Close();
        _pressed = false;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        if (children.Count == 0)
            return constraints.Constrain(default);
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return size;
    }
}
