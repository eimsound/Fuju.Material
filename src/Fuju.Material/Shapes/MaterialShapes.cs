// Source: androidx.compose.material3 1.5.0 MaterialShapes.kt, Copyright 2024 The Android Open Source Project, Apache
// License 2.0, pinned at AndroidX 919e948eaa351c590e7e6fc89d4014fad7a6e78c. Every point, radius and smoothing below is
// that file's; the corner and repeat math it builds on is androidx.graphics:graphics-shapes 1.0.1, ported in
// MaterialPolygon.

namespace Fuju.Material;

/// <summary>
/// The Material 3 Expressive shape family: the thirty-five polygons <c>MaterialShapes</c> offers, from circles and polygons
/// to cookies, bursts, clovers and a heart, each normalised into the unit square as the reference normalises them.
/// </summary>
/// <remarks>
/// A shape is drawn into a box by adding its outline to a path and filling it, and the loading indicator draws its sequence
/// from this family.
/// </remarks>
public static class MaterialShapes
{
    // Source: MaterialShapes.kt, customPolygon: `centerX = center.x, centerY = center.y` with the default
    // Offset(0.5f, 0.5f), which is also the point its sectors repeat around.
    private static readonly Point CustomCenter = new(.5f, .5f);

    private static MaterialPolygon? _circle;

    /// <summary>A circle through ten points.</summary>
    public static MaterialPolygon Circle => _circle ??= MaterialPolygon.Circle(10).Normalized();

    private static MaterialPolygon? _square;

    /// <summary>A rounded square.</summary>
    public static MaterialPolygon Square => _square ??= MaterialPolygon.Rectangle(1f, 1f, MaterialCornerRounding.Arc(.3f)).Normalized();

    private static MaterialPolygon? _slanted;

