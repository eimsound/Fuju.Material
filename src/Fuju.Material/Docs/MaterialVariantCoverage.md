# Pinned 1.5.0 variant coverage

[Companion to MaterialDesignReference.md](../.md3-reference/MaterialDesignReference.md), which audits the official design site. This page
answers a narrower question: **for every form the pinned Compose Material3 1.5.0 source offers, does Fuju render that
form, and if not, what is missing?** Evidence is the pinned tree under
`.md3-reference/maven/material3-1.5.0/commonMain/androidx/compose/material3/`, read against the public factories in
`src/Fuju.Material/`. A row is only listed when the gap was checked in both places. The ordered, actionable version of this page is
[MaterialVariantTodo.md](MaterialVariantTodo.md).

Legend: **✔** implemented and covered by tests; **◐** partially (a narrower form exists); **✘** absent.

## 1. Families whose reference forms are all present

| Family | Reference entry points | Fuju |
|---|---|---|
| Buttons | `Button`, `ElevatedButton`, `FilledTonalButton`, `OutlinedButton`, `TextButton`, sizes XS–XL, round/square, toggle forms | `MaterialUI.Button`, the five named buttons and their `…ToggleButton` forms, `MaterialButtonSize`, `MaterialButtonVariant` ✔ |
| Icon buttons | `IconButton`, `Filled*`, `FilledTonal*`, `Outlined*`, toggles, sizes XS–XL, narrow/uniform/wide | `MaterialUI.IconButton`, the filled/tonal/outlined and `…ToggleIconButton` forms, `MaterialIconButtonSize` ✔ |
| FAB (icon) | `Small`, `FloatingActionButton`, `Medium`, `Large`, three colour sets | `MaterialUI.SmallFab`, `Fab`, `MediumFab`, `LargeFab`, `ExtendedFab`, `ShapedFab` + presets ✔ |
| FAB menu | `FloatingActionButtonMenu` | `MaterialUI.FabMenu` ✔ |
| Chips | `Assist`, `Filter`, `Input`, `Suggestion`, each with `Elevated*` | `MaterialUI.AssistChip`, `FilterChip`, `InputChip`, `SuggestionChip` and their elevated forms ✔ |
| Cards | `Card`, `ElevatedCard`, `OutlinedCard` | `MaterialUI.FilledCard`, `ElevatedCard`, `OutlinedCard` ✔ |
| Checkbox / radio / switch | boolean + tri-state; thumb icon | `MaterialUI.Checkbox` (incl. `bool?`), `RadioButton`, `Switch`, `SwitchWithIcon` ✔ |
| Split button | four treatments, five sizes, integrated menu | `MaterialUI.SplitButton` and the four treatments ✔ |
| Button group | standard/connected, overflow indicator | `MaterialUI.ButtonGroup`, `ButtonGroupWithOverflow`, `ConnectedButtonGroup` ✔ |
| Segmented button | single/multi choice | `MaterialUI.SingleChoiceSegmentedButton`, `MultiChoiceSegmentedButton` ✔ |
| Badge / divider / snackbar | dot + count, **caller colours**; horizontal/vertical; action + close, **caller colours** | `MaterialUI.DotBadge`, `ValueBadge`, `CountBadge`, `HorizontalDivider`, `VerticalDivider`, `Snackbar` ✔ |
| Tabs | primary/secondary, fixed/scrollable | `MaterialUI.TabRow` (`MaterialTabKind`, `MaterialTabLayout`) ✔ |
| Drawer | permanent, dismissible, modal | `MaterialUI.PermanentNavigationDrawer`, `DismissibleNavigationDrawer`, `ModalNavigationDrawer` ✔ |
| Navigation bar | baseline tall + `ShortNavigationBar` | `MaterialUI.NavigationBar`, `ShortNavigationBar` ✔ |
| Navigation rail | collapsed, expanded, modal | `MaterialUI.NavigationRail`, `AnimatedNavigationRail`, `WideNavigationRail`, `ModalNavigationRail` ✔ |
| Progress | linear/circular, determinate/indeterminate, wavy | `MaterialUI.LinearProgress`, `CircularProgress`, `WavyLinearProgress`, `WavyCircularProgress` ✔ |
| Loading indicator | uncontained/contained, determinate/indeterminate, seven-shape morph, **caller colours**, **container shape**, **24–240 scaling** | `MaterialUI.DeterminateLoadingIndicator`, `IndeterminateLoadingIndicator` and their `Contained…` forms; `SetColors` ✔ |
| Dialogs | `AlertDialog`, `BasicAlertDialog`, full-screen | `MaterialUI.Dialog`, `FullScreenDialog` ✔ |
| Sheets | bottom standard/modal, side standard/modal | `MaterialUI.BottomSheet`, `ModalBottomSheet`, `SideSheet`, `ModalSideSheet` ✔ (no drag handle, see §2) |
| Date picker | docked calendar, modal calendar, modal text input, range | `MaterialUI.DatePicker`, `DockedDatePicker`, `DateRangePicker`, `DockedDateRangePicker`, `DatePickerDialog`, `DateRangePickerDialog` ✔ |
| Carousel | snapshot free-scroll, multi-browse, hero | `MaterialUI.HorizontalCarousel`, `UncontainedCarousel`, `MultiBrowseCarousel`, `HeroCarousel` ◐ (§2) |
| Tooltip | `PlainTooltip`, `RichTooltip` | plain through `MaterialDesign.ToolTip`, rich through `MaterialUI.RichTooltip` ✔ |

