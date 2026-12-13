using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>A destination or group heading in a <see cref="MaterialNavigationRail"/>.</summary>
public sealed class MaterialNavigationRailEntry
{
    private MaterialNavigationRailEntry(string label, VectorPath? icon, bool isHeading, bool isEnabled,
        MaterialNavigationBadge? badge = null)
    {
        Badge = badge;
        Label = label;
        Icon = icon;
        IsHeading = isHeading;
        IsEnabled = isEnabled;
    }

    /// <summary>The destination or heading text.</summary>
    public string Label { get; }

    /// <summary>The optional destination icon.</summary>
    public VectorPath? Icon { get; }

    /// <summary>Whether this entry labels a destination group.</summary>
    public bool IsHeading { get; }

    /// <summary>Whether this destination can be selected. Headings are always enabled.</summary>
    public bool IsEnabled { get; }

    /// <summary>The destination's badge, worn on its icon, or <see langword="null"/> for none.</summary>
    public MaterialNavigationBadge? Badge { get; }

    /// <summary>Creates a destination, optionally with an icon and a badge on it.</summary>
    public static MaterialNavigationRailEntry Destination(string label, VectorPath? icon = null, bool isEnabled = true,
        MaterialNavigationBadge? badge = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        return new(label, icon, false, isEnabled, badge);
    }

    /// <summary>Creates a group heading. Headings are visible only while the rail is expanded.</summary>
    public static MaterialNavigationRailEntry GroupHeading(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        return new(label, null, true, true);
    }
}