    /// <summary>A slanted square.</summary>
    public static MaterialPolygon Slanted => _slanted ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.926f, .970f), MaterialCornerRounding.Smoothed(.189f, .811f)), (new Point(-.021f, .967f), MaterialCornerRounding.Smoothed(.187f, .057f))], repetitions: 2, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _arch;

    /// <summary>An arch.</summary>
    public static MaterialPolygon Arch => _arch ??= MaterialPolygon.Regular(4, [MaterialCornerRounding.Arc(1f), MaterialCornerRounding.Arc(1f), MaterialCornerRounding.Arc(.2f), MaterialCornerRounding.Arc(.2f)]).Rotated(-135).Normalized();

    private static MaterialPolygon? _fan;

    /// <summary>A fan.</summary>
    public static MaterialPolygon Fan => _fan ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(1.004f, 1.000f), MaterialCornerRounding.Smoothed(.148f, .417f)), (new Point(.000f, 1.000f), MaterialCornerRounding.Arc(.151f)), (new Point(.000f, -.003f), MaterialCornerRounding.Arc(.148f)), (new Point(.978f, .020f), MaterialCornerRounding.Arc(.803f))], repetitions: 1, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _arrow;

    /// <summary>An arrow.</summary>
    public static MaterialPolygon Arrow => _arrow ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, .892f), MaterialCornerRounding.Arc(.313f)), (new Point(-.216f, 1.050f), MaterialCornerRounding.Arc(.207f)), (new Point(.499f, -.160f), MaterialCornerRounding.Smoothed(.215f, 1.000f)), (new Point(1.225f, 1.060f), MaterialCornerRounding.Arc(.211f))], repetitions: 1, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _semiCircle;

    /// <summary>A semi-circle.</summary>
    public static MaterialPolygon SemiCircle => _semiCircle ??= MaterialPolygon.Rectangle(1.6f, 1f, [MaterialCornerRounding.Arc(.2f), MaterialCornerRounding.Arc(.2f), MaterialCornerRounding.Arc(1f), MaterialCornerRounding.Arc(1f)]).Normalized();

    private static MaterialPolygon? _oval;

    /// <summary>An oval.</summary>
    public static MaterialPolygon Oval => _oval ??= MaterialPolygon.Circle().Scaled(1f, .64f).Rotated(-45).Normalized();

    private static MaterialPolygon? _pill;

    /// <summary>A pill.</summary>
    public static MaterialPolygon Pill => _pill ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.961f, .039f), MaterialCornerRounding.Arc(.426f)), (new Point(1.001f, .428f), MaterialCornerRounding.Unrounded), (new Point(1.000f, .609f), MaterialCornerRounding.Arc(1.000f))], repetitions: 2, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _triangle;

    /// <summary>A rounded triangle.</summary>
    public static MaterialPolygon Triangle => _triangle ??= MaterialPolygon.Regular(3, MaterialCornerRounding.Arc(.2f)).Rotated(-90).Normalized();

    private static MaterialPolygon? _diamond;

    /// <summary>A diamond.</summary>
    public static MaterialPolygon Diamond => _diamond ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, 1.096f), MaterialCornerRounding.Smoothed(.151f, .524f)), (new Point(.040f, .500f), MaterialCornerRounding.Arc(.159f))], repetitions: 2, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _clamShell;

    /// <summary>A clam shell.</summary>
    public static MaterialPolygon ClamShell => _clamShell ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.171f, .841f), MaterialCornerRounding.Arc(.159f)), (new Point(-.020f, .500f), MaterialCornerRounding.Arc(.140f)), (new Point(.170f, .159f), MaterialCornerRounding.Arc(.159f))], repetitions: 2, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _pentagon;

    /// <summary>A pentagon.</summary>
    public static MaterialPolygon Pentagon => _pentagon ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, -.009f), MaterialCornerRounding.Arc(.172f)), (new Point(1.030f, .365f), MaterialCornerRounding.Arc(.164f)), (new Point(.828f, .970f), MaterialCornerRounding.Arc(.169f))], repetitions: 1, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _gem;

    /// <summary>A gem.</summary>
    public static MaterialPolygon Gem => _gem ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.499f, 1.023f), MaterialCornerRounding.Smoothed(.241f, .778f)), (new Point(-.005f, .792f), MaterialCornerRounding.Arc(.208f)), (new Point(.073f, .258f), MaterialCornerRounding.Arc(.228f)), (new Point(.433f, -.000f), MaterialCornerRounding.Arc(.491f))], repetitions: 1, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _sunny;

    /// <summary>A sunny star.</summary>
    public static MaterialPolygon Sunny => _sunny ??= MaterialPolygon.Star(8, .8f, MaterialCornerRounding.Arc(.15f)).Normalized();

    private static MaterialPolygon? _verySunny;

    /// <summary>A very sunny star.</summary>
    public static MaterialPolygon VerySunny => _verySunny ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, 1.080f), MaterialCornerRounding.Arc(.085f)), (new Point(.358f, .843f), MaterialCornerRounding.Arc(.085f))], repetitions: 8, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _cookie4Sided;

    /// <summary>A four-sided cookie.</summary>
    public static MaterialPolygon Cookie4Sided => _cookie4Sided ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(1.237f, 1.236f), MaterialCornerRounding.Arc(.258f)), (new Point(.500f, .918f), MaterialCornerRounding.Arc(.233f))], repetitions: 4, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _cookie6Sided;

    /// <summary>A six-sided cookie.</summary>
    public static MaterialPolygon Cookie6Sided => _cookie6Sided ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.723f, .884f), MaterialCornerRounding.Arc(.394f)), (new Point(.500f, 1.099f), MaterialCornerRounding.Arc(.398f))], repetitions: 6, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _cookie7Sided;

    /// <summary>A seven-sided cookie.</summary>
    public static MaterialPolygon Cookie7Sided => _cookie7Sided ??= MaterialPolygon.Star(7, .75f, MaterialCornerRounding.Arc(.5f)).Rotated(-90).Normalized();

    private static MaterialPolygon? _cookie9Sided;

    /// <summary>A nine-sided cookie.</summary>
    public static MaterialPolygon Cookie9Sided => _cookie9Sided ??= MaterialPolygon.Star(9, .8f, MaterialCornerRounding.Arc(.5f)).Rotated(-90).Normalized();

    private static MaterialPolygon? _cookie12Sided;

    /// <summary>A twelve-sided cookie.</summary>
    public static MaterialPolygon Cookie12Sided => _cookie12Sided ??= MaterialPolygon.Star(12, .8f, MaterialCornerRounding.Arc(.5f)).Rotated(-90).Normalized();

    private static MaterialPolygon? _ghostish;

    /// <summary>A ghost-like shape.</summary>
    public static MaterialPolygon Ghostish => _ghostish ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, .000f), MaterialCornerRounding.Arc(1.000f)), (new Point(1.000f, .000f), MaterialCornerRounding.Arc(1.000f)), (new Point(1.000f, 1.140f), MaterialCornerRounding.Smoothed(.254f, .106f)), (new Point(.575f, .906f), MaterialCornerRounding.Arc(.253f))], repetitions: 1, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _clover4Leaf;

    /// <summary>A four-leaf clover.</summary>
    public static MaterialPolygon Clover4Leaf => _clover4Leaf ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, .074f), MaterialCornerRounding.Unrounded), (new Point(.725f, -.099f), MaterialCornerRounding.Arc(.476f))], repetitions: 4, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _clover8Leaf;

    /// <summary>An eight-leaf clover.</summary>
    public static MaterialPolygon Clover8Leaf => _clover8Leaf ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, .036f), MaterialCornerRounding.Unrounded), (new Point(.758f, -.101f), MaterialCornerRounding.Arc(.209f))], repetitions: 8, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _burst;

    /// <summary>A burst.</summary>
    public static MaterialPolygon Burst => _burst ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, -.006f), MaterialCornerRounding.Arc(.006f)), (new Point(.592f, .158f), MaterialCornerRounding.Arc(.006f))], repetitions: 12, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _softBurst;

    /// <summary>A soft burst.</summary>
    public static MaterialPolygon SoftBurst => _softBurst ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.193f, .277f), MaterialCornerRounding.Arc(.053f)), (new Point(.176f, .055f), MaterialCornerRounding.Arc(.053f))], repetitions: 10, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _boom;

    /// <summary>A boom.</summary>
    public static MaterialPolygon Boom => _boom ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.457f, .296f), MaterialCornerRounding.Arc(.007f)), (new Point(.500f, -.051f), MaterialCornerRounding.Arc(.007f))], repetitions: 15, mirrored: false), CustomCenter).Normalized();

    private static MaterialPolygon? _softBoom;

    /// <summary>A soft boom.</summary>
    public static MaterialPolygon SoftBoom => _softBoom ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.733f, .454f), MaterialCornerRounding.Unrounded), (new Point(.839f, .437f), MaterialCornerRounding.Arc(.532f)), (new Point(.949f, .449f), MaterialCornerRounding.Smoothed(.439f, 1.000f)), (new Point(.998f, .478f), MaterialCornerRounding.Arc(.174f))], repetitions: 16, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _flower;

    /// <summary>A flower.</summary>
    public static MaterialPolygon Flower => _flower ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.370f, .187f), MaterialCornerRounding.Unrounded), (new Point(.416f, .049f), MaterialCornerRounding.Arc(.381f)), (new Point(.479f, .001f), MaterialCornerRounding.Arc(.095f))], repetitions: 8, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _puffy;

    /// <summary>A puffy shape.</summary>
    public static MaterialPolygon Puffy => _puffy ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, .053f), MaterialCornerRounding.Unrounded), (new Point(.545f, -.040f), MaterialCornerRounding.Arc(.405f)), (new Point(.670f, -.035f), MaterialCornerRounding.Arc(.426f)), (new Point(.717f, .066f), MaterialCornerRounding.Arc(.574f)), (new Point(.722f, .128f), MaterialCornerRounding.Unrounded), (new Point(.777f, .002f), MaterialCornerRounding.Arc(.360f)), (new Point(.914f, .149f), MaterialCornerRounding.Arc(.660f)), (new Point(.926f, .289f), MaterialCornerRounding.Arc(.660f)), (new Point(.881f, .346f), MaterialCornerRounding.Unrounded), (new Point(.940f, .344f), MaterialCornerRounding.Arc(.126f)), (new Point(1.003f, .437f), MaterialCornerRounding.Arc(.255f))], repetitions: 2, mirrored: true), CustomCenter).Scaled(1f, .742f).Normalized();

    private static MaterialPolygon? _puffyDiamond;

    /// <summary>A puffy diamond.</summary>
    public static MaterialPolygon PuffyDiamond => _puffyDiamond ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.870f, .130f), MaterialCornerRounding.Arc(.146f)), (new Point(.818f, .357f), MaterialCornerRounding.Unrounded), (new Point(1.000f, .332f), MaterialCornerRounding.Arc(.853f))], repetitions: 4, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _pixelCircle;

    /// <summary>A pixel circle.</summary>
    public static MaterialPolygon PixelCircle => _pixelCircle ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, .000f), MaterialCornerRounding.Unrounded), (new Point(.704f, .000f), MaterialCornerRounding.Unrounded), (new Point(.704f, .065f), MaterialCornerRounding.Unrounded), (new Point(.843f, .065f), MaterialCornerRounding.Unrounded), (new Point(.843f, .148f), MaterialCornerRounding.Unrounded), (new Point(.926f, .148f), MaterialCornerRounding.Unrounded), (new Point(.926f, .296f), MaterialCornerRounding.Unrounded), (new Point(1.000f, .296f), MaterialCornerRounding.Unrounded)], repetitions: 2, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _pixelTriangle;

    /// <summary>A pixel triangle.</summary>
    public static MaterialPolygon PixelTriangle => _pixelTriangle ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.110f, .500f), MaterialCornerRounding.Unrounded), (new Point(.113f, .000f), MaterialCornerRounding.Unrounded), (new Point(.287f, .000f), MaterialCornerRounding.Unrounded), (new Point(.287f, .087f), MaterialCornerRounding.Unrounded), (new Point(.421f, .087f), MaterialCornerRounding.Unrounded), (new Point(.421f, .170f), MaterialCornerRounding.Unrounded), (new Point(.560f, .170f), MaterialCornerRounding.Unrounded), (new Point(.560f, .265f), MaterialCornerRounding.Unrounded), (new Point(.674f, .265f), MaterialCornerRounding.Unrounded), (new Point(.675f, .344f), MaterialCornerRounding.Unrounded), (new Point(.789f, .344f), MaterialCornerRounding.Unrounded), (new Point(.789f, .439f), MaterialCornerRounding.Unrounded), (new Point(.888f, .439f), MaterialCornerRounding.Unrounded)], repetitions: 1, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _bun;

    /// <summary>A bun.</summary>
    public static MaterialPolygon Bun => _bun ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.796f, .500f), MaterialCornerRounding.Unrounded), (new Point(.853f, .518f), MaterialCornerRounding.Arc(1f)), (new Point(.992f, .631f), MaterialCornerRounding.Arc(1f)), (new Point(.968f, 1.000f), MaterialCornerRounding.Arc(1f))], repetitions: 2, mirrored: true), CustomCenter).Normalized();

    private static MaterialPolygon? _heart;

    /// <summary>A heart.</summary>
    public static MaterialPolygon Heart => _heart ??= new MaterialPolygon(MaterialPolygon.Repeat([(new Point(.500f, .268f), MaterialCornerRounding.Arc(.016f)), (new Point(.792f, -.066f), MaterialCornerRounding.Arc(.958f)), (new Point(1.064f, .276f), MaterialCornerRounding.Arc(1.000f)), (new Point(.501f, .946f), MaterialCornerRounding.Arc(.129f))], repetitions: 1, mirrored: true), CustomCenter).Normalized();
}
