using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The colour roles a rich tooltip paints with.</summary>
public readonly struct MaterialRichTooltipColors : IEquatable<MaterialRichTooltipColors>
{
    /// <summary>The surface container, two on-surface-variant labels and primary action.</summary>
    // Source: Tooltip.kt, TooltipDefaults.richTooltipColors and RichTooltipTokens.
    public static readonly MaterialRichTooltipColors Default =
        new(MaterialColors.SurfaceContainer, MaterialColors.OnSurfaceVariant, MaterialColors.OnSurfaceVariant,
            MaterialColors.Primary);

    /// <summary>Creates the four rich tooltip roles.</summary>
    public MaterialRichTooltipColors(ColorToken container, ColorToken title, ColorToken content, ColorToken action)
    {
        Container = container;
        Title = title;
        Content = content;
        Action = action;
    }

    /// <summary>The container's role.</summary>
    public ColorToken Container { get; }

    /// <summary>The message's role.</summary>
    public ColorToken Content { get; }

    /// <summary>The action label's role.</summary>
    public ColorToken Action { get; }

    /// <summary>The title's role.</summary>
    public ColorToken Title { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialRichTooltipColors other) =>
        Container.Equals(other.Container) && Content.Equals(other.Content) &&
        Action.Equals(other.Action) && Title.Equals(other.Title);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialRichTooltipColors other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Container, Content, Action, Title);

    /// <summary>Whether two colour sets are the same.</summary>
    public static bool operator ==(MaterialRichTooltipColors left, MaterialRichTooltipColors right) => left.Equals(right);

    /// <summary>Whether two colour sets differ.</summary>
    public static bool operator !=(MaterialRichTooltipColors left, MaterialRichTooltipColors right) => !left.Equals(right);
}
