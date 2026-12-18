using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialMenusTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void MenuScalesFromTheAnchorAfterPlacement(bool flip)
    {
        Design previous = AppTheme.Design;
        bool? reduced = AppTheme.ReducesMotion;
        try
        {
            MaterialDesign.Install();
            AppTheme.ReducesMotion = false;
            var screen = new Rect(0, 0, 480, 360);
            Node anchor = Stack(Text("Menu")).Width(80).Height(40);
            MaterialMenus.Attach(anchor, () => [MaterialUI.MenuItem("A wider menu", static () => { })]);
            using var ui = UITest.Mount(() => Column(Spacer().Height(flip ? 300 : 40), anchor)
                .AlignItems(Align.Start).Padding(40, 0), new Size(480, 360));
            ui.Window.Origin = default;
            ui.Platform.Screens.Add(new TestScreen(screen, screen, 1));
            ui.Click(anchor);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(32));

            PopupNode popup = MenuBehaviour.Of(anchor)!.Popup;
            Node surface = popup.Popup!.Root!;
            Rect menu = popup.Placement;
            Rect target = popup.AnchorBounds();
            Rect shown = surface.BoundsInWindow;
            Rect final = surface.SettledBoundsInWindow;
            Assert.AreEqual(flip ? target.Y : target.Bottom, flip ? menu.Bottom : menu.Y, 0.01f);
            Assert.IsLessThan(final.Width, shown.Width, "the menu is still scaling in");
            // Source: Menu.kt, calculateTransformOrigin. The near edge and the middle of the overlap stay fixed.
            Assert.AreEqual(flip ? final.Bottom : final.Y, flip ? shown.Bottom : shown.Y, 0.01f);
            float pivot = target.X + target.Width / 2 - menu.X;
            Assert.AreEqual(final.X + pivot, shown.X + pivot * shown.Width / final.Width, 0.01f);
        }
        finally
        {
            AppTheme.ReducesMotion = reduced;
            AppTheme.Design = previous;
        }
    }

    [TestMethod]
    public void ReducedMotionPopupPaintsMaterialSurfaceOnItsFirstFrame()
    {
        Design previousDesign = AppTheme.Design;
        bool? previousReducedMotion = AppTheme.ReducesMotion;
        try
        {
            MaterialDesign.Install();
            AppTheme.ReducesMotion = true;
            foreach (var (variant, token) in new[]
            {
                (MaterialMenus.Variant.Standard, MaterialColors.SurfaceContainerLow),
                (MaterialMenus.Variant.Vibrant, MaterialColors.TertiaryContainer)
            })
            {
                Node? anchor = null;
                using var ui = UITest.Mount(() =>
                {
                    anchor = Stack(Text("Reduced")).MinHeight(40).Clickable(static () => { });
                    MaterialMenus.Attach(anchor, () => [MaterialUI.MenuItem("Item", static () => { })], variant);
                    return Column(anchor).Theme(MaterialTheme.Light);
                }, new Size(280, 180));
                ui.Click(anchor!);
                Image firstFrame = ui.Window.Popups[0].TestRenderer.Capture();
                Pixel expected = Pixel.Of(MaterialTheme.Light.Get(token));
                Assert.IsGreaterThan(0, Count(firstFrame, expected), $"{variant} reduced-motion first frame paints {token} without advancing time");
            }

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                MaterialMenus.Attach(Stack(Text("Invalid")), () => [], (MaterialMenus.Variant)999));
        }
        finally
        {
            AppTheme.ReducesMotion = previousReducedMotion;
            AppTheme.Design = previousDesign;
        }
    }

    private static int Count(Image image, Pixel expected)
    {
        int count = 0;
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
                if (image[x, y] == expected) count++;
        return count;
    }

    [TestMethod]
    public void StandardAndVibrantVariantsPaintTheirPopupSurfaceWithoutChangingTheAnchor()
    {
        Design previousDesign = AppTheme.Design;
        try
        {
            MaterialDesign.Install();
            foreach (var (variant, expectedToken) in new[]
            {
                (MaterialMenus.Variant.Standard, MaterialColors.SurfaceContainerLow),
                (MaterialMenus.Variant.Vibrant, MaterialColors.TertiaryContainer)
            })
            {
                Node? anchor = null;
                using var ui = UITest.Mount(() =>
                {
                    anchor = Stack(Text("Actions")).Width(112).Height(48).Clickable(static () => { })
                        .Role(SemanticRole.Button).AccessibleName("Actions");
                    MaterialMenus.Attach(anchor, () => [MaterialUI.MenuItem("Run", static () => { })], variant);
                    return Column(anchor).Theme(MaterialTheme.Light);
                }, new Size(280, 180));

                Image ownerBefore = ui.Capture();
                ui.Click(anchor!);
                Assert.HasCount(1, ui.Window.Popups, $"{variant} opens one real popup");
                Image ownerOpen = ui.Capture();
                Assert.IsTrue(ownerBefore.Bytes.SequenceEqual(ownerOpen.Bytes),
                    $"{variant} must style the popup surface without changing the owner/anchor rendering");

                Image entering = ui.Window.Popups[0].TestRenderer.Capture();
                ui.AdvanceTime(TimeSpan.FromMilliseconds(64));
                Image middle = ui.Window.Popups[0].TestRenderer.Capture();
                CollectionAssert.AreNotEqual(entering.Bytes, middle.Bytes, $"{variant} popup entrance should visibly advance between frames");
                ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
                Image popup = ui.Window.Popups[0].TestRenderer.Capture();
                Pixel expected = Pixel.Of(MaterialTheme.Light.Get(expectedToken));
                int matchingPixels = 0;
                var samples = new List<string>();
                for (int y = 0; y < popup.Height; y++)
                    for (int x = 0; x < popup.Width; x++)
                    {
                        Pixel pixel = popup[x, y];
                        if (pixel == expected) matchingPixels++;
                        if (samples.Count < 8 && !samples.Contains(pixel.ToString())) samples.Add(pixel.ToString());
                    }
                Assert.IsGreaterThan(4, matchingPixels,
                    $"{variant} popup should paint multiple {expectedToken} pixels; expected={expected}, actual samples=[{string.Join(", ", samples)}]");
            }
        }
        finally
        {
            AppTheme.Design = previousDesign;
        }
    }


    [TestMethod]
    public void DefaultMenuFlyoutTakesTheMaterialEntranceAndSurface()
    {
        Design previousDesign = AppTheme.Design;
        try
        {
            MaterialDesign.Install();
            Node? anchor = null;
            using var ui = UITest.Mount(() =>
            {
                anchor = Stack(Text("Actions")).Width(112).Height(48).Clickable(static () => { })
                    .Role(SemanticRole.Button).AccessibleName("Actions");
                MaterialMenus.Attach(anchor, () => [MaterialUI.MenuItem("Run", static () => { })]);
                return Column(anchor).Theme(MaterialTheme.Light);
            }, new Size(280, 180));

            ui.Click(anchor!);
            Assert.HasCount(1, ui.Window.Popups);
            Image first = ui.Window.Popups[0].TestRenderer.Capture();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(64));
            Image middle = ui.Window.Popups[0].TestRenderer.Capture();
            CollectionAssert.AreNotEqual(first.Bytes, middle.Bytes,
                "a core .MenuFlyout menu takes the Material scale/fade entrance, not an instant swap");

            ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
            Image settled = ui.Window.Popups[0].TestRenderer.Capture();
            // Source: MenuDefaults.containerColor, MenuTokens.ContainerColor.
            Pixel expected = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer));
            Assert.IsGreaterThan(4, Count(settled, expected), "the settled menu uses DropdownMenu's container");
            Assert.AreEqual(0, Count(settled, Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OutlineVariant))),
                "DropdownMenu's border is null, so the menu has no outline");
        }
        finally
        {
            AppTheme.Design = previousDesign;
        }
    }

    [TestMethod]
    public void ToggleAndRadioKeyboardStatePersistsAcrossDismissalAndReopenInBothVariants()
    {
        Design previousDesign = AppTheme.Design;
        bool? previousReducedMotion = AppTheme.ReducesMotion;
        try
        {
            MaterialDesign.Install();
            AppTheme.ReducesMotion = true;
            foreach (MaterialMenus.Variant variant in Enum.GetValues<MaterialMenus.Variant>())
            {
                bool checkedValue = false, radioSelected = false;
                Node? anchor = null;
                using var ui = UITest.Mount(() =>
                {
                    anchor = Stack(Text("Choose")).MinHeight(40).Clickable(static () => { })
                        .Role(SemanticRole.Button).AccessibleName("Choose");
                    MaterialMenus.Attach(anchor, () =>
                    [
                        MaterialUI.ToggleMenuItem("Compact", () => checkedValue, value => checkedValue = value),
                        MaterialUI.MenuSeparator(),
                        MaterialUI.RadioMenuItem("Large", () => radioSelected, () => radioSelected = true)
                    ], variant);
                    return Column(anchor).Theme(MaterialTheme.Light);
                }, new Size(320, 200));

                ui.Click(anchor!);
                ui.RunUntilIdle();
                Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItemCheckBox, "Compact").Node!.IsFocused);
                Assert.IsFalse(ui.FindAccessible(SemanticRole.MenuItemCheckBox, "Compact").Toggled ?? false);
                Assert.IsTrue(ui.Press(Key.Space));
                ui.RunUntilIdle();
                ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
                Assert.IsTrue(checkedValue, $"{variant} Space toggles the native check entry");
                if (ui.Window.Popups.Count == 0) ui.Press(Key.Enter);
                ui.RunUntilIdle();
                Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItemCheckBox, "Compact").Toggled,
                    "the checked semantic is exposed after opening with the new value");
                Assert.IsTrue(ui.Press(Key.FromNamed(NamedKey.ArrowDown)));
                Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItemRadio, "Large").Node!.IsFocused,
                    "arrow navigation skips the separator");
                Assert.IsFalse(ui.FindAccessible(SemanticRole.MenuItemRadio, "Large").Toggled ?? false);
                Assert.IsTrue(ui.Press(Key.Enter));
                Assert.IsTrue(radioSelected, $"{variant} Enter selects the native radio entry");
                Assert.IsTrue(ui.Window.Popups.Count == 0 || (ui.FindAccessible(SemanticRole.MenuItemRadio, "Large").Toggled ?? false),
                    "Enter may close the native popup immediately");
                if (ui.Window.Popups.Count > 0)
                    Assert.IsTrue(ui.Press(Key.Escape));
                Assert.AreEqual(0, ui.Window.Popups.Count);
                Assert.IsTrue(anchor!.IsFocused, "Escape returns focus to the anchor");

                ui.Press(Key.Enter);
                ui.RunUntilIdle();
                Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItemCheckBox, "Compact").Toggled,
                    "reopening reports the current checked state");
                Assert.IsTrue(ui.FindAccessible(SemanticRole.MenuItemRadio, "Large").Toggled,
                    "reopening reports the selected radio state");
                Assert.IsTrue(ui.Press(Key.Escape));
            }
        }
        finally
        {
            AppTheme.ReducesMotion = previousReducedMotion;
            AppTheme.Design = previousDesign;
        }
    }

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
                return [MaterialUI.MenuItem("Run", () => calls++)];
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
                MaterialUI.MenuItem("Disabled", static () => { }, isEnabled: static () => false),
                MaterialUI.MenuItem("First", () => calls++),
                MenuFlyoutSeparator(),
                MaterialUI.MenuItem("Last", () => calls++)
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
            MaterialMenus.Attach(anchor, () => [MaterialUI.MenuItem("A long action label", static () => { })]);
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
                .Select(i => MaterialUI.MenuItem($"Action {i}", () => chosen = i)).ToArray());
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

    private static void InstallMaterialDesign() => MaterialDesign.Install();

    private static string Format(Rect r) => $"x={r.X:0.##}, y={r.Y:0.##}, w={r.Width:0.##}, h={r.Height:0.##}, right={r.Right:0.##}, bottom={r.Bottom:0.##}";

    [TestMethod]
    public void AMenuItemWithSupportingTextCarriesASecondLineAndKeepsItsTarget()
    {
        InstallMaterialDesign();
        int clicks = 0;
        Node? anchor = null;
        using var ui = UITest.Mount(() =>
        {
            anchor = Stack(Text("Menu")).MinHeight(40).Clickable(static () => { });
            MaterialMenus.Attach(anchor, () =>
            [
                MaterialUI.MenuItem("Plain", static () => { }),
                MaterialUI.MenuItem("Export", () => clicks++, supporting: "Saves every row as a comma separated file"),
            ]);
            return Column(anchor).Theme(MaterialTheme.Light);
        }, new Size(360, 240));
        ui.Click(anchor!);
        ui.RunAnimations();

        Rect label = UITest.BoundsOf(ui.FindAllContainingText("Export")[0]);
        Rect supporting = UITest.BoundsOf(ui.FindAllContainingText("Saves every row")[0]);
        Rect plain = UITest.BoundsOf(ui.FindAllContainingText("Plain")[0]);
        Assert.IsGreaterThan(label.Y + label.Height - 1, supporting.Y, "the supporting line sits under the label");
        Assert.IsGreaterThan(plain.Height, supporting.Y - label.Y + supporting.Height,
            "an item with a supporting line is taller than a label alone");
        // The row still takes the whole item as its target: the supporting line is part of it.
        ui.Click(ui.FindAllContainingText("Saves every row")[0]);
        ui.RunAnimations();
        Assert.AreEqual(1, clicks, "clicking the supporting line invokes the item");
    }

    [TestMethod]
    public void AMenuItemsTrailingTextSitsAtItsLogicalEnd()
    {
        InstallMaterialDesign();
        foreach (bool rightToLeft in new[] { false, true })
        {
            Node? anchor = null;
            using var ui = UITest.Mount(() =>
            {
                anchor = Stack(Text("Menu")).MinHeight(40).Clickable(static () => { }).Direction(rightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
                MaterialMenus.Attach(anchor, () =>
                [
                    MaterialUI.MenuItem("Export", static () => { }, trailing: "Ctrl+E"),
                ]);
                return Column(anchor).Theme(MaterialTheme.Light).Direction(rightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
            }, new Size(360, 240));
            ui.Click(anchor!);
            ui.RunAnimations();

            Rect label = UITest.BoundsOf(ui.FindAllContainingText("Export")[0]);
            Rect trailing = UITest.BoundsOf(ui.FindAllContainingText("Ctrl+E")[0]);
            if (rightToLeft)
                Assert.IsLessThan(label.X, trailing.X, "in right-to-left layout the trailing text comes before the label");
            else
                Assert.IsGreaterThan(label.X, trailing.X, "in left-to-right layout the trailing text comes after the label");
        }
    }

    private static UITest Open(Func<MenuEntry[]> entries, MaterialMenus.Variant? variant, out Node anchor)
    {
        InstallMaterialDesign();
        Node? target = null;
        UITest ui = UITest.Mount(() =>
        {
            target = Stack(Text("Menu")).Width(64).MinHeight(40).Clickable(static () => { });
            if (variant is { } v)
                MaterialMenus.Attach(target, entries, v);
            else
                MaterialMenus.Attach(target, entries);
            return Column(target).AlignItems(Align.Start).Theme(MaterialTheme.Light);
        }, new Size(480, 400));
        ui.Click(target!);
        ui.RunAnimations();
        anchor = target!;
        return ui;
    }

    /// <summary>A point of a popup's capture, given relative to a node of the popup.</summary>
    private static Point PopupPoint(UITest ui, Node node, float x, float y)
    {
        Rect bounds = UITest.BoundsOf(node);
        return new Point(bounds.X + x, bounds.Y + y);
    }

    private static Node Surface(Node item)
    {
        Node node = item;
        while (node.Parent is { } parent && parent is not PopupNode)
            node = parent;
        return node;
    }

    [TestMethod]
    public void AClassicMenuTakesDropdownMenusMeasures()
    {
        using UITest ui = Open(() =>
        [
            MaterialUI.MenuItem("Cut", static () => { }),
            MaterialUI.MenuItem("A label that is long enough to pass the widest a menu item may be, so it wraps", static () => { }),
        ], null, out _);
        Node cut = ui.FindAccessible(SemanticRole.MenuItem, "Cut").Node!;
        Rect item = UITest.BoundsOf(cut);
        Rect label = UITest.BoundsOf(ui.FindByText("Cut"));
        Rect surface = UITest.BoundsOf(Surface(cut));
        // Source: Menu.kt MenuListItemContainerHeight, DropdownMenuVerticalPadding, DropdownMenuItemHorizontalPadding,
        // DropdownMenuItemDefaultMaxWidth.
        Assert.AreEqual(48, item.Height, "an item is MenuListItemContainerHeight high");
        Assert.AreEqual(8, item.Y - surface.Y, "the items start DropdownMenuVerticalPadding under the menu's top");
        Assert.AreEqual(12, label.X - item.X, "the label starts DropdownMenuItemHorizontalPadding in");
        Rect longItem = UITest.BoundsOf(ui.FindAllByRole(SemanticRole.MenuItem)[1]);
        Assert.IsLessThanOrEqualTo(280, surface.Width, "a menu is no wider than DropdownMenuItemDefaultMaxWidth");
        Assert.IsGreaterThan(200, surface.Width, "a long label takes the width the menu may have");
        Assert.IsGreaterThan(48, longItem.Height, "and wraps inside it");
        Assert.AreEqual(surface.X, item.X, "a classic item spans the menu, with no margin for a rounded highlight");
    }

    [TestMethod]
    public void AClassicMenuIsAtLeastTheDefaultMinimumWidthAndOpensAgainstItsAnchor()
    {
        using UITest ui = Open(() => [MaterialUI.MenuItem("A", static () => { })], null, out Node anchor);
        Node item = ui.FindAccessible(SemanticRole.MenuItem, "A").Node!;
        Assert.AreEqual(112, UITest.BoundsOf(Surface(item)).Width, "DropdownMenuItemDefaultMinWidth");
        Assert.AreEqual(0f, AppTheme.Design.Popups.TargetGap, "a menu's top is at its anchor's bottom (MenuPosition.topToAnchorBottom)");
    }

    [TestMethod]
    public void AClassicItemGivesOnlyAnItemWithAnIconItsBox()
    {
        using UITest ui = Open(() =>
        [
            MaterialUI.MenuItem("Plain", static () => { }),
            MaterialUI.MenuItem("Iconic", static () => { }, Glyphs.More, trailing: "Ctrl+I"),
        ], null, out _);
        Rect plainItem = UITest.BoundsOf(ui.FindAccessible(SemanticRole.MenuItem, "Plain").Node!);
        Rect plain = UITest.BoundsOf(ui.FindByText("Plain"));
        Rect iconic = UITest.BoundsOf(ui.FindByText("Iconic"));
        Rect hint = UITest.BoundsOf(ui.FindByText("Ctrl+I"));
        Assert.AreEqual(12, plain.X - plainItem.X, "an item without a leading icon keeps no room for one");
        // Source: ListTokens.ItemLeadingIconSize (24) and DropdownMenuItemHorizontalPadding (12) after the icon.
        Assert.AreEqual(12 + 24 + 12, iconic.X - plainItem.X, "the label follows the 24 dp icon box by 12 dp");
        Assert.AreEqual(plainItem.Right - 12, hint.Right, 0.5, "the trailing text ends at the item's padding");
    }

    [TestMethod]
    public void AnExpressiveMenuIsOneGroupOfShapedItems()
    {
        bool on = false;
        foreach (MaterialMenus.Variant variant in new[] { MaterialMenus.Variant.Standard, MaterialMenus.Variant.Vibrant })
        {
            using UITest ui = Open(() =>
            [
                MaterialUI.MenuItem("First", static () => { }),
                MaterialUI.ToggleMenuItem("Middle", () => on, v => on = v),
                MaterialUI.MenuItem("Last", static () => { }),
            ], variant, out Node anchor);
            Node first = ui.FindAccessible(SemanticRole.MenuItem, "First").Node!;
            Node middle = ui.FindAccessible(SemanticRole.MenuItemCheckBox, "Middle").Node!;
            Node last = ui.FindAccessible(SemanticRole.MenuItem, "Last").Node!;
            Rect a = UITest.BoundsOf(first), b = UITest.BoundsOf(middle);
            Rect surface = UITest.BoundsOf(Surface(first));
            // Source: SegmentedMenuTokens.Item (44), minimumInteractiveComponentSize (48), DropdownMenuSelectableItemPadding
            // (4) and DropdownMenuGroupVerticalPadding (2).
            Assert.AreEqual(44, a.Height, $"{variant}: an item's container is SegmentedMenuTokens.Item high");
            Assert.AreEqual(48, b.Y - a.Y, $"{variant}: each item is laid out in the minimum interactive size");
            Assert.AreEqual(4, a.X - surface.X, $"{variant}: an item keeps 4 dp from the group's side");
            Assert.AreEqual(2 + 2, a.Y - surface.Y, $"{variant}: the group pads 2 dp above its first item's 48 dp slot");
            // Source: MenuDefaults.groupShapes: CornerLarge (16), and CornerSmall (8) once the pointer has been over the
            // group and left it. A point 3 px in from the corner is outside a 16 px arc and inside an 8 px one.
            Pixel container = Pixel.Of(MaterialTheme.Light.Get(
                variant == MaterialMenus.Variant.Vibrant ? MaterialColors.TertiaryContainer : MaterialColors.SurfaceContainerLow));
            Point corner = PopupPoint(ui, Surface(first), 3, 3);
            Image rest = ui.Window.Popups[0].TestRenderer.Capture();
            Assert.AreNotEqual(container, rest[(int)corner.X, (int)corner.Y], $"{variant}: a lone group is CornerLarge");
            Assert.AreEqual(container, rest[(int)corner.X + 13, (int)corner.Y + 13], $"{variant}: the group's container colour");
            ui.Window.Popups[0].Move(new Point(a.X + 20, a.Y + 20));
            ui.RunAnimations();
            // Source: MenuDefaults.itemShape(index, count): the first item is leadingItemShape, 12 dp at its top corners
            // and 4 dp at its bottom ones, which its hover layer is clipped to.
            Image hovered = ui.Window.Popups[0].TestRenderer.Capture();
            Assert.AreEqual(container, hovered[(int)a.X + 2, (int)a.Y + 2], $"{variant}: the first item's top corners are 12 dp");
            Assert.AreNotEqual(container, hovered[(int)a.X + 2, (int)a.Bottom - 3], $"{variant}: its bottom corners are 4 dp");
            Assert.AreNotEqual(container, hovered[(int)a.X + 20, (int)a.Y + 2], $"{variant}: the hover layer covers the item");
            ui.Window.Popups[0].Leave();
            ui.RunAnimations();
            Image left = ui.Window.Popups[0].TestRenderer.Capture();
            Assert.AreEqual(container, left[(int)corner.X, (int)corner.Y], $"{variant}: a group the pointer left is CornerSmall");

            // Source: MenuDefaults.selectableItemColors / selectableItemVibrantColors and selectedItemShape.
            ui.Click(middle);
            ui.RunAnimations();
            ui.Click(anchor);
            ui.RunAnimations();
            Assert.IsTrue(on, $"{variant}: the toggle item toggles");
            Rect m = UITest.BoundsOf(ui.FindAccessible(SemanticRole.MenuItemCheckBox, "Middle").Node!);
            Pixel selected = Pixel.Of(MaterialTheme.Light.Get(
                variant == MaterialMenus.Variant.Vibrant ? MaterialColors.Tertiary : MaterialColors.TertiaryContainer));
            Image open = ui.Window.Popups[0].TestRenderer.Capture();
            Assert.AreEqual(selected, open[(int)m.X + 6, (int)(m.Y + (m.Height / 2))], $"{variant}: the selected container");
            if (variant == MaterialMenus.Variant.Standard)
                Assert.AreNotEqual(selected, open[(int)m.X + 2, (int)m.Y + 2], $"{variant}: selectedItemShape is 12 dp");
            on = false;
            ui.Press(Key.Escape);
            ui.RunAnimations();
        }
    }

    [TestMethod]
    public void SeparatorsSplitAnExpressiveMenuIntoShapedGroups()
    {
        foreach (MaterialMenus.Variant variant in new[] { MaterialMenus.Variant.Standard, MaterialMenus.Variant.Vibrant })
        {
            using UITest ui = Open(() =>
            [
                MaterialUI.MenuItem("Cut", static () => { }),
                MaterialUI.MenuItem("Copy", static () => { }),
                MaterialUI.MenuSeparator(),
                MaterialUI.MenuItem("Bold", static () => { }),
                MaterialUI.MenuSeparator(),
                MaterialUI.MenuItem("Share", static () => { }),
                MaterialUI.MenuItem("Delete", static () => { }),
            ], variant, out _);
            Node cut = ui.FindAccessible(SemanticRole.MenuItem, "Cut").Node!;
            Node copy = ui.FindAccessible(SemanticRole.MenuItem, "Copy").Node!;
            Node bold = ui.FindAccessible(SemanticRole.MenuItem, "Bold").Node!;
            Node share = ui.FindAccessible(SemanticRole.MenuItem, "Share").Node!;
            Node delete = ui.FindAccessible(SemanticRole.MenuItem, "Delete").Node!;
            Rect first = UITest.BoundsOf(Group(cut)), middle = UITest.BoundsOf(Group(bold)), last = UITest.BoundsOf(Group(share));
            Assert.AreSame(Group(cut), Group(copy), $"{variant}: the items before a separator share a group");
            Assert.AreSame(Group(share), Group(delete));
            Assert.AreNotSame(Group(cut), Group(bold));
            // Source: MenuDefaults.GroupSpacing (SegmentedMenuTokens.SegmentedGap, 2 dp) between DropdownMenuGroups, each
            // padded by DropdownMenuGroupContentPadding (2 dp above and below).
            Assert.AreEqual(2, middle.Y - first.Bottom, 0.01f, $"{variant}: groups are 2 dp apart");
            Assert.AreEqual(2, last.Y - middle.Bottom, 0.01f);
            Assert.AreEqual(2 + 48 + 2, middle.Height, 0.01f, $"{variant}: a group pads its one item");

            // Source: MenuDefaults.groupShape(index, count): leadingGroupShape (16 dp at the top, 8 at the bottom),
            // middleGroupShape (CornerSmall) and trailingGroupShape (8 dp at the top, 16 at the bottom). A point 3 px in
            // from a corner is outside a 16 px arc and inside an 8 px one.
            Pixel container = Pixel.Of(MaterialTheme.Light.Get(
                variant == MaterialMenus.Variant.Vibrant ? MaterialColors.TertiaryContainer : MaterialColors.SurfaceContainerLow));
            Image image = ui.Window.Popups[0].TestRenderer.Capture();
            Pixel At(Rect r, bool right, bool bottom) =>
                image[(int)(right ? r.Right - 4 : r.X + 3), (int)(bottom ? r.Bottom - 4 : r.Y + 3)];
            Assert.AreNotEqual(container, At(first, false, false), $"{variant}: the first group's top is CornerLarge");
            Assert.AreNotEqual(container, At(first, true, false));
            Assert.AreEqual(container, At(first, false, true), $"{variant}: the first group's bottom is CornerSmall");
            Assert.AreEqual(container, At(first, true, true));
            Assert.AreEqual(container, At(middle, false, false), $"{variant}: a middle group is CornerSmall");
            Assert.AreEqual(container, At(middle, true, true));
            Assert.AreEqual(container, At(last, false, false), $"{variant}: the last group's top is CornerSmall");
            Assert.AreNotEqual(container, At(last, false, true), $"{variant}: the last group's bottom is CornerLarge");
            Assert.AreNotEqual(container, At(last, true, true));
            Assert.AreNotEqual(container, image[(int)(first.X + 20), (int)(first.Bottom + 1)], $"{variant}: the gap shows no container");

            // Source: GroupedMenuSample shapes each item by MenuDefaults.itemShape(index, group.size): Copy ends its
            // group and Share starts its own, so Copy's bottom and Share's top are 12 dp; Bold is alone in its group,
            // standaloneItemShape, which is middleItemShape (4 dp).
            foreach ((Node item, bool top, bool outer) in new[]
                { (copy, false, true), (share, true, true), (cut, true, true), (copy, true, false), (bold, true, false), (bold, false, false) })
            {
                Rect r = UITest.BoundsOf(item);
                ui.Window.Popups[0].Move(new Point(r.X + 20, r.Y + 20));
                ui.RunAnimations();
                Image hovered = ui.Window.Popups[0].TestRenderer.Capture();
                Pixel corner = hovered[(int)r.X + 2, (int)(top ? r.Y + 2 : r.Bottom - 3)];
                if (outer)
                    Assert.AreEqual(container, corner, $"{variant}: an item at its group's edge takes 12 dp there");
                else
                    Assert.AreNotEqual(container, corner, $"{variant}: an inner corner, and a lone item's, is 4 dp");
            }

            // Source: Fuju's MenuPresenter.Group keeps the arrows walking every group's items as one list.
            ui.Press(Key.FromNamed(NamedKey.ArrowDown));
            ui.Press(Key.Home);
            Assert.IsTrue(cut.IsFocused);
            ui.Press(Key.FromNamed(NamedKey.ArrowDown));
            ui.Press(Key.FromNamed(NamedKey.ArrowDown));
            Assert.IsTrue(bold.IsFocused, $"{variant}: the arrows cross from one group to the next");
            Assert.AreEqual(5, ui.FindAllByRole(SemanticRole.MenuItem).Count);
        }
    }

    [TestMethod]
    public void AHeaderLabelsItsGroupInsideItsSurface()
    {
        using UITest ui = Open(() =>
        [
            MenuFlyoutHeader("Edit"),
            MaterialUI.MenuItem("Cut", static () => { }),
            MaterialUI.MenuItem("Copy", static () => { }),
            MaterialUI.MenuSeparator(),
            MenuFlyoutHeader("Share"),
            MaterialUI.MenuItem("Email", static () => { }),
        ], MaterialMenus.Variant.Standard, out _);
        Node cut = ui.FindAccessible(SemanticRole.MenuItem, "Cut").Node!;
        Node email = ui.FindAccessible(SemanticRole.MenuItem, "Email").Node!;
        // Source: GroupedMenuSample puts a DropdownMenuGroupLabel at the top of its DropdownMenuGroup.
        Assert.IsTrue(Group(cut).IsAncestorOrSelf(ui.FindByText("Edit")), "the label is inside its group's surface");
        Assert.IsTrue(Group(email).IsAncestorOrSelf(ui.FindByText("Share")));
        Assert.IsLessThan(UITest.BoundsOf(cut).Y, UITest.BoundsOf(ui.FindByText("Edit")).Y, "above its items");

        // The label is no item: Cut is still the first of its group, with 12 dp at its top.
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow));
        Rect r = UITest.BoundsOf(cut);
        ui.Window.Popups[0].Move(new Point(r.X + 20, r.Y + 20));
        ui.RunAnimations();
        Image hovered = ui.Window.Popups[0].TestRenderer.Capture();
        Assert.AreEqual(container, hovered[(int)r.X + 2, (int)r.Y + 2], "the first item after a label keeps the leading shape");
    }

    [TestMethod]
    public void ASeparatorAtTheStartOfAnExpressiveMenuDrawsNoLine()
    {
        using UITest ui = Open(() =>
        [
            MaterialUI.MenuSeparator(),
            MaterialUI.MenuItem("Cut", static () => { }),
            MaterialUI.MenuSeparator(),
            MaterialUI.MenuItem("Paste", static () => { }),
        ], MaterialMenus.Variant.Standard, out _);
        Rect first = UITest.BoundsOf(Group(ui.FindAccessible(SemanticRole.MenuItem, "Cut").Node!));
        Rect last = UITest.BoundsOf(Group(ui.FindAccessible(SemanticRole.MenuItem, "Paste").Node!));
        Assert.AreEqual(2, last.Y - first.Bottom, 0.01f, "the separator between the items is the gap between groups");
        Pixel divider = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OutlineVariant));
        Image image = ui.Window.Popups[0].TestRenderer.Capture();
        for (int y = 0; y < (int)first.Y; y++)
            Assert.AreNotEqual(divider, image[(int)first.X + 30, y], $"no divider line above the first group (row {y})");
    }

    [TestMethod]
    public void AGroupThePointerLeftTurnsSmallWhileTheOthersKeepTheirShape()
    {
        using UITest ui = Open(() =>
        [
            MaterialUI.MenuItem("Cut", static () => { }),
            MaterialUI.MenuSeparator(),
            MaterialUI.MenuItem("Share", static () => { }),
        ], MaterialMenus.Variant.Standard, out _);
        Node cut = ui.FindAccessible(SemanticRole.MenuItem, "Cut").Node!;
        Node share = ui.FindAccessible(SemanticRole.MenuItem, "Share").Node!;
        Rect first = UITest.BoundsOf(Group(cut)), last = UITest.BoundsOf(Group(share));
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow));
        // Source: Menu.kt DropdownMenuGroup: each group follows its own hover, with shapeByInteraction.
        ui.Window.Popups[0].Move(new Point(first.X + 20, first.Y + 20));
        ui.RunAnimations();
        ui.Window.Popups[0].Move(new Point(last.X + 20, last.Y + 20));
        ui.RunAnimations();
        Image image = ui.Window.Popups[0].TestRenderer.Capture();
        Assert.AreEqual(container, image[(int)first.X + 3, (int)first.Y + 3], "the group the pointer left is inactive, CornerSmall");
        Assert.AreNotEqual(container, image[(int)last.X + 3, (int)last.Bottom - 4], "the hovered group keeps CornerLarge");
    }

    [TestMethod]
    public void EachGroupCastsItsShadowAroundItself()
    {
        using UITest ui = Open(() =>
        [
            MaterialUI.MenuItem("Cut", static () => { }),
            MaterialUI.MenuSeparator(),
            MaterialUI.MenuItem("Share", static () => { }),
        ], MaterialMenus.Variant.Standard, out _);
        Rect first = UITest.BoundsOf(Group(ui.FindAccessible(SemanticRole.MenuItem, "Cut").Node!));
        Rect last = UITest.BoundsOf(Group(ui.FindAccessible(SemanticRole.MenuItem, "Share").Node!));
        Image image = ui.Window.Popups[0].TestRenderer.Capture();
        // Source: Menu.kt DropdownMenuGroup, a Surface with MenuDefaults.ShadowElevation (Level2) for each group.
        Assert.IsGreaterThan(0, (int)image[(int)first.X - 1, (int)(first.Y + first.Height / 2)].A, "the shadow at a group's start");
        Assert.IsGreaterThan(0, (int)image[(int)first.Right, (int)(first.Y + first.Height / 2)].A, "the shadow at a group's end");
        Assert.IsGreaterThan(0, (int)image[(int)first.X + 30, (int)last.Bottom + 1].A, "the shadow under the last group");
        Assert.IsGreaterThan(0, (int)image[(int)first.X + 30, (int)first.Bottom].A, "the shadow in the gap between groups");
    }

    private static Node Group(Node item)
    {
        Node node = item;
        while (node is not MaterialMenuGroupSurface)
            node = node.Parent ?? throw new AssertFailedException("the item is in no group");
        return node;
    }
}