## 2. Forms missing inside a family we already ship

| Family | Reference form | Where in the pinned source | Fuju state | Effect |
|---|---|---|---|---|
| Text field | **Label above the container** (`TextFieldLabelPosition.Above`) | `TextField.kt` (1.5.0 label position), `TextFieldDefaults.kt` | ✔ — `MaterialTextFieldLabelPosition.Above`, `.LabelAbove()` | — |
| Text field | **Secure field** (`SecureTextField`, `TextObfuscationMode`, reveal affordance) | `SecureTextField.kt:128` | ◐ — `FilledPassword`/`OutlinedPassword`; reveal is the core's hold-to-reveal | A click-to-toggle reveal needs a public reveal setter in Fuju core |
| Slider | **Size family XS–XL** (track 16/24/40/56/96, handle 44/44/52/68/108) | official Expressive spec (the pinned source ships one size) | ✔ — `MaterialSliderSize` on every factory | — |
| Slider | **Inset icon**, **value label** (inverse-surface tooltip while dragging) | official Expressive spec (absent from the pinned source) | ✔ — `.InsetIcon(...)`, `.ValueLabel(...)` | — |
| Slider | `thumb:`/`track:` overrides (`SliderDefaults.Thumb/Track`) | `Slider.kt:1654` | ✘ | Callers cannot drop in a stop-indicator or custom track |
| Progress | **Variable thickness**, **colours**, **stroke cap**, **gap**, **stop size**, **wave amplitude / wavelength / speed**, **track visibility** | `ProgressIndicator.kt`, `WavyProgressIndicator.kt` | ✔ — `SetThickness`, `SetColors`, `SetStrokeCap`, `SetGap`, `SetStopSize`, `SetWaveAmplitude`, `SetWaveLength`, `SetWaveSpeed`, `SetTrackVisible` | — |
| Bottom sheet | **Drag handle** (`SheetDefaults.DragHandle`, 48 dp, Button role) | `SheetDefaults.kt`, `DragHandle.kt` | ◐ — the standard sheet has a 48 dp handle button; the modal sheet drags on the panel only | Official Accessibility requires a keyboard-operable handle on both |
| Bottom sheet | **Resize stops / partially expanded state** exposed as a state object | `ModalBottomSheet`, `SheetState` | ◐ — peek/expanded is caller-controlled, not a state object | No `skipPartiallyExpanded`-style control |
| Menus | **Grouped menu** (`DropdownMenuGroup` heading + rows), **supporting text**, **trailing shortcut text** | `Menu.kt` `DropdownMenuGroup`, `DropdownMenuItem` trailing text | ◐ — `MenuItem(supporting:, trailing:)` carries the second line and the shortcut hint; a group heading waits on a non-interactive entry in Fuju core | Only the heading is missing |
| Menus | **Exposed dropdown** (select field + anchor menu) | `ExposedDropdownMenu.kt:137,267,345` | ✔ — `MaterialUI.ExposedDropdownMenu` | Options are flat radio rows until the grouped menu lands |
| App bar | **Centred title** (small, `CenterAlignedTopAppBar`) | `AppBar.kt` | ✔ — `MaterialUI.CenterAlignedSmallAppBar` | — |
| App bar | **`AppBarRow` / `AppBarColumn`** (Expressive multi-row app bar) | `AppBarRow.kt`, `AppBarColumn.kt`, `AppBarDsl.kt` | ✔ — `MaterialUI.AppBarRow`, `AppBarColumn` | — |
| Search | **Docked search bar**, **top search bar** (`AppBarWithSearch`), **contained expanded** style, expanded docked with gap | `SearchBar.kt` `DockedSearchBar`, `TopSearchBar`, `ExpandedDockedSearchBar`, `ExpandedFullScreenContainedSearchBar` | ✔ — `MaterialUI.SearchBar`, `DockedSearchBar`, `DockedSearchBarWithGap`, `TopSearchBar`, `FullScreenSearch(Expansion.Contained)` | — |
| Navigation rail | **Wide rail** with persistent labels (`WideNavigationRail`, `ModalWideNavigationRail`) | `WideNavigationRail.kt` | ◐ — `MaterialUI.WideNavigationRail` has the state, width and container tones, and lays labels out beside the icon; the label column and indicator alignment are not asserted | The wide layout is close but not fully covered |
| Navigation bar | **Medium-window horizontal items** | `ShortNavigationBar.kt` (EqualWeight/Centered arrangement) | ◐ — arrangement is caller-selected, no breakpoint | Verified pending in the official audit |
| List item | **Radio / single-select mode**, explicit multi-action rows | `ListItem.kt` selectable/checkable variants | ✔ — `MaterialUI.SelectableListItem` (CheckBox role), `RadioListItem` (RadioButton role), leading/supporting/trailing/overline slots | — |
| Carousel | **Parallax scroll effect** | `carousel/CarouselParallaxScrollEffect.kt` | ✔ — `MaterialUI.UncontainedCarousel` masks and moves each item by its aspect ratio | — |
| Carousel | **Mixed-aspect uncontained**, **full-screen layout** | `carousel/Strategy.kt` (mixed aspects), official spec (full screen) | ✔ — `UncontainedCarousel(items, itemWidths)` and `FullScreenCarousel` | Full-screen is absent from the pinned source; it follows the spec's edge-to-edge layout |
| Time picker | **Scroll picker** (`TimeScroll` with cyclic `ScrollField` pages), horizontal side-by-side layout | `TimePicker.kt`, `ScrollField.kt` | ✔ — `MaterialTimePickerDisplayMode.Scroll`, two wheels beside the period | — |
| Time picker | **Scroll/`VerticalPeriodToggle` alignment** — the two periods share one container shape split top/bottom | `TimePicker.kt:2687,2960` | ◐ — two independent pills with 4 dp gap | Visual difference on the clock column |
| Badge | **Four-character cap** (`99+`-style truncation enforced) | `Badge.kt` | ✔ — `MaterialBadge.MaxLength` and `Shorten()` cap every value | — |
| Checkbox | **Error state** styling | `Checkbox.kt` tokens | ✔ — `.Invalid()` paints the error roles and announces it | — |

