using System.Globalization;
using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

public static partial class MaterialUI
{
    /// <summary>Creates a two-state checkbox with an optional label.</summary>
    public static MaterialCheckboxNode Checkbox(Func<bool> isChecked, Action<bool> setChecked, string? label = null) => MaterialCheckbox.Create(isChecked, setChecked, label);

    /// <summary>
    /// Creates a checkbox whose state is unchecked, checked, or indeterminate. A click asks for unchecked when the state
    /// is checked and for checked otherwise; it never asks for the indeterminate state, which is for the caller to show.
    /// </summary>
    public static MaterialCheckboxNode Checkbox(Func<bool?> state, Action<bool?> setState, string? label = null) => MaterialCheckbox.Create(state, setState, label);

    /// <summary>
    /// Creates a checkbox whose state is unchecked, checked, or indeterminate and which leaves what a click does to the
    /// caller, as Compose's <c>TriStateCheckbox</c> does: a parent checkbox reads its state from its children and sets
    /// them in <paramref name="onClick"/>.
    /// </summary>
    public static MaterialCheckboxNode TriStateCheckbox(Func<bool?> state, Action onClick, string? label = null) => MaterialCheckbox.Create(state, onClick, label);

    /// <summary>Creates a standalone radio button.</summary>
    public static RowLayout RadioButton(Func<bool> isSelected, Action select, string? label = null) => MaterialRadioButton.Create(isSelected, select, label);

    /// <summary>Adds a radio button to a Fuju radio group.</summary>
    public static RowLayout RadioButtonInGroup(
        RadioGroup group,
        Func<bool> isSelected,
        Action select,
        string? label = null,
        Func<bool>? isEnabled = null) =>
        MaterialRadioButton.Add(group, isSelected, select, label, isEnabled);

    /// <summary>Creates a standard switch with an optional accessible label.</summary>
    public static RowLayout Switch(Func<bool> isChecked, Action<bool> setChecked, string? label = null) => MaterialSwitch.Create(isChecked, setChecked, label);

    /// <summary>Creates a switch that shows the Compose-supported check icon in its selected thumb.</summary>
    public static RowLayout SwitchWithIcon(Func<bool> isChecked, Action<bool> setChecked, string? label = null) => MaterialSwitch.WithIcon(isChecked, setChecked, label);

