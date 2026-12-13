using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>A destination for a Material navigation bar or drawer.</summary>
public sealed class MaterialNavigationEntry
{
    private MaterialNavigationEntry(string label, VectorPath? icon, bool enabled, MaterialNavigationBadge? badge)
    { Label = label; Icon = icon; IsEnabled = enabled; Badge = badge; }
    /// <summary>Visible and accessible destination name.</summary>
    public string Label { get; }
    /// <summary>Optional destination icon.</summary>
    public VectorPath? Icon { get; }
    /// <summary>Whether this destination can be selected.</summary>
    public bool IsEnabled { get; }
    /// <summary>The destination's badge, or <see langword="null"/> for none.</summary>
    public MaterialNavigationBadge? Badge { get; }
    /// <summary>Creates a destination.</summary>
    /// <param name="label">The visible and accessible name.</param>
    /// <param name="icon">The icon, if any.</param>
    /// <param name="isEnabled">Whether it can be selected.</param>
    /// <param name="badge">A badge on the icon, or after a drawer destination's label.</param>
    public static MaterialNavigationEntry Destination(string label, VectorPath? icon = null, bool isEnabled = true,
        MaterialNavigationBadge? badge = null)
    { ArgumentException.ThrowIfNullOrWhiteSpace(label); return new(label, icon, isEnabled, badge); }
}
