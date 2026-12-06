using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialIconButtonTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static bool HasBackground(UITest ui, Node node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
        {
            Rect b = quad.Bounds;
            if (quad.Background == color && MathF.Abs(b.X - bounds.X) < 0.5f && MathF.Abs(b.Y - bounds.Y) < 0.5f &&
                MathF.Abs(b.Width - bounds.Width) < 0.5f && MathF.Abs(b.Height - bounds.Height) < 0.5f)
                return true;
        }
        return false;
    }

    [TestMethod]
    public void MomentaryIconButtonHasAnAccessibleNameAndInvokesFromPointerAndAccessibility()
    {
        int activations = 0;
        Node button = MaterialUI.FilledIconButton("Search", Glyphs.Search, () => activations++);
        using var ui = UITest.Mount(() => Column(button), new Size(160, 100));

        Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, button.Bounds.Width);
        Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, button.Bounds.Height);
        Assert.AreEqual(40, button.Children[0].Bounds.Width, 0.01f, "the drawn Small standard container remains 40 pixels");
        Assert.AreEqual(40, button.Children[0].Bounds.Height, 0.01f);
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Search").Role);
        ui.Click(button);
        Assert.AreEqual(1, activations);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Search"), SemanticAction.Click);
        Assert.AreEqual(2, activations);
    }

    [TestMethod]
    public void ToggleIconButtonExposesItsCheckedStateAndChangesByKeyboardAndAccessibility()
    {
        var isChecked = new Signal<bool>(false);
        Node button = MaterialUI.OutlinedToggleIconButton("Mute", Glyphs.Close, () => isChecked.Value, value => isChecked.Value = value);
        using var ui = UITest.Mount(() => Column(button), new Size(160, 100));

        Assert.IsFalse(ui.FindAccessible(SemanticRole.CheckBox, "Mute").Toggled);
        Assert.IsTrue(ui.Tab());
        ui.Window.KeyDown(Fuju.Key.Space);
        ui.Window.KeyUp(Fuju.Key.Space);
        Assert.IsTrue(isChecked.Value);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Mute").Toggled);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.CheckBox, "Mute"), SemanticAction.Click);
        Assert.IsFalse(isChecked.Value);
        ui.Window.KeyDown(Fuju.Key.Enter);
        ui.Window.KeyUp(Fuju.Key.Enter);
        Assert.IsTrue(isChecked.Value, "Enter toggles once through the public keyboard behavior");
    }

    [TestMethod]
    public void EverySizeAndWidthOptionUsesItsTokenGeometryAndKeepsTheInputTargetLargeEnough()
    {
        (MaterialIconButtonSize Size, float Height, float Icon, float Narrow, float Standard, float Wide)[] sizes =
        [
            (MaterialIconButtonSize.XSmall, 32, 20, 4, 6, 10),
            (MaterialIconButtonSize.Small, 40, 24, 4, 8, 14),
            (MaterialIconButtonSize.Medium, 56, 24, 12, 16, 24),
            (MaterialIconButtonSize.Large, 96, 32, 16, 32, 48),
            (MaterialIconButtonSize.XLarge, 136, 40, 32, 48, 72),
        ];
        MaterialIconButtonWidth[] widths = [MaterialIconButtonWidth.Narrow, MaterialIconButtonWidth.Uniform, MaterialIconButtonWidth.Wide];

        foreach ((MaterialIconButtonSize size, float height, float icon, float narrow, float standard, float wide) in sizes)
        foreach (MaterialIconButtonWidth width in widths)
        {
            Node button = MaterialUI.IconButton("Search", Glyphs.Search, static () => { }, size, width: width);
            using var ui = UITest.Mount(() => Column(button), new Size(300, 200));
            float inset = width switch
            {
                MaterialIconButtonWidth.Narrow => narrow,
                MaterialIconButtonWidth.Wide => wide,
                _ => standard,
            };
            Assert.AreEqual(icon + (2 * inset), button.Children[0].Bounds.Width, 0.01f, $"{size} {width} visual width");
            Assert.AreEqual(height, button.Children[0].Bounds.Height, 0.01f, $"{size} {width} visual height");
            Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, button.Bounds.Width, $"{size} {width} target width");
            Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, button.Bounds.Height, $"{size} {width} target height");
        }
    }

    [TestMethod]
    public void PressMorphedShapeClipsRippleAndReducedMotionSnapsIt()
    {
        AppTheme.ReducesMotion = true;
        Node button = MaterialUI.FilledIconButton("Search", Glyphs.Search, static () => { });
        using var ui = UITest.Mount(() => Column(button).Theme(MaterialTheme.Light), new Size(160, 100));
        Node visual = button.Children[0];
        Assert.AreEqual(20, visual.CornerRadii.TopLeft, 0.01f, "Small round rests as a circle");

        Point point = UITest.CenterOf(button);
        ui.Window.Move(point);
        ui.Window.Down(point);
        ui.RunUntilIdle();
        Assert.AreEqual(8, visual.CornerRadii.TopLeft, 0.01f, "reduced motion snaps directly to pressed shape");
        ui.Window.Up(point);
        ui.RunUntilIdle();
        Assert.AreEqual(20, visual.CornerRadii.TopLeft, 0.01f, "and snaps back to rest");
    }

    [TestMethod]
    public void DisabledIconButtonsAreNotFocusableDoNotActivateAndExposeDisabledSemantics()
    {
        int activations = 0;
        Node button = MaterialUI.FilledTonalIconButton("Archive", Glyphs.Close, () => activations++).Enabled(false);
        using var ui = UITest.Mount(
            () => Column(button).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(MaterialTheme.Light),
            new Size(160, 100));

        // The disabled fill stays on-surface at 10 % over the surface; only the icon fades to 38 %.
        Rect bounds = UITest.BoundsOf(button.Children[0]);
        Color surface = MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLowest);
        Color fill = Over(MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialStateLayer.DisabledContainer), surface);
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(ui.Capture()[(int)(bounds.X + 4), (int)(bounds.Y + bounds.Height / 2)], Pixel.Of(fill)),
            "the disabled container keeps its 10 % fill while the glyph fades");

        Assert.IsFalse(ui.Tab(), "disabled action is not a Tab stop");
        ui.Click(button);
        AccessibleElement accessible = ui.FindAccessible(SemanticRole.Button, "Archive");
        Assert.IsTrue(accessible.IsDisabled);
        ui.PerformAccessibilityAction(accessible, SemanticAction.Click);
        Assert.AreEqual(0, activations);
    }

    [TestMethod]
    public void SymmetricIconButtonGeometryIsTheSameInRightToLeftLayout()
    {
        float ltrWidth;
        float ltrHeight;
        float ltrRadius;
        using (var ui = UITest.Mount(() => Column(MaterialUI.OutlinedIconButton("Search", Glyphs.Search, static () => { }, MaterialIconButtonSize.Medium, MaterialIconButtonShape.Square, MaterialIconButtonWidth.Wide)), new Size(200, 100)))
        {
            Node visual = ui.Root.Children[0].Children[0];
            ltrWidth = visual.Bounds.Width;
            ltrHeight = visual.Bounds.Height;
            ltrRadius = visual.CornerRadii.TopLeft;
        }
        using (var ui = UITest.Mount(() => Column(MaterialUI.OutlinedIconButton("Search", Glyphs.Search, static () => { }, MaterialIconButtonSize.Medium, MaterialIconButtonShape.Square, MaterialIconButtonWidth.Wide)).Direction(LayoutDirection.RightToLeft), new Size(200, 100)))
        {
            Node visual = ui.Root.Children[0].Children[0];
            Assert.AreEqual(ltrWidth, visual.Bounds.Width, 0.01f);
            Assert.AreEqual(ltrHeight, visual.Bounds.Height, 0.01f);
            Assert.AreEqual(ltrRadius, visual.CornerRadii.TopLeft, 0.01f);
        }
    }

    [TestMethod]
    public void TreatmentColorsResolveFromMaterialRolesInLightAndDarkThemes()
    {
        (Func<Node> Create, ColorToken Container, string Name)[] treatments =
        [
            (() => MaterialUI.FilledIconButton("Save", Glyphs.Checkmark, static () => { }), MaterialColors.Primary, "Filled"),
            (() => MaterialUI.FilledTonalIconButton("Save", Glyphs.Checkmark, static () => { }), MaterialColors.SecondaryContainer, "FilledTonal"),
            (() => MaterialUI.FilledToggleIconButton("Save", Glyphs.Checkmark, static () => false, static _ => { }), MaterialColors.SurfaceContainer, "Filled toggle unchecked"),
            (() => MaterialUI.FilledToggleIconButton("Save", Glyphs.Checkmark, static () => true, static _ => { }), MaterialColors.Primary, "Filled toggle checked"),
            (() => MaterialUI.FilledTonalToggleIconButton("Save", Glyphs.Checkmark, static () => false, static _ => { }), MaterialColors.SecondaryContainer, "Filled tonal toggle unchecked"),
            (() => MaterialUI.FilledTonalToggleIconButton("Save", Glyphs.Checkmark, static () => true, static _ => { }), MaterialColors.Secondary, "Filled tonal toggle checked"),
        ];

        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark })
        foreach ((Func<Node> create, ColorToken container, string name) in treatments)
        {
            Node button = create();
            using var ui = UITest.Mount(() => Column(button).Padding(20).Theme(theme), new Size(160, 100));
            Assert.IsTrue(HasBackground(ui, button.Children[0], theme.Get(container)), $"{name} container follows its Material role");
        }
    }

    [TestMethod]
    public void EmptyAccessibleNamesAreRejected()
    {
        Assert.Throws<ArgumentException>(() => MaterialUI.IconButton(" ", Glyphs.Search, static () => { }));
    }

    private static Color Over(Color top, Color bottom) => new(
        (top.R * top.A) + (bottom.R * (1 - top.A)),
        (top.G * top.A) + (bottom.G * (1 - top.A)),
        (top.B * top.A) + (bottom.B * (1 - top.A)),
        1);
}
