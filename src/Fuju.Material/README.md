# Fuju.Material

`Fuju.Material` is an opt-in Material 3 Expressive package built on the public `Fuju` API. It has no dependency on
`Fuju.Fluent` and adds no module initializer.

## Install for an application

For an application created with `Fuju.Sdk`, reference `Fuju.Material`, disable the SDK's Fluent reference, and install
Material explicitly before creating its first window:

```xml
<PropertyGroup>
  <FujuFluent>false</FujuFluent>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="Fuju.Material" Version="0.1.0-preview.*" />
</ItemGroup>
```

```csharp
using Fuju.Material;

MaterialDesign.Install();
```

Applications that do not use the SDK can reference `Fuju.Material` directly and make the same call before the first
window. The package never changes `AppTheme.Design` merely because a Material theme or control is used. `Install()` is
the explicit application-wide choice. An application can derive from `MaterialDesign` and replace one presenter.

## Themes and controls

`MaterialTheme.Light`, `Dark`, `HighContrast` and `Expressive(seed, variant, contrast)` are ordinary `Theme` values. Assign
them to `AppTheme.Light`/`Dark` or use `.Theme(MaterialTheme.Light)` on one subtree. Core roles in those themes are
aliases of Material roles, so a theme override of `MaterialColors.Primary`, for example, also updates
`ThemeColors.Accent`. Using a Material theme as a subtree does not replace the application's design or presenters.

Every control is created through **`MaterialUI`**, the package's one factory entry: `MaterialUI.FilledButton(...)`,
`MaterialUI.OutlinedTextField(...)`, `MaterialUI.TimePicker(...)`. A control's own type keeps its public constants,
nested enums and metrics (`MaterialButton.TouchTargetSize`, `MaterialFab.ColorPreset`); it no longer carries public
factories. Input, focus, semantics, text bindings and IME behavior come from Fuju's core editor and behavior APIs. The
core's popups, menus, text-field frame, lists, trees, tables, grids and selection indicator use Material's presenters when
`MaterialDesign` is installed.

| Area | `MaterialUI` factories |
| --- | --- |
| Actions | `FilledButton`, `ElevatedButton`, `FilledTonalButton`, `OutlinedButton`, `TextButton`, the `…ToggleButton` forms, `IconButton` and its filled/tonal/outlined forms, `ToggleIconButton`, `Fab`/`SmallFab`/`MediumFab`/`LargeFab`/`ExtendedFab`/`ShapedFab`, `AnimatedFab`, `ToggleFab`, `FabMenu`, `ButtonGroup`, `ConnectedButtonGroup`, `SplitButton`, `FloatingToolbar`, `DockedToolbar`, `FlexibleBottomAppBar` |
| Selection | `Checkbox`, `RadioButton`, `Switch`, `AssistChip`/`FilterChip`/`InputChip`/`SuggestionChip` and their elevated forms, `SingleChoiceSegmentedButton`, `MultiChoiceSegmentedButton`, `Slider`/`CenteredSlider`/`VerticalSlider`/`RangeSlider`, `ListItem`, `SelectableListItem`, `RadioListItem`, `ListGroup`, `ListHeading` |
| Text and search | `FilledTextField`, `OutlinedTextField`, `FilledPasswordTextField`, `OutlinedPasswordTextField`, `ExposedDropdownMenu`, `SearchBar`, `DockedSearchBar`, `DockedSearchBarWithGap`, `TopSearchBar`, `FullScreenSearch` |
| Navigation and layout | `Scaffold`, `NavigationBar`, `ShortNavigationBar`, `NavigationRail`, `AnimatedNavigationRail`, `WideNavigationRail`, `PermanentNavigationDrawer`, `ModalNavigationDrawer`, `DismissibleNavigationDrawer`, `SmallAppBar`, `MediumAppBar`, `LargeAppBar`, `TwoRowsAppBar`, the flexible and search bars, `BottomAppBar`, `TabRow`, `HorizontalDivider`, `VerticalDivider`, `VerticalDragHandle` |
| Surfaces and feedback | `Surface`, `Scrim`, `ClickableSurface`, `SelectableSurface`, `FilledCard`, `ElevatedCard`, `OutlinedCard`, `DotBadge`, `ValueBadge`, `CountBadge`, `Badge`, `AttachBadge`, `LinearProgress`, `CircularProgress`, `WavyLinearProgress`, `WavyCircularProgress`, the loading indicator forms, `PullToRefreshBox`, `NonInteractiveScrollbar`, `Snackbar`, `Label`, `LabelSurface`, `TooltipBox`, `PlainTooltipSurface`, `RichTooltip`, `RichTooltipSurface` |
| Overlays and pickers | `Dialog`, `AlertDialog`, `BasicAlertDialog`, `FullScreenDialog`, `BottomSheet`, `BottomSheetScaffold`, `ModalBottomSheet`, `SideSheet`, `ModalSideSheet`, `DatePicker`, `DateRangePicker`, `DockedDatePicker`, `DatePickerDialog`, `TimePicker`, `TimePickerDialog`, `VibrantTimePickerDialog`, `ScrollField`, `Carousel`, `MenuItem`, `ToggleMenuItem`, `RadioMenuItem`, `MenuSeparator` |

The Material Gallery sample pairs interactive examples with the C# expression that builds each one. Its Foundations page
shows the colour roles, the type scale and the icon set against the live theme, and each family page follows the same
page header and example card. Its Badges page
covers standalone dots and text counts, reactive counts, and logical top-end attachment. Dividers demonstrates full
and inset horizontal rules plus vertical rules. Lists covers one, two and three-line items, leading/supporting/trailing
content, continuous and segmented groups, selectable and disabled states, and a scrollable list.

`AnimatedFab(fab, () => show)` scales and fades a floating button on separate springs, the theme's fast spatial and
fast effects springs unless the caller passes its own. The default pivot is the bottom end. The button keeps its size through the fade, then leaves the layout and the
accessibility tree. Changing direction partway through keeps the current scale and opacity.

