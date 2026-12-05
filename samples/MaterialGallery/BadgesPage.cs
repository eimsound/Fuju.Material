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

sealed partial class BadgesPage : Component
{
    [State] private partial int Unread { get; set; } = 3;

    protected override Node Build() => Sections(
        Example("Standalone dot and count",
            Column(
                Row(MaterialUI.DotBadge(), MaterialUI.ValueBadge("New"), MaterialUI.ValueBadge("12")).Gap(20).AlignItems(Align.Center),
                Text("A badge shows four characters at most: a count past 999 becomes 999+, and longer text keeps three characters and a plus.").Wrap(),
                Row(MaterialUI.CountBadge(1234), MaterialUI.CountBadge(() => Unread), MaterialUI.ValueBadge("Pending"))
                    .Gap(20).AlignItems(Align.Center)).Gap(12).AlignItems(Align.Start)),
        Example("Badges attached to icon buttons",
            Row(
                MaterialUI.AttachBadge(
                    MaterialUI.IconButton("Notifications", Icons.Notifications, () => Unread++), MaterialUI.DotBadge()),
                MaterialUI.AttachBadge(
                    MaterialUI.IconButton("Inbox", Icons.Inbox, () => Unread = 0),
                    MaterialUI.ValueBadge(() => Unread.ToString())))
                .Gap(16).AlignItems(Align.Center)));
}
