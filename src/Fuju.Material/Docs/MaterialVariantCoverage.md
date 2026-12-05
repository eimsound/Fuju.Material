# Pinned 1.5.0 variant coverage

[Companion to MaterialDesignReference.md](MaterialDesignReference.md), which audits the official design site. This page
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
| Badge / divider / snackbar | dot + count; horizontal/vertical; action + close | `MaterialUI.DotBadge`, `ValueBadge`, `CountBadge`, `HorizontalDivider`, `VerticalDivider`, `Snackbar` ✔ (badge misses the four-character cap, see §2) |
| Tabs | primary/secondary, fixed/scrollable | `MaterialUI.TabRow` (`MaterialTabKind`, `MaterialTabLayout`) ✔ |
| Drawer | permanent, dismissible, modal | `MaterialUI.PermanentNavigationDrawer`, `DismissibleNavigationDrawer`, `ModalNavigationDrawer` ✔ |
| Navigation bar | baseline tall + `ShortNavigationBar` | `MaterialUI.NavigationBar`, `ShortNavigationBar` ✔ |
| Navigation rail | collapsed, expanded, modal | `MaterialUI.NavigationRail`, `AnimatedNavigationRail`, `WideNavigationRail`, `ModalNavigationRail` ✔ |
| Progress | linear/circular, determinate/indeterminate, wavy | `MaterialUI.LinearProgress`, `CircularProgress`, `WavyLinearProgress`, `WavyCircularProgress` ✔ (fixed 4 px thickness, see §2) |
| Loading indicator | uncontained/contained, determinate/indeterminate, seven-shape morph | `MaterialUI.DeterminateLoadingIndicator`, `IndeterminateLoadingIndicator` and their `Contained…` forms ✔ |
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
| Progress | **Variable thickness** (`ProgressIndicatorDefaults` thickness param) | `ProgressIndicator.kt` | ✘ — constant `FlatThickness = 4` | Expressive "variable thickness" configuration missing |
| Bottom sheet | **Drag handle** (`SheetDefaults.DragHandle`, 48 dp, Button role) | `SheetDefaults.kt`, `DragHandle.kt` | ◐ — the standard sheet has a 48 dp handle button; the modal sheet drags on the panel only | Official Accessibility requires a keyboard-operable handle on both |
| Bottom sheet | **Resize stops / partially expanded state** exposed as a state object | `ModalBottomSheet`, `SheetState` | ◐ — peek/expanded is caller-controlled, not a state object | No `skipPartiallyExpanded`-style control |
| Menus | **Grouped menu** (`DropdownMenuGroup` heading + rows), **supporting text**, **trailing shortcut text** | `Menu.kt` `DropdownMenuGroup`, `DropdownMenuItem` trailing text | ✘ — items carry label + icon only | Expressive menus (grouped standard/vibrant) cannot be expressed |
| Menus | **Exposed dropdown** (select field + anchor menu) | `ExposedDropdownMenu.kt:137,267,345` | ✔ — `MaterialExposedDropdownMenu` (2026-12) | Options are flat radio rows until the grouped menu lands |
| App bar | **Centred title** (small, `CenterAlignedTopAppBar`) | `AppBar.kt` | ✘ — `Small` is start-aligned only | Baseline centred small bar not offered |
| App bar | **`AppBarRow` / `AppBarColumn`** (Expressive multi-row app bar) | `AppBarRow.kt`, `AppBarColumn.kt`, `AppBarDsl.kt` | ✘ | Two-row app bars with independent slots are not buildable |
| Search | **Docked search bar**, **top search bar** (`AppBarWithSearch`), **contained expanded** style, expanded docked with gap | `SearchBar.kt` `DockedSearchBar`, `TopSearchBar`, `ExpandedDockedSearchBar`, `ExpandedFullScreenContainedSearchBar` | ◐ — unfocused bar + expanded full-screen only | Medium/expanded window search patterns missing |
| Navigation rail | **Wide rail** with persistent labels (`WideNavigationRail`, `ModalWideNavigationRail`) | `WideNavigationRail.kt` | ◐ — `CreateAnimated` interpolates width but is not the wide-rail layout with label column + indicator rows | Expressive's recommended drawer replacement is only approximated |
| Navigation bar | **Medium-window horizontal items** | `ShortNavigationBar.kt` (EqualWeight/Centered arrangement) | ◐ — arrangement is caller-selected, no breakpoint | Verified pending in the official audit |
| List item | **Radio / single-select mode**, explicit multi-action rows | `ListItem.kt` selectable/checkable variants | ◐ — `Selectable` always uses CheckBox role | Single-choice lists announce the wrong role |
| Carousel | **Parallax scroll effect**, mixed-aspect uncontained, full-screen layout | `carousel/CarouselParallaxScrollEffect.kt`, `Strategy.kt` | ✘ | Items resize without the reference's parallax |
| Time picker | **Scroll picker** (`TimeScroll` with cyclic `ScrollField` pages), horizontal side-by-side layout | `TimePicker.kt`, `ScrollField.kt` | ✔ — `MaterialTimePickerDisplayMode.Scroll`, two wheels beside the period | — |
| Time picker | **Scroll/`VerticalPeriodToggle` alignment** — the two periods share one container shape split top/bottom | `TimePicker.kt:2687,2960` | ◐ — two independent pills with 4 dp gap | Visual difference on the clock column |
| Badge | **Four-character cap** (`99+`-style truncation enforced) | `Badge.kt` | ✘ — arbitrary text accepted | A long count can widen the badge without limit |
| Checkbox | **Error state** styling | `Checkbox.kt` tokens | ✘ | No error visual for invalid forms |

