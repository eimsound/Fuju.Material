# Variant work backlog

The actionable list behind [MaterialVariantCoverage.md](MaterialVariantCoverage.md). Items are ordered by
"how often the form is needed" against "how contained the change is"; each one names the pinned reference it
follows, the Fuju files it touches, and the test that proves it. Nothing here is scheduled — an item is done only
when its test passes and its row in the coverage page moves to ✔.

Status: `[ ]` not started · `[~]` in progress · `[x]` done. Keep this page in the same commit as the code that
changes an item's status.

**Definition of done.** A form counts as implemented only when the Gallery shows it. Every variant a factory can
produce gets an example on its family's page, so a reader can see the whole family without reading the source — and so
the next variant gap is visible. The exceptions are the two decisions on record below (a look that is only reachable
through a token override, and motion that only appears under interaction) — those are shown through the state they
change, not as a separate example.

## Phase 1 — form fields

### [x] `MaterialExposedDropdownMenu` (select field)
- Reference: `ExposedDropdownMenu.kt:137,267,345` (`ExposedDropdownMenuBox`, `menuAnchor`, `ExposedDropdownMenu`).
- Landed: a read-only text field as the anchor, the core flyout for the menu (radio rows, arrow keys, type-ahead,
  Escape, outside dismissal), `SemanticRole.ComboBox` named by the label with the selected option as its value, a
  chevron that turns over on `SpatialFast` while the menu is open, and focus returning to the field after a selection.
  `MaterialTextFieldNode`'s icon slot now takes any node (`SetSlot`), which is what lets the moving chevron live there.
- API: `MaterialUI.FilledExposedDropdownMenu/Outlined/Create(variant, selectedIndex, onSelected, options, label, name, testId)`.
- Tests: `MaterialExposedDropdownMenuTests` — value/role/name, options in the menu, selection written once with focus
  return, keyboard open/arrow/select, out-of-range index showing an empty field, chevron frames, RTL mirroring.
- Remaining: the menu is the core flyout's single-level list, so grouped options and per-option supporting text wait on
  the menu-group item below.

### [x] Text field: label above the container
- Reference: 1.5.0 `TextFieldLabelPosition.Above` (`TextField.kt`, `TextFieldDefaults.kt`; `internal/TextFieldImpl.kt`
  4 dp beside and 4 dp below the label).
- Landed: `MaterialTextFieldLabelPosition` (`Inside` / `Above`), `Label(text, position)` and `.LabelAbove()`. An above
  label measures inside the field's width and wraps there instead of widening it, sits 4 dp in and 4 dp above the
  container, and never floats — no cutout, no placeholder shift, and the container keeps its 56 px with the text
  centred.
- Tests: `ALabelAboveTheContainerSitsInItsOwnRowAndDoesNotMove`, `ALabelAboveWrapsInsteadOfWideningTheField`.

### [~] Secure text field
- Reference: `SecureTextField.kt:128` (`TextObfuscationMode`, reveal affordance).
- Landed: `MaterialUI.FilledPasswordTextField` / `OutlinedPassword` over the core's password editor — bullets (U+25CF),
  `PasswordInput` role, the password kept out of the semantic value, no copy or cut on the document, the IME told it is
  a password, and the field's own clear button suppressed.
- Adaptation on record: reveal is the core's **hold-to-reveal** button (WinUI `Peek`), not the reference's click-to-
  toggle visibility icon. A persistent toggle needs `TextEditorNode.RevealsPassword` to be public in Fuju core; this
  package cannot reach it. Tracked as the remaining work on this item.
- Tests: `ASecureFieldDrawsBulletsAndKeepsItsTextOutOfSemantics`.

## Phase 2 — Slider

### [x] Slider size family XS–XL
- Reference: the pinned 1.5.0 source ships one size (`SliderTokens`: 16 dp track, 44×4 dp handle, 8 dp full corner);
  the larger sizes follow the official sliders spec's Expressive values — track 16/24/40/56/96 dp, handle
  44/44/52/68/108 dp, track corner 8/8/12/16/28 dp.
- Landed: `MaterialSliderSize` with `MaterialSliderMetrics` (track height, handle length, track corner, plus the shared
  4 dp handle width, 2 dp narrow width, 6 dp gap, 4 dp stop and 2 dp inside corner), a `size` argument on `Create`,
  `Centered`, `CreateVertical` and `Range`, and the metrics threaded through layout, painting, stops, ticks and the
  discrete grid. A caller that needs one measurement of its own passes a geometry instead of a size —
  `metrics: MaterialSliderMetrics.For(MaterialSliderSize.Medium).With(handleLength: 60)` — which replaces the size wholly
  and leaves every other part following the set it started from; the three measurements are validated. `MaterialSlider.cs` was rewritten in the same change: the three near-identical arrange/drag blocks were
  brought to one style, the packed declarations expanded, and the geometry helpers now take the corner instead of
  reading a constant.
- Tests: `TheSizeScaleSetsTheTrackHandleAndHeight` and `AVerticalSliderTakesTheSizeAcrossItsAxis` measure every size's
  painted band, handle bounds and target height; `ACallerGeometrySetsTheHandleWithoutTouchingTheTrack`,
  `GeometryReplacesTheSizeAndItsMeasurementsAreValidated` and `ARangeSliderKeepsThumbsOrderedAndTheCallerGeometry` cover
  the caller's geometry on both sliders and the validations.

### [x] Inset icon and value label
- Reference: neither is in the pinned 1.5.0 source; both are official Expressive configurations (inset icon inside the
  inactive track end, value label on the inverse surface above the handle).
- Landed: `.InsetIcon(path)` draws the glyph 24 px square, 4 dp inside the inactive end at OnSecondaryContainer (a range
  or centered slider has no single inactive end, so it draws none); `.ValueLabel(Func<string>)` reserves a row above the
  track in InverseSurface/InverseOnSurface and shows it while the slider is pressed, dragged or the handle focused. The
  label's visibility is set outside the layout pass — a node measured while hidden keeps its zero size for the rest of
  that pass — and its row is what makes the slider grow.
- The **stop mark** belongs to the inactive track: `Slider.kt` draws each stop indicator inside the branch that paints
  the inactive segment it marks, so a handle at an end takes the mark away. The marks are therefore drawn only while
  their end is longer than the corner inset.
- The **inset icon** follows the official sliders page's own examples (the pinned source has no such parameter): inside
  the track at the end the value grows from, 4 dp in from that end and from the track's edges at 24 dp square, and it
  reports the **stage** the value is in — `InsetIcon(Func<double, VectorPath?>)` picks the glyph, so a volume slider goes
  muted, low, high as the value crosses a stage (`InsetIconForValue`). It never hides and never moves: it keeps its place
  at the leading end, and a handle that arrives passes under it, where the role switches (`OnPrimary` over the fill or the
  handle, `OnSecondaryContainer` on the inactive track — the reference images show the glyph light on the filled track and
  dark on the unfilled one). Its margin from the track's end is `InsetIcon(..., margin:)`, defaulting to
  `MaterialSliderStyles.InsetIconMargin` (16 dp), and the glyph keeps a 4 dp margin from the track's edges — the two are
  separate so a wider end margin moves the icon without shrinking it. The far end keeps its stop mark, since the icon
  lives at the other end. A vertical slider refuses a value label: there is no room above the handle, so the call throws.
- The icon is scaled to the track when that leaves it at least 12 dp, and omitted when it would not: an XS track cannot
  hold a glyph with a margin.
- Tests: `AnInsetIconSitsInsideTheLeadingEndWithAMargin` (painted inside its 24 px box, nothing else changes, the margin
  keeps the track's colour, the far stop mark intact), `TheInsetIconMarginMovesItWithoutShrinkingIt` (eight pixels
  further in with the same size and vertical margin; a negative margin throws), `TheInsetIconDoesNotMoveWhenTheHandlePassesIt` (same box at 75 %
  and at a value that puts the handle inside it, inverting in place), `TheInsetIconChangesWhenTheValueCrossesAStage`,
  `TheInsetIconInvertsOverTheActiveTrack`, `ARangeSliderMarksBothEndsWhereTheTrackIsInactive` and
  `TheValueLabelAppearsWhileTheSliderIsPressed`.

## Phase 3 — primitives

### [x] `MaterialSurface`
- Reference: `Surface.kt:100,202,335,470` (passive, clickable, selectable; shape, colour, content colour, tonal
  elevation, shadow, border).