`ToggleFab` is the standalone floating toggle. It reports a checked state and keeps the same focusable
`Button` throughout the morph. The two icons switch halfway through. Its initial and checked container
roles determine the icon colours, and the default alignment is the top end in either layout direction.

Pass `MaterialFabMenuSize.Medium` or `MaterialFabMenuSize.Large` after the two icons in `MaterialUI.FabMenu` to
start with an 80 or 96 px toggle. It shrinks to a 56 px close button as the actions appear.
Pressing outside the menu closes it, even on a blank surface. A control under the press still receives it.

On a clock face, activate the hour or minute selector to focus its number. Move with the arrow keys, choose with
Enter or Space, then use Tab to move on or Shift+Tab to return to the selector.

The Time Picker page demonstrates controlled 12 and 24 hour clock, input and scroll modes and a modal dialog that
commits its draft on confirmation or discards it on cancellation. The Date Picker page demonstrates single dates and ranges,
localized text entry, docked and modal surfaces, and explicit commit/cancel. Loading Indicators demonstrates contained
and uncontained shape morphing with determinate progress and reduced-motion-aware indeterminate animation.

`FlexibleBottomAppBar` uses the same layout as `DockedToolbar`. Set `expandedHeight`, `contentPadding`
and the container and content colour roles, or use `MaterialDockedToolbarArrangement.Fixed` with
`fixedSpacing` to centre a group of actions. The default height is 64. The bar scrolls horizontally
when its actions need more room, keeping the keyboard and touch targets reachable.

`MaterialFloatingToolbar` names the Compose with-FAB overloads `HorizontalWithFab` and `VerticalWithFab`; Compose does
not define a separate docked toolbar form. The FAB sits beside the toolbar surface in those variants.
The floating toolbars that take `expanded` also take `colors`, `contentPadding`, `cornerRadius` and the expanded and
collapsed shadow elevations, as Compose's do. `FloatingToolbarFab` reads the FAB roles of the same colours. A corner role
stands in for Compose's `Shape`. The `FloatingToolbar` whose FAB is its own toggle and the forms without `expanded` keep
the defaults.

## Exposed dropdowns

`FilledExposedDropdownMenu` and `OutlinedExposedDropdownMenu` take either a selected index for a read-only
choice or text for an editable field. The `ExposedDropdownMenu` overloads take the field variant first.

A read-only dropdown has one tab stop and announces the selected option as its value. Pass
`MaterialMenus.Variant.Standard` or `MaterialMenus.Variant.Vibrant` before the index to add a check
and a selected background to the menu. Omit the menu variant for classic rows.

```csharp
var repeat = new Signal<int>(1);
Node frequency = MaterialUI.FilledExposedDropdownMenu(MaterialMenus.Variant.Standard,
    () => repeat.Value, index => repeat.Value = index, ["Daily", "Weekly", "Monthly"], "Repeat");
```

An editable dropdown filters its options as you type.

```csharp
var destination = new Signal<string>("");
var menu = MaterialUI.OutlinedExposedDropdownMenu(
    () => destination.Value, text => destination.Value = text,
    ["Berlin", "Montréal", "Mountain View", "Oslo"], "Destination");
menu.Field.Placeholder("Start typing a city");
```

Type `mt` to see Montréal and Mountain View with the matching letters underlined. Supply
`matches: (option, query) => option.StartsWith(query, StringComparison.OrdinalIgnoreCase)` for a
prefix filter without underlining. A `StateList<string>` can fill or change while the menu is open.
The optional `onSelected` callback receives the index in the original list after the field writes the
chosen text. A draft that matches nothing stays editable.

Use Up or Down to move through matches, Enter to choose and Escape to keep the draft. Enter also
opens a closed menu. A first Tab in an open menu with no highlighted option moves to the first
match. Another Tab leaves the field. A program can use `menu.Open()`, `menu.Close()`, `menu.IsExpanded`
and `menu.HighlightedIndex`. The last is the original option index or -1.

## Search

Pass a `MaterialSearchInput` to `SearchBar`, `DockedSearchBar`, `DockedSearchBarWithGap`, `TopSearchBar` or
`FullScreenSearch` to supply a hint, icon buttons, a prefix or a suffix. The shorter calls taking a query
and a change handler are still available. Results are built while the search is open. A change to the
query or to another signal read by the results function updates them.

```csharp
var query = new Signal<string>("");
var state = new MaterialSearchBarState();
var input = new MaterialSearchInput(() => query.Value, text => query.Value = text,
    "Search topics", onSubmit: text => state.Collapse())
{
    Placeholder = static () => "Topic name",
};

Node search = MaterialUI.SearchBar(input, () =>
{
    string topic = query.Value;
    return MaterialUI.TextButton("Use " + topic, state.Collapse);
}, state, MaterialFullScreenSearch.Expansion.Contained);
```

The contained form keeps a rounded field over a full-window surface. Leave out the last argument for a
field that grows into the surface with a divider above its results. Both keep the same editor and selection.
Tab to the field, type or press Down to expand, then use Down and Up to reach a suggestion and return.
Enter in the field calls the submit action. Escape returns to the bar. The caller decides when to close
after submitting or choosing a suggestion.