    /// <summary>Creates a horizontal slider. <paramref name="steps"/> counts permitted interior values; zero is continuous.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">
    /// A geometry of the caller's own; it replaces <paramref name="size"/> entirely, so a slider can keep a size's track
    /// and ask for a different handle, <c>For(size).With(handleLength: 60)</c>.
    /// </param>
    public static MaterialSliderNode Slider(
        Func<double> value,
        Action<double> setValue,
        double minimum = 0,
        double maximum = 1,
        int steps = 0,
        string? name = null,
        MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        MaterialSlider.Create(value, setValue, minimum, maximum, steps, name, size, metrics);

    /// <summary>Creates a horizontal slider whose active track extends from the physical midpoint to its handle.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    public static MaterialSliderNode CenteredSlider(
        Func<double> value,
        Action<double> setValue,
        double minimum = -1,
        double maximum = 1,
        int steps = 0,
        string? name = null,
        MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        MaterialSlider.Centered(value, setValue, minimum, maximum, steps, name, size, metrics);

    /// <summary>Creates a vertical slider, the size of a handle long.</summary>
    /// <param name="value">Reads the current value.</param>
    /// <param name="setValue">Writes a value from pointer, keyboard or accessibility input.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="name">Accessible name.</param>
    /// <param name="topToBottom">Whether the minimum is at the top, as Compose's <c>topToBottom</c>: the value grows downwards, and the up arrow lowers it.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    public static MaterialSliderNode VerticalSlider(
        Func<double> value,
        Action<double> setValue,
        double minimum = 0,
        double maximum = 1,
        int steps = 0,
        string? name = null,
        bool topToBottom = true,
        MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        MaterialSlider.CreateVertical(value, setValue, minimum, maximum, steps, name, topToBottom, size, metrics);

    /// <summary>Creates a horizontal range slider with two ordered handles and a non-crossing minimum separation.</summary>
    /// <param name="start">Reads the lower value.</param>
    /// <param name="setStart">Writes the lower value.</param>
    /// <param name="end">Reads the upper value.</param>
    /// <param name="setEnd">Writes the upper value.</param>
    /// <param name="minimum">Inclusive lower bound.</param>
    /// <param name="maximum">Inclusive upper bound.</param>
    /// <param name="steps">Number of evenly spaced interior stops.</param>
    /// <param name="startName">Accessible name of the lower handle.</param>
    /// <param name="endName">Accessible name of the upper handle.</param>
    /// <param name="size">The track and handle size; <see cref="MaterialSliderSize.XSmall"/> is the baseline.</param>
    /// <param name="metrics">A geometry of the caller's own; it replaces <paramref name="size"/> entirely.</param>
    public static MaterialRangeSliderNode RangeSlider(
        Func<double> start,
        Action<double> setStart,
        Func<double> end,
        Action<double> setEnd,
        double minimum = 0,
        double maximum = 1,
        int steps = 0,
        string? startName = "Start",
        string? endName = "End",
        MaterialSliderSize size = MaterialSliderSize.XSmall,
        MaterialSliderMetrics? metrics = null) =>
        MaterialSlider.Range(start, setStart, end, setEnd, minimum, maximum, steps, startName, endName, size, metrics);

    /// <summary>
    /// Builds an item with leading, supporting, trailing and overline content slots. It takes no interaction unless
    /// <paramref name="onClick"/> is given, which makes it an item that is clicked, with a ripple and a shape that
    /// follows the pointer, the focus and the press.
    /// </summary>
    /// <remarks>
    /// <c>segmented</c> names the item one of a segmented list and changes nothing by itself: Compose's
    /// <c>SegmentedListItem</c> differs from <c>ListItem</c> in the shapes its list gives it, which
    /// <see cref="ListGroup"/> gives every item of a segmented group here.
    /// </remarks>
    public static Node ListItem(
        Node headline,
        Node? leading = null,
        Node? supporting = null,
        Node? trailing = null,
        Node? overline = null,
        bool segmented = false,
        bool enabled = true,
        Action? onClick = null) =>
        MaterialListItem.Create(headline, leading, supporting, trailing, overline, segmented, enabled, onClick);

    /// <summary>Builds a checkable item backed by reactive checked state: Compose's <c>ListItem(checked, onCheckedChange, …)</c>.</summary>
    public static Node SelectableListItem(
        Node headline,
        Func<bool> isSelected,
        Action<bool> setSelected,
        Node? leading = null,
        Node? supporting = null,
        Node? trailing = null,
        Node? overline = null,
        bool segmented = false,
        bool enabled = true,
        string? accessibleName = null) =>
        MaterialListItem.Selectable(headline, isSelected, setSelected, leading, supporting, trailing, overline, segmented, enabled, accessibleName);

    /// <summary>
    /// Builds a single-choice item: the same row as <see cref="MaterialListItem.Selectable"/>, announced as a radio button so a list of
    /// them reads as one choice among several instead of as many independent check boxes.
    /// </summary>
    /// <remarks>Compose's <c>ListItem(selected, onClick, …)</c>, whose role is the radio button's.</remarks>
    public static Node RadioListItem(
        Node headline,
        Func<bool> isSelected,
        Action<bool> setSelected,
        Node? leading = null,
        Node? supporting = null,
        Node? trailing = null,
        Node? overline = null,
        bool segmented = false,
        bool enabled = true,
        string? accessibleName = null) =>
        MaterialListItem.Radio(headline, isSelected, setSelected, leading, supporting, trailing, overline, segmented, enabled, accessibleName);

    /// <summary>Creates a non-interactive group heading.</summary>
    public static Node ListHeading(string label) => MaterialListItem.Heading(label);

    /// <summary>
    /// Groups items one under the other, or as a segmented list: 2 apart, with the list's large corners at the top of
    /// the first item and the bottom of the last.
    /// </summary>
    public static Node ListGroup(bool segmented, params Node[] items) => MaterialListItem.Group(segmented, items);

    /// <summary>
    /// Creates a dismissible row.
    /// </summary>
    /// <param name="state">The row's state, which the caller keeps to reset or dismiss it from elsewhere.</param>
    /// <param name="content">The row itself, which is what moves.</param>
    /// <param name="background">
    /// What shows beneath the row while it moves — usually the action the swipe performs. It fills the row's box.
    /// </param>
    /// <param name="onDismiss">
    /// Called once each time the row comes to rest dismissed: <see langword="true"/> when it went towards the reading
    /// direction's end. <paramref name="state"/>'s <see cref="MaterialSwipeToDismissBoxState.SettledValue"/> names the
    /// direction as a value. A delegate carries a bool rather than the enum, since a delegate over an enum boxes it
    /// (FUJU0205).
    /// </param>
    /// <param name="enableStartToEnd">Whether a swipe towards the reading direction's end dismisses it.</param>
    /// <param name="enableEndToStart">Whether a swipe against the reading direction dismisses it.</param>
    /// <param name="gesturesEnabled">Whether the row can be dragged at all; the state still scriptable when it cannot.</param>
    public static MaterialSwipeToDismissBoxNode SwipeToDismissBox(
        MaterialSwipeToDismissBoxState state,
        Node content,
        Node? background = null,
        Action<bool>? onDismiss = null,
        bool enableStartToEnd = true,
        bool enableEndToStart = true,
        bool gesturesEnabled = true) =>
        MaterialSwipeToDismissBox.Create(state, content, background, onDismiss, enableStartToEnd, enableEndToStart, gesturesEnabled);
}
