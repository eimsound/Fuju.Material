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

sealed partial class SwitchPage : Component
{
    [State] private partial bool WiFi { get; set; }
    [State] private partial bool Bluetooth { get; set; } = true;

    protected override Node Build() => Sections(
        Example("Standard switch", MaterialSwitch.Create(() => WiFi, value => WiFi = value, "Wi-Fi")),
        Example("Switch with selected icon", MaterialSwitch.WithIcon(() => Bluetooth, value => Bluetooth = value, "Bluetooth")),
        Example("Disabled switch", MaterialSwitch.Create(() => false, static _ => { }, "Location services").Enabled(false)));
}
