using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The parts Compose leaves to the caller in an input chip (no trailing icon), a tab row (its indicator,
/// divider and colours) and a badge (any content).</summary>
[TestClass]
public sealed class MaterialChipTabBadgeSlotsTests
{
    private static bool Painted(UITest ui, Rect within, Color color)
    {
        foreach (MonoSprite s in ui.Scene.MonoSprites)
            if (s.Color == color && s.Bounds.X >= within.X - 1 && s.Bounds.Right <= within.Right + 1 &&
                s.Bounds.Y >= within.Y - 1 && s.Bounds.Bottom <= within.Bottom + 1)
                return true;
        return false;
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AnInputChipWithoutARemoveActionIsOneTargetEndingFourAfterItsLabelsPadding(bool rtl)
    {
        var selected = new Signal<bool>(false);
        Node input = MaterialUI.InputChip("Recipient", () => selected.Value, value => selected.Value = value);
        using var ui = UITest.Mount(() => Column(input).AlignItems(Align.Start).Padding(16)
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight).Theme(MaterialTheme.Light), new Size(320, 120));
        Assert.AreEqual(0, ui.FindAll(n => n.TestIdentifier is "input-remove-target" or "input-remove-icon").Count);
        Assert.AreEqual(0, ui.FindAll(n => ui.AccessibleElementOf(n) is { Role: SemanticRole.Button }).Count,
            "there is no remove action");
        Rect shell = UITest.BoundsOf(input.Children[0]);
        Rect label = UITest.BoundsOf(ui.FindByText("Recipient"));
        // Source: Chip.kt, inputChipPadding: 4 at either end without an avatar, a leading icon or a trailing icon, and
        // HorizontalElementsPadding, 8, on either side of the label.
        float before = rtl ? shell.Right - label.Right : label.X - shell.X;
        float after = rtl ? label.X - shell.X : shell.Right - label.Right;
        Assert.AreEqual(12, before, .6f);
        Assert.AreEqual(12, after, .6f);
        Rect target = UITest.BoundsOf(input.Children[2]);
        Assert.AreEqual(shell.Width, target.Width, .01f, "the body answers along the whole capsule");
        ui.Window.Down(new Point(rtl ? label.X + 2 : label.Right - 2, label.Y + label.Height / 2));
        ui.Window.Up(new Point(rtl ? label.X + 2 : label.Right - 2, label.Y + label.Height / 2));
        Assert.IsTrue(selected.Value);
        Assert.IsTrue(input.Children[2].Focus());
        ui.Press(Key.Enter);
        Assert.IsFalse(selected.Value);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ANarrowInputChipsTargetIsItsBox(bool rtl)
    {
        // A chip narrower than a touch target is centred in one, and the body's target is that box, not past it.
        Node narrow = MaterialUI.InputChip("A", () => false, _ => { });
        using var small = UITest.Mount(() => Column(narrow).AlignItems(Align.Start).Padding(16)
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight).Theme(MaterialTheme.Light), new Size(320, 120));
        Rect box = UITest.BoundsOf(narrow), body = UITest.BoundsOf(narrow.Children[2]);
        Assert.IsTrue(UITest.BoundsOf(narrow.Children[0]).Width < 48, "the capsule is narrower than a target");
        Assert.AreEqual(box.X, body.X, .01f);
        Assert.AreEqual(box.Width, body.Width, .01f, "the body's target is the chip's box");
    }

    [TestMethod]
    public void ATabRowTakesTheCallersIndicatorDividerAndColours()
    {
        var selected = new Signal<int>(1);
        MaterialTab[] tabs = [new("One"), new("Two"), new("Three")];
        using var ui = UITest.Mount(() => Column(MaterialUI.TabRow(() => selected.Value, v => selected.Value = v, tabs,
                indicator: () => Stack().Height(6).Background(MaterialColors.Tertiary).TestId("own-indicator"),
                divider: () => Stack().Height(2).Background(MaterialColors.Outline).TestId("own-divider"),
                containerColor: MaterialColors.SecondaryContainer, contentColor: MaterialColors.OnSecondaryContainer)
            .Width(300).TestId("row")).Theme(MaterialTheme.Light), new Size(320, 120));
        ui.RunAnimations();
        Assert.AreEqual(0, ui.FindAll(n => n.TestIdentifier is "material-tab-indicator" or "material-tab-divider").Count);
        Rect row = UITest.BoundsOf(ui.FindByTestId("row"));
        Rect two = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Two").Node!);
        Rect label = UITest.BoundsOf(ui.FindByText("Two"));
        Rect indicator = UITest.BoundsOf(ui.FindByTestId("own-indicator"));
        Rect divider = UITest.BoundsOf(ui.FindByTestId("own-divider"));
        Assert.AreEqual(6, indicator.Height, .01f, "the indicator keeps its own height");
        Assert.AreEqual(row.Bottom, indicator.Bottom, .01f, "at the bottom of the row");
        // Source: TabRow.kt, PrimaryTabRow: a primary indicator is as wide as the selected tab's content.
        Assert.AreEqual(label.X + label.Width / 2, indicator.X + indicator.Width / 2, .6f);
        Assert.IsTrue(indicator.Width < two.Width && indicator.Width >= label.Width - .5f);
        Assert.AreEqual(row.Width, divider.Width, .01f);
        Assert.AreEqual(2, divider.Height, .01f);
        Assert.AreEqual(row.Bottom, divider.Bottom, .01f);
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer), ui.Scene.Quads[0].Background,
            "the row's container is the caller's");
        Assert.IsTrue(Painted(ui, label, MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer)),
            "the selected content colour is the caller's");

        selected.Value = 2;
        ui.RunAnimations();
        Rect three = UITest.BoundsOf(ui.FindByText("Three"));
        indicator = UITest.BoundsOf(ui.FindByTestId("own-indicator"));
        Assert.AreEqual(three.X + three.Width / 2, indicator.X + indicator.Width / 2, .6f, "the indicator follows the selection");
    }

    [TestMethod]
    [DataRow(MaterialTabLayout.Fixed)]
    [DataRow(MaterialTabLayout.Scrollable)]
    public void ATabRowCanLeaveOutItsIndicatorAndDivider(MaterialTabLayout layout)
    {
        using var ui = UITest.Mount(() => Column(MaterialUI.TabRow(() => 0, _ => { }, [new("One"), new("Two")],
            layout: layout, indicator: () => null, divider: () => null).Width(300)).Theme(MaterialTheme.Light), new Size(320, 120));
        ui.RunAnimations();
        Assert.AreEqual(0, ui.FindAll(n => n.TestIdentifier is "material-tab-indicator" or "material-tab-divider").Count);
        foreach (Quad quad in ui.Scene.Quads)
            Assert.AreNotEqual(MaterialTheme.Light.Get(MaterialColors.Primary), quad.Background, "no indicator is painted");
    }

    [TestMethod]
    public void ABadgeTakesAnyContentInItsColoursAndAtLeastItsLargeSize()
    {
        Node content = Text("新").TestId("badge-text");
        Node badge = MaterialUI.Badge(content);
        Node custom = MaterialUI.Badge(Stack().Width(30).Height(10).TestId("wide"), MaterialColors.Primary, MaterialColors.OnPrimary);
        using var ui = UITest.Mount(() => Row(badge, custom).AlignItems(Align.Start).Theme(MaterialTheme.Light), new Size(200, 80));
        Rect box = UITest.BoundsOf(badge), text = UITest.BoundsOf(content);
        Assert.AreEqual(MaterialBadgeTokens.LargeSize, box.Height, .01f, "Badge.kt: at least LargeSize tall");
        Assert.IsTrue(box.Width >= MaterialBadgeTokens.LargeSize);
        Assert.AreEqual(box.X + box.Width / 2, text.X + text.Width / 2, .6f, "the content is centred");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Error), ui.Scene.Quads[0].Background);
        Assert.IsTrue(Painted(ui, box, MaterialTheme.Light.Get(MaterialColors.OnError)), "the content takes on-error");
        Rect wide = UITest.BoundsOf(custom);
        Assert.AreEqual(30 + 2 * MaterialBadgeTokens.HorizontalPadding, wide.Width, .01f,
            "BadgeWithContentHorizontalPadding on each side of wider content");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Primary), ui.Scene.Quads[1].Background);
    }
}
