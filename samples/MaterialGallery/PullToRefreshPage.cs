using Fuju;
using Fuju.Animation;
using Fuju.Material;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class PullToRefreshPage : Component
{
    [State] private partial int Variant { get; set; }
    private readonly Feed _inbox = new();
    private readonly Feed _history = new();

    protected override Node Build()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        return Sections(
            Example("Team inbox",
                Column(
                    Wrap(
                        MaterialUI.SingleChoiceSegmentedButton(() => Variant, i => Variant = i,
                            new("Classic"), new("Expressive")).AccessibleName("Refresh indicator"),
                        MaterialUI.FilledTonalIconButton("Refresh", Icons.Refresh, _inbox.Refresh)
                            .Enabled(() => !_inbox.Refreshing).ToolTip("Refresh").TestId("refresh-action"))
                        .Gap(12).AlignItems(Align.Center),
                    MaterialUI.PullToRefreshBox(() => _inbox.Refreshing, _inbox.Refresh,
                        _inbox.List = ScrollView(Messages()).TestId("refresh-list"),
                        indicator: state => Dynamic(() => Variant == 0
                            ? MaterialPullToRefreshDefaults.Indicator(state)
                            : MaterialPullToRefreshDefaults.LoadingIndicator(state)))
                        .Height(288).CornerRadius(MaterialCorners.Large).Clip()
                        .Background(MaterialColors.Surface).TestId("refresh-box"),
                    Text(() => _inbox.Refreshing ? "Checking for messages…" : _inbox.Updates == 0 ? "Up to date" : "1 new message")
                        .TextStyle(MaterialTypography.BodyMedium).Color(MaterialColors.OnSurfaceVariant)
                        .TestId("refresh-status"))
                    .Gap(12).AlignItems(Align.Stretch),
                "Scroll down the inbox. In one swipe, pull back past the first message and release to refresh. You can also use Refresh."),
            Example("Collapsing app bar with a virtual list",
                Column(
                    MaterialUI.MediumFlexibleAppBar(Text("Build history"),
                        actions: MaterialUI.IconButton("Refresh builds", Icons.Refresh, _history.Refresh)
                            .Enabled(() => !_history.Refreshing).ToolTip("Refresh builds").TestId("refresh-builds"),
                        scrollBehavior: behavior),
                    MaterialUI.PullToRefreshBox(() => _history.Refreshing, _history.Refresh,
                        _history.List = behavior.Bind(List(() => Enumerable.Range(200 + _history.Updates, 40).Reverse(),
                            static run => run, static run => MaterialUI.ListItem(Text($"Build {run}"),
                                leading: Icon(Icons.CheckCircle).Width(24).Height(24).Color(MaterialColors.Primary),
                                supporting: Text(run % 2 == 0 ? "Gallery" : "Components"),
                                trailing: Text("Passed")))).TestId("build-list"))
                        .Grow().TestId("build-refresh"))
                    .Height(440).AlignItems(Align.Stretch).CornerRadius(MaterialCorners.Large).Clip()
                    .Background(MaterialColors.Surface).TestId("build-history"),
                "Swipe up to collapse the title and scroll the list. Pull back through both in one gesture to check for a new build."));
    }

    private Node Messages() => Column(
        Dynamic(() =>
        {
            // Ours: keep the latest three updates so a long-running demo stays bounded.
            int count = _inbox.Updates;
            return count == 0 ? null : Column(Enumerable.Range(0, Math.Min(3, count))
                    .Select(i => Update(count - i, i == 0)).ToArray())
                .AlignItems(Align.Stretch);
        }),
        Message("Gallery team", "Updated component examples", "09:42"),
        Message("Alex Rivera", "Typography and colour notes", "09:15"),
        Message("Maya Chen", "Next week’s workshop", "08:30"),
        Message("Sam Costa", "Shared a document", "08:12"),
        Message("Design systems", "Motion review", "08:05"),
        Message("Project updates", "Weekly summary", "07:50"))
        .AlignItems(Align.Stretch);

    private static Node Update(int number, bool latest)
    {
        string subject = (number % 3) switch
        {
            1 => "The new mockups are ready.",
            2 => "Two comments on your design",
            _ => "The team approved this revision.",
        };
        string title = $"Design review · {number}";
        return latest
            ? MaterialUI.ListItem(Text(title), leading: Icon(Icons.Notifications).Width(24).Height(24),
                supporting: Text(subject).Wrap(), trailing: Text("Now")).Background(MaterialColors.SecondaryContainer)
            : Message(title, subject, "Earlier");
    }

    private static Node Message(string from, string subject, string time) =>
        MaterialUI.ListItem(Text(from), leading: Icon(Icons.Mail).Width(24).Height(24),
            supporting: Text(subject).Wrap(), trailing: Text(time));

    protected override void OnUnmount()
    {
        _inbox.Stop(WindowHost);
        _history.Stop(WindowHost);
        base.OnUnmount();
    }

    // Ours: simulate each response independently on the gallery clock, even when offline.
    private sealed class Feed : IAnimator
    {
        private readonly Signal<bool> _refreshing = new(false);
        private readonly Signal<int> _updates = new(0);

        internal Scroller List { get; set; } = null!;
        internal bool Refreshing => _refreshing.Value;
        internal int Updates => _updates.Value;

        internal void Refresh()
        {
            if (Refreshing || List.WindowHost is not { } host)
                return;
            _refreshing.Value = true;
            host.WakeAt(this, host.Clock.Now + TimeSpan.FromMilliseconds(1500));
        }

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            List.ScrollTo(0, 0);
            _updates.Value = _updates.Peek() + 1;
            _refreshing.Value = false;
            return false;
        }

        internal void Stop(WindowHost? host)
        {
            host?.CancelWake(this);
            host?.Clock.Remove(this);
            _refreshing.Value = false;
        }
    }
}
