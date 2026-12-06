using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The colour roles a snackbar paints with.</summary>
/// <remarks>The defaults are the reference's inverse-surface container, inverse-on-surface message and close, and
/// inverse-primary action. A role is resolved from the theme in effect.</remarks>
public readonly struct MaterialSnackbarColors : IEquatable<MaterialSnackbarColors>
{
    /// <summary>Inverse-surface container, inverse-on-surface content, inverse-primary action.</summary>
    public static readonly MaterialSnackbarColors Default =
        new(MaterialColors.InverseSurface, MaterialColors.InverseOnSurface, MaterialColors.InversePrimary,
            MaterialColors.InverseOnSurface);

    /// <summary>Creates the four snackbar roles.</summary>
    public MaterialSnackbarColors(ColorToken container, ColorToken content, ColorToken action, ColorToken dismiss)
    {
        Container = container;
        Content = content;
        Action = action;
        Dismiss = dismiss;
    }

    /// <summary>The container's role.</summary>
    public ColorToken Container { get; }

    /// <summary>The message's role.</summary>
    public ColorToken Content { get; }

    /// <summary>The action label's role.</summary>
    public ColorToken Action { get; }

    /// <summary>The close affordance's role.</summary>
    public ColorToken Dismiss { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialSnackbarColors other) =>
        Container.Equals(other.Container) && Content.Equals(other.Content) &&
        Action.Equals(other.Action) && Dismiss.Equals(other.Dismiss);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialSnackbarColors other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Container, Content, Action, Dismiss);

    /// <summary>Whether two colour sets are the same.</summary>
    public static bool operator ==(MaterialSnackbarColors left, MaterialSnackbarColors right) => left.Equals(right);

    /// <summary>Whether two colour sets differ.</summary>
    public static bool operator !=(MaterialSnackbarColors left, MaterialSnackbarColors right) => !left.Equals(right);
}
