using Fuju;
using Fuju.Material;
using Fuju.Theming;
using static Fuju.UI;
using static MaterialGallery.Examples;
using Icons = Fuju.MaterialIcons.Outlined;

namespace MaterialGallery;

/// <summary>The design foundations the components draw with: colour roles, the shared interaction indication, the type scale and the icon set.</summary>
sealed partial class FoundationsPage : Component
{
    private static readonly (string Name, ColorToken Fill)[] Roles =
    [
        ("Primary", MaterialColors.Primary),
        ("Primary container", MaterialColors.PrimaryContainer),
        ("Secondary", MaterialColors.Secondary),
        ("Secondary container", MaterialColors.SecondaryContainer),
        ("Tertiary", MaterialColors.Tertiary),
        ("Tertiary container", MaterialColors.TertiaryContainer),
        ("Error", MaterialColors.Error),
        ("Error container", MaterialColors.ErrorContainer),
        ("Surface", MaterialColors.Surface),
        ("Surface variant", MaterialColors.SurfaceVariant),
        ("Surface container high", MaterialColors.SurfaceContainerHigh),
        ("Inverse surface", MaterialColors.InverseSurface),
    ];

    private static readonly (string Name, TextStyleToken Style)[] Type =
    [
        ("Display large", MaterialTypography.DisplayLarge),
        ("Display medium", MaterialTypography.DisplayMedium),
        ("Display small", MaterialTypography.DisplaySmall),
        ("Headline large", MaterialTypography.HeadlineLarge),
        ("Headline medium", MaterialTypography.HeadlineMedium),
        ("Headline small", MaterialTypography.HeadlineSmall),
        ("Title large", MaterialTypography.TitleLarge),
        ("Title medium", MaterialTypography.TitleMedium),
        ("Title small", MaterialTypography.TitleSmall),
        ("Body large", MaterialTypography.BodyLarge),
        ("Body medium", MaterialTypography.BodyMedium),
        ("Body small", MaterialTypography.BodySmall),
        ("Label large", MaterialTypography.LabelLarge),
        ("Label medium", MaterialTypography.LabelMedium),
        ("Label small", MaterialTypography.LabelSmall),
    ];

    private static readonly (string Name, VectorPath Icon)[] Glyphs =
    [
        ("Home", Icons.Home), ("Search", Icons.Search), ("Settings", Icons.Settings),
        ("Favorite", Icons.Favorite), ("Add", Icons.Add), ("Delete", Icons.Delete),
        ("Edit", Icons.Edit), ("Check", Icons.Check), ("Close", Icons.Close),
        ("Menu", Icons.Menu), ("Star", Icons.Star), ("Info", Icons.Info),
        ("Warning", Icons.Warning), ("Notifications", Icons.Notifications), ("Person", Icons.Person),
        ("Calendar", Icons.CalendarToday), ("Schedule", Icons.Schedule), ("Camera", Icons.PhotoCamera),
        ("Play", Icons.PlayArrow), ("Forward", Icons.ArrowForward), ("Expand", Icons.ExpandMore),
        ("More", Icons.MoreVert), ("Done", Icons.CheckCircle), ("Error", Icons.Error),
        ("Lock", Icons.Lock), ("Show", Icons.Visibility), ("Dark", Icons.DarkMode),
    ];

    protected override Node Build() => Sections(
        Example("Colour roles",
            Wrap(ColourCards()).Gap(12, 12),
            "Every role carries the content colour it pairs with. The page's theme is dynamic, so these change with the "
                + "system accent; the same roles resolve to the baseline palette when dynamic colour is off."),

        Example("Interaction",
            Row(BoundedRipple(), UnboundedRipple()).Gap(40).AlignItems(Align.Center),
            "The shared indication: a hover or focus layer and a press ripple in the content colour, over the surface. "
                + "The first is bounded: its ripple starts where the pointer went down and is clipped to the shape. The "
                + "second is unbounded with a 20 px radius, as a checkbox's is: it starts at the centre and is drawn "
                + "past the 24 px icon it wraps."),

        Example("Type scale",
            Column(Type.Select(type => Row(
                    Text(type.Name).TextStyle(MaterialTypography.LabelMedium)
                        .Color(MaterialColors.OnSurfaceVariant).Width(150),
                    Text("Aa").TextStyle(type.Style))
                .Gap(16).AlignItems(Align.Start)).ToArray()).Gap(10),
            "The five families, from display to label. Size, line height and weight are Material's; Fuju keeps the "
                + "layout metrics and leaves tracking to the caller."),

        Example("Icons",
            Wrap(Glyphs.Select(glyph => IconTile(glyph.Name, glyph.Icon)).ToArray()).Gap(10, 10),
            "Material Symbols are 24 px vector paths; every control that takes an icon accepts one of these."));

    private static Node BoundedRipple() =>
        new MaterialRipple(MaterialColors.OnSecondaryContainer, MaterialCorners.Medium)
            .Wrap(Stack(Text("Bounded").TextStyle(MaterialTypography.LabelLarge)).Padding(new Insets(32, 20)))
            .Background(MaterialColors.SecondaryContainer)
            .Foreground(MaterialColors.OnSecondaryContainer)
            .CornerRadius(MaterialCorners.Medium)
            .Clickable(static () => { });

    private static Node UnboundedRipple() =>
        Stack(new MaterialRipple(MaterialColors.Primary) { Bounded = false, Radius = 20 }
                .Wrap(Icon(Icons.Star).Width(24).Height(24))
                .Foreground(MaterialColors.Primary)
                .Clickable(static () => { })
                .AccessibleName("Unbounded ripple"))
            .Width(48).Height(48).AlignItems(Align.Center);

    internal static Node[] ColourCards() => Roles.Select(role => Pair(role.Name, role.Fill)).ToArray();

    private static Node Pair(string name, ColorToken fill) =>
        MaterialUI.Surface(
                Column(
                        Text("Aa").TextStyle(MaterialTypography.HeadlineSmall),
                        Text(name).TextStyle(MaterialTypography.LabelSmall).Wrap())
                    .Gap(6).Padding(14).AlignItems(Align.Start))
            .Fill(fill).Border(1, MaterialColors.OutlineVariant).Corner(MaterialCorners.Large).Width(168).Height(108);

    private static Node IconTile(string name, VectorPath icon) =>
        Column(
                MaterialUI.Surface(Stack(Icon(icon).Width(24).Height(24)).AlignItems(Align.Center))
                    .Width(56).Height(56).Fill(MaterialColors.SurfaceContainerHigh).Corner(MaterialCorners.Medium),
                Text(name).TextStyle(MaterialTypography.LabelSmall).Color(MaterialColors.OnSurfaceVariant))
            .Gap(6).AlignItems(Align.Center).Width(72);
}
