namespace Fuju.Material;

/// <summary>
/// Where a <see cref="MaterialSwipeToDismissBox"/> is, from SwipeToDismissBox.kt's <c>SwipeToDismissBoxValue</c>: settled
/// in place, or dismissed in one of the two directions.
/// </summary>
public enum MaterialSwipeToDismissBoxValue
{
    /// <summary>Dismissed by swiping in the reading direction.</summary>
    StartToEnd,

    /// <summary>Dismissed by swiping against the reading direction.</summary>
    EndToStart,

    /// <summary>In place, not dismissed.</summary>
    Settled,
}
