using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>One item of an adaptive app bar row or column, which a crowded bar moves into its overflow menu.</summary>
/// <remarks>
/// AppBarDsl.kt's <c>AppBarScope</c> offers a clickable item, a toggleable item and a custom item, and so does this
/// class: <see cref="Action"/>, <see cref="Toggle"/> and <see cref="Custom"/>.
/// </remarks>
public sealed class MaterialAppBarItem
{
    private readonly Func<bool>? _isChecked;
    private readonly Action<bool>? _onCheckedChange;
    private readonly VectorPath? _menuIcon;

    private MaterialAppBarItem(string label, VectorPath icon, Action onClick, Func<bool>? isEnabled, Node? content,
        Func<bool>? isChecked = null, Action<bool>? onCheckedChange = null, VectorPath? menuIcon = null)
    {
        Label = label;
        Icon = icon;
        OnClick = onClick;
        IsEnabled = isEnabled;
        Content = content;
        _isChecked = isChecked;
        _onCheckedChange = onCheckedChange;
        _menuIcon = menuIcon;
    }

    /// <summary>The item's name: its tooltip and accessible name in the bar, and its text in the overflow menu.</summary>
    public string Label { get; }

    /// <summary>The item's icon in the bar.</summary>
    public VectorPath Icon { get; }

    /// <summary>What the item does, from the bar and from the overflow menu.</summary>
    public Action OnClick { get; }

    /// <summary>Whether the item can be used; tracked. <see langword="null"/> for always.</summary>
    public Func<bool>? IsEnabled { get; }

    /// <summary>A node the bar shows in place of a standard icon button, or <see langword="null"/> for one.</summary>
    public Node? Content { get; }

    /// <summary>Creates an action item: an icon button in the bar and a text entry in the overflow menu.</summary>
    /// <param name="label">Its name.</param>
    /// <param name="icon">Its icon.</param>
    /// <param name="onClick">What it does.</param>
    /// <param name="isEnabled">Whether it can be used; tracked. <see langword="null"/> for always.</param>
    public static MaterialAppBarItem Action(string label, VectorPath icon, Action onClick, Func<bool>? isEnabled = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        return new(label, icon, onClick, isEnabled, null);
    }

    /// <summary>
    /// Creates a toggle item: an icon toggle button in the bar, and a text entry in the overflow menu that asks for the
    /// other state.
    /// </summary>
    /// <param name="label">Its name.</param>
    /// <param name="icon">Its icon.</param>
    /// <param name="isChecked">Whether it is checked; tracked.</param>
    /// <param name="onCheckedChange">Called with the state asked for.</param>
    /// <param name="isEnabled">Whether it can be used; tracked. <see langword="null"/> for always.</param>
    public static MaterialAppBarItem Toggle(string label, VectorPath icon, Func<bool> isChecked, Action<bool> onCheckedChange,
        Func<bool>? isEnabled = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        // Source: AppBarDsl.kt, ToggleableAppBarItem.MenuContent: `onCheckedChange(!checked)`.
        return new(label, icon, () => onCheckedChange(!isChecked()), isEnabled, null, isChecked, onCheckedChange);
    }

    /// <summary>Creates an item the caller draws itself, which the overflow menu offers by its label.</summary>
    /// <param name="label">Its name in the overflow menu.</param>
    /// <param name="content">The node the bar shows.</param>
    /// <param name="onClick">What the overflow menu's entry does; the node carries its own action in the bar.</param>
    /// <param name="icon">An icon the overflow menu shows before the label, or <see langword="null"/> for none.</param>
    /// <param name="isEnabled">Whether the menu's entry can be used; tracked. <see langword="null"/> for always.</param>
    public static MaterialAppBarItem Custom(string label, Node content, Action onClick, VectorPath? icon = null,
        Func<bool>? isEnabled = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(onClick);
        return new(label, icon ?? Glyphs.More, onClick, isEnabled, content, menuIcon: icon);
    }

    // Source: AppBarDsl.kt, ClickableAppBarItem.AppbarContent and ToggleableAppBarItem.AppbarContent: an IconButton (an
    // IconToggleButton) inside a plain tooltip that shows the label.
    internal Node BarContent()
    {
        Node button = _isChecked is not null && _onCheckedChange is not null
            ? MaterialIconButton.StandardToggle(Label, Icon, _isChecked, _onCheckedChange)
            : MaterialIconButton.Standard(Label, Icon, OnClick);
        if (IsEnabled is not null)
            button.Enabled(IsEnabled);
        return button.ToolTip(Label);
    }

    // Source: AppBarDsl.kt, ClickableAppBarItem.MenuContent and ToggleableAppBarItem.MenuContent:
    // `DropdownMenuItem(enabled = enabled, text = { Text(label) }, onClick = …)`, with no icon. A custom item's menu
    // content is the caller's, so it shows the icon the caller gave it.
    internal MenuEntry MenuEntry() => MaterialMenus.Item(Label, OnClick, _menuIcon, isEnabled: IsEnabled);
}
