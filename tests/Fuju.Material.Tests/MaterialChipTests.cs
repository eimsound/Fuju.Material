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
        Node assist = MaterialChip.Assist("Assist", () => calls++);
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

        Node suggestion = MaterialChip.ElevatedSuggestion("Suggestion", () => calls++);
        using var second = UITest.Mount(() => Column(suggestion).Padding(16), new Size(260, 120));
        Assert.AreEqual("Suggestion", second.FindAccessible(SemanticRole.Button, "Suggestion").Name);
    }

    [TestMethod]
    public void FilterExposesCheckedStateAndTogglesOnClickAndKeyboard()
    {
        var selected = new Signal<bool>(false);
        Node filter = MaterialChip.Filter("Recent", () => selected.Value, value => selected.Value = value);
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
        Node filter = MaterialChip.Filter("Disabled filter", () => selected.Value, value => selected.Value = value);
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
            Node filter = MaterialChip.Filter("Theme filter", () => selected.Value, value => selected.Value = value);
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
        Node input = MaterialChip.Input("Recipient", () => selected.Value,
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
        Node input = MaterialChip.Input("File", () => selected.Value,
            value => { bodyCalls++; selected.Value = value; }, () => removeCalls++, Glyphs.Checkmark);
        using var ui = UITest.Mount(() => Column(input).Padding(16), new Size(300, 120));
        Node remove = input.Children[1].Children[1];

        Rect target = UITest.BoundsOf(remove);
        Assert.AreEqual(MaterialChip.IconSize, target.Width, 0.01f);
        Assert.AreEqual(48, target.Height, 0.01f);

        Point edge = new(target.Right - 1, target.Bottom - 1);
        ui.Window.Move(edge); ui.Window.Down(edge); ui.Window.Up(edge); ui.RunUntilIdle();
        Assert.AreEqual(1, removeCalls);
        Assert.AreEqual(0, bodyCalls);
        Assert.IsFalse(selected.Value);

        ui.Tab();
        ui.Tab();
        ui.Window.KeyDown(Key.Space);
        ui.Window.KeyUp(Key.Space);
        Assert.AreEqual(2, removeCalls);
        Assert.AreEqual(0, bodyCalls);
        Assert.IsFalse(selected.Value);
    }

    [TestMethod]
    public void FilterSelectionChangesItsMaterialContainerAndExpressiveShape()
    {
        var selected = new Signal<bool>(false);
        Node filter = MaterialChip.Filter("Starred", () => selected.Value, value => selected.Value = value);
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
    public void FilterShapeReachesItsSelectedStateOnTheFirstReducedMotionFrame()
    {
        AppTheme.ReducesMotion = true;
        var selected = new Signal<bool>(false);
        Node filter = MaterialChip.Filter("Reduced motion", () => selected.Value, value => selected.Value = value);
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
        Node input = MaterialChip.Input("Recipient", () => selected.Value, value => selected.Value = value,
            () => removes++, Glyphs.Checkmark);
        using var ui = UITest.Mount(() => Column(input).Padding(16), new Size(320, 120));
        Node surface = input.Children[0];
        Node interactionRow = input.Children[1];
        Node remove = interactionRow.Children[1];
        Rect initialInputBounds = UITest.BoundsOf(input);
        Rect initialRemoveBounds = UITest.BoundsOf(remove);
        Rect surfaceBounds = UITest.BoundsOf(surface);
        Assert.AreEqual(32, surfaceBounds.Height, 0.01f, "the shared fill and outline remain a 32 px capsule");
        Assert.AreEqual(initialInputBounds.Width, surfaceBounds.Width, 0.01f, "the capsule spans the action slot without a trailing width gap");
        Rect bodyBounds = UITest.BoundsOf(interactionRow.Children[0]);
        Assert.IsTrue(surfaceBounds.Left <= bodyBounds.Left && surfaceBounds.Right >= bodyBounds.Right);
        Assert.IsTrue(surfaceBounds.Left <= initialRemoveBounds.Left && surfaceBounds.Right >= initialRemoveBounds.Right);
        Rect removeIconBounds = UITest.BoundsOf(interactionRow.Children[1].Children[0]);
        Assert.AreEqual(initialRemoveBounds.X + (initialRemoveBounds.Width / 2), removeIconBounds.X + (removeIconBounds.Width / 2), 0.01f,
            "the 18 px icon remains centered in its pinned trailing visual slot");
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
        Node filter = MaterialChip.Filter("Unread", () => selected.Value, value => selected.Value = value, leadingIcon: mark);
        using (var ui = UITest.Mount(() => Column(filter).Padding(16).Direction(LayoutDirection.RightToLeft), new Size(280, 120)))
        {
            Node content = filter.Children[1];
            Assert.IsTrue(content.Children[0].Bounds.X > content.Children[1].Bounds.X, "the leading icon mirrors to the right");
        }

        Node input = MaterialChip.Input("Recipient", () => selected.Value, value => selected.Value = value,
            static () => { }, Glyphs.Checkmark, Glyphs.ChevronStart);
        using var inputUi = UITest.Mount(() => Column(input).Padding(16).Direction(LayoutDirection.RightToLeft), new Size(300, 120));
        Node body = input.Children[1].Children[0];
        Node inputContent = body.Children[1];
        Assert.IsTrue(inputContent.Children[0].Bounds.X > inputContent.Children[1].Bounds.X, "the input leading icon mirrors to the right");
    }

    private static bool Near(Rect a, Rect b) =>
        MathF.Abs(a.X - b.X) < 0.01f && MathF.Abs(a.Y - b.Y) < 0.01f &&
        MathF.Abs(a.Width - b.Width) < 0.01f && MathF.Abs(a.Height - b.Height) < 0.01f;
}