- Landed: `MaterialUI.Surface(content)` with `.Fill/.Content/.Corner/.Tonal/.Shadow/.Border`, and
  `MaterialUI.ClickableSurface(surface, onClick, name)` / `.Selectable(surface, isSelected, onSelected, name, role)` over
  the shared `MaterialRipple` and the package's focus ring. Tonal elevation follows
  `ColorScheme.surfaceColorAtElevation`: the surface-tint role over the surface role at `((4.5·ln(depth+1))+2)%`, applied
  only when the background *is* the surface role, as Compose does. `MaterialUI.SurfaceContentColor` pairs background and
  content roles.
- Tests: `MaterialSurfaceTests` — fill and paired content role, the tonal tint and its surface-only rule, the corner and
  border, the pairing table, a clickable button's semantics and press indication, a selectable surface's state, and the
  empty-name guards. The Gallery's new Surfaces page shows all four forms.

### [x] Card built on the surface
- Investigation: the card's hand-painted ripple, state layer and focus ring (~250 lines) existed because Fuju has no
  hit-test-transparent node, so the shared `MaterialRipple` appeared unusable over content with its own controls.
- The reference does not paint its indication differently: `Ripple.kt`'s node draws `drawContent()` and then the ripples,
  state layers and focus ring — over the content — and keeps nested controls working because Compose's indication is a
  *drawing* modifier, never a hit target.
- Fixed in the shared node instead of the card: `MaterialRipple`'s two layers now sit in a `MaterialRippleOverlay` that
  overrides `HitTestChildren` (null) and `HitsContent` (false), so they draw over the content and take no input. The card
  now wraps its container in the shared ripple, follows the drawn surface's interaction for its hover and press
  elevations, and the ~250 lines are gone; its 10 tests pass unchanged, nested child action included.
- Also updated: the surface's remarks and the README no longer warn that a ripple cannot sit over interactive content.

### [x] `MaterialScaffold`
- Reference: `Scaffold.kt:87` and its `ScaffoldLayout`: the FAB 16 dp from the edge and above the bottom bar (or over it
  for `EndOverlay`), the snackbar centred above whichever of the FAB and the bar comes last, and the bars' heights handed
  to the content as padding.
- Landed: `MaterialUI.Scaffold(content)` with `WithTopBar`, `WithBottomBar`, `WithFab(position)`, `WithSnackbar` (a
  tracked read, so a host that shows and hides one lays the scaffold out again) and `BarsPadding`.
- Adaptation on record: the content is laid out *in the space the bars leave* rather than at the window origin with
  padding, because these bars are opaque window furniture and Fuju clips a child to its parent. Compose's FAB and
  snackbar geometry is otherwise followed exactly.
- Tests: `MaterialScaffoldTests` — the bars' rows and the content box, the FAB at the end above the bar, `EndOverlay`
  over it, `Start`/`Center`/right-to-left positions, the snackbar centred above the FAB or the bar, and the tracked
  snackbar slot. The Gallery's new Scaffold page shows the whole thing.

## Phase 4 — sheets and menus

### [x] Sheet drag handle
- Reference: `SheetDefaults.DragHandle` (SheetBottomTokens: a 32 by 4 dp pill in OnSurfaceVariant, `extraLarge` shape,
  22 dp above and below it in `SheetDefaults`), and the accessibility guidance that a resize affordance needs a
  non-touch alternative.
- Landed: one shared handle (`MaterialSheetSession.DragHandle()`) drawing that pill inside a 48 dp target and named
  "Drag handle". The modal bottom sheet shows it above its close action and content, as Compose does; the standard sheet
  wraps the same pill in the button that cycles its stops, which keeps the keyboard alternative it already had. Side
  sheets carry none, as the reference's side sheets do not.
- The sheet's measurements are **options**: `MaterialSheetMetrics(peekHeight:, expandedShare:, retractShare:)`, with the
  Material numbers as its defaults (peek **SheetPeekHeight 56 dp** from `SheetDefaults.kt`, expanded .9, retract .65).
  `MaterialUI.BottomSheet` and `MaterialUI.ModalBottomSheet` take them; `With(...)` replaces one at a time.
