using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// The Material surface through a fake window: the background and content roles it paints and hands down, the tonal
/// elevation's tint, the shape and border, and the clickable and selectable forms' semantics, input and feedback.
/// </summary>
[TestClass]
public sealed class MaterialSurfaceTests
{
    private static readonly Color Background = Color.White;

    private static UITest Show(Node content, Size? size = null) => UITest.Mount(
        () => Column(content).AlignItems(Align.Start).Padding(20).Background(Background).Theme(MaterialTheme.Light),
        size ?? new Size(320, 200));

    private static Quad Surface(UITest ui, Rect bounds)
    {
        foreach (Quad quad in ui.Scene.Quads)
            if (quad.Bounds == bounds)
                return quad;
        Assert.Fail("no quad was painted at the surface's bounds");
        return default;
    }

    [TestMethod]
    public void ASurfacePaintsItsFillAndPairsTheContentRole()
    {
        MaterialSurfaceNode plain = MaterialUI.Surface(Stack().Width(120).Height(60));
        using (UITest ui = Show(plain))
        {
            Rect bounds = UITest.BoundsOf(plain);
            Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Surface), Surface(ui, bounds).Background,
                "a surface paints the surface role by default");
            Assert.AreEqual(MaterialColors.OnSurface, plain.ContentColor, "with on-surface content");
        }

        MaterialSurfaceNode tinted = MaterialUI.Surface(Stack().Width(120).Height(60))
            .Fill(MaterialColors.PrimaryContainer);
        using (UITest ui = Show(tinted))
        {
            Rect bounds = UITest.BoundsOf(tinted);
            Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.PrimaryContainer), Surface(ui, bounds).Background,
                "the fill is the role it was given");
            Assert.AreEqual(MaterialColors.OnPrimaryContainer, tinted.ContentColor,
                "and the content role is paired with it, as contentColorFor does");
        }
    }

    /// <summary>The background Compose paints at a tonal depth: the surface tint over the surface role.</summary>
    private static Color Tonal(Color surface, Color tint, float depth)
    {
        float alpha = ((4.5f * MathF.Log(depth + 1)) + 2) / 100;
        Color layer = MaterialStateLayer.Over(tint, alpha);
        return new Color(
            (layer.R * layer.A) + (surface.R * (1 - layer.A)),
            (layer.G * layer.A) + (surface.G * (1 - layer.A)),
            (layer.B * layer.A) + (surface.B * (1 - layer.A)),
            1);
    }

    [TestMethod]
    public void TonalElevationTintsTheSurfaceRoleOnly()
    {
        MaterialSurfaceNode tonal = MaterialUI.Surface(Stack().Width(120).Height(60))
            .Tonal(MaterialElevation.Level3);
        using (UITest ui = Show(tonal))
        {
            Rect bounds = UITest.BoundsOf(tonal);
            Assert.AreEqual(
                Tonal(MaterialTheme.Light.Get(MaterialColors.Surface), MaterialTheme.Light.Get(MaterialColors.SurfaceTint), 6),
                Surface(ui, bounds).Background, "the tonal surface paints the tinted background");
            Assert.AreNotEqual(MaterialTheme.Light.Get(MaterialColors.Surface), Surface(ui, bounds).Background,
                "which is not the plain surface role");
        }

        // Any background other than the surface role keeps its own colour: Compose tints only the scheme's surface.
        MaterialSurfaceNode container = MaterialUI.Surface(Stack().Width(120).Height(60))
            .Fill(MaterialColors.SurfaceContainerLow).Tonal(MaterialElevation.Level3);
        using (UITest ui = Show(container))
        {
            Rect bounds = UITest.BoundsOf(container);
            Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow), Surface(ui, bounds).Background,
                "a container role is not tinted");
        }
    }

    [TestMethod]
    public void TheCornerRoundsTheFillAndTheBorderIsDrawnAtItsWidth()
    {
        MaterialSurfaceNode rounded = MaterialUI.Surface(Stack().Width(120).Height(60))
            .Corner(MaterialCorners.ExtraLarge);
        using (UITest ui = Show(rounded))
        {
            Rect bounds = UITest.BoundsOf(rounded);
            Image shot = ui.Capture();
            Assert.AreEqual(Pixel.Of(Background), shot[(int)bounds.X + 1, (int)bounds.Y + 1],
                "a 28 dp corner leaves the surface's own corner unpainted");
            Assert.AreEqual(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface)),
                shot[(int)bounds.X + (int)(bounds.Width / 2), (int)(bounds.Y + 2)],
                "while the middle of its top edge is painted");
        }

        MaterialSurfaceNode bordered = MaterialUI.Surface(Stack().Width(120).Height(60))
            .Corner(MaterialCorners.Medium).Border(2, MaterialColors.Primary);
        using (UITest ui = Show(bordered))
        {
            Rect bounds = UITest.BoundsOf(bordered);
            Image shot = ui.Capture();
            Assert.AreEqual(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary)),
                shot[(int)(bounds.X + (bounds.Width / 2)), (int)bounds.Y + 1], "the border is the role and width given");
            Assert.AreEqual(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface)),
                shot[(int)(bounds.X + (bounds.Width / 2)), (int)bounds.Y + 6], "and the fill sits inside it");
        }
    }

    [TestMethod]
    public void ContentColorForPairsTheRolesComparesWithCompose()
    {
        (ColorToken Fill, ColorToken Content)[] pairs =
        [
            (MaterialColors.Primary, MaterialColors.OnPrimary),
            (MaterialColors.PrimaryContainer, MaterialColors.OnPrimaryContainer),
            (MaterialColors.SecondaryContainer, MaterialColors.OnSecondaryContainer),
            (MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer),
            (MaterialColors.ErrorContainer, MaterialColors.OnErrorContainer),
            (MaterialColors.InverseSurface, MaterialColors.InverseOnSurface),
            (MaterialColors.SurfaceContainerHighest, MaterialColors.OnSurface),
            (MaterialColors.SurfaceVariant, MaterialColors.OnSurfaceVariant),
            (MaterialColors.TertiaryFixed, MaterialColors.OnTertiaryFixed),
            (MaterialColors.TertiaryFixedDim, MaterialColors.OnTertiaryFixed),
            (MaterialColors.SecondaryFixedDim, MaterialColors.OnSecondaryFixed),
            (MaterialColors.Background, MaterialColors.OnBackground),
        ];

        foreach ((ColorToken fill, ColorToken content) in pairs)
            Assert.AreEqual(content, MaterialUI.SurfaceContentColor(fill), $"{fill} is paired with {content}");
    }

    [TestMethod]
    public void ARoleTheSchemePairsWithNothingLeavesTheContentTheColourAroundTheSurface()
    {
        // Source: ColorScheme.kt contentColorFor: `else -> Color.Unspecified`, which the composable contentColorFor turns
        // into LocalContentColor. inversePrimary and outline are in no pairing.
        Assert.IsFalse(MaterialUI.SurfaceContentColor(MaterialColors.InversePrimary).IsDefined);
        Assert.IsFalse(MaterialUI.SurfaceContentColor(MaterialColors.Outline).IsDefined);

        Node label = Text("III").TextStyle(MaterialTypography.TitleLarge);
        MaterialSurfaceNode unpaired = MaterialUI.Surface(Stack(label).Padding(12)).Fill(MaterialColors.Tertiary)
            .Fill(MaterialColors.InversePrimary);
        Node clickable = MaterialUI.ClickableSurface(unpaired, static () => { }, "Unpaired");
        using UITest ui = Show(Stack(clickable).Foreground(MaterialColors.Error));
        Assert.IsFalse(unpaired.ContentColor.IsDefined);
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(label);
        Pixel inherited = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Error));
        bool found = false;
        for (int y = (int)bounds.Top; y < (int)bounds.Bottom && !found; y++)
            for (int x = (int)bounds.Left; x < (int)bounds.Right && !found; x++)
                found = shot[x, y] == inherited;
        Assert.IsTrue(found, "the text keeps the colour the surface is in");
    }

    [TestMethod]
    public void ASurfaceInsideATonalSurfaceIsTintedByBothLevels()
    {
        // Source: Surface.kt, absoluteElevation = LocalAbsoluteTonalElevation.current + tonalElevation.
        MaterialSurfaceNode inner = MaterialUI.Surface(Stack().Width(60).Height(30)).Tonal(MaterialElevation.Level1);
        MaterialSurfaceNode plain = MaterialUI.Surface(Stack().Width(60).Height(30));
        MaterialSurfaceNode outer = MaterialUI.Surface(Column(inner, plain).Gap(8).Padding(10)).Tonal(MaterialElevation.Level2);
        using UITest ui = Show(outer);
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface), tint = MaterialTheme.Light.Get(MaterialColors.SurfaceTint);
        Assert.AreEqual(Tonal(surface, tint, 3), Surface(ui, UITest.BoundsOf(outer)).Background);
        Assert.AreEqual(Tonal(surface, tint, 4), Surface(ui, UITest.BoundsOf(inner)).Background,
            "a level 1 surface in a level 2 one is tinted at 1 + 3");
        Assert.AreEqual(Tonal(surface, tint, 3), Surface(ui, UITest.BoundsOf(plain)).Background,
            "and a surface with no level of its own at the level it is inside");
    }

    [TestMethod]
    public void AClickableSurfaceIsAButtonWithPressFeedback()
    {
        int clicks = 0;
        Node surface = MaterialUI.ClickableSurface(
            MaterialUI.Surface(Stack().Width(120).Height(60)), () => clicks++, "Open details");
        using UITest ui = Show(surface);
        ui.RunUntilIdle();

        AccessibleElement button = ui.FindAccessible(SemanticRole.Button, "Open details");
        Assert.AreEqual(0, clicks, "nothing was activated yet");

        ui.Click(surface);
        ui.RunUntilIdle();
        Assert.AreEqual(1, clicks, "a click activates it once");

        Rect bounds = UITest.BoundsOf(surface);
        ui.Window.Down(new Point(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2)));
        ui.RunAnimations();
        Image pressed = ui.Capture();
        Pixel fill = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface));
        int changed = 0;
        for (int x = (int)bounds.X + 2; x < (int)bounds.Right - 2; x++)
            for (int y = (int)bounds.Y + 2; y < (int)bounds.Bottom - 2; y++)
                if (Pixel.Distance(pressed[x, y], fill) > 2)
                    changed++;
        ui.Window.Up(new Point(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2)));
        ui.RunAnimations();

        Assert.IsGreaterThan(0, changed, "holding the surface shows the shared press indication");
        Assert.IsNull(button.Toggled, "a plain button reports no toggled state");
    }

    [TestMethod]
    public void ASelectableSurfaceReportsAndTogglesItsState()
    {
        var selected = new Signal<bool>(false);
        int changes = 0;
        Node surface = MaterialUI.SelectableSurface(
            MaterialUI.Surface(Stack().Width(120).Height(60)), () => selected.Value,
            value => { selected.Value = value; changes++; }, "Remember me");
        using UITest ui = Show(surface);
        ui.RunUntilIdle();

        AccessibleElement box = ui.FindAccessible(SemanticRole.CheckBox, "Remember me");
        Assert.IsFalse(box.Toggled, "it starts unselected");

        ui.Focus(surface);
        ui.RunAnimations();
        ui.Press(Key.Space);
        ui.RunUntilIdle();
        Assert.IsTrue(selected.Value, "Space selects it");
        Assert.AreEqual(1, changes, "the caller is told once");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Remember me").Toggled, "and the state is reported");

        ui.Click(surface);
        ui.RunUntilIdle();
        Assert.IsFalse(selected.Value, "a click clears it again");
    }

    [TestMethod]
    public void ASurfaceRefusesAnEmptyName()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            MaterialUI.ClickableSurface(MaterialUI.Surface(Stack()), static () => { }, " "));
        Assert.ThrowsExactly<ArgumentException>(() =>
            MaterialUI.SelectableSurface(MaterialUI.Surface(Stack()), static () => false, static _ => { }, ""));
    }
}
