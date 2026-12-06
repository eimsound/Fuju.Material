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
    public void ReducedMotionPopupPaintsMaterialSurfaceOnItsFirstFrameAndDefaultAttachRemainsUnregistered()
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

            Node? defaultAnchor = null;
            using (var ui = UITest.Mount(() =>
            {
                defaultAnchor = Stack(Text("Default")).MinHeight(40).Clickable(static () => { });
                MaterialMenus.Attach(defaultAnchor, () => [MaterialUI.MenuItem("Item", static () => { })]);
                return Column(defaultAnchor).Theme(MaterialTheme.Light);
            }, new Size(280, 180)))
            {
                ui.Click(defaultAnchor!);
                PopupNode popup = MenuBehaviour.Of(defaultAnchor!)!.Popup;
                var tryGet = typeof(MaterialDesign).Assembly.GetType("Fuju.Material.MaterialMenuStyles")!
                    .GetMethod("TryGet", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
                object?[] args = [popup, null];
                Assert.IsFalse((bool)tryGet.Invoke(null, args)!, "the legacy overload has no variant registration");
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
                bool registryHit = (bool)typeof(MaterialDesign).Assembly.GetType("Fuju.Material.MaterialMenuStyles")!
                    .GetMethod("TryGet", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(null, [MenuBehaviour.Of(anchor!)!.Popup, null])!;
                Assert.IsGreaterThan(4, matchingPixels,
                    $"{variant} popup should paint multiple {expectedToken} pixels; expected={expected}, actual samples=[{string.Join(", ", samples)}], registryHit={registryHit}");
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
            Pixel expected = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerLow));
            Assert.IsGreaterThan(4, Count(settled, expected), "the settled menu uses the Material menu surface");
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
}
