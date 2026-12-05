using Fuju.Accessibility;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>One item of an adaptive app bar row or column: an icon button that a crowded bar moves into its overflow menu.</summary>
/// <remarks>
/// AppBarDsl.kt's <c>AppBarScope</c> offers a clickable item, a toggleable item and a custom item; this is the clickable
/// one, which is what an app bar row of actions is made of. A caller who needs another shape can build the node itself and
/// hand it over as a custom item.
/// </remarks>
public sealed class MaterialAppBarItem
{
    private MaterialAppBarItem(string label, VectorPath icon, Action onClick, Func<bool>? isEnabled, Node? content)
    {
        Label = label;
        Icon = icon;
        OnClick = onClick;
        IsEnabled = isEnabled;
        Content = content;
    }

    /// <summary>The item's name, which the overflow menu shows and assistive technology reads.</summary>
    public string Label { get; }

    /// <summary>The item's icon, which the overflow menu shows beside its label.</summary>
    public VectorPath Icon { get; }

    /// <summary>What the item does, from the bar and from the overflow menu.</summary>
    public Action OnClick { get; }

    /// <summary>Whether the item can be used; tracked. <see langword="null"/> for always.</summary>
    public Func<bool>? IsEnabled { get; }

    /// <summary>A node the bar shows in place of a standard icon button, or <see langword="null"/> for one.</summary>
    public Node? Content { get; }

    /// <summary>Creates an action item.</summary>
    /// <param name="label">Its name, for the overflow menu and assistive technology.</param>
    /// <param name="icon">Its icon.</param>
    /// <param name="onClick">What it does.</param>
    /// <param name="isEnabled">Whether it can be used; tracked. <see langword="null"/> for always.</param>
    public static MaterialAppBarItem Action(string label, VectorPath icon, Action onClick, Func<bool>? isEnabled = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(onClick);
        return new(label, icon, onClick, isEnabled, null);
    }

    /// <summary>Creates an item the caller draws itself, which the overflow menu still offers by its label.</summary>
    /// <param name="label">Its name, for the overflow menu and assistive technology.</param>
    /// <param name="content">The node the bar shows in its place.</param>
    /// <param name="onClick">What the overflow menu's entry does; the node carries its own action in the bar.</param>
    /// <param name="icon">The icon the overflow menu shows beside its label.</param>
    /// <param name="isEnabled">Whether it can be used; tracked. <see langword="null"/> for always.</param>
    public static MaterialAppBarItem Custom(string label, Node content, Action onClick, VectorPath? icon = null,
        Func<bool>? isEnabled = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(onClick);
        return new(label, icon ?? Glyphs.More, onClick, isEnabled, content);
    }
}
