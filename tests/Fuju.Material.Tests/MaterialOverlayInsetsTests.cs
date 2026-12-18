using Fuju;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Modal layers keep their content clear of the window's safe area and an on-screen keyboard.</summary>
[TestClass]
public sealed class MaterialOverlayInsetsTests
{
    private const float Width = 390, Height = 640, SafeTop = 32, SafeBottom = 34, Keyboard = 312;
    private const float Visible = Height - Keyboard;

    [TestInitialize]
    public void ReduceMotion() => AppTheme.ReducesMotion = true;

    [TestCleanup]
    public void RestoreMotion() => AppTheme.ReducesMotion = null;

    private static UITest MountWindow()
    {
        var ui = UITest.Mount(() => Stack(Text("Page")), new Size(Width, Height));
        ui.Window.SetSafeAreaInsets(new Edges(0, SafeTop, 0, SafeBottom));
        ui.RunAnimations();
        return ui;
    }

    private static void ShowKeyboard(UITest ui, Node editor)
    {
        Assert.IsTrue(ui.Focus(editor));
        ui.Window.SetKeyboardInsets(new Edges(0, 0, 0, Keyboard));
        ui.RunAnimations();
    }

    private static void AssertAboveKeyboard(Node node, string what)
    {
        Rect bounds = node.BoundsInWindow;
        Assert.IsTrue(bounds.Bottom <= Visible + 0.01f, $"{what} ends at {bounds.Bottom}, under the keyboard at {Visible}");
        Assert.IsTrue(bounds.Y >= SafeTop - 0.01f, $"{what} starts at {bounds.Y}, under the status bar");
    }

    [TestMethod]
    public void AnAlertsFieldAndActionsStayAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField();
        Node confirm = MaterialUI.TextButton("Save", () => { });
        MaterialUI.AlertDialog(ui.Host, "Rename", confirm, Text("Rename"), Column(Text("Pick a name"), field));
        ui.RunAnimations();
        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(confirm, "the confirm action");
        AssertAboveKeyboard(field.Editor, "the field");
        Assert.AreEqual(new Rect(0, 0, Width, Height), ui.FindByTestId("material-dialog-backdrop").BoundsInWindow,
            "the scrim still covers the window");

