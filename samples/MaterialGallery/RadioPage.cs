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

sealed partial class RadioPage : Component
{
    [State] private partial int Delivery { get; set; }

    protected override Node Build()
    {
        var group = new RadioGroup();
        return Example("Delivery method",
            Column(
                MaterialUI.RadioButtonInGroup(group, () => Delivery == 0, () => Delivery = 0, "Email"),
                MaterialUI.RadioButtonInGroup(group, () => Delivery == 1, () => Delivery = 1, "Text message"),
                MaterialUI.RadioButtonInGroup(group, () => Delivery == 2, () => Delivery = 2, "Courier", () => false))
                .Gap(8).Role(SemanticRole.RadioGroup).AccessibleName("Delivery method"));
    }
}
