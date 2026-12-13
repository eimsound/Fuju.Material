using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

/// <summary>The shape family: the thirty-five polygons, morphing between two of them, and surfaces drawn as one.</summary>
sealed partial class ShapesPage : Component
{
    [State] private partial double MorphProgress { get; set; } = .5;
    [State] private partial bool Animate { get; set; } = true;

    private static readonly (string Name, MaterialPolygon Shape)[] All =
    [
        ("Circle", MaterialShapes.Circle), ("Square", MaterialShapes.Square), ("Slanted", MaterialShapes.Slanted),
        ("Arch", MaterialShapes.Arch), ("Fan", MaterialShapes.Fan), ("Arrow", MaterialShapes.Arrow),
        ("SemiCircle", MaterialShapes.SemiCircle), ("Oval", MaterialShapes.Oval), ("Pill", MaterialShapes.Pill),
        ("Triangle", MaterialShapes.Triangle), ("Diamond", MaterialShapes.Diamond), ("ClamShell", MaterialShapes.ClamShell),
        ("Pentagon", MaterialShapes.Pentagon), ("Gem", MaterialShapes.Gem), ("Sunny", MaterialShapes.Sunny),
        ("VerySunny", MaterialShapes.VerySunny), ("Cookie4Sided", MaterialShapes.Cookie4Sided),
        ("Cookie6Sided", MaterialShapes.Cookie6Sided), ("Cookie7Sided", MaterialShapes.Cookie7Sided),
        ("Cookie9Sided", MaterialShapes.Cookie9Sided), ("Cookie12Sided", MaterialShapes.Cookie12Sided),
        ("Ghostish", MaterialShapes.Ghostish), ("Clover4Leaf", MaterialShapes.Clover4Leaf),
        ("Clover8Leaf", MaterialShapes.Clover8Leaf), ("Burst", MaterialShapes.Burst),
        ("SoftBurst", MaterialShapes.SoftBurst), ("Boom", MaterialShapes.Boom), ("SoftBoom", MaterialShapes.SoftBoom),
        ("Flower", MaterialShapes.Flower), ("Puffy", MaterialShapes.Puffy), ("PuffyDiamond", MaterialShapes.PuffyDiamond),
        ("PixelCircle", MaterialShapes.PixelCircle), ("PixelTriangle", MaterialShapes.PixelTriangle),
        ("Bun", MaterialShapes.Bun), ("Heart", MaterialShapes.Heart),
    ];

    protected override Node Build() => Sections(
        Example("The family",
            Column(
                Text("Thirty-five rounded polygons, each normalised into its own box so one shape draws at any size.")
                    .Wrap().Foreground(MaterialColors.OnSurfaceVariant),
                Column(All.Chunk(7).Select(row => Row(row.Select(Tile).ToArray()).Gap(12)).ToArray()).Gap(12))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Morphing",
            Column(
                Text("Two shapes morphed into each other: their corners are paired by where they sit, both outlines are cut "
                    + "wherever the other needs a partner, and the paired curves are interpolated.").Wrap()
                    .Foreground(MaterialColors.OnSurfaceVariant),
                Row(MorphFrame(MaterialShapes.Pentagon, MaterialShapes.Heart, () => (float)MorphProgress),
                        MorphFrame(MaterialShapes.Circle, MaterialShapes.Sunny, () => (float)MorphProgress),
                        MorphFrame(MaterialShapes.Cookie9Sided, MaterialShapes.Clover8Leaf, () => (float)MorphProgress))
                    .Gap(16),
                Row(
                        MaterialUI.FilledTonalToggleButton("Animate", () => Animate, value => Animate = value),
                        Text(() => Animate ? "Pentagon, circle and nine-sided cookie, each half way."
                            : $"{MorphProgress:P0} of the way.").Wrap().Grow())
                    .Gap(12).AlignItems(Align.Center))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("A surface drawn as a shape",
            Column(
                Text("A surface, a card and a sheet take a polygon instead of a corner radius: the fill, the border and the "
                    + "elevation follow the outline, and the content is clipped to it.").Wrap()
                    .Foreground(MaterialColors.OnSurfaceVariant),
                Row(
                        MaterialUI.Surface(
                                Column(Text("Heart").TextStyle(MaterialTypography.LabelLarge)).Gap(4)
                                    .AlignItems(Align.Center).Justify(Justify.Center))
                            .Width(120).Height(120).Fill(MaterialColors.PrimaryContainer)
                            .Shape(MaterialShapes.Heart),
                        MaterialUI.Surface(
                                Column(Text("Cookie").TextStyle(MaterialTypography.LabelLarge)).Gap(4)
                                    .AlignItems(Align.Center).Justify(Justify.Center))
                            .Width(120).Height(120).Fill(MaterialColors.SecondaryContainer)
                            .Shape(MaterialShapes.Cookie9Sided),
                        MaterialUI.Surface(
                                Column(Text("Pill").TextStyle(MaterialTypography.LabelLarge)).Gap(4)
                                    .AlignItems(Align.Center).Justify(Justify.Center))
                            .Width(160).Height(90).Fill(MaterialColors.TertiaryContainer)
                            .Shape(MaterialShapes.Pill).Border(2, MaterialColors.Outline))
                    .Gap(16).AlignItems(Align.Center))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Clipping to a shape",
            Column(
                Text("Any node can be clipped to a polygon with .Clip(shape.ToShape()): its drawing, its children and where it "
                    + "takes the pointer. A clickable surface keeps its ripple and focus indication inside its shape.").Wrap()
                    .Foreground(MaterialColors.OnSurfaceVariant),
                Row(
                        Stripes().Clip(MaterialShapes.Cookie12Sided.ToShape()),
                        Stripes().Clip(MaterialShapes.Arch.ToShape()),
                        MaterialUI.ClickableSurface(
                            MaterialUI.Surface(Stack(Text("Press").TextStyle(MaterialTypography.LabelLarge)).AlignItems(Align.Center))
                                .Width(120).Height(120).Fill(MaterialColors.PrimaryContainer).Shape(MaterialShapes.Sunny),
                            static () => { }, "Press"))
                    .Gap(16).AlignItems(Align.Center))
                .Gap(12).AlignItems(Align.Stretch)));

    /// <summary>Bands of the accent roles, which show where a clip cuts them.</summary>
    private static Node Stripes() => Column(
            Stack().Background(MaterialColors.Primary).Grow(),
            Stack().Background(MaterialColors.Secondary).Grow(),
            Stack().Background(MaterialColors.Tertiary).Grow(),
            Stack().Background(MaterialColors.PrimaryContainer).Grow())
        .AlignItems(Align.Stretch).Width(120).Height(120);

    private static Node Tile((string Name, MaterialPolygon Shape) item) => Column(
            Canvas(context =>
                {
                    PathBuilder path = context.NewPath();
                    item.Shape.AddTo(path, new Rect(0, 0, context.Size.Width, context.Size.Height));
                    context.FillPath(path, context.Resolve(MaterialColors.Primary));
                })
                .Width(88).Height(88),
            Text(item.Name).TextStyle(MaterialTypography.LabelSmall).Wrap())
        .Width(96).Gap(6).AlignItems(Align.Center);

    private static Node MorphFrame(MaterialPolygon from, MaterialPolygon to, Func<float> progress) =>
        Canvas(context =>
            {
                PathBuilder path = context.NewPath();
                var morph = new MaterialPolygonMorph(from, to);
                morph.AddTo(path, progress(), new Rect(0, 0, context.Size.Width, context.Size.Height));
                context.FillPath(path, context.Resolve(MaterialColors.Primary));
            })
            .Width(140).Height(140);
}
