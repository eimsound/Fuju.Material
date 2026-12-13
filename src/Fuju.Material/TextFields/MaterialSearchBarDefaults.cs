
using Fuju.Theming;
namespace Fuju.Material;

/// <summary>
/// The measurements, shapes and colours a search bar uses, named as the reference names them in
/// <c>SearchBarDefaults</c> and its tokens.
/// </summary>
/// <remarks>
/// The two shapes the reference draws are both here: the search view a bar grows into, whose header is
/// <see cref="HeaderHeight"/> once open and <see cref="InputFieldHeight"/> while it is closed, and the table that hangs
/// below a docked bar, <see cref="DropdownGap"/> away from it. Ours: the results' content inset and the field's trailing
/// inset, which the reference leaves to the adornment's own padding.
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

    /// <summary>The narrowest a search bar is, from SearchBar.kt's SearchBarMinWidth.</summary>
    public const float MinWidth = 360;

    /// <summary>The widest a search bar is, from SearchBar.kt's SearchBarMaxWidth.</summary>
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

    /// <summary>The line between a search's field and its results, from SearchViewTokens.DividerColor.</summary>
    public static readonly ColorToken DividerColor = MaterialColors.Outline;

    /// <summary>The text a search shows, from SearchBarTokens.InputTextColor.</summary>
    public static readonly ColorToken InputTextColor = MaterialColors.OnSurface;
}
