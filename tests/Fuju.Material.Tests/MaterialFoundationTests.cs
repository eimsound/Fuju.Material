using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// The shared foundation the Material controls are built on: the composited state layer, the clipped ripple, the
/// Expressive focus ring and the theme's role application, through the public API only.
/// </summary>
[TestClass]
public sealed class MaterialFoundationTests
{
    private static readonly ColorToken Red = ColorToken.Define(Color.Rgb(255, 0, 0), Color.Rgb(255, 0, 0));

    private static readonly Action Noop = static () => { };

    [TestMethod]
    public void TrackingScalesWithTheRoleAndItsOwnEmphasizedVariant()
    {
        // Source: TypeScaleTokens.kt. The tracking in sp is the extra advance at the role's design size.
        Check(MaterialTypography.DisplayLarge, -0.2f);
        Check(MaterialTypography.DisplayLargeEmphasized, 0);
        Check(MaterialTypography.TitleMedium, 0.2f);
        Check(MaterialTypography.TitleMediumEmphasized, 0.15f);
        Check(MaterialTypography.BodyLarge, 0.5f);
        Check(MaterialTypography.BodyLargeEmphasized, 0.15f);
        Check(MaterialTypography.BodyMedium, 0.2f);
        Check(MaterialTypography.BodyMediumEmphasized, 0.25f);
        Check(MaterialTypography.LabelSmall, 0.5f);

        static void Check(TextStyleToken token, float tracking)
        {
            TextStyle role = MaterialTheme.Light.Get(token);
            Assert.AreEqual(tracking, role.LetterSpacing * role.Size, 0.0001f);
            Assert.AreEqual(role, MaterialTheme.Dark.Get(token));
        }
    }

    private static Node Button(out MaterialRipple ripple, Action? onClick = null)
    {
        ripple = new MaterialRipple(Red);
        Node button = ripple.Wrap(Stack().Width(80).Height(48));
        button.Background(Color.White).Clickable(onClick ?? Noop).TestId("button");
        return button;
    }

    private static void AssertPixel(Color expected, Pixel actual, string what)
    {
        Pixel want = Pixel.Of(expected);
        Assert.IsTrue(Pixel.Distance(want, actual) <= 1, $"{what}: expected {want.R},{want.G},{want.B},{want.A}; was {actual.R},{actual.G},{actual.B},{actual.A}");
    }

