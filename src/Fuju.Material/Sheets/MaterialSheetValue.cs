/// <summary>Where a bottom sheet rests: the stops a caller can ask for by name.</summary>
/// <remarks>
/// The names are the reference's <c>SheetValue</c>. This package lets a drag leave a sheet at any height between the two
/// visible stops, so <see cref="PartiallyExpanded"/> means "somewhere between peeking and fully open" rather than one
/// fixed anchor, and the peek height is <see cref="MaterialSheetMetrics.PeekHeight"/>.
/// </remarks>
public enum MaterialSheetValue
{
    /// <summary>The sheet is out of the way: it takes no height and holds no input.</summary>
    Hidden,

    /// <summary>The sheet is visible between its peek height and its expanded stop.</summary>
    PartiallyExpanded,

    /// <summary>The sheet is at its expanded stop.</summary>
    Expanded,
}
