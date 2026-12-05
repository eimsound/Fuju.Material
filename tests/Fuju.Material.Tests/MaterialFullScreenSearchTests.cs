using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialFullScreenSearchTests
{
    private bool? _previousReducedMotion;

    [TestInitialize]
    public void SaveMotionSetting() => _previousReducedMotion = AppTheme.ReducesMotion;

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = _previousReducedMotion;

    [TestMethod]
    public void FullScreenSearchBindsQueryAndEscapeRestoresTriggerFocus()
    {
        AppTheme.ReducesMotion = true;
        string query = "";
        MaterialFullScreenSearchSession? session = null;
        Node trigger = Stack(Text("Open search")).MinHeight(48).Focusable().TabStop(true)
            .Clickable(() => session = MaterialFullScreenSearch.Show(WindowHost.Current!, () => query,
                value => query = value, () => Text("Result")));
        using UITest ui = UITest.Mount(() => trigger.Theme(MaterialTheme.Light), new Size(360, 240));
        Assert.IsTrue(ui.Focus(trigger));
        ui.Click(trigger);
        Assert.IsTrue(session!.IsOpen);
        Assert.IsTrue(session.Field.IsFocused);
        ui.Type("palette");
        Assert.AreEqual("palette", query);
        Assert.IsTrue(ui.Press(Key.Escape));
        Assert.IsFalse(session!.IsOpen);
        Assert.IsTrue(trigger.IsFocused, "Escape restores focus to the previously focused trigger");
    }

    [TestMethod]
    public void FullScreenSearchAnimatesViewportAndKeepsModalUntilExitCompletes()
    {
        AppTheme.ReducesMotion = false;
        int backgroundClicks = 0;
        MaterialFullScreenSearchSession? session = null;
        Node trigger = Stack(Text("Open search")).MinHeight(48).Focusable().TabStop(true)
            .Clickable(() => session = MaterialFullScreenSearch.Show(WindowHost.Current!, static () => "",
                static _ => { }, () => Text("Results")));
        Node background = Stack(Text("Background")).MinHeight(48).Clickable(() => backgroundClicks++);
        using UITest ui = UITest.Mount(() => Column(trigger, background).Theme(MaterialTheme.Light), new Size(360, 240));
        ui.Focus(trigger);
        ui.Click(trigger);
        Assert.AreEqual(0f, UITest.BoundsOf(session!.Results).Height, 1f, "the initial frame starts collapsed");
        Pixel startPixel = ui.Capture()[20, 120];
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        float middle = UITest.BoundsOf(session.Results).Height;
        Pixel middlePixel = ui.Capture()[20, 120];
        Assert.IsTrue(middle > 0 && middle < 208, $"middle viewport height={middle}");
        Assert.IsFalse(trigger.IsFocused, "focus stays inside the modal while entering");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        float end = UITest.BoundsOf(session.Results).Height;
        Pixel endPixel = ui.Capture()[20, 120];
        Assert.IsGreaterThan(middle, end);
        // The search view's header is FullScreenHeaderContainerHeight (72 dp) tall.
        Assert.AreEqual(240f - MaterialFullScreenSearch.HeaderHeight, end, 1f,
            "the results fill the viewport below the header");
        Assert.AreNotEqual(startPixel, middlePixel, "surface alpha changes during entry");
        Assert.AreNotEqual(middlePixel, endPixel, "surface alpha reaches its opaque endpoint");

        session.Close();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(20));
        float exitMiddle = UITest.BoundsOf(session.Results).Height;
        Assert.IsTrue(exitMiddle > 0 && exitMiddle < end);
        Assert.IsFalse(trigger.IsFocused, "focus is not restored before exit completes");
        Rect backgroundBounds = UITest.BoundsOf(background);
        ui.Window.Click(new Point(backgroundBounds.X + backgroundBounds.Width / 2, backgroundBounds.Y + backgroundBounds.Height / 2));
        Assert.AreEqual(0, backgroundClicks, "the full-window modal overlay blocks pointer input during exit");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.IsTrue(trigger.IsFocused, "focus returns after exit completes");
        Assert.IsFalse(session!.IsOpen);
    }

    [TestMethod]
    public void FullScreenSearchReopenReversesExitAndPreservesEditorAndQuery()
    {
        AppTheme.ReducesMotion = false;
        string query = "";
        MaterialFullScreenSearchSession? session = null;
        Node trigger = Stack(Text("Open search")).MinHeight(48).Focusable().TabStop(true)
            .Clickable(() => session = MaterialFullScreenSearch.Show(WindowHost.Current!, () => query,
                value => query = value, () => Text("Results")));
        using UITest ui = UITest.Mount(() => trigger.Theme(MaterialTheme.Light), new Size(360, 240));
        ui.Focus(trigger);
        ui.Click(trigger);
        TextEditorNode editor = session!.Field;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        ui.Type("keep");
        session.Close();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        session!.Reopen();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        Assert.IsTrue(session.IsOpen);
        Assert.AreSame(editor, session.Field);
        Assert.AreEqual("keep", query);
        Assert.IsTrue(editor.IsFocused);
        session.Dispose();
    }

    [TestMethod]
    public void FullScreenSearchRefreshesResultsFromObservableQueryWithoutReplacingEditor()
    {
        string query = "";
        Node? rendered = null;
        MaterialFullScreenSearchSession? session = null;
        Node trigger = Stack(Text("Open search")).MinHeight(48).Focusable().TabStop(true)
            .Clickable(() => session = MaterialFullScreenSearch.Show(WindowHost.Current!, () => query,
                value => query = value, () => rendered = Text(query == "palette" ? "Palette result" : "Initial result")));
        using UITest ui = UITest.Mount(() => trigger.Theme(MaterialTheme.Light), new Size(360, 240));
        ui.Focus(trigger);
        ui.Click(trigger);
        TextEditorNode editor = session!.Field;
        ui.Type("palette");
        ui.RunUntilIdle();
        Assert.AreSame(editor, session.Field, "query refresh does not replace the mounted editor");
        Assert.IsTrue(ui.FindByTestId("material-full-screen-search-results").IsMounted);
        Assert.AreEqual("palette", query);
        Assert.IsNotNull(rendered);
        session.Close();
    }

    [TestMethod]
    public void ArrowNavigationActivatesResultsAndReducedMotionCloseReturnsFocusImmediately()
    {
        AppTheme.ReducesMotion = false;
        var query = new Signal<string>("");
        string? activated = null;
        MaterialFullScreenSearchSession? session = null;
        Node first = null!, last = null!;
        Node trigger = Stack(Text("Open search")).MinHeight(48).Focusable().TabStop(true)
            .Clickable(() => session = MaterialFullScreenSearch.Show(WindowHost.Current!, () => query.Value,
                value => query.Value = value, () => Column(
                    first = MaterialButton.Filled("First", () => { activated = "first"; session!.Close(); }),
                    last = MaterialButton.Filled("Last", () => { activated = "last"; session!.Close(); }))));
        using UITest ui = UITest.Mount(() => trigger.Theme(MaterialTheme.Light), new Size(360, 240));
        ui.Focus(trigger);
        ui.Click(trigger);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(800));
        ui.Type("saved");
        ui.RunUntilIdle();
        Assert.IsTrue(session!.Field.IsFocused, "query-driven result rebuild preserves editor focus");
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(first.IsFocused, "ArrowDown moves from the editor to the first result");
        Assert.IsTrue(ui.Press(Key.ArrowDown));
        Assert.IsTrue(last.IsFocused);
        Assert.IsTrue(ui.Press(Key.ArrowUp));
        Assert.IsTrue(first.IsFocused);
        Assert.IsTrue(ui.Press(Key.Tab));
        Assert.IsTrue(last.IsFocused, "Tab follows normal focus order after the first result");
        AppTheme.ReducesMotion = true;
        Assert.IsTrue(ui.Press(Key.Enter));
        Assert.AreEqual("last", activated);
        Assert.IsFalse(session!.IsOpen);
        Assert.IsTrue(trigger.IsFocused, "ReducedMotion closes synchronously and restores focus");
        ui.Click(trigger);
        Assert.IsNotNull(session);
        Assert.AreEqual("saved", query.Value, "a completed close preserves caller-owned query for a new session");
        session.Dispose();
    }

    [TestMethod]
    public void FullScreenSearchRtlAndResizeKeepViewportAndResultButtonsInsideWindow()
    {
        AppTheme.ReducesMotion = true;
        Node trigger = null!;
        Node result = null!;
        MaterialFullScreenSearchSession? session = null;
        using UITest ui = UITest.Mount(() => Column(
            trigger = Stack(Text("Open")).MinHeight(48).Focusable().TabStop(true)
                .Clickable(() => session = MaterialFullScreenSearch.Show(WindowHost.Current!, static () => "",
                    static _ => { }, () => Column(Enumerable.Range(0, 20).Select(i =>
                    {
                        Node button = MaterialButton.Filled($"Result {i}", static () => { }).TestId($"result-{i}");
                        if (i == 19) result = button;
                        return button;
                    }).ToArray())))).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light), new Size(300, 200));
        ui.Focus(trigger);
        ui.Click(trigger);
        Rect overlay = UITest.BoundsOf(ui.FindByTestId("material-full-screen-search"));
        Rect field = UITest.BoundsOf(session!.Field);
        Rect results = UITest.BoundsOf(session.Results);
        Assert.AreEqual(300f, overlay.Width, .5f);
        Assert.IsTrue(field.X >= overlay.X && field.Right <= overlay.Right);
        Assert.IsTrue(results.X >= overlay.X && results.Right <= overlay.Right);
        ui.Size = new Size(240, 180);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        overlay = UITest.BoundsOf(ui.FindByTestId("material-full-screen-search"));
        field = UITest.BoundsOf(session.Field);
        results = UITest.BoundsOf(session.Results);
        Assert.AreEqual(240f, overlay.Width, .5f);
        Assert.IsTrue(field.X >= overlay.X && field.Right <= overlay.Right);
        Assert.IsTrue(results.X >= overlay.X && results.Right <= overlay.Right);
        Assert.IsTrue(ui.Press(Key.ArrowUp));
        Assert.IsTrue(result.IsMounted);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Rect lastBounds = UITest.BoundsOf(result);
        Assert.IsTrue(lastBounds.X >= results.X && lastBounds.Right <= results.Right,
            $"RTL last result is revealed inside viewport: result={lastBounds}, viewport={results}");
        session.Close();
        Assert.IsTrue(trigger.IsFocused);
    }

    [TestMethod]
    public void AContainedSearchKeepsTheWindowsMargins()
    {
        MaterialFullScreenSearchSession? session = null;
        Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session = MaterialFullScreenSearch.Show(
            WindowHost.Current!, () => "", _ => { }, () => Column(Text("Result")), MaterialFullScreenSearch.Expansion.Contained));
        using UITest ui = UITest.Mount(() => Column(trigger), new Size(600, 400));
        ui.Click(trigger);
        ui.RunAnimations();

        Rect card = UITest.BoundsOf(ui.FindByTestId("material-contained-search"));
        Assert.AreEqual(MaterialFullScreenSearch.ContainedMargin, card.X, 1f, "a contained search keeps the window's margin");
        Assert.AreEqual(MaterialFullScreenSearch.ContainedMargin, card.Y, 1f);
        Assert.AreEqual(600 - (2 * MaterialFullScreenSearch.ContainedMargin), card.Width, 1f);
        session!.Close();
        ui.RunAnimations();
    }
}
