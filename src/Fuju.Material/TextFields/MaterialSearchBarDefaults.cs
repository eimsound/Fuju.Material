using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The measurements, shapes and colours a search bar uses, named as the reference names them in
/// <c>SearchBarDefaults</c> and its tokens.
/// </summary>
/// <remarks>
/// Two forms are described here because the reference draws two: a bar that grows into a search view, whose header is
/// <see cref="HeaderHeight"/> once open and <see cref="InputFieldHeight"/> while closed, and a docked bar whose table hangs
/// below the field with a gap. Ours: the results' content inset and the field's trailing inset are this package's, since the
/// reference lays its content out without them.
/// </remarks>
public static class MaterialSearchBarDefaults
{
    /// <summary>The field's height while a search is closed, from SearchBarTokens.ContainerHeight.</summary>
    public const float InputFieldHeight = 56;

    /// <summary>
    /// The header's height while a search is open, from SearchViewTokens.FullScreenHeaderContainerHeight: the field plus
    /// <see cref="VerticalPadding"/> above and below it.
    /// </summary>
    public const float HeaderHeight = 72;

    /// <summary>The padding above and below the field once a search is open, from SearchBar.kt's SearchBarVerticalPadding.</summary>
    public const float VerticalPadding = 8;

    /// <summary>
    /// The offset of the leading icon's slot, from SearchBar.kt's SearchBarIconOffsetX: a 24 dp glyph centred in a 48 dp
    /// slot starts 12 dp in, and the 4 dp offset puts its edge on the field's 16 dp content padding.
    /// </summary>
    public const float IconOffset = 4;

    /// <summary>The leading icon's slot width, the 48 dp target an icon button has.</summary>
    public const float IconSlot = 48;

    /// <summary>The narrowest and widest a search bar is, from SearchBar.kt's SearchBarMinWidth and SearchBarMaxWidth.</summary>
    public const float MinWidth = 360;

    /// <summary>The widest a search bar is.</summary>
    public const float MaxWidth = 720;

    /// <summary>The shortest a results table gets, from SearchBar.kt's DockedExpandedTableMinHeight.</summary>
    public const float ResultsMinHeight = 240;

    /// <summary>The share of the window a docked search's table may take, from DockedExpandedTableMaxHeightScreenRatio.</summary>
    public const float DockedResultsMaxRatio = 2f / 3f;

    /// <summary>The share of the window a dropdown's table may take, from DockedExpandedWithGapTableMaxHeightScreenRatio.</summary>
    public const float DropdownResultsMaxRatio = 0.5f;

    /// <summary>The gap between a docked bar and its dropdown, from SearchBarDefaults.dockedDropdownGapSize.</summary>
    public const float DropdownGap = 2;

    /// <summary>
    /// The corner a docked search takes, from SearchViewTokens.DockedContainerShape: <c>CornerExtraLarge</c>, 28 dp.
    /// </summary>
    public const float DockedCorner = 28;

    /// <summary>The corner a dropdown beside a docked bar takes, from SearchBarDefaults.dockedDropdownShape.</summary>
    public const float DropdownCorner = 12;

    /// <summary>Ours: the inset between a results table's content and its surface.</summary>
    public const float ResultsInset = 8;

    /// <summary>The search surface's role, from SearchBarTokens.ContainerColor.</summary>
    public static readonly ColorToken ContainerColor = MaterialColors.SurfaceContainerHigh;

    /// <summary>The line between a search's field and its results, from SearchViewTokens.DividerColor.</summary>
    public static readonly ColorToken DividerColor = MaterialColors.Outline;

    /// <summary>The text a search shows, from SearchBarTokens.InputTextColor.</summary>
    public static readonly ColorToken InputTextColor = MaterialColors.OnSurface;

    /// <summary>
    /// The surface's elevation, from SearchViewTokens.ContainerElevation, Level3. Fuju draws its own shadow at that depth
    /// rather than Material's tonal overlay.
    /// </summary>
    public static readonly ElevationToken ContainerElevation = ElevationToken.Define(
        Elevation.ForDepth(6, dark: false), Elevation.ForDepth(6, dark: true), default);
}

/// <summary>The reference's names for what a search bar measures, kept internal for the layouts that read them.</summary>
internal static class MaterialSearchBarTokens
{
    internal const float FieldHeight = MaterialSearchBarDefaults.InputFieldHeight;
    internal const float ResultsGap = MaterialSearchBarDefaults.DropdownGap;
    internal const float ResultsMaxHeightScreenRatio = MaterialSearchBarDefaults.DropdownResultsMaxRatio;
    internal const float ResultsMinHeight = MaterialSearchBarDefaults.ResultsMinHeight;
    internal const float ResultsRadius = MaterialSearchBarDefaults.DropdownCorner;
    internal const float DockedMaxHeightScreenRatio = MaterialSearchBarDefaults.DockedResultsMaxRatio;
    internal const float DockedMinWidth = MaterialSearchBarDefaults.MinWidth;
    internal const float DockedMaxWidth = MaterialSearchBarDefaults.MaxWidth;
    internal const float DockedCorner = MaterialSearchBarDefaults.DockedCorner;
    internal const float IconOffset = MaterialSearchBarDefaults.IconOffset;

    /// <summary>Ours: the inset between a results table's content and its surface.</summary>
    internal const float ResultsPadding = MaterialSearchBarDefaults.ResultsInset;

    /// <summary>Ours: the room the field keeps from the header's trailing edge.</summary>
    internal const float FieldEndInset = 8;

    internal static readonly ElevationToken ResultsElevation = MaterialSearchBarDefaults.ContainerElevation;
}
