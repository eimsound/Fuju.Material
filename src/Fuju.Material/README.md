# Fuju.Material

`Fuju.Material` is an opt-in Material 3 Expressive package built on the public `Fuju` API. It has no dependency on
`Fuju.Fluent` and adds no module initializer.

## Install for an application

For an application created with `Fuju.Sdk`, reference a `Fuju.Material` version available from your configured package
source (replace the example `1.0.0` below with that version), disable the SDK's Fluent reference, and install Material
explicitly before creating its first window. This repository currently builds `0.1.0-dev` locally; that version is not
a claim of public NuGet availability:

```xml
<PropertyGroup>
  <FujuFluent>false</FujuFluent>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="Fuju.Material" Version="1.0.0" />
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

Material controls are explicit package factories. Use `MaterialButton.Filled(...)` and its sibling factories, or
`MaterialTextField.Filled(...)` / `.Outlined(...)` with their modifiers. Their input, focus, semantics, text bindings and
IME behavior come from Fuju's core editor and behavior APIs. The core's popups, menus and text-field frame use Material's
presenters when `MaterialDesign` is installed.

| Area | Factories |
| --- | --- |
| Actions | `MaterialButton`, `MaterialIconButton`, `MaterialToggleButton`, `MaterialFab`, `MaterialFabMenu`, `MaterialFloatingToolbar`, `MaterialDockedToolbar`, `MaterialButtonGroup`, `MaterialSplitButton` |
| Selection | `MaterialCheckbox`, `MaterialRadioButton`, `MaterialSwitch`, `MaterialChip`, `MaterialSegmentedButton`, `MaterialSlider`, `MaterialListItem`, `MaterialTimePicker`, `MaterialDatePicker`, `MaterialDateRangePicker` |
| Text and search | `MaterialTextField`, `MaterialExposedDropdownMenu`, `MaterialSearchBar`, `MaterialFullScreenSearch` |
| Navigation | `MaterialNavigationBar`, `MaterialNavigationRail`, `MaterialNavigationDrawer`, `MaterialAppBar`, `MaterialTabRow` |
| Surfaces and feedback | `MaterialSurface`, `MaterialCard`, `MaterialBadge`, `MaterialDivider`, `MaterialProgress`, `MaterialLoadingIndicator`, `MaterialSnackbar` and `MaterialSnackbarHost`, `MaterialRichTooltip` |
| Overlays | `MaterialDialog`, `MaterialBottomSheet`, `MaterialSideSheet`, `MaterialDatePickerDialog`, `MaterialTimePickerDialog`, `MaterialCarousel`, `MaterialMenus` |

Which reference forms each family still lacks is tracked in
[MaterialVariantCoverage.md](MaterialVariantCoverage.md), with the ordered plan in
[MaterialVariantTodo.md](MaterialVariantTodo.md).

The Material Gallery sample pairs interactive examples with the C# expression that builds each one. Its Badges page
covers standalone dots and text counts, reactive counts, and logical top-end attachment. Dividers demonstrates full
and inset horizontal rules plus vertical rules. Lists covers one, two and three-line items, leading/supporting/trailing
content, continuous and segmented groups, selectable and disabled states, and a scrollable list.

The Time Picker page demonstrates controlled 12 and 24 hour clock/input modes and a modal dialog that commits its
draft on confirmation or discards it on cancellation. The Date Picker page demonstrates single dates and ranges,
localized text entry, docked and modal surfaces, and explicit commit/cancel. Loading Indicators demonstrates contained
and uncontained shape morphing with determinate progress and reduced-motion-aware indeterminate animation.

`MaterialFloatingToolbar` names the Compose with-FAB overloads `HorizontalWithFab` and `VerticalWithFab`; Compose does
not define a separate docked toolbar form. The FAB sits beside the toolbar surface in those variants.

## Scope and parity

Fuju main has no public text tracking API, so `MaterialTypography` preserves role size, line height and weight but does
not apply Compose's letter spacing. Core editor decoration hooks are also not public: Material text fields use the
core's caret and selection colors and placeholder renderer. The floating label changes between the two public text-style
roles when the float state changes, rather than interpolating their glyph metrics. Their editing, binding, selection
operations and IME are still the core editor's.

The core's overlay API does not expose hit-test-transparent nodes. A `MaterialRipple` draws over its content and can
receive input ahead of independently interactive descendants; use it around content without nested interactive controls.
The standard Material buttons meet that constraint because their content is a label and optional icon.

`MaterialDesign` presenters are application-scoped, as in Fuju's public contract. A subtree `Theme` changes token values;
it does not dispatch a different presenter inside that subtree. Material controls remain explicit factory calls.

`MaterialTextField` draws the label inside the container by default; `.LabelAbove()` (or the
`MaterialTextFieldLabelPosition` argument) gives it its own row above the field. `FilledPassword`/`OutlinedPassword`
build the secure field: the text is drawn as bullets, it is a password to assistive technology, and the core's hold-to-
reveal button shows it while held — a desktop adaptation, since this package cannot reach the core editor's reveal
state.

`MaterialExposedDropdownMenu` is the select form: a read-only field whose value is the chosen option, opening the
core flyout as radio rows. The docked search dropdown scrolls long result lists, including when arrow keys move the active result offscreen. It
fades at a fixed popup size. While the dropdown is open, clicking the clear button first dismisses the dropdown and
then clears the field on a second click. Button groups lay the supplied actions out inline;
`StandardWithOverflow` places the actions that do not fit behind a trailing menu trigger. Flexible app bars move the same title node between the expanded and compact rows.