## 3. Components with no Fuju counterpart

| Reference file | What it provides | Why it matters here |
|---|---|---|
| `Scrollbar.kt` | Scroll indicator | Desktop scroll affordance |
| `ScrollField.kt` | Cyclic snapping field | ✅ `MaterialScrollFieldNode` |
| `SwipeToDismissBox.kt` | Swipe-to-dismiss with anchors, background slots | ✅ `MaterialSwipeToDismissBox` |
| `SecureTextField.kt` | Password field with obfuscation and reveal | Forms |
| `DragHandle.kt` / `SheetDefaults.kt` | Sheet handle with Button semantics and defaults | Sheet accessibility |
| `AppBarRow.kt` / `AppBarColumn.kt` / `AppBarDsl.kt` | Expressive multi-row app bars | Expressive app bars |
| `WideNavigationRail.kt` + `WideNavigationRailState.kt` | Wide rail, modal wide rail | Expressive navigation |
| `CenterAlignedTopAppBar` (in `AppBar.kt`) | Centred small bar | Baseline app bar form |
| `PlainTooltip`/`RichTooltip` gallery entry | — | Implemented but not demonstrated; the official audit records "no Gallery entry" |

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
- `MaterialSurface.Shape` and `MaterialCard`'s shaped overloads take a polygon. A shaped component draws nothing outside
  its outline: its press is the state layer, filled to the shape, and the growing ripple circle is not drawn at all. Clipping
  to an arbitrary path would bring the circle back — tracked as eimsound/Fuju#2.
- A FAB takes a polygon through `MaterialUI.ShapedFab`, drawn as its outline at any of the standard sizes.
- The toggle button and the sheets still take radius tokens only.

## 5. Motion gaps

| Motion | Reference | Fuju |
|---|---|---|
| FAB ↔ extended transform on scroll | `Modifier.animateFloatingActionButton` (`FloatingActionButton.kt`) | ✘ — extended width animation exists, but no scroll-driven icon/label fade + shape transform |
| Carousel parallax + snap strategies | `carousel/CarouselParallaxScrollEffect.kt`, `Strategy.kt` | ✘ |
| Swipe to dismiss | `SwipeToDismissBox.kt` | ✅ |
| Sheet partial-expand anchors | `SheetState` anchors | ◐ — two stops, no anchor API |
| Time picker scroll fling/settle | `ScrollField.kt` | ◐ — snap settle on drag, wheel and keys; no fling |
| Shape morphing between polygons | `MaterialCorners` + `RoundedPolygon` morph | ✘ (§4) |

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

`src/Fuju.Material/README.md`'s factory table still lists the first-completion families only. Missing from it:
`MaterialToggleButton`, date pickers, `MaterialMenus`, `MaterialDialog`, `MaterialBottomSheet`/`MaterialSideSheet`,
`MaterialCarousel`, `MaterialRichTooltip`, `MaterialDockedToolbar`, `MaterialLoadingIndicator`, `MaterialFullScreenSearch`,
`MaterialNavigationBar`/`MaterialNavigationDrawer`. Its "Button groups … leave overflow handling to the application" line
is also stale (`StandardWithOverflow` exists).

## 8. Suggested order of work

Ranked by how often a form is needed against how contained the change is; each item's reference files, plan and
test live in [MaterialVariantTodo.md](MaterialVariantTodo.md).

1. ~~**Exposed dropdown (select)**~~ — done (`MaterialExposedDropdownMenu`).
2. **Text field: label above + secure field** — two configurations of a control we already ship, and the two most
   requested field forms.
3. **Slider sizes, inset icon, value label** — completes an Expressive component whose geometry we already parameterise.
4. **`MaterialSurface` + `MaterialScaffold`** — the primitives that make other gaps (snackbar/FAB placement, drag
   surfaces) expressible.
5. **Sheet drag handle** (+ anchor API) — accessibility requirement, small surface.
6. **Menu groups / supporting text / trailing text** — Expressive menu styling we already have tokens for.
7. **Wide navigation rail** — the Expressive replacement for the drawer, currently only approximated.
8. **App bar: centred small + `AppBarRow`/`AppBarColumn`** — Expressive app bars.
9. **Search docked/top/contained** — completes the Search family.
10. **Progress variable thickness**, **badge cap**, **list radio mode**, **checkbox error state** — small, isolated fixes.
11. **`MaterialCorners` polygon family** — enables polygon morphing and future shape parameters; largest single item.
12. **Carousel parallax**, **swipe to dismiss**, **FAB scroll transform** — motion-heavy items, each a component of its
    own.
