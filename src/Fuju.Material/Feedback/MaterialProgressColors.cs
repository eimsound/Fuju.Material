using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The colour roles a linear or circular progress indicator paints with.</summary>
/// <remarks>The defaults are the reference's: primary for the active indicator and its stop dot, secondary-container
/// for the track. A role is resolved from the theme in effect, so a theme switch repaints the indicator with it.</remarks>
public readonly struct MaterialProgressColors : IEquatable<MaterialProgressColors>
{
    /// <summary>Primary active and stop, secondary-container track.</summary>
    public static readonly MaterialProgressColors Default =
        new(MaterialColors.Primary, MaterialColors.SecondaryContainer, MaterialColors.Primary);

    /// <summary>Creates colours with the default track and a custom active and stop role.</summary>
    public MaterialProgressColors(ColorToken active)
        : this(active, MaterialColors.SecondaryContainer, active)
    {
    }

    /// <summary>Creates colours for the active indicator, the track and the linear stop dot.</summary>
    public MaterialProgressColors(ColorToken active, ColorToken track, ColorToken stop)
    {
        Active = active;
        Track = track;
        Stop = stop;
    }

    /// <summary>The active indicator's role.</summary>
    public ColorToken Active { get; }

    /// <summary>The track's role.</summary>
    public ColorToken Track { get; }

    /// <summary>The linear stop dot's role.</summary>
    public ColorToken Stop { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialProgressColors other) =>
        Active.Equals(other.Active) && Track.Equals(other.Track) && Stop.Equals(other.Stop);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialProgressColors other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Active, Track, Stop);

    /// <summary>Whether two colour sets are the same.</summary>
    public static bool operator ==(MaterialProgressColors left, MaterialProgressColors right) => left.Equals(right);

    /// <summary>Whether two colour sets differ.</summary>
    public static bool operator !=(MaterialProgressColors left, MaterialProgressColors right) => !left.Equals(right);
}