- **Both sheets are freely resizable** (ours, on the user's direction, against the reference): Compose settles a
  released drag on its anchors — `PositionalThreshold 56 dp`, else `VelocityThreshold 125 dp/s`, else back where it
  started — so a sheet is always fully open or fully shut. Here a drag leaves the sheet at the height it was released
  at and it stays there, so either sheet can rest part way. A tap, Space or Enter still switches the standard sheet's
  stops, and a modal sheet is thrown away only once a drag has retracted **65 % of it** (`RetractShare`).
- **Neither sheet reads the pointer's speed** (ours): the reference's velocity threshold is meant for touch, and with a
  desktop mouse an ordinary drag passes 125 dp/s, which threw away sheets that were only being nudged.
- Gestures: the standard sheet's height follows the drag — the state carries a **fraction** between its two stops
  (`SetFraction`, `Fraction`, `IsExpanded` being "past half way") and the layout draws it, so pulling the handle resizes
  the sheet continuously and keeps it at the height it was released at, while a tap, Space or Enter switches stops. One
  `Draggable` does all of it, so a drag no longer ends in a click that undoes it. The modal sheet follows the pointer
  the same way and rests where it is left.
- Header layout: the drag handle is a centred 48 dp target and the close button hugs its own label at the trailing
  edge, in both the modal and the standard sheet. A full-width close row made a press anywhere across the sheet's top
  band dismiss it, so grabbing the sheet there and letting go looked like "a drag closes the sheet".
- Tests: `TheSheetHeaderLeavesTheSpaceBetweenItsControlsToTheSheet`,
  `TheStandardSheetHeaderCentresItsHandleAndEndsWithItsCloseButton`,
  `TheModalBottomSheetShowsItsDragHandleAboveTheContent` (48 px target, centred, above the content, painted in the
  on-surface-variant role), `ADraggedModalSheetFollowsThePointerAndSpringsBack`,
  `DraggingTheStandardSheetsHandleChangesItsHeightAndSettles` (a held drag grows the sheet between the stops, settles on
  the nearer one, and a tap still switches), and the existing standard-sheet handle tests.
- Also found: the standard sheet's two stops are shares of the height it is given, so in the Gallery's unbounded column
  they coincided and dragging its handle (which reached the handler — verified with a temporary trace) had nothing to
  move. The example now gives it a bounded height, and the factory's remarks say what it needs.
- Found and fixed while checking the Gallery's own page: the standard sheet read `constraints.MaxHeight` without asking
  whether its height was bounded, so in an unbounded column — the Gallery page — it measured itself infinitely tall and
  was placed outside the window, leaving the page blank. It is content-sized now (up to its 720 px maximum), and its body
  scrolls inside the panel instead of spilling past a peek stop.

### [x] Sheet anchor API
- Reference: `SheetDefaults.kt` — `SheetValue { Hidden, PartiallyExpanded, Expanded }`, `enabledValues` from
  `skipPartiallyExpanded`/`skipHiddenState`, `rememberStandardBottomSheetState`; the peek anchor is `SheetPeekHeight`,
  the maximum width `SheetMaxWidth` (640 dp).
- Landed: `MaterialSheetValue` with the reference's three names, `MaterialBottomSheetState.Value` reporting where the
  sheet rests, `SetValue(...)` moving it there (animated), `AllowHidden` as the inverse of `skipHiddenState`, and
  `Toggle`/`SetExpanded` kept for the tap and keyboard paths.
- Ours, on the free-resize decision: `PartiallyExpanded` means "anywhere between the peek height and the expanded stop"
  rather than one fixed anchor, so a drag can leave the sheet at 62 % and report a partial stop; the peek stop is
  `MaterialSheetMetrics.PeekHeight` (56 dp) and the expanded one `ExpandedShare` of the height the sheet is given.
- **Side sheets** (ours: the pinned source has none, so the official side-sheet spec governs): the panel spans the height
  it is given and takes at most half the window, up to 400 dp; its edge that faces the page is rounded 16 dp and its edge
  on the window is square; the standard form sits beside the page with no scrim and the modal form dims it. Neither has a
  drag handle, and both take their close action from their own content.
- **No built-in close button** (ours, on the user's direction; the reference has none either): the modal sheet's scrim
  is its close action — described "Close <name>", from `Strings.CloseSheet` — and a sheet that wants a visible button
  puts one in its own content, which is what the gallery's standard and side sheet examples now do. `Standard(...)` takes
  no close callback; a standard sheet closes through its stops, the page around it, or the caller's own button.
- Ours: `Hidden` collapses the height and the panel is clipped, rather than sliding a `HiddenShape` docked container below
  the edge; a hidden sheet takes no height, no input and no focus, and `Toggle` brings it back expanded.
- Tests: `TheStandardSheetSettlesOnTheStopsTheReferenceNames` (peek/expanded/hidden, the height each takes, a hidden
  sheet toggling open, and a sheet refusing to hide when `allowHidden` is false).

### [~] Menu groups, supporting text, trailing text
- Reference: `Menu.kt` / `MenuDefaults.kt`.
  - `DropdownMenuItem(supportingText, trailingContent)`: the label is `labelLarge` and the supporting line `bodyMedium`
    (`LabelWithSupportingText`), the item's minimum height is `MenuListItemContainerHeight` 48 dp with content padding
    12/0, and trailing content keeps a 20 dp box (`SegmentedMenuTokens.ItemTrailingIconSize`) so a column of items lines
    up. The segmented item is 44 dp and belongs to the segmented menu this package does not draw yet.
  - `DropdownMenuGroupLabel`: `labelLarge`, minimum height 32 dp, padding start 12 / end 4, minimum width 112, and it is
    group furniture rather than an item, so traversal skips it.
  - `MenuDefaults.GroupSpacing` is 2 dp and `groupShape(index, count)` picks leading/middle/trailing/standalone shapes.
- Landed: `MaterialUI.MenuItem(..., supporting:, trailing:)`. The core entry carries a label, an icon and an accelerator
  only, so the extra lines live beside it in a side table keyed by the entry, and `MaterialMenuPresenter.Item` lays out
  the items that carry them: the label and the supporting line share a column, the trailing text sits at the row's
  logical end (mirroring with the row in RTL), and both use the reference's typography tokens.
- Tests: `AMenuItemWithSupportingTextCarriesASecondLineAndKeepsItsTarget` (the line sits under the label, the row is
  taller than a plain item, and clicking the line invokes the item) and `AMenuItemsTrailingTextSitsAtItsLogicalEnd`
  (after the label in LTR, before it in RTL).
- **Waiting on the core**: a group heading needs a non-interactive entry kind, and Fuju's `MenuEntry` has a
  `private protected` constructor and five kinds, so this package cannot add one. The core change is open as
  [eimsound/Fuju#1](https://github.com/eimsound/Fuju/pull/1): `MenuFlyoutLabel` / `MenuFlyoutLabelEntry`, routed to a new
  `MenuPresenter.Label(entry)` with no click, no focus, no traversal and a `Heading` semantic.
- Slider audit leftovers, now closed: the stop marks are placed from the *fraction* end rather than the track's left or
  right side, so right-to-left layout keeps each mark at the end it belongs to; the inset icon decides from the active
  segment's own span whether it lies on the fill, so its ink is right in either direction; and its disabled ink is the
  package's disabled *content* (on-surface at 38 percent) rather than a track's 12 percent. Tests:
  `TheInsetIconAndTheStopMarkFollowRightToLeftLayout`, `ADisabledSlidersIconTakesTheDisabledContentInk` and
  `ACentredSliderWithStepsKeepsItsStopMarks`.
- Still to do here once a Fuju build carries it (this package consumes the published package): `MaterialMenus.Heading`,
  `MaterialMenuPresenter.Label` with the group label's measurements above, a gallery example and tests that the heading
  is skipped by traversal and that its row is 32 dp with 12/4 padding.

## Package layout
- The package's sources sit in one directory per component family (`Navigation/`, `Sheets/`, `Buttons/`, `Slider/`,
  `Menus/`, `TextFields/`, `Pickers/`, `Selection/`, `Feedback/`, `Theme/`, …), each file named for the one type it holds.
  The package documents are in `Docs/`; the namespace stays `Fuju.Material` for every one of them, so the move is
  physical and a caller sees no difference.

## Phase 5 — navigation and bars

### [x] Navigation family checked against its tokens, and its measurements moved out of the styles
- Re-read `NavigationRail*.kt`, `WideNavigationRail.kt`, `NavigationBar.kt`, `ShortNavigationBar.kt` and
  `NavigationDrawer.kt` with their token files. Three values disagreed with the tokens and are corrected:
  the rail's between-item space is `NavigationRailBaselineItemTokens.ContainerVerticalSpace` **6** (was 4), an expanded
  destination's inset is `NavigationRailHorizontalItemTokens.FullWidthLeadingSpace` **16** (was 20), and the bar's two
  heights now carry the reference's own names — `ContainerHeight` **64** (`NavigationBarTokens.ContainerHeight`, the short
  bar) and `TallContainerHeight` **80** (`TallContainerHeight`, the bar that shows labels).
- The three families built their destinations separately: the bar's press tracking and the rail's were the same class
  written twice, and each family repeated the selectable, disabled, role, name and press wiring. `MaterialNavigationItem.cs`
  now holds one `MaterialNavigationItemPress` and one `Destination(...)` that takes a `MaterialNavigationItemLook` (the
  family's item style, disabled style, ripple and the surface a press is measured against), so the three keep their own
  layouts and share the behaviour. The drawer shows its press through its item style alone, so its look carries no ripple.
- Selection repaints again. Sharing the destination behaviour had frozen two things at build time: the drawer's and the
  rail's item style was evaluated once instead of being passed as a factory, and the bar's and drawer's row colour was read
  once instead of tracked. The look now takes `Func<Style>` for the item style, both rows set their foreground as a tracked
  read, and the bar's indicator owns its own `Animated<float>` bound to the destination's selection rather than depending
  on a host's frame effect and a shared spring, which in the running gallery left the pill on the destination chosen
  first. `ADrawersChosenRowTakesThePillAndTheOneItReplacedGivesItUp` pins the drawer's repaint.
- The three navigation `…Styles` classes held some thirty measurements, against this package's own rule that a styles
  class declares no constants. They now live on the controls (`MaterialNavigationRail`, `MaterialNavigationBar`,
  `MaterialNavigationDrawer`), each still naming its token, and the styles classes keep only `Style` and colour members.
  The drawer's and bar's token values were already right (`ContainerWidth` 360, indicator 336 by 56, icon 24, container
  `CornerLargeEnd`).

### [x] Wide navigation rail
- Reference: `WideNavigationRail.kt`, `WideNavigationRailState.kt`, `NavigationRailCollapsedTokens` and
  `NavigationRailExpandedTokens`: collapsed 96 dp on the surface role with no corner, expanded 220–360 dp on the surface
  container with a large corner (16) and an active indicator 56 wide by 32 high collapsed, 56 high expanded; the state is
  `WideNavigationRailValue { Collapsed, Expanded }` with `expand`, `collapse`, `toggle`, `snapTo`, a target and a current
  value.
- Landed: `MaterialWideNavigationRailValue`, `MaterialWideNavigationRailState` (target, current, is-animating, the four
  moves) and `MaterialUI.WideNavigationRail(...)`, which drives the existing animated rail from the state. The rail's
  container follows the width — surface to surface container, corner 0 to 16 — for the animated rail as it moves and for
  the static expanded form.
- Ours: the collapsed rail keeps its labels (the reference shows icons alone), and the expanded shadow (level 2) is left
  to the container's tone rather than cast.
- Tests: `TheWideRailFollowsItsStateAndChangesContainerWithIt` (96 dp collapsed, 220 expanded, the state's target, current
  and animation flag, the surface-container tone with a rounded corner, a toggle heading back, and an out-of-range value
  refused). The modal form keeps its own tests.

### [x] App bar: centred small title
- Reference: `AppBar.kt`'s `CenterAlignedTopAppBar`, with `TopAppBarHorizontalPadding` 4 and the flexible title inset.
- Landed: `MaterialUI.CenterAlignedSmallAppBar(...)`. A small layout places the title at the bar's own centre first and then the
  navigation icon and actions over it at the two ends, so a wider slot narrows the title rather than moving it; both slots
  keep their own heights. `CollapsedHeight` (64), `HorizontalPadding` (4) and `SlotReserve` (a 48 dp icon plus the title's
  inset) sit on the control, named for their source.
- Tests: `TheCentredAppBarsTitleKeepsItsCentreWhateverTheSlotsWeigh` (a 48 dp and a 120 dp navigation slot leave the
  title's centre unchanged, with the slots at the bar's padding) and
  `TheCentredAppBarMirrorsItsSlotsInRightToLeftLayout`.

### [x] App bar row/column
- Reference: `AppBarRow.kt`, `AppBarColumn.kt` and `AppBarDsl.kt`, whose `AppBarRow`/`AppBarColumn` are adaptive rows of
  actions: the items sit along the axis while they fit, `maxItemCount` caps how many show — the last place belongs to the
  overflow indicator — and the rest are offered in the menu that indicator opens (`AppBarOverflowIndicator`, a MoreVert
  icon button).
- Landed: `MaterialAppBarItem` (an action, or a custom node the caller draws) and `MaterialUI.AppBarRow` / `.Column` with
  `maxItems`. One layout measures each item, keeps what the length allows and shows the overflow indicator, whose menu is
  built from the items the row could not show.
- Ours: the items are plain icon buttons rather than a DSL scope of composables, and an item's menu entry invokes the same
  action as its button; the reference's toggleable item kind is not offered because a bar of app actions in this package is
  made of icon buttons whose state the caller draws.
- Tests: `AnAppBarRowKeepsItsActionsWhileTheyFitAndOverflowsTheRest` (three actions fit 400 dp; a 96 dp row overflows, and
  choosing the hidden action from the menu runs it) and `AnAppBarRowAndColumnHonourTheirItemLimit` (a limit of two leaves
  one action and the indicator; a column is one item wide and grows down the axis).

## Phase 6 — search

### [x] Search: what `SearchBar.kt` actually offers, and which composable this package mirrors
- Read the whole of `SearchBar.kt` (public composables, `SearchBarState`, `SearchBarDefaults`, `SearchBarLayout`,
  `SearchBarImpl`, and the tokens). Its public surface is **eight** composables, not two:

  | Composables | Host and shape | Ours |
  | --- | --- | --- |
  | `SearchBar` (expressive) | one field whose surface **grows and morphs** from the field's pill (corner 28) to `fullScreenShape` (CornerNone), content under a divider; driven by `SearchBarState` | ✅ `MaterialUI.SearchBar` |
  | `ExpandedFullScreenSearchBar`, `ExpandedFullScreenContainedSearchBar` | the same, pre-expanded and dialog-hosted | ✅ `MaterialFullScreenSearch` (FullScreen / Contained) |
  | `DockedSearchBar` (expressive) | its own `Surface` + `Column`: field, `HorizontalDivider` in `Outline`, and a *bounded* table `heightIn(min(min(240, cap), cap))` with `cap = 2/3` of the window; width `SearchBarMinWidth` 360 | ✅ `MaterialUI.DockedSearchBar` |
  | `ExpandedDockedSearchBarWithGap` | **dialog/popup-hosted** (`PopupProperties(focusable = true)`): the field with a separate dropdown surface, `dockedDropdownShape` 12, `dockedDropdownGapSize` 2, scrim, table capped at **1/2** the window with a 240 floor | ✅ `MaterialUI.DockedSearchBarWithGap` — the numbers match to the token |
  | `ExpandedDockedSearchBar` | the bounded-table form, pre-expanded | ✅ `MaterialSearchBarState` starts a bar expanded |
  | `TopSearchBar` / `AppBarWithSearch` | the field inside an app bar row, 4/8 paddings, field 360–720 | ✅ `MaterialUI.TopSearchBar` |
  | baseline `SearchBar` / `DockedSearchBar` (`expanded`/`onExpandedChange`) | the pre-expressive APIs | — |

- So this package's docked search bar mirrors `ExpandedDockedSearchBarWithGap`, whose dropdown gap, shape and half-height
  cap it already matches; the earlier note calling the whole family "four forms" was wrong in two ways — `SearchBar` and
  `DockedSearchBar` are separate implementations rather than one component with a flag, and the with-gap form is a
  dialog-hosted composable of its own.
- Missing, in the order they would be worth adding:
  1. ✅ **`SearchBar`** — `MaterialUI.SearchBar(...)` returns `MaterialSearchBarMorphNode`: the field in the page
     grows into a search view filling the window and shrinks back into the page. It is one field node for both states — it
     moves into the surface and back — so text, caret and input state carry across and no keystroke is dropped. Grown, it
     uses the same `MaterialSearchHeader` as the full-screen search (Back in the 48 dp slot, field 16 dp in), so the two
     look alike on purpose; what differs is that this one grows out of its own field instead of appearing as an overlay.
     The surface paints its corner from the expansion (28 dp closed, square open) and the results fade in once it is under
     way; Escape, Back or `Collapse()` return the field to the page. Opening is a press on the field, or `Expand()`.
  1a. `TopSearchBar` — an app bar row with the field in it; pressing the field opens the same search view the full-screen
     and contained searches use (SearchBar.kt's `TopSearchBar` expands to a search view, not to a table). It opens on the
     pointer release, because the press is what focuses the field.
  2. ✅ **`SearchBarState`**: `MaterialSearchBarValue { Collapsed, Expanded }` and `MaterialSearchBarState` with
     `TargetValue`, `CurrentValue`, `Progress`, `IsAnimating`, `Expand`, `Collapse`, `Toggle` and `SnapTo`, which
     `MaterialUI.DockedSearchBarWithGap(..., state)` takes. The bar then expands because the state says so rather than when its
     field is focused, reports the progress it draws back to the state, and an invalid value is refused. Without a state
     it behaves as before. Ours: the reference's moves are suspending (`animateToExpanded`/`animateToCollapsed`/
     `snapTo(fraction)`), where these start the bar's own animation and return.
  3. ✅ **`DockedSearchBar`** as the single-surface, divider, two-thirds form: `MaterialUI.DockedSearchBar(...)` and its
     `MaterialDockedSearchBarNode`. One container on the surface container role with `DockedContainerShape`'s 28 dp corner,
     between `SearchBarMinWidth` 360 and `SearchBarMaxWidth` 720 wide, the field at 56 dp, a divider in `Outline` while it is
     open, and a table from `min(DockedExpandedTableMinHeight 240, cap)` to `cap = 2/3` of the window. The bar is clipped so
     the table keeps its full height for focus and scrolling while only what the expansion uncovered is shown.
- Motion, to the reference's own numbers (SearchBar.kt's animation block): the docked table waits
  `AnimationDelayMillis` = MotionTokens.DurationShort2 **100 ms**, then one tween — **600 ms** (`DurationLong4`) on
  `EasingEmphasizedDecelerate` (0.05, 0.7, 0.1, 1.0) opening, **350 ms** (`DurationMedium3`) on `CubicBezierEasing(0, 1, 0, 1)`
  closing — and the fade runs on that same curve and the same progress as the height, because `DockedEnterTransition` is
  `fadeIn + expandVertically` on one spec. `AnimationForContentFadeInSpec`/`FadeOutSpec` (100 ms with a 50 ms delay, standard
  accelerate/decelerate) belong to the expanding `SearchBar`, not to this one.
- Style, from the same tokens: container `SurfaceContainerHigh` with `DockedContainerShape`'s 28 dp corner, `Outline` divider,
  field `BodyLarge` on full-round `SearchBarTokens.ContainerShape` (the same colour as its container), 360–720 wide, table
  `min(240, cap)` to `cap = 2/3`. Ours: the container's Level3 tonal elevation and shadow are the package's shadow recipe at
  that depth, since Fuju does not model tonal overlays.
- The expanded search view follows `SearchViewTokens` too: its header is **FullScreenHeaderContainerHeight 72** (taller than
  the 56 dp field, because the search view is its own surface), its field is flat inside that surface, it keeps
  `CornerExtraLarge` 28 when contained and `CornerNone` when full-screen, and it takes the container elevation. The Back
  button the reference leads with is how it is dismissed by pointer.
- The field's inner buttons — the clear button of a search field, and a text field's reveal button — show a **round** state
  layer: M3 draws them as icon buttons, where the core presenter's `InnerButton` is a 3 dp square. `MaterialTextFieldPresenter`
  overrides it with a full-round layer; the shape is the whole package's, so every Material text field gains it.
- The search's Back button keeps its 48 dp target instead of stretching to the header's height, which turned its state layer
  into a tall stadium.
- The header has its own layout, `MaterialSearchHeaderLayout` (the arrangement is `MaterialSearchLayout`, shared with the
  closed bar's pill), mirroring what SearchBar.kt's `SearchBarLayout` does for the input field:
  the leading slot takes its width at the header's full height, and the field is **measured at the collapsed height (56 dp)
  and centred**, so the glyph and the text share one centre whatever height the header has. Measured in the harness: a 56 dp
  bar puts the icon's centre and the field's caret on 28. Before this, the row placed both at its top edge, which is the
  crooked icon in the screenshots.
- A docked search draws the **same header** as the full-screen one (`MaterialSearchHeader`), and its height follows the
  search: **56 dp** (`SearchBarTokens.ContainerHeight`) while it is closed, growing to 72 as it opens. The header is 72 dp
  (`FullScreenHeaderContainerHeight`), the search glyph while it is closed and Back — which closes it — while it is open, the
  field growing beside a fixed 48 dp slot so the text does not jump. Only where the results go differs (a bounded table on
  the page, or the window), which is the difference between the two forms in the reference too.
- The API follows the reference's names: `MaterialSearchBarDefaults` (the measurements, shapes and colours of
  `SearchBarDefaults` and its tokens, public), `MaterialUI.DockedSearchBar` (`DockedSearchBar`),
  `MaterialUI.DockedSearchBarWithGap` (`ExpandedDockedSearchBarWithGap`), `MaterialUI.TopSearchBar`
  (`TopSearchBar`, a field in an app bar row) and `MaterialSearchBarState.SnapTo(float fraction)` beside the value form.
  `Create` and `Docked` stay as aliases so nothing that used them breaks.
- One component draws the closed search wherever it stands: `MaterialSearchPill` (the container, a 48 dp slot with the glyph,
  and the flat field beside it) is what the bar in the page, the dropdown and an app bar's search slot all use, and the
  numbers come from `MaterialSearchBarDefaults` alone — the internal token class and the header's own copies are gone.
- Every search draws the same field: one surface (a pill for the dropdown, the 28 dp container for the docked bar),
  the search glyph at its leading edge inside that surface, its 24 dp glyph centred in a 48 dp slot offset by
  `SearchBarIconOffsetX` (4 dp) so the glyph's edge lands on the field's 16 dp content padding, as `SearchBarDefaults.InputField`
  does, a flat text field, and the clear button the field already had.
  Ours: the glyph is a sibling node in the surface's row rather than the field's decoration slot, because this package's
  search field is the core's `TextEditorNode` and only `MaterialTextFieldNode` carries icon slots.
- The field's leading icon follows the reference's `SearchBarDefaults.InputField`: the search glyph while it is a bar, and
  Back — which dismisses — while it is an expanded search view. Ours: the glyph is drawn beside the field rather than in the
  field's own decoration slot, because this package's search field is the core's `TextEditorNode` and only
  `MaterialTextFieldNode` carries icon slots.
- Both presentations now build their field, their query binding, their keyboard navigation over the results and their
  state through `MaterialSearchField` and `MaterialSearchBarState`: the dropdown keeps its popup and the inline bar draws
  its own container, and neither repeats the other's parts.
- Landed this round: contained expansion (see below).

### [x] Wide navigation rail
- Reference: `WideNavigationRail.kt`, `WideNavigationRailState.kt`, `NavigationRailCollapsedTokens` and
  `NavigationRailExpandedTokens`: collapsed 96 dp on the surface role with no corner, expanded 220–360 dp on the surface
  container with a large corner (16) and an active indicator 56 wide by 32 high collapsed, 56 high expanded; the state is
  `WideNavigationRailValue { Collapsed, Expanded }` with `expand`, `collapse`, `toggle`, `snapTo`, a target and a current
  value.
- Landed: `MaterialWideNavigationRailValue`, `MaterialWideNavigationRailState` (target, current, is-animating, the four
  moves) and `MaterialUI.WideNavigationRail(...)`, which drives the existing animated rail from the state. The rail's
  container follows the width — surface to surface container, corner 0 to 16 — for the animated rail as it moves and for
  the static expanded form.
- Ours: the collapsed rail keeps its labels (the reference shows icons alone), and the expanded shadow (level 2) is left
  to the container's tone rather than cast.
- Tests: `TheWideRailFollowsItsStateAndChangesContainerWithIt` (96 dp collapsed, 220 expanded, the state's target, current
  and animation flag, the surface-container tone with a rounded corner, a toggle heading back, and an out-of-range value
  refused). The modal form keeps its own tests.

### [x] App bar: centred small title
- Reference: `AppBar.kt`'s `CenterAlignedTopAppBar`, with `TopAppBarHorizontalPadding` 4 and the flexible title inset.
- Landed: `MaterialUI.CenterAlignedSmallAppBar(...)`. A small layout places the title at the bar's own centre first and then the
  navigation icon and actions over it at the two ends, so a wider slot narrows the title rather than moving it; both slots
  keep their own heights. `CollapsedHeight` (64), `HorizontalPadding` (4) and `SlotReserve` (a 48 dp icon plus the title's
  inset) sit on the control, named for their source.
- Tests: `TheCentredAppBarsTitleKeepsItsCentreWhateverTheSlotsWeigh` (a 48 dp and a 120 dp navigation slot leave the
  title's centre unchanged, with the slots at the bar's padding) and
  `TheCentredAppBarMirrorsItsSlotsInRightToLeftLayout`.

### [x] App bar row/column
- Reference: `AppBarRow.kt`, `AppBarColumn.kt` and `AppBarDsl.kt`, whose `AppBarRow`/`AppBarColumn` are adaptive rows of
  actions: the items sit along the axis while they fit, `maxItemCount` caps how many show — the last place belongs to the
  overflow indicator — and the rest are offered in the menu that indicator opens (`AppBarOverflowIndicator`, a MoreVert
  icon button).
- Landed: `MaterialAppBarItem` (an action, or a custom node the caller draws) and `MaterialUI.AppBarRow` / `.Column` with
  `maxItems`. One layout measures each item, keeps what the length allows and shows the overflow indicator, whose menu is
  built from the items the row could not show.
- Ours: the items are plain icon buttons rather than a DSL scope of composables, and an item's menu entry invokes the same
  action as its button; the reference's toggleable item kind is not offered because a bar of app actions in this package is
  made of icon buttons whose state the caller draws.
- Tests: `AnAppBarRowKeepsItsActionsWhileTheyFitAndOverflowsTheRest` (three actions fit 400 dp; a 96 dp row overflows, and
  choosing the hidden action from the menu runs it) and `AnAppBarRowAndColumnHonourTheirItemLimit` (a limit of two leaves
  one action and the indicator; a column is one item wide and grows down the axis).

## Phase 7 — small isolated fixes

### [x] Progress indicator thickness, colours and stroke
- Reference: the pinned source's indicators take no thickness — their values are tokens (`LinearIndicatorHeight`,
  `CircularProgressIndicatorTokens.TrackThickness`) — so a caller-set thickness is **ours**. The pinned factories do
  expose `color`, `trackColor`, `strokeCap`, `gapSize` and `stopSize`, and the official Accessibility guidance needs a
  caller colour inside buttons.
