using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The colour roles of a floating toolbar and of the FAB beside it: FloatingToolbar.kt's <c>FloatingToolbarColors</c>.</summary>
/// <remarks>A toolbar reads the toolbar roles. <c>MaterialUI.FloatingToolbarFab</c> reads the FAB roles, as
/// FloatingToolbarDefaults.StandardFloatingActionButton is given them in Compose. A role is resolved from the theme in
/// effect.</remarks>
public readonly struct MaterialFloatingToolbarColors : IEquatable<MaterialFloatingToolbarColors>
{
    /// <summary>A surface-container toolbar beside a primary-container FAB: FloatingToolbarDefaults.standardFloatingToolbarColors.</summary>
    public static readonly MaterialFloatingToolbarColors Standard = new(MaterialColors.SurfaceContainer,
        MaterialColors.OnSurface, MaterialColors.PrimaryContainer, MaterialColors.OnPrimaryContainer);

    /// <summary>A primary-container toolbar beside a tertiary-container FAB: FloatingToolbarDefaults.vibrantFloatingToolbarColors.</summary>
    public static readonly MaterialFloatingToolbarColors Vibrant = new(MaterialColors.PrimaryContainer,
        MaterialColors.OnPrimaryContainer, MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer);

    /// <summary>Creates the four roles.</summary>
    public MaterialFloatingToolbarColors(ColorToken toolbarContainer, ColorToken toolbarContent, ColorToken fabContainer,
        ColorToken fabContent)
    {
        ToolbarContainer = toolbarContainer;
        ToolbarContent = toolbarContent;
        FabContainer = fabContainer;
        FabContent = fabContent;
    }

    /// <summary>The toolbar's container.</summary>
    public ColorToken ToolbarContainer { get; }

    /// <summary>The toolbar's content.</summary>
    public ColorToken ToolbarContent { get; }

    /// <summary>The FAB's container.</summary>
    public ColorToken FabContainer { get; }

    /// <summary>The FAB's icon.</summary>
    public ColorToken FabContent { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialFloatingToolbarColors other) =>
        ToolbarContainer.Equals(other.ToolbarContainer) && ToolbarContent.Equals(other.ToolbarContent) &&
        FabContainer.Equals(other.FabContainer) && FabContent.Equals(other.FabContent);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialFloatingToolbarColors other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(ToolbarContainer, ToolbarContent, FabContainer, FabContent);

    /// <summary>Whether two colour sets are the same.</summary>
    public static bool operator ==(MaterialFloatingToolbarColors left, MaterialFloatingToolbarColors right) => left.Equals(right);

    /// <summary>Whether two colour sets differ.</summary>
    public static bool operator !=(MaterialFloatingToolbarColors left, MaterialFloatingToolbarColors right) => !left.Equals(right);
}

/// <summary>How one toolbar is painted and padded, from the caller's choices or the defaults.</summary>
internal readonly struct MaterialFloatingToolbarLook
{
    public MaterialFloatingToolbarLook(MaterialFloatingToolbarColors colors, Insets padding, MetricToken corner,
        float expandedElevation, float collapsedElevation)
    {
        Colors = colors;
        Padding = padding;
        Corner = corner;
        ExpandedElevation = expandedElevation;
        CollapsedElevation = collapsedElevation;
    }

    public MaterialFloatingToolbarColors Colors { get; }
    public Insets Padding { get; }
    public MetricToken Corner { get; }
    public float ExpandedElevation { get; }
    public float CollapsedElevation { get; }
}
