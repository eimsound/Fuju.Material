using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSearchBarTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void DockedResultsFadeWhileLeavingTheOwnerFieldFocused()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
                () => Text("Result").Padding(24));
            using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 280));
            Assert.IsTrue(ui.Focus(search.Field));
            var popup = ui.Window.Popups[0];
            ui.AdvanceTime(TimeSpan.FromMilliseconds(180));
            float enteringHeight = popup.Placement.Bounds.Height;
            var entering = popup.TestRenderer.Capture()[8, 20];
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            float expandedHeight = popup.Placement.Bounds.Height;
            var entered = popup.TestRenderer.Capture()[8, 20];
            Assert.AreNotEqual(entered, entering);
            Assert.IsTrue(entering.A > 0, "the popup is partway through its fade");
            Assert.IsTrue(enteringHeight > 0 && enteringHeight < expandedHeight,
                $"the docked surface expands vertically ({enteringHeight:0.##} to {expandedHeight:0.##} px)");
            Assert.IsLessThanOrEqualTo(140f, expandedHeight,
                $"the 280 px owner window applies the pinned one-half-height maximum (actual {expandedHeight:0.##} px)");

            Assert.IsTrue(ui.Press(Key.Escape));
            Assert.IsFalse(search.IsExpanded);
            Assert.IsTrue(search.Field.IsFocused);
            Assert.IsFalse(popup.IsClosed);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(145));
            float exitingHeight = popup.Placement.Bounds.Height;
            Image exitingFrame = popup.TestRenderer.Capture();
            Assert.IsTrue(exitingFrame.Width > 0 && exitingFrame.Height > 0,
                $"the popup keeps a measurable exit viewport ({exitingFrame.Width}×{exitingFrame.Height})");
            var exiting = exitingFrame[exitingFrame.Width / 2, exitingFrame.Height / 2];
            Assert.AreNotEqual(entered, exiting);
            Assert.IsTrue(exiting.A > 0, "the closing popup is still painting");
            Assert.IsTrue(exitingHeight < expandedHeight, "the docked surface shrinks while its exit fade runs");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(450));
            Assert.IsTrue(popup.IsClosed);
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void FocusTypingEscapeAndEnterDriveTheExpandedSearchPresentation()
    {
        string query = string.Empty;
        string? submitted = null;
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(() => Column(
                search = MaterialUI.DockedSearchBarWithGap(() => query, value => query = value, "Gallery search", value => submitted = value,
                    () => Text("Search results")))
            .Padding(16)
            .Theme(MaterialTheme.Light), new Size(480, 260));

        Assert.IsNotNull(ui.FindAccessible(SemanticRole.SearchInput, "Gallery search"));
        Assert.IsTrue(ui.Focus(search.Field));
        Assert.IsTrue(search.IsExpanded, "focus expands the docked search surface");
        ui.Type("palette");
        Assert.AreEqual("palette", query, "the query is bound outward as it changes");
        Node clearButton = ui.FindAccessible(SemanticRole.Button, "Delete").Node!;
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(search.IsExpanded);
        ui.Click(clearButton);
        Assert.AreEqual(string.Empty, search.Field.Text);
        Assert.AreEqual(string.Empty, query, "the clear-button click notifies the query owner");
        ui.Type("palette");

        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(search.IsExpanded, "Escape dismisses the results while retaining the query");
        Assert.IsTrue(search.Field.IsFocused, "field Escape leaves keyboard focus on the field");
        Assert.AreEqual("palette", query);

        search.Expand();
        Assert.IsTrue(search.IsExpanded);
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("palette", submitted, "Enter submits the current query");
        Assert.IsFalse(search.IsExpanded, "submission collapses the results surface");
    }

    [TestMethod]
    public void DockedSearchMovesActiveResultAndActivatesItWithoutLosingEditableFieldFocus()
    {
        string query = string.Empty;
        string? activated = null;
        string? submitted = null;
        Node first = null!, second = null!;
        var showSecond = new Signal<bool>(true);
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(
            () => Column(
                    MaterialUI.FilledButton("Before search", static () => { }),
                    search = MaterialUI.DockedSearchBarWithGap(() => query, value => query = value, "Search", value => submitted = value,
                        () => Column(
                            first = MaterialUI.FilledButton("First result", () => activated = "first"),
                            Show(() => showSecond.Value,
                                () => second = MaterialUI.FilledButton("Second result", () => activated = "second"),
                                () => Text("No second result")))))
                .Theme(MaterialTheme.Light),
            new Size(360, 220));

        Node beforeSearch = ui.FindAccessible(SemanticRole.Button, "Before search").Node!;
        Assert.IsTrue(ui.Focus(beforeSearch));
        Assert.IsTrue(ui.Press(Key.Tab), "keyboard Tab focuses the editable search field");
        Assert.IsTrue(search.Field.IsFocused);
        ui.Type("palette");
        Assert.IsTrue(search.IsExpanded);
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(search.Field.IsFocused, "the editable field keeps keyboard focus for text and IME input");
        Assert.IsTrue(first.IsFocused, "ArrowDown gives the first eligible result a visible focus indication");
        Assert.IsTrue(first.GetInteraction().IsFocusVisible, "selection uses the result control's keyboard focus style");
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(second.IsFocused, "a second ArrowDown advances active selection");
        Assert.IsTrue(ui.Press(Key.ArrowUp));
        Assert.IsTrue(first.IsFocused, "ArrowUp returns to the previous result");
        ui.Type("!");
        Assert.AreEqual("palette!", query, "typing continues in the field after result navigation");
        Assert.IsTrue(search.Field.IsFocused);

        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("first", activated, "Enter invokes the selected result's normal click action");
        Assert.IsNull(submitted, "the query submits only when no result is selected");
        Assert.IsTrue(search.IsExpanded, "result activation preserves the pointer interaction's open-results behavior");

        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(second.IsFocused);
        showSecond.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(second.IsMounted, "reactive result replacement unmounts the old active control");
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("palette!", submitted, "Enter submits after the active result is removed");
        Assert.AreEqual("first", activated, "a removed result is not activated through a stale reference");
    }

    [TestMethod]
    public void KeyboardSelectionScrollsOverflowingResultsIntoView()
    {
        string? activated = null;
        var search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(Enumerable.Range(1, 24).Select(index =>
                MaterialUI.TextButton($"Result {index}", () => activated = $"Result {index}")).ToArray()));
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 280));
        Assert.IsTrue(ui.Focus(search.Field));
        var viewport = Descendant<ScrollViewNode>(search.Popup.Popup!.Root!);
        Assert.AreEqual(0f, viewport.ScrollOffset.Y);
        Assert.IsTrue(ui.Press(Key.ArrowUp), "up wraps from the field to the last result");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Assert.IsGreaterThan(0f, viewport.ScrollOffset.Y);
        Assert.IsTrue(search.Field.IsFocused);
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("Result 24", activated);
    }

    [TestMethod]
    public void DockedSearchAndResultsRespectRtlAndConstrainedDesktopWidth()
    {
        string query = string.Empty;
        MaterialSearchBarNode search = null!;
        bool activated = false;
        using UITest ui = UITest.Mount(
            () => Column(search = MaterialUI.DockedSearchBarWithGap(() => query, value => query = value, "Search", static _ => { },
                    () => MaterialUI.FilledButton("Open result", () => activated = true)))
                .Width(300)
                .Direction(LayoutDirection.RightToLeft)
                .Padding(12)
                .Theme(MaterialTheme.Light),
            new Size(340, 220));

        Rect bounds = UITest.BoundsOf(search);
        Assert.IsLessThanOrEqualTo(340f, bounds.Right, "the field stays within its constrained desktop window");
        Assert.IsTrue(ui.Focus(search.Field));
        Assert.IsTrue(search.IsExpanded);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(700));
        Assert.AreEqual(LayoutDirection.RightToLeft, search.Field.IsRightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        Rect fieldBounds = UITest.BoundsOf(search.Field);
        Rect popupBounds = ui.Window.Popups[0].Placement.Bounds;
        Assert.IsGreaterThanOrEqualTo(fieldBounds.Width, popupBounds.Width, "the results surface matches the docked field width");
        Node result = ui.FindAccessible(SemanticRole.Button, "Open result").Node!;
        TestWindow popupWindow = ui.Window.Popups[0];
        popupWindow.Click(UITest.CenterOf(result));
        Assert.IsTrue(activated);
        Assert.IsTrue(search.IsExpanded, "activating a caller-owned result does not implicitly dismiss search");
        ui.Window.Click(new Point(330, 210));
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded);

        search.Enabled(false);
        search.Expand();
        Assert.IsFalse(search.IsExpanded, "a disabled search control cannot expand programmatically");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.SearchInput, "Search").IsDisabled);
    }

    [TestMethod]
    public void DockedResultsRetargetTheirScreenRatioAfterOwnerResizeWithReducedMotion()
    {
        AppTheme.ReducesMotion = true;
        string query = string.Empty;
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(
            () => Column(search = MaterialUI.DockedSearchBarWithGap(() => query, value => query = value, "Search", static _ => { },
                    () => Column(Enumerable.Range(1, 36).Select(index => Text($"Result {index}").MinHeight(36)).ToArray())))
                .Theme(MaterialTheme.Light),
            new Size(420, 280));
        TextEditorNode field = search.Field;
        Assert.IsTrue(ui.Focus(field));
        ui.Type("palette");
        Assert.AreEqual("palette", query);
        var popup = ui.Window.Popups[0];
        Assert.AreEqual(140f, popup.Placement.Bounds.Height, 0.5f, "280 px owner height gives a 140 px maximum");

        ui.Size = new Size(420, 800);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsTrue(popup.Placement.Bounds.Height > 140,
            $"expanded owner retargets the existing results surface after resize (owner {search.WindowHost?.Size.Height:0.##}, actual {popup.Placement.Bounds.Height:0.##} px)");
        Assert.IsLessThanOrEqualTo(400f, popup.Placement.Bounds.Height, "800 px owner height caps results at 400 px");
        ui.Size = new Size(420, 280);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(140f, popup.Placement.Bounds.Height, 0.5f, "shrinking the owner restores the 140 px cap");
        Assert.AreSame(field, search.Field, "resize preserves the caller-owned field node identity");
        Assert.IsTrue(field.IsFocused, "resize preserves editing focus");
        Assert.AreEqual("palette", field.Text, "resize preserves the query value");
        Assert.IsFalse(ui.Window.FramePending, "reduced motion snaps resize retargets to a steady frame");
        AppTheme.ReducesMotion = null;
    }

    [TestMethod]
    public void DockedResultsRapidCollapseAndReopenKeepsFieldAndQueryStable()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            string query = string.Empty;
            MaterialSearchBarNode search = null!;
            using UITest ui = UITest.Mount(
                () => Column(search = MaterialUI.DockedSearchBarWithGap(() => query, value => query = value, "Search", static _ => { },
                        () => Column(Enumerable.Range(1, 24).Select(index => Text($"Result {index}").MinHeight(32)).ToArray())))
                    .Theme(MaterialTheme.Light),
                new Size(420, 280));
            TextEditorNode field = search.Field;
            Assert.IsTrue(ui.Focus(field));
            ui.Type("keep me");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(140));
            Assert.IsTrue(ui.Press(Key.Escape));
            Assert.IsFalse(search.IsExpanded);
            search.Expand();
            Assert.IsTrue(search.IsExpanded);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
            Assert.IsTrue(field.IsFocused, "a rapid close/reopen does not replace or blur the field");
            Assert.AreSame(field, search.Field);
            Assert.AreEqual("keep me", field.Text);
            Assert.AreEqual("keep me", query);
            Assert.AreEqual(140f, ui.Window.Popups[^1].Placement.Bounds.Height, 0.5f,
                "the reopened results settle at the current 280 px screen-ratio cap");
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    private static T Descendant<T>(Node node) where T : Node
    {
        if (node is T match)
            return match;
        foreach (Node child in node.Children)
            if (TryDescendant(child, out T? found))
                return found!;
        throw new AssertFailedException($"No {typeof(T).Name} descendant found below {node.GetType().Name}.");
    }

    private static bool TryDescendant<T>(Node node, out T? found) where T : Node
    {
        if (node is T match)
        {
            found = match;
            return true;
        }
        foreach (Node child in node.Children)
            if (TryDescendant(child, out found))
                return true;
        found = null;
        return false;
    }

    [TestMethod]
    public void AStateDrivesTheSearchBarsExpansion()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            var state = new MaterialSearchBarState();
            var search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
                () => Text("Result"), state);
            using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 300));
            ui.RunUntilIdle();
            Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.CurrentValue, "the bar starts where its state does");
            Assert.IsFalse(search.IsExpanded);

            state.Expand();
            ui.RunAnimations();
            Assert.AreEqual(MaterialSearchBarValue.Expanded, state.TargetValue);
            Assert.AreEqual(MaterialSearchBarValue.Expanded, state.CurrentValue, "reduced motion settles at once");
            Assert.IsTrue(search.IsExpanded, "and the bar follows its state rather than its field's focus");
            Assert.AreEqual(1f, state.Progress, 0.01f);

            state.Toggle();
            ui.RunAnimations();
            Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.CurrentValue);
            Assert.IsFalse(search.IsExpanded);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SnapTo((MaterialSearchBarValue)7));
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void ADockedSearchBarKeepsItsFieldAndTableInOneContainer()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            var state = new MaterialSearchBarState();
            var bar = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
                () => Column(MaterialUI.TextButton("One", static () => { }), MaterialUI.TextButton("Two", static () => { })),
                state);
            using UITest ui = UITest.Mount(() => Column(bar).Padding(16).Theme(MaterialTheme.Light), new Size(900, 600));
            ui.RunUntilIdle();

            Rect collapsed = UITest.BoundsOf(bar);
            Assert.AreEqual(MaterialSearchBar.DockedHeight, collapsed.Height, 0.5f, "a collapsed docked bar is its field");
            Assert.IsLessThanOrEqualTo(720f, collapsed.Width, "SearchBarMaxWidth bounds it");
            Assert.IsGreaterThanOrEqualTo(360f, collapsed.Width, "and SearchBarMinWidth holds it open");

            state.Expand();
            ui.RunAnimations();
            Rect expanded = UITest.BoundsOf(bar);
            Rect table = UITest.BoundsOf(bar.Results);
            Assert.IsTrue(bar.IsExpanded, "the state expanded it");
            Assert.AreEqual(MaterialSearchBar.ResultsMinHeight, table.Height, 0.5f,
                "DockedExpandedTableMinHeight is the floor of the table");
            Assert.AreEqual(MaterialSearchBar.HeaderHeight + 1 + table.Height, expanded.Height, 0.5f,
                "the one container is the open header, the divider and the table");
            Assert.AreEqual(collapsed.Width, expanded.Width, 0.5f, "and it keeps its width as it opens");
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void KeyboardFocusReachesADockedSearchBarsTable()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            string? activated = null;
            var bar = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
                () => Column(
                    MaterialUI.TextButton("First", () => activated = "first"),
                    MaterialUI.TextButton("Second", () => activated = "second")));
            using UITest ui = UITest.Mount(() => Column(bar).Padding(16).Theme(MaterialTheme.Light), new Size(900, 600));
            ui.RunUntilIdle();
            Assert.IsTrue(ui.Focus(bar.Field));
            ui.RunAnimations();
            Assert.IsTrue(bar.IsExpanded, "focusing the field opens the bar");

            Assert.IsTrue(ui.Press(Key.ArrowDown));
            Assert.IsTrue(ui.Press(Key.Enter));
            Assert.AreEqual("first", activated, "the arrow keys reach the table and Enter activates the row");
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void ADockedSearchBarFadesAndGrowsOnTheReferencesTiming()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var bar = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
                () => Column(MaterialUI.TextButton("One", static () => { })), new MaterialSearchBarState());
            using UITest ui = UITest.Mount(() => Column(bar).Padding(16), new Size(900, 600));
            ui.RunUntilIdle();
            Assert.IsTrue(ui.Focus(bar.Field));

            // Source: SearchBar.kt, AnimationEnterDurationMillis = MotionTokens.DurationLong4 (600) with
            // AnimationDelayMillis = MotionTokens.DurationShort2 (100) and EasingEmphasizedDecelerate: nothing shows
            // inside the delay, part of it midway, all of it after.
            ui.AdvanceTime(TimeSpan.FromMilliseconds(50));
            Assert.AreEqual(MaterialSearchBar.DockedHeight, UITest.BoundsOf(bar).Height, 1f,
                "the table waits out the 100 ms delay");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
            float midway = UITest.BoundsOf(bar).Height;
            Assert.IsTrue(midway > MaterialSearchBar.DockedHeight, "it grows through the 600 ms tween");
            Assert.IsLessThan(MaterialSearchBar.DockedHeight + MaterialSearchBar.ResultsMinHeight + 1, midway,
                "and is not finished midway through it");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Assert.AreEqual(MaterialSearchBar.HeaderHeight + 1 + MaterialSearchBar.ResultsMinHeight,
                UITest.BoundsOf(bar).Height, 1f, "and it settles on the open header, the divider and the table");
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void ASearchBarLeadsWithItsGlyphSixteenPixelsIn()
    {
        // Source: SearchBar.kt, SearchBarIconOffsetX: the 24 dp glyph is centred in a 48 dp slot offset by 4, so its own
        // edge lands on the field's 16 dp content padding in either presentation.
        foreach (bool docked in new[] { true, false })
        {
            Node bar = docked
                ? MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
                    () => Column(Text("One")))
                : MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
                    () => Column(Text("One")));
            using UITest ui = UITest.Mount(() => Column(bar).Padding(16).Theme(MaterialTheme.Light), new Size(600, 400));
            ui.RunUntilIdle();

            Rect bounds = UITest.BoundsOf(bar);
            Rect? glyph = null;
            Collect(bar, node =>
            {
                Rect candidate = UITest.BoundsOf(node);
                if (Math.Abs(candidate.Width - 24) < 0.5f && Math.Abs(candidate.Height - 24) < 0.5f)
                    glyph ??= candidate;
            });
            Assert.IsNotNull(glyph, $"the {(docked ? "docked" : "dropdown")} bar draws a 24 dp leading glyph");
            Assert.AreEqual(bounds.X + 16, glyph!.Value.X, 0.5f,
                $"and its edge sits on the field's content padding ({(docked ? "docked" : "dropdown")})");
        }
    }

    /// <summary>Visits a node and everything under it.</summary>
    private static void Collect(Node node, Action<Node> visit)
    {
        foreach (Node child in node.Children)
        {
            visit(child);
            Collect(child, visit);
        }
    }

    [TestMethod]
    public void ASearchFieldsTextStartsFiftyTwoPixelsIn()
    {
        // Source: TextFieldImpl.kt, the padding beside a leading icon (16 - HorizontalIconPadding = 4) after the 48 dp icon.
        AppTheme.ReducesMotion = true;
        Node bar = MaterialUI.DockedSearchBarWithGap(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Column(bar).Padding(24).Theme(MaterialTheme.Light), new Size(600, 200));
        ui.RunUntilIdle();
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(bar);

        // The first column carrying the placeholder's ink after the glyph, which ends 40 dp in.
        int first = -1;
        for (int x = (int)bounds.X + 44; x < (int)bounds.X + 120 && first < 0; x++)
        for (int y = (int)bounds.Y + 8; y < (int)bounds.Y + 48; y++)
            if (shot[x, y].R < 150)
            {
                first = x;
                break;
            }

        Assert.IsTrue(first >= 0, "the placeholder is drawn");
        Assert.AreEqual(bounds.X + 52, first, 3f, $"the text starts 52 dp in, not a further 16 (first ink at {first})");
    }

    [TestMethod]
    public void NoSearchSurfaceCastsAShadow()
    {
        // Source: SearchBar.kt, SearchBarDefaults.ShadowElevation, Level0.
        AppTheme.ReducesMotion = true;
        foreach (bool docked in new[] { true, false })
        {
            Node bar = docked
                ? MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
                    () => Column(Text("One")))
                : MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
                    () => Column(Text("One")));
            using UITest ui = UITest.Mount(
                () => Column(bar).Padding(24).Background(MaterialColors.Surface).Theme(MaterialTheme.Light),
                new Size(600, 200));
            ui.RunUntilIdle();
            Image shot = ui.Capture();
            Rect bounds = UITest.BoundsOf(bar);
            var page = shot[4, 4];
            for (int offset = 1; offset <= 6; offset++)
                Assert.AreEqual(page, shot[(int)(bounds.X + (bounds.Width / 2)), (int)bounds.Bottom + offset],
                    $"the page shows untouched {offset} px below the {(docked ? "docked" : "dropdown")} bar");
        }
    }

    [TestMethod]
    public void TheSearchStateAlsoSnapsToAFractionLikeTheReference()
    {
        var state = new MaterialSearchBarState();
        state.SnapTo(0.75f);
        Assert.AreEqual(MaterialSearchBarValue.Expanded, state.TargetValue, "a fraction above half heads for expanded");
        state.SnapTo(0.25f);
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.TargetValue, "and one below half for collapsed");
        state.SnapTo(0f);
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.TargetValue);
        state.SnapTo(1f);
        Assert.AreEqual(MaterialSearchBarValue.Expanded, state.TargetValue);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SnapTo(float.NaN));
    }
    [TestMethod]
    public void TheMorphingSearchBarKeepsOneFieldForBothStates()
    {
        AppTheme.ReducesMotion = true;
        string query = string.Empty;
        var search = MaterialUI.SearchBar(() => query, value => query = value, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(16).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();

        Assert.AreSame(search, search.Field.Parent!.Parent, "closed, the field sits in the bar's own pill");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);

        search.Expand();
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.IsTrue(search.IsExpanded);
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length, "opening shows one surface over the page");
        Assert.AreNotSame(search, search.Field.Parent, "the same field node moves out of the bar into the grown surface");
        Assert.AreEqual(52f, search.Field.Bounds.X, 0.5f,
            "where it sits after the header's 48 dp slot and SearchBarIconOffsetX, as the full-screen search puts it");
        Assert.AreEqual(0f, search.Field.ContentPadding.Start, 0.01f, "and its text starts right there, 4 dp after the icon");
        Assert.IsTrue(search.Field.IsFocused, "and takes the focus, so typing goes on where it left off");
        Assert.AreEqual(1f, search.Progress, 0.001f, "it grows all the way to the window");
        Node surface = search.Field.Parent!.Parent!;
        Assert.AreEqual(ui.Host.Size.Width, surface.Bounds.Width, 1f,
            "the grown surface spans the window, and the field with it");

        ui.Type("ab");
        ui.RunUntilIdle();
        Assert.AreEqual("ab", query, "one editor means no keystroke is dropped crossing the two states");
        Assert.AreEqual("ab", search.Field.Text);

        search.Collapse();
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.IsFalse(search.IsExpanded);
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length, "closing takes the surface away again");
        Assert.AreSame(search, search.Field.Parent!.Parent, "and returns the field to the bar's pill");
        Assert.AreEqual("ab", search.Field.Text, "keeping what was typed");
        Assert.AreEqual("ab", query);
    }

    [TestMethod]
    public void EscapeClosesTheMorphingSearchBar()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(16).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();
        search.Expand();
        ui.RunAnimations();
        ui.RunUntilIdle();

        ui.Press(NamedKey.Escape);
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.IsFalse(search.IsExpanded, "Escape closes the search");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    [TestMethod]
    public void TheGrownSearchPaintsOverTheWindow()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();
        Image page = ui.Capture();

        search.Expand();
        ui.RunAnimations();
        ui.RunUntilIdle();
        Image open = ui.Capture();

        Assert.AreNotEqual(page[300, 200], open[300, 200],
            "the search view covers the page where it grew, rather than leaving it bare");
        Assert.AreEqual(open[300, 200], open[560, 380],
            "and it is one surface from edge to edge");

        // The field's placeholder is drawn in the header band: without a painted surface there is nothing but page behind it.
        int inked = 0;
        for (int y = 20; y < 100; y++)
        for (int x = 0; x < 600; x++)
            if (open[x, y].R < 150)
                inked++;
        Assert.IsTrue(inked > 100, $"the search's own field is drawn over the surface, found {inked} inked pixels");

        search.Collapse();
        ui.RunAnimations();
        ui.RunUntilIdle();
        Image closed = ui.Capture();
        Assert.AreEqual(page[300, 200], closed[300, 200], "closing puts the page back");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    [TestMethod]
    public void TheGrowthRunsToTheWindowOnItsOwnClock()
    {
        // Real motion: the growth is a delayed tween, so it has to be driven by elapsed time rather than by reduced motion.
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();

        search.Expand();
        Assert.AreEqual(0f, search.Progress, 0.01f, "it waits out the delay before it moves");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        float part = search.Progress;
        Assert.IsTrue(part is > 0f and < 1f, $"it is on its way, at {part}");

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        Assert.AreEqual(1f, search.Progress, 0.01f, "and arrives at the window");
        Assert.AreEqual(MaterialSearchBarValue.Expanded, search.State.CurrentValue);
    }

    [TestMethod]
    public void TheSurfaceGrowsWithTheProgressRatherThanStayingWhereItStarted()
    {
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();
        Image page = ui.Capture();

        search.Expand();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        ui.RunUntilIdle();
        float midway = search.Progress;
        Node surface = search.Field.Parent!.Parent!;
        float expected = 56 + ((400 - 56) * midway);
        Assert.IsTrue(midway is > 0.05f and < 0.99f, $"the growth is under way, at {midway}");
        Assert.AreEqual(expected, surface.Bounds.Height, 2f,
            "the surface is as tall as the growth says, so its own layout follows every frame of it");

        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        ui.RunUntilIdle();
        Image full = ui.Capture();
        Assert.AreEqual(600f, surface.Bounds.Width, 1f, "and finishes covering the window");
        Assert.AreEqual(400f, surface.Bounds.Height, 1f, "and finishes covering the window");
        Assert.AreEqual(full[300, 200], full[560, 380], "edge to edge");
        Assert.AreNotEqual(page[300, 200], full[300, 200], "over the page it replaced");
    }

    [TestMethod]
    public void TheSearchOpensAndClosesMoreThanOnce()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();

        for (int round = 1; round <= 3; round++)
        {
            search.Expand();
            ui.RunAnimations();
            ui.RunUntilIdle();
            Assert.AreEqual(1, ui.Host.OverlayRoots.Length, $"the search view is shown, round {round}");
            Assert.AreSame(search.Results, search.Field.Parent!.Parent!.Children[1],
                $"the field's header and the results share the surface, round {round}");

            search.Collapse();
            ui.RunAnimations();
            ui.RunUntilIdle();
            Assert.AreEqual(0, ui.Host.OverlayRoots.Length, $"the search view is gone, round {round}");
            Assert.AreSame(search, search.Field.Parent!.Parent, $"the field is back in the bar's pill, round {round}");
        }
    }

    [TestMethod]
    public void ClickingTheBarOpensAndClosesItRatherThanThrowing()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();

        for (int round = 1; round <= 2; round++)
        {
            ui.Click(search.Field);
            ui.RunAnimations();
            ui.RunUntilIdle();
            Assert.IsTrue(search.IsExpanded, $"a click opens the search, round {round}");
            Assert.AreEqual(1, ui.Host.OverlayRoots.Length);

            ui.Press(NamedKey.Escape);
            ui.RunAnimations();
            ui.RunUntilIdle();
            Assert.IsFalse(search.IsExpanded, $"Escape closes it, round {round}");
            Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
        }
    }

    [TestMethod]
    public void TheGrownSearchHasTheHeadersLeadingSlotAndItsInk()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();
        Image page = ui.Capture();

        search.Expand();
        ui.RunAnimations();
        ui.RunUntilIdle();
        Image open = ui.Capture();

        Assert.IsTrue(TryDescendant(search.Field.Parent!.Parent!, out Node? back, "material-search-back"),
            "the grown search carries the header's Back affordance, as the full-screen search does");
        Assert.IsNotNull(back);

        // The leading slot is drawn: ink to the left of where the field's text starts, in a band the collapsed bar has nothing in.
        int slotInk = 0;
        for (int y = 0; y < 72; y++)
        for (int x = 0; x < 48; x++)
            if (open[x, y].R < 150)
                slotInk++;
        Assert.IsTrue(slotInk > 40, $"the leading slot holds the search's icon, found {slotInk} inked pixels");
        Assert.AreNotEqual(page[10, 30], open[10, 30]);
    }

    private static bool TryDescendant(Node node, out Node? found, string testId)
    {
        if (node.TestIdentifier == testId)
        {
            found = node;
            return true;
        }

        foreach (Node child in node.Children)
            if (TryDescendant(child, out found, testId))
                return true;
        found = null;
        return false;
    }

    [TestMethod]
    public void EverySearchFieldIsTheSameComponent()
    {
        AppTheme.ReducesMotion = true;
        var morph = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        var docked = MaterialUI.DockedSearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        MaterialSearchBarNode gap = MaterialUI.DockedSearchBarWithGap(static () => string.Empty, static _ => { },
            "Search", static _ => { }, () => Column(Text("One")));
        MaterialTopSearchBarNode top = MaterialUI.TopSearchBar(static () => string.Empty, static _ => { },
            "Search", () => Column(Text("One")));
        using var ui = UITest.Mount(() => Column(top, morph, docked, gap).Gap(24).Padding(24).Theme(MaterialTheme.Light),
            new Size(600, 500));
        ui.RunUntilIdle();

        (string Name, TextEditorNode Field)[] fields =
        [
            ("SearchBar", morph.Field),
            ("DockedSearchBar", docked.Field),
            ("DockedSearchBarWithGap", gap.Field),
            ("TopSearchBar", top.Field),
        ];

        foreach ((string name, TextEditorNode field) in fields)
        {
            Assert.AreEqual(52f, field.Bounds.X, 0.5f, $"{name} starts its field after the same 48 dp slot and 4 dp offset");
            Assert.AreEqual(MaterialSearchBarDefaults.InputFieldHeight, field.Bounds.Height, 0.5f,
                $"{name} draws a {MaterialSearchBarDefaults.InputFieldHeight} dp field");
            Assert.AreEqual("Search", field.PlaceholderText, $"{name} shows the same placeholder");
            Assert.AreEqual(52f, field.Bounds.X, 0.5f, $"{name} starts its field after the same slot");
        }
    }

    [TestMethod]
    public void ThePlaceholderSitsCentredInItsField()
    {
        AppTheme.ReducesMotion = true;
        Node bar = MaterialUI.DockedSearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Column(bar).Padding(24).Theme(MaterialTheme.Light), new Size(600, 200));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        // Rows carrying ink between the bar's top and the field's height: their middle has to be the field's middle.
        int top = 24, field = 56, first = -1, last = -1;
        for (int y = top; y < top + field; y++)
        for (int x = 60; x < 200; x++)
            if (shot[x, y].R < 150)
            {
                if (first < 0)
                    first = y;
                last = y;
                break;
            }

        Assert.IsTrue(first >= 0 && last > first, "the placeholder is drawn inside the field");
        float middle = (first + last) / 2f;
        Assert.AreEqual(top + (field / 2f), middle, 3f,
            $"the placeholder's ink is centred in the field (ink {first}..{last}), not pushed to an edge");
    }

    [TestMethod]
    public void TheTopSearchBarIsAnAppBarThatOpensTheSearchView()
    {
        AppTheme.ReducesMotion = true;
        var top = MaterialUI.TopSearchBar(static () => string.Empty, static _ => { }, "Search",
            () => Column(Text("One")), navigation: MaterialUI.TextButton("Back", static () => { }));
        using var ui = UITest.Mount(() => Column(top, Text("Body")).Gap(16).Padding(16).Theme(MaterialTheme.Light),
            new Size(600, 320));
        ui.RunUntilIdle();

        Assert.AreEqual(MaterialSearchBarDefaults.InputFieldHeight, top.Field.Bounds.Height, 0.5f,
            "the field is a search pill in the row, not a table: the bar keeps its own height");
        Assert.AreEqual(52f, top.Field.Bounds.X, 0.5f, "with the same leading slot as every other search field");
        Assert.IsFalse(top.IsExpanded);

        ui.Click(top.Field);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.IsTrue(top.IsExpanded, "pressing the field opens the search view");
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length);

        ui.Press(NamedKey.Escape);
        ui.RunUntilIdle();
        Assert.IsFalse(top.IsExpanded, "and Escape closes it");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    [TestMethod]
    public void ClosingTheSearchGivesTheFieldItsOwnWidthBack()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();
        float width = search.Field.Bounds.Width;

        search.Expand();
        ui.RunAnimations();
        ui.RunUntilIdle();
        search.Collapse();
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.AreEqual(52f, search.Field.Bounds.X, 0.5f, "the field is back after the pill's leading slot");
        Assert.AreEqual(width, search.Field.Bounds.Width, 0.5f,
            "and back to its own width, rather than squeezed into the slot it sits after");
        Assert.IsTrue(TryDescendant(search, out Node? glyph, "material-search-glyph"), "the pill keeps its leading slot");
        Assert.IsTrue(glyph!.IsVisible, "and the search glyph is shown in it again once the bar is closed");

        Image shot = ui.Capture();
        int slotInk = 0;
        for (int y = 48; y < 104; y++)
        for (int x = 48; x < 96; x++)
            if (shot[x, y].R < 150)
                slotInk++;
        Assert.IsTrue(slotInk > 20, $"the glyph is drawn in the slot, found {slotInk} inked pixels");
    }
}

