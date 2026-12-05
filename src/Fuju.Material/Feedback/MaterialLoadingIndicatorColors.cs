using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The colour roles a loading indicator paints with.</summary>
/// <remarks>The defaults are the reference's: primary for an uncontained indicator, and primary-container with
/// on-primary-container for a contained one. A role is resolved from the theme in effect, so a theme switch repaints
/// the indicator with it.</remarks>
public readonly struct MaterialLoadingIndicatorColors : IEquatable<MaterialLoadingIndicatorColors>
{
    /// <summary>Primary indicator, primary-container container and on-primary-container shape.</summary>
    public static readonly MaterialLoadingIndicatorColors Default =
        new(MaterialColors.Primary, MaterialColors.PrimaryContainer, MaterialColors.OnPrimaryContainer);

    /// <summary>Creates colours for the shape, keeping the default contained roles.</summary>
    public MaterialLoadingIndicatorColors(ColorToken indicator)
        : this(indicator, MaterialColors.PrimaryContainer, MaterialColors.OnPrimaryContainer)
    {
    }

    /// <summary>Creates colours for the shape, and for the container behind it.</summary>
    public MaterialLoadingIndicatorColors(ColorToken indicator, ColorToken container, ColorToken onContainer)
    {
        Indicator = indicator;
        Container = container;
        OnContainer = onContainer;
    }

    /// <summary>The shape's role, used by both forms.</summary>
    public ColorToken Indicator { get; }

    /// <summary>The contained form's container role.</summary>
    public ColorToken Container { get; }

    /// <summary>The contained form's shape role.</summary>
    public ColorToken OnContainer { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialLoadingIndicatorColors other) =>
        Indicator.Equals(other.Indicator) && Container.Equals(other.Container) &&
        OnContainer.Equals(other.OnContainer);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialLoadingIndicatorColors other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Indicator, Container, OnContainer);

    /// <summary>Whether two colour sets are the same.</summary>
    public static bool operator ==(MaterialLoadingIndicatorColors left, MaterialLoadingIndicatorColors right) =>
        left.Equals(right);

    /// <summary>Whether two colour sets differ.</summary>
    public static bool operator !=(MaterialLoadingIndicatorColors left, MaterialLoadingIndicatorColors right) =>
        !left.Equals(right);
}
