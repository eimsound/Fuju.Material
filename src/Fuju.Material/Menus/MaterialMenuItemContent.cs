using System.Runtime.CompilerServices;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The lines a menu item carries beyond its label, as its factory was given them.</summary>
internal sealed class MaterialMenuItemContent(string? supporting, string? trailing)
{
    /// <summary>The second line under the label, or <see langword="null"/>.</summary>
    internal string? Supporting { get; } = supporting;

    /// <summary>The text at the item's end, or <see langword="null"/>.</summary>
    internal string? Trailing { get; } = trailing;
}