- Landed: `SetThickness`, `SetColors(MaterialProgressColors)`, `SetStrokeCap`, `SetGap`, `SetStopSize`,
  `SetWaveAmplitude`, `SetWaveLength` and `SetWaveSpeed`. The stop mark keeps its own size, as the reference's
  `StopSize` does; the earlier note that it followed the thickness was wrong. The wave setters scale the default
  amplitude, replace the form's wavelength and set a speed (default one wavelength per second). `SetTrackVisible(false)`
  removes the track, as the official guidance asks inside a button. The wavy linear track is straight, as the official
  example draws the unloaded part, and the circular wave moves one wavelength per second: its phase was being multiplied
  by the circle's vertex count, which made it about nine times too fast. The circular active path is the reference's
  rounded star (`MaterialPolygon`, outer `.35/.4`, inner `.5`) sampled from its cubics, with the arc starting at the
  plain circle's start and the wave offset by one vertex. The track gaps are placed from the active endpoints at the
  endpoints' own radii, so the uneven star arc length does not leave them skewed. The star is rotated linearly by the
  wave phase and its active segment starts at a point interpolated at the start angle, avoiding the correction
  rotation that made the wave twitch, and the
  indeterminate flat line paints its track before its active segments so a short head is not covered. The
  indeterminate arc starts at 3 o'clock, as `drawArc(0)` plus the global and additional rotations in the reference,
  while the determinate arc keeps 12 o'clock for both flat and wavy.
