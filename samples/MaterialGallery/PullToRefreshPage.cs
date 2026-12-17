using Fuju;
using Fuju.Animation;
using Fuju.Material;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class PullToRefreshPage : Component, IAnimator
{
    [State] private partial int Variant { get; set; }
    [State] private partial bool Refreshing { get; set; }
    [State] private partial int Updates { get; set; }

    private ScrollViewNode _inbox = null!;

    protected override Node Build() => Sections(
        Example("Team inbox",
            Column(
                Wrap(
                    MaterialUI.SingleChoiceSegmentedButton(() => Variant, i => Variant = i,
                        new("Classic"), new("Expressive")).AccessibleName("Refresh indicator"),
                    MaterialUI.FilledTonalIconButton("Refresh", Icons.Refresh, Refresh)
                        .Enabled(() => !Refreshing).ToolTip("Refresh").TestId("refresh-action"))
                    .Gap(12).AlignItems(Align.Center),
                MaterialUI.PullToRefreshBox(() => Refreshing, Refresh,
                    _inbox = ScrollView(Messages()).TestId("refresh-list"),
                    indicator: state => Dynamic(() => Variant == 0
                        ? MaterialPullToRefreshDefaults.Indicator(state)
                        : MaterialPullToRefreshDefaults.LoadingIndicator(state)))
                    .Height(288).CornerRadius(MaterialCorners.Large).Clip()
                    .Background(MaterialColors.Surface).TestId("refresh-box"),
                Text(() => Refreshing ? "Checking for messages…" : Updates == 0 ? "Up to date" : "1 new message")
                    .TextStyle(MaterialTypography.BodyMedium).Color(MaterialColors.OnSurfaceVariant)
                    .TestId("refresh-status"))
                .Gap(12).AlignItems(Align.Stretch),
            "Scroll down the inbox. In one swipe, pull back past the first message and release to refresh. You can also use Refresh."));

    private Node Messages() => Column(
        Dynamic(() =>
        {
            // Ours: keep the latest three updates so a long-running demo stays bounded.
            int count = Updates;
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

    private void Refresh()
    {
        if (Refreshing || WindowHost is not { } host)
            return;
        Refreshing = true;
        // Ours: simulate the inbox response on the gallery's clock, including in an offline demo.
        host.WakeAt(this, host.Clock.Now + TimeSpan.FromMilliseconds(1500));
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        _inbox.ScrollTo(0, 0);
        Updates++;
        Refreshing = false;
        return false;
    }

    protected override void OnUnmount()
    {
        WindowHost?.CancelWake(this);
        WindowHost?.Clock.Remove(this);
        Refreshing = false;
        base.OnUnmount();
    }
}