## 3. Reference components and their Fuju state

| Reference file | What it provides | Why it matters here |
|---|---|---|
| `Scrollbar.kt` | Scroll indicator | ✘ — no Fuju counterpart |
| `ScrollField.kt` | Cyclic snapping field | ✅ `MaterialScrollFieldNode` |
| `SwipeToDismissBox.kt` | Swipe-to-dismiss with anchors, background slots | ✅ `MaterialSwipeToDismissBox` |
| `SecureTextField.kt` | Password field with obfuscation and reveal | ◐ — `MaterialUI.FilledPasswordTextField` / `OutlinedPasswordTextField`; reveal is the core's hold-to-reveal |
| `DragHandle.kt` / `SheetDefaults.kt` | Sheet handle with Button semantics and defaults | ◐ — the standard sheet has the 48 dp Button-role handle; the modal sheet drags on the panel |
| `AppBarRow.kt` / `AppBarColumn.kt` / `AppBarDsl.kt` | Expressive multi-row app bars | ✅ `MaterialUI.AppBarRow`, `AppBarColumn` |
| `WideNavigationRail.kt` + `WideNavigationRailState.kt` | Wide rail, modal wide rail | ◐ — `MaterialUI.WideNavigationRail` with `MaterialWideNavigationRailState`; the label column is not asserted |
| `CenterAlignedTopAppBar` (in `AppBar.kt`) | Centred small bar | ✅ `MaterialUI.CenterAlignedSmallAppBar` |
| `PlainTooltip`/`RichTooltip` gallery entry | — | ✅ plain and rich are demonstrated on the Tooltips page |

## 4. Shapes: the expressive polygon family

`MaterialCorners.kt` defines 28 `RoundedPolygon` shapes — `Arch, Arrow, Boom, Bun, Burst, Circle, ClamShell, Diamond,
Fan, Flower, Gem, Ghostish, Heart, Oval, Pentagon, Pill, PixelCircle, PixelTriangle, Puffy, PuffyDiamond, SemiCircle,
Slanted, SoftBoom, SoftBurst, Square, Sunny, Triangle, VerySunny` — and the cookie family `Cookie4Sided`,
`Cookie6Sided`, `Cookie7Sided`, `Cookie9Sided`, `Cookie12Sided`, plus the `transformed` helper. (Content unchanged.)
`src/Fuju.Material/Theme/MaterialCorners.cs` exposes only the **corner-radius
scale** (`None` … `Full`, 0–48 dp) and no polygons.

Consequences today:

- The family exists: `MaterialShapes` holds the reference's thirty-five polygons, `MaterialPolygon` draws them and
  `MaterialPolygonMorph` morphs between two, and the loading indicator is built on them.
- Expressive "shape morph" on buttons and icon buttons is implemented as **corner rounding** only; the reference can
  morph between arbitrary polygons.
- `.Shape(polygon)` on a surface and `MaterialCard`'s shaped overloads take a polygon. A shaped component draws nothing outside
  its outline: its press is the state layer, filled to the shape, and the growing ripple circle is not drawn at all. Clipping
  to an arbitrary path would bring the circle back — tracked as eimsound/Fuju#2.
- A FAB takes a polygon through `MaterialUI.ShapedFab`, drawn as its outline at any of the standard sizes.
- The toggle button and the sheets take a polygon too — `MaterialToggleButtonLook.Shape` and the sheets' `shape:` parameter — while components without a shape parameter keep their corner tokens.

## 5. Motion gaps

| Motion | Reference | Fuju |
|---|---|---|
| FAB ↔ extended transform on scroll | `Modifier.animateFloatingActionButton` (`FloatingActionButton.kt`) | ✘ — extended width animation exists, but no scroll-driven icon/label fade + shape transform |
| Carousel parallax + snap strategies | `carousel/CarouselParallaxScrollEffect.kt`, `Strategy.kt` | ✅ — every item is masked and moved; snap strategies are in place |
| Swipe to dismiss | `SwipeToDismissBox.kt` | ✅ |
| Sheet partial-expand anchors | `SheetState` anchors | ◐ — two stops, no anchor API |
| Time picker scroll fling/settle | `ScrollField.kt` | ◐ — snap settle on drag, wheel and keys; no fling |
| Shape morphing between polygons | `MaterialCorners` + `RoundedPolygon` morph | ✅ — `MaterialPolygonMorph` morphs between two polygons; a button's own morph is still corners (§4) |

Everything else sampled in the audit (button press morph, toggle corners, ripple, state layers, indicator springs,
dialog/sheet/rail/search enter-exit, app bar collapse alpha, tab indicator) matches the pinned values and is covered by
frame-level tests.

## 6. Colour and token coverage

Colour roles are complete: all **48** `ColorScheme` roles exist as `MaterialColors` tokens with the same mappings, and
`MaterialTheme.HighContrast` maps them to system colours. What is missing is **per-instance override**, not roles:

- Compose components take `colors: XColors = XDefaults.colors()` and `shapes:`/`typography:` parameters. Fuju exposes
  one look struct (`MaterialToggleButtonLook`) and otherwise resolves tokens globally through the theme.
- Missing override hooks that callers most often need: `ButtonDefaults.colors`, `TextFieldDefaults.colors` (container,
  indicator, cursor, selection), `SliderDefaults.colors`, `ChipDefaults.colors`, `CardDefaults.cardColors`.
  Workaround today: install a subtree theme or override the token alias, which changes every control of that family.

## 7. Documentation drift

Fixed by the `MaterialUI` unification: the package README now lists every factory through `MaterialUI`, including the
toggle button, date pickers, menus, dialogs, sheets, carousel, rich tooltip, the toolbars, the loading indicator, the
full-screen search and the navigation family, and the button group's overflow form is recorded.

## 8. Suggested order of work

Ranked by how often a form is needed against how contained the change is; each item's reference files, plan and
test live in [MaterialVariantTodo.md](MaterialVariantTodo.md).

1. ~~**Exposed dropdown (select)**~~ — done (`MaterialExposedDropdownMenu`).
2. ~~**Text field: label above**~~ — done; the secure field is ◐, its reveal waiting on Fuju core.
3. ~~**Slider sizes, inset icon, value label**~~ — done; a caller's own thumb and track remain.
4. ~~**`MaterialSurface` + `MaterialScaffold`**~~ — done.
5. **Sheet drag handle on the modal sheet** (+ anchor API) — accessibility requirement, small surface.
6. ~~**Menu supporting text / trailing text**~~ — done; a group heading waits on Fuju#1.
7. ~~**Wide navigation rail**~~ — done (`MaterialUI.WideNavigationRail` + state).
8. ~~**App bar: centred small + `AppBarRow`/`AppBarColumn`**~~ — done.
9. ~~**Search docked/top/contained**~~ — done.
10. ~~**Progress variable thickness**, **badge cap**, **list radio mode**, **checkbox error state**~~ — done.
11. ~~**`MaterialCorners` polygon family**~~ — done (`MaterialShapes`, `MaterialPolygonMorph`).
12. **Carousel parallax**, **FAB scroll transform** — the next motion-heavy items.
13. **Slider custom thumb/track**, **date-range text input + full-screen dialog**, **dialog unsaved-changes guard**,
    **drawer drag** — the remaining smaller forms.