- Tests: `AThickerProgressIndicatorPaintsAndMeasuresItsThickness` (8 px measures 8 high and paints 8 px across, not 4),
  `ProgressColoursStrokeGapAndStopAreConfigurable`, `CustomProgressColoursPaintTheActiveTrackAndStop`,
  `WavyProgressAcceptsAmplitudeWavelengthAndSpeed` (zero amplitude flattens the stroke, full amplitude restores the wave,
  the bounds validate), `AProgressIndicatorCanDropItsTrack` and `ProgressSettingsValidateTheirMeasurements`.

### [x] Badge four-character cap
- Reference: the official badges spec states the four-character maximum and shows "999+" for a count past it; the pinned
  source's `Badge` takes arbitrary content and sets no limit, so the limit is **ours** from the spec.
- Landed: `MaterialBadge.MaxLength` (4), `Number(count)` (three digits and a plus past 999) and a `Content` value longer
  than four characters shortened to three and a plus. The accessible name keeps the whole value. `DotBadge` and the
  value/count badges also take the pinned `containerColor`/`contentColor` roles.
- Tests: `ABadgeShowsFourCharactersAtMost` and `BadgeColorsAreTheCallers`.
- Snackbar: `Show` takes a `MaterialSnackbarColors` (container, content, action, dismiss roles; inverse defaults), so
  the pinned `SnackbarDefaults` colours are the caller's; `SnackbarColoursAreTheCallers` checks the painted container.

