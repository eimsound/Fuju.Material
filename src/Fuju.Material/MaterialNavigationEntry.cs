using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>A destination for a Material navigation bar or drawer.</summary>
public sealed class MaterialNavigationEntry
{
    private MaterialNavigationEntry(string label, VectorPath? icon, bool enabled) { Label = label; Icon = icon; IsEnabled = enabled; }
    /// <summary>Visible and accessible destination name.</summary>
    public string Label { get; }
    /// <summary>Optional destination icon.</summary>
    public VectorPath? Icon { get; }
    /// <summary>Whether this destination can be selected.</summary>
    public bool IsEnabled { get; }
    /// <summary>Creates a destination.</summary>
    public static MaterialNavigationEntry Destination(string label, VectorPath? icon = null, bool isEnabled = true)
    { ArgumentException.ThrowIfNullOrWhiteSpace(label); return new(label, icon, isEnabled); }
}
