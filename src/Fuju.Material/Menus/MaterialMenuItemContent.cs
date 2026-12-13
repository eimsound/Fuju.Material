namespace Fuju.Material;

/// <summary>Which of Menu.kt's menus an entry is drawn for.</summary>
internal enum MaterialMenuKind : byte
{
    /// <summary><c>DropdownMenu</c> with <c>DropdownMenuItem(text, onClick, …)</c>: the menu every core menu flyout takes.</summary>
    Classic,

    /// <summary><c>ExposedDropdownMenu</c>: the classic menu at its anchor's width, its items padded as the field is.</summary>
    ExposedDropdown,

    /// <summary><c>DropdownMenuPopup</c> with one <c>DropdownMenuGroup</c> in the standard colours.</summary>
    Standard,

    /// <summary><c>DropdownMenuPopup</c> with one <c>DropdownMenuGroup</c> in the vibrant colours.</summary>
    Vibrant,
}

/// <summary>What a menu entry carries beyond the core's label, icon and accelerator, as its factory or its menu gave it.</summary>
internal sealed class MaterialMenuItemContent
{
    /// <summary>The second line under the label, or <see langword="null"/>.</summary>
    internal string? Supporting { get; set; }

    /// <summary>The text at the item's end, or <see langword="null"/>.</summary>
    internal string? Trailing { get; set; }

    /// <summary>The menu the entry is drawn for.</summary>
    internal MaterialMenuKind Kind { get; set; }

    /// <summary>The entry's place among its menu's items, which an expressive item's shape follows.</summary>
    internal int Index { get; set; }

    /// <summary>The number of items in the entry's menu.</summary>
    internal int Count { get; set; } = 1;
}
