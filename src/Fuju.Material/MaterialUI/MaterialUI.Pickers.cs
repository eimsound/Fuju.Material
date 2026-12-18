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
    /// <summary>A field of options, snapping to the one under its centre.</summary>
    /// <param name="state">The field's position, which the caller keeps to read the selected option.</param>
    /// <param name="label">The text of an option.</param>
    /// <param name="accessibleName">The field's accessible name.</param>
    /// <param name="itemHeight">How tall one option is; <see cref="MaterialScrollFieldNode.ItemHeight"/> when omitted.</param>
    /// <param name="height">How tall the field is; <see cref="MaterialScrollFieldNode.FieldHeight"/> when omitted.</param>
    public static MaterialScrollFieldNode ScrollField(MaterialScrollFieldState state, Func<int, string> label,
        string accessibleName, float itemHeight = MaterialScrollFieldNode.ItemHeight,
        float height = MaterialScrollFieldNode.FieldHeight) =>
        MaterialScrollFieldNode.Create(state, label, accessibleName, itemHeight, height);

    /// <summary>
    /// Creates a date picker for caller-owned state: a calendar of months paged sideways, a grid of years and a text
    /// input form. It fills the width it is given (360 when that is unbounded) and may be used inline or in a dialog.
    /// </summary>
    /// <param name="state">The picker's state.</param>
    /// <param name="showModeToggle">Whether the header offers the switch between the calendar and text input.</param>
    /// <param name="title">Builds the title in place of the picker's own; a builder that returns <see langword="null"/>
    /// leaves the title out. Source: DatePicker.kt, <c>title</c>.</param>
    /// <param name="headline">Builds the headline in place of the picker's own, which shows the selection; a builder
    /// that returns <see langword="null"/> leaves it out. Source: DatePicker.kt, <c>headline</c>.</param>
    public static Node DatePicker(MaterialDatePickerState state, bool showModeToggle = true, Func<Node?>? title = null,
        Func<Node?>? headline = null) =>
        MaterialDatePicker.Create(state, showModeToggle, new MaterialDatePickerSlots(title, headline));

    /// <summary>Shows a single-date modal picker. Cancelling restores the original selected date, month and form.</summary>
    /// <param name="host">The window to show it in.</param>
    /// <param name="state">The picker's state.</param>
    /// <param name="onConfirm">Receives the selection when OK is pressed.</param>
    /// <param name="onDismiss">Runs when the dialog is cancelled or dismissed.</param>
    /// <param name="dismissOnClickOutside">Whether a press outside the dialog cancels it.</param>
    /// <param name="title">Builds the title in place of the picker's own; a builder that returns <see langword="null"/>
    /// leaves the title out. Source: DatePicker.kt, <c>title</c>.</param>
    /// <param name="headline">Builds the headline in place of the picker's own, which shows the selection; a builder
    /// that returns <see langword="null"/> leaves it out. Source: DatePicker.kt, <c>headline</c>.</param>
    public static MaterialDatePickerDialogSession DatePickerDialog(
        WindowHost host,
        MaterialDatePickerState state,
        Action<DateOnly?> onConfirm,
        Action? onDismiss = null,
        bool dismissOnClickOutside = true,
        Func<Node?>? title = null,
        Func<Node?>? headline = null) =>
        MaterialDatePickerDialog.Show(host, state, onConfirm, onDismiss, dismissOnClickOutside,
            new MaterialDatePickerSlots(title, headline));

    /// <summary>Shows a date-range modal. Confirmation requires both endpoints; cancellation restores the range, the month and the form.</summary>
    /// <param name="host">The window to show it in.</param>
    /// <param name="state">The picker's state.</param>
    /// <param name="onConfirm">Receives the range when OK is pressed.</param>
    /// <param name="onDismiss">Runs when the dialog is cancelled or dismissed.</param>
    /// <param name="dismissOnClickOutside">Whether a press outside the dialog cancels it.</param>
    /// <param name="title">Builds the title in place of the picker's own; a builder that returns <see langword="null"/>
    /// leaves the title out. Source: DatePicker.kt, <c>title</c>.</param>
    /// <param name="headline">Builds the headline in place of the picker's own, which shows the selection; a builder
    /// that returns <see langword="null"/> leaves it out. Source: DatePicker.kt, <c>headline</c>.</param>
    public static MaterialDatePickerDialogSession DateRangePickerDialog(
        WindowHost host,
        MaterialDateRangePickerState state,
        Action<DateOnly, DateOnly> onConfirm,
        Action? onDismiss = null,
        bool dismissOnClickOutside = true,
        Func<Node?>? title = null,
        Func<Node?>? headline = null) =>
        MaterialDatePickerDialog.ShowRange(host, state, onConfirm, onDismiss, dismissOnClickOutside,
            new MaterialDatePickerSlots(title, headline));

    /// <summary>Attaches a single-date popup to <paramref name="anchor"/>. Cancel and light-dismiss restore the opening
    /// selection; OK invokes <paramref name="onConfirm"/> and closes.</summary>
    /// <param name="anchor">The control the popup is attached to.</param>
    /// <param name="isOpen">Whether the popup is open; tracked.</param>
    /// <param name="close">Closes the popup.</param>
    /// <param name="state">The picker's state.</param>
    /// <param name="onConfirm">Receives the selection when OK is pressed.</param>
    /// <param name="onDismiss">Runs when the popup is cancelled or dismissed.</param>
    /// <param name="title">Builds the title in place of the picker's own; a builder that returns <see langword="null"/>
    /// leaves the title out. Source: DatePicker.kt, <c>title</c>.</param>
    /// <param name="headline">Builds the headline in place of the picker's own, which shows the selection; a builder
    /// that returns <see langword="null"/> leaves it out. Source: DatePicker.kt, <c>headline</c>.</param>
    public static PopupNode DockedDatePicker(
        Node anchor,
        Func<bool> isOpen,
        Action close,
        MaterialDatePickerState state,
        Action<DateOnly?> onConfirm,
        Action? onDismiss = null,
        Func<Node?>? title = null,
        Func<Node?>? headline = null) =>
        MaterialDatePickerDocked.Create(anchor, isOpen, close, state, onConfirm, onDismiss,
            new MaterialDatePickerSlots(title, headline));

    /// <summary>Attaches a range popup to <paramref name="anchor"/>. OK remains open until both dates are selected.</summary>
    /// <param name="anchor">The control the popup is attached to.</param>
    /// <param name="isOpen">Whether the popup is open; tracked.</param>
    /// <param name="close">Closes the popup.</param>
    /// <param name="state">The picker's state.</param>
    /// <param name="onConfirm">Receives the range when OK is pressed.</param>
    /// <param name="onDismiss">Runs when the popup is cancelled or dismissed.</param>
    /// <param name="title">Builds the title in place of the picker's own; a builder that returns <see langword="null"/>
    /// leaves the title out. Source: DatePicker.kt, <c>title</c>.</param>
    /// <param name="headline">Builds the headline in place of the picker's own, which shows the selection; a builder
    /// that returns <see langword="null"/> leaves it out. Source: DatePicker.kt, <c>headline</c>.</param>
    public static PopupNode DockedDateRangePicker(
        Node anchor,
        Func<bool> isOpen,
        Action close,
        MaterialDateRangePickerState state,
        Action<DateOnly, DateOnly> onConfirm,
        Action? onDismiss = null,
        Func<Node?>? title = null,
        Func<Node?>? headline = null) =>
        MaterialDatePickerDocked.CreateRange(anchor, isOpen, close, state, onConfirm, onDismiss,
            new MaterialDatePickerSlots(title, headline));

    /// <summary>
    /// Creates a date-range picker for caller-owned state: months listed one under another, and a text input form of two
    /// fields. It fills the width it is given, and its months fill the height: give it a bounded height.
    /// </summary>
    /// <param name="state">The picker's state.</param>
    /// <param name="showModeToggle">Whether the header offers the switch between the calendar and text input.</param>
    /// <param name="title">Builds the title in place of the picker's own; a builder that returns <see langword="null"/>
    /// leaves the title out. Source: DatePicker.kt, <c>title</c>.</param>
    /// <param name="headline">Builds the headline in place of the picker's own, which shows the selection; a builder
    /// that returns <see langword="null"/> leaves it out. Source: DatePicker.kt, <c>headline</c>.</param>
    public static Node DateRangePicker(MaterialDateRangePickerState state, bool showModeToggle = true,
        Func<Node?>? title = null, Func<Node?>? headline = null) =>
        MaterialDateRangePicker.Create(state, showModeToggle, new MaterialDatePickerSlots(title, headline));

    /// <summary>Creates a picker backed by caller-owned observable state.</summary>
    public static MaterialTimePickerNode TimePicker(MaterialTimePickerState state, string? accessibleName = null) => MaterialTimePicker.Create(state, accessibleName);

    /// <summary>
    /// Creates a picker backed by caller-owned time getter and setter. <paramref name="use24HourClock"/> left
    /// <see langword="null"/> uses any explicit time format or culture, then the user's clock preference.
    /// </summary>
    public static MaterialTimePickerNode TimePicker(
        Func<TimeOnly> time,
        Action<TimeOnly> setTime,
        bool? use24HourClock = null,
        CultureInfo? culture = null,
        DateTimeFormatInfo? timeFormat = null,
        string? accessibleName = null) =>
        MaterialTimePicker.Create(time, setTime, use24HourClock, culture, timeFormat, accessibleName);

    /// <summary>
    /// The dialog's own label for a form, from TimePickerDialogDefaults.Title: "Select Time" for the clock and the wheels,
    /// "Enter Time" for text input.
    /// </summary>
    /// <param name="mode">The form the dialog shows.</param>
    public static string TimePickerDialogTitle(MaterialTimePickerDisplayMode mode) => MaterialTimePickerDialog.TitleFor(mode);

    /// <summary>
    /// Builds the time picker dialog's surface, with an isolated draft; Confirm commits and Cancel leaves caller state
    /// untouched. The title follows the form the draft shows unless the caller names its own, and the draft's form starts
    /// as the state's. The surface is as large as its content, for a host that centres it over its own scrim;
    /// <see cref="TimePickerDialog"/> shows it modally with one.
    /// </summary>
    /// <param name="state">The time the dialog starts from and commits to.</param>
    /// <param name="onConfirm">Receives the time when it is confirmed.</param>
    /// <param name="onCancel">Runs when the dialog is cancelled.</param>
    /// <param name="title">The dialog's title, in place of the one for the form shown.</param>
    /// <param name="confirmButton">Builds the confirm button from the action that commits the time, which does nothing
    /// while the typed time is not valid; <see langword="null"/> for the dialog's OK. Source: TimePickerDialog.kt,
    /// <c>confirmButton</c>.</param>
    /// <param name="dismissButton">Builds the dismiss button from the action that cancels; <see langword="null"/> for the
    /// dialog's Cancel. Source: TimePickerDialog.kt, <c>dismissButton</c>.</param>
    public static Node TimePickerDialogBody(
        MaterialTimePickerState state,
        Action<TimeOnly> onConfirm,
        Action onCancel,
        string? title = null,
        Func<Action, Node>? confirmButton = null,
        Func<Action, Node>? dismissButton = null) =>
        MaterialTimePickerDialog.Create(state, onConfirm, onCancel, title,
            buttons: new MaterialTimePickerDialogButtons(confirmButton, dismissButton));

    /// <summary>
    /// Shows a modal picker with an isolated draft, committing only when Confirm is invoked. Escape cancels it, and so
    /// does a click outside it unless <paramref name="dismissOnClickOutside"/> is false.
    /// </summary>
    /// <param name="host">The window to show it in.</param>
    /// <param name="state">The time the dialog starts from and commits to.</param>
    /// <param name="onConfirm">Receives the time when it is confirmed.</param>
    /// <param name="onCancel">Runs when the dialog is cancelled.</param>
    /// <param name="title">The dialog's title, in place of the one for the form shown.</param>
    /// <param name="dismissOnClickOutside">Whether a press outside the dialog cancels it.</param>
    /// <param name="confirmButton">Builds the confirm button from the action that commits the time, which does nothing
    /// while the typed time is not valid; <see langword="null"/> for the dialog's OK. Source: TimePickerDialog.kt,
    /// <c>confirmButton</c>.</param>
    /// <param name="dismissButton">Builds the dismiss button from the action that cancels; <see langword="null"/> for the
    /// dialog's Cancel. Source: TimePickerDialog.kt, <c>dismissButton</c>.</param>
    public static MaterialTimePickerDialogSession TimePickerDialog(
        WindowHost host,
        MaterialTimePickerState state,
        Action<TimeOnly>? onConfirm = null,
        Action? onCancel = null,
        string? title = null,
        bool dismissOnClickOutside = true,
        Func<Action, Node>? confirmButton = null,
        Func<Action, Node>? dismissButton = null) =>
        MaterialTimePickerDialog.Show(host, state, onConfirm, onCancel, title, dismissOnClickOutside,
            buttons: new MaterialTimePickerDialogButtons(confirmButton, dismissButton));

    /// <summary>
    /// Builds the titleless vibrant time picker surface for a custom host. The dialog keeps its accessible name.
    /// Confirm commits a valid draft. Cancel leaves the original time alone.
    /// </summary>
    /// <param name="state">The time the dialog starts from and commits to.</param>
    /// <param name="onConfirm">Receives the time when it is confirmed.</param>
    /// <param name="onCancel">Runs when the dialog is cancelled.</param>
    /// <param name="accessibleName">The dialog's accessible name, in place of the one for the form shown.</param>
    /// <param name="confirmButton">Builds the confirm button from the action that commits the time, which does nothing
    /// while the typed time is not valid; <see langword="null"/> for the dialog's OK. Source: TimePickerDialog.kt,
    /// <c>confirmButton</c>.</param>
    /// <param name="dismissButton">Builds the dismiss button from the action that cancels; <see langword="null"/> for the
    /// dialog's Cancel. Source: TimePickerDialog.kt, <c>dismissButton</c>.</param>
    public static Node VibrantTimePickerDialogBody(
        MaterialTimePickerState state,
        Action<TimeOnly> onConfirm,
        Action onCancel,
        string? accessibleName = null,
        Func<Action, Node>? confirmButton = null,
        Func<Action, Node>? dismissButton = null) =>
        MaterialTimePickerDialog.Create(state, onConfirm, onCancel, accessibleName, vibrant: true,
            buttons: new MaterialTimePickerDialogButtons(confirmButton, dismissButton));

    /// <summary>
    /// Shows a vibrant time picker with a private draft, compact padding and no visible heading. The accessible name
    /// follows the active form unless supplied. Escape and, by default, a press outside cancel the draft.
    /// </summary>
    /// <param name="host">The window to show it in.</param>
    /// <param name="state">The time the dialog starts from and commits to.</param>
    /// <param name="onConfirm">Receives the time when it is confirmed.</param>
    /// <param name="onCancel">Runs when the dialog is cancelled.</param>
    /// <param name="accessibleName">The dialog's accessible name, in place of the one for the form shown.</param>
    /// <param name="dismissOnClickOutside">Whether a press outside the dialog cancels it.</param>
    /// <param name="confirmButton">Builds the confirm button from the action that commits the time, which does nothing
    /// while the typed time is not valid; <see langword="null"/> for the dialog's OK. Source: TimePickerDialog.kt,
    /// <c>confirmButton</c>.</param>
    /// <param name="dismissButton">Builds the dismiss button from the action that cancels; <see langword="null"/> for the
    /// dialog's Cancel. Source: TimePickerDialog.kt, <c>dismissButton</c>.</param>
    public static MaterialTimePickerDialogSession VibrantTimePickerDialog(
        WindowHost host,
        MaterialTimePickerState state,
        Action<TimeOnly>? onConfirm = null,
        Action? onCancel = null,
        string? accessibleName = null,
        bool dismissOnClickOutside = true,
        Func<Action, Node>? confirmButton = null,
        Func<Action, Node>? dismissButton = null) =>
        MaterialTimePickerDialog.Show(host, state, onConfirm, onCancel, accessibleName, dismissOnClickOutside, vibrant: true,
            buttons: new MaterialTimePickerDialogButtons(confirmButton, dismissButton));

    /// <summary>Creates an action item with an optional leading icon and a tracked enabled state.</summary>
    /// <param name="label">The item's label.</param>
    /// <param name="onClick">What invoking it does; the menu then closes.</param>
    /// <param name="icon">A leading icon, or <see langword="null"/>.</param>
    /// <param name="isEnabled">Whether it is enabled; tracked. <see langword="null"/> for always.</param>
    /// <param name="supporting">
    /// A second line under the label, from Menu.kt's <c>supportingText</c>: bodyMedium under a labelLarge label, which
    /// makes the row taller than an item without one.
    /// </param>
    /// <param name="trailing">
    /// Text at the item's end, from Menu.kt's <c>trailingContent</c> — a shortcut hint or a count that continues the row.
    /// </param>
    public static MenuEntry MenuItem(
        string label,
        Action onClick,
        VectorPath? icon = null,
        Func<bool>? isEnabled = null,
        string? supporting = null,
        string? trailing = null) =>
        MaterialMenus.Item(label, onClick, icon, isEnabled, supporting, trailing);

    /// <summary>Creates a tracked toggle row.</summary>
    public static MenuEntry ToggleMenuItem(
        string label,
        Func<bool> isChecked,
        Action<bool> onChanged,
        VectorPath? icon = null,
        string? accelerator = null,
        Func<bool>? isEnabled = null) =>
        MaterialMenus.Toggle(label, isChecked, onChanged, icon, accelerator, isEnabled);

    /// <summary>Creates a tracked radio row for a selected value.</summary>
    public static MenuEntry RadioMenuItem(
        string label,
        Func<bool> isSelected,
        Action onSelected,
        VectorPath? icon = null,
        string? accelerator = null,
        Func<bool>? isEnabled = null) =>
        MaterialMenus.Radio(label, isSelected, onSelected, icon, accelerator, isEnabled);

    /// <summary>Creates a separator between menu groups.</summary>
    public static MenuEntry MenuSeparator() => MaterialMenus.Separator();

    /// <summary>Creates a passive surface around the content.</summary>
    /// <param name="content">The content, laid out at the surface's own size.</param>
    public static MaterialSurfaceNode Surface(Node content) => MaterialSurface.Create(content);

    /// <summary>
    /// A scrim that obscures what is behind a modal surface of the caller's own: Scrim.kt's Scrim. It is as large as its
    /// parent allows and draws the scrim role at 0.32, times <paramref name="alpha"/>.
    /// </summary>
    /// <param name="onClick">What a tap on the scrim does, usually closing the surface; <see langword="null"/> for a
    /// decorative scrim, which has no click and is hidden from assistive technology.</param>
    /// <param name="contentDescription">What a click dismisses, for assistive technology; "Dismiss" by default. Ignored
    /// without <paramref name="onClick"/>.</param>
    /// <param name="alpha">The scrim's alpha from 0 to 1, tracked and coerced to that range; 1 by default.</param>
    /// <param name="color">The scrim's role, drawn as it is; the scrim role at 0.32 by default.</param>
    public static Node Scrim(Action? onClick = null, string? contentDescription = null, Func<float>? alpha = null,
        ColorToken? color = null) =>
        MaterialScrim.Create(onClick, contentDescription, alpha, color);

    /// <summary>Makes a configured surface clickable: a button that presses like one, with the shared ripple, focus ring
    /// and button semantics.</summary>
    /// <param name="surface">The surface, configured before it is handed over — its fill, shape and content role are what
    /// the button draws and clips to.</param>
    /// <param name="onClick">What activating it does.</param>
    /// <param name="name">The accessible name.</param>
    public static Node ClickableSurface(MaterialSurfaceNode surface, Action onClick, string name) => MaterialSurface.Clickable(surface, onClick, name);

    /// <summary>Makes a configured surface selectable: a check box in semantics that shows the shared press indication and
    /// keeps a selected state the caller owns.</summary>
    /// <param name="surface">The surface, configured before it is handed over.</param>
    /// <param name="isSelected">Reads the selected state; tracked.</param>
    /// <param name="onSelected">Called with the next state when the surface is activated.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="role">The role assistive technologies see; a check box by default.</param>
    public static Node SelectableSurface(
        MaterialSurfaceNode surface,
        Func<bool> isSelected,
        Action<bool> onSelected,
        string name,
        SemanticRole role = SemanticRole.CheckBox) =>
        MaterialSurface.Selectable(surface, isSelected, onSelected, name, role);

    /// <summary>
    /// The content role paired with a background role, as Compose's <c>contentColorFor</c>: a container's content on the
    /// container, the on-surface role for every surface role, and the pairing each of the fixed roles carries. A role
    /// the scheme pairs with nothing gives no token (<see cref="ColorToken.IsDefined"/> is false).
    /// </summary>
    /// <param name="fill">The background role.</param>
    public static ColorToken SurfaceContentColor(ColorToken fill) => MaterialSurface.ContentColorFor(fill);
}
