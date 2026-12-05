using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>A destination or group heading in a <see cref="MaterialNavigationRail"/>.</summary>
public sealed class MaterialNavigationRailEntry
{
    private MaterialNavigationRailEntry(string label, VectorPath? icon, bool isHeading, bool isEnabled)
    {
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

    /// <summary>Creates an enabled destination, optionally with an icon.</summary>
    public static MaterialNavigationRailEntry Destination(string label, VectorPath? icon = null, bool isEnabled = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        return new(label, icon, false, isEnabled);
    }

    /// <summary>Creates a group heading. Headings are visible only while the rail is expanded.</summary>
    public static MaterialNavigationRailEntry GroupHeading(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        return new(label, null, true, true);
    }
}
