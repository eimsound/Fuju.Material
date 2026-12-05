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
                MaterialDivider.Horizontal(),
                Text("Privacy").TextStyle(MaterialTypography.TitleSmall),
                Text("Review your privacy settings."),
                MaterialDivider.Horizontal(startInset: 24),
                Text("Notifications").TextStyle(MaterialTypography.TitleSmall))
                .Gap(8).AlignItems(Align.Stretch)),
        Example("Vertical dividers in a command row",
            Row(
                MaterialButton.Text("Bold", () => { }),
                MaterialButton.Text("Italic", () => { }),
                MaterialDivider.Vertical(topInset: 4, bottomInset: 4).Height(32),
                MaterialButton.Text("Copy", () => { }),
                MaterialButton.Text("Share", () => { }))
                .Gap(4).AlignItems(Align.Center)));
}
