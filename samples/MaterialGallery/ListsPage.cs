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
    [State] private partial int Density { get; set; }

    protected override Node Build() => Sections(
        Example("Single and multi-line slots",
            MaterialListItem.Group(false,
                MaterialListItem.Create(Text("Single-line item"), leading: Icon(Icons.Person).Width(24).Height(24), trailing: Text("›")),
                MaterialListItem.Create(Text("Two-line item"), supporting: Text("Supporting text explains the item."),
                    leading: Icon(Icons.Mail).Width(24).Height(24), trailing: Text("2")),
                MaterialListItem.Create(Text("Three-line item"), overline: Text("OVERLINE"),
                    supporting: Text("Supporting details can wrap when the page is narrow."), trailing: Text("Today")))),
        Example("Continuous selectable list with scrolling",
            ScrollView(MaterialListItem.Group(false,
                    MaterialListItem.Heading("Messages"),
                    MaterialListItem.Selectable(Text("Project update"), () => Selected, value => Selected = value,
                        supporting: Text("A new update is ready"), leading: Icon(Icons.Mail).Width(24).Height(24),
                        trailing: Text("9:41"), accessibleName: "Project update"),
                    MaterialDivider.Horizontal(startInset: 56),
                    MaterialListItem.Selectable(Text("Weekly summary"), () => false, static _ => { },
                        supporting: Text("Your weekly activity report"), leading: Icon(Icons.Description).Width(24).Height(24),
                        enabled: false, accessibleName: "Weekly summary"),
                    MaterialListItem.Create(Text("Archived"), supporting: Text("Older messages are available here."), trailing: Text("›")),
                    MaterialListItem.Create(Text("Drafts"), supporting: Text("Continue where you left off."), trailing: Text("3"))))
                .ScrollBars(true).Height(220).MaxWidth(480)),
        Example("Single choice list",
            MaterialListItem.Group(false,
                MaterialListItem.Radio(Text("Comfortable"), () => Density == 0, _ => Density = 0,
                    supporting: Text("More space between rows"), accessibleName: "Comfortable"),
                MaterialListItem.Radio(Text("Compact"), () => Density == 1, _ => Density = 1,
                    supporting: Text("More rows on the page"), accessibleName: "Compact"))),
        Example("Segmented list group",
            MaterialListItem.Group(true,
                MaterialListItem.Create(Text("Sound"), supporting: Text("Choose a notification sound."), segmented: true),
                MaterialListItem.Create(Text("Vibration"), supporting: Text("Control vibration patterns."), segmented: true),
                MaterialListItem.Create(Text("Do not disturb"), segmented: true, enabled: false))));
}
