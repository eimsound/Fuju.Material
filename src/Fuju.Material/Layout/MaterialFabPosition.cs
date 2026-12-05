using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Where a scaffold puts its floating action button across the window.</summary>
public enum MaterialFabPosition : byte
{
    /// <summary>At the logical start, as Compose's <c>FabPosition.Start</c>.</summary>
    Start = 0,

    /// <summary>At the logical end, above the bottom bar: Compose's default.</summary>
    End = 1,

    /// <summary>Centred, as Compose's <c>FabPosition.Center</c>.</summary>
    Center = 2,

    /// <summary>At the logical end, over the bottom bar rather than above it.</summary>
    EndOverlay = 3,
}
