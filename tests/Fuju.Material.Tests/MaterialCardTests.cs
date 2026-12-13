using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialCardTests
{
    private static readonly Action Noop = static () => { };

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static float ShadowSigma(UITest ui)
    {
        float sigma = 0;
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
            sigma += shadow.Sigma;
        return sigma;
    }

    [TestMethod]
    public void TheThreeTreatmentsUseTheirMaterialContainersShapeAndOutline()
    {
        (Func<Node, Node> Create, ColorToken Color, float Elevation, bool Outlined)[] cases =
        [
            (MaterialUI.ElevatedCard, MaterialColors.SurfaceContainerLow, 1, false),
            (MaterialUI.FilledCard, MaterialColors.SurfaceContainerHighest, 0, false),
            (MaterialUI.OutlinedCard, MaterialColors.Surface, 0, true),
        ];

        foreach ((Func<Node, Node> create, ColorToken color, float elevation, bool outlined) in cases)
        {
            Node card = create(Stack().Width(100).Height(60));
            using var ui = UITest.Mount(
                () => Column(card).Padding(20).Theme(MaterialTheme.Light),
                new Size(160, 120));

            Rect bounds = UITest.BoundsOf(card);
            Quad? surface = null;
            foreach (Quad quad in ui.Scene.Quads)
            {
                if (quad.Bounds == bounds)
                {
                    surface = quad;
                    break;
                }
            }

            Assert.IsNotNull(surface);
            Assert.AreEqual(MaterialTheme.Light.Get(color), surface.Value.Background);
            Assert.AreEqual(12, surface.Value.CornerRadii.TopLeft, 0.001f);
            Assert.AreEqual(outlined ? 1 : 0, surface.Value.BorderWidths.Left, 0.001f);
            Assert.AreEqual(elevation > 0, ui.Scene.Shadows.Length > 0);
        }
    }

    [TestMethod]
    public void ClickableCardIsNamedButtonAndPointerKeyboardAndAccessibilityActivateItOnce()
    {
        int activations = 0;
        Node card = MaterialUI.FilledCard(Stack(Text("Story")), () => activations++, "Open story");
        using var ui = UITest.Mount(() => Column(card).Padding(20).Theme(MaterialTheme.Light), new Size(240, 160));

        AccessibleElement accessible = ui.FindAccessible(SemanticRole.Button, "Open story");
        Assert.AreEqual("Open story", accessible.Name);
        ui.Click(card);
        Assert.AreEqual(1, activations);
        ui.Tab();
        ui.Press(Key.Space);
        Assert.AreEqual(2, activations);
        Assert.IsTrue(ui.PerformAccessibilityAction(accessible, SemanticAction.Click));
        Assert.AreEqual(3, activations);
    }

    [TestMethod]
    public void PassiveCardHasNoButtonSemanticsAndNestedClickableContentKeepsItsAction()
    {
        int parentActivations = 0;
        int childActivations = 0;
        Node child = Stack(Text("Inner action")).Width(100).Height(40).Clickable(() => childActivations++);
        Node passive = MaterialUI.OutlinedCard(child);
        Node nestedChild = Stack(Text("Inner action")).Width(100).Height(40).Clickable(() => childActivations++);
        Node clickable = MaterialUI.ElevatedCard(
            Stack(nestedChild),
            () => parentActivations++,
            "Open details");

        using (var ui = UITest.Mount(() => Column(passive).Padding(20), new Size(200, 100)))
        {
            AccessibleElement childElement = ui.FindAccessible(SemanticRole.Button);
            Assert.AreNotSame(passive, childElement.Node, "the passive card itself has no button role");
            ui.Click(child);
            Assert.AreEqual(1, childActivations);
        }

        childActivations = 0;
        using (var ui = UITest.Mount(() => Column(clickable).Padding(20), new Size(200, 100)))
        {
            ui.Click(nestedChild);
            Assert.AreEqual(1, childActivations);
            Assert.AreEqual(0, parentActivations, "a child action does not activate its clickable card");
        }
    }

    [TestMethod]
    public void DisabledClickableCardDoesNotActivateAndRemainsSemanticallyDisabled()
    {
        int activations = 0;
        Node card = MaterialUI.OutlinedCard(Stack(Text("Unavailable")), () => activations++, "Unavailable", enabled: false);
        using var ui = UITest.Mount(() => Column(card).Padding(20), new Size(220, 120));

        AccessibleElement accessible = ui.FindAccessible(SemanticRole.Button, "Unavailable");
        Assert.IsTrue(accessible.IsDisabled);
        ui.Click(card);
        Assert.AreEqual(0, activations);
    }

    [TestMethod]
    public void DisabledFilledCardKeepsItsContainerOpaqueAndDimsOnlyItsContent()
    {
        Node content = Stack().Width(100).Height(60).Background(Color.White);
        Node card = MaterialUI.FilledCard(content, Noop, "Unavailable", enabled: false);
        using var ui = UITest.Mount(() => Column(card).Padding(20).Theme(MaterialTheme.Light), new Size(160, 100));

        Color enabledContainer = MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest);
        Color disabledTint = MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.SurfaceVariant), 0.38f);
        Quad container = default;
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.Bounds == UITest.BoundsOf(card))
            {
                container = quad;
                break;
            }
        }
        Assert.AreEqual(Composite(disabledTint, enabledContainer), container.Background);
        Assert.AreEqual(0, ui.Scene.Shadows.Length, "Compose's disabled card elevation token is zero");

        Image image = ui.Capture();
        Rect child = UITest.BoundsOf(content);
        Pixel center = image[(int)(child.X + child.Width / 2), (int)(child.Y + child.Height / 2)];
        Assert.AreEqual(Pixel.Of(Composite(Color.White.WithAlpha(0.38f), container.Background)), center,
            "the app content is dimmed over the fully painted disabled container");
    }

    [TestMethod]
    public void ClickableCardPaintsHoverAndPressFeedbackOverItsContent()
    {
        Node content = Stack().Width(100).Height(60).Background(Color.White);
        Node card = MaterialUI.FilledCard(content, Noop, "Open");
        using var ui = UITest.Mount(() => Column(card).Padding(20).Theme(MaterialTheme.Light), new Size(160, 100));
        Point center = UITest.CenterOf(card);
        Image resting = ui.Capture();

        ui.Hover(card);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(30));
        Image hovered = ui.Capture();
        Assert.AreNotEqual(resting[(int)center.X, (int)center.Y], hovered[(int)center.X, (int)center.Y],
            "hover state layer is painted above app content");

        ui.Window.Down(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Image pressed = ui.Capture();
        Assert.AreNotEqual(hovered[(int)center.X, (int)center.Y], pressed[(int)center.X, (int)center.Y],
            "bounded press ripple is painted above app content");
        ui.Window.Up(center);
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void KeyboardFocusPaintsTheMaterialInsetIndicator()
    {
        Node content = Stack().Width(100).Height(60).Background(Color.White);
        Node card = MaterialUI.OutlinedCard(content, Noop, "Open");
        using var ui = UITest.Mount(() => Column(card).Padding(20).Theme(MaterialTheme.Light), new Size(160, 100));
        Pixel before = ui.Capture()[(int)UITest.CenterOf(card).X, (int)UITest.CenterOf(card).Y];

        ui.Tab();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        Image focused = ui.Capture();
        Rect bounds = UITest.BoundsOf(card);
        Pixel edge = focused[(int)(bounds.X + 1), (int)(bounds.Y + bounds.Height / 2)];
        Assert.AreNotEqual(before, edge, "the inset focus ring is painted over the card border");
    }

    [TestMethod]
    public void ClickableCardChangesElevationForHoverAndPressAndRetainsItsPaint()
    {
        Node card = MaterialUI.ElevatedCard(Stack().Width(100).Height(60), Noop, "Open");
        using var ui = UITest.Mount(
            () => Column(card).Padding(20).Theme(MaterialTheme.Light),
            new Size(180, 120));

        float resting = ShadowSigma(ui);
        Assert.IsGreaterThan(0, resting);
        ui.Hover(card);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(130));
        float hovered = ShadowSigma(ui);
        Assert.IsGreaterThan(resting, hovered, "hover raises the elevated card");
        Image retained = ui.Capture();
        card.InvalidatePaint();
        ui.RunUntilIdle();
        Image repainted = ui.Capture();
        for (int y = 0; y < retained.Height; y++)
        {
            for (int x = 0; x < retained.Width; x++)
                Assert.AreEqual(retained[x, y], repainted[x, y], $"repainting retained card at {x},{y}");
        }

        Point center = UITest.CenterOf(card);
        ui.Window.Down(center);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(130));
        Assert.IsLessThan(hovered, ShadowSigma(ui), "press returns the elevated card to level 1");
        ui.Window.Up(center);
        ui.RunUntilIdle();
        ui.Window.Move(new Point(0, 0));
        ui.RunUntilIdle();
        ui.Tab();
        Assert.IsTrue(card.IsFocusVisible, "keyboard focus is exposed to the core's focus visual");
    }

    [TestMethod]
    public void AHoveredCardThatIsDisabledDropsToItsDisabledLevelAtOnce()
    {
        // Source: Card.kt CardElevation.animateElevation: "No transition when moving to a disabled state".
        var enabled = new Signal<bool>(true);
        Node card = MaterialUI.ElevatedCard(Stack().Width(100).Height(60), Noop, "Open");
        using var ui = UITest.Mount(
            () => Column(Stack(card).Enabled(() => enabled.Value)).Padding(20).Theme(MaterialTheme.Light),
            new Size(180, 120));
        float resting = ShadowSigma(ui);
        ui.Hover(card);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Assert.IsGreaterThan(resting, ShadowSigma(ui), "hover raises the card");

        enabled.Value = false;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(resting, ShadowSigma(ui), 0.001f, "the disabled level, which is the resting one, with no transition");
    }

    [TestMethod]
    public void AnOutlinedCardKeepsItsLevelOnHoverAndADisabledElevatedCardKeepsLevelOne()
    {
        // CardDefaults.outlinedCardElevation defaults its hovered level to the resting Level0, and
        // ElevatedCardTokens.DisabledContainerElevation is Level1.
        Node outlined = MaterialUI.OutlinedCard(Stack().Width(100).Height(60), Noop, "Open");
        using (var ui = UITest.Mount(() => Column(outlined).Padding(20).Theme(MaterialTheme.Light), new Size(180, 120)))
        {
            ui.Hover(outlined);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
            Assert.AreEqual(0, ui.Scene.Shadows.Length, "a hovered outlined card casts no shadow");
        }

        Node disabled = MaterialUI.ElevatedCard(Stack().Width(100).Height(60), Noop, "Open", enabled: false);
        Node enabled = MaterialUI.ElevatedCard(Stack().Width(100).Height(60), Noop, "Open");
        using (var ui = UITest.Mount(() => Column(disabled, enabled).Gap(20).Padding(20).Theme(MaterialTheme.Light),
                   new Size(180, 220)))
        {
            Assert.AreEqual(4, ui.Scene.Shadows.Length, "both cards cast their two shadows");
            Assert.AreEqual(ui.Scene.Shadows[0].Sigma, ui.Scene.Shadows[2].Sigma, 0.001f, "at the same level");
            Assert.AreEqual(ui.Scene.Shadows[1].Sigma, ui.Scene.Shadows[3].Sigma, 0.001f);
        }
    }

    [TestMethod]
    public void AShapedCardCastsItsShapesShadowAndRaisesItOnHover()
    {
        AppTheme.ReducesMotion = true;
        Node card = MaterialUI.ElevatedCard(Stack().Width(80).Height(80), Noop, "Open", shape: MaterialShapes.Circle);
        using var ui = UITest.Mount(() => Column(card).Padding(20).Theme(MaterialTheme.Light), new Size(130, 130));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(card);
        int background = ui.Capture()[1, 1].R;
        int below() => ui.Capture()[(int)(bounds.X + 40), (int)bounds.Bottom].R;

        int rest = below();
        Assert.AreEqual(0, ui.Scene.Shadows.Length, "the style casts no box shadow");
        Assert.IsLessThan(background - 2, rest, "the circle casts the elevated card's shadow");
        Assert.AreEqual(background, ui.Capture()[(int)(bounds.Right - 3), (int)(bounds.Bottom + 1)].R, 2,
            "and none under its square's corner");

        ui.Hover(card);
        ui.RunUntilIdle();
        Assert.IsLessThan(rest, below(), "hover raises it to level 2");
    }

    [TestMethod]
    public void SteadyFramesWhileTheCardIsHoveredAllocateNothing()
    {
        Node card = MaterialUI.ElevatedCard(Stack().Width(100).Height(60), Noop, "Open");
        using var ui = UITest.Mount(() => Column(card).Padding(20), new Size(180, 120));
        ui.Hover(card);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(130));
        for (int i = 0; i < 3; i++)
            ui.Window.Frame(TimeSpan.FromMilliseconds(16));

        long bytes = 0;
        for (int pass = 0; pass < 3; pass++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
                ui.Window.Frame(TimeSpan.FromMilliseconds(16));
            bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Assert.AreEqual(0, bytes, "steady frames with a card hover state");
    }

    [TestMethod]
    public void CardSurfaceRolesResolveInLightDarkAndHighContrastAndContentMirrorsInRtl()
    {
        Theme[] themes = [MaterialTheme.Light, MaterialTheme.Dark, MaterialTheme.HighContrast];
        foreach (Theme theme in themes)
        {
            Node card = MaterialUI.FilledCard(Stack().Width(100).Height(60));
            using var ui = UITest.Mount(() => Column(card).Theme(theme), new Size(120, 80));
            Quad surface = ui.Scene.Quads[0];
            Assert.AreEqual(theme.Get(MaterialColors.SurfaceContainerHighest), surface.Background);
        }

        Node rtlCard = MaterialUI.FilledCard(Stack().Width(100).Height(60));
        using var rtl = UITest.Mount(
            () => Column(rtlCard).Direction(LayoutDirection.RightToLeft),
            new Size(120, 80));
        Assert.AreEqual(100, rtlCard.Bounds.Width, 0.001f, "a card adds no directional insets of its own");
    }

    private static Color Composite(Color top, Color bottom)
    {
        float alpha = top.A + bottom.A * (1 - top.A);
        float bottomWeight = bottom.A * (1 - top.A);
        return new Color(
            ((top.R * top.A) + (bottom.R * bottomWeight)) / alpha,
            ((top.G * top.A) + (bottom.G * bottomWeight)) / alpha,
            ((top.B * top.A) + (bottom.B * bottomWeight)) / alpha,
            alpha);
    }

    [TestMethod]
    public void ACardCanBeDrawnAsAShape()
    {
        AppTheme.ReducesMotion = true;
        Node rounded = null!, shaped = null!, outlined = null!;
        using var ui = UITest.Mount(
            () => Row(
                    rounded = MaterialUI.FilledCard(Stack()).Width(100).Height(100),
                    shaped = MaterialUI.FilledCard(Stack(), MaterialShapes.Heart).Width(100).Height(100),
                    outlined = MaterialUI.OutlinedCard(Stack(), MaterialShapes.Pill).Width(100).Height(100))
                .Gap(16).Padding(10).AlignItems(Align.Start).Theme(MaterialTheme.Light),
            new Size(380, 140));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        // The shape is the card: near its box's corner the rounded card paints and a heart does not, and both are filled in
        // the middle.
        Assert.IsTrue(Painted(shot, Pixels(rounded, 10, 10)), "a rounded card paints near its box's corner");
        Assert.IsFalse(Painted(shot, Pixels(shaped, 10, 10)), "a heart card does not");
        Assert.IsTrue(Painted(shot, Pixels(shaped, 50, 50)), "and is filled in the middle");

        // An outlined shaped card keeps its 1 dp outline along the shape's edge.
        int border = 0;
        for (int y = 40; y < 60; y++)
            if (Painted(shot, Pixels(outlined, 1, y)))
                border++;
        Assert.IsTrue(border > 8, $"the outlined card's edge is drawn, found {border} inked rows");
    }

    private static (int X, int Y) Pixels(Node node, int x, int y) => ((int)node.Bounds.X + x, (int)node.Bounds.Y + y);

    private static bool Painted(Image image, (int X, int Y) at)
    {
        Pixel background = image[1, 1];
        Pixel pixel = image[at.X, at.Y];
        return Math.Abs(pixel.R - background.R) > 4 || Math.Abs(pixel.G - background.G) > 4 ||
            Math.Abs(pixel.B - background.B) > 4;
    }

    [TestMethod]
    public void AShapedClickableCardTakesClicksInsideItsShapeOnly()
    {
        // Source: Card is a Surface, which clips to its shape before it is made clickable; a clipped layer takes a pointer
        // only inside its outline (OwnedLayer.isInLayer).
        int clicks = 0;
        Node card = MaterialUI.ElevatedCard(Stack().Width(80).Height(80), () => clicks++, "Open", shape: MaterialShapes.Circle);
        using var ui = UITest.Mount(() => Column(card).Padding(10).Theme(MaterialTheme.Light), new Size(120, 120));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(card);
        foreach ((float x, float y) in new[] { (3f, 3f), (40f, 40f) })
        {
            var point = new Point(bounds.X + x, bounds.Y + y);
            ui.Window.Move(point);
            ui.Window.Down(point);
            ui.Window.Up(point);
            ui.RunUntilIdle();
        }

        Assert.AreEqual(1, clicks, "the circle's middle is the card's and its box's corner is not");
    }
}
