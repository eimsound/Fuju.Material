using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using Fuju.Typography;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialEditableDropdownMenuTests
{
    private static readonly Size Window = new(420, 500);
    private static readonly string[] Options = ["Design", "Material", "Motion", "Colour"];

    [TestMethod]
    public void TypingFiltersInOrderAndChoosingWritesTheOriginalOptionOnce()
    {
        var query = new Signal<string>("");
        int chosen = -1;
        int writes = 0;
        var menu = MaterialUI.OutlinedExposedDropdownMenu(() => query.Value,
            value => { query.Value = value; writes++; }, Options, "Topic", onSelected: i => chosen = i);
        using var ui = UITest.Mount(() => Column(menu).Padding(20).Theme(MaterialTheme.Light), Window);
        ui.Type(menu.Editor, "mT");
        ui.RunAnimations();

        Assert.IsTrue(menu.Editor.IsFocused);
        Assert.IsTrue(menu.IsExpanded);
        Assert.AreEqual(-1, menu.HighlightedIndex);
        Assert.AreEqual(0, ui.FindAllContainingText("Design").Count);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.ListBoxOption, "Motion"));
        TextNode label = ui.FindByText("Material");
        string underlined = "";
        foreach (TextSpan span in label.Spans)
            if ((span.Decorations & TextDecorations.Underline) != 0)
                underlined += span.Text;
        Assert.AreEqual("Mt", underlined, "match without regard to case and keep the option's spelling");

        writes = 0;
        ui.Click(label);
        ui.RunAnimations();
        Assert.AreEqual(1, chosen, "the index in the source list, even when earlier rows were filtered out");
        Assert.AreEqual(1, writes);
        Assert.AreEqual("Material", query.Value);
        Assert.AreEqual("Material", menu.Editor.Text);
        Assert.AreEqual((8, 8), menu.Editor.Selection);
        Assert.IsTrue(menu.Editor.IsFocused);
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual(0, ui.Window.Popups.Count);
    }

    [TestMethod]
    public void ArrowsVisitMatchesWhileEscapeKeepsTheDraftAndSpaceStillTypes()
    {
        string query = "";
        var menu = MaterialUI.FilledExposedDropdownMenu(() => query, value => query = value, Options);
        using var ui = UITest.Mount(() => Column(menu), Window);
        ui.Type(menu.Editor, "m");
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(1, menu.HighlightedIndex);
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(2, menu.HighlightedIndex);
        Assert.AreEqual("m", menu.Editor.Text);
        Assert.IsTrue(menu.Editor.IsFocused);
        ui.Press(Key.Escape);
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual("m", query);
        Assert.AreEqual(-1, menu.HighlightedIndex);
        ui.Type(" ");
        Assert.AreEqual("m ", query);
        Assert.IsFalse(menu.IsExpanded, "no menu with no matches");
        ui.Press(Key.Backspace);
        Assert.IsTrue(menu.IsExpanded);
        ui.Press(Key.FromNamed(NamedKey.ArrowUp));
        ui.Press(Key.Enter);
        Assert.AreEqual("Motion", query);
        Assert.AreEqual("Motion", menu.Editor.Text);
        Assert.IsFalse(menu.IsExpanded);
    }

    [TestMethod]
    public void ClickAndSecondaryAnchorShareTheEditorsExpansionAndLocalisedSemantics()
    {
        var query = new Signal<string>("");
        var menu = MaterialUI.ExposedDropdownMenu(MaterialTextFieldVariant.Outlined, () => query.Value,
            value => query.Value = value, Options, "Topic", name: "Choose topic", testId: "topic");
        using var ui = UITest.Mount(() => Column(menu).Padding(20), Window);
        ui.Platform.Locale = new UiLocale("en", "en-US");
        ui.RunUntilIdle();

        var combo = ui.FindAccessible(SemanticRole.EditableComboBox, "Choose topic");
        Assert.AreSame(menu.Editor, combo.Node);
        Assert.AreEqual(PopupKind.ListBox, combo.HasPopup);
        Assert.AreEqual(false, combo.Expanded);
        var toggle = ui.FindAccessible(SemanticRole.Button, "Toggle dropdown menu");
        Assert.AreSame(toggle.Node, ui.FindByTestId("topic-chevron"));
        Assert.AreEqual("Collapsed", toggle.StateDescription);
        ui.Click(menu.Editor);
        ui.RunAnimations();
        Assert.IsTrue(menu.IsExpanded);
        Assert.AreEqual(true, ui.FindAccessible(SemanticRole.EditableComboBox, "Choose topic").Expanded);
        ui.Platform.Locale = new UiLocale("zh-Hans", "zh-CN");
        ui.RunUntilIdle();
        Assert.AreEqual("已展开", ui.FindAccessible(SemanticRole.Button, "展开/收起下拉菜单").StateDescription);
        ui.Click(toggle.Node!);
        ui.RunAnimations();
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual("已收起", ui.FindAccessible(SemanticRole.Button, "展开/收起下拉菜单").StateDescription);
        ui.Click(toggle.Node!);
        ui.RunAnimations();
        Assert.IsTrue(menu.IsExpanded);
        Assert.IsTrue(menu.Editor.IsFocused);
        ui.Window.Click(new Point(10, 480));
        ui.RunAnimations();
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual("", query.Value);
    }

    [TestMethod]
    public void TheMenuTracksTheFieldAndKeyboardAndScrollsTheActiveOptionIntoView()
    {
        var options = new List<string>();
        for (int i = 0; i < 20; i++)
            options.Add($"Option {i}");
        var menu = MaterialUI.FilledExposedDropdownMenu(static () => "", static _ => { }, options, "Topic");
        using var ui = UITest.Mount(() => Column(Spacer().Height(196), menu).AlignItems(Align.Stretch)
            .Padding(20, 0), new Size(420, 600));
        ui.Focus(menu.Editor);
        ui.Press(Key.ArrowUp);
        ui.RunAnimations();
        Assert.AreEqual(19, menu.HighlightedIndex);
        Rect field = menu.Field.SettledBoundsInWindow;
        Rect bounds = menu.Popup.Placement;
        Assert.AreEqual(field.Width, bounds.Width, 0.01f);
        Assert.AreEqual(field.Bottom, bounds.Y, 0.01f);
        Assert.AreEqual(600 - 48, bounds.Bottom, 0.01f, "MenuVerticalMargin at the visible bottom");
        var last = ui.FindAccessible(SemanticRole.ListBoxOption, "Option 19");
        Assert.AreEqual(true, last.Selected);
        Rect root = menu.Popup.Popup!.Root!.BoundsInWindow;
        Rect item = last.Node!.BoundsInWindow;
        Assert.IsTrue(item.Bottom <= root.Bottom && item.Y >= root.Y, "Up from closed reveals the last row");
        Assert.AreEqual(48f, item.Height);
        Assert.AreEqual(field.Width, item.Width);
        Assert.AreEqual(16f, ui.FindByText("Option 19").BoundsInWindow.X - item.X);

        ui.Window.Resize(new Size(340, 600), 1);
        ui.Window.SetKeyboardInsets(new Edges(0, 0, 0, 264));
        ui.RunAnimations();
        field = menu.Field.SettledBoundsInWindow;
        bounds = menu.Popup.Placement;
        Assert.AreEqual(300f, field.Width);
        Assert.AreEqual(field.Width, bounds.Width);
        Assert.AreEqual(field.Y, bounds.Bottom, 0.01f, "the menu is now above the field");
        Assert.AreEqual(48f, bounds.Y, 0.01f);
        Assert.AreEqual(19, menu.HighlightedIndex);
        root = menu.Popup.Popup!.Root!.BoundsInWindow;
        item = last.Node!.BoundsInWindow;
        Assert.IsTrue(item.Bottom <= root.Bottom && item.Y >= root.Y,
            "a smaller viewport still shows the active row");
        ui.Press(Key.ArrowDown);
        ui.RunAnimations();
        root = menu.Popup.Popup!.Root!.BoundsInWindow;
        Rect first = ui.FindAccessible(SemanticRole.ListBoxOption, "Option 0").Node!.BoundsInWindow;
        Assert.IsTrue(first.Y >= root.Y && first.Bottom <= root.Bottom);
        ui.Window.SetKeyboardInsets(default);
        ui.RunAnimations();
        Assert.AreEqual(field.Bottom, menu.Popup.Placement.Y, 0.01f);
    }

    [TestMethod]
    public void TabEntersTheListOnceAndCanLeaveAndADisabledFieldCannotReopen()
    {
        var menu = MaterialUI.OutlinedExposedDropdownMenu(static () => "", static _ => { }, Options, "Topic");
        var next = MaterialUI.TextButton("Next", static () => { });
        using var ui = UITest.Mount(() => Column(menu, next), Window);
        ui.Focus(menu.Editor);
        ui.Press(Key.Enter);
        ui.RunAnimations();
        Assert.IsTrue(menu.IsExpanded);
        ui.Tab();
        Assert.AreEqual(0, menu.HighlightedIndex);
        Assert.IsTrue(menu.Editor.IsFocused);
        ui.Tab();
        ui.RunAnimations();
        Assert.IsTrue(next.IsFocused);
        Assert.IsFalse(menu.IsExpanded);
        menu.Open();
        ui.RunAnimations();
        Assert.IsTrue(menu.IsExpanded);
        menu.Enabled(false);
        ui.RunAnimations();
        Assert.IsFalse(menu.IsExpanded);
        menu.Open();
        ui.RunUntilIdle();
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual(0, ui.Window.Popups.Count);
    }

    [TestMethod]
    public void AccessibilityCanExpandChooseAndCollapseWithoutOverwritingTheAcceptedText()
    {
        var query = new Signal<string>("");
        var menu = MaterialUI.FilledExposedDropdownMenu(() => query.Value,
            value => query.Value = value.ToUpperInvariant(), Options, "Topic");
        using var ui = UITest.Mount(() => Column(menu), Window);
        AccessibleElement Combo() => ui.FindAccessible(SemanticRole.EditableComboBox, "Topic");
        Assert.IsTrue(ui.PerformAccessibilityAction(Combo(), SemanticAction.Expand));
        ui.RunAnimations();
        Assert.IsTrue(menu.IsExpanded);
        Assert.AreEqual(SemanticRole.ListBox, Combo().Controls?.Role);
        var option = ui.FindAccessible(SemanticRole.ListBoxOption, "Colour");
        ui.Press(Key.ArrowUp);
        Assert.AreEqual(option.Id, Combo().Related(SemanticRelation.ActiveDescendant).Single().Id);
        Assert.IsTrue(ui.PerformAccessibilityAction(option, SemanticAction.Click));
        ui.RunAnimations();
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual("COLOUR", query.Value);
        Assert.AreEqual("COLOUR", menu.Editor.Text);
        Assert.AreEqual((6, 6), menu.Editor.Selection);

        Assert.IsTrue(ui.PerformAccessibilityAction(Combo(), SemanticAction.Expand));
        ui.RunAnimations();
        Assert.IsTrue(ui.PerformAccessibilityAction(Combo(), SemanticAction.Collapse));
        ui.RunAnimations();
        Assert.IsFalse(menu.IsExpanded);
        Assert.IsNull(Combo().Controls);
        Assert.AreEqual("COLOUR", query.Value);
    }

    [TestMethod]
    public void AnInputMethodKeepsItsDraftAndItsArrowKeysUntilCommit()
    {
        var query = new Signal<string>("");
        var menu = MaterialUI.OutlinedExposedDropdownMenu(() => query.Value, s => query.Value = s, ["中文", "中国"]);
        using var ui = UITest.Mount(() => Column(menu), Window);
        ui.Type(menu.Editor, "中");
        Assert.IsTrue(menu.IsExpanded);
        ui.Window.CompositionStart();
        ui.Window.CompositionUpdate("wen", 3, 0);
        ui.RunUntilIdle();
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.IsTrue(menu.Editor.IsComposing);
        Assert.AreEqual(-1, menu.HighlightedIndex);
        Assert.AreEqual("中wen", menu.Editor.Text);
        Assert.AreEqual("中", query.Value);
        ui.Window.Type("文");
        ui.Window.CompositionEnd();
        ui.RunUntilIdle();
        Assert.AreEqual("中文", query.Value);
        Assert.AreEqual(0, ui.FindAllContainingText("中国").Count);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.ListBoxOption, "中文"));
    }

    [TestMethod]
    public void DismissalKeepsTheLastMatchesInPlaceForTheExitMotion()
    {
        Design previous = AppTheme.Design;
        bool? reduced = AppTheme.ReducesMotion;
        try
        {
            MaterialDesign.Install();
            AppTheme.ReducesMotion = false;
            string query = "";
            var menu = MaterialUI.OutlinedExposedDropdownMenu(() => query, value => query = value, Options);
            using var ui = UITest.Mount(() => Column(menu), Window);
            ui.Type(menu.Editor, "mt");
            ui.RunAnimations();
            var popup = menu.Popup.Popup!;
            Node row = ui.FindAccessible(SemanticRole.ListBoxOption, "Material").Node!;
            Rect layout = popup.Root!.Bounds;
            ui.Press(Key.Escape);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
            Assert.IsFalse(menu.IsExpanded);
            Assert.IsTrue(row.IsMounted, "the menu fades out with its last options");
            Assert.AreEqual(layout, popup.Root.Bounds, "the layout stays put while the root scales");
            Assert.AreEqual(0.8f * layout.Width, popup.Root.SettledBoundsInWindow.Width, 0.01f);
            ui.RunAnimations();
            Assert.IsFalse(row.IsMounted);
            Assert.AreEqual(0, ui.Window.Popups.Count);
        }
        finally
        {
            AppTheme.ReducesMotion = reduced;
            AppTheme.Design = previous;
        }
    }

    [TestMethod]
    public void MatchingNeverBuildsOneEmojiOutOfTwoDifferentCharacters()
    {
        // The first scalar shares a high surrogate with the query, the second one a low surrogate.
        string query = "\U0001F603";
        var menu = MaterialUI.FilledExposedDropdownMenu(() => query, s => query = s,
            ["\U0001F600\U0001D203", "Face \U0001F603"]);
        using var ui = UITest.Mount(() => Column(menu), Window);
        menu.Open();
        ui.RunAnimations();
        Assert.AreEqual(0, ui.FindAllContainingText("\U0001F600\U0001D203").Count);
        TextNode face = ui.FindByText("Face \U0001F603");
        Assert.AreEqual(query, face.Spans[^1].Text);
        Assert.AreEqual(TextDecorations.Underline, face.Spans[^1].Decorations);
    }

    [TestMethod]
    public void AnOpenListShrinksToItsMatchesAndGrowsAgainWhenTheQueryClears()
    {
        var query = new Signal<string>("");
        string[] options = ["Amsterdam", "Berlin", "Kyoto", "London", "Melbourne", "Mexico City",
            "Montréal", "Mountain View", "Oslo", "Paris", "Singapore", "Tokyo", "Zürich"];
        var menu = MaterialUI.FilledExposedDropdownMenu(() => query.Value, s => query.Value = s, options, "City");
        using var ui = UITest.Mount(() => Column(menu).Padding(20), Window);
        ui.Click(menu.Editor);
        ui.RunAnimations();
        float full = menu.Popup.Placement.Height;
        ui.Type("mt");
        ui.RunAnimations();
        // Source: Menu.kt, MenuListItemContainerHeight and DropdownMenuVerticalPadding.
        Assert.AreEqual(4 * 48 + 16, menu.Popup.Placement.Height, 0.01f, "only the matching rows and menu padding");
        ui.Press(Key.Backspace);
        ui.Press(Key.Backspace);
        ui.RunAnimations();
        Assert.AreEqual(full, menu.Popup.Placement.Height, 0.01f, "the full list fills the available space again");
    }

    [TestMethod]
    public void TheOptionSourceCanLoadAndChangeWhileOpenButStopsFilteringOnDismissal()
    {
        var options = new StateList<string>();
        var query = new Signal<string>("");
        int calls = 0;
        var menu = MaterialUI.FilledExposedDropdownMenu(() => query.Value, s => query.Value = s, options,
            matches: (option, needle) => { calls++; return option.StartsWith(needle, StringComparison.Ordinal); });
        using var ui = UITest.Mount(() => Column(menu), Window);
        ui.Type(menu.Editor, "M");
        Assert.IsFalse(menu.IsExpanded);
        options.AddRange(["AM", "Moon", "Mars"]);
        ui.RunAnimations();
        Assert.IsTrue(menu.IsExpanded);
        Assert.AreEqual(0, ui.FindAllContainingText("AM").Count);
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(1, menu.HighlightedIndex);
        query.Value = "Ma";
        ui.RunUntilIdle();
        Assert.AreEqual(-1, menu.HighlightedIndex);
        Assert.AreEqual(0, ui.FindAllContainingText("Moon").Count);
        options.Clear();
        ui.RunAnimations();
        Assert.IsFalse(menu.IsExpanded);
        options.Add("Mars");
        ui.RunAnimations();
        Assert.IsTrue(menu.IsExpanded);
        ui.Press(Key.Escape);
        int dismissed = calls;
        options.Add("May");
        query.Value = "";
        ui.RunAnimations();
        Assert.AreEqual(dismissed, calls);
        Assert.IsFalse(menu.IsExpanded);
        Assert.AreEqual("", menu.Editor.Text);
    }
}
