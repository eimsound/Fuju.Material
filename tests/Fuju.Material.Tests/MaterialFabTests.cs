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

    private static float ContainerCorner(UITest ui, Node body)
    {
        Rect bounds = UITest.BoundsOf(body);
        foreach (Quad quad in ui.Scene.Quads)
            if (quad.Background.A > 0 && MathF.Abs(quad.Bounds.X - bounds.X) < 0.5f && MathF.Abs(quad.Bounds.Width - bounds.Width) < 0.5f &&
                MathF.Abs(quad.Bounds.Height - bounds.Height) < 0.5f)
                return quad.CornerRadii.TopLeft;
        return -1;
    }

    [TestMethod]
    public void IconFabsUsePinnedSizesAccessibleButtonSemanticsAndPointerActivation()
    {
        // Source: FloatingActionButton.kt, FloatingActionButtonDefaults: LargeIconSize = 36.dp and mediumShape =
        // ShapeDefaults.LargeIncreased (20), where the token files say 32 and nothing.
        (float Side, float Icon, float Corner)[] cases = [(56, 24, 16), (40, 24, 12), (80, 28, 20), (96, 36, 28)];
        foreach ((float side, float expectedIcon, float corner) in cases)
        {
            int calls = 0;
            Node fab = side switch
            {
                56 => MaterialUI.Fab("Create", Glyphs.Add, () => calls++),
                40 => MaterialUI.SmallFab("Create", Glyphs.Add, () => calls++),
                80 => MaterialUI.MediumFab("Create", Glyphs.Add, () => calls++),
                _ => MaterialUI.LargeFab("Create", Glyphs.Add, () => calls++),
            };
            using var ui = UITest.Mount(() => Column(fab), new Size(180, 150));
            Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Create").Role);
            Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, fab.Bounds.Width);
            Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, fab.Bounds.Height);
            Node body = fab.Children[0].Children[1];
            Assert.AreEqual(side, body.Bounds.Width, .01f);
            Assert.AreEqual(side, body.Bounds.Height, .01f);
            Assert.AreEqual(corner, ContainerCorner(ui, body), .01f, $"{side}: container corner");
            Node icon = body.Children[0].Children[0];
            Assert.AreEqual(expectedIcon, icon.Bounds.Width, .01f);
            Assert.AreEqual(expectedIcon, icon.Bounds.Height, .01f);
            ui.Click(fab);
            Assert.AreEqual(1, calls);
        }
    }

    [TestMethod]
    public void IconFabPresetsPaintTheirContainerAndKeepItDuringHoverAndPress()
    {
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark })
        foreach (MaterialFab.ColorPreset preset in Enum.GetValues<MaterialFab.ColorPreset>())
        {
            Color fill = theme.Get(preset switch
            {
                MaterialFab.ColorPreset.Primary => MaterialColors.PrimaryContainer,
                MaterialFab.ColorPreset.Secondary => MaterialColors.SecondaryContainer,
                _ => MaterialColors.TertiaryContainer,
            });
            Color content = theme.Get(preset switch
            {
                MaterialFab.ColorPreset.Primary => MaterialColors.OnPrimaryContainer,
                MaterialFab.ColorPreset.Secondary => MaterialColors.OnSecondaryContainer,
                _ => MaterialColors.OnTertiaryContainer,
            });
            Node fab = MaterialUI.Fab("Action", Glyphs.Add, static () => { }, preset);
            using var ui = UITest.Mount(() => Column(fab).Padding(16).Theme(theme), new Size(120, 100));
            Rect body = UITest.BoundsOf(fab.Children[0].Children[1]);
            Rect icon = UITest.BoundsOf(fab.Children[0].Children[1].Children[0].Children[0]);
            Point sample = new(body.X + 4, body.Y + body.Height / 2);
            Pixel rest = ui.Capture()[(int)sample.X, (int)sample.Y];
            Assert.IsLessThan(3, Pixel.Distance(Pixel.Of(fill), rest), $"{theme.Variant} {preset} resting container");
            Image initial = ui.Capture();
            int contentPixels = 0;
            for (int y = (int)icon.Y; y < (int)icon.Bottom; y++)
                for (int x = (int)icon.X; x < (int)icon.Right; x++)
                    if (Pixel.Distance(Pixel.Of(content), initial[x, y]) < 4) contentPixels++;
            Assert.IsGreaterThan(8, contentPixels, $"{theme.Variant} {preset} icon uses paired content color in world bounds {icon}");
            Point center = new(body.X + body.Width / 2, body.Y + body.Height / 2);
            ui.Window.Move(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
            Pixel hover = ui.Capture()[(int)sample.X, (int)sample.Y];
            Assert.IsLessThan(18, Pixel.Distance(Pixel.Of(fill), hover), $"{theme.Variant} {preset} hover retains its color group");
            ui.Window.Down(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(45));
            Pixel held = ui.Capture()[(int)sample.X, (int)sample.Y];
            Assert.IsLessThan(40, Pixel.Distance(Pixel.Of(fill), held), $"{theme.Variant} {preset} press retains its color group");
            ui.Window.Up(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(45));
            Pixel releaseMid = ui.Capture()[(int)sample.X, (int)sample.Y];
            Assert.IsLessThan(40, Pixel.Distance(Pixel.Of(fill), releaseMid), $"{theme.Variant} {preset} ripple release midpoint");
        }
    }

    [TestMethod]
    public void ExtendedFabHasVisibleLeadingIconAndMouseKeyboardAndSemanticActivation()
    {
        int calls = 0;
        Node fab = MaterialUI.ExtendedFab("Compose", Glyphs.Add, () => calls++);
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
    public void ExpressiveExtendedFabVariantsUsePinnedDimensionsAndTypographyMetrics()
    {
        // Source: FloatingActionButton.kt: MediumExtendedFabIconPadding = 12.dp, LargeExtendedFabIconPadding = 16.dp and
        // mediumExtendedFabShape = ShapeDefaults.LargeIncreased (20).
        (MaterialFab.ExtendedFabSize Size, float Height, float Icon, float Inset, float Gap, float TypeHeight, float Corner)[] variants =
        [
            (MaterialFab.ExtendedFabSize.Small, 56, 24, 16, 8, 24, 16),
            (MaterialFab.ExtendedFabSize.Medium, 80, 28, 26, 12, 28, 20),
            (MaterialFab.ExtendedFabSize.Large, 96, 32, 28, 16, 32, 28),
        ];
        foreach (var v in variants)
        {
            Node fab = MaterialUI.ExtendedFab("Create", Glyphs.Add, static () => { }, v.Size);
            using var ui = UITest.Mount(() => Column(fab), new Size(320, 140));
            Node body = fab.Children[0].Children[1];
            Node icon = body.Children[0].Children[0];
            Node text = body.Children[0].Children[1];
            Assert.AreEqual(v.Height, body.Bounds.Height, .01f);
            Assert.AreEqual(v.Corner, ContainerCorner(ui, body), .01f, $"{v.Size}: container corner");
            Assert.IsGreaterThanOrEqualTo(v.Height, body.Bounds.Width);
            Assert.AreEqual(v.Icon, icon.Bounds.Width, .01f);
            Assert.AreEqual(v.Icon, icon.Bounds.Height, .01f);
            Assert.AreEqual(v.Inset, icon.Bounds.X - body.Bounds.X, .5f);
            Assert.AreEqual(v.Gap, text.Bounds.X - icon.Bounds.Right, .5f);
            Assert.IsTrue(text.Bounds.Height <= v.TypeHeight, $"text role line height should fit expected token for {v.Size}");
            Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Create").Role);
        }
    }

    [TestMethod]
    public void ControlledExtendedFabAnimatesAndReversesContinuously()
    {
        AppTheme.ReducesMotion = false;
        var expansion = new MaterialFab.ExtendedFabExpansion();
        int calls = 0;
        Node fab = MaterialUI.ExtendedFab("Create", Glyphs.Add, () => calls++, MaterialFab.ExtendedFabSize.Small, expansion);
        using var ui = UITest.Mount(() => Column(fab), new Size(220, 100));
        Node body = fab.Children[0].Children[1];
        Node label = body.Children[0].Children[1];
        float fullWidth = body.Bounds.Width;
        Assert.AreEqual(1, label.GroupOpacity, .01f);
        expansion.Expanded = false;
        ui.Window.Frame();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(8));
        float collapsedMid = body.Bounds.Width;
        float collapseAlpha = label.GroupOpacity;
        Assert.IsTrue(collapsedMid < fullWidth && collapsedMid > 56, $"collapse first sample {collapsedMid}");
        Assert.IsTrue(collapseAlpha > 0 && collapseAlpha < 1, $"collapse alpha {collapseAlpha}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(8));
        float collapsedLater = body.Bounds.Width;
        Assert.IsTrue(collapsedLater < collapsedMid && collapsedLater > 56, $"collapse later sample {collapsedLater}");
        float atReverse = body.Bounds.Width;
        float alphaAtReverse = label.GroupOpacity;
        expansion.Expanded = true;
        Assert.AreEqual(atReverse, body.Bounds.Width, .1f, "reversal begins at current width");
        Assert.AreEqual(alphaAtReverse, label.GroupOpacity, .01f, "label alpha is continuous at reversal");
        ui.Window.Frame();
        List<float> reverseSamples = [];
        List<float> reverseAlphas = [];
        foreach (int ms in new[] { 8, 24, 48, 80, 120, 160 })
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(ms));
            reverseSamples.Add(body.Bounds.Width);
            reverseAlphas.Add(label.GroupOpacity);
        }
        Assert.IsTrue(reverseSamples.Any(w => w > 56 && w < fullWidth), $"reverse samples: {string.Join(",", reverseSamples)}");
        Assert.IsTrue(reverseAlphas.Any(a => a > 0 && a < 1), $"reverse alpha samples: {string.Join(",", reverseAlphas)}");
        Assert.IsTrue(reverseSamples.Skip(4).Any(w => w > collapsedLater), $"reverse should recover after spring inertia: {string.Join(",", reverseSamples)}");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.AreEqual(fullWidth, body.Bounds.Width, .1f);
        Assert.AreEqual(1, label.GroupOpacity, .01f);
    }

    [TestMethod]
    public void ControlledExtendedFabKeepsKeyboardFocusAndActivation()
    {
        var expansion = new MaterialFab.ExtendedFabExpansion(); int calls = 0;
        Node fab = MaterialUI.ExtendedFab("Create", Glyphs.Add, () => calls++, MaterialFab.ExtendedFabSize.Small, expansion);
        using var ui = UITest.Mount(() => Column(fab), new Size(220, 100));
        Assert.IsTrue(ui.Tab()); expansion.Expanded = false; ui.RunUntilIdle();
        Assert.IsTrue(fab.IsFocused);
        ui.Window.KeyDown(Fuju.Key.Enter); ui.Window.KeyUp(Fuju.Key.Enter);
        Assert.AreEqual(1, calls);
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Create").Role);
    }

    [TestMethod]
    public void ControlledExtendedFabReducedMotionSnapsToCollapsedEndpoint()
    {
        AppTheme.ReducesMotion = true;
        var expansion = new MaterialFab.ExtendedFabExpansion();
        Node fab = MaterialUI.ExtendedFab("Create", Glyphs.Add, static () => { }, MaterialFab.ExtendedFabSize.Small, expansion);
        using var ui = UITest.Mount(() => Column(fab), new Size(220, 100)); Node body = fab.Children[0].Children[1];
        expansion.Expanded = false; ui.RunUntilIdle(); ui.Window.Frame();
        Assert.AreEqual(56, body.Bounds.Width, .1f);
        Assert.AreEqual(0, body.Children[0].Children[1].GroupOpacity, .01f);
    }

    [TestMethod]
    public void ControlledExtendedFabTracksScrollAndMirrorsInRtl()
    {
        var expansion = new MaterialFab.ExtendedFabExpansion();
        AppTheme.ReducesMotion = true;
        ScrollViewNode scroll = ScrollView(Column(Enumerable.Range(0, 20).Select(i => Text($"Line {i}")).ToArray()), ScrollAxes.Vertical).Height(100);
        Node fab = MaterialUI.ExtendedFab("Create", Glyphs.Add, static () => { }, MaterialFab.ExtendedFabSize.Small, expansion);
        using (var ui = UITest.Mount(() => Column(fab, scroll), new Size(220, 220)))
        {
            scroll.OnScroll(e => expansion.Expanded = e.DeltaY < 0);
            Assert.IsTrue(ui.Focus(fab));
            float expandedWidth = fab.Children[0].Children[1].Bounds.Width;
            ui.Scroll(scroll, 0, 48); ui.RunUntilIdle();
            Assert.IsGreaterThan(0, scroll.ScrollOffset.Y);
            Assert.IsFalse(expansion.Expanded);
            Assert.AreEqual(56, fab.Children[0].Children[1].Bounds.Width, .1f);
            Assert.AreEqual(0, fab.Children[0].Children[1].Children[0].Children[1].GroupOpacity, .01f);
            Assert.IsTrue(fab.IsFocused);
            ui.Scroll(scroll, 0, -48); ui.RunUntilIdle();
            Assert.AreEqual(0, scroll.ScrollOffset.Y, .1f);
            Assert.IsTrue(expansion.Expanded);
            Assert.AreEqual(expandedWidth, fab.Children[0].Children[1].Bounds.Width, .1f);
            Assert.AreEqual(1, fab.Children[0].Children[1].Children[0].Children[1].GroupOpacity, .01f);
            Assert.IsTrue(fab.IsFocused);
        }

        using var rtl = UITest.Mount(() => Column(MaterialUI.ExtendedFab("Create", Glyphs.Add, static () => { }, MaterialFab.ExtendedFabSize.Small).Direction(LayoutDirection.RightToLeft)), new Size(220, 100));
        Node bodyRtl = rtl.Root.Children[0].Children[0].Children[1];
        Rect bounds = UITest.BoundsOf(bodyRtl), icon = UITest.BoundsOf(bodyRtl.Children[0].Children[0]);
        Assert.AreEqual(16, bounds.Right - icon.Right, .5f);
    }

    [TestMethod]
    public void ControlledExtendedFabUnmountsSubscriptionsAndRemountsAtLatestTarget()
    {
        var expansion = new Signal<bool>(true);
        var mounted = new Signal<bool>(true);
        Node fab = MaterialUI.ExtendedFab("Create", Glyphs.Add, static () => { }, MaterialFab.ExtendedFabSize.Small, () => expansion.Value);
        using var ui = UITest.Mount(() => Column(Dynamic(() => mounted.Value ? fab : Spacer().Width(1).Height(1))), new Size(220, 100));
        mounted.Value = false; ui.RunUntilIdle();
        expansion.Value = false; ui.RunUntilIdle();
        mounted.Value = true; ui.RunUntilIdle();
        Node body = fab.Children[0].Children[1];
        Assert.AreEqual(56, body.Bounds.Width, .1f);
        Assert.AreEqual(0, body.Children[0].Children[1].GroupOpacity, .01f);
    }

    [TestMethod]
    public void NarrowExpressiveLabelsStayWithinRoundedClippedSurfaceInBothDirections()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            Node fab = MaterialUI.ExtendedFab("A label that cannot fit", Glyphs.Add, static () => { }, MaterialFab.ExtendedFabSize.Small).Direction(direction);
            using var ui = UITest.Mount(() => Column(fab), new Size(84, 90));
            Node body = fab.Children[0].Children[1];
            Assert.IsTrue(body.ClipsContent);
            Assert.IsLessThanOrEqualTo(84, body.Bounds.Width);
            Rect b = UITest.BoundsOf(body), t = UITest.BoundsOf(body.Children[0].Children[1]);
            Assert.IsTrue(t.X >= b.X - .1f && t.Right <= b.Right + .1f, $"label bounds {t}, surface {b}, direction {direction}");
        }
    }

    [TestMethod]
    public void DisabledFabDoesNotActivateAndKeepsDisabledSemantics()
    {
        int calls = 0;
        Node fab = MaterialUI.Fab("Create", Glyphs.Add, () => calls++).Enabled(false);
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
        Node fab = MaterialUI.Fab("Create", Glyphs.Add, static () => { });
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
        Node fab = MaterialUI.Fab("Create", Glyphs.Add, static () => { });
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
        using (var ui = UITest.Mount(() => Column(MaterialUI.ExtendedFab("Compose", Glyphs.Add, static () => { })), new Size(240, 100)))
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
        using (var ui = UITest.Mount(() => Column(MaterialUI.ExtendedFab("Compose", Glyphs.Add, static () => { })).Direction(LayoutDirection.RightToLeft), new Size(240, 100)))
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
        Assert.Throws<ArgumentException>(() => MaterialUI.Fab(" ", Glyphs.Add, static () => { }));
    }

    [TestMethod]
    public void AShapedFabIsDrawnAsItsPolygon()
    {
        AppTheme.ReducesMotion = true;
        Node rounded = null!, heart = null!;
        using var ui = UITest.Mount(
            () => Row(
                    rounded = MaterialUI.Fab("Add", Glyphs.Search, static () => { }),
                    heart = MaterialUI.ShapedFab("Add", Glyphs.Search, static () => { }, MaterialShapes.Heart))
                .Gap(20).Padding(16).AlignItems(Align.Center).Theme(MaterialTheme.Light),
            new Size(260, 130));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        Assert.AreEqual(56f, heart.Bounds.Width, 0.5f, "a shaped FAB keeps the standard side");
        Assert.AreEqual(56f, heart.Bounds.Height, 0.5f);
        Assert.IsTrue(Painted(shot, heart, 28, 28), "the polygon is filled in the middle");
        Assert.IsFalse(Painted(shot, heart, 4, 4), "and leaves its square's corner clear");
        Assert.IsTrue(Painted(shot, rounded, 10, 10), "where a rounded FAB paints");
    }

    [TestMethod]
    public void AShapedFabTakesClicksInsideItsPolygonOnly()
    {
        // Source: Surface clips to its shape before it is made clickable, and a clipped layer takes a pointer only inside
        // its outline (OwnedLayer.isInLayer), so a click in the square's corner past the polygon does not reach it.
        AppTheme.ReducesMotion = true;
        int clicks = 0;
        Node heart = null!;
        using var ui = UITest.Mount(
            () => Column(heart = MaterialUI.ShapedFab("Add", Glyphs.Search, () => clicks++, MaterialShapes.Heart))
                .Padding(16).Theme(MaterialTheme.Light),
            new Size(120, 120));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(heart);

        void ClickAt(float x, float y)
        {
            var point = new Point(bounds.X + x, bounds.Y + y);
            ui.Window.Move(point);
            ui.Window.Down(point);
            ui.Window.Up(point);
            ui.RunUntilIdle();
        }

        ClickAt(3, 3);
        Assert.AreEqual(0, clicks, "the corner outside the heart is not the FAB's");
        ClickAt(28, 28);
        Assert.AreEqual(1, clicks, "its middle is");
    }

    [TestMethod]
    public void AShapedFabCastsItsShapesShadowAndRaisesItOnHover()
    {
        AppTheme.ReducesMotion = false;
        Node fab = null!;
        using var ui = UITest.Mount(
            () => Column(fab = MaterialUI.ShapedFab("Add", Glyphs.Search, static () => { }, MaterialShapes.Circle))
                .Padding(24).Theme(MaterialTheme.Light),
            new Size(140, 130));
        ui.RunUntilIdle();
        // Below the circle's lowest point, and under its square's corner, which a box's shadow would darken.
        int below() => ui.Capture()[(int)(fab.Bounds.X + 28), (int)(fab.Bounds.Bottom + 4)].R;
        int rest = below();
        Assert.IsTrue(rest < ui.Capture()[1, 1].R - 4, "the FAB casts a shadow at rest");
        Assert.IsFalse(Painted(ui.Capture(), fab, 54, 57), "of its circle, not of its square");

        ui.Window.Move(UITest.CenterOf(fab));
        ui.Window.Frame();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        int partway = below();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
        int hovered = below();
        Assert.IsTrue(rest > partway && partway > hovered, $"hover raises it to level 4 through a frame between ({rest}, {partway}, {hovered})");

        AppTheme.ReducesMotion = true;
        ui.Window.Move(new Point(2, 2));
        ui.Window.Frame();
        Assert.AreEqual(rest, below(), 1, "and leaving goes back to level 3");
    }

    [TestMethod]
    public void SteadyFramesWhileAShapedFabIsHoveredAllocateNothing()
    {
        Node fab = MaterialUI.ShapedFab("Add", Glyphs.Search, static () => { }, MaterialShapes.Cookie9Sided);
        using var ui = UITest.Mount(() => Column(fab).Padding(24), new Size(140, 130));
        ui.Hover(fab);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        for (int i = 0; i < 3; i++)
            ui.Window.Frame(TimeSpan.FromMilliseconds(16));

        Allocations.AssertNone(10, _ => ui.Window.Frame(TimeSpan.FromMilliseconds(16)), "steady frames with a hovered shaped FAB");
    }

    private static bool Painted(Image image, Node node, int x, int y)
    {
        Pixel background = image[1, 1];
        Pixel pixel = image[(int)node.Bounds.X + x, (int)node.Bounds.Y + y];
        return Math.Abs(pixel.R - background.R) > 4 || Math.Abs(pixel.G - background.G) > 4 ||
            Math.Abs(pixel.B - background.B) > 4;
    }

    [TestMethod]
    public void AnimatedFabKeepsItsSlotThroughExitThenReleasesFocusLayoutAndInput()
    {
        var visible = new Signal<bool>(true);
        int activations = 0;
        Node fab = MaterialUI.Fab("New", Glyphs.Add, () => activations++);
        Node animated = MaterialUI.AnimatedFab(fab, () => visible.Value);
        Node next = Text("Next");
        using var ui = UITest.Mount(() => Column(animated, next).AlignItems(Align.Start), new Size(240, 200));
        Assert.IsTrue(ui.Focus(fab));
        Rect full = UITest.BoundsOf(fab);
        visible.Value = false;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Rect leaving = UITest.BoundsOf(fab);
        Assert.IsTrue(leaving.Width > 0 && leaving.Width < full.Width);
        Assert.AreEqual(full.Right, leaving.Right, 1);
        Assert.AreEqual(full.Bottom, leaving.Bottom, 1);
        Assert.AreEqual(full.Bottom, UITest.BoundsOf(next).Y);
        ui.RunAnimations();
        Assert.AreEqual(0, UITest.BoundsOf(animated).Height);
        Assert.AreEqual(0, UITest.BoundsOf(next).Y);
        Assert.IsFalse(fab.IsFocused);
        Assert.ThrowsExactly<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "New"));
        ui.Window.Click(new Point(28, 28));
        Assert.AreEqual(0, activations);

        visible.Value = true;
        ui.RunAnimations();
        Assert.AreEqual(full, UITest.BoundsOf(fab));
        ui.Click(fab);
        Assert.AreEqual(1, activations);
    }

    [TestMethod]
    public void AnimatedFabReversesFromItsCurrentTransformAndMirrorsTheEndPivot()
    {
        var visible = new Signal<bool>(false);
        Node fab = MaterialUI.LargeFab("Add", Glyphs.Add, static () => { });
        Node slot = MaterialUI.AnimatedFab(fab, () => visible.Value, verticalAlignment: Align.Start, targetScale: .4f);
        using var ui = UITest.Mount(() => Column(slot).AlignItems(Align.Start).Direction(LayoutDirection.RightToLeft),
            new Size(240, 180));
        Assert.AreEqual(0, UITest.BoundsOf(slot).Height);
        visible.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Rect entering = UITest.BoundsOf(fab);
        Assert.IsTrue(entering.Width > 96 * .4f && entering.Width < 96);
        Assert.AreEqual(UITest.BoundsOf(slot).Left, entering.Left, 1);
        Assert.AreEqual(UITest.BoundsOf(slot).Top, entering.Top, 1);
        visible.Value = false;
        ui.RunUntilIdle();
        Assert.AreEqual(entering.Width, UITest.BoundsOf(fab).Width, .1f);
        ui.RunAnimations();
        Assert.AreEqual(0, UITest.BoundsOf(slot).Height);
    }

    [TestMethod]
    public void AnimatedFabSnapsAndPreservesTheCallersEnabledStateUnderReducedMotion()
    {
        AppTheme.ReducesMotion = true;
        var visible = new Signal<bool>(false);
        Node fab = MaterialUI.Fab("Save", Glyphs.Add, static () => { }).Enabled(false);
        Node slot = MaterialUI.AnimatedFab(fab, () => visible.Value);
        using var ui = UITest.Mount(() => Column(slot), new Size(240, 180));
        Assert.AreEqual(0, UITest.BoundsOf(slot).Height);
        visible.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(56, UITest.BoundsOf(slot).Height);
        Assert.IsFalse(fab.IsEffectivelyEnabled);
        visible.Value = false;
        ui.RunUntilIdle();
        Assert.AreEqual(0, UITest.BoundsOf(slot).Height);
    }

    [TestMethod]
    public void StandaloneToggleFabKeepsOneAccessibleButtonAndRespondsToExternalChanges()
    {
        var selected = new Signal<bool>(false);
        int calls = 0;
        var fab = MaterialUI.ToggleFab(() => selected.Value, value => { calls++; selected.Value = value; },
            "Edit", Glyphs.Add, Glyphs.Close, MaterialFabMenuSize.Large);
        using var ui = UITest.Mount(() => Column(fab).AlignItems(Align.Start).Theme(MaterialTheme.Light), new Size(240, 180));
        AccessibleElement button = ui.FindAccessible(SemanticRole.Button, "Edit");
        Assert.AreEqual(false, button.Toggled);
        Assert.IsNull(button.Expanded);
        Assert.AreEqual(96, button.Bounds.Width);
        ui.PerformAccessibilityAction(button, SemanticAction.Click);
        Assert.IsTrue(selected.Value);
        Assert.AreEqual(1, calls);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Assert.IsTrue(fab.CheckedProgress is > 0 and < 1);
        ui.RunAnimations();
        AccessibleElement active = ui.FindAccessible(SemanticRole.Button, "Edit");
        Assert.AreSame(button.Node, active.Node);
        Assert.AreEqual(true, active.Toggled);
        Assert.AreEqual(96, UITest.BoundsOf(fab).Width);
        Assert.AreEqual(56, active.Bounds.Width);
        Assert.AreEqual(UITest.BoundsOf(fab).Right, active.Bounds.Right);
        Assert.AreEqual(UITest.BoundsOf(fab).Top, active.Bounds.Top);
        selected.Value = false;
        ui.RunAnimations();
        Assert.AreEqual(1, calls);
        Assert.AreEqual(96, UITest.BoundsOf(fab.Button).Width);
        Assert.IsTrue(ui.Focus(fab.Button));
        Assert.IsTrue(ui.Press(Key.Space));
        Assert.IsTrue(selected.Value);
        Assert.AreEqual(2, calls);
    }

    [TestMethod]
    public void ToggleFabMirrorsItsPivotAndUsesThePairedPaletteWithoutMotion()
    {
        AppTheme.ReducesMotion = true;
        var selected = new Signal<bool>(true);
        var fab = MaterialUI.ToggleFab(() => selected.Value, value => selected.Value = value, "Pin",
            Glyphs.Add, Glyphs.Close, MaterialFabMenuSize.Medium, checkedContainerColor: MaterialColors.Tertiary,
            horizontalAlignment: Align.Start, verticalAlignment: Align.End);
        using var ui = UITest.Mount(() => Column(fab).AlignItems(Align.Start).Direction(LayoutDirection.RightToLeft)
            .Theme(MaterialTheme.Light), new Size(240, 160));
        Rect slot = UITest.BoundsOf(fab), button = UITest.BoundsOf(fab.Button);
        Assert.AreEqual(80, slot.Width);
        Assert.AreEqual(56, button.Width);
        Assert.AreEqual(slot.Right, button.Right);
        Assert.AreEqual(slot.Bottom, button.Bottom);
        Pixel fill = ui.Capture()[(int)button.Left + 12, (int)button.Top + 28];
        Assert.IsTrue(Pixel.Distance(fill, Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Tertiary))) < 3);
        ui.Click(fab.Button);
        Assert.AreEqual(0, fab.CheckedProgress);
        Assert.AreEqual(80, UITest.BoundsOf(fab.Button).Width);
    }

    [TestMethod]
    public void LargerFabMenuTogglesKeepTheirClosedBoxAndShrinkToItsTopEnd()
    {
        AppTheme.ReducesMotion = true;
        foreach ((MaterialFabMenuSize size, float side) in new[] { (MaterialFabMenuSize.Medium, 80f), (MaterialFabMenuSize.Large, 96f) })
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var expanded = new Signal<bool>(false);
            MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded.Value, value => expanded.Value = value,
                "More actions", Glyphs.Add, Glyphs.Close, size, MaterialUI.FabMenuItem("Create note", Glyphs.Add, static () => { }));
            using var ui = UITest.Mount(() => Column(menu).Direction(direction).Theme(MaterialTheme.Light), new Size(360, 300));
            ui.RunUntilIdle();
            Assert.AreEqual(side, menu.Toggle.Bounds.Width);
            ui.Click(menu.Toggle);
            ui.RunAnimations();
            Rect button = UITest.BoundsOf(menu.Toggle), box = UITest.BoundsOf(menu);
            Assert.AreEqual(56f, button.Width);
            Assert.AreEqual(56f, button.Height);
            Assert.AreEqual(side + 16f, box.Bottom - button.Y, "the menu still reserves the closed button's height");
            Assert.AreEqual(16f, direction == LayoutDirection.LeftToRight ? box.Right - button.Right : button.X - box.X);
            ui.Click(menu.Toggle);
            ui.RunAnimations();
            Assert.AreEqual(side, menu.Toggle.Bounds.Width);
        }
    }

    [TestMethod]
    public void FabMenuToggleIsOneButtonThatMorphsBetweenItsTwoStates()
    {
        var expanded = new Signal<bool>(false);
        MaterialFabMenuNode menu = MaterialUI.FabMenu(() => expanded.Value, value => expanded.Value = value,
            "More actions", Glyphs.Add, Glyphs.Close, MaterialUI.FabMenuItem("Create note", Glyphs.Add, static () => { }));
        Theme theme = MaterialTheme.Light;
        using var ui = UITest.Mount(
            () => Column(menu).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(theme), new Size(360, 260));
        ui.RunUntilIdle();
        Node toggle = menu.Toggle;
                Pixel At(float dx, float dy)
        {
            Rect bounds = UITest.BoundsOf(toggle);
            return ui.Capture()[(int)(bounds.X + dx), (int)(bounds.Y + dy)];
        }
        float ShadowSigma()
        {
            float sigma = 0;
            foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
                sigma += shadow.Sigma;
            return sigma;
        }

        Assert.AreEqual(56, toggle.Bounds.Width, 0.01f);
        Assert.AreEqual(56, toggle.Bounds.Height, 0.01f);
        Assert.AreEqual(Pixel.Of(theme.Get(MaterialColors.PrimaryContainer)), At(6, 28), "collapsed, the container is primaryContainer");
        Assert.AreEqual(Pixel.Of(theme.Get(MaterialColors.PrimaryContainer)), At(6, 6), "a point inside the 16 px corner is the container's");
        Assert.AreEqual(Pixel.Of(theme.Get(MaterialColors.OnPrimaryContainer)), At(28, 28), "the icon is onPrimaryContainer");
        Assert.IsFalse(ui.FindAccessible(SemanticRole.Button, "More actions").Expanded == true);
        float rest = ShadowSigma();
        Assert.IsGreaterThan(0, rest, "the toggle casts the floating button's shadow");
        ui.Hover(toggle);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(rest, ShadowSigma(), 0.001f, "hovering does not change the toggle's elevation");

        ui.Click(toggle);
        Assert.IsTrue(expanded.Value);
        Assert.AreSame(toggle, menu.Toggle, "the same button stays through the change");
        Assert.AreSame(toggle, menu.Children[1]);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "More actions").Expanded == true);
        ui.Window.Move(new Point(1, 1));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Assert.IsTrue(menu.ExpansionProgress > 0 && menu.ExpansionProgress < 1, $"the morph is under way: {menu.ExpansionProgress}");
        Pixel between = At(6, 28);
        Assert.AreNotEqual(Pixel.Of(theme.Get(MaterialColors.PrimaryContainer)), between);
        Assert.AreNotEqual(Pixel.Of(theme.Get(MaterialColors.Primary)), between, "the container colour passes between its two ends");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.AreEqual(1, menu.ExpansionProgress, 0.001f);
        Assert.AreEqual(Pixel.Of(theme.Get(MaterialColors.Primary)), At(6, 28), "expanded, the container is primary");
        Assert.AreNotEqual(Pixel.Of(theme.Get(MaterialColors.Primary)), At(6, 6), "the corner is now 28 px, so this point is outside the circle");
        Assert.AreEqual(Pixel.Of(theme.Get(MaterialColors.OnPrimary)), At(28, 28), "the icon is onPrimary");
        Assert.AreEqual(56, toggle.Bounds.Width, 0.01f);

        ui.Click(toggle);
        Assert.IsFalse(expanded.Value, "the toggle lies over the room the items leave for it and takes the click");
    }

    [TestMethod]
    public void FabMenuItemKeepsItsStateLayerOnItsPill()
    {
        Node item = null!;
        Node menu = MaterialUI.FabMenu(() => true, static _ => { }, "More actions", Glyphs.Add, Glyphs.Close,
            after => item = MaterialUI.FabMenuItem("Create note", Glyphs.Add, static () => { })(after));
        using var ui = UITest.Mount(
            () => Column(menu).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(MaterialTheme.Light),
            new Size(360, 240));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(item);
        Color container = MaterialTheme.Light.Get(MaterialColors.PrimaryContainer);
        float radius = 0;
        foreach (Quad quad in ui.Scene.Quads)
            if (quad.Background == container && Near(quad.Bounds, bounds))
                radius = quad.CornerRadii.TopLeft;
        Assert.IsGreaterThanOrEqualTo(28, radius,
            "FabMenuBaselineTokens.ListItemContainerShape is CornerFull, so the item's container is a pill");
        Rect toggle = UITest.BoundsOf(((MaterialFabMenuNode)menu).Toggle);
        Assert.IsGreaterThan(0, ui.Scene.Shadows.Length, "the toggle casts its shadow");
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
            Assert.IsGreaterThanOrEqualTo(toggle.Y - 1, shadow.ShapeBounds.Y,
                "FloatingActionButtonMenuItem's Surface has no elevation, so no shadow lies at the item above the toggle");
    }

    private static bool Near(Rect a, Rect b) =>
        MathF.Abs(a.X - b.X) < 0.5f && MathF.Abs(a.Y - b.Y) < 0.5f &&
        MathF.Abs(a.Width - b.Width) < 0.5f && MathF.Abs(a.Height - b.Height) < 0.5f;
}

