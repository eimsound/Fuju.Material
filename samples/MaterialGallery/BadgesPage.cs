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
                Row(MaterialBadge.Dot(), MaterialBadge.Content("New"), MaterialBadge.Content("12")).Gap(20).AlignItems(Align.Center),
                Text("A badge shows four characters at most: a count past 999 becomes 999+, and longer text keeps three characters and a plus.").Wrap(),
                Row(MaterialBadge.Number(1234), MaterialBadge.Number(() => Unread), MaterialBadge.Content("Pending"))
                    .Gap(20).AlignItems(Align.Center)).Gap(12).AlignItems(Align.Start)),
        Example("Badges attached to icon buttons",
            Row(
                MaterialBadge.Attached(
                    MaterialIconButton.Standard("Notifications", Icons.Notifications, () => Unread++), MaterialBadge.Dot()),
                MaterialBadge.Attached(
                    MaterialIconButton.Standard("Inbox", Icons.Inbox, () => Unread = 0),
                    MaterialBadge.Content(() => Unread.ToString())))
                .Gap(16).AlignItems(Align.Center)));
}
