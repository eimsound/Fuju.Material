namespace Fuju.Material;

/// <summary>
/// One drag of a sheet, measured along the axis it moves on: how far the pointer has pulled it away from the edge, and
/// whether it moved at all.
/// </summary>
/// <remarks>
/// Both the standard sheet's handle and the modal sheet's surface drag through this, and both keep the height they were
/// released at instead of settling on a stop, which is ours rather than the reference's anchor settling. Neither reads
/// the pointer's speed: the reference dismisses on its velocity threshold, but on a desktop mouse an ordinary drag
/// passes 125 dp/s, which threw sheets away that were only being nudged.
/// </remarks>
internal sealed class SheetDrag
{
    private float _startPosition;

    /// <summary>How far the pointer has pulled the sheet away from its edge, in logical pixels.</summary>
    public float Travel { get; private set; }

    /// <summary>Whether the pointer moved at all, so a press that stayed put reads as a tap.</summary>
    public bool Moved { get; private set; }

    /// <summary>The fraction of the way from the peek stop to the expanded one that the drag started at.</summary>
    public float StartFraction { get; private set; }

    /// <summary>Begins a drag.</summary>
    /// <param name="fraction">The fraction the sheet is at now, which a resize measures its movement against.</param>
    /// <param name="position">The pointer, measured away from the sheet's edge.</param>
    public void Start(float fraction, float position)
    {
        StartFraction = fraction;
        _startPosition = position;
        Travel = 0;
        Moved = false;
    }

    /// <summary>Takes the pointer's next position.</summary>
    /// <param name="position">The pointer, measured away from the sheet's edge.</param>
    public void Move(float position)
    {
        Moved = true;
        Travel = position - _startPosition;
    }
}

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
