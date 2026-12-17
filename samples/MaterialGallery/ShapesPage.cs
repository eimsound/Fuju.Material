using Fuju;
using Fuju.Animation;
using Fuju.Material;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

/// <summary>The shape family: the thirty-five polygons, morphing between two of them, and surfaces drawn as one.</summary>
sealed partial class ShapesPage : Component
{
    private readonly Animated<float> _morph = Animated.Create(.5f);
    private float Progress => Math.Clamp(_morph.Value, 0, 1);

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
                Wrap(All.Select(Tile).ToArray()).Gap(12, 12).TestId("shape-family"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Morphing",
            Column(
                Text("Move the slider or animate the three pairs. A pentagon becomes a heart, a circle becomes a sun, "
                    + "and a cookie becomes a clover.").Wrap().Foreground(MaterialColors.OnSurfaceVariant),
                Wrap(MorphFrame(MaterialShapes.Pentagon, MaterialShapes.Heart),
                        MorphFrame(MaterialShapes.Circle, MaterialShapes.Sunny),
                        MorphFrame(MaterialShapes.Cookie9Sided, MaterialShapes.Clover8Leaf))
                    .Gap(16, 16).TestId("morph-shapes"),
                Row(
                        MaterialUI.FilledTonalButton("Animate", Animate).TestId("morph-animate"),
                        MaterialUI.Slider(() => Progress, value => _morph.SnapTo((float)value), name: "Shape progress")
                            .Grow().TestId("morph-slider"),
                        Text(() => $"{Progress:P0}").TextStyle(MaterialTypography.LabelLarge).Width(52)
                            .TestId("morph-value"))
                    .Gap(12).AlignItems(Align.Center))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("A surface drawn as a shape",
            Column(
                Text("A surface, a card and a sheet take a polygon instead of a corner radius: the fill, the border and the "
                    + "elevation follow the outline, and the content is clipped to it.").Wrap()
                    .Foreground(MaterialColors.OnSurfaceVariant),
                Wrap(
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
                    .Gap(16, 16).AlignItems(Align.Center))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Clipping to a shape",
            Column(
                Text("Any node can be clipped to a polygon with .Clip(shape.ToShape()): its drawing, its children and where it "
                    + "takes the pointer. A clickable surface keeps its ripple and focus indication inside its shape.").Wrap()
                    .Foreground(MaterialColors.OnSurfaceVariant),
                Wrap(
                        Stripes().Clip(MaterialShapes.Cookie12Sided.ToShape()),
                        Stripes().Clip(MaterialShapes.Arch.ToShape()),
                        MaterialUI.ClickableSurface(
                            MaterialUI.Surface(Stack(Text("Press").TextStyle(MaterialTypography.LabelLarge)).AlignItems(Align.Center))
                                .Width(120).Height(120).Fill(MaterialColors.PrimaryContainer).Shape(MaterialShapes.Sunny),
                            static () => { }, "Press"))
                    .Gap(16, 16).AlignItems(Align.Center))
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
                    var path = context.NewPath();
                    item.Shape.AddTo(path, new Rect(0, 0, context.Size.Width, context.Size.Height));
                    context.FillPath(path, context.Resolve(MaterialColors.Primary));
                })
                .Width(88).Height(88),
            Text(item.Name).TextStyle(MaterialTypography.LabelSmall).Wrap())
        .Width(96).Gap(6).AlignItems(Align.Center);

    private Node MorphFrame(MaterialPolygon from, MaterialPolygon to)
    {
        // Ours: pair the outlines once. Only the interpolation changes while the slider moves.
        var morph = new MaterialPolygonMorph(from, to);
        return Canvas(context =>
            {
                var path = context.NewPath();
                morph.AddTo(path, Progress, new Rect(0, 0, context.Size.Width, context.Size.Height));
                context.FillPath(path, context.Resolve(MaterialColors.Primary));
            })
            .Width(140).Height(140);
    }

    private void Animate()
    {
        // Ours: a second press reverses the morph, even in flight. Let the spatial spring settle
        // at one end so the user can inspect the resulting outlines.
        float end = _morph.Target > .5f ? 0 : 1;
        if (WindowHost?.Clock.ReducesMotion != false)
            _morph.SnapTo(end);
        else
            _ = _morph.AnimateTo(end, MaterialMotion.SpatialSlow);
    }

    protected override void OnUnmount()
    {
        _morph.Stop();
        base.OnUnmount();
    }
}
