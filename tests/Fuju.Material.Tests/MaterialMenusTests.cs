using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialMenusTests
{
    [TestMethod]
    public void MouseSelectionRunsOnceClosesAndReopensWithFreshEntries()
    {
        int calls = 0, builds = 0;
        Node? anchor = null;
        using var ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Actions")).MinHeight(40).Clickable(static () => { })
                .Role(SemanticRole.Button).AccessibleName("Actions");
            MaterialMenus.Attach(anchor, () =>
            {
                builds++;
                return [MaterialMenus.Item("Run", () => calls++)];
            });
            return Column(anchor);
        }, new Size(320, 200));

        ui.Click(anchor!);
        Assert.AreEqual(1, ui.Window.Popups.Count);
        Assert.AreEqual(SemanticRole.MenuItem, ui.FindAccessible(SemanticRole.MenuItem, "Run").Role);
        ui.Click(ui.FindAccessible(SemanticRole.MenuItem, "Run").Node!);
        Assert.AreEqual(1, calls);
        Assert.AreEqual(0, ui.Window.Popups.Count);
        Assert.IsTrue(anchor!.IsFocused, "the MenuFlyout host returns focus to its owner after selection");
        ui.Click(anchor!);
        Assert.AreEqual(1, ui.Window.Popups.Count);
        Assert.AreEqual(2, builds, "dynamic entries are rebuilt for each opening");
    }

    [TestMethod]
    public void MenuFlyoutKeyboardFocusNavigationEscapeAndOutsideDismissReturnFocus()
    {
        int calls = 0;
        Node? anchor = null;
        using var ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Actions")).MinHeight(40).Clickable(static () => { })
                .Role(SemanticRole.Button).AccessibleName("Actions");
            MaterialMenus.Attach(anchor, () =>
            [
                MaterialMenus.Item("Disabled", static () => { }, isEnabled: static () => false),
                MaterialMenus.Item("First", () => calls++),
                MenuFlyoutSeparator(),
                MaterialMenus.Item("Last", () => calls++)
            ]);
            return Column(anchor, Stack(Text("Outside")).Width(80).Height(40).TestId("outside"));
        }, new Size(360, 240));

        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(anchor!.IsFocused);
        ui.Press(Key.Enter);
        Assert.AreEqual(1, ui.Window.Popups.Count);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItem, "First").Node!.IsFocused,
            "opening focuses the first enabled entry");
        Assert.IsTrue(ui.Press(Key.FromNamed(NamedKey.ArrowDown)));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItem, "Last").Node!.IsFocused,
            "ArrowDown skips disabled entries and separators");
        Assert.IsTrue(ui.Press(Key.Home));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItem, "First").Node!.IsFocused);
        Assert.IsTrue(ui.Press(Key.End));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItem, "Last").Node!.IsFocused);
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.AreEqual(0, ui.Window.Popups.Count);
        Assert.IsTrue(anchor.IsFocused);

        ui.Press(Key.Enter);
        Rect popup = ui.Window.Popups[0].Placement.Bounds;
        Point outside = new(8, 220);
        Assert.IsTrue(outside.X < popup.X || outside.X > popup.Right || outside.Y < popup.Y || outside.Y > popup.Bottom,
            $"outside point={outside}; popup host bounds={Format(popup)}");
        ui.Window.Click(outside);
        Assert.AreEqual(0, ui.Window.Popups.Count);
        Assert.IsTrue(anchor.IsFocused, "outside dismissal returns focus to owner");
        Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public void MenuFlyoutFitsRestrictedRtlHostAndReportsActualPlacement()
    {
        Node? anchor = null;
        using var ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Actions")).MinHeight(40).Clickable(static () => { })
                .Role(SemanticRole.Button).AccessibleName("Actions");
            MaterialMenus.Attach(anchor, () => [MaterialMenus.Item("A long action label", static () => { })]);
            return Column(Spacer().Height(35), anchor).Direction(LayoutDirection.RightToLeft);
        }, new Size(220, 160));
        ui.Click(anchor!);
        Rect hostBounds = ui.Window.Popups[0].Placement.Bounds;
        Rect anchorBounds = UITest.BoundsOf(anchor!);
        Assert.IsTrue(hostBounds.X >= 0 && hostBounds.Right <= ui.Window.Size.Width &&
            hostBounds.Y >= 0 && hostBounds.Bottom <= ui.Window.Size.Height,
            $"window={Format(new Rect(0, 0, ui.Window.Size.Width, ui.Window.Size.Height))}; anchor={Format(anchorBounds)}; popup-host/shadow={Format(hostBounds)}");
        Assert.IsTrue(hostBounds.X <= anchorBounds.Right && hostBounds.Right >= anchorBounds.X,
            $"RTL popup should remain horizontally aligned with its anchor; anchor={Format(anchorBounds)}, popup={Format(hostBounds)}");
    }

    [TestMethod]
    public void NearBottomMenuSupportsPointerFirstLastKeyboardEndAndVerticalScroll()
    {
        Node? anchor = null;
        int chosen = 0;
        using var ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Actions")).MinHeight(40).Clickable(static () => { })
                .Role(SemanticRole.Button).AccessibleName("Actions");
            MaterialMenus.Attach(anchor, () => Enumerable.Range(1, 8)
                .Select(i => MaterialMenus.Item($"Action {i}", () => chosen = i)).ToArray());
            return Column(Spacer().Height(145), anchor).Direction(LayoutDirection.RightToLeft);
        }, new Size(240, 240));
        ui.Click(anchor!);
        Rect host = ui.Window.Popups[0].Placement.Bounds;
        Rect anchorBounds = UITest.BoundsOf(anchor!);
        Assert.IsTrue(host.Y >= anchorBounds.Bottom,
            $"reported popup placement is the host/shadow rect, distinct from item hit targets; anchor={Format(anchorBounds)}; host/shadow={Format(host)}; window={Format(new Rect(0, 0, ui.Window.Size.Width, ui.Window.Size.Height))}");
        // PopupPlacement.Bounds is the simulated popup host/shadow extent. This test asserts supported menu actions,
        // not that the test harness's host rectangle proves real-screen clipping or pointer reachability.
        ui.Click(ui.FindAccessible(SemanticRole.MenuItem, "Action 1").Node!);
        Assert.AreEqual(0, ui.Window.Popups.Count);
        Assert.AreEqual(1, chosen, "the first item remains pointer reachable");

        ui.Click(anchor!);
        Assert.IsTrue(ui.Press(Key.End));
        Node last = ui.FindAccessible(SemanticRole.MenuItem, "Action 8").Node!;
        Assert.IsTrue(last.IsFocused, "End focuses last action in a scroll constrained popup");
        ui.Click(last);
        Assert.AreEqual(0, ui.Window.Popups.Count);
        Assert.AreEqual(8, chosen, "the last item remains pointer reachable after keyboard scrolling");
    }

    private static string Format(Rect r) => $"x={r.X:0.##}, y={r.Y:0.##}, w={r.Width:0.##}, h={r.Height:0.##}, right={r.Right:0.##}, bottom={r.Bottom:0.##}";
}
