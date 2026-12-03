using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialFabTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void IconFabsUsePinnedSizesAccessibleButtonSemanticsAndPointerActivation()
    {
        (float Side, float Icon)[] cases = [(56, 24), (40, 24), (96, 32)];
        foreach ((float side, float expectedIcon) in cases)
        {
            int calls = 0;
            Node fab = side switch
            {
                56 => MaterialFab.Standard("Create", Glyphs.Add, () => calls++),
                40 => MaterialFab.Small("Create", Glyphs.Add, () => calls++),
                _ => MaterialFab.Large("Create", Glyphs.Add, () => calls++),
            };
            using var ui = UITest.Mount(() => Column(fab), new Size(180, 150));
            Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Create").Role);
            Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, fab.Bounds.Width);
            Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, fab.Bounds.Height);
            Node body = fab.Children[0].Children[1];
            Assert.AreEqual(side, body.Bounds.Width, .01f);
            Assert.AreEqual(side, body.Bounds.Height, .01f);
            Node icon = body.Children[0].Children[0];
            Assert.AreEqual(expectedIcon, icon.Bounds.Width, .01f);
            Assert.AreEqual(expectedIcon, icon.Bounds.Height, .01f);
            ui.Click(fab);
            Assert.AreEqual(1, calls);
        }
    }

    [TestMethod]
    public void ExtendedFabHasVisibleLeadingIconAndMouseKeyboardAndSemanticActivation()
    {
        int calls = 0;
        Node fab = MaterialFab.Extended("Compose", Glyphs.Add, () => calls++);
        using var ui = UITest.Mount(() => Column(fab), new Size(220, 100));
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Compose").Role);
        Assert.IsTrue(ui.Tab());
        Image keyboardResting = ui.Capture();
        ui.Window.KeyDown(Fuju.Key.Space);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Image keyboardPressed = ui.Capture();
        ImageDifference keyboardDifference = ImageComparison.Compare(keyboardResting, keyboardPressed, 0);
        Assert.IsGreaterThan(0, keyboardDifference.DifferentPixels, "a held keyboard activation renders the ripple: " + keyboardDifference.Describe());
        ui.Window.KeyUp(Fuju.Key.Space);
        Assert.AreEqual(1, calls);
        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Compose"), SemanticAction.Click);
        Assert.AreEqual(2, calls);
        ui.Click(fab);
        Assert.AreEqual(3, calls);
        Node body = fab.Children[0].Children[1];
        Assert.IsGreaterThanOrEqualTo(80, body.Bounds.Width, "regular Extended FAB resolver uses an 80 px minimum width");
        Assert.AreEqual(56, body.Bounds.Height, .01f);
        Assert.AreEqual(24, body.Children[0].Children[0].Bounds.Width, .01f);
        Assert.AreEqual(24, body.Children[0].Children[0].Bounds.Height, .01f);
        Rect bodyBounds = UITest.BoundsOf(body);
        Rect iconBounds = UITest.BoundsOf(body.Children[0].Children[0]);
        Rect textBounds = UITest.BoundsOf(body.Children[0].Children[1]);
        Assert.AreEqual(16, iconBounds.X - bodyBounds.X, .5f, "regular extended FAB start padding");
        Assert.AreEqual(12, textBounds.X - iconBounds.Right, .5f, "icon-label spacing");
        Assert.AreEqual(20, bodyBounds.Right - textBounds.Right, .5f, "regular extended FAB end padding");
    }

    [TestMethod]
    public void DisabledFabDoesNotActivateAndKeepsDisabledSemantics()
    {
        int calls = 0;
        Node fab = MaterialFab.Standard("Create", Glyphs.Add, () => calls++).Enabled(false);
        using var ui = UITest.Mount(() => Column(fab), new Size(120, 100));
        Assert.IsFalse(ui.Tab());
        ui.Click(fab);
        AccessibleElement item = ui.FindAccessible(SemanticRole.Button, "Create");
        Assert.IsTrue(item.IsDisabled);
        ui.PerformAccessibilityAction(item, SemanticAction.Click);
        Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public void HoverElevationHasAnIntermediateFrameAndSnapsWithReducedMotion()
    {
        AppTheme.ReducesMotion = false;
        Node fab = MaterialFab.Standard("Create", Glyphs.Add, static () => { });
        using var ui = UITest.Mount(() => Column(fab).Padding(24), new Size(140, 120));
        float rest = LargestShadowSigma(ui);
        ui.Window.Move(UITest.CenterOf(fab));
        ui.Window.Frame();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        float intermediate = LargestShadowSigma(ui);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
        float hovered = LargestShadowSigma(ui);

        Assert.IsTrue(rest < intermediate && intermediate < hovered, "hover elevation moves through an intermediate shadow");

        AppTheme.ReducesMotion = true;
        ui.Window.Move(new Point(2, 2));
        ui.Window.Frame();
        Assert.AreEqual(rest, LargestShadowSigma(ui), 0.01f, "reduced motion snaps back to the resting shadow");
    }

    private static float LargestShadowSigma(UITest ui)
    {
        float largest = 0;
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
            largest = MathF.Max(largest, shadow.Sigma);
        return largest;
    }

    [TestMethod]
    public void PressAndFocusRenderFeedbackAndExtendedFabMirrorsItsLeadingIcon()
    {
        AppTheme.ReducesMotion = true;
        Node fab = MaterialFab.Standard("Create", Glyphs.Add, static () => { });
        using (var ui = UITest.Mount(() => Column(fab), new Size(120, 100)))
        {
            ui.RunUntilIdle();
            Image resting = ui.Capture();
            Point p = UITest.CenterOf(fab);
            ui.Window.Move(p);
            ui.Window.Down(p);
            ui.RunUntilIdle();
            Assert.IsTrue(fab.IsPressed);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
            Image pressed = ui.Capture();
            ImageDifference rippleDifference = ImageComparison.Compare(resting, pressed, 0);
            Assert.IsGreaterThan(0, rippleDifference.DifferentPixels, "a press must change rendered ripple pixels: " + rippleDifference.Describe());
            ui.Window.Up(p);

            ui.RunUntilIdle();
            Image unfocused = ui.Capture();
            Assert.IsTrue(ui.Tab());
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
            Image focused = ui.Capture();
            int x = (int)(fab.Bounds.X + fab.Bounds.Width / 2);
            int y = (int)(fab.Bounds.Y + 1);
            Assert.AreNotEqual(unfocused[x, y], focused[x, y], "keyboard focus must change rendered focus-indicator pixels");
        }
        AppTheme.ReducesMotion = null;
        float ltrWidth;
        using (var ui = UITest.Mount(() => Column(MaterialFab.Extended("Compose", Glyphs.Add, static () => { })), new Size(240, 100)))
        {
            Node body = ui.Root.Children[0].Children[0].Children[1];
            ltrWidth = body.Bounds.Width;
            Rect b = UITest.BoundsOf(body);
            Rect i = UITest.BoundsOf(body.Children[0].Children[0]);
            Rect t = UITest.BoundsOf(body.Children[0].Children[1]);
            Assert.IsLessThan(t.X, i.X, "LTR icon is before the label");
            Assert.AreEqual(16, i.X - b.X, .5f);
            Assert.AreEqual(12, t.X - i.Right, .5f);
            Assert.AreEqual(20, b.Right - t.Right, .5f);
        }
        using (var ui = UITest.Mount(() => Column(MaterialFab.Extended("Compose", Glyphs.Add, static () => { })).Direction(LayoutDirection.RightToLeft), new Size(240, 100)))
        {
            Node body = ui.Root.Children[0].Children[0].Children[1];
            Assert.AreEqual(ltrWidth, body.Bounds.Width, .01f);
            Rect b = UITest.BoundsOf(body);
            Rect i = UITest.BoundsOf(body.Children[0].Children[0]);
            Rect t = UITest.BoundsOf(body.Children[0].Children[1]);
            Assert.IsTrue(body.Children[0].IsRightToLeft, "RTL direction reaches the custom content layout");
            Assert.IsGreaterThan(t.X, i.X, "RTL leading icon is to the right of the label");
            Assert.AreEqual(16, b.Right - i.Right, .5f, $"RTL start padding; body={b}, icon={i}, text={t}");
            Assert.AreEqual(12, i.X - t.Right, .5f, $"RTL icon-label gap; body={b}, icon={i}, text={t}");
            Assert.AreEqual(20, t.X - b.X, .5f, $"RTL end padding; body={b}, icon={i}, text={t}");
        }
    }

    [TestMethod]
    public void IconFabRejectsMissingAccessibleName()
    {
        Assert.Throws<ArgumentException>(() => MaterialFab.Standard(" ", Glyphs.Add, static () => { }));
    }
}
