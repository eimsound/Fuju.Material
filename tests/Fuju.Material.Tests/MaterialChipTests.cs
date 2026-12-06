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
            Assert.AreEqual(MaterialChip.Height, assist.Bounds.Height, 0.01f);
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
        AssertHasSurfaceQuad(ui, UITest.BoundsOf(assist),
            MaterialTheme.Light.Get(MaterialColors.Surface), 8,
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
        Assert.AreEqual(inputBounds.X + 8, bounds.X, 0.5f, "the avatar takes the reference's start inset");
        Assert.AreEqual(8, label.X - bounds.Right, 0.5f, "the label follows the avatar with the 8 px gap");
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
        Assert.AreEqual(overall.Y, shell.Y, 0.01f, "the capsule is the chip's own 32 px height");
        Assert.AreEqual(32, overall.Height, 0.01f, "a row of chips shares one height");
        Assert.AreEqual(48, bodyBounds.Height, 0.01f, "the body target reaches above and below the capsule");
        Assert.AreEqual(overall.Y - 8, bodyBounds.Y, 0.01f);
        Assert.AreEqual(overall.Y - 8, removeBounds.Y, 0.01f);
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

        Pixel surfacePixel = ui.Capture()[(int)(removeBounds.Left + 3), (int)Center(shell).Y];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Surface)), surfacePixel) <= 1,
            "the shell fill continues behind the trailing hit cell");
        Pixel borderPixel = ui.Capture()[(int)shell.X, (int)Center(shell).Y];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OutlineVariant)), borderPixel) <= 2,
            "the unselected capsule outline continues under the trailing target");
        AssertHasSurfaceQuad(ui, shell, MaterialTheme.Light.Get(MaterialColors.Surface), 12);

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
        Assert.AreEqual(12, SurfaceRadius(ui, shell, MaterialTheme.Light.Get(MaterialColors.Surface)), 0.01f,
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
            Assert.AreEqual(overall.Y, shell.Y, 0.01f, "the mirrored chip capsule keeps the chip's height");
            Assert.IsTrue(removeBounds.Left < bodyBounds.Left,
                $"RTL mirrors the trailing action to the logical end; input={Describe(UITest.BoundsOf(input))}, inputRtl={input.IsRightToLeft}, body={Describe(bodyBounds)}, remove={Describe(removeBounds)}");
            Assert.AreEqual(32, removeBounds.Width, 0.01f);
            Assert.AreEqual(48, bodyBounds.Height, 0.01f);
            Assert.AreEqual(18, icon.Width, 0.01f);
            Assert.AreEqual(Center(removeBounds).X, Center(icon).X, 0.01f);
            Assert.IsLessThanOrEqualTo(180, overall.Width, "the RTL label and leading icon fit without truncation");
            Assert.AreEqual(32, shell.Height, 0.01f);
            AssertHasSurfaceQuad(ui, shell, MaterialTheme.Light.Get(MaterialColors.Surface), 12);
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
        Rect bounds = UITest.BoundsOf(filter);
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
        Rect bounds = UITest.BoundsOf(filter);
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
        Assert.AreEqual(filter.CornerRadii.TopLeft, container, 0.01f,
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
        Rect bounds = UITest.BoundsOf(filter);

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
        bool hasUnselectedSurface = false;
        foreach (Quad quad in ui.Scene.Quads)
            hasUnselectedSurface |= quad.Background == MaterialTheme.Light.Get(MaterialColors.Surface)
                && Near(quad.Bounds, surfaceBounds);
        Assert.IsTrue(hasUnselectedSurface, "the rear, non-interactive layer paints the capsule behind both hit targets");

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
            Node content = filter.Children[1];
            Assert.IsTrue(content.Children[0].Bounds.X > content.Children[1].Bounds.X, "the leading icon mirrors to the right");
        }

        Node input = MaterialUI.InputChip("Recipient", () => selected.Value, value => selected.Value = value,
            static () => { }, Glyphs.Checkmark, Glyphs.ChevronStart);
        using var inputUi = UITest.Mount(() => Column(input).Padding(16).Direction(LayoutDirection.RightToLeft), new Size(300, 120));
        Node inputContent = input.Children[1];
        Assert.IsTrue(inputContent.Children[0].Bounds.X > inputContent.Children[1].Bounds.X, "the input leading icon mirrors to the right");
    }

    private static bool Near(Rect a, Rect b) =>
        MathF.Abs(a.X - b.X) < 0.01f && MathF.Abs(a.Y - b.Y) < 0.01f &&
        MathF.Abs(a.Width - b.Width) < 0.01f && MathF.Abs(a.Height - b.Height) < 0.01f;

    private static Point Center(Rect rect) => new(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
    private static string Describe(Rect rect) => $"({rect.X:0.##},{rect.Y:0.##},{rect.Width:0.##},{rect.Height:0.##})";
}
