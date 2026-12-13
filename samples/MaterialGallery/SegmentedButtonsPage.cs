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

sealed partial class SegmentedButtonsPage : Component
{
    [State] private partial int Period { get; set; }
    private readonly Signal<HashSet<int>> _formats = new([0]);

    protected override Node Build() => Sections(
        Example("Single choice",
            Row(MaterialUI.SingleChoiceSegmentedButton(() => Period, value => Period = value,
                new("Day"), new("Week"), new("Month")).AccessibleName("Time period")),
            "Left to its own width, the row is as wide as its widest segment times their number."),
        Example("Multiple choices",
            Row(MaterialUI.MultiChoiceSegmentedButton(() => _formats.Value, SetFormat,
                new("Bold", icon: Icons.FormatBold), new("Italic", icon: Icons.FormatItalic),
                new("Line", enabled: false)).AccessibleName("Text formatting"))),
        Example("Filling a given width",
            MaterialUI.SingleChoiceSegmentedButton(() => Period, value => Period = value,
                new("Day"), new("Week"), new("Month")).AccessibleName("Time period, full width"),
            "Given a width, the segments share it equally."));

    private void SetFormat(int index, bool selected)
    {
        var next = new HashSet<int>(_formats.Value);
        if (selected)
            next.Add(index);
        else
            next.Remove(index);
        _formats.Value = next;
    }
}