    [TestMethod]
    public void TheStateLayerAndRippleCompositeOverTheSurfaceAndAreClippedToTheShape()
    {
        Node button = Button(out _);
        using var ui = UITest.Mount(
            () => Column(button).Background(Color.White).Theme(MaterialTheme.Light),
            new Size(80, 48));

        ui.Hover(button);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16)); // the 15 ms hover state-layer fade
        Image hovered = ui.Capture();
        // Red at 0.08 over white: 255 * 0.92 = 234.6, rounded to 235.
        Assert.AreEqual(255, hovered[40, 24].R);
        Assert.AreEqual(235, hovered[40, 24].G, 1);
        Assert.AreEqual(235, hovered[40, 24].B, 1);
        AssertPixel(Color.White, hovered[1, 1], "the state layer is clipped by the rounded corner");

        ui.Window.Move(new Point(40, 24));
        ui.Window.Down(new Point(40, 24));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Image pressed = ui.Capture();
        // The 0.10 ripple over the 0.08 hover layer: 1 - (0.90 * 0.92) = 0.172 over white.
        Assert.AreEqual(255, pressed[40, 24].R);
        Assert.AreEqual(212, pressed[40, 24].G, 1);
        Assert.AreEqual(212, pressed[40, 24].B, 1);
        AssertPixel(Color.White, pressed[1, 1], "the ripple is clipped by the rounded corner");

        ui.Window.Up(new Point(40, 24));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Image released = ui.Capture();
        Assert.AreEqual(235, released[40, 24].G, 1, "the hover layer remains and the ripple has faded");
    }

    [TestMethod]
    public void AReleaseOutsideTheSurfaceDoesNotLeaveTheRippleBehind()
    {
        Node button = Button(out _);
        using var ui = UITest.Mount(
            () => Column(button).Background(Color.White).Theme(MaterialTheme.Light),
            new Size(200, 100));

        ui.Window.Move(new Point(40, 24));
        ui.Window.Down(new Point(40, 24));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        ui.Window.Move(new Point(150, 50));
        ui.RunUntilIdle();
        ui.Window.Up(new Point(150, 50));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));

        AssertPixel(Color.White, ui.Capture()[40, 24], "the release outside ends the press for good");
    }

    [TestMethod]
    public void WithCornersClipsATopRoundedShapeAndLeavesItsSquareCornersCovered()
    {
        var ripple = MaterialRipple.WithCorners(Red, new CornerRadii(4, 4, 0, 0));
        Node field = ripple.Wrap(Stack().Width(80).Height(48)).Background(Color.White);
        using var ui = UITest.Mount(
            () => Column(field).Background(Color.White).Theme(MaterialTheme.Light),
            new Size(80, 48));

        ui.Hover(field);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16)); // the 15 ms hover state-layer fade
        Image image = ui.Capture();
        AssertPixel(Color.White, image[0, 0], "the top-left corner is rounded");
        Assert.AreEqual(235, image[1, 47].G, 1, "the bottom-left corner is square and covered by the state layer");
    }

    [TestMethod]
    public void KeyboardFocusDrawsTheTwoToneExpressiveFocusRing()
    {
        using var insetRing = InsetFocusRing.Use();
        Node button = Button(out _);
        Theme focusTheme = MaterialTheme.Light.With(b => b.Set(MaterialColors.OnSecondary, Color.Black));
        using var ui = UITest.Mount(
            () => Column(button).Background(Color.White).Theme(focusTheme),
            new Size(80, 48));

        ui.Tab();
        Assert.IsTrue(button.IsFocusVisible);
        Image start = ui.Capture();
        AssertPixel(Color.White, start[1, 24], "no ring before its spring starts");
        ui.RunAnimations();
        Image image = ui.Capture();
        AssertPixel(MaterialTheme.Light.Get(MaterialColors.Secondary), image[1, 24], "the outer ring is secondary");
        AssertPixel(Color.Black, image[3, 24], "the inner ring is onSecondary");
        AssertPixel(Color.White, image[6, 24], "nothing is drawn inside the ring");
    }

    [TestMethod]
    public void KeyboardFocusDrawsComposesFocusLayerUnlessTheRingIsAskedFor()
    {
        // Source: Ripple.kt, RippleDefaults.ThemeConfiguration is OpacityFocusThemeConfiguration, which MaterialTheme and
        // MaterialExpressiveTheme leave in place; the inset ring is InsetFocusRingThemeConfiguration, an application's opt-in.
        Node button = Button(out _);
        using var ui = UITest.Mount(() => Column(button).Background(Color.White).Theme(MaterialTheme.Light), new Size(80, 48));
        ui.Tab();
        Assert.IsTrue(button.IsFocusVisible);
        ui.RunAnimations();
        Image image = ui.Capture();
        Color layer = Composite(Color.White, MaterialStateLayer.Over(Color.Rgb(255, 0, 0), MaterialStateLayer.Focus));
        AssertPixel(layer, image[1, 24], "no ring at the edge: the 0.10 focus layer covers it");
        AssertPixel(layer, image[40, 24], "and the middle");
    }

    private static Color Composite(Color bottom, Color top) => Color.Rgb(
        (byte)MathF.Round(((top.R * top.A) + (bottom.R * (1 - top.A))) * 255),
        (byte)MathF.Round(((top.G * top.A) + (bottom.G * (1 - top.A))) * 255),
        (byte)MathF.Round(((top.B * top.A) + (bottom.B * (1 - top.A))) * 255));

    [TestMethod]
    public void TheThemeAppliesMaterialRolesAndSystemHighContrastColours()
    {
        Assert.AreEqual(Color.Hex(0x6750A4), MaterialTheme.Light.Get(MaterialColors.Primary));
        Assert.AreEqual(Color.Hex(0xD0BCFF), MaterialTheme.Dark.Get(MaterialColors.Primary));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialTheme.Light.Get(ThemeColors.Foreground));
        Assert.AreEqual(MaterialTheme.Dark.Get(MaterialColors.OnSurface), MaterialTheme.Dark.Get(ThemeColors.Foreground));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Surface), MaterialTheme.Light.Get(ThemeColors.WindowBackground));

        var colours = new HighContrastColors(
            Color.Rgb(10, 10, 10), Color.Rgb(220, 220, 220), Color.Rgb(30, 30, 30), Color.Rgb(200, 200, 200),
            Color.Rgb(0, 120, 0), Color.Rgb(0, 0, 80), Color.Rgb(90, 90, 90), Color.Rgb(0, 200, 200));
        Theme highContrast = Theme.Create(ThemeVariant.HighContrast, highContrast: colours);
        Assert.AreEqual(colours.Highlight, highContrast.Get(MaterialColors.Primary));
        Assert.AreEqual(colours.HighlightText, highContrast.Get(MaterialColors.OnPrimary));
        Assert.AreEqual(colours.Window, highContrast.Get(MaterialColors.Surface));
        Assert.AreEqual(colours.WindowText, highContrast.Get(MaterialColors.OnSurface));

        Color layer = MaterialStateLayer.Over(Color.Rgb(255, 0, 0), MaterialStateLayer.Hover);
        Assert.AreEqual(1f, layer.R, 0.0001f);
        Assert.AreEqual(MaterialStateLayer.Hover, layer.A, 0.0001f, "a state layer keeps its colour and carries the alpha itself");
    }

    [TestMethod]
    public void ThemesInstalledThroughAppThemeReachControlsAsTheSystemChanges()
    {
        ThemeMode mode = AppTheme.Mode;
        Theme light = AppTheme.Light, dark = AppTheme.Dark;
        Color seed = Color.Hex(0x1B6D3A);
        try
        {
            // What an application does to follow the system with dynamic colour: install themes generated from the
            // system's accent and let the window pick the variant.
            AppTheme.Light = MaterialTheme.Expressive(seed, ThemeVariant.Light);
            AppTheme.Dark = MaterialTheme.Expressive(seed, ThemeVariant.Dark);
            AppTheme.Mode = ThemeMode.System;

            Theme? windowTheme = null;
            using UITest ui = UITest.Mount(() =>
            {
                windowTheme = AppWindow.Current.Theme;
                return Text("Material").Foreground(MaterialColors.Primary);
            }, new Size(200, 60));

            Assert.IsNotNull(windowTheme);
            MaterialColorScheme scheme = MaterialColorScheme.Expressive(seed, false);
            Assert.AreEqual(scheme.Primary, windowTheme!.Get(MaterialColors.Primary),
                "the window takes the installed theme's generated primary");
            Assert.IsFalse(windowTheme.IsDark, "following the system starts from the platform's light appearance");
        }
        finally
        {
            AppTheme.Light = light;
            AppTheme.Dark = dark;
            AppTheme.Mode = mode;
        }
    }

    [TestMethod]
    public void PressRippleGeometryFollowsRippleAnimation()
    {
        // material3-ripple 1.5.0, RippleAnimation.kt: a bounded press grows from 30% of the surface's largest dimension
        // to half its diagonal plus BoundedRippleExtraRadius, over 225 ms on FastOutSlowIn, its centre reaching the
        // shape's centre over the same time on a linear curve, fading in over 75 ms and out over 150 ms. The press layer
        // is the ripple alone: the uniform state layer covers hover, focus and drag, not press.
        Assert.AreEqual(0.3f, MaterialRipple.StartRadiusRatio);
        Assert.AreEqual(10f, MaterialRipple.BoundedExtraRadius);
        Assert.AreEqual(0.08f, MaterialStateLayer.Hover);
        Assert.AreEqual(0.1f, MaterialStateLayer.Focus);
        Assert.AreEqual(0.1f, MaterialStateLayer.Pressed);
        Assert.AreEqual(0.16f, MaterialStateLayer.Dragged);
    }

    [TestMethod]
    public void MaterialThemeRoleOverridesReachCoreAliasesWithoutInstallingTheDesign()
    {
        Design installed = AppTheme.Design;
        Color primary = Color.Hex(0x123456);
        Color onSurface = Color.Hex(0x654321);
        Theme theme = MaterialTheme.Light.With(b => b
            .Set(MaterialColors.Primary, primary)
            .Set(MaterialColors.OnSurface, onSurface));

        Assert.AreSame(installed, AppTheme.Design, "using Material presets in a subtree does not replace the application's design");
        Assert.AreEqual(primary, theme.Get(ThemeColors.Accent), "the core accent follows the Material primary override");
        Assert.AreEqual(onSurface, theme.Get(ThemeColors.Foreground), "core text follows the Material on-surface override");

        Theme generated = MaterialTheme.Expressive(Color.Hex(0x336699), ThemeVariant.Dark)
            .With(b => b.Set(MaterialColors.Primary, primary));
        Assert.AreEqual(primary, generated.Get(ThemeColors.Accent), "the generated preset keeps the same role link");
    }

    [TestMethod]
    public void ExplicitMaterialDesignInstallationAliasesCoreTokensAndKeepsHighContrastColours()
    {
        Design previous = AppTheme.Design;
        try
        {
            MaterialDesign.Install();
            Theme theme = Theme.Create(ThemeVariant.Light);
            Color primary = Color.Hex(0x123456);
            Theme overridden = theme.With(b => b.Set(MaterialColors.Primary, primary));
            Assert.AreEqual(primary, overridden.Get(ThemeColors.Accent));
            Assert.AreEqual(theme.Get(MaterialColors.OnSurface), theme.Get(ThemeColors.Foreground));
            Assert.AreEqual(Color.Hex(0x6750A4), theme.Get(ThemeColors.Accent));

            HighContrastColors system = new(
                Color.Black, Color.White, Color.Black, Color.White,
                Color.Rgb(0, 120, 0), Color.Rgb(0, 0, 255), Color.Rgb(128, 128, 128), Color.Rgb(0, 255, 255));
            Theme highContrast = Theme.Create(ThemeVariant.HighContrast, highContrast: system);
            Assert.AreEqual(system.WindowText, highContrast.Get(ThemeColors.Foreground));
        }
        finally
        {
            AppTheme.Design = previous;
        }
    }

    [TestMethod]
    public void TheCoresTextFieldTakesTheOutlinedTextFieldsOutlineRolesAndPadding()
    {
        // Source: OutlinedTextFieldTokens.OutlineColor and HoverOutlineColor; TextFieldDefaults.contentPaddingWithoutLabel.
        Design previous = AppTheme.Design;
        try
        {
            MaterialDesign.Install();
            TextEditorNode field = TextField("Core").Width(200);
            using var ui = UITest.Mount(() => Column(field).Padding(20).AlignItems(Align.Start).Theme(MaterialTheme.Light),
                new Size(260, 120));
            Rect bounds = UITest.BoundsOf(field);
            int x = (int)(bounds.Left + (bounds.Width / 2)), y = (int)bounds.Top;
            AssertPixel(MaterialTheme.Light.Get(MaterialColors.Outline), ui.Capture()[x, y], "the outline at rest");
            float glyph = float.MaxValue;
            foreach (var sprite in ui.Scene.MonoSprites)
                glyph = MathF.Min(glyph, sprite.Bounds.Left);
            Assert.IsTrue(glyph >= bounds.Left + 16 && glyph < bounds.Left + 19, $"the input is 16 in, its first glyph at {glyph - bounds.Left}");
            ui.Hover(field);
            ui.RunAnimations();
            AssertPixel(MaterialTheme.Light.Get(MaterialColors.OnSurface), ui.Capture()[x, y], "the outline under the pointer");
        }
        finally
        {
            AppTheme.Design = previous;
        }
    }

    [TestMethod]
    public void APointerClickAndSpaceActivateTheWrappedControl()
    {
        int clicks = 0;
        Node button = Button(out _, () => clicks++);
        using var ui = UITest.Mount(
            () => Column(button).Background(Color.White).Theme(MaterialTheme.Light),
            new Size(80, 48));

        ui.Click(button);
        Assert.AreEqual(1, clicks);

        ui.Tab();
        Assert.IsTrue(button.IsFocusVisible);
        ui.Window.KeyDown(Key.Space);
        Assert.IsTrue(button.IsPressed);
        ui.Window.KeyUp(Key.Space);
        Assert.IsFalse(button.IsPressed);
        Assert.AreEqual(2, clicks);
    }

    [TestMethod]
    public void AnOpaqueContentIsTintedByTheIndicationDrawnOverIt()
    {
        var ripple = new MaterialRipple(Red);
        Node block = Stack().Width(80).Height(48).Background(Color.White);
        Node surface = ripple.Wrap(Stack(block)).Background(Color.Black).Clickable(Noop).TestId("surface");
        using var ui = UITest.Mount(() => Column(surface).Background(Color.Black), new Size(80, 48));

        ui.Hover(surface);
        Image start = ui.Capture();
        // The 15 ms hover fade starts at zero: the opaque content is white at the first frame.
        AssertPixel(Color.White, start[40, 24], "before the hover fade starts");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image hovered = ui.Capture();
        // Red at 0.08 over the opaque white content, drawn over it rather than under it.
        Assert.AreEqual(235, hovered[40, 24].G, 1, "the hover layer is over the content");
        Assert.AreEqual(235, hovered[40, 24].B, 1);

        ui.Window.Move(new Point(40, 24));
        ui.Window.Down(new Point(40, 24));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image pressed = ui.Capture();
        // The 0.10 press ripple over the 0.08 hover layer: 1 - (0.90 * 0.92) = 0.172 over white.
        Assert.AreEqual(212, pressed[40, 24].G, 1, "the press ripple is over the content too");
    }

    [TestMethod]
    public void TheMostRecentHoverOrFocusWinsTheStateLayer()
    {
        using var insetRing = InsetFocusRing.Use();
        var ripple = new MaterialRipple(Red);
        Node block = Stack().Width(80).Height(48).Background(Color.White);
        Node surface = ripple.Wrap(Stack(block)).Background(Color.Black).Clickable(Noop).TestId("surface");
        using var ui = UITest.Mount(() => Column(surface).Background(Color.Black), new Size(80, 48));

        ui.Hover(surface);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(235, ui.Capture()[40, 24].G, 1, "hover is the most recent interaction");

        ui.Unhover();
        Assert.AreEqual(235, ui.Capture()[40, 24].G, 1, "the 15 ms hover exit starts from the full layer");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(255, ui.Capture()[40, 24].G, 1, "and reaches zero at 15 ms");

        ui.Hover(surface);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Tab();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(242, ui.Capture()[40, 24].G, 2, "focus entered last: its 45 ms fade to the inset-ring layer is partial at 16 ms");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(34));
        Assert.AreEqual(255, ui.Capture()[40, 24].G, 1, "and complete at 45 ms");

        ui.Unhover();
        ui.Hover(surface);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(235, ui.Capture()[40, 24].G, 1, "hover entered again and wins over the still-focused ring");

        ui.Unhover();
        Assert.AreEqual(235, ui.Capture()[40, 24].G, 1, "leaving hover while focused starts from the hover layer");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(50));
        Assert.AreEqual(255, ui.Capture()[40, 24].G, 1, "and fades to the focus layer over 45 ms");
    }

    [TestMethod]
    public void ATapKeepsItsRippleFullUntilItsRadiusFinishesThenFades()
    {
        var ripple = new MaterialRipple(Red);
        Node block = Stack().Width(80).Height(48).Background(Color.White);
        Node surface = ripple.Wrap(Stack(block)).Background(Color.Black).Clickable(Noop);
        using var ui = UITest.Mount(() => Column(surface).Background(Color.Black), new Size(80, 48));
        var center = new Point(40, 24);

        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        ui.Window.Pointer(new PointerEvent(PointerEventKind.Down, center, PointerButton.Primary) { PointerType = PointerType.Touch, ClickCount = 1 });
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        ui.Window.Pointer(new PointerEvent(PointerEventKind.Up, center, PointerButton.Primary) { PointerType = PointerType.Touch, ClickCount = 1 });
        ui.RunUntilIdle();

        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(230, ui.Capture()[40, 24].G, 2, "the full press ripple remains visible after touch release, with no stale mouse-hover layer");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(242, ui.Capture()[40, 24].G, 2, "the released ripple fades over its own lifecycle");
    }

    [TestMethod]
    public void TheFocusRingAnimatesOutWhenFocusLeaves()
    {
        using var insetRing = InsetFocusRing.Use();
        Node button = Button(out _);
        Theme focusTheme = MaterialTheme.Light.With(b => b.Set(MaterialColors.OnSecondary, Color.Black));
        using var ui = UITest.Mount(
            () => Column(button).Background(Color.White).Theme(focusTheme),
            new Size(80, 48));

        ui.Tab();
        ui.RunAnimations();
        AssertPixel(MaterialTheme.Light.Get(MaterialColors.Secondary), ui.Capture()[1, 24], "the ring is full while focused");

        ui.WindowFocused = false;
        AssertPixel(MaterialTheme.Light.Get(MaterialColors.Secondary), ui.Capture()[1, 24], "the unfocus spring starts from the full ring");
        ui.RunAnimations();
        AssertPixel(Color.White, ui.Capture()[1, 24], "the ring animates out");
    }

    private static Node Driven(MaterialRipple ripple, float size, out Node root)
    {
        StackLayout stack = Stack().Width(80).Height(80).AlignItems(Align.Center);
        Node surface = ripple.Wrap(Stack().Width(size).Height(size), stack);
        stack.Add(surface);
        stack.Background(Color.White).Clickable(Noop).TestId("root");
        root = stack;
        return surface;
    }

    [TestMethod]
    public void APressThatStartsWhileAnotherIsHeldEndsIt()
    {
        // Source: material3-ripple, ripple/CommonRipple.kt, CommonRippleNode.addRipple: "Finish existing ripples".
        var ripple = new MaterialRipple(Red, MaterialCorners.None);
        Driven(ripple, 80, out Node root);
        using var ui = UITest.Mount(() => Column(root).Background(Color.White).Theme(MaterialTheme.Light), new Size(80, 80));

        ui.RunUntilIdle();
        ripple.Press(new Point(40, 40));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        ripple.Press(new Point(40, 40));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        // One 0.10 ripple over white is 230; two held together would be 1 - 0.9 * 0.9 = 0.19, 207.
        Assert.AreEqual(230, ui.Capture()[40, 40].G, 1, "the first press was ended when the second started");
    }

    [TestMethod]
    public void TheLayersTakeTheirAlphaFromTheStateAloneWhateverTheContentColoursOwn()
    {
        // Source: material3-ripple, ripple/Ripple.kt, RippleNode.drawStateLayers: config.color().copy(alpha = alpha).
        ColorToken translucent = ColorToken.Define(Color.Rgb(255, 0, 0).WithAlpha(0.5f), Color.Rgb(255, 0, 0).WithAlpha(0.5f));
        var ripple = new MaterialRipple(translucent, MaterialCorners.None);
        Node button = ripple.Wrap(Stack().Width(80).Height(48)).Background(Color.White).Clickable(Noop);
        using var ui = UITest.Mount(() => Column(button).Background(Color.White).Theme(MaterialTheme.Light), new Size(80, 48));

        ui.Hover(button);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(235, ui.Capture()[40, 24].G, 1, "the hover layer is 0.08 of the hue, not 0.08 of its 0.5");

        ui.Window.Move(new Point(40, 24));
        ui.Window.Down(new Point(40, 24));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(212, ui.Capture()[40, 24].G, 1, "and the ripple is 0.10 of it over that");
    }

    [TestMethod]
    public void TheInsetRingIsAWholePixelWideFromItsFirstFrame()
    {
        // Source: material3-ripple, ripple/Border.kt, BorderLogic.strokeWidthPx and strokeInsetPx round up to whole pixels.
        using var insetRing = InsetFocusRing.Use();
        var ripple = new MaterialRipple(Red, MaterialCorners.None);
        Node button = ripple.Wrap(Stack().Width(80).Height(48)).Background(Color.White).Clickable(Noop);
        Theme focusTheme = MaterialTheme.Light.With(b => b.Set(MaterialColors.OnSecondary, Color.Black));
        using var ui = UITest.Mount(() => Column(button).Background(Color.White).Theme(focusTheme), new Size(80, 48));

        ui.Tab();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(8));
        Image image = ui.Capture();
        AssertPixel(MaterialTheme.Light.Get(MaterialColors.Secondary), image[0, 24], "the outer band is one whole pixel");
        AssertPixel(Color.Black, image[1, 24], "the inner band is one whole pixel, one pixel in");
        AssertPixel(Color.White, image[2, 24], "and nothing is further in yet");
    }

    [TestMethod]
    public void AnUnboundedRippleStartsAtTheCentreAndIsNotClippedToTheSurface()
    {
        // Source: material3-ripple, ripple/CommonRipple.kt, addRipple (the origin is null when unbounded) and
        // ripple/RippleAnimation.kt, draw (no clipRect when unbounded); ripple/Ripple.kt, drawStateLayers likewise.
        var ripple = new MaterialRipple(Red, MaterialCorners.None) { Bounded = false, Radius = 30 };
        Driven(ripple, 40, out Node root); // the 40 px surface is at 20..60 of the 80 px root
        using var ui = UITest.Mount(() => Column(root).Background(Color.White).Theme(MaterialTheme.Light), new Size(80, 80));

        ui.Hover(root);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image hovered = ui.Capture();
        Assert.AreEqual(235, hovered[40, 40].G, 1, "the state layer at the centre");
        Assert.AreEqual(235, hovered[14, 40].G, 1, "and 26 px from it, past the surface's edge, inside the 30 px radius");
        Assert.AreEqual(235, hovered[21, 21].G, 1, "a square surface's corner is inside the circle");
        AssertPixel(Color.White, hovered[6, 40], "34 px from the centre is outside the circle");
        ui.Unhover();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));

        ripple.Press(new Point(2, 2));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(8));
        Image started = ui.Capture();
        // The start radius is 0.3 * 40 = 12 px about the centre, whatever the press point.
        Assert.IsTrue(started[40, 40].G < 255, "the ripple starts at the centre");
        AssertPixel(Color.White, started[23, 23], "not at the press point");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Image grown = ui.Capture();
        Assert.AreEqual(230, grown[14, 40].G, 1, "it grows to the given radius, past the surface");
        AssertPixel(Color.White, grown[6, 40], "and no further");
    }

    [TestMethod]
    public void InvalidateOverlaysRepaintsAShapeThatMovedWithoutATrackedRead()
    {
        float radius = 24;
        var ripple = new MaterialRipple(Red) { Shape = () => new CornerRadii(radius) };
        Node button = ripple.Wrap(Stack().Width(80).Height(48)).Background(Color.White).Clickable(Noop);
        using var ui = UITest.Mount(() => Column(button).Background(Color.White).Theme(MaterialTheme.Light), new Size(80, 48));

        ui.Hover(button);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        AssertPixel(Color.White, ui.Capture()[1, 1], "the state layer is clipped by the rounded corner");

        radius = 0;
        ripple.InvalidateOverlays();
        ui.RunUntilIdle();
        Assert.AreEqual(235, ui.Capture()[1, 1].G, 1, "the squared corner is covered once the overlays are repainted");
    }
}
