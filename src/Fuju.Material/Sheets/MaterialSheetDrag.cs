

namespace Fuju.Material;

/// <summary>
/// A sheet surface that can be dragged: the layout it pulls while it moves and, through the sheet's own dismiss
/// action, where it goes when it is thrown away. A surface built without one shows no drag handle and does not move.
/// </summary>
internal readonly struct MaterialSheetDrag
{
    public MaterialSheetDrag(MaterialModalSheetLayout host) => Host = host;

    /// <summary>The layout the surface sits in, which follows the drag.</summary>
    public MaterialModalSheetLayout Host { get; }
}