A trailing icon replaces the clear button. A leading icon replaces the collapsed search glyph. Set
`ExpandedLeadingIcon` to supply an alternative to Back. Keep an input with node slots to one bar.
Give `TopSearchBar` or `SearchAppBar` a `scrollBehavior` and use its `Bind` on the page's scroller
to change the bar and field colours together. See the [search examples](https://github.com/eimsound/Fuju.Material/blob/main/samples/MaterialGallery/SearchPage.cs).

## Top app bar titles

`MaterialUI.MediumAppBar(() => UI.Text("Library"))` builds a 112-pixel bar with a HeadlineSmall title.
`LargeAppBar` uses 152 pixels and HeadlineMedium. Pass a factory that creates a fresh title each time.
It runs twice when the bar is built. Scrolling cross-fades the expanded title into the 64-pixel bar's
TitleLarge copy. The two titles take turns in the accessibility tree.

`TwoRowsAppBar` accepts distinct title and subtitle nodes for the two rows, their combined expanded height,
the compact height and an alignment of `Align.Start`, `Align.Center` or `Align.End`. The expanded group sits
at the bottom. The flexible bars also accept one title that travels between the rows.

## Sharing a drag with the app bar

Bind the behaviour to the scroller that owns the rows. Wrap that scroller in a refresh box if the
list can reload. With `ExitUntilCollapsed`, one downward drag can reach the first row, expand the
title and pull the indicator. `EnterAlways` brings the bar back as soon as the drag changes direction.
`Pinned` keeps its height and changes the surface colour as the content moves beneath it.

```csharp
var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
var title = MaterialUI.MediumFlexibleAppBar(UI.Text("Inbox"), scrollBehavior: behavior);
var items = new[] { "Design review", "Release notes", "Invitations" };
var list = behavior.Bind(UI.List(() => items, item => item, item => MaterialUI.ListItem(UI.Text(item))));
var page = UI.Column(title, list.Grow()).AlignItems(Align.Stretch);
```

The [build history example](https://github.com/eimsound/Fuju.Material/blob/main/samples/MaterialGallery/PullToRefreshPage.cs)
adds a refresh action and a virtual list. A bottom bar or floating toolbar can bind to the same
scroller to follow the distance the content actually travels.

When two tabs share a top bar, call `Bind` with the selected tab's scroller in the tab change
handler. The [mail folders example](https://github.com/eimsound/Fuju.Material/blob/main/samples/MaterialGallery/AppBarsPage.cs)
keeps both lists mounted so each one remembers its position.

## Slider steps and drags

A slider sets the value it works out from the one it shows. Where others change that value too, take the
step itself with `OnStep`. The arrow and page keys and an assistive technology's increment and decrement
then call the handler with how far to move and set nothing.

```csharp
var level = new Signal<double>(20);
var slider = MaterialUI.Slider(() => level.Value, v => level.Value = v, 0, 100, name: "Level")
    .OnStep(amount => level.Value = Math.Clamp(level.Value + amount, 0, 100))
    .OnDrag(e =>
    {
        if (e.Phase is DragPhase.Ended or DragPhase.Cancelled)
            Console.WriteLine("One edit, up to " + level.Value);
    });
```

The amount is negative towards the minimum, whichever way the slider runs. It is not snapped to a stop, and it
is handed over at the ends of the range too. `Home`, `End`, a tap, a drag and a value set by assistive
technology still go to the setter. Each handle of a range slider takes its own steps, with
`range.StartThumb.OnStep(...)` and `range.EndThumb.OnStep(...)`.

`OnDrag` reports where a pointer's drag or tap starts and ends around the values it sets, so that they can be
one edit. `OnValueChangeFinished` runs at the end of every change, one made of handed-over steps included.

## Lists, trees, tables and grids

Fuju's own `ListView`, `TreeView`, `TableView` and `GridView` take Material's look once `MaterialDesign` is installed; there
is nothing to call. Their rows and tiles have a list item's selected container and state layers, and rows of lists and
trees its shapes, ripple and checkbox too; the box of a tree's item is indeterminate while only some of the items under it
are selected. Rows keep the height the control gives them, so ask for Material's:

```csharp
var mail = UI.ListView(() => new[] { "Inbox", "Sent", "Drafts" }, name => name, name => UI.Text(name))
    .ItemHeight(MaterialListTokens.OneLineHeight)
    .Selects(SelectionMode.Toggle); // Each row has a checkbox.
```

Compose has no tree, table or grid of selectable tiles. Theirs is a look of this package made from the roles, shapes and
type a list item, a card and a checkbox have. `UI.SelectionIndicator` draws a tab row's primary indicator.

To change one, derive from `MaterialListPresenter`, `MaterialTableViewPresenter`, `MaterialGridViewPresenter` or
`MaterialSelectionIndicatorPresenter` and pass it to the control. To change a colour, set the core's token (such as
`ListViewStyles.ItemBackgroundSelected`) in a theme. A Material theme used without `MaterialDesign` gives the core's own
shapes Material's colours. See the
[data views page](https://github.com/eimsound/Fuju.Material/blob/main/samples/MaterialGallery/DataViewsPage.cs).

## Scrollbars

With `MaterialDesign` installed, the scroll bars of every scroller, list and text box have Material's look: a rounded
thumb in the outline role that fades after a pause, without a track or arrows, and thicker under the pointer. They are
dragged and pressed as Fuju's own. Derive from `MaterialScrollBarPresenter` to change one of its measures.

To show a position cue over a scroll view or a virtual list, put the bar after the scroller in a
bounded stack. Leave scrolling and input to the scroller. Turn off its built-in bar on the same axis.

```csharp
var list = UI.ScrollView(UI.Column(UI.Text("First"), UI.Text("Last")).Gap(600)).ScrollBars(false);
var panel = UI.Stack(list, MaterialUI.NonInteractiveScrollbar(list))
    .AlignItems(Align.Stretch).Height(280);
```

The bar appears on movement and fades out after a pause. Set `isFadeEnabled: false` for a persistent
bar or pass `Orientation.Horizontal` for a bar along the bottom. Both axes follow the reading direction.
See the [palette and virtual list](https://github.com/eimsound/Fuju.Material/blob/main/samples/MaterialGallery/ScrollbarsPage.cs).

## Pull to refresh

Wrap the list in `PullToRefreshBox`. Pull down until the list reaches the top, keep pulling past the
threshold and release to request a refresh. Moving back up hides the indicator before scrolling the list.
The application owns the busy flag. Set it when loading starts and clear it when the operation completes,
including on failure. A button can use the same action so keyboard and assistive technology users can
also refresh.

```csharp
var refreshing = new Signal<bool>(false);
void Refresh() => refreshing.Value = true;

var list = UI.ScrollView(UI.Text("Inbox"));
var box = MaterialUI.PullToRefreshBox(() => refreshing.Value, Refresh, list,
    indicator: MaterialPullToRefreshDefaults.LoadingIndicator);
var button = MaterialUI.TextButton("Refresh", Refresh).Enabled(() => !refreshing.Value);
// After loading the new items, set refreshing.Value = false.
```

Omit `indicator` for a circular arrow that becomes a spinner. The Expressive form above morphs as the
user pulls. A custom indicator can read `state.DistanceFraction` and `state.IsRefreshing`. The fraction
is zero when hidden, one at the threshold and up to two on an overpull. `threshold` measures the pull
after resistance has halved the distance. `maxDistance` sets the indicator's resting position during a
refresh. Both default to 80 logical pixels. See the [inbox example](https://github.com/eimsound/Fuju.Material/blob/main/samples/MaterialGallery/PullToRefreshPage.cs).

## Localisation

The controls work without a translation file. The interface language supplies labels, day and month names,
day periods and screen reader messages. The region supplies the calendar's first day of the week and the order,
separators and digits of numeric dates. The user's choice of a 12 or 24-hour clock is independent.

Use the same picker state while changing how it is presented. In this example the calendar initially follows the
system. Setting the signal changes its labels to Simplified Chinese and uses British dates with Monday first.

```csharp
var locale = new Signal<UiLocale>(UiLocale.System);
var state = new MaterialDatePickerState(new DateOnly(2026, 4, 3));
Node calendar = MaterialUI.DatePicker(state).Provide(UiLocale.Key, locale);

// In a handler
locale.Value = new UiLocale("zh-Hans", "en-GB");
```

The calendar keeps 3 April selected and writes `03/04/2026` in its input. To display the value elsewhere,
update a signal in `SelectionChanged`. Read the locale inside the binding so the label updates on a change
of region even when the selection stays the same.

```csharp
var selected = new Signal<DateOnly?>(state.SelectedDate);
state.SelectionChanged += date => selected.Value = date;
Node summary = UI.Text(() => selected.Value is { } day ? UiLocale.Current.Dates.ShortDate(day) : "—")
    .Provide(UiLocale.Key, locale);
```

Pass `firstDayOfWeek` or `use24HourClock` to fix just that setting. An explicit `dateFormat` or `timeFormat`
takes precedence over the corresponding defaults from `culture`. A date or time being typed keeps its input
rules until the edit ends. The selected value is a Gregorian `DateOnly` or a `TimeOnly`. The standalone state
methods keep their construction-time settings. Each mounted picker has its own presentation and editing buffer,
so two windows can share a value and show it differently. Read `picker.IsInputValid` for the active time editor.

For application text use a binding such as `MaterialUI.FilledButton(() => AppText.Save, Save)`. A message
in the application's table named `Fuju.Material.DatePickerTitle` overrides just the calendar title. An explicit
control label takes priority. The package ships 85 language and region tables with 88 entries each, including
the English base. Set `FujuControlLanguages` in the application to keep a smaller set in a trimmed publication.
See [Fuju's localisation guide](https://github.com/eimsound/Fuju/blob/main/docs/guide/localisation.md).

## Scope and parity

The calendar uses Fuju's Gregorian date data and Compose's numeric input rules. A custom .NET date format
supplies its own patterns. For a culture with a different default calendar the picker uses its Gregorian
calendar, keeping the month title and day grid together. A pattern without a recognised separator falls back
to `yyyy-MM-dd`. The package adapts Compose and Android messages and adds names for controls and actions
particular to Fuju.Material.
A typed date's field holds only its digits and shows the pattern's separators between them, as Compose's
`DateInputTextField` does with an output transformation. On a platform that edits text in native fields of its own,
such as a browser, the field shows the digits without the separators. Its placeholder and accessible name still give
the pattern.
A date picker uses seven 48-pixel targets with 12 pixels of padding on each side at its preferred
width of 360. If constrained more tightly, both pickers divide the available width between the
seven columns and keep the 48-pixel row height. Day circles shrink only when a column is narrower
than 40. Modal and docked surfaces prefer 360 but fit narrower windows, including their action buttons.
In a short window the single picker scrolls vertically above the actions so all six weeks remain reachable.
Resizing during a month change keeps the destination month and keyboard focus. For a long single date the mode switch
moves beside the title and the full date can wrap. In a range headline, the end date moves to a second line if the
two dates would crowd the mode switch.
A date picker's `title` and `headline` builders replace the defaults, and one that returns `null` leaves that part out,
as Compose's nullable slots do. With no title, headline or mode toggle the picker has no header or divider. The
`dateFormatter` given to the picker state writes the month labels, the headline and the dates announced to assistive
technology. Compose gives the formatter and the colours to the composable. Here the formatter belongs to the state, and
colours come from a subtree `Theme`, as with every other control. A time picker dialog's `confirmButton` and
`dismissButton` builders take the dialog's own actions, so a caller's confirm button still ignores a time out of range.
Leaving `dismissButton` out keeps the dialog's Cancel, where Compose then shows no dismiss button: a Fuju dialog needs
a way out besides Escape.
A finger or pen flicking across the single picker at 400 logical pixels per second or faster settles
in that direction. A slower drag settles on the nearest month. A wheel or trackpad supplies offsets
without a release velocity, so the calendar snaps to the nearest page after scrolling stops. While the months move,
the title and the state's displayed month name the month that fills most of the calendar, where Compose names the
first month any part of which shows, so a trackpad's sideways jitter does not flip the title.

A checkbox, radio button or switch can take a label. The labelled row fills the available width
and wraps the text beside the indicator. The whole row is one accessible target, including all
lines of the label. In an unbounded row the control keeps its natural width.

Use `Dialog` for a string title with a message and actions. `AlertDialog` takes nodes for the
optional title, text and icon. Its accessible name is independent of the visible heading.
`BasicAlertDialog` leaves the entire surface to the caller and passes the available width to the
content, normally between 280 and 560 logical pixels. All three keep focus in the dialog and
return it to the opener on close. In a short window an alert can reduce its vertical padding
from 24 to 16 logical pixels and the gap after the text from 24 to 8. Long content scrolls
above the actions.
If the actions themselves cannot fit, they scroll separately. In both alert APIs the caller
can disable Escape or outside dismissal, or supply `onDismissRequest` and call `Dismiss()` to
accept the request. `Close()` finishes without a dismissal notification.

Modal surfaces follow their opening control. When shown through a window alone, they use its focused control,
then its last focused control or page root.

`MaterialTypography` sets size, line height, weight and letter spacing for each role, including its emphasized variant.

A floating label follows one spring for position, size, line height, weight and letter spacing between
`BodyLarge` and `BodySmall`. A field reserves the minimized line from its own theme at the system's
text scale, so changing focus keeps the editing row in place. An outlined label gains the space over
the icons as it rises. The editor and its affixes determine the width, so a long label shrinking into
the outline cannot move neighbouring controls. Inside labels and affixes ellipsise on one line.
A label above the field wraps.

Fuju's editor handles editing, binding, selection, the caret and IME. The field sets its caret colour (primary, or
error while invalid) and fades its placeholder on Compose's effects springs as focus and content change.

Sliders share touch and pen input with a surrounding scroll view. Swiping across the track
scrolls the page. A single thumb moves by the distance past the drag threshold. A range slider
includes the full movement and uses its direction when a finger covers both thumbs. A tap uses
the press location. A cancelled press leaves the current value alone. Compose places the thumb
at the new value immediately. To make changes easier to follow, Fuju updates the value immediately
and moves the thumb and track together on a spring for taps, key presses and changes to bound state.
A drag pressed away from the thumb brings it to the pointer on the same spring, so a click that moves the mouse a
little looks like any other; from there on the thumb moves exactly as far as the pointer does.
When sliders share a value, the one being dragged follows the pointer while the others glide to
the new value. Reduced motion skips the transition.

A slider's [`OnStep` and `OnDrag`](#slider-steps-and-drags) are Fuju's, beside Compose's `onValueChange` and
`onValueChangeFinished`. A handle at the end of its range offers assistive technology only the step back, unless
an `OnStep` handler takes its steps.

A slider's track and handle cannot be replaced, where Compose's `Slider` takes `thumb` and `track` slots. One node
paints the track and handle together, so that a frame never shows them from different values. `MaterialSliderMetrics`
sets the track's height and corner radius and the handle's length. A single slider's `InsetIcon` and `ValueLabel` add
content, and a subtree `Theme` sets the colours.

A press becomes a drag past a distance that depends on what is dragged. Sliders and scroll fields wait 8 logical pixels
for a finger or pen, a Fuju scroll view's touch threshold, and sliders a fraction of that for a mouse, as Compose
scales its touch slop for a mouse. Drawers, rails and app bars wait 8 for any pointer, so that a press on one of their controls
stays a click. Sheets, the vertical drag handle and swipe-to-dismiss rows start at 4. Compose takes the slop from the
platform.

A `VerticalDragHandle` reports horizontal drags for a pane divider. With an `onDrag` handler, it accepts a sideways
drag and leaves a vertical stroke to the surrounding scroll view. The starting event includes the
displacement from the press in `Total.X`. Pass only `isDragged` when a parent owns the gesture.
The Gallery's Drag handle example adds keyboard and accessibility support with `Adjustable` and
uses `Label` to show the width while dragging.

A control's `.ToolTip("Save")` uses Fuju's desktop hover timing and pointer placement with the
Material plain surface. Use `TooltipBox` to place a tooltip relative to the control, to show it
programmatically or to add a caret. A plain tooltip leaves typing, IME and Tab with the window.

```csharp
var hint = new MaterialTooltipState();
Node estimate = MaterialUI.OutlinedButton("Reading time", hint.Open);
MaterialUI.TooltipBox(estimate, hint,
    () => MaterialUI.PlainTooltipSurface(Text("About 6 minutes").Wrap(), showCaret: true),
    MaterialTooltipAnchorPosition.Below, spacing: 12);
```

Mouse entry shows the hint until the mouse leaves. Keyboard focus shows it until focus leaves. A touch or pen
hold shows it for 1.5 seconds or until the finger lifts, whichever is later. `Open()` shows it for 1.5 seconds, and
calling it again restarts the timer. For a tooltip with
actions, use `new MaterialTooltipState(isPersistent: true)` and pass `hasAction: true` to
`TooltipBox` so Tab can reach them, as Compose's `rememberTooltipState(isPersistent)` and `hasAction` pair. `RichTooltip`
pairs them itself: its `MaterialRichTooltipState` is always persistent. A new anchored tooltip dismisses the previous one in the same
window. Each window keeps its own active tooltip. Assistive technology can request a hint or hide
it without activating the underlying control.

`TooltipBox` and `RichTooltip` prefer the space above the anchor, with a four-pixel gap. Choose a side with
`MaterialTooltipAnchorPosition`. Start and end follow changes in reading direction. A popup that
would cross the window edge tries the opposite side and then stays within the window. Return
`PlainTooltipSurface` or `RichTooltipSurface` directly from the factory to add a caret with
`showCaret: true`. It extends eight
pixels into the gap, so use `spacing: 12` to leave four pixels between its tip and the anchor.
Pass `MaterialRichTooltipColors` to choose the container, title, content and action roles.

The `RichTooltip` shortcut opens on keyboard focus or a touch or pen hold. A mouse waits half a second on
entry and has the same time to cross to an action. A hold leaves the tooltip open without taking
focus. A keyboard opening lasts until focus leaves or the user dismisses it. Set
`enableUserInput: false` to open only through `MaterialRichTooltipState.Open()`.

A `MaterialRipple` draws its state layer and ripple over its content, and its layers take no pointer or key input:
content with its own interactive controls keeps them, as a clickable card's nested button does.

Focus shows as Compose's default does, a 0.10 focus state layer. An application that wants the Expressive inset ring, as
one providing `RippleDefaults.InsetFocusRingThemeConfiguration` does, sets `MaterialRipple.DefaultFocusIndicator` to
`InsetRing` before building its controls; a switch then rings its track instead of shading its thumb.

A control's elevation leaves hover over the 150 ms it takes to leave press or focus, where Elevation.kt's
HoveredOutgoingSpec takes 120 ms: a Fuju style chooses a transition by the state it enters, not the one it leaves. Shaped
FABs, cards and surfaces animate their own shadows and use 120 ms.

Fuju draws every shadow, where Compose leaves them to the platform. Each elevation from 1 to 5 (1, 3, 6, 8 and 12
logical pixels) is drawn as two blurred copies of the shape. Modal dialogs draw their own scrim at 0.32 where an
Android dialog window dims what is behind it. A top app bar's scrolled colour is laid over its container, which mixes the
two in sRGB where Compose mixes them in Oklab. They are neighbouring surface tones.

A Fuju layout measures each child once and has no intrinsic measurement, so where Compose asks a child its intrinsic size
first the package works from what one measurement gives. Buttons wrap long labels inside their horizontal padding, leaving room for a leading icon.
Standard split buttons reserve the trailing icon's width
and give both surfaces the height of the leading label and its padding, including at larger text sizes. In the
overload that takes two arbitrary controls, each keeps its own height and the pair is centred.
A `ButtonGroup` works out a pressed button's bump from the widths its buttons had before the press. A standard bottom sheet in a column that does not bound its height has no stops to move
between: its panel keeps its own height under the content.

`MaterialScrollFieldNode` turns as ScrollField's pager does, except as follows. A wheel notch moves one option, where
the pager scrolls a notch's pixels and lets its fling land them. A released drag lands on a spring that starts at
the release velocity and stops on the option, as the pager's snap does. A clicked option is the one under the pointer, where
`animateScrollToOption` may turn the long way round to it. A finger or pen uses the same 8-pixel drag threshold as a Fuju scroll view.
Only vertical travel past it turns the wheel. A mouse turns it with its own wheel or by a click on an option, and does
not drag it, as it drags none of Compose's scrollers.
A press stops a moving wheel immediately. A sideways drag can still scroll the surrounding page.
Assistive technology gets one spin button per wheel. It announces the requested option and
accepts its zero-based index, or the actual hour or minute in a time picker. Stepping wraps.
Setting a specific value clamps to the options, independent of the pager's virtual page count.
A field stretched by its parent past the height it was built with learns its height
only in layout, so the options past that height draw one frame later.

`MaterialUI.Scrim` is Compose's `Scrim` for a modal surface of an application's own. A Fuju colour token has no
opacity of its own, so the default role is drawn at 0.32 and a caller's role as it is. A scrim that can be clicked is
named "Dismiss" when it has no description, where Compose's has no name. Without `onClick` the scrim lets presses
through and is hidden from assistive technology, as Compose's is with `onClick = null`. Compose's default is an empty
action, which takes presses; pass `onClick: () => { }` for that.

Every modal surface dims what is behind it with the `Scrim` role at 0.32, ScrimDefaults.color, which Compose's modal
drawer, sheet, rail and search view use. Compose's dialogs, the date and time picker dialogs among them, leave dimming to
the platform window instead, which a Fuju window does not do.

`TimePicker` in a page chooses its horizontal form when it is offered the readout and the smallest dial side by side and
no more height than width, where Compose follows the screen's orientation; the dialog's picker follows the window's, as
Compose's does. A page too narrow for the readout's row puts the period under the numbers. A picker shown on its own keeps a form toggle under the form, where Compose's pickers have none.
A time change from the application retargets both moving wheels. TimeScrollImpl can skip a
minute update during a scroll. A finger holding a wheel keeps control until it lets go.
`TimePickerDialog` lays out as TimePickerCustomLayout does, in its portrait and landscape forms, with the form toggle at
the start of its actions. The picker is offered the room the portrait form leaves after the dialog's padding, title and
actions, where Compose offers it the window's, and the landscape surface is as tall as landMaxDialogHeight rather than the
window. Its surface casts the basic dialog's shadow besides its tonal colour.

`VibrantTimePickerDialog` omits the visible heading and uses the SurfaceContainer role. It keeps the
dialog's accessible name, private draft and mode switch. The clock in landscape centres the picker
and actions in the available height, with 24 logical pixels between them. In portrait and for the
wheels and text input, the padding and gap are 12. In both dialog variants, long translated actions
can stack beside the switch. Use `VibrantTimePickerDialogBody` to host the surface yourself.

An `InputChip` given a remove action has it as a second target with its own name. Compose instead makes the trailing
icon part of the one clickable chip. The form without a remove action is one target, 4 from its end as Compose's
chip without a trailing icon is. `TabRow` takes `indicator` and `divider` builders and the container and content
colours. A caller's indicator keeps its own height, and the row sizes it to the selected tab's content in a primary row
and to the tab in a secondary one. Compose leaves that choice to the indicator. `Badge` takes any content. `ValueBadge`
and `CountBadge` keep text to the four characters the badges spec allows.

`MaterialSnackbarHost.Show` returns a task, where Compose's `showSnackbar` suspends. Its `cancellationToken` stands in
for cancelling the calling coroutine: a queued request is never shown, a shown one is hidden at once, and the task is
cancelled. A token cancelled on another thread is handled on the window's thread.

A snackbar, a menu and a tooltip scale between 0.8 and 1 on the fast spatial spring and fade on the fast effects
spring, as Compose's do. The time picker's forms cross-fade on the default effects spring. A snackbar without an action leaves after 4 seconds, and one with an action stays until it is acted
on or dismissed. A finite duration, the default or the caller's, is lengthened to the user's accessibility timeout
where the system has a longer one, as Compose's is: Android's recommended timeout, or Windows' "Dismiss notifications
after".

Every control moves on the springs of `MaterialMotionTokens`, which default to the Expressive scheme, as under
`MaterialExpressiveTheme`. `MaterialMotionScheme.Standard.ApplyTo(theme)` is `MaterialTheme(motionScheme =
MotionScheme.standard())`, for a window or a subtree; `ThemeBuilder.Set` replaces one spring. A control reads the
spring where it is when a movement starts, and a dialog, sheet, menu or drawer reads it where it was opened from. The
few springs Compose fixes outside the scheme stay fixed: a carousel's and a scroll field's snap, pull-to-refresh and
scrolling a pager or carousel to an item.

Compose derives some disabled colours from a role at an opacity, such as a chip's outline (on-surface at 0.12). A Fuju
colour token cannot follow another at an opacity, so each is a token of its own. A theme built from a
`MaterialColorScheme` (`With`, `Dynamic`, `Expressive`) sets them from its scheme. A theme that overrides one role with
`Theme.With` does not carry the change into them.

A multi-line text field's `MinLines` and `MaxLines` are Compose's `minLines` and `maxLines`: the input is at least and
at most that many lines of its text style tall, and scrolls beyond. A single-line field refuses them.

`MaterialDesign` presenters are application-scoped, as in Fuju's public contract. A subtree `Theme` changes token values;
it does not dispatch a different presenter inside that subtree. Material controls remain explicit factory calls.
A dialog, sheet, drawer, rail or search view opened from a subtree is shown as if it were placed inside it: it follows
that subtree's theme, language, direction and provided values, including changes while it is open.

Menu surfaces scale from the edge nearest their anchor, following the final position even when the platform
flips or slides a popup.

A menu attached with `MaterialMenus.Variant.Standard` or `Variant.Vibrant` is Compose's expressive grouped menu. Each
`MenuSeparator()` starts another group: a surface of its own, 2 dp below the last, with large corners at the menu's
top and bottom and small ones between groups. Each item is shaped by its place in its group. The arrows and type-ahead
walk the items of every group as one list. A classic menu keeps one surface with divider lines.

Single-line fields accept keyboard hints, for example
`MaterialUI.OutlinedTextField("").InputPurpose(TextInputPurpose.Email)` with `using Fuju.Platform`.
The hint leaves validation to the application. Search bars request a search keyboard, date and time
inputs a numeric one.

`FilledTextField` and `OutlinedTextField` also take Fuju's `InlineDocument` with a function that creates each token's node,
for mentions, recipients or attachments. The document decides whether the field takes one line or several.
Each chip below keeps its own selection state, even when two recipients share a name.

```csharp
var recipients = new InlineDocument(singleLine: true);
var field = MaterialUI.OutlinedTextField(recipients, item =>
{
    var selected = new Signal<bool>(false);
    return MaterialUI.InputChip(item.Token.AlternativeText, () => selected.Value, value => selected.Value = value,
        () => item.TryRemove(), Glyphs.Close).Enabled(() => item.CanRemove);
}).Label("To");

field.Editor.TryReplaceToken(0, 0, new InlineToken("ada@example.org", "Ada"));
```

The label, prefix, suffix, error and `ReadOnly` work as in any field, and assistive technology reads each token's
alternative text. Insert a token with `field.Editor.TryReplaceToken(start, end, token)`. Read and reset the content
through the document, since a string cannot hold the tokens.

`MaterialTextField` draws the label inside the container by default; `.LabelAbove()` (or the
`MaterialTextFieldLabelPosition` argument) gives it its own row above the field. `FilledPassword`/`OutlinedPassword`
build the secure field: the text is drawn as bullets, it is a password to assistive technology, and typed characters
are masked as the system's own password fields do, Compose's `TextObfuscationMode.System`. The core's hold-to-reveal
button shows the text while held, a desktop adaptation Compose does not have. A visibility toggle of the application's
own, as in Compose's samples, sets `Editor.IsPasswordRevealed` and can hide that button with `Editor.ShowsInnerButton`.
Compose's `inputTransformation` and `outputTransformation` are the editor's own:
`field.Editor.InputTransformation(...)` accepts, changes or refuses each edit, and `field.Editor.OutputTransformation(...)`
shows a single-line value differently without changing it, as the date field shows its separators.

The read-only exposed dropdown uses the core flyout with radio items. Its standard treatment follows
Compose's `ExposedDropdownMenuSample`. The vibrant treatment uses the same layout with
`selectableItemVibrantColors`. The editable form follows
Compose's `EditableExposedDropdownMenuSample` for matching and selection. It keeps keyboard focus on
the editor during navigation and reports the highlighted option as its active descendant. The trailing
arrow has its own accessible action and turns on a spring. The reference rotates it at once. A match
compares whole Unicode scalars to keep a surrogate pair in one text span.

Search uses one single-line editor that moves into the expanded view.
Automatic expansion waits for a composing input method to commit. The field and results avoid the window's
unsafe edges and the software keyboard. In a custom title bar, the full-screen header also leaves room
for the system's window buttons. A docked view near an edge moves just enough to fit its contents
on screen. Its dropdown fades and slides in, and the clear button edits the query without dismissing it.

Button groups lay the supplied actions out inline;
`StandardWithOverflow` places the actions that do not fit behind a trailing menu trigger. Flexible app bars move the same title node between the expanded and compact rows.

A segmented button row keeps equal widths when space is tight. Each segment ellipsises its label on
one line and keeps the full accessible name.

App bars, search bars and floating toolbars follow nested touch and pen scrolling. Pages that share
a top bar can call `Bind` again when selected. Each keeps its nested offset and an old page's
momentum cannot switch the bar back. A partly hidden bar uses any remaining release speed before
it snaps. Fuju reports the velocity synchronously, so a bar that starts coasting takes that axis
for the rest of the fling. The decay evaluates the Android cubic directly. What a wheel or a
trackpad leaves when the list reaches the top expands an `ExitUntilCollapsed` bar, as a drag's
remainder does. Unphased input settles after a 100 ms pause.

Pull to refresh shares a touch or pen drag with the list. Only the distance pulled past the top counts.
A mouse can pull when the scrollers under the press inside the box are at the top, or over content
without a scroller. The wheel and list inertia never request a refresh.

`Scaffold` lays its content out between its bars, where Compose places the content under the bars and hands it their
heights as padding; `BarsPadding` reports the same padding. In a window made with `EdgeToEdge = true`, call
`.WithWindowInsets()` on the scaffold that fills it. The top and bottom bars then reach under the system bars, with
their content padded clear of them, and the content, the floating action button and the snackbar keep clear of the
safe area. The scaffold adds the insets to a bar's own padding, so a bar that already keeps clear of the safe area is
padded twice. An on-screen keyboard is left to the content, as with Compose's defaults. An ordinary window already lays
the page out inside the safe area, so leave the option off there.

A modal drawer or rail covers the whole window, including any part under the system bars, in either kind of window. Its
container reaches under the bars, and its destinations keep clear of the top, the bottom and the start of the safe
area, as Compose's drawer and rail window insets have them. Permanent and dismissible drawers and the page's rails lie
in the page and follow its layout. In an edge-to-edge window whose page is not kept clear of the bars, an expanded
modal wide rail's destinations therefore sit inside the bars' insets, offset from those of the collapsed rail it grows from.

`BottomSheetScaffold` places the page below its top bar and passes the sheet's peek height to the
page as bottom padding. Its snackbar follows the top of a partially expanded sheet and sits at the
bottom of the page when the sheet is open or hidden. With `sheetSwipeEnabled: false` the list
scrolls on its own and the handle still responds to a click. Set `showDragHandle: false` to omit it.

Standard and modal bottom sheets open before their contents scroll. Dragging back past the first item
moves the sheet down. A release at 125 logical pixels per second or faster selects the next stop in
that direction. Slower drags use a threshold of 56 logical pixels. A release at rest picks the nearest
stop. If every event has the same timestamp, the last drag direction and distance decide. The
settling spring starts at the release velocity and stops at the stop, as Compose's anchored fling does; `Expand`,
`PartialExpand`, `Show` and `Hide` animate from rest.

A full modal bottom sheet stops under the status bar, where Compose's reaches the top edge and pads its content by
the part of the bar it covers. `confirmHide` is Compose's `confirmValueChange` asked about `Hidden` alone: moving
between the partially expanded and expanded stops cannot be refused. A callback over the value would keep the
formatting of enums in every Native AOT binary.

Carousels follow a touch or pen drag until release. The position decides a slow release. A flick of
at least 400 logical pixels per second advances one card with `SingleAdvance`. With `MultiBrowse`,
the projected fling distance determines how many pages to coast through before the last snap. The
snap spring starts at the release velocity, or the speed the coasting reached, and stops at the item. Trackpad momentum supplies the direction for a single advance. Wheel
and keyboard scrolling settle after a pause of 120 ms. `None` leaves the content free to coast.

A long carousel takes a count and a builder in place of nodes:

```csharp
var photos = new MaterialCarouselState();
Node gallery = MaterialUI.MultiBrowseCarousel(() => album.Count, i => Photo(album[i]), preferredItemWidth: 186,
    state: photos);
// Elsewhere: photos.CurrentItem, photos.ScrollToItem(0), await photos.AnimateScrollToItem(12).
```

The builder runs when an item comes into view, in a scope that is disposed when the item leaves, so an item's lasting
state belongs in the data. Only the items in view, one either side of them and the item holding the keyboard focus are
built. The carousel is as tall as the items it has built, so give them one height. A change in the count builds the
items in view again, because items are known only by their index; an item holding the keyboard focus is built again
and takes it on its own cell, unless the new count leaves it out. A carousel that does not snap keeps its place when the
count changes, and one that snaps keeps a scroll in progress when items are added. The mixed-width form takes its nodes up front, as
does any carousel given an array. Compose's state takes the item count; here the carousel takes it, and the state
reports it. A state starts on a whole item. `AnimateScrollToItem` returns false when a gesture, another scroll or the
carousel's removal stops it first.

`userScrollEnabled: () => false` stops the user scrolling a carousel. The state and the keyboard focus still move it.
It is the switch of Fuju's scroll view (`UserScrollEnabled`): the wheel and the trackpad, a finger's pan, the scroll
view's keys and the scroll actions of assistive technology pass the carousel by and go on to the scroller around it,
along the same axis or the other, as Compose passes them on.

Scrolling follows Fuju's own rules, which differ from Compose's in two places. A finger's drag stays in the scroller
that took it: a list inside a scrolling page stops at its edge, and the page moves with the next drag, where Compose
carries on into the page at once. `ChainPan()` on the inner scroller gives Compose's behaviour. App bars, sheets and
pull to refresh still share a drag with the list inside them. A slanting wheel or trackpad scroll over a
scroller of one axis keeps its part along that axis when nothing around scrolls the other way, where Compose drops
it; inside a container that does, it belongs to the axis it is nearer, as in Compose.

The visual scrollbar is a separate drawing layer over a Fuju scroller. It leaves the scroller's own
bar settings alone. When the track is just long enough to fit the minimum thumb, the minimum takes
precedence over the fractional cap. Reduced motion keeps the idle delay and omits the fade.

Modal and dismissible navigation drawers use Fuju's horizontal drag with 8 logical pixels of slop.
Vertical drags scroll the page or the destinations. Long drawers show a fading position cue. A release at 400 logical pixels per second or
faster follows the flick, including in right-to-left layouts. A slower drag settles at the nearer edge.

On a standalone modal navigation rail, a horizontal flick at 125 logical pixels per second or
faster settles towards that edge. A slower release settles at the nearer edge, and either settles on a spring
that starts at the release velocity and stops at the edge. A cancelled drag
keeps the rail open and vertical scrolling stays with the destinations.

A swipe-to-dismiss row follows horizontal drags. The release uses Fuju's pointer velocity over the last
150 ms. A row released at rest goes to the nearest anchor. When all events have the same timestamp, the
last direction and positional threshold decide. The row settles on the snap tween even after a fling.

A clock face colours the number nearest the hand as a whole, including when the hand covers only part of its label.
