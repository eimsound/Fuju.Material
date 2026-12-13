namespace Fuju.Material;

/// <summary>The values a sheet rests on, from SheetDefaults.kt's <c>SheetValue</c>.</summary>
public enum MaterialSheetValue
{
    /// <summary>The sheet is out of the way: none of it shows.</summary>
    Hidden,

    /// <summary>
    /// The sheet shows part of itself: half the window's height for a modal bottom sheet, or the sheet's own height where
    /// that is less, and the peek height (<see cref="MaterialSheetMetrics.PeekHeight"/>) for a standard one.
    /// </summary>
    PartiallyExpanded,

    /// <summary>The sheet shows all of itself.</summary>
    Expanded,
}