        ui.Window.SetKeyboardInsets(default);
        ui.RunAnimations();
        Rect dialog = ui.FindByTestId("material-dialog-surface").BoundsInWindow;
        Assert.AreEqual((SafeTop + Height - SafeBottom) / 2, dialog.Y + dialog.Height / 2, 0.5f,
            "without a keyboard the alert is centred in the safe area once, not twice");
    }

    [TestMethod]
    public void AFullScreenDialogKeepsItsActionsAboveTheKeyboardAndItsSurfaceUnderTheBars()
    {
        using UITest ui = MountWindow();
        MaterialTextFieldNode field = MaterialUI.FilledTextField();
        Node confirm = MaterialUI.TextButton("Save", () => { });
        MaterialUI.FullScreenDialog(ui.Host, "New event", Column(field), confirm);
        ui.RunAnimations();
        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(confirm, "the confirm action");
        Assert.AreEqual(new Rect(0, 0, Width, Height), ui.FindByTestId("material-dialog-surface").BoundsInWindow,
            "the surface still fills the window behind the bars");
    }

    [TestMethod]
    public void AModalBottomSheetsContentStaysAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        MaterialTextFieldNode field = MaterialUI.FilledTextField();
        Node send = MaterialUI.Button(MaterialButtonVariant.Filled, "Send", () => { });
        MaterialUI.ModalBottomSheet(ui.Host, Column(field, send), "Reply", skipPartiallyExpanded: true);
        ui.RunAnimations();
        Rect before = ui.FindByTestId("material-bottom-sheet").BoundsInWindow;
        Assert.IsTrue(send.BoundsInWindow.Bottom <= Height - SafeBottom + 0.01f, "the content ends above the navigation bar");
        Assert.AreEqual(Height, before.Bottom, 0.01f, "the sheet's surface reaches the window's bottom edge");

        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(send, "the send action");
        AssertAboveKeyboard(field.Editor, "the field");
        Rect after = ui.FindByTestId("material-bottom-sheet").BoundsInWindow;
        Assert.AreEqual(Height, after.Bottom, 0.01f, "the surface runs on behind the keyboard");
        Assert.IsTrue(after.Y >= SafeTop - 0.01f, "the sheet stops under the status bar");

        ui.Window.SetKeyboardInsets(default);
        ui.RunAnimations();
        Assert.AreEqual(before, ui.FindByTestId("material-bottom-sheet").BoundsInWindow, "closing the keyboard restores the sheet");
    }

    [TestMethod]
    public void AModalSideSheetsLongFormRevealsTheFocusedFieldAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        var rows = new List<Node>();
        for (int i = 0; i < 8; i++)
            rows.Add(Text($"Row {i}").MinHeight(48));
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField();
        Node apply = MaterialUI.Button(MaterialButtonVariant.Filled, "Apply", () => { });
        rows.Add(field);
        rows.Add(apply);
        MaterialUI.ModalSideSheet(ui.Host, Column(rows.ToArray()), "Filters");
        ui.RunAnimations();
        Assert.IsTrue(ui.FindByTestId("material-sheet-scroll").BoundsInWindow.Y >= SafeTop - 0.01f,
            "the content starts under the status bar");
        ShowKeyboard(ui, field.Editor);
        AssertAboveKeyboard(field.Editor, "the focused field");
        Rect surface = ui.FindByTestId("material-side-sheet").BoundsInWindow;
        Assert.AreEqual(0, surface.Y, 0.01f);
        Assert.AreEqual(Height, surface.Bottom, 0.01f, "the surface spans the window's height");
    }

    [TestMethod]
    public void DateAndTimeDialogsKeepTheirActionsAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        var date = new MaterialDatePickerState(displayMode: MaterialDatePickerDisplayMode.Input);
        MaterialUI.DatePickerDialog(ui.Host, date, _ => { });
        ui.RunAnimations();
        ShowKeyboard(ui, ui.Find<TextEditorNode>());
        AssertAboveKeyboard(ui.FindByTestId("date-dialog-confirm"), "the date dialog's confirm action");
    }

    [TestMethod]
    public void ATimeInputDialogKeepsItsActionsAboveTheKeyboard()
    {
        using UITest ui = MountWindow();
        var time = new MaterialTimePickerState(new TimeOnly(9, 30)) { Mode = MaterialTimePickerDisplayMode.Input };
        MaterialUI.TimePickerDialog(ui.Host, time);
        ui.RunAnimations();
        ShowKeyboard(ui, ui.FindAll<TextEditorNode>()[1]);
        AssertAboveKeyboard(ui.FindByText("OK"), "the time dialog's confirm action");
    }

    private const float SafeStart = 20;

    /// <summary>
    /// Gives the window a safe area on the start, top and bottom, and checks that <paramref name="content"/> moved by the
    /// start and top insets while the container still spans the window's height from its start.
    /// </summary>
    private static void AssertPaddedClearOfBars(UITest ui, Func<Node> content, Func<Node> panel, string what)
    {
        Rect before = content().BoundsInWindow;
        ui.Window.SetSafeAreaInsets(new Edges(SafeStart, SafeTop, 0, SafeBottom));
        ui.RunAnimations();
        Rect after = content().BoundsInWindow, container = panel().BoundsInWindow;
        Assert.AreEqual(before.Y + SafeTop, after.Y, 0.01f, $"{what}'s content moves below the status bar");
        Assert.AreEqual(before.X + SafeStart, after.X, 0.01f, $"{what}'s content moves out of the start inset");
        Assert.AreEqual(0, container.Y, 0.01f, $"{what}'s container still reaches under the status bar");
        Assert.AreEqual(Height, container.Bottom, 0.01f, $"{what}'s container still reaches under the navigation bar");
        Assert.AreEqual(0, container.X, 0.01f, $"{what}'s container still reaches the window's start");
    }

    // Source: NavigationDrawer.kt, DrawerDefaults.windowInsets, NavigationRail.kt, NavigationRailDefaults.windowInsets and
    // WideNavigationRail.kt, WideNavigationRailDefaults.windowInsets: the system bars on the vertical and start sides
    // pad the sheet's content.
    [TestMethod]
    public void AModalDrawersDestinationsKeepClearOfTheSystemBars()
    {
        var open = new Signal<bool>(true);
        MaterialModalNavigationDrawerNode drawer = MaterialUI.ModalNavigationDrawer(() => open.Value, v => open.Value = v,
            () => 0, _ => { }, [MaterialNavigationEntry.Destination("Home"), MaterialNavigationEntry.Destination("Inbox")],
            Text("Page"));
        using UITest ui = UITest.Mount(() => drawer, new Size(Width, Height));
        ui.RunAnimations();
        AssertPaddedClearOfBars(ui, () => ui.FindByText("Home"), () => drawer.DrawerSurface!, "the modal drawer");
    }

    [TestMethod]
    public void ARightToLeftModalDrawerTakesItsStartInsetFromTheRight()
    {
        var open = new Signal<bool>(true);
        MaterialModalNavigationDrawerNode drawer = MaterialUI.ModalNavigationDrawer(() => open.Value, v => open.Value = v,
            () => 0, _ => { }, [MaterialNavigationEntry.Destination("Home")], Text("Page"));
        using UITest ui = UITest.Mount(() => drawer.Direction(LayoutDirection.RightToLeft), new Size(Width, Height));
        ui.Host.Direction = LayoutDirection.RightToLeft;
        ui.RunAnimations();
        Rect before = ui.FindByText("Home").BoundsInWindow;
        ui.Window.SetSafeAreaInsets(new Edges(SafeStart, SafeTop, SafeStart + 10, SafeBottom));
        ui.RunAnimations();
        Rect after = ui.FindByText("Home").BoundsInWindow, sheet = drawer.DrawerSurface!.BoundsInWindow;
        Assert.AreEqual(before.Right - SafeStart - 10, after.Right, 0.01f, "the right inset is the start one");
        Assert.AreEqual(Width, sheet.Right, 0.01f, "the sheet still reaches the window's right edge");
    }

    [TestMethod]
    public void AModalRailsDestinationsKeepClearOfTheSystemBars()
    {
        using UITest ui = UITest.Mount(() => Stack(Text("Page")), new Size(Width, Height));
        MaterialUI.ModalNavigationRail(ui.Host, () => 0, _ => { },
            [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark)]);
        ui.RunAnimations();
        AssertPaddedClearOfBars(ui, () => ui.FindByText("Home"),
            () => ui.FindByTestId("material-modal-navigation-rail-panel"), "the modal rail");
    }

    [TestMethod]
    public void ARightToLeftModalRailTakesItsStartInsetFromTheRight()
    {
        Node trigger = Stack(Text("Page"));
        using UITest ui = UITest.Mount(() => trigger.Direction(LayoutDirection.RightToLeft), new Size(Width, Height));
        ui.Host.Direction = LayoutDirection.RightToLeft;
        MaterialUI.ModalNavigationRail(ui.Host, () => 0, _ => { },
            [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark)]);
        ui.RunAnimations();
        Rect before = ui.FindByText("Home").BoundsInWindow;
        ui.Window.SetSafeAreaInsets(new Edges(SafeStart, SafeTop, SafeStart + 10, SafeBottom));
        ui.RunAnimations();
        Rect after = ui.FindByText("Home").BoundsInWindow;
        Rect panel = ui.FindByTestId("material-modal-navigation-rail-panel").BoundsInWindow;
        Assert.AreEqual(before.Right - SafeStart - 10, after.Right, 0.01f, "the right inset is the start one");
        Assert.AreEqual(Width, panel.Right, 0.01f, "the rail still reaches the window's right edge");
        Assert.IsGreaterThanOrEqualTo(SafeTop - 0.01f, after.Y, "and its destinations keep clear of the status bar");
    }

    [TestMethod]
    public void AnExpandedModalWideRailsDestinationsKeepClearOfTheSystemBars()
    {
        var rail = new MaterialWideNavigationRailState(MaterialWideNavigationRailValue.Expanded);
        using UITest ui = UITest.Mount(() => Row(MaterialUI.ModalWideNavigationRail(rail, () => 0, _ => { },
            [MaterialNavigationRailEntry.Destination("Home", Glyphs.Checkmark)]), Spacer().Grow()), new Size(Width, Height));
        ui.RunAnimations();
        Node Panel() => ui.FindByTestId("material-modal-wide-navigation-rail-panel");
        Node Home()
        {
            foreach (TextNode text in ui.FindAll<TextNode>())
                if (text.Content == "Home" && Panel().IsAncestorOrSelf(text))
                    return text;
            throw new AssertFailedException("the expanded rail shows its destination");
        }
        AssertPaddedClearOfBars(ui, Home, Panel, "the expanded modal wide rail");
    }
}
