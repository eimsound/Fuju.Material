using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// The five Material 3 Expressive momentary buttons, Small: their role pairs, 40-pixel visual inside a 48-pixel
/// target, 16-pixel label insets, leading icon, shape morph, state layers, focus, disabled treatment, pointer and touch
/// targets, and activation through the pointer, the keyboard and assistive technologies.
/// </summary>
[TestClass]
public sealed class MaterialButtonTests
{
    private static readonly Action Noop = static () => { };

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static Node Button(MaterialButtonVariant variant, string label = "Save", Action? onClick = null) => variant switch
    {
        MaterialButtonVariant.Elevated => MaterialUI.ElevatedButton(label, onClick ?? Noop),
        MaterialButtonVariant.Filled => MaterialUI.FilledButton(label, onClick ?? Noop),
        MaterialButtonVariant.FilledTonal => MaterialUI.FilledTonalButton(label, onClick ?? Noop),
        MaterialButtonVariant.Outlined => MaterialUI.OutlinedButton(label, onClick ?? Noop),
        _ => MaterialUI.TextButton(label, onClick ?? Noop),
    };

    private static Node VisualOf(Node button) => button.Children[0];

    private static Color Container(MaterialButtonVariant variant) => variant switch
    {
        MaterialButtonVariant.Elevated => MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow),
        MaterialButtonVariant.Filled => MaterialTheme.Light.Get(MaterialColors.Primary),
        MaterialButtonVariant.FilledTonal => MaterialTheme.Light.Get(MaterialColors.SecondaryContainer),
        _ => Color.Transparent,
    };

    private static Color Content(MaterialButtonVariant variant) => variant switch
    {
        MaterialButtonVariant.Elevated => MaterialTheme.Light.Get(MaterialColors.Primary),
        MaterialButtonVariant.Filled => MaterialTheme.Light.Get(MaterialColors.OnPrimary),
        MaterialButtonVariant.FilledTonal => MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer),
        MaterialButtonVariant.Outlined => MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant),
        _ => MaterialTheme.Light.Get(MaterialColors.Primary),
    };

    private static bool HasBackground(UITest ui, Node node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.Background == color && Near(quad.Bounds, bounds))
                return true;
        }

        return false;
    }

    private static bool HasBorder(UITest ui, Node node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.BorderColor == color && quad.BorderWidths.Left > 0 && Near(quad.Bounds, bounds))
                return true;
        }

        return false;
    }

    private static bool HasVisibleBackground(UITest ui, Node node)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.Background.A > 0 && Near(quad.Bounds, bounds))
                return true;
        }

        return false;
    }

    private static float BorderWidthOf(UITest ui, Node node)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.BorderColor.A > 0 && Near(quad.Bounds, bounds))
                return quad.BorderWidths.Left;
        }

        return 0;
    }

    private static bool HasTextColor(UITest ui, Node text, Color color)
    {
        Rect bounds = UITest.BoundsOf(text);
        foreach (MonoSprite sprite in ui.Scene.MonoSprites)
        {
            Rect b = sprite.Bounds;
            if (sprite.Color == color && b.X + b.Width > bounds.X && b.X < bounds.X + bounds.Width &&
                b.Y + b.Height > bounds.Y && b.Y < bounds.Y + bounds.Height)
                return true;
        }

        return false;
    }

    private static bool HasAnyBorder(UITest ui, Node node)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.BorderColor.A > 0 && (quad.BorderWidths.Left > 0 || quad.BorderWidths.Top > 0) && Near(quad.Bounds, bounds))
                return true;
        }

        return false;
    }

    private static (float Sigma, float Offset) ShadowsOf(UITest ui)
    {
        float sigma = 0;
        float offset = 0;
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
        {
            sigma += shadow.Sigma;
            offset += shadow.ShapeBounds.Y - shadow.Bounds.Y;
        }

        return (sigma, offset);
    }

    private static Node ToggleButton(MaterialButtonVariant variant, Signal<bool> state, string label = "Toggle",
        MaterialButtonShape shape = MaterialButtonShape.Round, MaterialButtonSize size = MaterialButtonSize.Small) => variant switch
    {
        MaterialButtonVariant.Elevated => MaterialUI.ElevatedToggleButton(label, () => state.Value, v => state.Value = v, shape: shape, size: size),
        MaterialButtonVariant.Filled => MaterialUI.FilledToggleButton(label, () => state.Value, v => state.Value = v, shape: shape, size: size),
        MaterialButtonVariant.FilledTonal => MaterialUI.FilledTonalToggleButton(label, () => state.Value, v => state.Value = v, shape: shape, size: size),
        _ => MaterialUI.OutlinedToggleButton(label, () => state.Value, v => state.Value = v, shape: shape, size: size),
    };

    private static Color ToggleContainer(MaterialButtonVariant variant, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Elevated => MaterialTheme.Light.Get(isChecked ? MaterialColors.Primary : MaterialColors.SurfaceContainerLow),
        MaterialButtonVariant.Filled => MaterialTheme.Light.Get(isChecked ? MaterialColors.Primary : MaterialColors.SurfaceContainer),
        MaterialButtonVariant.FilledTonal => MaterialTheme.Light.Get(isChecked ? MaterialColors.Secondary : MaterialColors.SecondaryContainer),
        _ => MaterialTheme.Light.Get(MaterialColors.InverseSurface),
    };

    private static Color ToggleContent(MaterialButtonVariant variant, bool isChecked) => variant switch
    {
        MaterialButtonVariant.Elevated => MaterialTheme.Light.Get(isChecked ? MaterialColors.OnPrimary : MaterialColors.Primary),
        MaterialButtonVariant.Filled => MaterialTheme.Light.Get(isChecked ? MaterialColors.OnPrimary : MaterialColors.OnSurfaceVariant),
        MaterialButtonVariant.FilledTonal => MaterialTheme.Light.Get(isChecked ? MaterialColors.OnSecondary : MaterialColors.OnSecondaryContainer),
        _ => MaterialTheme.Light.Get(isChecked ? MaterialColors.InverseOnSurface : MaterialColors.OnSurfaceVariant),
    };

    private static bool Near(Rect a, Rect b) =>
        MathF.Abs(a.X - b.X) < 0.5f && MathF.Abs(a.Y - b.Y) < 0.5f &&
        MathF.Abs(a.Width - b.Width) < 0.5f && MathF.Abs(a.Height - b.Height) < 0.5f;

    private static Color Over(Color top, Color bottom) => new(
        (top.R * top.A) + (bottom.R * (1 - top.A)),
        (top.G * top.A) + (bottom.G * (1 - top.A)),
        (top.B * top.A) + (bottom.B * (1 - top.A)),
        1);

    private static void AssertPixel(Color expected, Pixel actual, string what)
    {
        Pixel want = Pixel.Of(expected);
        Assert.IsTrue(
            Pixel.Distance(want, actual) <= 1,
            $"{what}: expected {want.R},{want.G},{want.B},{want.A}; was {actual.R},{actual.G},{actual.B},{actual.A}");
    }

    private static void Press(UITest ui, Point point)
    {
        ui.Window.Move(point);
        ui.Window.Down(point);
        ui.RunUntilIdle();
    }

    private static void Release(UITest ui, Point point)
    {
        ui.Window.Up(point);
        ui.RunUntilIdle();
    }

    private static void Touch(UITest ui, Point point)
    {
        var down = new PointerEvent(PointerEventKind.Down, point, PointerButton.Primary) { PointerType = PointerType.Touch, ClickCount = 1 };
        ui.Window.Pointer(down);
        ui.RunUntilIdle();
        var up = new PointerEvent(PointerEventKind.Up, point, PointerButton.Primary) { PointerType = PointerType.Touch, ClickCount = 1 };
        ui.Window.Pointer(up);
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void AKeyboardPressIgnoresAPointerOriginThatNeverBecameAPress()
    {
        int first = 0;
        int second = 0;
        Node a = MaterialUI.FilledButton("One", () => first++);
        Node b = MaterialUI.FilledButton("Two", () => second++);
        using var ui = UITest.Mount(() => Column(a, b).Padding(20), new Size(300, 300));

        // A holds the capture. A second pointer presses B's target ring: B records an origin but never becomes pressed.
        Point aCenter = UITest.CenterOf(a);
        ui.Window.Move(aCenter);
        ui.Window.Down(aCenter);
        ui.RunUntilIdle();
        Rect bBounds = UITest.BoundsOf(b);
        ui.Window.Move(new Point(bBounds.X + 2, bBounds.Y + 2));
        ui.Window.Down(new Point(bBounds.X + 2, bBounds.Y + 2));
        ui.RunUntilIdle();
        ui.Window.Up(aCenter);
        ui.RunUntilIdle();

        // Space now presses B from the keyboard. Its ripple must start at B's centre, not at the unmatched pointer.
        ui.Window.KeyDown(Key.Space);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
        int x = (int)bBounds.X + 5;
        int y = (int)bBounds.Y + 24;
        AssertPixel(
            MaterialTheme.Light.Get(MaterialColors.Primary),
            ui.Capture()[x, y],
            "the keyboard press ignores the unmatched pointer origin");
        ui.Window.KeyUp(Key.Space);
        ui.RunUntilIdle();
    }

    [TestMethod]
    public void TheFiveSizesUseTheirOfficialHeightPaddingIconTypeOutlineAndShapes()
    {
        (MaterialButtonSize Size, float Height, float Inset, float Vertical, float Icon, float Gap, float Square, float Pressed, float Outline, float Font, float Line)[] sizes =
        [
            (MaterialButtonSize.XSmall, 32, 12, 6, 20, 4, 12, 8, 1, 14, 20),
            (MaterialButtonSize.Small, 40, 16, 10, 20, 8, 12, 8, 1, 14, 20),
            (MaterialButtonSize.Medium, 56, 24, 16, 24, 8, 16, 12, 1, 16, 24),
            (MaterialButtonSize.Large, 96, 48, 32, 32, 12, 28, 16, 1, 24, 32),
            (MaterialButtonSize.XLarge, 136, 64, 48, 40, 16, 28, 16, 1, 32, 40),
        ];

        // Source: Button.kt, ButtonDefaults.outlinedButtonBorder: ButtonSmallTokens.OutlinedOutlineWidth (1) for every size.
        foreach ((MaterialButtonSize size, float height, float inset, float vertical, float iconSize, float gap, float squareCorner, float pressed, float outline, float font, float line) in sizes)
        {
            Node round = MaterialUI.OutlinedButton("Common button", Noop, Glyphs.Checkmark, size: size);
            Node squareButton = MaterialUI.OutlinedButton("Common button", Noop, Glyphs.Checkmark, shape: MaterialButtonShape.Square, size: size);
            using (var ui = UITest.Mount(() => Column(round).Padding(20), new Size(600, 400)))
            {
                Node visual = VisualOf(round);
                Node row = visual.Children[1];
                Node icon = row.Children[0];
                var label = (TextNode)row.Children[1];
                Assert.AreEqual(height, visual.Bounds.Height, 0.01f, $"{size}: container height");
                Assert.AreEqual(MathF.Max(height, MaterialButton.TouchTargetSize), round.Bounds.Height, 0.01f, $"{size}: target height");
                Assert.AreEqual(inset, icon.Bounds.X, 0.01f, $"{size}: start inset");
                Assert.AreEqual(vertical, icon.Bounds.Y, 0.01f, $"{size}: vertical inset");
                Assert.AreEqual(vertical, label.Bounds.Y, 0.01f, $"{size}: label vertical inset");
                Assert.AreEqual(iconSize, icon.Bounds.Width, 0.01f, $"{size}: icon size");
                Assert.AreEqual(iconSize, icon.Bounds.Height, 0.01f, $"{size}: icon size");
                Assert.AreEqual(inset + iconSize + gap, label.Bounds.X, 0.01f, $"{size}: icon gap");
                Assert.AreEqual(inset, row.Bounds.Width - (label.Bounds.X + label.Bounds.Width), 0.01f, $"{size}: end inset");
                Assert.AreEqual(font, label.TextSize, 0.01f, $"{size}: label size");
                Assert.AreEqual(height, visual.Bounds.Height, 0.01f, $"{size}: padding and line height");
                Assert.AreEqual(height / 2, visual.CornerRadii.TopLeft, 0.01f, $"{size}: round rest");
                Assert.IsTrue(HasBorder(ui, visual, MaterialTheme.Light.Get(MaterialColors.OutlineVariant)), $"{size}: outline");
                Assert.AreEqual(outline, BorderWidthOf(ui, visual), 0.01f, $"{size}: outline width");
                Assert.IsGreaterThanOrEqualTo(MaterialButton.SmallMinimumWidth, visual.Bounds.Width, $"{size}: reference minimum width");

                Point point = UITest.CenterOf(visual);
                Press(ui, point);
                ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
                Assert.AreEqual(pressed, visual.CornerRadii.TopLeft, 0.01f, $"{size}: pressed corner");
                Release(ui, point);
            }

            using (var ui = UITest.Mount(() => Column(squareButton).Padding(20), new Size(600, 400)))
            {
                Node visual = VisualOf(squareButton);
                Assert.AreEqual(squareCorner, visual.CornerRadii.TopLeft, 0.01f, $"{size}: square rest");
                Assert.AreEqual(height, visual.Bounds.Height, 0.01f, $"{size}: square height");
            }
        }
    }

    [TestMethod]
    public void TheExtraSmallAndSmallTargetsAreFortyEightWhileTheLargerSizesKeepTheirVisual()
    {
        foreach (MaterialButtonSize size in Enum.GetValues<MaterialButtonSize>())
        {
            Node button = MaterialUI.FilledButton("OK", Noop, size: size);
            using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 300));
            float height = size switch
            {
                MaterialButtonSize.XSmall => 32,
                MaterialButtonSize.Small => 40,
                MaterialButtonSize.Medium => 56,
                MaterialButtonSize.Large => 96,
                _ => 136,
            };
            Assert.AreEqual(height, VisualOf(button).Bounds.Height, 0.01f, $"{size}: visual");
            Assert.IsGreaterThanOrEqualTo(MaterialButton.SmallMinimumWidth, VisualOf(button).Bounds.Width, $"{size}: reference minimum width");
            Assert.AreEqual(MathF.Max(height, MaterialButton.TouchTargetSize), button.Bounds.Height, 0.01f, $"{size}: target");
        }
    }

    [TestMethod]
    public void AToggleCanStartCheckedAndATextToggleIsRejected()
    {
        var state = new Signal<bool>(true);
        Node toggle = MaterialUI.FilledToggleButton("On", () => state.Value, v => state.Value = v);
        using var ui = UITest.Mount(() => Column(toggle).Padding(20), new Size(300, 200));
        Node visual = VisualOf(toggle);
        Assert.AreEqual(MaterialButton.SquareCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "a checked toggle starts in its selected square");
        Assert.IsTrue(HasBackground(ui, visual, MaterialTheme.Light.Get(MaterialColors.Primary)));

        Assert.ThrowsExactly<ArgumentException>(() =>
            MaterialUI.ButtonToggle(MaterialButtonVariant.Text, "No", () => false, _ => { }));
    }

    [TestMethod]
    public void TheFiveToggleSizesUseTheirShapesTargetsAndNoReferenceMinimumWidth()
    {
        (MaterialButtonSize Size, float Height, float Square, float Pressed)[] sizes =
        [
            (MaterialButtonSize.XSmall, 32, 12, 8),
            (MaterialButtonSize.Small, 40, 12, 8),
            (MaterialButtonSize.Medium, 56, 16, 12),
            (MaterialButtonSize.Large, 96, 28, 16),
            (MaterialButtonSize.XLarge, 136, 28, 16),
        ];

        foreach ((MaterialButtonSize size, float height, float squareCorner, float pressed) in sizes)
        {
            var state = new Signal<bool>(false);
            Node toggle = ToggleButton(MaterialButtonVariant.Filled, state, "OK", size: size);
            using var ui = UITest.Mount(() => Column(toggle).Padding(20), new Size(400, 400));
            Node visual = VisualOf(toggle);

            Assert.AreEqual(MathF.Max(height, MaterialButton.TouchTargetSize), toggle.Bounds.Height, 0.01f, $"{size}: target height");
            Assert.AreEqual(height, visual.Bounds.Height, 0.01f, $"{size}: visual height");
            Assert.AreEqual(MathF.Max(visual.Bounds.Width, MaterialButton.TouchTargetSize), toggle.Bounds.Width, 0.01f, $"{size}: target width");
            if (size is MaterialButtonSize.XSmall or MaterialButtonSize.Small)
                Assert.IsLessThan(MaterialButton.SmallMinimumWidth, visual.Bounds.Width, $"{size}: a toggle has no 58-pixel reference minimum");
            Assert.AreEqual(height / 2, visual.CornerRadii.TopLeft, 0.01f, $"{size}: unchecked round");

            state.Value = true;
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.AreEqual(squareCorner, visual.CornerRadii.TopLeft, 0.01f, $"{size}: checked square");

            Point point = UITest.CenterOf(visual);
            Press(ui, point);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.AreEqual(pressed, visual.CornerRadii.TopLeft, 0.01f, $"{size}: pressed corner");
            Point outside = new(UITest.BoundsOf(toggle).X - 20, point.Y);
            ui.Window.Move(outside);
            ui.Window.Up(outside);
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.AreEqual(squareCorner, visual.CornerRadii.TopLeft, 0.01f, $"{size}: returns to checked square");
        }
    }

    [TestMethod]
    public void ASquareToggleRestsSquareAndSelectsToRound()
    {
        var state = new Signal<bool>(false);
        Node toggle = MaterialUI.FilledToggleButton(
            "Filter", () => state.Value, v => state.Value = v, shape: MaterialButtonShape.Square);
        using var ui = UITest.Mount(() => Column(toggle).Padding(20), new Size(300, 200));
        Node visual = VisualOf(toggle);

        Assert.AreEqual(MaterialButton.SquareCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "square unselected");
        state.Value = true;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "round selected");
        state.Value = false;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SquareCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "square again");
    }

    [TestMethod]
    public void TheFourToggleVariantsUseTheirCheckedAndUncheckedRolesAndShapes()
    {
        foreach (MaterialButtonVariant variant in new[] { MaterialButtonVariant.Elevated, MaterialButtonVariant.Filled, MaterialButtonVariant.FilledTonal, MaterialButtonVariant.Outlined })
        {
            var state = new Signal<bool>(false);
            Node button = ToggleButton(variant, state);
            using var ui = UITest.Mount(
                () => Column(button).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)).Theme(MaterialTheme.Light),
                new Size(400, 300));
            Node visual = VisualOf(button);
            Node text = visual.Children[1].Children[0];

            if (variant == MaterialButtonVariant.Outlined)
            {
                Assert.IsFalse(HasVisibleBackground(ui, visual), $"{variant}: unchecked has no fill");
                Assert.IsTrue(HasAnyBorder(ui, visual), $"{variant}: unchecked has an outline");
            }
            else
            {
                Assert.IsTrue(HasBackground(ui, visual, ToggleContainer(variant, false)), $"{variant}: unchecked container");
            }

            Assert.IsTrue(HasTextColor(ui, text, ToggleContent(variant, false)), $"{variant}: unchecked content");
            Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, $"{variant}: unchecked round");

            state.Value = true;
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.IsTrue(HasBackground(ui, visual, ToggleContainer(variant, true)), $"{variant}: checked container");
            Assert.IsTrue(HasTextColor(ui, text, ToggleContent(variant, true)), $"{variant}: checked content");
            Assert.AreEqual(MaterialButton.SquareCornerRadius, visual.CornerRadii.TopLeft, 0.01f, $"{variant}: checked flips to square");
            if (variant == MaterialButtonVariant.Outlined)
                Assert.IsFalse(HasAnyBorder(ui, visual), $"{variant}: checked removes the outline");

            Point point = UITest.CenterOf(visual);
            Press(ui, point);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, $"{variant}: pressed shape");
            Point outside = new(UITest.BoundsOf(button).X - 20, point.Y);
            ui.Window.Move(outside);
            ui.Window.Up(outside);
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.IsTrue(state.Value, $"{variant}: releasing outside does not toggle");
            Assert.AreEqual(MaterialButton.SquareCornerRadius, visual.CornerRadii.TopLeft, 0.01f, $"{variant}: returns to selected square");
        }
    }

    [TestMethod]
    public void AToggleExposesItsCheckedStateAndTogglesFromTheKeyboardAndAssistiveClick()
    {
        var state = new Signal<bool>(false);
        Node button = MaterialUI.FilledToggleButton("Mute", () => state.Value, v => state.Value = v);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));

        AccessibleElement element = ui.FindAccessible(SemanticRole.CheckBox, "Mute");
        Assert.AreEqual(false, element.Toggled);
        Assert.IsTrue(ui.PerformAccessibilityAction(element, SemanticAction.Click));
        Assert.IsTrue(state.Value);
        Assert.AreEqual(true, ui.FindAccessible(SemanticRole.CheckBox, "Mute").Toggled);

        ui.Tab();
        ui.Window.KeyDown(Key.Space);
        ui.Window.KeyUp(Key.Space);
        Assert.IsFalse(state.Value, "Space toggles it");
        ui.Window.KeyDown(Key.Enter);
        ui.Window.KeyUp(Key.Enter);
        Assert.IsTrue(state.Value, "Enter toggles it");
    }

    [TestMethod]
    public void ADisabledToggleTakesNoInputAndUsesTheDisabledRoles()
    {
        var state = new Signal<bool>(false);
        Node button = MaterialUI.FilledToggleButton("Mute", () => state.Value, v => state.Value = v);
        button.Enabled(false);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));

        Point point = UITest.CenterOf(VisualOf(button));
        Press(ui, point);
        Release(ui, point);
        Assert.IsFalse(state.Value, "a disabled toggle does not change");
        AccessibleElement element = ui.FindAccessible(SemanticRole.CheckBox, "Mute");
        Assert.IsTrue(element.IsDisabled);
        ui.PerformAccessibilityAction(element, SemanticAction.Click);
        Assert.IsFalse(state.Value);
        Color fill = MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialStateLayer.DisabledContainer);
        Assert.IsTrue(HasBackground(ui, VisualOf(button), fill), "the disabled container");
    }

    [TestMethod]
    public void TheElevationShadowAnimatesBetweenItsStateValues()
    {
        Node button = MaterialUI.ElevatedButton("Save", Noop);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        ui.Hover(button);
        (float Sigma, float Offset) rest = ShadowsOf(ui);
        Assert.IsGreaterThan(0, rest.Sigma);

        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        (float Sigma, float Offset) middle = ShadowsOf(ui);
        Assert.IsGreaterThan(rest.Sigma, middle.Sigma, "the shadow is between its levels at 60 ms");
        Assert.IsGreaterThan(rest.Offset, middle.Offset);

        ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
        (float Sigma, float Offset) raised = ShadowsOf(ui);
        Assert.IsGreaterThan(middle.Sigma, raised.Sigma, "the shadow reaches level 2 at 120 ms");
        Assert.IsGreaterThan(middle.Offset, raised.Offset);
    }

    [TestMethod]
    public void TheFiveTreatmentsPaintTheirContainerContentAndOutlineRoles()
    {
        foreach (MaterialButtonVariant variant in Enum.GetValues<MaterialButtonVariant>())
        {
            Node button = Button(variant);
            using var ui = UITest.Mount(
                () => Column(button).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)).Theme(MaterialTheme.Light),
                new Size(300, 200));
            Node visual = VisualOf(button);
            Node text = visual.Children[1].Children[0];

            if (variant == MaterialButtonVariant.Outlined)
            {
                Assert.IsTrue(
                    HasBorder(ui, visual, MaterialTheme.Light.Get(MaterialColors.OutlineVariant)),
                    $"{variant}: an outline-variant 1-pixel stroke");
            }
            else if (variant == MaterialButtonVariant.Text)
            {
                Assert.IsFalse(HasVisibleBackground(ui, visual), $"{variant}: no fill");
            }
            else
            {
                Assert.IsTrue(HasBackground(ui, visual, Container(variant)), $"{variant}: its container role");
            }

            Assert.IsTrue(HasTextColor(ui, text, Content(variant)), $"{variant}: its content role on the label");
        }
    }

    [TestMethod]
    public void TheDarkThemeTakesTheDarkRoleValues()
    {
        Node button = Button(MaterialButtonVariant.Filled);
        using var ui = UITest.Mount(
            () => Column(button).Padding(20).Background(MaterialTheme.Dark.Get(MaterialColors.Surface)).Theme(MaterialTheme.Dark),
            new Size(300, 200));
        Assert.IsTrue(
            HasBackground(ui, VisualOf(button), MaterialTheme.Dark.Get(MaterialColors.Primary)),
            "the filled button takes the dark primary role");
    }

    [TestMethod]
    public void TheSmallVisualIsFortyHighInsideAFortyEightTargetWithAFiftyEightMinimumWidth()
    {
        Node button = Button(MaterialButtonVariant.Filled, "OK");
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);

        Assert.AreEqual(MaterialButton.TouchTargetSize, button.Bounds.Height, 0.01f, "the target is 48 high");
        Assert.AreEqual(MaterialButton.SmallHeight, visual.Bounds.Height, 0.01f, "the drawn surface is 40 high");
        Assert.AreEqual((MaterialButton.TouchTargetSize - MaterialButton.SmallHeight) / 2, visual.Bounds.Y, 0.01f, "centred in the target");
        Assert.AreEqual(MaterialButton.SmallMinimumWidth, visual.Bounds.Width, 0.01f, "a short label still takes the 58 minimum width");
        Assert.AreEqual(visual.Bounds.Width, button.Bounds.Width, 0.01f, "the target is as wide as the drawn surface");
    }

    [TestMethod]
    public void ADragFromInsideTheButtonStartsTheParentTrackerAndClicksNothing()
    {
        int clicks = 0;
        var phases = new List<DragPhase>();
        Node button = MaterialUI.FilledButton("Save", () => clicks++);
        Node parent = Stack(button)
            .Draggable(e => phases.Add(e.Phase), threshold: 3);
        using var ui = UITest.Mount(() => Column(parent).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);

        Point start = UITest.CenterOf(button);
        ui.Window.Move(start);
        ui.Window.Down(start);
        ui.RunUntilIdle();
        Point end = new(start.X + 20, start.Y);
        ui.Window.Move(end);
        ui.RunUntilIdle();
        ui.Window.Up(end);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));

        CollectionAssert.Contains(phases, DragPhase.Started, "the ancestor's drag started through the button");
        CollectionAssert.Contains(phases, DragPhase.Ended, "and ended there");
        Assert.AreEqual(0, clicks, "a consumed drag does not click the button");
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "the button returned to rest");
    }

    [TestMethod]
    public void LosingTheWindowFocusMidKeypressReturnsTheShapeWithoutAnotherEvent()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);

        ui.Tab();
        ui.Window.KeyDown(Key.Space);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "held: pressed");

        ui.WindowFocused = false;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "the window's focus loss released the key");
        Assert.AreEqual(0, clicks);

        ui.WindowFocused = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "and no later event was needed");
        Assert.AreEqual(0, clicks);
    }

    [TestMethod]
    public void TabAwayWithSpaceHeldReturnsTheShapeWithoutAnotherEvent()
    {
        int clicks = 0;
        Node first = Button(MaterialButtonVariant.Filled, "First", () => clicks++);
        Node second = Button(MaterialButtonVariant.Filled, "Second", () => clicks++);
        using var ui = UITest.Mount(() => Column(first, second).Padding(20), new Size(300, 300));
        Node visual = VisualOf(first);

        ui.Tab();
        Assert.IsTrue(first.IsFocusVisible);
        ui.Window.KeyDown(Key.Space);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "held: pressed");

        ui.Tab();
        Assert.IsTrue(second.IsFocusVisible, "focus moved to the next button");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "the focus change released the held key");
        Assert.AreEqual(0, clicks, "and clicked nothing");
    }

    [TestMethod]
    public void TheLabelTakesSixteenInsetsAndALeadingIconIsTwentyWithAnEightGap()
    {
        Node button = MaterialUI.FilledButton("Save changes", Noop);
        using (var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200)))
        {
            Node visual = VisualOf(button);
            Node row = visual.Children[1];
            Node text = row.Children[0];

            Assert.AreEqual(MaterialButton.LabelInset, text.Bounds.X, 0.01f, "the label starts 16 in");
            Assert.AreEqual(MaterialButton.LabelInset, row.Bounds.Width - (text.Bounds.X + text.Bounds.Width), 0.01f, "and ends 16 before the end");
        }

        Node withIcon = MaterialUI.FilledButton("Save changes", Noop, Glyphs.Checkmark);
        using (var iconUi = UITest.Mount(() => Column(withIcon).Padding(20), new Size(300, 200)))
        {
            Node iconRow = VisualOf(withIcon).Children[1];
            Node icon = iconRow.Children[0];
            Node iconText = iconRow.Children[1];
            Assert.AreEqual(MaterialButton.SmallIconSize, icon.Bounds.Width, 0.01f, "the icon is 20 square");
            Assert.AreEqual(MaterialButton.SmallIconSize, icon.Bounds.Height, 0.01f);
            Assert.AreEqual(MaterialButton.IconLabelGap, iconText.Bounds.X - (icon.Bounds.X + icon.Bounds.Width), 0.01f, "the gap is 8");
        }
    }

    [TestMethod]
    [DataRow(false, true)]
    [DataRow(true, false)]
    public void ALongButtonLabelWrapsBetweenItsPaddingAndOptionalIcon(bool rtl, bool hasIcon)
    {
        int clicks = 0;
        var label = new Signal<string>("Save");
        Node button = MaterialUI.TextButton(() => label.Value, () => clicks++, hasIcon ? Glyphs.Checkmark : null);
        using var ui = UITest.Mount(() => Column(button)
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(208, 280));
        float natural = button.Bounds.Width;
        label.Value = "Save changes to the current document";
        ui.RunUntilIdle();
        Rect target = UITest.BoundsOf(button);
        Node text = ui.FindByText(label.Value);
        Rect lines = UITest.BoundsOf(text);
        Assert.IsTrue(lines.Height > 20, "the new label spans more than one line");
        Assert.IsTrue(lines.Left >= target.Left + 16 && lines.Right <= target.Right - 16);
        if (hasIcon)
        {
            Rect icon = UITest.BoundsOf(text.Parent!.Children[0]);
            Assert.IsTrue(icon.Right + 8 <= lines.Left);
            Assert.AreEqual(lines.Top + lines.Height / 2, icon.Top + icon.Height / 2, 1);
        }
        Assert.IsTrue(target.Height > 48);
        Assert.AreSame(button, ui.FindAccessible(SemanticRole.Button, label.Value).Node);
        ui.Window.Click(new Point(lines.Left + 1, lines.Bottom - 2));
        Assert.AreEqual(1, clicks);
        label.Value = "Save";
        ui.RunUntilIdle();
        Assert.AreEqual(natural, button.Bounds.Width);
        Assert.AreEqual(48f, button.Bounds.Height);
    }

    [TestMethod]
    public void APressMorphsTheRoundShapeToCornerSmallAndReleaseReturnsIt()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "the round shape rests as a pill");

        Point point = UITest.CenterOf(visual);
        Press(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "pressed: cornerSmall");
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.BottomRight, 0.01f);

        Release(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "released: the pill returns");
        Assert.AreEqual(1, clicks);
    }

    [TestMethod]
    public void TheSquareShapeRestsAtCornerMediumAndMorphsToCornerSmall()
    {
        Node button = MaterialUI.FilledButton("Save", Noop, shape: MaterialButtonShape.Square);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);
        Assert.AreEqual(MaterialButton.SquareCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "square rests at 12");

        Point point = UITest.CenterOf(visual);
        Press(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "pressed: 8");
    }

    [TestMethod]
    public void SpaceHeldWhileFocusedMorphsTheShapeAndInvokesOnce()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Outlined, "Save", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);

        ui.Tab();
        Assert.IsTrue(button.IsFocusVisible);
        ui.Window.KeyDown(Key.Space);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "Space held: pressed shape");

        ui.Window.KeyUp(Key.Space);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "released: the pill returns");
        Assert.AreEqual(1, clicks, "Space invokes once");
    }

    [TestMethod]
    public void EnterInvokesOnThePressAndSpaceOnTheRelease()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        ui.Tab();

        ui.Window.KeyDown(Key.Enter);
        Assert.AreEqual(1, clicks, "Enter clicks on the press, as Clickable does");
        ui.Window.KeyUp(Key.Enter);
        Assert.AreEqual(1, clicks, "its release does not click again");

        ui.Window.KeyDown(Key.Space);
        Assert.AreEqual(1, clicks, "Space waits for the release");
        ui.Window.KeyUp(Key.Space);
        Assert.AreEqual(2, clicks, "and clicks there");
    }

    [TestMethod]
    public void AReleaseOutsideCancelsThePressShapeAndTheClick()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);

        Point inside = UITest.CenterOf(visual);
        Press(ui, inside);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f);

        Point outside = new(UITest.BoundsOf(button).X - 20, inside.Y);
        ui.Window.Move(outside);
        ui.Window.Up(outside);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "a release outside returns the shape");
        Assert.AreEqual(0, clicks, "and does not click");
    }

    [TestMethod]
    public void APointerTargetIsFortyFourInsideTouchIsFortyEightAndTheLayoutDoesNotChange()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Rect before = UITest.BoundsOf(button);
        float center = before.X + (before.Width / 2);
        float middle = before.Y + (before.Height / 2);

        // 22 from the middle is the 44-pixel pointer target: outside the 40-pixel drawn surface, inside the target.
        Point pointer = new(center, middle - (MaterialButton.PointerTargetSize / 2) + 1);
        Press(ui, pointer);
        Release(ui, pointer);
        Assert.AreEqual(1, clicks, "a press inside the 44-pixel pointer target activates");

        // 23.5 from the middle is outside the pointer target but still inside the 48-pixel touch target.
        Point touchPoint = new(center, middle - (MaterialButton.TouchTargetSize / 2) + 0.5f);
        Touch(ui, touchPoint);
        Assert.AreEqual(2, clicks, "a touch inside the 48-pixel target activates");
        Assert.IsFalse(button.IsHovered, "touch activation does not leave a mouse-hover state behind");

        ui.Window.Move(new Point(center, middle));
        Assert.IsTrue(button.IsHovered, "a real mouse move still enters the hover state");

        Rect after = UITest.BoundsOf(button);
        Assert.AreEqual(before, after, "switching inputs does not reflow the button");
    }

    [TestMethod]
    public void NeighbouringTargetsAreDisjoint()
    {
        int first = 0;
        int second = 0;
        Node a = MaterialUI.FilledButton("One", () => first++);
        Node b = MaterialUI.FilledButton("Two", () => second++);
        using var ui = UITest.Mount(() => Row(a, b).Padding(20), new Size(400, 200));

        Rect bounds = UITest.BoundsOf(a);
        Point boundary = new(bounds.X + bounds.Width, bounds.Y + (bounds.Height / 2));
        Press(ui, boundary);
        Release(ui, boundary);
        Assert.AreEqual(0, first, "the first button's target ended at the boundary");
        Assert.AreEqual(1, second, "the second button's target began there");
    }

    [TestMethod]
    public void DisabledButtonsLeaveTheTabOrderIgnoreActivationAndDrawTheDisabledRoles()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        button.Enabled(false);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));

        Assert.IsFalse(ui.Tab(), "a disabled button is not a Tab stop");
        Point point = UITest.CenterOf(VisualOf(button));
        Press(ui, point);
        Release(ui, point);
        Assert.AreEqual(0, clicks, "a disabled button clicks nothing");

        AccessibleElement element = ui.FindAccessible(SemanticRole.Button, "Save");
        Assert.IsTrue(element.IsDisabled, "assistive technologies see it disabled");
        ui.PerformAccessibilityAction(element, SemanticAction.Click);
        Assert.AreEqual(0, clicks, "and Invoke does nothing");

        Color fill = MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialStateLayer.DisabledContainer);
        Assert.IsTrue(HasBackground(ui, VisualOf(button), fill), "the disabled container is on-surface at 10 %");

        Node row = VisualOf(button).Children[1];
        Color disabledText = MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant), MaterialStateLayer.Disabled);
        Assert.IsTrue(HasTextColor(ui, row.Children[0], disabledText), "the disabled label is on-surface-variant at 38 %");
        Assert.AreEqual(0, ui.Scene.Shadows.Length, "a disabled filled button casts no shadow");
    }

    [TestMethod]
    public void ADisabledAncestorLeavesTheButtonAtRestWhenItIsPressed()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        Node parent = Stack(button).Enabled(false);
        using var ui = UITest.Mount(() => Column(parent).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);

        Point point = UITest.CenterOf(visual);
        Press(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "an inherited disable keeps the rest shape");
        Release(ui, point);
        Assert.AreEqual(0, clicks);
    }

    [TestMethod]
    public void TheElevatedTreatmentCastsItsStateElevationsAndTheFilledOneOnlyOnHover()
    {
        Node elevated = MaterialUI.ElevatedButton("Save", Noop);
        using (var ui = UITest.Mount(() => Column(elevated).Padding(20), new Size(300, 200)))
            Assert.IsGreaterThan(0, ui.Scene.Shadows.Length, "elevated at rest: level 1");

        Node filled = MaterialUI.FilledButton("Save", Noop);
        using (var filledUi = UITest.Mount(() => Column(filled).Padding(20), new Size(300, 200)))
        {
            Assert.AreEqual(0, filledUi.Scene.Shadows.Length, "filled at rest: level 0");
            filledUi.Hover(filled);
            filledUi.AdvanceTime(TimeSpan.FromMilliseconds(130));
            Assert.IsGreaterThan(0, filledUi.Scene.Shadows.Length, "filled hovered: level 1");
        }
    }

    [TestMethod]
    public void TheInsetFocusRingFollowsTheMorphedShape()
    {
        using var insetRing = InsetFocusRing.Use();
        Node button = Button(MaterialButtonVariant.Filled);
        Theme theme = MaterialTheme.Light.With(b => b.Set(MaterialColors.OnSecondary, Color.Black));
        using var ui = UITest.Mount(() => Column(button).Padding(20).Background(Color.White).Theme(theme), new Size(300, 200));
        Node visual = VisualOf(button);

        ui.Tab();
        Image start = ui.Capture();
        int middle = (int)(UITest.BoundsOf(visual).Y + (visual.Bounds.Height / 2));
        int x = (int)UITest.BoundsOf(visual).X;
        AssertPixel(MaterialTheme.Light.Get(MaterialColors.Primary), start[x + 1, middle], "no ring before its spring starts");
        ui.RunAnimations();
        Image focused = ui.Capture();
        AssertPixel(MaterialTheme.Light.Get(MaterialColors.Secondary), focused[x + 1, middle], "the outer ring is secondary");

        Point point = UITest.CenterOf(visual);
        Press(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "pressed while focused");
    }

    [TestMethod]
    public void TheAccessibleNameIsTheLabelAndInvokeRunsTheAction()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Text, "Dismiss", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));

        AccessibleElement element = ui.FindAccessible(SemanticRole.Button, "Dismiss");
        Assert.AreEqual("Dismiss", element.Name);
        Assert.IsTrue(ui.PerformAccessibilityAction(element, SemanticAction.Click));
        Assert.AreEqual(1, clicks);
    }

    [TestMethod]
    public void AFilledButtonTakesTheThemeTypeScaleAndGrowsWithIt()
    {
        Node button = MaterialUI.FilledButton("Save", Noop);
        Theme twice = MaterialTheme.Light.With(b => b.Set(MaterialTypography.LabelLarge, new TextStyle(FontFamily.System, 28, 40, 500)));
        using var ui = UITest.Mount(() => Column(button).Padding(20).Theme(twice), new Size(300, 300));
        Node visual = VisualOf(button);
        Assert.IsGreaterThan(MaterialButton.SmallHeight, visual.Bounds.Height, "the visual grows with the type scale");
        Assert.AreEqual(visual.Bounds.Height / 2, visual.CornerRadii.TopLeft, 0.01f, "and stays a pill");
        Assert.IsGreaterThanOrEqualTo(MaterialButton.TouchTargetSize, button.Bounds.Height);
    }

    [TestMethod]
    public void ThePressFeedbackIsClippedToTheLiveShapeNotTheRestPill()
    {
        Node button = MaterialUI.FilledButton("Save", Noop);
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(button).Padding(20).Background(surface).Theme(MaterialTheme.Light),
            new Size(300, 200));
        Node visual = VisualOf(button);
        Rect bounds = UITest.BoundsOf(visual);
        // Three pixels in from the drawn surface's corner: outside the round shape's 20-pixel corner, inside its
        // 8-pixel pressed corner.
        int x = (int)bounds.X + 3;
        int y = (int)bounds.Y + 3;
        AssertPixel(surface, ui.Capture()[x, y], "at rest the pill's corner leaves the surface showing");

        Point point = UITest.CenterOf(visual);
        Press(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Color onPrimary = MaterialTheme.Light.Get(MaterialColors.OnPrimary);
        Color expected = Over(MaterialStateLayer.Over(onPrimary, MaterialStateLayer.Pressed),
            Over(MaterialStateLayer.Over(onPrimary, MaterialStateLayer.Hover), primary));
        AssertPixel(expected, ui.Capture()[x, y], "pressed: the state layer and ripple fill the 8-pixel corner");

        Release(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        AssertPixel(surface, ui.Capture()[x, y], "released: the pill's corner shows the surface again");
    }

    [TestMethod]
    public void APointerCancelReturnsTheShapeAndClicksNothing()
    {
        int clicks = 0;
        Node button = Button(MaterialButtonVariant.Filled, "Save", () => clicks++);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Node visual = VisualOf(button);
        Point point = UITest.CenterOf(visual);
        Press(ui, point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f);

        ui.Window.Pointer(new PointerEvent(PointerEventKind.Cancel, point, PointerButton.None));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "a cancelled press returns the shape");
        Assert.AreEqual(0, clicks, "and clicks nothing");
    }

    [TestMethod]
    public void InRightToLeftLayoutTheLeadingIconIsOnTheRightAndTheInsetsMirror()
    {
        Node button = MaterialUI.FilledButton("Save changes", Noop, Glyphs.Checkmark);
        using var ui = UITest.Mount(
            () => Column(button).Padding(20).Direction(LayoutDirection.RightToLeft),
            new Size(300, 200));
        Node row = VisualOf(button).Children[1];
        Node icon = row.Children[0];
        Node text = row.Children[1];

        Assert.IsGreaterThan(text.Bounds.X, icon.Bounds.X, "the icon leads at the right");
        Assert.AreEqual(MaterialButton.LabelInset, row.Bounds.Width - (icon.Bounds.X + icon.Bounds.Width), 0.01f, "16 from the start, which is the right edge");
        Assert.AreEqual(MaterialButton.LabelInset, text.Bounds.X, 0.01f, "16 from the end, which is the left edge");
        Assert.AreEqual(MaterialButton.IconLabelGap, icon.Bounds.X - (text.Bounds.X + text.Bounds.Width), 0.01f, "the 8 gap mirrors too");
    }

    [TestMethod]
    public void ReducedMotionSnapsTheMorphStateLayerAndFocusRing()
    {
        using var insetRing = InsetFocusRing.Use();
        AppTheme.ReducesMotion = true;
        Node button = MaterialUI.FilledButton("Save", Noop);
        using var ui = UITest.Mount(
            () => Column(button).Padding(20).Background(Color.White).Theme(MaterialTheme.Light),
            new Size(300, 200));
        Node visual = VisualOf(button);
        Rect bounds = UITest.BoundsOf(visual);
        ui.Hover(button);
        Image hovered = ui.Capture();
        Color hover = Over(
            MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnPrimary), MaterialStateLayer.Hover),
            MaterialTheme.Light.Get(MaterialColors.Primary));
        AssertPixel(hover, hovered[(int)bounds.X + 5, (int)(bounds.Y + (bounds.Height / 2))], "hover snaps to its full layer without a fade");

        Point point = UITest.CenterOf(visual);
        Press(ui, point);
        Assert.AreEqual(MaterialButton.PressedCornerRadius, visual.CornerRadii.TopLeft, 0.01f, "the morph snaps to pressed");
        Release(ui, point);
        Assert.AreEqual(MaterialButton.SmallHeight / 2, visual.CornerRadii.TopLeft, 0.01f, "and back to rest");

        ui.Tab();
        int x = (int)bounds.X;
        int y = (int)(bounds.Y + (bounds.Height / 2));
        AssertPixel(MaterialTheme.Light.Get(MaterialColors.Secondary), ui.Capture()[x + 1, y], "the focus ring snaps to full");
    }

    [TestMethod]
    public void FramesDuringThePressMorphAllocateNothing()
    {
        Node button = Button(MaterialButtonVariant.Filled);
        using var ui = UITest.Mount(() => Column(button).Padding(20), new Size(300, 200));
        Point point = UITest.CenterOf(VisualOf(button));
        Press(ui, point);

        Allocations.AssertNone(10, _ => ui.Window.Frame(TimeSpan.FromMilliseconds(16)), "steady frames of the shape morph");
    }

    [TestMethod]
    public void PressedButtonsKeepTheirContainerAndStateLayerOnOneShape()
    {
        (string Name, Node Button)[] cases =
        [
            ("filled button", MaterialUI.FilledButton("Save", static () => { })),
            ("filled icon button", MaterialUI.FilledIconButton("Save", Glyphs.Checkmark, static () => { })),
        ];
        foreach ((string name, Node button) in cases)
        {
            using var ui = UITest.Mount(() => Column(button).Padding(20).Theme(MaterialTheme.Light), new Size(240, 120));
            Node visual = button.Children[0];
            Rect bounds = UITest.BoundsOf(visual);
            Point center = UITest.CenterOf(button);
            ui.Window.Move(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.Down(center);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));

            float container = float.NaN;
            foreach (Quad quad in ui.Scene.Quads)
                if (Near(quad.Bounds, bounds) && (quad.Background.A > 0 || quad.BorderWidths.Left > 0))
                    container = quad.CornerRadii.TopLeft;
            Assert.IsFalse(float.IsNaN(container), $"{name}: the container is painted at the visual's bounds");
            Assert.AreEqual(visual.CornerRadii.TopLeft, container, 0.01f,
                $"{name}: the container and the ripple share the morph's corner");
        }
    }

    [TestMethod]
    public void DisabledTonalToggleReadsTheTonalButtonTokensNotTheMomentaryOnes()
    {
        // Source: ToggleButton.kt, defaultFilledTonalToggleButtonColors: TonalButtonTokens.DisabledContainerOpacity (0.10)
        // and DisabledLabelTextColor (onSurfaceVariant); Button.kt's momentary tonal button reads
        // FilledTonalButtonTokens: 0.12 and onSurface.
        Theme theme = MaterialTheme.Light;
        Color surface = theme.Get(MaterialColors.SurfaceContainerLowest);
        foreach ((bool toggle, float opacity) in new[] { (true, 0.10f), (false, 0.12f) })
        {
            Node button = toggle
                ? MaterialUI.FilledTonalToggleButton("Mute", static () => false, static _ => { }).Enabled(false)
                : MaterialUI.FilledTonalButton("Mute", Noop).Enabled(false);
            using var ui = UITest.Mount(
                () => Column(button).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(theme), new Size(240, 160));
            Rect bounds = UITest.BoundsOf(VisualOf(button));
            Pixel fill = ui.Capture()[(int)(bounds.X + (bounds.Width / 2)), (int)(bounds.Y + 4)];
            Color expected = Over(MaterialStateLayer.Over(theme.Get(MaterialColors.OnSurface), opacity), surface);
            Assert.IsLessThanOrEqualTo(1, Pixel.Distance(Pixel.Of(expected), fill), $"toggle={toggle}: disabled container opacity");
        }
    }
}
