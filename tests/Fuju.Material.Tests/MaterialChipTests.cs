using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialChipTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void AssistAndSuggestionExposeTheirNamesAndInvokeFromKeyboardAndAccessibility()
    {
        int calls = 0;
        Node assist = MaterialUI.AssistChip("Assist", () => calls++);
        using (var ui = UITest.Mount(() => Column(assist).Padding(16), new Size(260, 120)))
        {
            Assert.AreEqual(MaterialChip.Height, Visual(assist).Bounds.Height, 0.01f);
            Assert.AreEqual(MaterialChip.TouchTargetSize, assist.Bounds.Height, 0.01f,
                "the container is centred in a target 48 px high");
            AccessibleElement item = ui.FindAccessible(SemanticRole.Button, "Assist");
            Assert.IsTrue(ui.PerformAccessibilityAction(item, SemanticAction.Click));
            Assert.AreEqual(1, calls);
            ui.Tab();
            ui.Window.KeyDown(Key.Space);
            ui.Window.KeyUp(Key.Space);
            Assert.AreEqual(2, calls);
        }

        Node suggestion = MaterialUI.ElevatedSuggestionChip("Suggestion", () => calls++);
        using var second = UITest.Mount(() => Column(suggestion).Padding(16), new Size(260, 120));
        Assert.AreEqual("Suggestion", second.FindAccessible(SemanticRole.Button, "Suggestion").Name);
    }

    [TestMethod]
    public void AnAssistChipUsesTheReferenceCornerSmall()
    {
        Node assist = MaterialUI.AssistChip("Assist", static () => { });
        using var ui = UITest.Mount(
            () => Column(assist).Padding(16).Theme(MaterialTheme.Light),
            new Size(260, 120));
        ui.RunUntilIdle();
        Assert.AreEqual(8, OutlineRadius(ui, UITest.BoundsOf(Visual(assist))), 0.01f,
            "AssistChipTokens.ContainerShape is CornerSmall");
    }

    [TestMethod]
    public void AnInputChipShapesItsAvatarToTheReferenceCircle()
    {
        Node avatar = Stack(Text("A")).Width(20).Height(20).Background(MaterialColors.Primary);
        Node input = MaterialUI.InputChip("Alex", static () => false, static _ => { }, static () => { },
            Glyphs.Checkmark, avatar: avatar);
        using var ui = UITest.Mount(
            () => Column(input).Padding(16).Theme(MaterialTheme.Light),
            new Size(320, 120));
        ui.RunUntilIdle();
        Node shaped = ui.FindByTestId("input-avatar");
        Rect bounds = UITest.BoundsOf(shaped);
        Assert.AreEqual(MaterialChip.AvatarSize, bounds.Width, 0.01f);
        Assert.AreEqual(MaterialChip.AvatarSize, bounds.Height, 0.01f);
        Rect inputBounds = UITest.BoundsOf(input);
        Rect label = UITest.BoundsOf(ui.FindByText("Alex"));
        // Source: Chip.kt, inputChipPadding and InputChipDefaults.horizontalArrangement(hasAvatar, ...).
        Assert.AreEqual(inputBounds.X + 4, bounds.X, 0.5f, "the avatar takes the reference's 4 px start padding");
        Assert.AreEqual(4, label.X - bounds.Right, 0.5f, "the label follows the avatar with the compact 4 px spacing");
        Rect avatarBounds = UITest.BoundsOf(shaped.Children[0]);
        Assert.AreEqual(Center(bounds).Y, Center(avatarBounds).Y, 0.01f, "a smaller avatar is centred in its 24 px slot");
        Assert.AreEqual(Center(bounds).X, Center(avatarBounds).X, 0.01f);
        Image shot = ui.Capture();
        Pixel corner = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        Pixel centre = shot[(int)(bounds.X + (bounds.Width / 2)), (int)(bounds.Y + (bounds.Height / 2))];
        Assert.IsGreaterThan(3, Pixel.Distance(corner, centre), "the avatar is clipped to a circle");
    }

    [TestMethod]
    public void FilterExposesCheckedStateAndTogglesOnClickAndKeyboard()
    {
        var selected = new Signal<bool>(false);
        Node filter = MaterialUI.FilterChip("Recent", () => selected.Value, value => selected.Value = value);
        using var ui = UITest.Mount(() => Column(filter).Padding(16), new Size(260, 120));

        AccessibleElement item = ui.FindAccessible(SemanticRole.CheckBox, "Recent");
        Assert.IsFalse(item.Toggled);
        Assert.IsTrue(ui.PerformAccessibilityAction(item, SemanticAction.Click));
        Assert.IsTrue(selected.Value);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Recent").Toggled);

        ui.Tab();
        ui.Window.KeyDown(Key.Space);
        ui.Window.KeyUp(Key.Space);
        Assert.IsFalse(selected.Value);
    }

    [TestMethod]
    public void DisabledFilterIsDisabledToAssistiveTechnologyAndDoesNotChange()
    {
        var selected = new Signal<bool>(false);
        Node filter = MaterialUI.FilterChip("Disabled filter", () => selected.Value, value => selected.Value = value);
        filter.Enabled(false);
        using var ui = UITest.Mount(() => Column(filter).Padding(16), new Size(260, 120));

        AccessibleElement item = ui.FindAccessible(SemanticRole.CheckBox, "Disabled filter");
        Assert.IsTrue(item.IsDisabled);
        Assert.IsFalse(ui.PerformAccessibilityAction(item, SemanticAction.Click));
        Assert.IsFalse(selected.Value);
    }

    [TestMethod]
    public void FilterRolesResolveInMaterialLightDarkAndHighContrastThemes()
    {
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark, MaterialTheme.HighContrast })
        {
            var selected = new Signal<bool>(true);
            Node filter = MaterialUI.FilterChip("Theme filter", () => selected.Value, value => selected.Value = value);
            using var ui = UITest.Mount(() => Column(filter).Padding(16).Theme(theme), new Size(260, 120));
            Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Theme filter").Toggled);
            _ = theme.Get(MaterialColors.SecondaryContainer);
            _ = theme.Get(MaterialColors.OnSecondaryContainer);
            _ = theme.Get(MaterialColors.OutlineVariant);
        }
    }

    [TestMethod]
    public void InputRemovalIsAnIndependentAccessibleAction()
    {
        var selected = new Signal<bool>(false);
        int bodyCalls = 0;
        int removeCalls = 0;
        VectorPath close = Glyphs.Checkmark;
        Node input = MaterialUI.InputChip("Recipient", () => selected.Value,
            value => { bodyCalls++; selected.Value = value; }, () => removeCalls++, close);
        using var ui = UITest.Mount(() => Column(input).Padding(16), new Size(320, 120));

        Assert.AreEqual(false, ui.FindAccessible(SemanticRole.CheckBox, "Recipient").Toggled);
        AccessibleElement remove = ui.FindAccessible(SemanticRole.Button, "Remove Recipient");
        Assert.IsTrue(ui.PerformAccessibilityAction(remove, SemanticAction.Click));
        Assert.AreEqual(1, removeCalls);
        Assert.IsFalse(selected.Value, "removal must not toggle the chip body");
        Assert.AreEqual(0, bodyCalls);

        AccessibleElement body = ui.FindAccessible(SemanticRole.CheckBox, "Recipient");
        Assert.IsTrue(ui.PerformAccessibilityAction(body, SemanticAction.Click));
        Assert.IsTrue(selected.Value);
        Assert.AreEqual(1, removeCalls);
    }

    [TestMethod]
    public void InputRemovalHasAnIndependentPointerAndKeyboardTarget()
    {
        var selected = new Signal<bool>(false);
        int bodyCalls = 0;
        int removeCalls = 0;
        Node input = MaterialUI.InputChip("File", () => selected.Value,
            value => { bodyCalls++; selected.Value = value; }, () => removeCalls++, Glyphs.Checkmark);
        using var ui = UITest.Mount(() => Column(input).Padding(16), new Size(300, 120));
        Node remove = input.Children[3];
        Node body = input.Children[2];

        Rect target = UITest.BoundsOf(remove);
        Assert.AreEqual(32, target.Width, 0.01f);
        Assert.AreEqual(48, target.Height, 0.01f);

        Point edge = new(target.Right - 1, target.Bottom - 1);
        ui.Window.Move(edge); ui.Window.Down(edge); ui.Window.Up(edge); ui.RunUntilIdle();
        Assert.AreEqual(1, removeCalls);
        Assert.AreEqual(0, bodyCalls);
        Assert.IsFalse(selected.Value);

        ui.Tab();
        Assert.IsTrue(body.IsFocused);
        ui.Tab();
        Assert.IsTrue(remove.IsFocused);
        ui.Window.KeyDown(Key.Space);
        ui.Window.KeyUp(Key.Space);
        Assert.AreEqual(2, removeCalls);
        Assert.AreEqual(0, bodyCalls);
        Assert.IsFalse(selected.Value);
    }

    [TestMethod]
    public void InputRemovalTargetsStaySeparateAndTheCapsulePaintCoversBothActions()
    {
        var selected = new Signal<bool>(false);
        Node input = MaterialUI.InputChip("Recipient", () => selected.Value, value => selected.Value = value,
            static () => { }, Glyphs.Checkmark);
        using var ui = UITest.Mount(() => Column(input).Padding(16).Theme(MaterialTheme.Light), new Size(320, 120));
        Node surface = input.Children[0];
        Node body = input.Children[2];
        Node remove = input.Children[3];
        Node icon = ui.FindByTestId("input-remove-icon");
        Node label = ui.FindByText("Recipient");
        Rect shell = UITest.BoundsOf(surface);
        Rect overall = UITest.BoundsOf(input);
        Rect bodyBounds = UITest.BoundsOf(body);
        Rect removeBounds = UITest.BoundsOf(remove);
        Rect iconBounds = UITest.BoundsOf(icon);
        Rect labelBounds = UITest.BoundsOf(label);

        Assert.AreEqual(32, shell.Height, 0.01f);
        Assert.AreEqual(overall.X, shell.X, 0.01f);
        Assert.AreEqual(overall.Width, shell.Width, 0.01f, "the passive capsule covers both action columns");
        Assert.AreEqual(overall.Y + 8, shell.Y, 0.01f, "the capsule is centred in the chip's 48 px box");
        Assert.AreEqual(48, overall.Height, 0.01f, "the chip's box is the least target's height");
        Assert.AreEqual(48, bodyBounds.Height, 0.01f, "the body target reaches above and below the capsule");
        Assert.AreEqual(overall.Y, bodyBounds.Y, 0.01f);
        Assert.AreEqual(overall.Y, removeBounds.Y, 0.01f);
        Assert.AreEqual(removeBounds.Left, bodyBounds.Right, 0.01f,
            "the body target runs under the whole label, up to the remove target");
        Assert.IsGreaterThanOrEqualTo(48, bodyBounds.Width);
        Assert.AreEqual(32, removeBounds.Width, 0.01f);
        Assert.AreEqual(48, removeBounds.Height, 0.01f);
        Assert.AreEqual(labelBounds.Right + 1, removeBounds.Left, 0.5f,
            "the remove target begins one pixel after the label and extends under its 32 px cell");
        Rect bodyAccessibleBounds = ui.FindAccessible(SemanticRole.CheckBox, "Recipient").Bounds;
        Rect removeAccessibleBounds = ui.FindAccessible(SemanticRole.Button, "Remove Recipient").Bounds;
        Assert.AreEqual(bodyBounds, bodyAccessibleBounds, "the body semantic node exposes its full hit cell");
        Assert.AreEqual(removeBounds, removeAccessibleBounds, "the remove semantic node exposes its full hit cell");
        Assert.AreEqual(18, iconBounds.Width, 0.01f);
        Assert.AreEqual(18, iconBounds.Height, 0.01f);
        Assert.AreEqual(Center(removeBounds).X, Center(iconBounds).X, 0.01f);
        Assert.AreEqual(Center(shell).Y, Center(iconBounds).Y, 0.01f);
        Assert.AreEqual(8, labelBounds.Left - overall.Left, 0.01f, "Input retains the pinned logical start inset");
        Assert.AreEqual(8, iconBounds.X - labelBounds.Right, 0.5f,
            "the label and the remove glyph keep the reference's 8 px gap");
        Assert.AreEqual(labelBounds.Width + 42, overall.Width, 0.5f,
            "the natural width is label + 8 px start inset + 8 px gap + 18 px icon + 8 px end inset");
        Assert.AreEqual(8, shell.Right - iconBounds.Right, 0.01f,
            "the 18 px glyph keeps the reference's 8 px end inset");

        Pixel borderPixel = ui.Capture()[(int)shell.X, (int)Center(shell).Y];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OutlineVariant)), borderPixel) <= 2,
            "the unselected capsule outline continues under the trailing target");
        Assert.AreEqual(12, OutlineRadius(ui, shell), 0.01f);

        selected.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(4));
        float middleRadius = SurfaceRadius(ui, shell, MaterialTheme.Light.Get(MaterialColors.SecondaryContainer));
        Assert.IsGreaterThan(12, middleRadius);
        Assert.IsLessThan(16, middleRadius);
        ui.RunAnimations();
        AssertHasSurfaceQuad(ui, shell, MaterialTheme.Light.Get(MaterialColors.SecondaryContainer), 16);
        Pixel selectedPixel = ui.Capture()[(int)(removeBounds.Left + 3), (int)Center(shell).Y];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer)), selectedPixel) <= 1,
            "the selected container also fills the trailing action cell");

        AppTheme.ReducesMotion = true;
        selected.Value = false;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(12, OutlineRadius(ui, shell), 0.01f,
            "reduced motion settles the shared shell immediately");
        Assert.AreEqual(overall, UITest.BoundsOf(input), "selection and motion settings do not shift either target");
    }

    [TestMethod]
    public void InputRemovalPointerKeyboardAndNeighborActionsRemainIsolated()
    {
        var selected = new Signal<bool>(false);
        int bodyCalls = 0, removeCalls = 0, neighborCalls = 0;
        Node input = MaterialUI.InputChip("File", () => selected.Value,
            value => { bodyCalls++; selected.Value = value; }, () => removeCalls++, Glyphs.Checkmark);
        Node neighbor = MaterialUI.FilledButton("Neighbor", () => neighborCalls++);
        using (var ui = UITest.Mount(() => Row(input, neighbor).Gap(8).Padding(8).AlignItems(Align.Center), new Size(280, 100)))
        {
            Rect remove = UITest.BoundsOf(input.Children[3]);
            Rect neighborBounds = UITest.BoundsOf(neighbor);
            Assert.IsTrue(remove.Right + 8 <= neighborBounds.Left, "the remove target leaves the authored gap before its neighbor");
            Point[] edges =
            [
                new(remove.Left + 1, Center(remove).Y),
                new(remove.Right - 1, Center(remove).Y),
                new(Center(remove).X, remove.Top + 1),
                new(Center(remove).X, remove.Bottom - 1),
            ];
            foreach (Point point in edges)
            {
                ui.Window.Move(point); ui.Window.Down(point); ui.Window.Up(point); ui.RunUntilIdle();
            }
            Assert.AreEqual(4, removeCalls, "all four target edges dispatch only to Remove");
            Assert.AreEqual(0, bodyCalls);
            Assert.IsFalse(selected.Value);
            Assert.AreEqual(0, neighborCalls);

            Point neighborPoint = UITest.CenterOf(neighbor);
            ui.Window.Move(neighborPoint); ui.Window.Down(neighborPoint); ui.Window.Up(neighborPoint); ui.RunUntilIdle();
            Assert.AreEqual(1, neighborCalls);
            Assert.AreEqual(4, removeCalls, "neighbor clicks do not reach the trailing target");
        }

        selected.Value = false;
        bodyCalls = removeCalls = neighborCalls = 0;
        input = MaterialUI.InputChip("File", () => selected.Value,
            value => { bodyCalls++; selected.Value = value; }, () => removeCalls++, Glyphs.Checkmark);
        neighbor = MaterialUI.FilledButton("Neighbor", () => neighborCalls++);
        using (var ui = UITest.Mount(() => Row(input, neighbor).Gap(8).Padding(8), new Size(280, 100)))
        {
            Node body = input.Children[2];
            Node remove = input.Children[3];
            ui.Tab();
            Assert.IsTrue(body.IsFocused, "Tab enters the body action first");
            ui.Window.KeyDown(Key.Space); ui.Window.KeyUp(Key.Space);
            Assert.IsTrue(selected.Value);
            Assert.AreEqual(1, bodyCalls);
            ui.Tab();
            Assert.IsTrue(remove.IsFocused, "Tab reaches the separate trailing action");
            ui.Window.KeyDown(Key.Space); ui.Window.KeyUp(Key.Space);
            Assert.AreEqual(1, removeCalls);
            Assert.IsTrue(selected.Value, "Space on Remove does not toggle body selection");
            ui.Tab();
            Assert.IsTrue(neighbor.IsFocused);
            ui.Window.KeyDown(Key.Space); ui.Window.KeyUp(Key.Space);
            Assert.AreEqual(1, neighborCalls);
            Assert.AreEqual(1, removeCalls);
        }
    }

    [TestMethod]
    public void InputRemovalKeepsTargetsSeparateInRtlAndAtNarrowWidthAndDisablesBothActions()
    {
        var selected = new Signal<bool>(false);
        int bodyCalls = 0, removeCalls = 0;
        Node input = MaterialUI.InputChip("Recipient", () => selected.Value,
            value => { bodyCalls++; selected.Value = value; }, () => removeCalls++, Glyphs.Checkmark,
            leadingIcon: Glyphs.ChevronStart);
        using (var ui = UITest.Mount(() => Column(input).Padding(4).Direction(LayoutDirection.RightToLeft), new Size(180, 100)))
        {
            Node surface = input.Children[0], body = input.Children[2], remove = input.Children[3];
            Rect shell = UITest.BoundsOf(surface), overall = UITest.BoundsOf(input);
            Rect bodyBounds = UITest.BoundsOf(body), removeBounds = UITest.BoundsOf(remove);
            Rect icon = UITest.BoundsOf(ui.FindByTestId("input-remove-icon"));
            Assert.AreEqual(overall.X, shell.X, 0.01f);
            Assert.AreEqual(overall.Width, shell.Width, 0.01f, "RTL capsule covers the mirrored action cells");
            Assert.AreEqual(overall.Y + 8, shell.Y, 0.01f, "the mirrored capsule is centred in the chip's box");
            Assert.IsTrue(removeBounds.Left < bodyBounds.Left,
                $"RTL mirrors the trailing action to the logical end; input={Describe(UITest.BoundsOf(input))}, inputRtl={input.IsRightToLeft}, body={Describe(bodyBounds)}, remove={Describe(removeBounds)}");
            Assert.AreEqual(32, removeBounds.Width, 0.01f);
            Assert.AreEqual(48, bodyBounds.Height, 0.01f);
            Assert.AreEqual(18, icon.Width, 0.01f);
            Assert.AreEqual(Center(removeBounds).X, Center(icon).X, 0.01f);
            Assert.IsLessThanOrEqualTo(180, overall.Width, "the RTL label and leading icon fit without truncation");
            Assert.AreEqual(32, shell.Height, 0.01f);
            Assert.AreEqual(12, OutlineRadius(ui, shell), 0.01f);
        }

        Node narrowInput = MaterialUI.InputChip("Recipient", static () => false, static _ => { }, static () => { }, Glyphs.Checkmark);
        float naturalLabelWidth;
        using (var wideUi = UITest.Mount(() => Column(MaterialUI.InputChip("Recipient", static () => false, static _ => { },
            static () => { }, Glyphs.Checkmark)).Padding(4), new Size(240, 100)))
            naturalLabelWidth = UITest.BoundsOf(wideUi.FindByText("Recipient")).Width;
        using (var narrowUi = UITest.Mount(() => Column(narrowInput).Padding(4), new Size(128, 100)))
        {
            Rect narrowRoot = UITest.BoundsOf(narrowInput);
            Rect narrowLabel = UITest.BoundsOf(narrowUi.FindByText("Recipient"));
            Rect narrowBody = UITest.BoundsOf(narrowInput.Children[2]);
            Rect narrowRemove = UITest.BoundsOf(narrowInput.Children[3]);
            Assert.AreEqual(naturalLabelWidth, narrowLabel.Width, 0.5f, "the chip keeps the full visible label at the narrow width");
            Assert.IsLessThanOrEqualTo(128, narrowRoot.Width + 8, "the chip fits the available width after parent insets");
            Assert.AreEqual(32, narrowRemove.Width, 0.01f);
            Assert.IsTrue(narrowRemove.Right <= narrowRoot.Right + 1, "the remove target stays within the chip's end");
        }

        selected.Value = false;
        bodyCalls = removeCalls = 0;
        input = MaterialUI.InputChip("Disabled", () => selected.Value,
            value => { bodyCalls++; selected.Value = value; }, () => removeCalls++, Glyphs.Checkmark);
        input.IsEnabled = false;
        using var disabledUi = UITest.Mount(() => Column(input).Padding(8), new Size(240, 100));
        AccessibleElement bodySemantics = disabledUi.FindAccessible(SemanticRole.CheckBox, "Disabled");
        AccessibleElement removeSemantics = disabledUi.FindAccessible(SemanticRole.Button, "Remove Disabled");
        Assert.IsTrue(bodySemantics.IsDisabled);
        Assert.IsTrue(removeSemantics.IsDisabled);
        Rect bodyHit = UITest.BoundsOf(input.Children[2]), removeHit = UITest.BoundsOf(input.Children[3]);
        AccessibleElement removeAccessible = disabledUi.FindAccessible(SemanticRole.Button, "Remove Disabled");
        Assert.AreEqual(removeHit, removeAccessible.Bounds, "disabled remove semantics retain the 32 px target");
        Point bodyPoint = Center(bodyHit), removePoint = Center(removeHit);
        disabledUi.Window.Move(bodyPoint); disabledUi.Window.Down(bodyPoint); disabledUi.Window.Up(bodyPoint);
        disabledUi.Window.Move(removePoint); disabledUi.Window.Down(removePoint); disabledUi.Window.Up(removePoint);
        disabledUi.RunUntilIdle();
        Assert.AreEqual(0, bodyCalls);
        Assert.AreEqual(0, removeCalls);
        Assert.IsFalse(selected.Value);
    }

    private static float SurfaceRadius(UITest ui, Rect surface, Color color)
    {
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, surface) && Pixel.Of(quad.Background) == Pixel.Of(color))
                return quad.CornerRadii.TopLeft;
        return -1;
    }

    /// <summary>The drawn container of a chip that is not an input chip: the only child of its 48 px target.</summary>
    private static Node Visual(Node chip) => chip.Children[0];

    /// <summary>The corner of the outline painted at a rectangle, or -1 when none is.</summary>
    private static float OutlineRadius(UITest ui, Rect surface)
    {
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, surface) && quad.BorderWidths.Left > 0)
                return quad.CornerRadii.TopLeft;
        return -1;
    }

    private static void AssertHasSurfaceQuad(UITest ui, Rect surface, Color color, float radius, string? message = null)
    {
        bool found = false;
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, surface) && Pixel.Of(quad.Background) == Pixel.Of(color) &&
                MathF.Abs(quad.CornerRadii.TopLeft - radius) < 0.01f)
                found = true;
        Assert.IsTrue(found, message ?? $"capsule surface is painted with the expected fill and {radius}px corners");
    }

    [TestMethod]
    public void FilterSelectionChangesItsMaterialContainerAndExpressiveShape()
    {
        var selected = new Signal<bool>(false);
        Node filter = MaterialUI.FilterChip("Starred", () => selected.Value, value => selected.Value = value);
        using var ui = UITest.Mount(() => Column(filter).Padding(16).Theme(MaterialTheme.Light), new Size(260, 120));
        Rect bounds = UITest.BoundsOf(Visual(filter));
        float unselectedRadius = 0;
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, bounds))
                unselectedRadius = quad.CornerRadii.TopLeft;
        Assert.AreEqual(12, unselectedRadius, 0.01f);

        selected.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(4));
        float intermediateRadius = 0;
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, bounds))
                intermediateRadius = quad.CornerRadii.TopLeft;
        Assert.IsGreaterThan(12, intermediateRadius, "FastSpatial advances the corner radius during the selection transition");
        Assert.IsLessThan(16, intermediateRadius, "the first animation frame has not snapped to the full pill");

        ui.RunAnimations();
        bool hasSelectedFill = false;
        float selectedRadius = 0;
        foreach (Quad quad in ui.Scene.Quads)
            if (quad.Background == MaterialTheme.Light.Get(MaterialColors.SecondaryContainer) && Near(quad.Bounds, bounds))
            {
                hasSelectedFill = true;
                selectedRadius = quad.CornerRadii.TopLeft;
            }
        Assert.IsTrue(hasSelectedFill, "selection uses the Material secondary-container role");
        Assert.AreEqual(16, selectedRadius, 0.01f, "the selected Full token clamps to half the 32 px chip height");
    }

    [TestMethod]
    public void FilterPressKeepsTheContainerOnTheRippleShape()
    {
        Node filter = MaterialUI.FilterChip("Pressed", static () => false, static _ => { });
        using var ui = UITest.Mount(() => Column(filter).Padding(16).Theme(MaterialTheme.Light), new Size(260, 120));
        Rect bounds = UITest.BoundsOf(Visual(filter));
        Point point = UITest.CenterOf(filter);
        ui.Window.Move(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.Down(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));

        // The ripple clips its state layer to the chip's animated corner; the container must resolve the same corner
        // rather than snap to a pressed token of its own.
        float container = float.NaN;
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, bounds) && quad.BorderWidths.Left > 0)
                container = quad.CornerRadii.TopLeft;
        Assert.IsFalse(float.IsNaN(container), "the chip's outline is painted at its bounds");
        Assert.AreEqual(Visual(filter).CornerRadii.TopLeft, container, 0.01f,
            "the pressed container and the ripple share the morph's corner");
        Assert.IsGreaterThan(8, container, "the press starts from the unselected medium corner");
    }

    [TestMethod]
    public void FilterShapeReachesItsSelectedStateOnTheFirstReducedMotionFrame()
    {
        AppTheme.ReducesMotion = true;
        var selected = new Signal<bool>(false);
        Node filter = MaterialUI.FilterChip("Reduced motion", () => selected.Value, value => selected.Value = value);
        using var ui = UITest.Mount(() => Column(filter).Padding(16), new Size(260, 120));
        Rect bounds = UITest.BoundsOf(Visual(filter));

        selected.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float radius = 0;
        foreach (Quad quad in ui.Scene.Quads)
            if (Near(quad.Bounds, bounds) && quad.Background == MaterialTheme.Light.Get(MaterialColors.SecondaryContainer))
                radius = quad.CornerRadii.TopLeft;
        Assert.AreEqual(16, radius, 0.01f, "reduced motion settles at the target on the next frame");
    }

    [TestMethod]
    public void InputShapeMorphKeepsTheIndependentRemovalTargetAndLayout()
    {
        var selected = new Signal<bool>(false);
        int removes = 0;
        Node input = MaterialUI.InputChip("Recipient", () => selected.Value, value => selected.Value = value,
            () => removes++, Glyphs.Checkmark);
        using var ui = UITest.Mount(() => Column(input).Padding(16), new Size(320, 120));
        Node surface = input.Children[0];
        Node body = input.Children[2];
        Node remove = input.Children[3];
        Rect initialInputBounds = UITest.BoundsOf(input);
        Rect initialRemoveBounds = UITest.BoundsOf(remove);
        Rect surfaceBounds = UITest.BoundsOf(surface);
        Assert.AreEqual(32, surfaceBounds.Height, 0.01f, "the shared fill and outline remain a 32 px capsule");
        Assert.AreEqual(initialInputBounds.Width, surfaceBounds.Width, 0.01f, "the capsule exactly covers both action cells");
        Rect bodyBounds = UITest.BoundsOf(body);
        Assert.IsTrue(surfaceBounds.Left <= bodyBounds.Left && surfaceBounds.Right >= bodyBounds.Right);
        Assert.IsTrue(surfaceBounds.Left <= initialRemoveBounds.Left && surfaceBounds.Right >= initialRemoveBounds.Right);
        Rect removeIconBounds = UITest.BoundsOf(ui.FindByTestId("input-remove-icon"));
        Assert.AreEqual(initialRemoveBounds.X + (initialRemoveBounds.Width / 2), removeIconBounds.X + (removeIconBounds.Width / 2), 0.01f,
            "the 18 px icon remains centered within the remove target and the 32 px capsule");
        Assert.AreEqual(12, OutlineRadius(ui, surfaceBounds), 0.01f,
            "the rear, non-interactive layer paints the capsule's outline behind both hit targets");

        selected.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(initialInputBounds, UITest.BoundsOf(input), "morphing changes paint shape without changing layout");
        Assert.AreEqual(initialRemoveBounds, UITest.BoundsOf(remove), "the remove target stays in its independent sibling slot");
        Assert.AreEqual("Recipient", ui.FindAccessible(SemanticRole.CheckBox, "Recipient").Name);
        Assert.AreEqual("Remove Recipient", ui.FindAccessible(SemanticRole.Button, "Remove Recipient").Name);

        ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Button, "Remove Recipient"), SemanticAction.Click);
        Assert.AreEqual(1, removes);
        Assert.IsTrue(selected.Value, "removal does not change body selection");
    }

    [TestMethod]
    public void FilterAndInputKeepTheirLeadingContentInRightToLeftLayout()
    {
        var selected = new Signal<bool>(false);
        VectorPath mark = Glyphs.Checkmark;
        Node filter = MaterialUI.FilterChip("Unread", () => selected.Value, value => selected.Value = value, leadingIcon: mark);
        using (var ui = UITest.Mount(() => Column(filter).Padding(16).Direction(LayoutDirection.RightToLeft), new Size(280, 120)))
        {
            Node content = Visual(filter).Children[1];
            Assert.IsTrue(content.Children[0].Bounds.X > content.Children[1].Bounds.X, "the leading icon mirrors to the right");
        }

        Node input = MaterialUI.InputChip("Recipient", () => selected.Value, value => selected.Value = value,
            static () => { }, Glyphs.Checkmark, Glyphs.ChevronStart);
        using var inputUi = UITest.Mount(() => Column(input).Padding(16).Direction(LayoutDirection.RightToLeft), new Size(300, 120));
        Node inputContent = input.Children[1];
        Assert.IsTrue(inputContent.Children[0].Bounds.X > inputContent.Children[1].Bounds.X, "the input leading icon mirrors to the right");
    }

    [TestMethod]
    public void ALabelIsSixteenPixelsFromAnEdgeWithNoIconAndIconsKeepTheirSpacing()
    {
        VectorPath icon = Glyphs.Checkmark;
        Node plain = MaterialUI.AssistChip("Plain", static () => { });
        Node leading = MaterialUI.AssistChip("Leading", static () => { }, leadingIcon: icon);
        Node trailing = MaterialUI.AssistChip("Trailing", static () => { }, trailingIcon: icon);
        Node suggestion = MaterialUI.SuggestionChip("Suggestion", static () => { });
        Node filter = MaterialUI.FilterChip("Filter", static () => false, static _ => { });
        Node filterLeading = MaterialUI.FilterChip("FilterLeading", static () => false, static _ => { }, leadingIcon: icon);
        Node filterTrailing = MaterialUI.FilterChip("FilterTrailing", static () => false, static _ => { }, trailingIcon: icon);
        Node filterBoth = MaterialUI.FilterChip("FilterBoth", static () => false, static _ => { }, icon, icon);
        Node inputLeading = MaterialUI.InputChip("InputLeading", static () => false, static _ => { }, static () => { },
            icon, leadingIcon: icon);
        using var ui = UITest.Mount(
            () => Column(plain, leading, trailing, suggestion, filter, filterLeading, filterTrailing, filterBoth,
                inputLeading).AlignItems(Align.Start).Padding(8),
            new Size(320, 520));
        ui.RunUntilIdle();

        (float Start, float End, float Width) Label(Node chip, string text)
        {
            Rect shell = UITest.BoundsOf(Visual(chip));
            Rect label = UITest.BoundsOf(ui.FindByText(text));
            return (label.X - shell.X, shell.Right - label.Right, label.Width);
        }

        // Source: Chip.kt, ChipArrangement and AssistChipDefaults.ContentPadding: 8 of padding and 8 of spacing at an
        // end with no icon; an icon 8 from the edge and 8 from the label.
        (float start, float end, float width) = Label(plain, "Plain");
        Assert.AreEqual(16, start, 0.5f, "a bare label starts 16 px in");
        Assert.AreEqual(16, end, 0.5f, "and ends 16 px from the end");
        Assert.AreEqual(width + 32, UITest.BoundsOf(Visual(plain)).Width, 0.5f);
        (start, end, _) = Label(suggestion, "Suggestion");
        Assert.AreEqual(16, start, 0.5f);
        Assert.AreEqual(16, end, 0.5f);
        (start, end, _) = Label(leading, "Leading");
        Assert.AreEqual(8 + 18 + 8, start, 0.5f, "an assist chip's leading icon is 8 in and 8 from the label");
        Assert.AreEqual(16, end, 0.5f);
        (start, end, _) = Label(trailing, "Trailing");
        Assert.AreEqual(16, start, 0.5f);
        Assert.AreEqual(8 + 18 + 8, end, 0.5f, "an assist chip's trailing icon is 8 from the label and 8 from the end");

        // Source: Chip.kt, FilterChipDefaults.horizontalArrangement(hasLeadingIcon, hasTrailingIcon): an icon is 4
        // from the label; with a trailing icon only the label starts at 8 + 4 and the icon takes the 8.
        (start, end, _) = Label(filter, "Filter");
        Assert.AreEqual(16, start, 0.5f);
        Assert.AreEqual(16, end, 0.5f);
        (start, end, _) = Label(filterLeading, "FilterLeading");
        Assert.AreEqual(8 + 18 + 4, start, 0.5f, "a filter chip's leading icon is 4 from the label");
        Assert.AreEqual(16, end, 0.5f);
        (start, end, _) = Label(filterTrailing, "FilterTrailing");
        Assert.AreEqual(12, start, 0.5f, "with a trailing icon only, the label starts at the padding and the compact spacing");
        Assert.AreEqual(8 + 18 + 8, end, 0.5f);
        (start, end, _) = Label(filterBoth, "FilterBoth");
        Assert.AreEqual(8 + 18 + 4, start, 0.5f);
        Assert.AreEqual(8 + 18 + 4, end, 0.5f);

        // Source: Chip.kt, inputChipPadding: 8 at the start beside a leading icon.
        Rect inputShell = UITest.BoundsOf(inputLeading.Children[0]);
        Rect inputLabel = UITest.BoundsOf(ui.FindByText("InputLeading"));
        Assert.AreEqual(8 + 18 + 4, inputLabel.X - inputShell.X, 0.5f);
        Assert.AreEqual(4 + 18 + 8, inputShell.Right - inputLabel.Right, 0.5f, "the remove glyph is 4 from the label");
    }

    [TestMethod]
    public void IconsTakeTheColoursOfTheOverloadEachChipFollows()
    {
        VectorPath icon = Glyphs.Checkmark;
        Node assist = MaterialUI.AssistChip("Assist", static () => { }, trailingIcon: icon);
        Node filter = MaterialUI.FilterChip("Filter", static () => false, static _ => { }, leadingIcon: icon);
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(assist, filter).AlignItems(Align.Start).Padding(8).Background(surface).Theme(MaterialTheme.Light),
            new Size(240, 140));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        int Count(Node node, ColorToken role)
        {
            Rect bounds = UITest.BoundsOf(node);
            Pixel colour = Pixel.Of(MaterialTheme.Light.Get(role));
            int count = 0;
            for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
                for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
                    if (Pixel.Distance(shot[x, y], colour) <= 2)
                        count++;
            return count;
        }

        // Source: Chip.kt, defaultAssistChipColors: trailingIconContentColor is AssistChipTokens.IconColor, primary.
        Node trailing = Visual(assist).Children[1].Children[1];
        Assert.IsGreaterThan(0, Count(trailing, MaterialColors.Primary), "an assist chip's trailing icon is primary");

        // Source: Chip.kt, defaultTonalFilterChipColors: ChipsTokens.UnselectedLeadingIconColor, on-surface-variant.
        Node leading = Visual(filter).Children[1].Children[0];
        Assert.IsGreaterThan(0, Count(leading, MaterialColors.OnSurfaceVariant),
            "an unselected filter chip's leading icon is on-surface-variant");
        Assert.AreEqual(0, Count(leading, MaterialColors.Primary));
    }

    [TestMethod]
    public void AFlatChipShowsWhatItStandsOnAndADisabledFillFollowsTheSelectionOfTheMoment()
    {
        var selected = new Signal<bool>(false);
        var enabled = new Signal<bool>(true);
        Node assist = MaterialUI.AssistChip("Assist", static () => { });
        Node filter = MaterialUI.FilterChip("Filter", () => selected.Value, value => selected.Value = value);
        Color ground = MaterialTheme.Light.Get(MaterialColors.TertiaryContainer);
        using var ui = UITest.Mount(
            () => Column(assist, filter.Enabled(() => enabled.Value)).AlignItems(Align.Start).Padding(8)
                .Background(ground).Theme(MaterialTheme.Light),
            new Size(240, 140));
        ui.RunUntilIdle();

        Pixel Inside(Node chip)
        {
            Rect shell = UITest.BoundsOf(Visual(chip));
            return ui.Capture()[(int)shell.X + 5, (int)(shell.Y + (shell.Height / 2))];
        }

        // Source: Chip.kt, defaultAssistChipColors and defaultFilterChipColors: containerColor = Color.Transparent.
        Assert.IsLessThan(2, Pixel.Distance(Inside(assist), Pixel.Of(ground)), "a flat assist chip has no fill");
        Assert.IsLessThan(2, Pixel.Distance(Inside(filter), Pixel.Of(ground)), "nor an unselected flat filter chip");

        // Source: Chip.kt, defaultFilterChipColors.disabledSelectedContainerColor: on-surface at 12%, whatever the
        // chip's selection was when it was built.
        selected.Value = true;
        enabled.Value = false;
        ui.RunAnimations();
        Color onSurface = MaterialTheme.Light.Get(MaterialColors.OnSurface);
        Pixel filled = Pixel.Of(new Color(
            (onSurface.R * 0.12f) + (ground.R * 0.88f),
            (onSurface.G * 0.12f) + (ground.G * 0.88f),
            (onSurface.B * 0.12f) + (ground.B * 0.88f), 1));
        Assert.IsLessThan(3, Pixel.Distance(Inside(filter), filled),
            "a chip selected after it was built has the disabled selected container");

        selected.Value = false;
        ui.RunAnimations();
        Assert.IsLessThan(2, Pixel.Distance(Inside(filter), Pixel.Of(ground)),
            "and loses it when it is unselected while disabled");
    }

    [TestMethod]
    public void ADisabledElevatedChipCastsNoShadowAndAHoveredFlatFilterChipCastsOne()
    {
        Node elevated = MaterialUI.ElevatedAssistChip("Elevated", static () => { });
        Node disabled = MaterialUI.ElevatedAssistChip("Disabled", static () => { }).Enabled(false);
        Node filter = MaterialUI.FilterChip("Filter", static () => true, static _ => { });
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(elevated, disabled, filter).AlignItems(Align.Start).Padding(8).Background(surface)
                .Theme(MaterialTheme.Light),
            new Size(240, 200));
        ui.RunUntilIdle();
        Pixel bare = Pixel.Of(surface);

        Pixel Below(Node chip)
        {
            Rect shell = UITest.BoundsOf(Visual(chip));
            return ui.Capture()[(int)(shell.X + (shell.Width / 2)), (int)shell.Bottom + 1];
        }

        Assert.IsGreaterThan(1, Pixel.Distance(Below(elevated), bare), "an elevated chip casts its Level1 shadow");
        // Source: Chip.kt, elevatedAssistChipElevation: disabledElevation = ElevatedDisabledContainerElevation, Level0.
        Assert.IsLessThan(1, Pixel.Distance(Below(disabled), bare), "a disabled one casts none");

        // Source: Chip.kt, filterChipElevation: hoveredElevation = FlatSelectedHoverContainerElevation, Level1.
        Assert.IsLessThan(1, Pixel.Distance(Below(filter), bare), "a flat filter chip rests with no shadow");
        ui.Window.Move(UITest.CenterOf(filter));
        ui.RunAnimations();
        Assert.IsGreaterThan(1, Pixel.Distance(Below(filter), bare), "and rises to Level1 under a hover");

        // Source: Chip.kt, filterChipElevation: pressedElevation = FlatSelectedPressedContainerElevation, Level0.
        ui.Window.Down(UITest.CenterOf(filter));
        ui.RunAnimations();
        Assert.IsLessThan(1, Pixel.Distance(Below(filter), bare), "and goes back to Level0 while it is pressed");
        ui.Window.Up(UITest.CenterOf(filter));
    }

    [TestMethod]
    public void AChipRipplesWhereItIsPressedAndFromItsCentreForAKey()
    {
        Node assist = MaterialUI.AssistChip("A chip to press", static () => { });
        Node input = MaterialUI.InputChip("An input chip to press", static () => false, static _ => { },
            static () => { }, Glyphs.Checkmark);
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(assist, input).AlignItems(Align.Start).Padding(8).Background(surface).Theme(MaterialTheme.Light),
            new Size(320, 160));
        ui.RunUntilIdle();

        foreach ((Node target, Rect shell) in new[]
        {
            (assist, UITest.BoundsOf(Visual(assist))),
            (input.Children[2], UITest.BoundsOf(input.Children[0])),
        })
        {
            int y = (int)shell.Y + 4;
            int centre = (int)(shell.X + (shell.Width / 2));
            var press = new Point(shell.X + 12, shell.Y + 16);
            ui.Window.Move(press);
            ui.RunAnimations();
            Pixel hovered = ui.Capture()[(int)shell.X + 12, y];

            // The ripple starts where the pointer went down: one frame in it covers that end and not the far one.
            ui.Window.Down(press);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            Image early = ui.Capture();
            Assert.IsGreaterThan(2, Pixel.Distance(early[(int)shell.X + 12, y], hovered),
                "a pointer press draws a ripple at the point of the press");
            Assert.IsLessThan(2, Pixel.Distance(early[(int)shell.Right - 6, y], hovered),
                "which has not yet reached the far end");
            ui.Window.Up(press);
            ui.Window.Leave();
            ui.RunAnimations();

            Assert.IsTrue(target.Focus());
            ui.RunAnimations();
            Pixel focused = ui.Capture()[centre, y];
            ui.Window.KeyDown(Key.Space);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            Assert.IsGreaterThan(2, Pixel.Distance(ui.Capture()[centre, y], focused),
                "a key press draws the ripple from the centre");
            ui.Window.KeyUp(Key.Space);
            ui.RunAnimations();
        }
    }

    [TestMethod]
    public void TheStateLayerIsTheContainersContentColourAndDisabledContentIsTheSchemesOnSurface()
    {
        Node filter = MaterialUI.FilterChip("Filter", static () => false, static _ => { });
        Node disabled = MaterialUI.AssistChip("MMMM", static () => { }).Enabled(false);
        // A scheme whose on-surface is like no baseline role, so a colour taken from it shows.
        Theme theme = MaterialTheme.Light.With(builder => builder.Set(MaterialColors.OnSurface, Color.Hex(0xC00000)));
        Color surface = theme.Get(MaterialColors.Surface);
        Color onSurface = theme.Get(MaterialColors.OnSurface);
        using var ui = UITest.Mount(
            () => Column(filter, disabled).AlignItems(Align.Start).Padding(8).Background(surface).Theme(theme),
            new Size(240, 160));
        ui.RunUntilIdle();
        static Pixel Over(Color top, float opacity, Color bottom) => Pixel.Of(new Color(
            (top.R * opacity) + (bottom.R * (1 - opacity)), (top.G * opacity) + (bottom.G * (1 - opacity)),
            (top.B * opacity) + (bottom.B * (1 - opacity)), 1));

        // Source: Surface.kt, Surface(onClick): the ripple takes the content colour, which over a transparent
        // container is the on-surface of where the chip stands, not the label's on-surface-variant.
        Rect shell = UITest.BoundsOf(Visual(filter));
        ui.Window.Move(UITest.CenterOf(filter));
        ui.RunAnimations();
        Assert.IsLessThan(2, Pixel.Distance(ui.Capture()[(int)shell.X + 5, (int)shell.Y + 5], Over(onSurface, 0.08f, surface)),
            "the hover layer of an unselected chip is on-surface at 8%");
        ui.Window.Leave();
        ui.RunAnimations();

        // Source: AssistChipTokens.kt, DisabledLabelTextColor and DisabledLabelTextOpacity: the scheme's on-surface at
        // 38%. The most covered pixel of the label is that colour over the surface.
        Rect label = UITest.BoundsOf(ui.FindByText("MMMM"));
        Image shot = ui.Capture();
        Pixel bare = Pixel.Of(surface);
        Pixel darkest = bare;
        for (int x = (int)label.X; x < (int)label.Right; x++)
            for (int y = (int)label.Y; y < (int)label.Bottom; y++)
                if (Pixel.Distance(shot[x, y], bare) > Pixel.Distance(darkest, bare))
                    darkest = shot[x, y];
        Assert.IsLessThan(8, Pixel.Distance(darkest, Over(onSurface, 0.38f, surface)),
            "a disabled label is the scheme's on-surface at 38%");
    }

    [TestMethod]
    public void AChipAnswersAcrossItsFortyEightPixelTargetAndToEnter()
    {
        int clicks = 0;
        var selected = new Signal<bool>(false);
        Node assist = MaterialUI.AssistChip("Go", () => clicks++);
        Node filter = MaterialUI.FilterChip("Filter", () => selected.Value, value => selected.Value = value);
        using var ui = UITest.Mount(
            () => Column(assist, filter).AlignItems(Align.Start).Padding(8), new Size(240, 160));
        ui.RunUntilIdle();

        // Source: Surface.kt, Surface(onClick), minimumInteractiveComponentSize.
        Rect target = UITest.BoundsOf(assist);
        Rect shell = UITest.BoundsOf(Visual(assist));
        Assert.AreEqual(48, target.Height, 0.01f);
        Assert.IsGreaterThanOrEqualTo(48, target.Width);
        Assert.AreEqual(32, shell.Height, 0.01f);
        Assert.AreEqual(target.Y + 8, shell.Y, 0.01f, "the container is centred in its target");
        ui.Window.Click(new Point(shell.X + (shell.Width / 2), shell.Y - 5));
        Assert.AreEqual(1, clicks, "a click above the container, inside the target, activates the chip");

        // Source: Clickable.kt, KeyEvent.isEnter.
        Assert.IsTrue(filter.Focus());
        ui.Press(Key.Enter);
        Assert.IsTrue(selected.Value, "Enter toggles a filter chip");
        ui.Press(Key.Space);
        Assert.IsFalse(selected.Value, "as Space does");
    }

    [TestMethod]
    public void AnInputChipAnswersAlongItsWholeLabel()
    {
        var selected = new Signal<bool>(false);
        int removes = 0;
        Node input = MaterialUI.InputChip("A recipient with a long name", () => selected.Value,
            value => selected.Value = value, () => removes++, Glyphs.Checkmark);
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(input).AlignItems(Align.Start).Padding(8).Background(surface).Theme(MaterialTheme.Light),
            new Size(360, 100));
        ui.RunUntilIdle();
        Rect label = UITest.BoundsOf(ui.FindByText("A recipient with a long name"));
        Rect shell = UITest.BoundsOf(input.Children[0]);
        var nearTheEnd = new Point(label.Right - 4, label.Y + (label.Height / 2));
        Assert.IsGreaterThan(48, nearTheEnd.X - shell.X, "the point is past the first 48 px of the chip");

        ui.Window.Move(nearTheEnd);
        ui.RunAnimations();
        Assert.IsGreaterThan(2, Pixel.Distance(ui.Capture()[(int)shell.X + 5, (int)shell.Y + 4], Pixel.Of(surface)),
            "hovering the end of the label shows the chip's hover layer");

        ui.Window.Down(nearTheEnd);
        ui.Window.Up(nearTheEnd);
        ui.RunAnimations();
        Assert.IsTrue(selected.Value, "a click at the end of the label selects the chip");
        Assert.AreEqual(0, removes);

        Assert.IsTrue(input.Children[2].Focus());
        ui.Press(Key.Enter);
        Assert.IsFalse(selected.Value, "Enter toggles the chip's body");
    }

    [TestMethod]
    public void ALeadingIconShownOnlyWhenSelectedExpandsInAndMovesTheLabel()
    {
        var selected = new Signal<bool>(false);
        Node filter = MaterialUI.FilterChip("Starred", () => selected.Value, value => selected.Value = value,
            leadingIcon: Glyphs.Checkmark, leadingIconWhenSelected: true);
        using var ui = UITest.Mount(() => Column(filter).AlignItems(Align.Start).Padding(8), new Size(240, 100));
        ui.RunUntilIdle();
        float label = UITest.BoundsOf(ui.FindByText("Starred")).Width;
        Rect resting = UITest.BoundsOf(Visual(filter));
        Assert.AreEqual(label + 32, resting.Width, 0.5f, "an unselected chip is its label and 16 px each side");
        Assert.AreEqual(16, UITest.BoundsOf(ui.FindByText("Starred")).X - resting.X, 0.5f);

        selected.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float early = UITest.BoundsOf(Visual(filter)).Width;
        // Source: Chip.kt, AnimatingChipContent: the leading content expands from the start.
        Assert.IsGreaterThan(label + 16, early, "the chip has started to make room");
        Assert.IsLessThan(label + 46, early, "the icon is still expanding two frames in");

        ui.RunAnimations();
        Rect shown = UITest.BoundsOf(Visual(filter));
        Assert.AreEqual(label + 8 + 18 + 4 + 16, shown.Width, 0.5f, "the selected chip has made room for the icon");
        Assert.AreEqual(8 + 18 + 4, UITest.BoundsOf(ui.FindByText("Starred")).X - shown.X, 0.5f);

        selected.Value = false;
        ui.RunAnimations();
        Assert.AreEqual(label + 32, UITest.BoundsOf(Visual(filter)).Width, 0.5f, "and gives it back when unselected");
    }

    private static bool Near(Rect a, Rect b) =>
        MathF.Abs(a.X - b.X) < 0.01f && MathF.Abs(a.Y - b.Y) < 0.01f &&
        MathF.Abs(a.Width - b.Width) < 0.01f && MathF.Abs(a.Height - b.Height) < 0.01f;

    private static Point Center(Rect rect) => new(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
    private static string Describe(Rect rect) => $"({rect.X:0.##},{rect.Y:0.##},{rect.Width:0.##},{rect.Height:0.##})";
}
