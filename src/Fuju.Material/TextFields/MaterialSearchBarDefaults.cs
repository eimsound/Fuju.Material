
using Fuju.Theming;
namespace Fuju.Material;

/// <summary>
/// The measurements, shapes and colours a search bar uses, named as the reference names them in
/// <c>SearchBarDefaults</c> and its tokens.
/// </summary>
/// <remarks>
/// <para>
/// The expanded surfaces are SearchBar.kt's four: one that grows over the window, whose field row is
/// <see cref="HeaderHeight"/> once expanded, its contained variant, one that grows downward where the bar stands, and a
/// dropdown <see cref="DropdownGap"/> under the bar. Ours: the results' content inset and the field's trailing inset,
/// which the reference leaves to the caller's content and to the adornment's own padding.
/// </para>
/// <para>
/// No search surface casts a shadow or takes a tonal overlay. Source: SearchBar.kt, SearchBarDefaults.ShadowElevation and
/// TonalElevation, both ElevationTokens.Level0.
/// </para>
/// </remarks>
public static class MaterialSearchBarDefaults
{
    /// <summary>The field's height while a search is closed, from SearchBarTokens.ContainerHeight.</summary>
    public const float InputFieldHeight = 56;

    /// <summary>
    /// The height of a full-screen search's field row once expanded, SearchViewTokens.FullScreenHeaderContainerHeight: the
    /// field plus <see cref="VerticalPadding"/> above and below it, which is how SearchBar.kt's FullScreenSearchBarLayout
    /// arrives at it. A docked search's field stays <see cref="InputFieldHeight"/>.
    /// </summary>
    public const float HeaderHeight = 72;

    /// <summary>
    /// The padding above and below the field once a full-screen search is expanded, from SearchBar.kt's
    /// SearchBarVerticalPadding. A contained one keeps it below the field and <see cref="ContainedVerticalPadding"/> above.
    /// </summary>
    public const float VerticalPadding = 8;

    /// <summary>
    /// The padding above the field of a contained full-screen search, from SearchBar.kt's AppBarWithSearchVerticalPadding.
    /// </summary>
    public const float ContainedVerticalPadding = 4;

    /// <summary>
    /// The padding beside the field of a contained full-screen search, from SearchBar.kt's
    /// FullScreenExpandedHorizontalPadding.
    /// </summary>
    public const float FullScreenContainedHorizontalPadding = 8;

    /// <summary>
    /// The offset of the leading icon's slot, from SearchBar.kt's SearchBarIconOffsetX: a 24 dp glyph centred in a 48 dp
    /// slot starts 12 dp in, and the 4 dp offset puts its edge on the field's 16 dp content padding.
    /// </summary>
    public const float IconOffset = 4;

    /// <summary>The leading icon's slot width, the 48 dp target an icon button has.</summary>
    public const float IconSlot = 48;

    /// <summary>
    /// The narrowest a search bar is, from SearchBar.kt's SearchBarMinWidth, and so the width of one nobody sizes.
    /// </summary>
    public const float MinWidth = 360;

    /// <summary>
    /// The widest a search bar gets in a search app bar, from SearchBar.kt's SearchBarMaxWidth, which
    /// AppBarWithSearchImpl applies with <c>widthIn</c>. Elsewhere a bar here does not widen with its text; one given a
    /// width takes it, as in the reference.
    /// </summary>
    public const float MaxWidth = 720;

    /// <summary>
    /// The shortest an expanded docked search is, field included, from SearchBar.kt's DockedExpandedTableMinHeight: it is
    /// the surface's minimum height in DockedSearchBarLayoutImpl, held under the maximum.
    /// </summary>
    public const float ResultsMinHeight = 240;

    /// <summary>
    /// The share of the window an expanded docked search may take, field included, from
    /// DockedExpandedTableMaxHeightScreenRatio.
    /// </summary>
    public const float DockedResultsMaxRatio = 2f / 3f;

    /// <summary>
    /// The share of the window a bar and its dropdown may take together, from
    /// DockedExpandedWithGapTableMaxHeightScreenRatio.
    /// </summary>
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

    /// <summary>
    /// Ours: the room a search field keeps from its trailing edge, where its clear button sits. The reference lays the
    /// field out without it, letting the adornment's own padding do the work.
    /// </summary>
    public const float FieldTrailingInset = 8;

    /// <summary>
    /// The content padding the reference's search field has, from TextFieldDefaults.contentPaddingWithoutLabel: 16 dp. It
    /// is where the leading glyph's edge sits; the text itself starts after the leading slot, see <see cref="FlatPadding"/>.
    /// </summary>
    public const float ContentPadding = 16;

    /// <summary>
    /// The insets a flat search field sits with: none at the start and <see cref="FieldTrailingInset"/> at the end. One
    /// value, so a field is inset alike in a bar, in an app bar and grown over the window.
    /// </summary>
    /// <remarks>
    /// Source: TextFieldImpl.kt, the decoration box's padding beside a leading icon: the 16 dp content padding less
    /// HorizontalIconPadding (12), so the text starts 4 dp after the 48 dp icon, 52 dp from the field's edge. The slot is
    /// placed <see cref="IconOffset"/> in (SearchBar.kt, SearchBarIconOffsetX), which is those 4 dp, so the field adds none.
    /// </remarks>
    public static readonly Insets FlatPadding = new(0, 0, FieldTrailingInset, 0);

    /// <summary>The search surface's role, from SearchBarTokens.ContainerColor.</summary>
    public static readonly ColorToken ContainerColor = MaterialColors.SurfaceContainerHigh;

    /// <summary>The search bar over scrolled content, from SearchBar.kt, SearchBarDefaults.appBarWithSearchColors.</summary>
    public static readonly ColorToken ScrolledContainerColor = MaterialColors.SurfaceContainerHighest;

    /// <summary>
    /// The surface behind a contained full-screen search, from SearchBarDefaults.fullScreenContainedSearchBarColor. Its
    /// field keeps <see cref="ContainerColor"/> (collapsedContainedSearchBarColor).
    /// </summary>
    public static readonly ColorToken FullScreenContainedColor = MaterialColors.SurfaceContainerLow;

    /// <summary>The leading glyph's colour, from SearchBarTokens.LeadingIconColor.</summary>
    public static readonly ColorToken LeadingIconColor = MaterialColors.OnSurface;

    /// <summary>The line between a search's field and its results, from SearchViewTokens.DividerColor.</summary>
    public static readonly ColorToken DividerColor = MaterialColors.Outline;

    /// <summary>The text a search shows, from SearchBarTokens.InputTextColor.</summary>
    public static readonly ColorToken InputTextColor = MaterialColors.OnSurface;
}
