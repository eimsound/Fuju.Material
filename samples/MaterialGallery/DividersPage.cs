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

sealed partial class DividersPage : Component
{
    protected override Node Build() => Sections(
        Example("Horizontal and inset dividers",
            Column(
                Text("Account").TextStyle(MaterialTypography.TitleSmall),
                Text("Manage your profile and preferences."),
                MaterialUI.HorizontalDivider(),
                Text("Privacy").TextStyle(MaterialTypography.TitleSmall),
                Text("Review your privacy settings."),
                MaterialUI.HorizontalDivider(startInset: 24),
                Text("Notifications").TextStyle(MaterialTypography.TitleSmall))
                .Gap(8).AlignItems(Align.Stretch)),
        Example("Vertical dividers in a command row",
            Row(
                MaterialUI.TextButton("Bold", () => { }),
                MaterialUI.TextButton("Italic", () => { }),
                MaterialUI.VerticalDivider(topInset: 4, bottomInset: 4).Height(32),
                MaterialUI.TextButton("Copy", () => { }),
                MaterialUI.TextButton("Share", () => { }))
                .Gap(4).AlignItems(Align.Center)));
}