### [x] List item single-choice mode
- Reference: the pinned source's `ListItem` takes no role — a caller passes `Modifier.selectable` with the one it wants —
  so the two roles this package needs are named factories, which is **ours**.
- Landed: `MaterialUI.RadioListItem(...)`, the same row as `Selectable` announced as a radio button.
- Tests: `ASingleChoiceListAnnouncesRadioButtons`.

### [x] Checkbox error state
- Reference: the official specs add an error state; the pinned source's `CheckboxDefaults.colors()` has none, so the state
  is **ours**.
- Landed: `MaterialCheckboxNode.Invalid(...)`. The outline, the container and the mark take `Error` / `OnError`, the
  opacities of a disabled checkbox still apply, and the node reports itself invalid to assistive technology.
- Tests: `AnInvalidCheckboxPaintsTheErrorRolesAndSaysSo` (the error role is painted on the invalid box and not on a valid
  one; the accessibility element reports invalid).

## Phase 8 — shape family

### ✅ `MaterialShapes` polygon family
- `MaterialPolygon` (rounded polygons with rounding and smoothing per corner, from `RoundedPolygon.kt`), `MaterialShapes` (the
  reference's thirty-five), `MaterialPolygonMorph` (from `Morph.kt` with its measuring and feature mapping) and
  `MaterialCornerRounding`, all in `src/Fuju.Material/Shapes/`.
- The loading indicator draws its sequence from the family; `MaterialSurface.Shape`, `MaterialCard`'s shaped overloads,
  `MaterialUI.ShapedFab`, both sheets and `MaterialToggleButtonLook.Shape` take a polygon.
- Ours: the corner tokens are `MaterialCorners` now (they held the name `MaterialShapes`), a shaped component paints nothing
  outside its outline and shows its press as the shape's state layer, and a shaped toggle keeps one shape rather than morphing
  corners.

### Blocked on Fuju: clipping to an arbitrary path
- A shape is drawn as a polygon, but content and overlays cannot be clipped to one: Fuju clips to a rectangle with corner
  radii only. Shaped surfaces, cards and FABs therefore paint nothing outside their outline — the press is the state layer,
  filled to the shape, and the ripple's growing circle is not drawn at all.
- Filed as <https://github.com/eimsound/Fuju/issues/2>. When it lands: draw the circle again (the guard in
  `MaterialRipple.PaintFeedback`), clip shaped content where it matters, and turn the button's expressive morph into a clip
  path rather than a corner-radius tween.

## Colour

- The generator matches material-color-utilities exactly for both variants the package offers: 31 seeds (a hue sweep plus
  greys, white, black and low chroma) × light and dark × contrast -1/0/1 × 48 roles — **8,928 values each** — are byte-identical
  to `SchemeExpressive` and to `SchemeTonalSpot` after the two fixes below. Harness: compile the vendored mcu (`java/`, with
  stubs for `androidx.annotation` and errorprone's annotations), dump a variant, diff against ours.
- Fixed: the yellow palette's averaged tone 99 truncated its channels where mcu rounds them (light surfaces a shade dark).
- Fixed: the spec's role tones were Expressive-only — `MaterialColorSpec2025` ported ColorSpec2025's branch *for EXPRESSIVE* on
  every role that branches on the variant, so TonalSpot palettes still produced Expressive tones (2,366 of 8,928 values wrong).
  The TONAL_SPOT branches are in: the neutral-derived chroma multipliers (1.7, and 1.25/1.4/1.5/1.7 for the surface containers),
  `primary`/`primaryContainer`/`secondaryContainer`/`tertiary`/`tertiaryContainer` tones, and the fixed roles that follow them.
- `MaterialColorScheme.TonalSpot(seed, dark, contrast)` and `MaterialTheme.Dynamic(seed, variant, contrast)` are Material You's
  own variant: the seed's hue kept in primary and secondary, a small turn for tertiary, a calm neutral. `MaterialTheme.Expressive`
  stays for the vivid variant. The gallery's "follow the system colour" uses `Dynamic` — the system accent becomes a theme that
  looks like itself, where the Expressive scheme turned a blue accent's tonal buttons green.
- On record: Compose's `dynamicLightColorScheme` names no variant — it reads the operating system's scheme (API 34+) or its tonal
  palette (31–33) — so the variant for a *system* colour is this package's choice, and TonalSpot is mcu's recommended one.
- Also on record: `MaterialTheme.Light` is Compose's `expressiveLightColorScheme()` (tone-30 `on*Container`s) while
  `MaterialTheme.Dark` is the baseline `darkColorScheme()`, because Compose ships no expressive dark preset.
- A scheme may also be assembled by the caller: `MaterialColorScheme.Light(...)`/`.Dark(...)` take every role as an optional
  colour over the baseline, and `MaterialTheme.With(scheme)` applies it.

## Phase 9 — motion

Ordered as they are worth doing: the parallax completes the carousel, and the FAB's scroll transform refines one that already
works.

### ✅ The wheels and the other forms are one value
- A wheel that is away from the tree cannot animate, so the option it was asked for is recorded on the state and it mounts on that
  one rather than on the position it left. Laying a wheel out is what puts the numbers on it, so the picker lays the wheels out when
  it shows them; a wheel that is away takes its target at layout, and one that is still moving lays out where it has reached.
- A jump of more than half the list lands on the option instead of rolling through the whole list, which reads as a fault rather
  than as a wheel turning. A finger on the wheel is the authority while it is there, so nothing is taken from it.

### ✅ The scroll form back in the time picker, and why it hung
- The hang was a focus, not a form swap: `FocusModeEntry` moved focus to the clock's hour segment for every mode that was not text
  input, so switching to the wheels focused a node the wheels' form does not contain — a node out of the tree, whose focus
  indication then animated for ever. The clock reported one animator running with no node animating, which is what a slotted
  animation on a detached node looks like, and the picker never idled again: the wheels answered a drag but not the mouse wheel.
- A form's entry control is now the one its own form holds, and only when that control is in the tree. The three swap mechanisms
  tried before this (a single `Show`, keeping all three and toggling `IsVisible`, `ReplaceChildren`) all behaved the same, which is
  what pointed away from the swap and at the focus.
- `MaterialTimePickerDisplayMode` is `Picker`, `Input`, `Scroll` again, with the reference's two toggles and the wheels' own form;
  the wheels, the dial and the fields share one time across a switch.
- Tests: each form's toggles, the wheels setting the time and keeping it across forms, a time set on the clock reaching the
  wheels, the 24-hour hour wheel and its colon, and a full round trip through all three forms that must leave the clock idle and
  the wheels still answering the mouse wheel.

### ✅ Time picker forms, named and paired as the reference names and pairs them
- `MaterialTimePickerDisplayMode` is `Picker`, `Input`, `Scroll` — TimePickerDisplayMode's three — where the dial was called
  `Clock`.
- The toggles are the reference's pairings: `TimePickerDialogDefaults.DisplayModeToggle` switches Picker and Input (keyboard ⟷
  clock), and `ScrollDisplayModeToggle` switches Input and Scroll (keyboard ⟷ swipe-vertical), so the wheels are reached from
  text input and go back to it, not to the dial. Accessed names are the reference's strings: "Switch to text input mode",
  "Switch to clock mode", "Switch to scroll mode".
- The dialog names the form it shows, `TimePickerDialogDefaults.Title`: "Select Time" for the dial and the wheels, "Enter Time"
  for text input, and its draft opens in the caller's form.
- Tests: each form carries exactly the toggles the reference pairs it with, the wheel's toggle lands in text input, and the
  dialog's title follows the form.

### ✅ The time picker's three forms share one value and one layout
- The input fields now follow a time set on the state (or by the dial or the wheels) instead of keeping the text they
  last held; a field that has focus keeps what is being typed. A wheel already shown once keeps the labels of the layout
  it left when it is put back, so it invalidates its layout on mount and lays out the option it was asked for. A click selects a field's text and a click on the dial
  selects one number, not the hour and then a minute from the same pointer.
