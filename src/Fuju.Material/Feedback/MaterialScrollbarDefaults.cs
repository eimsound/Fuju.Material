namespace Fuju.Material;

/// <summary>Defaults for the visual scrollbar, from Scrollbar.kt's NonInteractiveScrollbarDefaults.</summary>
public static class MaterialScrollbarDefaults
{
    // Source: Scrollbar.kt, NonInteractiveScrollbarDefaults.
    /// <summary>Alpha of the default outline thumb.</summary>
    public const float ThumbOpacity = .7f;

    /// <summary>How long the thumb takes to fade away.</summary>
    // Source: Scrollbar.kt, NonInteractiveScrollbarDefaults.ThumbFadeDurationMillis.
    public const int ThumbFadeDurationMillis = 250;

    /// <summary>How long the thumb stays visible after the last movement.</summary>
    // Source: Scrollbar.kt, NonInteractiveScrollbarDefaults.ThumbFadeDelayMillis.
    public const int ThumbFadeDelayMillis = 400;

    /// <summary>Thickness of the track and thumb in logical pixels.</summary>
    public const float Thickness = 4;

    /// <summary>Shortest thumb and shortest visible track.</summary>
    public const float ThumbMinLength = 24;

    /// <summary>Largest fraction of the track the thumb normally occupies.</summary>
    public const float ThumbMaxLengthFraction = .9f;

    /// <summary>Space left at each end of the track.</summary>
    public const float MainAxisTrackInset = 2;

    /// <summary>Space from the end or bottom edge.</summary>
    public const float CrossAxisTrackInset = 0;
}
