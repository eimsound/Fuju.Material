using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSplitButtonTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void PrimaryAndControlledTrailingTriggerRemainSeparateActions()
    {
        int primary = 0, trailing = 0;
        Node primaryButton = MaterialButton.Filled("Save", () => primary++);
        Node trailingButton = MaterialButton.Filled("More options", () => trailing++);
        Node split = MaterialSplitButton.Create(primaryButton, trailingButton);
        using var ui = UITest.Mount(() => split, new Size(400, 120));

        Assert.AreEqual(MaterialSplitButton.Spacing,
            UITest.BoundsOf(trailingButton).X - (UITest.BoundsOf(primaryButton).X + UITest.BoundsOf(primaryButton).Width), 0.01f);
        ui.Click(primaryButton);
        Assert.AreEqual(1, primary);
        Assert.AreEqual(0, trailing);
        ui.Click(trailingButton);
        Assert.AreEqual(1, primary);
        Assert.AreEqual(1, trailing);
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "Save").Role);
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "More options").Role);
    }

    [TestMethod]
    public void SplitGeometryMirrorsAndInnerCornersMorphBetweenFrames()
    {
        Node primary = MaterialButton.Filled("Save", static () => { });
        Node trailing = MaterialIconButton.Standard("Options", Glyphs.More, static () => { });
        Node split = MaterialSplitButton.Create(primary, trailing, MaterialButtonSize.Small);
        {
            using var ui = UITest.Mount(() => split, new Size(360, 120));
            Node primaryVisual = primary.Children[0];
            Node trailingVisual = trailing.Children[0];
            Assert.AreEqual(primaryVisual.Bounds.Height / 2, primaryVisual.CornerRadii.TopLeft, 0.01f);
            Assert.AreEqual(4, primaryVisual.CornerRadii.TopRight, 0.01f);
            Assert.AreEqual(4, trailingVisual.CornerRadii.TopLeft, 0.01f);
            Assert.AreEqual(trailingVisual.Bounds.Height / 2, trailingVisual.CornerRadii.TopRight, 0.01f);

            Point point = UITest.CenterOf(primary);
            ui.Window.Move(point);
            ui.Window.Down(point);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
            float intermediate = primaryVisual.CornerRadii.TopRight;
            Assert.IsGreaterThan(4, intermediate);
            Assert.IsLessThan(12, intermediate, "Small split pressed/hover inner corners approach the 12 px token");
            ui.Window.Up(point);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        }

        primary = MaterialButton.Filled("Save", static () => { });
        trailing = MaterialIconButton.Standard("Options", Glyphs.More, static () => { });
        using var rtl = UITest.Mount(
            () => Column(MaterialSplitButton.Create(primary, trailing, MaterialButtonSize.Small)).Direction(LayoutDirection.RightToLeft),
            new Size(360, 120));
        Assert.AreEqual(4, primary.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(primary.Children[0].Bounds.Height / 2, primary.Children[0].CornerRadii.TopRight, 0.01f);
        Assert.AreEqual(trailing.Children[0].Bounds.Height / 2, trailing.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(4, trailing.Children[0].CornerRadii.TopRight, 0.01f);
    }

    [TestMethod]
    public void SmallSplitTargetsIncludeSpaceAboveEachVisualWithoutCrossTriggering()
    {
        foreach (MaterialButtonSize size in new[] { MaterialButtonSize.XSmall, MaterialButtonSize.Small })
        foreach (bool rtl in new[] { false, true })
        {
            int primaryCalls = 0, trailingCalls = 0;
            Node primary = MaterialButton.Filled("Save", () => primaryCalls++, size: size);
            Node trailing = MaterialIconButton.Standard("Options", Glyphs.More, () => trailingCalls++,
                size: size == MaterialButtonSize.XSmall ? MaterialIconButtonSize.XSmall : MaterialIconButtonSize.Small);
            Node split = MaterialSplitButton.Create(primary, trailing, size);
            using var ui = UITest.Mount(() => split.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(360, 100));

            Node primaryVisual = primary.Children[0];
            Node trailingVisual = trailing.Children[0];
            Assert.AreEqual(size == MaterialButtonSize.XSmall ? 32 : 40, primaryVisual.Bounds.Height, 0.01f);
            Assert.AreEqual(primaryVisual.Bounds.Height, trailingVisual.Bounds.Height, 0.01f);
            Assert.AreEqual(48, primary.Bounds.Height, 0.01f);
            Assert.AreEqual(48, trailing.Bounds.Height, 0.01f);

            Point primaryTop = new(primary.Bounds.X + primary.Bounds.Width / 2, primary.Bounds.Y + 1);
            ui.Window.Click(primaryTop);
            Assert.AreEqual(1, primaryCalls, $"primary top target: {size}, RTL={rtl}");
            Assert.AreEqual(0, trailingCalls);

            Point trailingTop = new(trailing.Bounds.X + trailing.Bounds.Width / 2, trailing.Bounds.Y + 1);
            ui.Window.Click(trailingTop);
            Assert.AreEqual(1, primaryCalls);
            Assert.AreEqual(1, trailingCalls, $"trailing top target: {size}, RTL={rtl}");
        }
    }

    [TestMethod]
    public void SplitNodeFactoryKeepsCustomTargetsAndButtonsOutsideItKeepTheirOwnEnvelope()
    {
        int primaryCalls = 0, trailingCalls = 0;
        Node customPrimary = Stack().Width(72).Height(32).Clickable(() => primaryCalls++);
        Node customTrailing = Stack().Width(48).Height(32).Clickable(() => trailingCalls++);
        Node customSplit = MaterialSplitButton.Create(customPrimary, customTrailing, MaterialButtonSize.XSmall);
        using (var ui = UITest.Mount(() => customSplit, new Size(240, 100)))
        {
            Assert.AreEqual(48, customPrimary.Bounds.Height, 0.01f);
            Assert.AreEqual(48, customTrailing.Bounds.Height, 0.01f);
            ui.Click(customPrimary);
            ui.Click(customTrailing);
            Assert.AreEqual(1, primaryCalls);
            Assert.AreEqual(1, trailingCalls);
        }

        // The relaxed child constraints are opted into by MaterialSplitButton.Create alone: a button
        // outside a split still centres its token-sized visual inside the standard 48 px target.
        Node regular = MaterialButton.Filled("Save", static () => { }, size: MaterialButtonSize.XSmall);
        using var regularUi = UITest.Mount(() => Column(regular).AlignItems(Align.Start), new Size(300, 100));
        Assert.AreEqual(48, regular.Bounds.Height, 0.01f);
        Assert.AreEqual(32, regular.Children[0].Bounds.Height, 0.01f,
            "a button outside a split never asks for the relaxed child constraints");
    }

    [TestMethod]
    public void ControlledTrailingToggleIsKeyboardOperableAndDoesNotInvokePrimary()
    {
        var expanded = new Signal<bool>(false);
        int primaryCalls = 0;
        Node split = MaterialSplitButton.CreateControlledTrigger(MaterialButtonVariant.Filled, "Save",
            () => primaryCalls++, "More options", Glyphs.More, () => expanded.Value,
            value => expanded.Value = value);
        using var ui = UITest.Mount(() => split, new Size(360, 120));
        Node trailingVisual = split.Children[1].Children[0];

        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(ui.Tab());
        Assert.IsFalse(ui.FindAccessible(SemanticRole.Button, "More options").IsDisabled);
        ui.Press(Key.Space);
        Assert.IsTrue(expanded.Value);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        Assert.IsGreaterThan(4, trailingVisual.CornerRadii.TopLeft);
        Assert.IsLessThan(20, trailingVisual.CornerRadii.TopLeft);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(trailingVisual.Bounds.Height / 2, trailingVisual.CornerRadii.TopLeft, 0.01f, "expanded toggle uses the selected inner-corner token");
        Assert.AreEqual(0, primaryCalls);
        ui.Click(split.Children[0]);
        Assert.AreEqual(1, primaryCalls);
        Assert.IsTrue(expanded.Value, "primary action does not change trailing controlled state");
    }

    [TestMethod]
    public void IntegratedMenuTriggerSupportsKeyboardNavigationAndEscapeDismissal()
    {
        int primaryCalls = 0, menuCalls = 0;
        Node split = MaterialSplitButton.CreateMenu(MaterialButtonVariant.Filled, "Save", () => primaryCalls++,
            "Save options", Glyphs.More, [MenuFlyoutItem("Save a copy", () => menuCalls++)]);
        using var ui = UITest.Mount(() => split, new Size(400, 140));
        Node trigger = split.Children[1];

        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(ui.Press(Key.Enter), "Enter opens the trailing menu trigger");
        Assert.AreEqual(1, ui.Host.OpenPopupHosts.Count);
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.AreEqual(0, ui.Host.OpenPopupHosts.Count, "Escape dismisses the hosted menu");
        Assert.AreEqual(0, primaryCalls);

        ui.Click(trigger);
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual(1, menuCalls);
        Assert.AreEqual(0, primaryCalls);
    }

    [TestMethod]
    public void SplitFactoriesCoverFourTreatmentsAndAllFiveTokenSizes()
    {
        MaterialButtonVariant[] variants =
        [MaterialButtonVariant.Elevated, MaterialButtonVariant.Filled, MaterialButtonVariant.FilledTonal, MaterialButtonVariant.Outlined];
        MaterialButtonSize[] sizes =
        [MaterialButtonSize.XSmall, MaterialButtonSize.Small, MaterialButtonSize.Medium, MaterialButtonSize.Large, MaterialButtonSize.XLarge];
        float[] heights = [32, 40, 56, 96, 136];
        float[] trailingWidths = [48, 48, 56, 96, 136];
        foreach (MaterialButtonVariant variant in variants)
        foreach (MaterialButtonSize size in sizes)
        {
            bool expanded = false;
            Node split = MaterialSplitButton.Create(variant, "Primary", static () => { }, "Options", Glyphs.More,
                () => expanded, value => expanded = value, size);
            using var ui = UITest.Mount(() => split, new Size(500, 180));
            Node primaryVisual = split.Children[0].Children[0];
            Node trailingVisual = split.Children[1].Children[0];
            int index = (int)size;
            Assert.AreEqual(heights[index], primaryVisual.Bounds.Height, 0.01f, $"{variant}/{size}: primary token height");
            Assert.AreEqual(heights[index], trailingVisual.Bounds.Height, 0.01f, $"{variant}/{size}: trailing token height");
            Assert.AreEqual(trailingWidths[index], trailingVisual.Bounds.Width, 0.01f, $"{variant}/{size}: trailing token width");
        }
    }

    [TestMethod]
    public void DisabledPrimaryIsSkippedAndCannotFireWhileTrailingRemainsFocusable()
    {
        int primaryCalls = 0;
        Node primary = MaterialButton.Filled("Save", () => primaryCalls++).Enabled(false);
        Node trailing = MaterialIconButton.Standard("Options", Glyphs.More, static () => { });
        Node split = MaterialSplitButton.Create(primary, trailing);
        using var ui = UITest.Mount(() => split, new Size(360, 120));

        ui.Click(primary);
        Assert.AreEqual(0, primaryCalls);
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(trailing.IsFocused);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Save").IsDisabled);
    }
}