- Layout follows TimeInputImpl and TimeScrollImpl: the period and the form toggle sit in a side column at the row's end
  (the toggle under the period, on the fields' bottom edge in 24-hour mode), the wheels and that column are top-aligned,
  and the dial's toggle sits under the header and dial rather than under the header alone. The gallery centres the
  example in its card.
- Ours: the inline picker keeps a form toggle in every form because one component merges the reference's `TimePicker`,
  `TimeInput` and `TimeScroll`; the reference's inline `TimePicker` has none and its dialog puts the toggle in the action
  row.
- Tests: `ATimeSetOnTheStateReachesTheTextFieldsInEveryForm`, `TheInputPageKeepsItsPeriodBesideTheFieldsAndItsToggleBelow`,
  `OneClickOnTheDialSelectsTheHourOnlyOnce`, `AClickOnATimeFieldReplacesItsValue`.

### ✅ Time picker scroll selector
- `MaterialScrollFieldState` and `MaterialScrollFieldNode` (from `ScrollField.kt`): the wheel that snaps to the option under its
  centre — three rows, the selected one on the centre line, its neighbours faded, a 300 ms legacy tween to settle
  (AnchoredDraggableDefaults.SnapAnimationSpec), moved by drag, wheel, arrows, Home and End, and wrapping past its last option
  into its first.
- `MaterialTimePickerDisplayMode.Scroll` puts two of them in the picker beside the clock and the text input, with the period
  beside them on a 12-hour clock and the picker's own mode toggle below; the wheels, the clock and the fields all read and write
  the same time, so switching forms keeps it.
- Ours: ScrollField.kt is a pager with a snap spec per drag; this keeps a fractional position over a repeating list, which is what
  lets the wheel turn without a seam and moves one option per key rather than one page.
- Tests: a drag of exactly one option, the wrap, the keyboard, the state moving the wheel, the selection reported once per option;
  the picker's wheels setting the time and keeping it across forms, and a time set on the clock reaching the wheels.

### ✅ Carousel parallax
- Reference: `carousel/CarouselParallaxScrollEffect.kt`.
- `MaterialCarouselParallax.Calculate` transcribes `calculateItemInfo` and `getMaskIntensity`: an item's mask keeps a
  share of its main axis set by its aspect ratio (1/4 below 9:16, 1/3 at square, 1/2 above 16:9), it closes from the
  edge the item is leaving, and its content moves the other way by the same distance. `MaterialUI.UncontainedCarousel`
  wraps each item in that mask; the snapping, multi-browse and hero forms keep their keyline arrangement.
- The effect is scroll-driven, so the pinned source has no reduced-motion switch and neither does this; the gallery's
  uncontained and mixed-aspect rows show it as their cards cross the viewport edge.
- Ours: the item's layout, semantics and focus stay at its own bounds; only painting is masked, matching the reference's
  layer clip. The mask shape is the item's bounds, not a caller shape.
- Tests: the visible, leading, trailing and clamped readings, the aspect-ratio stops and their interpolation, and a card's
  content moving 30 px against its frame as it leaves; the full suite stays green.

### ✅ The carousel's remaining forms: mixed aspects and full screen
- Reference: `Keylines.kt` `uncontainedKeylineList`, `Carousel.kt` `HorizontalUncontainedCarousel`; full screen is
  official spec, absent from the pinned source.
- `MaterialUI.UncontainedCarousel(items, itemWidths, …)` gives every item its own width, keeps the free scrolling and the
  parallax; `MaterialUI.FullScreenCarousel(items, …)` fills its width, leaves the 16 dp gap, has no side inset, and snaps
  one item at a time, re-aligning the focused page when the window resizes.
- Ours: the pinned source's uncontained carousel gives every item one width and leaves mixed aspects to the parallax
  effect on a caller-built list; the overload brings that row into the carousel. Full screen has no pinned form, so it
  follows the official spec.
- Tests: mixed widths stay at their own sizes and positions while scrolling, the overload validates its array, the
  full-screen items fill the viewport with the gap, page by keyboard and re-measure on resize, and the gallery shows both.

### ✅ `SwipeToDismissBox`
- `MaterialUI.SwipeToDismissBox(state, content, background, onDismiss, enableStartToEnd, enableEndToStart,
  gesturesEnabled)` and `MaterialSwipeToDismissBoxState`, from `SwipeToDismissBox.kt`: the row drags over its background and
  settles in place or dismisses, past `positionalThreshold` (56 dp) or faster than `DismissVelocityThreshold` (125 dp/s).
  The settle is AnchoredDraggableDefaults.SnapAnimationSpec's 300 ms tween, `onDismiss` runs once when the row comes to rest
  dismissed, and the state is scriptable (`Reset`, `Dismiss`) for a caller that offers a button instead of a swipe.
  Ours: no keyboard gesture — the reference has none — and the dismissal callback carries a bool (towards the reading
  direction's end) rather than the enum, since a delegate over an enum boxes it (FUJU0205).

### [ ] FAB ↔ extended transform on scroll
- Reference: `FloatingActionButton.kt` `Modifier.animateFloatingActionButton`.
- Why third: the extended FAB already collapses on demand; this ties it to a scroll behaviour so it collapses as the page
  scrolls, which is a refinement rather than a missing form.
- Plan: icon/label fade plus shape transform tied to a scroll behaviour, in place of the current width-only expansion; reuses
  `MaterialAppBarScrollBehavior`.
- Tests: the label is gone at the collapsed scroll offset and back at the top; reduced motion switches instead of fading.

### ✅ Loading indicator colours and the determinate circle's rotation
- Reference: `LoadingIndicator.kt` exposes `color`, `containerColor` and `indicatorColor`; the pinned default
  determinate pair is `Circle.transformed(rotateZ(360/20))` and `SoftBurst`, so the circle's vertices line up with the
  burst it morphs into.
- Landed: `SetColors(MaterialLoadingIndicatorColors)` with the shape, container and on-container roles (default primary
  for the shape, primary-container and on-primary-container for the contained form), resolved from the theme at paint.
  `DefaultDeterminateShapes` now starts from the 18° circle, as the reference's default does. `SetContainerShape` takes
  the pinned `containerShape` as a `MaterialPolygon`, defaulting to the circle. The node also honours a caller's
  `.Width`/`.Height`; the painter scales the container and the shape's share of it, covering the official 24–240 range.
- Tests: `CustomLoadingColorsReplaceTheDefaultRoles` checks the painted container and shape roles and that the default
  is gone; `AContainedLoadingIndicatorCanTakeACustomContainerShape` checks a square covers more than the default circle;
  `LoadingIndicatorsScaleToTheCallersSize` checks 24 and 96 containers; the existing determinate endpoint test still
  passes with the rotated circle.

## Phase 10 — smaller gaps

Each of these is a form a page already demonstrates the rest of; none blocks anything else.

### [ ] Dialog actions as caller-owned slots, and the strings the package still hard-codes
- Audit (2026-12): the dialogs and pickers write their own button labels — `"OK"` and `"Cancel"` in
  `MaterialTimePickerDialog.Factory`/`MaterialTimePickerDialogSession`, `MaterialDatePickerDialog.Factory` and
  `MaterialDatePickerDocked`; `"Apply"` in `MaterialDatePicker.Factory`; `"Apply range"` in
  `MaterialDateRangePicker.Factory` — twelve occurrences over six files. The package also hard-codes accessible names
  (`"Close"`, `"Back"`, `"Search"`, `"Drag handle"`, `"Confirm time"`, `"Switch to calendar mode"`, …), dialog titles
  (`"Select Time"`/`"Enter Time"`), month navigation labels and the pickers' validation sentences.
- Direction (user's): prefer **slots** over strings. A dialog or picker takes the caller's action nodes (as
  `MaterialDialog` already does with its confirm/dismiss buttons), so the package owns no button label and no locale;
  the caller composes "OK", "取消" or anything else. Where a string cannot be a slot — a dialog title, a validation
  sentence, an icon button's accessible name — the caller supplies it, or it comes from `ControlStrings.Current` when
  the core table has the word (`Close`, `Back`, `Search`, `More`, `Previous`, `Next`).
- Open questions to settle before coding: which factories take action slots and which keep convenience defaults;
  whether a caller-supplied title/validation callback is a factory parameter or a `MaterialStrings` table like the
  core's `ControlStrings` (which is `sealed`, so it cannot be extended); and whether the date/time picker dialogs keep a
  default English pair for callers that do not care.
- Do not implement yet: this is a design decision first.

### [ ] Slider custom thumb and track
- Reference: `SliderDefaults.Thumb`, `SliderDefaults.Track`. (Moved here from Phase 2, where it was the last item left.)
- Plan: expose the two canvas painters as optional callbacks so a caller can draw a stop-dot track or a custom thumb.
- Tests: a custom painter receives the documented geometry and is called once per frame; the default painters stay the
  defaults.

### [ ] Date picker: range text input, full-screen dialog
- Reference: `DateRangePicker.kt`'s text-input mode and `DatePickerDialog.kt`'s `fullscreen` form.
- Plan: the range entry form beside the calendar, and the full-screen dialog beside the docked one.
- Tests: typed range text parses into the same state the calendar edits; the full-screen dialog covers the window and keeps
  the draft on cancel.

### [ ] Dialog unsaved-changes guard
- Reference: `AlertDialog` samples' discard-on-dismiss pattern.
- Plan: an optional confirm-on-dismiss hook so a dialog with edits asks before closing.
- Tests: Escape and the scrim ask first when the hook refuses; a confirmed close dismisses once.

### [ ] Navigation drawer drag
- Reference: `ModalDrawerSheet`'s drag-to-dismiss.
- Plan: the modal drawer follows a drag from the edge the way the sheets do and dismisses past a share, with the state
  scriptable for a caller without a pointer.
- Tests: a drag past the share dismisses and a short one returns; the drawer cannot be dragged in a layout direction that
  has no room for it.

## Housekeeping

### [x] Ignore `.openidea/`
- Done: `.openidea/` is in `.gitignore`, so it no longer shows up in status.

### [ ] `FramesDuringThePressMorphAllocateNothing`
- The button's steady-frame allocation test fails occasionally in a full run and passes alone. Assert that steady frames stop
  allocating rather than that one measurement is exactly zero, so the test says what it means.

## Gallery coverage

What each family's page demonstrates today, and what it still owes. An item's own row above is where the missing form
is built; this list is what to add to the Gallery once it exists.

| Page | Shown | Still owed |
|---|---|---|
| Foundations | colour roles, the type scale and the icon set | — |
| Buttons | five treatments, leading icons, disabled, toggle, XS–XL sizes, square shape, shaped toggles | — |
| Button groups | standard, standard with overflow, connected toggles, connected icon actions | — |
| Split buttons | menu, controlled trailing action, four treatments, disabled, five sizes | — |
| Icon buttons | standard/filled/tonal/outlined, toggle, XS–XL sizes, narrow/uniform/wide, square | — |
| FAB | small/standard/medium/large, primary/secondary/tertiary presets, extended sizes, collapse, shaped FABs | scroll-driven transform (not implemented) |
| FAB menu | expandable menu, controlled state | — |
| Menus | baseline dropdown, vibrant, checkable rows | group headings (waiting on the Fuju menu-label change) |
| Toolbars | docked standard/vibrant, floating horizontal/vertical, with-FAB, scroll collapse | — |
| Segmented | single choice, multiple choices | — |
| Choice controls (checkbox, radio, switch) | two-state, mixed, invalid, disabled, switch icons | — |
| Chips | assist, suggestion, filter, removable input, elevated three | — |
| Sliders | continuous, discrete, range, vertical, centered, XS–XL sizes, a caller's own geometry with two probes driving the handle's length and the track's thickness live, inset icon, value label, disabled (continuous with an icon, discrete, range and centred) | custom thumb and track painters (not implemented) |
| Text fields | filled, outlined with adornments, error, multiline, read-only, counter, label above, secure field, exposed dropdown | — |
| Search | `SearchBar`, `DockedSearchBar`, `DockedSearchBarWithGap`, `TopSearchBar`, a state-driven bar, contained and full-screen | — |
| Time picker | clock, input and scroll in 12/24 hour, dialog draft | — |
| Date picker | single and range, text input, docked, modal | range text input, full-screen dialog |
| Navigation bar | standard and short, labels-for-selection, responsive arrangements | — |
| Navigation rail | collapsed, animated, expanded, wide with a state, modal expanded | — |
| Navigation drawer | permanent, dismissible, modal | drag gestures |
| App bars | small, small centred, medium flexible with two titles, large flexible, search, row and column | — |
| Scaffold | app bar, content, bottom bar, FAB and a toggled snackbar laid out together | — |
| Tabs | primary fixed and scrollable secondary, icon and label | — |
| Dividers, badges, cards, lists | every form the factories produce, and swipe-to-dismiss rows | — |
| Surfaces | fill and paired content role, three shapes and a border, tonal levels 1/3/5, clickable, selectable, drawn as polygons | — |
| Shapes | the thirty-five polygons, morphing between pairs, shaped surfaces | — |
| Progress | determinate/indeterminate, linear/circular, wavy, a thickness the caller sets | — |
| Loading indicator | contained/uncontained, determinate/indeterminate | — |
| Tooltips | plain, rich with action | — |
| Snackbar | timed, action, dismiss | — |
| Dialogs | basic, full-screen | unsaved-changes guard |
| Sheets | standard bottom sheet, modal bottom sheet (with its drag handle), standard side sheet, modal side sheet, a shaped sheet | — |
| Carousel | snap, uncontained with parallax, multi-browse, centered hero, narrow viewport | mixed-aspect, full-screen |

## Decisions on record

These are deliberate and should not be "fixed" by a future item:

- **One factory entry, `MaterialUI`.** Controls are created only through `MaterialUI` (the skill's one static class,
  as `FluentUI` is Fluent's), grouped by family in `src/Fuju.Material/MaterialUI/`. A family's own type keeps its
  public constants, nested enums and metrics (`MaterialButton.TouchTargetSize`, `MaterialFab.ColorPreset`,
  `MaterialFullScreenSearch.Expansion`) but its factories are `internal`; the only public way to create a control is
  `MaterialUI`. Method names follow the reference's vocabulary rather than the old family-first names:
  `FilledButton`, `OutlinedTextField`, `NavigationRail`, `ModalBottomSheet`, `AttachBadge`.
- **The scroll wheel's slot is 40 dp**, not `ScrollFieldDefaults.ItemHeight`'s 52 dp: three 40 dp rows fill the
  reference's 120 dp `ScrollFieldHeight`, where 52 dp would show about two and a quarter rows. The field height is the
  reference's; the slot height is ours.
- **Two name collisions, resolved by the reference.** `MaterialButton.Toggle` is `MaterialUI.ButtonToggle` while
  `MaterialToggleButton.Create` is `MaterialUI.ToggleButton`, because Compose's `ToggleButton` is the latter;
  `MaterialSearchBar.Create` was the old name of `DockedSearchBarWithGap`, so it forwards to that one name.
- **Filter and Input chips use the Expressive shape morph** — `ChipShapes`' CornerMedium (12) unselected, CornerFull
  (16) selected and CornerSmall (8) pressed — where the plain `FilterChipTokens.ContainerShape` is CornerSmall (8). The
  package offers no `shapes:` parameter, so it takes the Expressive configuration the official variants show; Assist and
  Suggestion chips keep the reference's CornerSmall.
- **The chip input capsule hugs its content.** The body keeps a 48 px high target under the label and the remove action
  a 32 by 48 px target over its glyph; the two overlap only in the blank space after the label. The earlier 96 px floor
  came from two 48 px wide action cells, which left a visible gap between the label and the remove glyph that Material
  does not draw (recorded in `MaterialDesignReference.md`).
- **Text field label transition swaps text styles** instead of interpolating glyph metrics, because the core exposes no
  letter-spacing API.
- **Toggle button container colour crossfades** on `EffectsDefault` although `ToggleButton.kt` swaps it in one frame —
  a deliberate, documented deviation (`MaterialToggleButton` remarks).
- **Typography keeps size/line height/weight** without Compose letter spacing.
- **Per-component colour hooks** stay token/theme based except where a look struct exists
  (`MaterialToggleButtonLook`); adding `colors:`-style parameters is not on this list until a caller needs one.
- **Plain tooltips carry no shadow room.** `Tooltip.kt` gives a plain tooltip `shadowElevation = 0.dp`, so
  `MaterialPopupPresenter.ToolTipShadowMargin` is 0 rather than the core's 24. The core opens a pointer tooltip above an
  anchor that reaches 20 dp below the cursor; a 24 dp margin puts the popup's window four dp past the cursor, the
  pointer leaves the node for that window, and the tooltip closes and reopens every reshow delay — the flash a pointer
  leaves on a plain tooltip. The window now stops at the surface and the pointer stays over the node.

- **Menu entrance and exit are timed and scale about the centre.** `Menu.kt` springs the scale on `FastSpatial` and the
  alpha on `FastEffects`, about the anchor's corner. Fuju's `Enter`/`Exit` layers take a timed motion and scale about the
  node's centre, so every menu (core `.MenuFlyout` included, not only a `MaterialMenus` variant) uses the same
  0.8 → 1 scale and 0 → 1 alpha on 250 ms in and 167 ms out.
