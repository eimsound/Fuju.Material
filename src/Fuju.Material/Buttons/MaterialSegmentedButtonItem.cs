using Fuju.Graphics;
using Fuju.Styling;

namespace Fuju.Material;

/// <summary>Label and optional icons for one segmented button.</summary>
public sealed class MaterialSegmentedButtonItem
{
    /// <summary>Creates a segment definition. The selected icon substitutes for the inactive icon in the leading slot.</summary>
    public MaterialSegmentedButtonItem(string label, bool enabled = true, VectorPath? icon = null, VectorPath? selectedIcon = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        Label = label;
        IsEnabled = enabled;
        Icon = icon;
        SelectedIcon = selectedIcon;
    }

    /// <summary>Visible and accessible label.</summary>
    public string Label { get; }
    /// <summary>Whether this segment accepts user input.</summary>
    public bool IsEnabled { get; }
    /// <summary>Optional icon shown in the leading slot while unselected.</summary>
    public VectorPath? Icon { get; }
    /// <summary>Optional icon shown in the leading slot while selected; defaults to a checkmark.</summary>
    public VectorPath? SelectedIcon { get; }
}
