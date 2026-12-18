using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class ListsPage : Component
{
    [State] private partial bool Selected { get; set; }
    private readonly MaterialSwipeToDismissBoxState _swipeInbox = new();
    private readonly MaterialSwipeToDismissBoxState _swipeArchive = new();
    [State] private partial string LastDismissed { get; set; } = "";
    [State] private partial int Density { get; set; }
    [State] private partial bool Vibrates { get; set; }
    [State] private partial int Clicks { get; set; }

    protected override Node Build() => Sections(
        Example("Lazy list", () =>
        {
            var selected = new Signal<int>(3);
            var list = List(() => Enumerable.Range(1, 100_000), static id => id, id =>
                {
                    string label = $"Row {id:N0}";
                    return MaterialUI.RadioListItem(Text(label), () => selected.Value == id, _ => selected.Value = id,
                        trailing: Icon(Icons.Check).Width(24).Height(24).Visible(() => selected.Value == id),
                        accessibleName: label);
                })
                .ItemExtent(MaterialListTokens.OneLineHeight)
                .Overscan(2 * MaterialListTokens.OneLineHeight)
                .Height(5 * MaterialListTokens.OneLineHeight)
                .CornerRadius(MaterialCorners.Large).Clip().TestId("lazy-list");

            return Column(
                list,
                Text(() => $"Rows {list.FirstVisibleIndex + 1:N0}–{list.LastVisibleIndex + 1:N0} of {list.Count:N0}"
                        + $" · Selected {selected.Value:N0}")
                    .TextStyle(MaterialTypography.BodyMedium).Color(MaterialColors.OnSurfaceVariant).Wrap(),
                Wrap(
                    MaterialUI.TextButton("First", () => list.ScrollToIndex(0)),
                    MaterialUI.TextButton("Middle", () => list.ScrollToIndex(list.Count / 2, ScrollAlignment.Center)),
                    MaterialUI.TextButton("Last", () => list.ScrollToIndex(list.Count - 1, ScrollAlignment.End)),
                    MaterialUI.FilledTonalButton("Show selected", () => list.ScrollToItem(selected.Value, ScrollAlignment.Center)))
                    .Gap(8, 8))
                .Gap(12).AlignItems(Align.Stretch);
        }, "Only rows in and near the viewport are built. Select a row, jump to the end, then return with Show selected."),
        Example("Single and multi-line slots",
            MaterialUI.ListGroup(false,
                MaterialUI.ListItem(Text("Single-line item"), leading: Icon(Icons.Person).Width(24).Height(24), trailing: Text("›")),
                MaterialUI.ListItem(Text("Two-line item"), supporting: Text("Supporting text explains the item."),
                    leading: Icon(Icons.Mail).Width(24).Height(24), trailing: Text("2")),
                MaterialUI.ListItem(Text("Three-line item"), overline: Text("OVERLINE"),
                    supporting: Text("Supporting details can wrap when the page is narrow."), trailing: Text("Today")))),
        Example("Continuous selectable list with scrolling",
            ScrollView(MaterialUI.ListGroup(false,
                    MaterialUI.ListHeading("Messages"),
                    MaterialUI.SelectableListItem(Text("Project update"), () => Selected, value => Selected = value,
                        supporting: Text("A new update is ready"), leading: Icon(Icons.Mail).Width(24).Height(24),
                        trailing: Text("9:41"), accessibleName: "Project update"),
                    MaterialUI.HorizontalDivider(startInset: 52),
                    MaterialUI.SelectableListItem(Text("Weekly summary"), () => false, static _ => { },
                        supporting: Text("Your weekly activity report"), leading: Icon(Icons.Description).Width(24).Height(24),
                        enabled: false, accessibleName: "Weekly summary"),
                    MaterialUI.ListItem(Text("Archived"), supporting: Text("Older messages are available here."), trailing: Text("›")),
                    MaterialUI.ListItem(Text("Drafts"), supporting: Text("Continue where you left off."), trailing: Text("3"))))
                .ScrollBars(true).Height(220).MaxWidth(480)),
        Example("Single choice list",
            MaterialUI.ListGroup(false,
                MaterialUI.RadioListItem(Text("Comfortable"), () => Density == 0, _ => Density = 0,
                    supporting: Text("More space between rows"), accessibleName: "Comfortable"),
                MaterialUI.RadioListItem(Text("Compact"), () => Density == 1, _ => Density = 1,
                    supporting: Text("More rows on the page"), accessibleName: "Compact"))),
        Example("Segmented list group",
            // The items are the surface colour, so the list stands on a container colour that shows the gaps and the
            // corners: large at the top of the first item and the bottom of the last, extra small between.
            Stack(MaterialUI.ListGroup(true,
                    MaterialUI.ListItem(Text("Sound"), supporting: Text("Choose a notification sound."), segmented: true,
                        onClick: () => Clicks++),
                    MaterialUI.SelectableListItem(Text("Vibration"), () => Vibrates, value => Vibrates = value,
                        supporting: Text("Control vibration patterns."), segmented: true, accessibleName: "Vibration"),
                    MaterialUI.ListItem(Text("Do not disturb"), segmented: true, enabled: false)))
                .Padding(16).CornerRadius(MaterialCorners.Large).Background(MaterialColors.SurfaceContainer).MaxWidth(480)),
        Example("Clickable items and a supporting text of several lines",
            Column(
                    MaterialUI.ListItem(Text("Clicked item"), leading: Icon(Icons.Person).Width(24).Height(24),
                        supporting: Text(() => $"Clicked {Clicks} times"), trailing: Text("Open"), onClick: () => Clicks++),
                    MaterialUI.ListItem(Text("Three lines by its supporting text"),
                        leading: Icon(Icons.Description).Width(24).Height(24),
                        supporting: Text("A supporting text of two lines makes a three-line item, whose leading and "
                            + "trailing content sit at its top instead of at its centre."),
                        trailing: Text("Top"), onClick: () => Clicks++))
                .AlignItems(Align.Stretch).MaxWidth(360)),
        Example("Swipe to dismiss", Column(
            Text("Swipe a row sideways or flick to dismiss it. Pause before releasing to settle at the nearest position.")
                .Wrap().Foreground(MaterialColors.OnSurfaceVariant),
            Wrap(
                    SwipeRow(_swipeInbox, "Inbox message", Icons.Delete, "swipe-inbox", () => LastDismissed = "Deleted an inbox message"),
                    SwipeRow(_swipeArchive, "Archived thread", Icons.Archive, "swipe-archive", () => LastDismissed = "Archived a thread"))
                .Gap(16).AlignItems(Align.Start),
            Wrap(
                    MaterialUI.TextButton("Reset", () =>
                    {
                        _swipeInbox.Reset();
                        _swipeArchive.Reset();
                        LastDismissed = "";
                    }),
                    Text(() => LastDismissed.Length == 0 ? "Both rows return after dismissal." : LastDismissed).Wrap())
                .Gap(12).AlignItems(Align.Center))
            .Gap(12).AlignItems(Align.Stretch)));

    /// <summary>A row that dismisses either way, with the action it performs showing under it.</summary>
    private Node SwipeRow(MaterialSwipeToDismissBoxState state, string label, VectorPath icon, string id, Action dismissed)
    {
        Node background = Row(Icon(icon).Width(24).Height(24), Spacer().Grow(), Icon(icon).Width(24).Height(24))
            .AlignItems(Align.Center).Padding(16)
            .Background(MaterialColors.SecondaryContainer).Foreground(MaterialColors.OnSecondaryContainer);
        return MaterialUI.SwipeToDismissBox(state,
            MaterialUI.ListItem(Text(label), supporting: Text("Swipe either way")).Background(MaterialColors.Surface)
                .TestId(id),
            background,
            _ =>
            {
                dismissed();
                // A dismissed row is put back, since the page is a demonstration rather than a real list.
                state.Reset();
            },
            enableStartToEnd: true, enableEndToStart: true).Width(320).Clip();
    }
}

