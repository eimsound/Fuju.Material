using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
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

    [TestMethod]
    public void ASearchFieldsCaretIsPrimary()
    {
        AppTheme.ReducesMotion = true;
        MaterialDockedSearchBarNode bar = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using UITest ui = UITest.Mount(() => Column(bar).Padding(16).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();
        ui.Focus(bar.Field);
        ui.RunUntilIdle();
        // Source: SearchBar.kt, SearchBarDefaults.inputFieldColors: cursorColor FilledTextFieldTokens.CaretColor (primary).
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Assert.IsTrue(ui.Scene.Quads.ToArray().Any((Quad q) => Pixel.Of(q.Background) == primary && q.Bounds.Width <= 2.5f && q.Bounds.Height > 8),
            "the caret is drawn in primary");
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

    /// <summary>The expanded surface of the search that is showing: the layer's second child, over its backdrop.</summary>
    private static Node Surface(UITest ui) => ui.Host.OverlayRoots[^1].Children[1];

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

    // ---- What expands and collapses a bar (SearchBarDefaults.InputField) ----

    [TestMethod]
    public void KeyboardFocusLeavesABarCollapsedUntilDownOrTyping()
    {
        // Source: SearchBar.kt, SearchBarDefaults.InputField: focus expands in touch mode only; Down expands a collapsed
        // bar; so does text growing in a focused field.
        AppTheme.ReducesMotion = true;
        string query = string.Empty;
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(
            () => Column(
                    MaterialUI.FilledButton("Before search", static () => { }),
                    search = MaterialUI.DockedSearchBarWithGap(() => query, value => query = value, "Search",
                        static _ => { }, () => Text("Result")))
                .Theme(MaterialTheme.Light),
            new Size(420, 320));
        ui.RunUntilIdle();

        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.Button, "Before search").Node!));
        Assert.IsTrue(ui.Press(Key.Tab));
        ui.RunUntilIdle();
        Assert.AreEqual(TextInputPurpose.Search, search.Field.InputPurpose);
        Assert.IsTrue(search.Field.IsFocused, "Tab reaches the field");
        Assert.IsFalse(search.IsExpanded, "and focus by keyboard does not expand the bar");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);

        Assert.IsTrue(ui.Press(Key.ArrowDown));
        ui.RunUntilIdle();
        Assert.IsTrue(search.IsExpanded, "Down expands a collapsed bar");
        Assert.IsTrue(search.Field.IsFocused, "and the field, now in the expanded surface, has the focus");

        Assert.IsTrue(ui.Press(Key.Escape));
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded, "Escape collapses it");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
        Assert.IsTrue(search.Field.IsFocused, "leaving the focus on the collapsed field");

        ui.Type("p");
        ui.RunUntilIdle();
        Assert.IsTrue(search.IsExpanded, "typing expands it");
        ui.Type("al");
        ui.RunUntilIdle();
        Assert.AreEqual("pal", query, "and no keystroke is lost as the field moves");
    }

    [TestMethod]
    public void ASearchExpandsAfterTheNextCompositionCommitsWithoutMovingItsDraft()
    {
        AppTheme.ReducesMotion = true;
        var query = new Signal<string>("");
        var search = MaterialUI.SearchBar(() => query.Value, value => query.Value = value, "Library",
            static _ => { }, () => Text(() => query.Value));
        using UITest ui = UITest.Mount(() => Column(MaterialUI.TextButton("Start", static () => { }), search));

        ui.Focus(ui.FindAccessible(SemanticRole.Button, "Start").Node!);
        ui.Tab();
        ui.Window.Type("中");
        ui.Window.CompositionStart();
        ui.Window.CompositionUpdate("wen", 3, 0);
        ui.RunUntilIdle();
        Assert.IsTrue(search.Field.IsComposing);
        Assert.AreEqual("中wen", search.Field.Text);
        Assert.IsFalse(search.IsExpanded, "moving the field now would interrupt the next composition");

        ui.Window.Type("文");
        ui.Window.CompositionEnd();
        ui.RunUntilIdle();
        Assert.IsTrue(search.IsExpanded);
        Assert.AreEqual("中文", query.Value);
        Assert.AreEqual(query.Value, search.Field.Text);
        Assert.IsTrue(search.Field.IsFocused);
    }

    [TestMethod]
    public void FocusThatDidNotComeFromTheKeyboardExpandsABar()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
            () => Text("Result"));
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 320));
        ui.RunUntilIdle();
        Assert.IsTrue(ui.Focus(search.Field));
        ui.RunUntilIdle();
        Assert.IsTrue(search.IsExpanded, "the reference expands on focus in touch mode");
        Assert.IsTrue(search.Field.IsFocused);
    }

    [TestMethod]
    public void APressExpandsABarOnItsReleaseAndEscapeCollapsesItMoreThanOnce()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();

        // Source: SearchBar.kt, DetectClickFromInteractionSource: PressInteraction.Release, not the press.
        Point centre = UITest.CenterOf(search.Field);
        ui.Window.Down(centre);
        ui.RunUntilIdle();
        Assert.IsTrue(search.Field.IsFocused, "the press focuses the field");
        Assert.IsFalse(search.IsExpanded, "but the bar waits for the release");
        ui.Window.Up(centre);
        ui.RunUntilIdle();
        Assert.IsTrue(search.IsExpanded, "which expands it");
        ui.Press(NamedKey.Escape);
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded);

        for (int round = 1; round <= 2; round++)
        {
            ui.Click(search.Field);
            ui.RunAnimations();
            ui.RunUntilIdle();
            Assert.IsTrue(search.IsExpanded, $"a click expands the search, round {round}");
            Assert.AreEqual(1, ui.Host.OverlayRoots.Length);
            Assert.IsTrue(search.Field.IsFocused, "and its field is focused in the expanded surface");

            ui.Press(NamedKey.Escape);
            ui.RunAnimations();
            ui.RunUntilIdle();
            Assert.IsFalse(search.IsExpanded, $"Escape collapses it, round {round}");
            Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
            Assert.AreSame(search, search.Field.Parent!.Parent, $"the field is back in the bar, round {round}");
        }
    }

    [TestMethod]
    public void TheClearButtonOfACollapsedBarClearsWithoutExpandingIt()
    {
        // Source: SearchBar.kt, DetectClickFromInteractionSource: only the text field's own press expands the bar; a
        // trailing icon's click is not one.
        AppTheme.ReducesMotion = true;
        string query = "palette";
        var search = MaterialUI.DockedSearchBar(() => query, value => query = value, "Search", static _ => { },
            () => Text("Result"));
        using UITest ui = UITest.Mount(
            () => Column(MaterialUI.FilledButton("Before search", static () => { }), search).Padding(16)
                .Theme(MaterialTheme.Light),
            new Size(420, 320));
        ui.RunUntilIdle();
        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.Button, "Before search").Node!));
        Assert.IsTrue(ui.Press(Key.Tab));
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded);

        ui.Click(ui.FindAccessible(SemanticRole.Button, "Delete").Node!);
        ui.RunUntilIdle();
        Assert.AreEqual(string.Empty, query, "the clear button clears the query");
        Assert.IsFalse(search.IsExpanded, "and the bar stays collapsed");
    }

    [TestMethod]
    public void DownMovesFromTheFieldIntoTheResultsAndUpComesBack()
    {
        // Source: SearchBar.kt, SearchBarDefaults.InputField, onPreviewKeyEvent: focusManager.moveFocus(Down) when expanded.
        AppTheme.ReducesMotion = true;
        string? activated = null;
        string? submitted = null;
        Node first = null!, second = null!;
        var search = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", value => submitted = value,
            () => Column(
                first = MaterialUI.TextButton("First", () => activated = "first"),
                second = MaterialUI.TextButton("Second", () => activated = "second")));
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(900, 600));
        ui.RunUntilIdle();
        search.Expand();
        ui.RunUntilIdle();
        Assert.IsTrue(search.Field.IsFocused);

        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(first.IsFocused, "Down moves the focus to the first result");
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(second.IsFocused, "and on to the next");
        Assert.IsTrue(ui.Press(Key.ArrowUp));
        Assert.IsTrue(first.IsFocused);
        Assert.IsTrue(ui.Press(Key.ArrowUp));
        Assert.IsTrue(search.Field.IsFocused, "Up from the first result returns to the field");
        Assert.IsTrue(search.IsExpanded, "without collapsing the search");

        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("first", activated, "Enter on a result is that result's own click");
        Assert.IsNull(submitted);
    }

    [TestMethod]
    public void EnterSubmitsTheQueryAndLeavesTheExpansionToTheCaller()
    {
        // Source: SearchBar.kt, SearchBarDefaults.InputField: onKeyboardAction = { onSearch(text) }, and nothing more.
        AppTheme.ReducesMotion = true;
        string? submitted = null;
        var search = MaterialUI.DockedSearchBarWithGap(static () => "palette", static _ => { }, "Search",
            value => submitted = value, () => Text("Result"));
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 320));
        ui.RunUntilIdle();
        search.Expand();
        ui.RunUntilIdle();

        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("palette", submitted, "Enter hands the query over");
        Assert.IsTrue(search.IsExpanded, "and does not collapse the search by itself");
    }

    [TestMethod]
    public void TheFieldAnnouncesItsSuggestionsWhileExpanded()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
            () => Text("Result"));
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 320));
        ui.RunUntilIdle();
        Assert.IsTrue(string.IsNullOrEmpty(ui.FindAccessible(SemanticRole.SearchInput, "Search").StateDescription),
            "a collapsed bar has no state to describe");

        search.Expand();
        ui.RunUntilIdle();
        Assert.AreEqual("Suggestions below", ui.FindAccessible(SemanticRole.SearchInput, "Search").StateDescription,
            "expanded, the field says where its suggestions are");
    }

    [TestMethod]
    public void TheQueryBindingAndTheClearButtonReachTheCaller()
    {
        AppTheme.ReducesMotion = true;
        string query = string.Empty;
        int clears = 0;
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(() => Column(
                search = MaterialUI.DockedSearchBarWithGap(() => query, value =>
                {
                    query = value;
                    if (value.Length == 0) clears++;
                }, "Gallery search",
                    static _ => { }, () => Text("Search results")))
            .Padding(16)
            .Theme(MaterialTheme.Light), new Size(480, 320));
        ui.RunUntilIdle();

        Assert.IsNotNull(ui.FindAccessible(SemanticRole.SearchInput, "Gallery search"));
        search.Expand();
        ui.RunUntilIdle();
        ui.Type("palette");
        Assert.AreEqual("palette", query, "the query is bound outward as it changes");
        ui.Click(ui.FindAccessible(SemanticRole.Button, "Delete").Node!);
        Assert.AreEqual(string.Empty, search.Field.Text);
        Assert.AreEqual(string.Empty, query, "the clear button tells the query's owner");

        ui.Type("again");
        search.ClearQuery();
        Assert.AreEqual(string.Empty, query, "and so does ClearQuery");
        Assert.AreEqual(2, clears, "one change per clear action");
        Assert.AreEqual(string.Empty, search.Field.Text);

        search.Collapse();
        ui.RunUntilIdle();
        search.Enabled(false);
        search.Expand();
        Assert.IsFalse(search.IsExpanded, "a disabled search cannot be expanded");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.SearchInput, "Gallery search").IsDisabled);
    }

    // ---- The state (SearchBarState) ----

    [TestMethod]
    public void AStateDrivesTheSearchBarsExpansion()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSearchBarState();
        var search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
            () => Text("Result"), state);
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 300));
        ui.RunUntilIdle();
        Assert.AreSame(state, search.State);
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.CurrentValue, "the bar starts where its state does");
        Assert.IsFalse(search.IsExpanded);

        state.Expand();
        ui.RunAnimations();
        Assert.AreEqual(MaterialSearchBarValue.Expanded, state.TargetValue);
        Assert.AreEqual(MaterialSearchBarValue.Expanded, state.CurrentValue, "reduced motion settles at once");
        Assert.IsTrue(search.IsExpanded);
        Assert.AreEqual(1f, state.Progress, 0.01f);
        Assert.IsFalse(state.IsAnimating);

        state.Toggle();
        ui.RunAnimations();
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.CurrentValue);
        Assert.IsFalse(search.IsExpanded);
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SnapTo((MaterialSearchBarValue)7));
    }

    [TestMethod]
    public void TheSearchStateSnapsToAFractionAndRestsThere()
    {
        // Source: SearchBar.kt, SearchBarState.snapTo(fraction), currentValue (expanded past 0.02) and targetValue.
        var free = new MaterialSearchBarState();
        free.SnapTo(0.25f);
        Assert.AreEqual(0.25f, free.Progress, 0.0001f, "the progress is the fraction, not the nearer end");
        Assert.AreEqual(MaterialSearchBarValue.Expanded, free.CurrentValue, "past the 0.02 tolerance it is expanded");
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, free.TargetValue, "and its target is expanded only at 1");
        free.SnapTo(0.02f);
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, free.CurrentValue);
        free.SnapTo(1f);
        Assert.AreEqual(MaterialSearchBarValue.Expanded, free.TargetValue);

        var state = new MaterialSearchBarState();
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")), state);
        using var ui = UITest.Mount(() => Stack(search).Padding(48).AlignItems(Align.Start).Theme(MaterialTheme.Light),
            new Size(600, 400));
        ui.RunUntilIdle();
        Rect bar = UITest.BoundsOf(search);

        state.SnapTo(0.5f);
        ui.RunUntilIdle();
        Assert.IsFalse(state.IsAnimating, "a snap does not animate");
        Assert.AreEqual(0.5f, state.Progress, 0.0001f);
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length, "the expanded surface is shown, half way");
        Rect surface = UITest.BoundsOf(Surface(ui));
        Assert.AreEqual((bar.Height + 400) / 2, surface.Height, 1f,
            "its height is half way between the bar's and the window's");
        Assert.AreEqual((bar.Width + 600) / 2, surface.Width, 1f);
        Assert.AreEqual(bar.Y / 2, surface.Y, 1f);

        state.SnapTo(MaterialSearchBarValue.Collapsed);
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
        Assert.AreEqual(0f, state.Progress, 0.0001f);
    }

    [TestMethod]
    [DataRow(float.NaN)]
    [DataRow(float.NegativeInfinity)]
    [DataRow(float.PositiveInfinity)]
    public void ARejectedSnapLeavesTheSearchStateWhereItWas(float fraction)
    {
        // Ours: a non-finite fraction cannot describe a position for the search surface.
        var state = new MaterialSearchBarState();
        state.SnapTo(0.25f);

        var error = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SnapTo(fraction));

        Assert.AreEqual("fraction", error.ParamName);
        Assert.AreEqual(0.25f, state.Progress);
        Assert.AreEqual(MaterialSearchBarValue.Expanded, state.CurrentValue);
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.TargetValue);
        Assert.IsFalse(state.IsAnimating);
    }

    [TestMethod]
    public void ReusingAStateAfterItsBarLeavesDuringCollapseDoesNotResurrectTheOverlay()
    {
        AppTheme.ReducesMotion = false;
        var state = new MaterialSearchBarState();
        var showing = new Signal<bool>(true);
        using UITest ui = UITest.Mount(() => Column(
            Show(() => showing.Value, () => MaterialUI.SearchBar(
                new MaterialSearchInput(static () => "", static _ => { }), static () => Text("Result"), state))));
        state.SnapTo(MaterialSearchBarValue.Expanded);
        ui.RunUntilIdle();
        state.Collapse();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Assert.IsTrue(state.IsAnimating);
        showing.Value = false;
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
        showing.Value = true;
        ui.RunAnimations();
        Assert.AreEqual(MaterialSearchBarValue.Collapsed, state.CurrentValue);
        Assert.IsFalse(state.IsAnimating);
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    [TestMethod]
    public void ABarWhoseStateStartsExpandedShowsItsSurface()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSearchBarState(MaterialSearchBarValue.Expanded);
        var search = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
            () => Text("Result"), state);
        using UITest ui = UITest.Mount(() => Column(search).Padding(16).Theme(MaterialTheme.Light), new Size(420, 320));
        ui.RunUntilIdle();
        Assert.IsTrue(search.IsExpanded);
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length, "the expanded surface is up from the start");
        Assert.AreEqual(UITest.BoundsOf(search).X, UITest.BoundsOf(Surface(ui)).X, 0.5f, "where the bar stands");
    }

    [TestMethod]
    public void TheExpansionRunsOnASpringFromTheFirstFrame()
    {
        // Source: SearchBar.kt, rememberSearchBarState: spring specs, where the deprecated transitions waited 100 ms and
        // then ran a tween.
        AppTheme.ReducesMotion = false;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();

        search.Expand();
        Assert.IsTrue(search.State.IsAnimating);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        float early = search.Progress;
        Assert.IsTrue(early is > 0.02f and < 1f, $"it is already on its way inside the old delay, at {early}");
        Assert.AreEqual(MaterialSearchBarValue.Expanded, search.State.CurrentValue, "and past the tolerance it is expanded");

        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        Assert.AreEqual(1f, search.Progress, 0.001f, "and arrives at the window");
        Assert.IsFalse(search.State.IsAnimating);

        search.Collapse();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Assert.IsTrue(search.Progress is > 0f and < 1f, "the collapse is a spring too");
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length, "the surface stays until it has collapsed");
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
        Assert.IsTrue(search.Field.IsFocused, "the collapsed field keeps the focus the search held");
    }

    // ---- ExpandedFullScreenSearchBar ----

    [TestMethod]
    public void TheFullScreenSearchKeepsOneFieldForBothStates()
    {
        AppTheme.ReducesMotion = true;
        string query = string.Empty;
        var search = MaterialUI.SearchBar(() => query, value => query = value, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(16).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();

        Assert.AreSame(search, search.Field.Parent!.Parent, "collapsed, the field sits in the bar");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);

        search.Expand();
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.IsTrue(search.IsExpanded);
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length, "expanding shows one surface over the page");
        Assert.AreSame(ui.Host.OverlayRoots[0], search.Field.Parent!.Parent,
            "the same field node moves out of the bar into the expanded surface's field row");
        Assert.AreEqual(52f, search.Field.Bounds.X, 0.5f, "where it sits after the 48 dp slot and SearchBarIconOffsetX");
        Assert.AreEqual(0f, search.Field.ContentPadding.Start, 0.01f, "and its text starts right there, 4 dp after the icon");
        Assert.IsTrue(search.Field.IsFocused, "and takes the focus, so typing goes on where it left off");
        Assert.AreEqual(1f, search.Progress, 0.001f, "it grows all the way to the window");

        // Source: SearchBar.kt, FullScreenSearchBarLayout: the field keeps its height and gains SearchBarVerticalPadding.
        Rect row = UITest.BoundsOf(search.Field.Parent!);
        Assert.AreEqual(new Rect(0, 8, 600, 56), row, "the field row spans the window, 8 dp down");
        Assert.AreEqual(new Rect(0, 0, 600, 400), UITest.BoundsOf(Surface(ui)), "on a surface that covers the window");
        Assert.AreEqual(MaterialSearchBarDefaults.HeaderHeight + 1, UITest.BoundsOf(search.Results).Y, 0.5f,
            "and the results start under the 72 dp row and its divider");
        Assert.AreEqual(400f, UITest.BoundsOf(search.Results).Bottom, 0.5f, "filling the rest");

        ui.Type("ab");
        ui.RunUntilIdle();
        Assert.AreEqual("ab", query, "one editor means no keystroke is dropped crossing the two states");

        search.Collapse();
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.IsFalse(search.IsExpanded);
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length, "collapsing takes the surface away again");
        Assert.AreSame(search, search.Field.Parent!.Parent, "and returns the field to the bar");
        Assert.AreEqual("ab", search.Field.Text, "keeping what was typed");
    }

    [TestMethod]
    public void AFullScreenSearchDimsNothingAndDrawsADividerUnderItsField()
    {
        // Source: SearchBar.kt, ExpandedFullScreenSearchBar: no scrim anywhere, and HorizontalDivider(colors.dividerColor)
        // above the content.
        var state = new MaterialSearchBarState();
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")), state);
        using var ui = UITest.Mount(
            () => Stack(search).Padding(48).AlignItems(Align.Start).Background(MaterialColors.Surface)
                .Theme(MaterialTheme.Light),
            new Size(600, 400));
        ui.RunUntilIdle();
        Image page = ui.Capture();

        state.SnapTo(0.5f);
        ui.RunUntilIdle();
        Image half = ui.Capture();
        Rect surface = UITest.BoundsOf(Surface(ui));
        Assert.IsTrue(surface.Right < 590 && surface.Bottom < 390, "half way, the surface has not reached the far corner");
        Assert.AreEqual(page[595, 395], half[595, 395], "and the page beside it is not dimmed");
        Assert.AreEqual(page[595, 5], half[595, 5]);

        state.SnapTo(1f);
        ui.RunUntilIdle();
        Image open = ui.Capture();
        Node divider = ui.FindByTestId("material-search-divider");
        Assert.AreEqual(new Rect(0, MaterialSearchBarDefaults.HeaderHeight, 600, 1), UITest.BoundsOf(divider),
            "the divider is a 1 dp line under the 72 dp field row");
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Outline)),
            open[300, (int)MaterialSearchBarDefaults.HeaderHeight]), "in the outline colour");
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh)),
            open[595, 395]), "and the surface, in its container colour, now covers the far corner");
    }

    [TestMethod]
    public void TheFullScreenSurfaceGrowsWithTheProgress()
    {
        AppTheme.ReducesMotion = false;
        var search = MaterialUI.SearchBar(static () => string.Empty, static _ => { }, "Search", static _ => { },
            () => Column(Text("One")));
        using var ui = UITest.Mount(() => Stack(search).Padding(48).Theme(MaterialTheme.Light), new Size(600, 400));
        ui.RunUntilIdle();
        Image page = ui.Capture();
        float barHeight = UITest.BoundsOf(search).Height;

        search.Expand();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
        float midway = search.Progress;
        Node surface = Surface(ui);
        Assert.IsTrue(midway is > 0.05f and < 0.99f, $"the growth is under way, at {midway}");
        Assert.AreEqual(barHeight + ((400 - barHeight) * midway), surface.Bounds.Height, 2f,
            "the surface is as tall as the growth says, so its layout follows every frame of it");

        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        Image full = ui.Capture();
        Assert.AreEqual(600f, surface.Bounds.Width, 1f, "and finishes covering the window");
        Assert.AreEqual(400f, surface.Bounds.Height, 1f);
        Assert.AreEqual(full[300, 200], full[560, 380], "edge to edge");
        Assert.AreNotEqual(page[300, 200], full[300, 200], "over the page it replaced");
    }

    [TestMethod]
    public void TheExpandedSearchLeadsWithBackAndTheCollapsedBarWithItsGlyphAgain()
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
        Assert.IsTrue(TryDescendant(search.Field.Parent!, out Node? back, "material-search-back"),
            "the expanded search carries a Back button in its leading slot");
        ui.Click(back!);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded, "which collapses it");

        Assert.AreEqual(52f, search.Field.Bounds.X, 0.5f, "the field is back after the bar's leading slot");
        Assert.AreEqual(width, search.Field.Bounds.Width, 0.5f, "and back to its own width");
        Assert.IsTrue(TryDescendant(search, out Node? glyph, "material-search-glyph"), "the bar keeps its leading slot");
        Assert.IsTrue(glyph!.IsVisible);

        // Source: SearchBar.kt, SearchBarDefaults.inputFieldColors: SearchBarTokens.LeadingIconColor is OnSurface.
        Image shot = ui.Capture();
        Pixel ink = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSurface));
        Pixel darkest = shot[48, 48];
        for (int y = 48; y < 104; y++)
        for (int x = 48; x < 100; x++)
            if (shot[x, y].R < darkest.R)
                darkest = shot[x, y];
        Assert.IsLessThanOrEqualTo(12, Pixel.Distance(ink, darkest), "the glyph is drawn in the slot, in OnSurface");
    }

    [TestMethod]
    public void EverySearchBarIsTheSameCollapsedComponent()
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
        using var ui = UITest.Mount(
            () => Column(top, morph, docked, gap).Gap(24).Padding(24).AlignItems(Align.Start).Theme(MaterialTheme.Light),
            new Size(600, 500));
        ui.RunUntilIdle();

        (string Name, Node Bar, TextEditorNode Field)[] bars =
        [
            ("SearchBar", morph, morph.Field),
            ("DockedSearchBar", docked, docked.Field),
            ("DockedSearchBarWithGap", gap, gap.Field),
        ];

        foreach ((string name, Node bar, TextEditorNode field) in bars)
        {
            // Source: SearchBar.kt, SearchBarDefaults.InputField: sizeIn(minWidth = SearchBarMinWidth, ...,
            // minHeight = InputFieldHeight).
            Assert.AreEqual(new Size(MaterialSearchBarDefaults.MinWidth, MaterialSearchBarDefaults.InputFieldHeight),
                UITest.BoundsOf(bar).Size, $"{name}, sized by nobody, is 360 by 56");
            Assert.AreEqual(52f, field.Bounds.X, 0.5f, $"{name} starts its field after the same 48 dp slot and 4 dp offset");
            Assert.AreEqual("Search", field.PlaceholderText, $"{name} shows the same placeholder");
        }

        Assert.AreEqual(52f, top.Field.Bounds.X, 0.5f, "the app bar's search is the same bar");
        Assert.AreEqual(MaterialSearchBarDefaults.InputFieldHeight, top.Field.Bounds.Height, 0.5f);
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
        for (int x = 80; x < 200; x++)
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
    public void OnlyTheSearchInThePinnedAppBarFollowsTheContentUnderIt()
    {
        var behavior = MaterialAppBarScrollBehavior.Pinned();
        var scroll = behavior.Bind(ScrollView(Stack().Height(900)));
        var inline = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Page",
            static _ => { }, static () => Text("Result"));
        var search = MaterialUI.SearchBar(static () => "", static _ => { }, "Library",
            static _ => { }, static () => Text("Result"));
        using UITest ui = UITest.Mount(() => Column(
                MaterialUI.SearchAppBar(search, scrollBehavior: behavior), inline, scroll.Grow())
            .AlignItems(Align.Stretch).Theme(MaterialTheme.Light), new Size(480, 400));

        Node pill = search.Field.Parent!;
        Rect home = UITest.BoundsOf(pill);
        ui.Scroll(scroll, 0, 24);
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest), pill.ResolvedColors.Background);
        Assert.AreEqual(home, UITest.BoundsOf(pill));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh), inline.Positional.ResolvedColors.Background);
        ui.Scroll(scroll, 0, -24);
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh), pill.ResolvedColors.Background);
    }

    [TestMethod]
    public void AnExpandedSearchKeepsItsFieldAndSuggestionsClearOfTheWindowInsets()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(static () => "", static _ => { }, "Library", static _ => { },
            () => Column(Enumerable.Range(1, 14).Select(i => MaterialUI.TextButton($"Item {i}", static () => { })).ToArray()));
        using UITest ui = UITest.Mount(() => Column(search).Direction(LayoutDirection.RightToLeft),
            new Size(480, 420));
        ui.Window.SetSafeAreaInsets(new Edges(34, 28, 12, 18));
        ui.RunUntilIdle();
        search.Expand();
        ui.RunUntilIdle();
        Assert.AreEqual(new Rect(34, 36, 434, 56), UITest.BoundsOf(search.Field.Parent!));
        Assert.AreEqual(new Rect(0, 0, 480, 420), UITest.BoundsOf(Surface(ui)), "the background still fills the window");
        Assert.AreEqual(402f, UITest.BoundsOf(search.Results).Bottom);

        ui.Window.SetKeyboardInsets(new Edges(0, 0, 0, 190));
        ui.RunUntilIdle();
        Assert.AreEqual(230f, UITest.BoundsOf(search.Results).Bottom);
        for (int i = 0; i < 8; i++)
            ui.Press(Key.ArrowDown);
        ui.RunAnimations();
        Rect focused = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Item 8").Node!);
        Assert.IsTrue(focused.Bottom <= 230 && focused.Y >= UITest.BoundsOf(search.Results).Y);
        ui.Window.SetKeyboardInsets(default);
        ui.RunUntilIdle();
        Assert.AreEqual(402f, UITest.BoundsOf(search.Results).Bottom);
    }

    [TestMethod]
    public void OnlyTheExpandedFieldLeavesSpaceForSystemWindowButtons()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.SearchBar(new MaterialSearchInput(static () => "", static _ => { }),
            () => Text("Match"), expansion: MaterialFullScreenSearch.Expansion.Contained);
        var size = new Size(600, 440);
        using var ui = UITest.Mount(new Window("Library", size, () => Column(search))
        {
            TitleBar = TitleBarStyle.Custom,
        });
        ui.Window.SystemTitleBarControls = new Rect(8, 6, 70, 16);
        ui.Window.Events.OnResize(size, 1);
        ui.Window.SetSafeAreaInsets(new Edges(10, 0, 6, 0));
        ui.RunUntilIdle();
        search.Expand();
        ui.RunUntilIdle();

        Rect header = UITest.BoundsOf(search.Field.Parent!);
        Assert.AreEqual(86f, header.X, "keep the contained margin beyond the system buttons");
        Assert.AreEqual(586f, header.Right);
        Assert.AreEqual(10f, UITest.BoundsOf(search.Results).X, "the list below can use the extra width");

        ui.Host.AppWindow.Direction = LayoutDirection.RightToLeft;
        ui.RunUntilIdle();
        Assert.AreEqual(header, UITest.BoundsOf(search.Field.Parent!), "the buttons stay physically on the left");
        ui.Window.SystemTitleBarControls = default;
        ui.Window.Events.OnStateChanged(WindowState.FullScreen);
        ui.RunUntilIdle();
        Assert.AreEqual(18f, UITest.BoundsOf(search.Field.Parent!).X);
        Assert.AreEqual(586f, UITest.BoundsOf(search.Field.Parent!).Right);
    }

    [TestMethod]
    public void AContainedAppBarKeepsItsEditorAndSubmitsToTheOwnerOfItsState()
    {
        var query = new Signal<string>("Book");
        var state = new MaterialSearchBarState();
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        var submit = new List<string>();
        var scroll = behavior.Bind(ScrollView(Stack().Height(800)));
        var top = MaterialUI.TopSearchBar(
            new MaterialSearchInput(() => query.Value, value => query.Value = value, "Library", submit.Add),
            () => Text(() => query.Value), state: state, scrollBehavior: behavior,
            expansion: MaterialFullScreenSearch.Expansion.Contained);
        using UITest ui = UITest.Mount(() => Column(top, scroll.Grow()).AlignItems(Align.Stretch),
            new Size(600, 420));
        ui.Scroll(scroll, 0, 18);
        Assert.AreEqual(46f, UITest.BoundsOf(top).Height);
        ui.Scroll(scroll, 0, -18);
        TextEditorNode field = top.Field;
        Rect anchor = UITest.BoundsOf(field.Parent!);
        field.Select(1, 3);
        state.SnapTo(0.5f);
        ui.RunUntilIdle();
        Rect row = UITest.BoundsOf(field.Parent!);
        Assert.AreEqual(new Rect(0, 0, 600, 420), UITest.BoundsOf(Surface(ui)));
        Assert.AreEqual((anchor.Width + 584) / 2, row.Width, 1f);
        Assert.AreEqual((anchor.Y + 4) / 2, row.Y, 1f);
        state.Expand();
        ui.RunAnimations();
        Assert.AreEqual(new Rect(8, 4, 584, 56), UITest.BoundsOf(field.Parent!));
        Assert.AreEqual(68f, UITest.BoundsOf(top.Results).Y, "a contained search omits the divider");
        Assert.IsTrue(field.IsFocused);
        ui.Type("ac");
        ui.Press(Key.Enter);
        CollectionAssert.AreEqual(new[] { "Back" }, submit);
        Assert.IsTrue(top.IsExpanded, "the owner decides when to collapse");
        state.Collapse();
        ui.RunAnimations();
        Assert.AreEqual(anchor, UITest.BoundsOf(field.Parent!));
        Assert.IsTrue(field.IsFocused);
        Assert.AreEqual("Back", field.Text);
    }

    [TestMethod]
    public void SearchSlotsKeepTheirActionsAndLogicalOrderAsTheEditorMoves()
    {
        AppTheme.ReducesMotion = true;
        int filters = 0, pins = 0;
        var hint = new Signal<string>("Title");
        var query = new Signal<string>("");
        var state = new MaterialSearchBarState();
        Node start = MaterialUI.IconButton("Filter", Glyphs.Search, () => filters++);
        Node end = MaterialUI.IconButton("Pin", Glyphs.Checkmark, () => pins++);
        var input = new MaterialSearchInput(() => query.Value, value => query.Value = value, "Library")
        {
            LeadingIcon = start,
            ExpandedLeadingIcon = MaterialUI.IconButton("Return", Glyphs.Back, state.Collapse),
            Prefix = Text("in:").TestId("prefix"),
            Suffix = Text("books").TestId("suffix"),
            TrailingIcon = end,
            Placeholder = () => hint.Value,
        };
        var search = MaterialUI.SearchBar(input, () => Text(() => query.Value), state,
            MaterialFullScreenSearch.Expansion.Contained);
        using UITest ui = UITest.Mount(() => Column(search).Padding(20).Direction(LayoutDirection.RightToLeft),
            new Size(480, 360));

        ui.Click(start);
        ui.Click(end);
        Assert.AreEqual(1, filters);
        Assert.AreEqual(1, pins);
        Assert.IsFalse(search.IsExpanded, "neither icon opens the search");
        CheckOrder();
        ui.Click(search.Field);
        ui.RunUntilIdle();
        Assert.IsTrue(search.IsExpanded);
        hint.Value = "Author";
        ui.RunUntilIdle();
        Assert.AreEqual("Author", search.Field.PlaceholderText);
        CheckOrder();
        ui.Type("s");
        ui.Click(end);
        Assert.AreEqual(2, pins);
        Assert.AreEqual("s", query.Value);
        Assert.IsTrue(search.IsExpanded);
        ui.Click(ui.FindAccessible(SemanticRole.Button, "Return").Node!);
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded);
        CheckOrder();
        ui.Click(end);
        Assert.AreEqual(3, pins);

        void CheckOrder()
        {
            Rect row = UITest.BoundsOf(search.Field.Parent!);
            Rect field = UITest.BoundsOf(search.Field);
            Rect prefix = UITest.BoundsOf(ui.FindByTestId("prefix"));
            Rect suffix = UITest.BoundsOf(ui.FindByTestId("suffix"));
            Assert.AreEqual(row.X + 4, UITest.BoundsOf(end).X, 0.5f);
            Assert.IsTrue(UITest.BoundsOf(end).Right <= suffix.X && suffix.Right < field.X);
            Assert.IsTrue(field.Right < prefix.X && prefix.Right <= row.Right - 52);
        }
    }

    [TestMethod]
    public void SuggestionsTrackEditsOnlyWhileOpenAndSkipHiddenRowsOnDown()
    {
        AppTheme.ReducesMotion = true;
        int built = 0;
        string query = "";
        var search = MaterialUI.DockedSearchBar(
            new MaterialSearchInput(() => query, value => query = value), () =>
            {
                built++;
                return Column(
                    MaterialUI.TextButton("Hidden", static () => { }).Visible(false),
                    MaterialUI.TextButton("Unavailable", static () => { }).Enabled(false),
                    MaterialUI.TextButton("Find " + query, static () => { }).TestId("find"));
            });
        using UITest ui = UITest.Mount(() => Column(search), new Size(420, 400));
        Assert.AreEqual(0, built);
        search.Expand();
        ui.RunUntilIdle();
        Assert.AreEqual(1, built);
        ui.Type("x");
        ui.Expect("find").ContainsText("Find x");
        Assert.AreEqual(2, built);
        ui.Press(Key.ArrowDown);
        Assert.IsTrue(ui.FindByTestId("find").IsFocused);
        ui.Press(Key.Escape);
        search.ClearQuery();
        ui.RunUntilIdle();
        Assert.AreEqual(2, built, "closed suggestions no longer subscribe to edits");
        search.Expand();
        ui.RunUntilIdle();
        Assert.AreEqual(3, built);
        ui.Expect("find").ContainsText("Find ");
    }

    [TestMethod]
    public void TheTopSearchBarIsAnAppBarWhoseBarGrowsOverTheWindow()
    {
        AppTheme.ReducesMotion = true;
        string query = string.Empty;
        var top = MaterialUI.TopSearchBar(() => query, value => query = value, "Search",
            () => Column(Text("One")), navigation: MaterialUI.TextButton("Back", static () => { }));
        using var ui = UITest.Mount(() => Column(top, Text("Body")).Gap(16).Padding(16).Theme(MaterialTheme.Light),
            new Size(600, 320));
        ui.RunUntilIdle();

        Assert.AreEqual(MaterialSearchBarDefaults.InputFieldHeight, top.Field.Bounds.Height, 0.5f,
            "the field is a search bar in the row: the app bar keeps its own height");
        Assert.IsFalse(top.IsExpanded);
        TextEditorNode field = top.Field;

        ui.Click(top.Field);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.IsTrue(top.IsExpanded, "pressing the bar expands it");
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length);
        Assert.AreEqual(new Rect(0, 0, 600, 320), UITest.BoundsOf(Surface(ui)), "over the whole window");
        Assert.AreSame(field, top.Field, "with the same field");
        Assert.IsTrue(field.IsFocused);
        ui.Type("x");
        Assert.AreEqual("x", query);

        ui.Press(NamedKey.Escape);
        ui.RunUntilIdle();
        Assert.IsFalse(top.IsExpanded, "and Escape collapses it");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    // ---- ExpandedDockedSearchBar ----

    [TestMethod]
    public void ADockedSearchExpandsOverThePageWhereItsBarStands()
    {
        // Source: SearchBar.kt, ExpandedDockedSearchBar and DockedSearchBarLayoutImpl.
        AppTheme.ReducesMotion = true;
        Node below = null!;
        var bar = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(MaterialUI.TextButton("One", static () => { }), MaterialUI.TextButton("Two", static () => { })));
        using UITest ui = UITest.Mount(
            () => Column(bar, below = Text("Below")).Padding(16).AlignItems(Align.Start).Theme(MaterialTheme.Light),
            new Size(900, 600));
        ui.RunUntilIdle();

        Rect collapsed = UITest.BoundsOf(bar);
        Rect page = UITest.BoundsOf(below);
        Assert.AreEqual(MaterialSearchBar.DockedHeight, collapsed.Height, 0.5f, "a collapsed docked bar is its field");
        Assert.AreEqual(MaterialSearchBarDefaults.MinWidth, collapsed.Width, 0.5f);

        bar.Expand();
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.IsTrue(bar.IsExpanded);
        Assert.AreEqual(collapsed, UITest.BoundsOf(bar), "the bar in the page stays as it was");
        Assert.AreEqual(page, UITest.BoundsOf(below), "and so does the page under it");

        Rect surface = UITest.BoundsOf(Surface(ui));
        Assert.AreEqual(collapsed.Origin, surface.Origin, "the expanded surface stands at the bar's top left corner");
        Assert.AreEqual(collapsed.Width, surface.Width, 0.5f, "with the bar's width");
        Assert.AreEqual(MaterialSearchBar.ResultsMinHeight, surface.Height, 0.5f,
            "DockedExpandedTableMinHeight is the least the whole surface is, field included");
        Assert.AreEqual(new Rect(collapsed.X, collapsed.Y, collapsed.Width, 56), UITest.BoundsOf(bar.Field.Parent!),
            "its field row keeps the bar's 56 dp, not the full-screen search's 72");
        Assert.AreEqual(new Rect(collapsed.X, collapsed.Bottom, collapsed.Width, 1), UITest.BoundsOf(bar.Divider),
            "the divider is directly under it");
        Assert.AreEqual(collapsed.Bottom + 1, UITest.BoundsOf(bar.Results).Y, 0.5f, "and the results under that");

        ui.Window.Click(new Point(880, 580));
        ui.RunUntilIdle();
        Assert.IsFalse(bar.IsExpanded, "a press outside the surface collapses it");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    [TestMethod]
    public void ADockedSearchTakesAtMostTwoThirdsOfTheWindowFieldIncluded()
    {
        AppTheme.ReducesMotion = true;
        var bar = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(Enumerable.Range(1, 40).Select(index => Text($"Result {index}").MinHeight(36)).ToArray()));
        using UITest ui = UITest.Mount(() => Column(bar).Padding(16).Theme(MaterialTheme.Light), new Size(900, 600));
        ui.RunUntilIdle();
        bar.Expand();
        ui.RunUntilIdle();
        Assert.AreEqual(400f, UITest.BoundsOf(Surface(ui)).Height, 0.5f,
            "DockedExpandedTableMaxHeightScreenRatio bounds the surface, not the results alone");
        Assert.AreEqual(400f - 56 - 1, UITest.BoundsOf(bar.Results).Height, 0.5f);

        ui.Size = new Size(900, 300);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.RunUntilIdle();
        Assert.AreEqual(200f, UITest.BoundsOf(Surface(ui)).Height, 0.5f, "and follows the window when it is resized");
        Assert.IsTrue(bar.Field.IsFocused, "without disturbing the field");
    }

    [TestMethod]
    public void ADockedSearchGrowsFromItsBarOnItsSpring()
    {
        AppTheme.ReducesMotion = false;
        var bar = MaterialUI.DockedSearchBar(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(MaterialUI.TextButton("One", static () => { })), new MaterialSearchBarState());
        using UITest ui = UITest.Mount(() => Column(bar).Padding(16), new Size(900, 600));
        ui.RunUntilIdle();
        bar.Expand();

        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        float midway = UITest.BoundsOf(Surface(ui)).Height;
        Assert.IsTrue(midway > MaterialSearchBar.DockedHeight && midway < MaterialSearchBar.ResultsMinHeight,
            $"the surface's height limit grows with the progress, at {midway}");
        Assert.AreEqual(MaterialSearchBar.DockedHeight, UITest.BoundsOf(bar).Height, 0.5f, "while the bar stays 56 dp");
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSearchBar.ResultsMinHeight, UITest.BoundsOf(Surface(ui)).Height, 1f,
            "and it settles on the surface's minimum height");
    }

    // ---- ExpandedDockedSearchBarWithGap ----

    [TestMethod]
    public void ADropdownSearchOpensUnderItsBarOverAScrim()
    {
        // Source: SearchBar.kt, ExpandedDockedSearchBarWithGap, ExpandedDockedSearchBarImpl and DockedSearchBarLayout.
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(Enumerable.Range(1, 30).Select(index => Text($"Result {index}").MinHeight(36)).ToArray()));
        using UITest ui = UITest.Mount(
            () => Column(search).Padding(16).AlignItems(Align.Start).Background(MaterialColors.Surface)
                .Theme(MaterialTheme.Light),
            new Size(600, 400));
        ui.RunUntilIdle();
        Rect bar = UITest.BoundsOf(search);
        Image page = ui.Capture();

        search.Expand();
        ui.RunUntilIdle();
        Image open = ui.Capture();
        Assert.AreEqual(bar, UITest.BoundsOf(search), "the bar stays where it is");
        Assert.AreEqual(bar, UITest.BoundsOf(search.Field.Parent!), "and the field row stands exactly over it");

        Rect dropdown = UITest.BoundsOf(search.Results);
        Assert.AreEqual(bar.X, dropdown.X, 0.5f);
        Assert.AreEqual(bar.Width, dropdown.Width, 0.5f, "the dropdown is as wide as the bar");
        Assert.AreEqual(bar.Bottom + MaterialSearchBarDefaults.DropdownGap, dropdown.Y, 0.5f, "2 dp under it");
        Assert.AreEqual(bar.Y + 200, dropdown.Bottom, 0.5f,
            "and bar, gap and dropdown together take half the window (DockedExpandedWithGapTableMaxHeightScreenRatio)");

        // The scrim: ScrimTokens.ContainerColor at ContainerOpacity (0.32) over the page, everywhere but the search.
        Pixel scrim = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Scrim));
        Pixel before = page[590, 390];
        var expected = new Pixel(
            (byte)MathF.Round(before.R + ((scrim.R - before.R) * 0.32f)),
            (byte)MathF.Round(before.G + ((scrim.G - before.G) * 0.32f)),
            (byte)MathF.Round(before.B + ((scrim.B - before.B) * 0.32f)), 255);
        Assert.IsLessThanOrEqualTo(3, Pixel.Distance(expected, open[590, 390]), "the page is dimmed by the 32% scrim");
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(
            Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh)),
            open[(int)dropdown.X + 4, (int)dropdown.Y + 40]), "the dropdown is the container colour");

        ui.Window.Click(new Point(590, 390));
        ui.RunUntilIdle();
        Assert.IsFalse(search.IsExpanded, "a click on the scrim collapses the search");
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
        Assert.AreEqual(page[590, 390], ui.Capture()[590, 390], "and the scrim goes with it");
    }

    [TestMethod]
    public void ADropdownIsAsTallAsItsContentAndFollowsARightToLeftBar()
    {
        AppTheme.ReducesMotion = true;
        bool activated = false;
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(
            () => Column(search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search",
                    static _ => { }, () => MaterialUI.FilledButton("Open result", () => activated = true)))
                .Width(300)
                .Direction(LayoutDirection.RightToLeft)
                .Padding(12)
                .Theme(MaterialTheme.Light),
            new Size(340, 420));
        ui.RunUntilIdle();
        Rect bar = UITest.BoundsOf(search);

        search.Expand();
        ui.RunUntilIdle();
        Assert.IsTrue(search.Field.IsRightToLeft, "the expanded surface takes the bar's direction");
        Assert.AreEqual(bar, UITest.BoundsOf(search.Field.Parent!), "and stands over the bar, which is on the right");
        Rect dropdown = UITest.BoundsOf(search.Results);
        Assert.AreEqual(bar.X, dropdown.X, 0.5f);
        Assert.AreEqual(bar.Width, dropdown.Width, 0.5f);
        Assert.IsTrue(dropdown.Height is > 40 and < 120, $"a short dropdown is as tall as its content ({dropdown.Height})");

        ui.Click(ui.FindAccessible(SemanticRole.Button, "Open result").Node!);
        Assert.IsTrue(activated);
        Assert.IsTrue(search.IsExpanded, "activating a caller's result does not collapse the search by itself");
    }

    [TestMethod]
    public void TheDropdownMovesOnlyAsFarAsNeededToKeepTheResultsAboveTheKeyboard()
    {
        AppTheme.ReducesMotion = true;
        var search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Titles", static _ => { },
            static () => Stack().Height(70));
        using UITest ui = UITest.Mount(() => Column(Stack().Height(180), search), new Size(480, 480));
        search.Expand();
        ui.RunUntilIdle();
        Rect bar = UITest.BoundsOf(search);
        Assert.AreEqual(bar, UITest.BoundsOf(search.Field.Parent!));
        ui.Window.SetKeyboardInsets(new Edges(0, 0, 0, 240));
        ui.RunUntilIdle();
        Rect results = UITest.BoundsOf(search.Results);
        Assert.AreEqual(240f, results.Bottom);
        Assert.AreEqual(UITest.BoundsOf(search.Field.Parent!).Bottom + MaterialSearchBarDefaults.DropdownGap, results.Y);
        ui.Window.SetKeyboardInsets(default);
        ui.RunUntilIdle();
        Assert.AreEqual(bar, UITest.BoundsOf(search.Field.Parent!));
    }

    [TestMethod]
    public void ADropdownFadesInAfterItsDelayAndSlidesFromHalfItsHeightAbove()
    {
        // Source: SearchBar.kt, AnimationForContentFadeInSpec (100 ms after a 50 ms delay) and DockedSearchBarLayout's
        // slideIn from (0, -height / 2) once the progress passes 0.1.
        AppTheme.ReducesMotion = false;
        var search = MaterialUI.DockedSearchBarWithGap(static () => "", static _ => { }, "Search", static _ => { },
            () => Column(Enumerable.Range(1, 30).Select(index => Text($"Result {index}").MinHeight(36)).ToArray()));
        using UITest ui = UITest.Mount(
            () => Column(search).Padding(16).AlignItems(Align.Start).Background(MaterialColors.PrimaryContainer)
                .Theme(MaterialTheme.Light),
            new Size(600, 400));
        ui.RunUntilIdle();
        Rect bar = UITest.BoundsOf(search);
        search.Expand();

        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
        Node clip = search.Results.Parent!;
        int x = (int)bar.X + 4, y = (int)(bar.Bottom + MaterialSearchBarDefaults.DropdownGap) + 6;
        Pixel waiting = ui.Capture()[x, y];
        Assert.IsGreaterThan(20, Pixel.Distance(container, waiting), "inside the 50 ms delay the dropdown has not faded in");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(70));
        float clipTop = UITest.BoundsOf(clip).Y;
        Assert.AreEqual(bar.Bottom + MaterialSearchBarDefaults.DropdownGap, clipTop, 0.5f);
        Assert.IsTrue(UITest.BoundsOf(search.Results).Y < clipTop - 1,
            "part way in, the results are still above their place, sliding down");
        Pixel fading = ui.Capture()[x, y];
        Assert.IsTrue(Pixel.Distance(container, fading) > 2 && Pixel.Distance(waiting, fading) > 2,
            "and the dropdown is part way through its fade");

        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        Assert.AreEqual(clipTop, UITest.BoundsOf(search.Results).Y, 0.5f, "they settle in place");
        Assert.IsLessThanOrEqualTo(2, Pixel.Distance(container, ui.Capture()[x, y]), "fully shown");
        Assert.AreEqual(1f, search.State.Progress, 0.001f);

        search.Collapse();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(50));
        Assert.IsGreaterThan(2, Pixel.Distance(container, ui.Capture()[x, y]),
            "collapsing fades the dropdown out over 100 ms");
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        Assert.AreEqual(0, ui.Host.OverlayRoots.Length);
    }

    [TestMethod]
    public void ARapidCollapseAndExpandKeepsTheFieldAndItsQuery()
    {
        AppTheme.ReducesMotion = false;
        string query = string.Empty;
        MaterialSearchBarNode search = null!;
        using UITest ui = UITest.Mount(
            () => Column(search = MaterialUI.DockedSearchBarWithGap(() => query, value => query = value, "Search",
                    static _ => { },
                    () => Column(Enumerable.Range(1, 24).Select(index => Text($"Result {index}").MinHeight(32)).ToArray())))
                .Theme(MaterialTheme.Light),
            new Size(420, 280));
        ui.RunUntilIdle();
        TextEditorNode field = search.Field;
        search.Expand();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        ui.Type("keep me");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(140));
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(search.IsExpanded);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(30));
        search.Expand();
        Assert.IsTrue(search.IsExpanded);
        ui.AdvanceTime(TimeSpan.FromSeconds(3));
        ui.RunUntilIdle();
        Assert.IsTrue(field.IsFocused, "a rapid collapse and expand does not replace or blur the field");
        Assert.AreSame(field, search.Field);
        Assert.AreEqual("keep me", field.Text);
        Assert.AreEqual("keep me", query);
        Assert.AreEqual(1, ui.Host.OverlayRoots.Length);
        Assert.AreEqual(140f, UITest.BoundsOf(search.Results).Bottom - UITest.BoundsOf(search).Y, 0.5f,
            "the dropdown settles at the 280 px window's half");
    }
}
