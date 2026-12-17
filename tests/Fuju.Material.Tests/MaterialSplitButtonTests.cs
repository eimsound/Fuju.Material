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
        Node primaryButton = MaterialUI.FilledButton("Save", () => primary++);
        Node trailingButton = MaterialUI.FilledButton("More options", () => trailing++);
        Node split = MaterialUI.SplitButton(primaryButton, trailingButton);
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
        Node primary = MaterialUI.FilledButton("Save", static () => { });
        Node trailing = MaterialUI.IconButton("Options", Glyphs.More, static () => { });
        Node split = MaterialUI.SplitButton(primary, trailing, MaterialButtonSize.Small);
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
            ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
            Assert.AreEqual(4, primaryVisual.CornerRadii.TopRight, 0.01f,
                "hover does not change the split inner corner; the pinned source morphs on press and checked only");
            ui.Window.Down(point);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
            float intermediate = primaryVisual.CornerRadii.TopRight;
            Assert.IsGreaterThan(4, intermediate);
            Assert.IsLessThan(12, intermediate, "Small split pressed inner corner approaches the 12 px token");
            ui.Window.Up(point);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        }

        primary = MaterialUI.FilledButton("Save", static () => { });
        trailing = MaterialUI.IconButton("Options", Glyphs.More, static () => { });
        using var rtl = UITest.Mount(
            () => Column(MaterialUI.SplitButton(primary, trailing, MaterialButtonSize.Small)).Direction(LayoutDirection.RightToLeft),
            new Size(360, 120));
        Assert.AreEqual(4, primary.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(primary.Children[0].Bounds.Height / 2, primary.Children[0].CornerRadii.TopRight, 0.01f);
        Assert.AreEqual(trailing.Children[0].Bounds.Height / 2, trailing.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(4, trailing.Children[0].CornerRadii.TopRight, 0.01f);
    }

    [TestMethod]
    public void TrailingSplitContainerAndHoverLayerShareItsSplitShape()
    {
        Node split = MaterialUI.MenuSplitButton(MaterialButtonVariant.FilledTonal, "Extra large", static () => { },
            "Options", Glyphs.More, [MenuFlyoutItem("Option", static () => { })], MaterialButtonSize.XLarge);
        Node trailing = split.Children[1];
        using var ui = UITest.Mount(
            () => Column(split).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(MaterialTheme.Light),
            new Size(560, 240));

        Node visual = trailing.Children[0];
        Rect bounds = UITest.BoundsOf(visual);
        // Two pixels in from the trailing button's start edge, below its inner-radius arc: inside the split shape's
        // straight side but outside the full circle the icon button draws on its own.
        int x = (int)(bounds.X + 2);
        int y = (int)(bounds.Y + (bounds.Height * 3 / 4));
        Color background = MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLowest);
        Color container = MaterialTheme.Light.Get(MaterialColors.SecondaryContainer);
        Assert.AreEqual(Pixel.Of(container), ui.Capture()[x, y], "the container follows the split shape, not the icon button's circle");

        ui.Window.Move(UITest.CenterOf(trailing));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Color layer = MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer), MaterialStateLayer.Hover);
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(ui.Capture()[x, y], Pixel.Of(Over(layer, container))),
            "the hover layer darkens the container, so it is clipped to the same split shape");

        // Source: SplitButton.kt `TrailingCheckedShape = CircleShape`: the open menu takes the trailing to a circle, and
        // the state layer and ripple follow it rather than leaving the split shape's corner exposed.
        ui.Click(trailing);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        Assert.AreEqual(visual.Bounds.Height / 2, visual.CornerRadii.TopLeft, 0.01f, "the open menu makes the trailing a circle");
        Assert.AreEqual(Pixel.Of(background), ui.Capture()[x, y], "the open menu's circle leaves no state-layer patch at the inner corner");
    }

    [TestMethod]
    public void TrailingPartKeepsItsTreatmentsMomentaryColoursAndShowsCheckedAsAContentLayer()
    {
        // Source: SplitButton.kt, TrailingButton(checked, ...): colors = ButtonDefaults.buttonColors() whether checked or
        // not, a contentColor layer at StateTokens.PressedStateLayerOpacity while checked, and role = Role.Button.
        (MaterialButtonVariant Variant, ColorToken Container, ColorToken Content)[] treatments =
        [
            (MaterialButtonVariant.Filled, MaterialColors.Primary, MaterialColors.OnPrimary),
            (MaterialButtonVariant.FilledTonal, MaterialColors.SecondaryContainer, MaterialColors.OnSecondaryContainer),
            (MaterialButtonVariant.Elevated, MaterialColors.SurfaceContainerLow, MaterialColors.Primary),
            (MaterialButtonVariant.Outlined, MaterialColors.SurfaceContainerLowest, MaterialColors.OnSurfaceVariant),
        ];
        foreach ((MaterialButtonVariant variant, ColorToken containerRole, ColorToken contentRole) in treatments)
        {
            var expanded = new Signal<bool>(false);
            Node split = MaterialUI.SplitButton(variant, "Save", static () => { }, "Options", Glyphs.More,
                () => expanded.Value, value => expanded.Value = value);
            using var ui = UITest.Mount(
                () => Column(split).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(MaterialTheme.Light),
                new Size(360, 120));
            Node visual = split.Children[1].Children[0];
            Rect bounds = UITest.BoundsOf(visual);
            // Above the icon, inside every shape the trailing part takes.
            int x = (int)(bounds.X + (bounds.Width / 2));
            int y = (int)(bounds.Y + 5);
            Color container = MaterialTheme.Light.Get(containerRole);
            Assert.IsLessThanOrEqualTo(2, Pixel.Distance(ui.Capture()[x, y], Pixel.Of(container)),
                $"{variant}: the collapsed trailing part has the momentary button's container");
            AccessibleElement collapsed = ui.FindAccessible(SemanticRole.Button, "Options");
            Assert.AreEqual(false, collapsed.Toggled, $"{variant}: a button that reports its checked state");

            ui.Click(split.Children[1]);
            Assert.IsTrue(expanded.Value);
            ui.Window.Move(new Point(2, 2));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1500));
            Color layer = MaterialStateLayer.Over(MaterialTheme.Light.Get(contentRole), MaterialStateLayer.Pressed);
            Assert.IsLessThanOrEqualTo(2, Pixel.Distance(ui.Capture()[x, y], Pixel.Of(Over(layer, container))),
                $"{variant}: the expanded trailing part keeps its container under a 10 % layer of its content colour");
            Assert.AreEqual(true, ui.FindAccessible(SemanticRole.Button, "Options").Toggled);
            if (variant == MaterialButtonVariant.Outlined)
            {
                bool border = false;
                foreach (Quad quad in ui.Scene.Quads)
                    border |= quad.BorderColor == MaterialTheme.Light.Get(MaterialColors.OutlineVariant) &&
                        quad.BorderWidths.Left > 0 && MathF.Abs(quad.Bounds.X - bounds.X) < 0.5f;
                Assert.IsTrue(border, "the expanded outlined trailing part keeps its outline");
            }
        }
    }

    [TestMethod]
    public void MenuTrailingPartShowsTheCheckedLayerWhileItsMenuIsOpen()
    {
        Node split = MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Save", static () => { },
            "Options", Glyphs.More, [MenuFlyoutItem("Option", static () => { })]);
        using var ui = UITest.Mount(
            () => Column(split).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(MaterialTheme.Light),
            new Size(360, 240));
        Rect bounds = UITest.BoundsOf(split.Children[1].Children[0]);
        int x = (int)(bounds.X + (bounds.Width / 2));
        int y = (int)(bounds.Y + 5);
        Color container = MaterialTheme.Light.Get(MaterialColors.Primary);
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(ui.Capture()[x, y], Pixel.Of(container)));

        ui.Click(split.Children[1]);
        ui.Window.Move(new Point(2, 2));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1500));
        Color layer = MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnPrimary), MaterialStateLayer.Pressed);
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(ui.Capture()[x, y], Pixel.Of(Over(layer, container))),
            "the open menu is the trailing part's checked state");
    }

    [TestMethod]
    public void TrailingPartCastsItsTreatmentsElevationAsTheLeadingPartDoes()
    {
        // Source: SplitButton.kt: TrailingButton takes ButtonDefaults.buttonElevation() (hovered level 1) and
        // ElevatedTrailingButton elevatedButtonElevation() (level 1, hovered 2, pressed 1).
        Node filled = MaterialUI.SplitButton(MaterialButtonVariant.Filled, "Save", static () => { }, "Options", Glyphs.More,
            static () => false, static _ => { });
        using (var ui = UITest.Mount(() => Column(filled).Padding(20), new Size(360, 120)))
        {
            Assert.AreEqual(0, ShadowSigma(ui), 0.001f, "a filled split button rests flat");
            ui.Hover(filled.Children[1]);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
            Assert.IsGreaterThan(0, ShadowSigma(ui), "the hovered filled trailing part rises to level 1");
        }

        Node elevated = MaterialUI.SplitButton(MaterialButtonVariant.Elevated, "Save", static () => { }, "Options",
            Glyphs.More, static () => false, static _ => { });
        using (var ui = UITest.Mount(() => Column(elevated).Padding(20), new Size(360, 120)))
        {
            float rest = ShadowSigma(ui);
            Point point = UITest.CenterOf(elevated.Children[1]);
            ui.Window.Move(point);
            ui.Window.Down(point);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
            Assert.AreEqual(rest, ShadowSigma(ui), 0.001f, "the pressed elevated trailing part stays at level 1");
            ui.Window.Up(point);
        }
    }

    private static float ShadowSigma(UITest ui)
    {
        float sigma = 0;
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
            sigma += shadow.Sigma;
        return sigma;
    }

    [TestMethod]
    public void TrailingIconIsCentredOpticallyTowardsItsInnerCorners()
    {
        // Source: HorizontalCenterOptically.kt: 0.11 * (average start corner - average end corner), placed relative to
        // the layout direction. Small: inner 4, outer 20 at rest; a circle while checked.
        foreach (bool rtl in new[] { false, true })
        {
            var expanded = new Signal<bool>(false);
            Node split = MaterialUI.SplitButton(MaterialButtonVariant.Filled, "Save", static () => { }, "Options",
                Glyphs.More, () => expanded.Value, value => expanded.Value = value);
            using var ui = UITest.Mount(
                () => Column(split).Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight),
                new Size(360, 120));
            Node visual = split.Children[1].Children[0];
            Node icon = FindIcon(visual)!;
            float Offset() =>
                (UITest.BoundsOf(icon).X + (UITest.BoundsOf(icon).Width / 2)) -
                (UITest.BoundsOf(visual).X + (UITest.BoundsOf(visual).Width / 2));
            float expected = 0.11f * (4 - 20);
            Assert.AreEqual(rtl ? -expected : expected, Offset(), 0.51f, $"RTL={rtl}: the icon sits towards the inner edge");
            Assert.AreNotEqual(0, Offset(), $"RTL={rtl}");

            expanded.Value = true;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(1500));
            Assert.AreEqual(0, Offset(), 0.01f, $"RTL={rtl}: a checked circle is symmetric");
        }
    }

    private static Node? FindIcon(Node node)
    {
        if (node is IconNode)
            return node;
        foreach (Node child in node.Children)
            if (FindIcon(child) is { } found)
                return found;
        return null;
    }

    private static Color Over(Color top, Color bottom) => new(
        (top.R * top.A) + (bottom.R * (1 - top.A)),
        (top.G * top.A) + (bottom.G * (1 - top.A)),
        (top.B * top.A) + (bottom.B * (1 - top.A)),
        1);

    [TestMethod]
    public void SmallSplitTargetsIncludeSpaceAboveEachVisualWithoutCrossTriggering()
    {
        foreach (MaterialButtonSize size in new[] { MaterialButtonSize.XSmall, MaterialButtonSize.Small })
        foreach (bool rtl in new[] { false, true })
        {
            int primaryCalls = 0, trailingCalls = 0;
            Node primary = MaterialUI.FilledButton("Save", () => primaryCalls++, size: size);
            Node trailing = MaterialUI.IconButton("Options", Glyphs.More, () => trailingCalls++,
                size: size == MaterialButtonSize.XSmall ? MaterialIconButtonSize.XSmall : MaterialIconButtonSize.Small);
            Node split = MaterialUI.SplitButton(primary, trailing, size);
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
        Node customSplit = MaterialUI.SplitButton(customPrimary, customTrailing, MaterialButtonSize.XSmall);
        using (var ui = UITest.Mount(() => customSplit, new Size(240, 100)))
        {
            Assert.AreEqual(48, customPrimary.Bounds.Height, 0.01f);
            Assert.AreEqual(48, customTrailing.Bounds.Height, 0.01f);
            ui.Click(customPrimary);
            ui.Click(customTrailing);
            Assert.AreEqual(1, primaryCalls);
            Assert.AreEqual(1, trailingCalls);
        }

        // The relaxed child constraints are opted into by MaterialUI.SplitButton alone: a button
        // outside a split still centres its token-sized visual inside the standard 48 px target.
        Node regular = MaterialUI.FilledButton("Save", static () => { }, size: MaterialButtonSize.XSmall);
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
        Node split = MaterialUI.ControlledSplitButton(MaterialButtonVariant.Filled, "Save",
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
        Node split = MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Save", () => primaryCalls++,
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
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void AScaledSplitButtonGivesBothSurfacesTheFullLabelHeight(bool rtl, bool menu)
    {
        // Source: SplitButton.kt, SplitButtonLayout evens out the two visual heights after reserving
        // the trailing width. Neither the hit target nor the icon's token height limits the label.
        var large = MaterialTheme.Light.With(b => b.Set(MaterialTypography.LabelLarge,
            new TextStyle(FontFamily.System, 28, 40, 500)));
        Node split = menu
            ? MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Save", static () => { },
                "Options", Glyphs.More, [MenuFlyoutItem("Export", static () => { })])
            : MaterialUI.ControlledSplitButton(MaterialButtonVariant.Filled, "Save", static () => { },
                "Options", Glyphs.More, static () => false, static _ => { });
        Node page = Column(split).AlignItems(Align.Start).Theme(large)
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        using var ui = UITest.Mount(() => page, new Size(300, 180));
        Node primary = split.Children[0].Children[0];
        Node trailing = split.Children[1].Children[0];
        foreach (int width in new[] { 300, 160, 128 })
        {
            ui.Window.Resize(new Size(width, 180), 1);
            ui.RunAnimations();
            Rect a = UITest.BoundsOf(primary), b = UITest.BoundsOf(trailing);
            // The two 40-pixel lines at 128 fit beside the trailing action without
            // painting through it. At the other widths there is room for one line.
            float lineHeight = width == 128 ? 80 : 40;
            Rect text = UITest.BoundsOf(ui.FindByText("Save"));
            Assert.AreEqual(lineHeight, text.Height, .1f);
            Assert.IsTrue(a.Left <= text.Left && text.Right <= a.Right);
            Assert.AreEqual(lineHeight + 20, a.Height, .1f);
            Assert.AreEqual(a.Height, b.Height, .1f);
            Assert.AreEqual(a.Top, b.Top, .1f);
            Assert.AreEqual(48, b.Width, .1f);
            Assert.AreEqual(2, rtl ? a.Left - b.Right : b.Left - a.Right, .1f);
            Assert.AreEqual(a.Height / 2, rtl ? primary.CornerRadii.TopRight : primary.CornerRadii.TopLeft, .1f);
            Assert.AreEqual(4, rtl ? primary.CornerRadii.TopLeft : primary.CornerRadii.TopRight, .1f);
        }
        page.Theme(MaterialTheme.Light);
        ui.RunAnimations();
        Assert.AreEqual(40, primary.Bounds.Height, .1f);
        Assert.AreEqual(40, trailing.Bounds.Height, .1f);
        Assert.AreEqual(48, split.Children[1].Bounds.Height, .1f);
        Assert.AreEqual(20, rtl ? primary.CornerRadii.TopRight : primary.CornerRadii.TopLeft, .1f);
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
            Node split = MaterialUI.SplitButton(variant, "Primary", static () => { }, "Options", Glyphs.More,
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
        Node primary = MaterialUI.FilledButton("Save", () => primaryCalls++).Enabled(false);
        Node trailing = MaterialUI.IconButton("Options", Glyphs.More, static () => { });
        Node split = MaterialUI.SplitButton(primary, trailing);
        using var ui = UITest.Mount(() => split, new Size(360, 120));

        ui.Click(primary);
        Assert.AreEqual(0, primaryCalls);
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(trailing.IsFocused);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Save").IsDisabled);
    }
}
