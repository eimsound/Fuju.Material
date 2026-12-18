using Fuju;
using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Carousels whose items are built by index, as carousel/Carousel.kt's pager builds them.</summary>
[TestClass]
public sealed class MaterialCarouselLazyTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static Node Item(string prefix, int index) =>
        Stack(Text($"Item {index + 1}")).Height(100).TestId($"{prefix}{index}");

    private static Node[] Items(string prefix, int count) =>
        Enumerable.Range(0, count).Select(i => Item(prefix, i)).ToArray();

    private static List<Node> Mounted(UITest ui, string prefix) =>
        ui.FindAll(node => node.TestIdentifier is { } id && id.StartsWith(prefix, StringComparison.Ordinal) &&
            int.TryParse(id.AsSpan(prefix.Length), out _));

    private static List<Node> Built(UITest ui, string id) => ui.FindAll(node => node.TestIdentifier == id);

    private static List<ScrollViewNode> Scrolls(UITest ui) =>
        ui.FindAll(node => node is ScrollViewNode).Cast<ScrollViewNode>().ToList();

    /// <summary>An item's mask in its carousel's coordinates.</summary>
    private static Rect Mask(Node carousel, Node item)
    {
        Rect origin = UITest.BoundsOf(carousel);
        Rect mask = UITest.BoundsOf(item.Parent!);
        return new Rect(mask.X - origin.X, mask.Y - origin.Y, mask.Width, mask.Height);
    }

    public static IEnumerable<object[]> Forms()
    {
        foreach (bool mirrored in new[] { false, true })
        {
            yield return ["multi-browse", mirrored];
            yield return ["hero", mirrored];
            yield return ["uncontained", mirrored];
        }
    }

    private static Node Keyline(string form, bool lazy, int count, string prefix)
    {
        Node[]? nodes = lazy ? null : Items(prefix, count);
        return form switch
        {
            "multi-browse" => nodes is not null
                ? MaterialUI.MultiBrowseCarousel(nodes, 186, fling: MaterialCarouselFling.None)
                : MaterialUI.MultiBrowseCarousel(() => count, i => Item(prefix, i), 186,
                    fling: MaterialCarouselFling.None),
            "hero" => nodes is not null
                ? MaterialUI.HeroCarousel(nodes, fling: MaterialCarouselFling.None)
                : MaterialUI.HeroCarousel(() => count, i => Item(prefix, i), fling: MaterialCarouselFling.None),
            _ => nodes is not null
                ? MaterialUI.UncontainedCarousel(nodes, 150, itemSpacing: 8)
                : MaterialUI.UncontainedCarousel(() => count, i => Item(prefix, i), 150, itemSpacing: 8),
        };
    }

    [TestMethod]
    [DynamicData(nameof(Forms))]
    public void ItemsBuiltByIndexShowExactlyWhatTheSameItemsMadeUpFrontShow(string form, bool mirrored)
    {
        const int count = 12;
        Node eager = Keyline(form, lazy: false, count, "e").Width(412)
            .Direction(mirrored ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        Node lazy = Keyline(form, lazy: true, count, "l").Width(412)
            .Direction(mirrored ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        using var ui = UITest.Mount(() => Column(eager, lazy), new Size(500, 300));
        List<ScrollViewNode> scrolls = Scrolls(ui);
        float max = scrolls[0].MaxScrollOffset.X;
        Assert.IsTrue(max > 1000, $"the carousel scrolls, {max}");
        Assert.AreEqual(max, scrolls[1].MaxScrollOffset.X, .1f, "built items scroll as far");

        for (float offset = 0; offset <= max + 37; offset += 37)
        {
            float at = MathF.Min(offset, max);
            scrolls[0].ScrollTo(at, 0);
            scrolls[1].ScrollTo(at, 0);
            ui.RunUntilIdle();
            int shown = 0;
            for (int i = 0; i < count; i++)
            {
                Rect expected = Mask(eager, ui.FindByTestId($"e{i}"));
                if (expected.Width <= .01f || expected.Right <= .01f || expected.X >= 412 - .01f)
                {
                    continue;
                }

                shown++;
                List<Node> built = Built(ui, $"l{i}");
                Assert.AreEqual(1, built.Count, $"item {i} shows at {at}, so it is built");
                Rect actual = Mask(lazy, built[0]);
                Assert.AreEqual(expected.X, actual.X, .1f, $"item {i} at {at}");
                Assert.AreEqual(expected.Width, actual.Width, .1f, $"item {i} at {at}");
            }

            Assert.IsTrue(shown >= 2, $"{shown} items show at {at}");
            Assert.IsTrue(Mounted(ui, "l").Count <= shown + 2, $"only what shows and one either side is built at {at}");
        }
    }

    [TestMethod]
    public void AGalleryOfThreeHundredBuildsOnlyWhatItShowsAndMoreWhenItWidens()
    {
        Signal<float> width = new(390);
        int builds = 0;
        Node carousel = MaterialUI.MultiBrowseCarousel(() => 300, i =>
        {
            builds++;
            return Item("p", i);
        }, preferredItemWidth: 186).Width(() => width.Value);
        using var ui = UITest.Mount(() => Column(carousel), new Size(1200, 190));
        int narrow = Mounted(ui, "p").Count;
        Assert.IsTrue(narrow is >= 3 and <= 8, $"{narrow} items are built at 390");
        Assert.AreEqual(narrow, builds, "nothing else was built");
        Assert.IsTrue(UITest.BoundsOf(carousel).Height >= 100, "the carousel is as tall as its items");

        width.Value = 1100;
        ui.RunUntilIdle();
        int wide = Mounted(ui, "p").Count;
        Assert.IsTrue(wide > narrow && wide < 20, $"{wide} items are built at 1100, {narrow} at 390");
    }

    [TestMethod]
    public void AnItemThatLeavesIsDestroyedWithItsScopeAndBuiltAgainWhenItReturns()
    {
        AppTheme.ReducesMotion = true;
        List<int> disposed = [];
        int builds = 0;
        MaterialCarouselState state = new();
        Node carousel = MaterialUI.HeroCarousel(() => 50, i =>
        {
            builds++;
            Scope.Current!.CancellationToken.Register(() => disposed.Add(i));
            return Item("h", i);
        }, state: state).Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Assert.IsNotNull(ui.FindByTestId("h0"));

        state.ScrollToItem(20);
        ui.RunUntilIdle();
        CollectionAssert.Contains(disposed, 0, "the first item left, and its scope went with it");
        Assert.AreEqual(0, Built(ui, "h0").Count);
        Assert.AreEqual(1, Built(ui, "h20").Count);

        int before = builds;
        state.ScrollToItem(0);
        ui.RunUntilIdle();
        Assert.AreEqual(1, Built(ui, "h0").Count, "it is built again");
        Assert.IsTrue(builds > before);
    }

    [TestMethod]
    public void AnAnimatedScrollFarAwayJumpsNearFirstAndBuildsFewItems()
    {
        int builds = 0;
        MaterialCarouselState state = new();
        Node carousel = MaterialUI.MultiBrowseCarousel(() => 300, i =>
        {
            builds++;
            return Item("f", i);
        }, preferredItemWidth: 186, state: state).Width(390);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 190));
        builds = 0;
        Task<bool> moved = state.AnimateScrollToItem(299);
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        Assert.IsTrue(moved.IsCompletedSuccessfully && moved.Result);
        Assert.AreEqual(299, state.CurrentItem);
        Assert.AreEqual(1, Built(ui, "f299").Count);
        Assert.IsTrue(builds < 30, $"{builds} items were built on the way to the last of 300");
    }

    [TestMethod]
    public void TheFocusedItemStaysBuiltAndTheArrowKeysBuildTheNext()
    {
        AppTheme.ReducesMotion = true;
        MaterialCarouselState state = new();
        Node carousel = MaterialUI.HeroCarousel(() => 50, i => Item("k", i), accessibleName: "Hero", state: state)
            .Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Node first = ui.FindAccessible(SemanticRole.Group, "Hero item 1 of 50").Node!;
        Assert.IsTrue(ui.Focus(first));
        state.ScrollToItem(30);
        ui.RunUntilIdle();
        Assert.IsTrue(first.IsMounted && first.IsFocused, "the item holding the focus is kept");

        state.ScrollToItem(0);
        ui.RunUntilIdle();
        for (int i = 0; i < 10; i++)
        {
            Assert.IsTrue(ui.Press(Key.ArrowRight));
            ui.RunUntilIdle();
        }

        Node tenth = ui.FindAccessible(SemanticRole.Group, "Hero item 11 of 50").Node!;
        Assert.IsTrue(tenth.IsFocused, "the arrow keys reach items that were not built");
        Assert.AreEqual(10, state.CurrentItem);
    }

    [TestMethod]
    public void AChangedCountBuildsTheItemsAgainAndTheStateFollows()
    {
        AppTheme.ReducesMotion = true;
        Signal<int> count = new(3);
        int builds = 0;
        MaterialCarouselState state = new();
        Node carousel = MaterialUI.HorizontalCarousel(() => count.Value, i =>
        {
            builds++;
            return Item("c", i);
        }, itemWidth: 140, accessibleName: "Cards", state: state).Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Assert.AreEqual(3, state.ItemCount);
        state.ScrollToItem(2);
        Assert.AreEqual(2, state.CurrentItem);

        int before = builds;
        count.Value = 40;
        ui.RunUntilIdle();
        Assert.AreEqual(40, state.ItemCount);
        Assert.AreEqual(2, state.CurrentItem, "the carousel stays on its item");
        Assert.IsTrue(builds > before, "the items in view are built again");
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Group, "Cards item 3 of 40"));

        count.Value = 0;
        ui.RunUntilIdle();
        Assert.AreEqual(0, state.ItemCount);
        Assert.AreEqual(0, Mounted(ui, "c").Count);
        count.Value = 5;
        ui.RunUntilIdle();
        Assert.AreEqual(5, state.ItemCount);
        Assert.IsNotNull(ui.FindByTestId("c0"));
    }

    [TestMethod]
    public void AChangedCountKeepsTheKeyboardFocusOnItsItem()
    {
        AppTheme.ReducesMotion = true;
        Signal<int> count = new(5);
        MaterialCarouselState state = new();
        Node carousel = MaterialUI.HorizontalCarousel(() => count.Value, i => Item("f", i), itemWidth: 140,
            accessibleName: "Cards", state: state).Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.Group, "Cards item 2 of 5").Node!));

        count.Value = 8;
        ui.RunUntilIdle();
        Node second = ui.FindAccessible(SemanticRole.Group, "Cards item 2 of 8").Node!;
        Assert.IsTrue(second.IsFocused, "the item at the focused index has the focus again, built afresh");
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        ui.RunUntilIdle();
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Group, "Cards item 3 of 8").Node!.IsFocused);

        count.Value = 2;
        ui.RunUntilIdle();
        Assert.IsFalse(ui.FindAll(node => node.IsFocused).Any(node => node.TestIdentifier == "f2"),
            "an item past the new count is gone, and the focus with it");
        Assert.IsTrue(ui.Host.FocusedNode is null or { IsMounted: true }, "the focus is not left on a removed item");
    }

    [TestMethod]
    public void AChangedCountGivesTheFocusBackToTheControlInsideItsItem()
    {
        AppTheme.ReducesMotion = true;
        Signal<int> count = new(5);
        Node carousel = MaterialUI.HorizontalCarousel(() => count.Value,
            i => Column(Text($"Card {i}"), MaterialUI.TextButton($"Open {i}", static () => { }).TestId($"open{i}")),
            itemWidth: 140, accessibleName: "Cards").Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 200));
        Assert.IsTrue(ui.Focus(ui.FindByTestId("open1")));

        count.Value = 8;
        ui.RunUntilIdle();
        // Source: foundation lazy layouts keep the item at an index without a key, and the focus inside it. Ours: the
        // item is built again, and the focus goes to the control in the same place in it.
        Node open = ui.FindByTestId("open1");
        Assert.IsTrue(open.IsFocused, $"the rebuilt item's button has the focus, not {ui.Host.FocusedNode}");
    }

    // Source: foundation lazy layouts keep their scroll position, and a pager its animated scroll, when items are added.
    [TestMethod]
    public void MoreItemsKeepAFreeCarouselsPlaceAndAnAnimatedScroll()
    {
        Signal<int> count = new(12);
        Node free = MaterialUI.UncontainedCarousel(() => count.Value, i => Item("u", i), 150, accessibleName: "Free")
            .Width(400);
        using (var ui = UITest.Mount(() => Column(free), new Size(500, 160)))
        {
            ScrollViewNode scroll = Scrolls(ui)[0];
            ui.Scroll(scroll, 925, 0);
            ui.AdvanceTime(TimeSpan.FromSeconds(1));
            float at = scroll.ScrollOffset.X;
            Assert.IsTrue(at > 400, $"the carousel was scrolled, to {at}");
            count.Value = 24;
            ui.RunUntilIdle();
            Assert.AreEqual(at, scroll.ScrollOffset.X, .05f, "more items leave the carousel where it was");
        }

        Signal<int> heroCount = new(8);
        MaterialCarouselState state = new();
        Node hero = MaterialUI.HeroCarousel(() => heroCount.Value, i => Item("h", i), accessibleName: "Hero",
            state: state).Width(400);
        using (var ui = UITest.Mount(() => Column(hero), new Size(500, 160)))
        {
            ScrollViewNode scroll = Scrolls(ui)[0];
            Task<bool> moved = state.AnimateScrollToItem(6);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
            Assert.IsTrue(scroll.ScrollOffset.X > 0, "the scroll is under way");
            heroCount.Value = 16;
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromSeconds(2));
            Assert.IsTrue(moved.IsCompleted && moved.Result, "the scroll goes on to its item");
            Assert.AreEqual(6, state.CurrentItem);
        }
    }

    // Source: foundation lazy layouts keep their scroll position within the new range when items are removed, and an
    // animated scroll to an item that no longer exists ends at the last one.
    [TestMethod]
    public void FewerItemsKeepAFreeCarouselWithinItsItems()
    {
        Signal<int> count = new(12);
        MaterialCarouselState state = new();
        Node free = MaterialUI.UncontainedCarousel(() => count.Value, i => Item("u", i), 150, accessibleName: "Free",
            state: state).Width(400);
        using var ui = UITest.Mount(() => Column(free), new Size(500, 160));
        ScrollViewNode scroll = Scrolls(ui)[0];
        ui.Scroll(scroll, 1400, 0);
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.IsGreaterThan(1000f, scroll.ScrollOffset.X, "the carousel was scrolled near its end");

        count.Value = 4;
        ui.RunUntilIdle();
        float end = (4 * 150) - 400;
        Assert.AreEqual(end, scroll.ScrollOffset.X, .5f, "fewer items bring it back to the new end");
        Assert.IsTrue(Mounted(ui, "u").All(node => node.TestIdentifier is "u0" or "u1" or "u2" or "u3"),
            "only the remaining items are built");
        Assert.IsLessThan(4, state.CurrentItem);

        count.Value = 12;
        ui.RunUntilIdle();
        Task<bool> moved = state.AnimateScrollToItem(10);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        count.Value = 3;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.IsTrue(moved.IsCompleted, "the scroll to a removed item ends");
        Assert.IsLessThanOrEqualTo(Math.Max(0, (3 * 150) - 400) + .5f, scroll.ScrollOffset.X, "within the remaining items");
        Assert.IsFalse(ui.Window.FramePending, "and nothing keeps animating");
    }
}
