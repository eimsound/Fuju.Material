# Material Design 3 official component reference audit

This tracked document is the working index for checking Fuju against the official Material Design 3 component site.
It complements [MaterialTokens.md](MaterialTokens.md), which records the pinned implementation source and token
values, and [MaterialVariantCoverage.md](MaterialVariantCoverage.md), which lists every form the pinned 1.5.0 source
offers against what Fuju renders. Read the official design guidance first; use pinned Compose Material3 1.5.0 as implementation evidence and
comparison, not as a replacement for the current official design. Record any desktop adaptation as a Fuju/platform
adaptation, with its measured effect; do not describe it as an official requirement.

## Audit protocol and status vocabulary

The official pages were inspected in the Tcode preview browser after JavaScript rendering. The directory below is from
the rendered `https://m3.material.io/components` page on 2026-12-03. An Overview URL is included only when it appeared
in that rendered directory. For Specs, Guidelines, and Accessibility, this index records a URL only after its tab was
read on the rendered component page; no URL pattern is inferred for unread pages.

For each family, record (1) Overview use and variants; (2) Specs geometry, color, type, states, and motion; (3)
Guidelines operation, placement, and responsive behavior; (4) Accessibility naming/role, keyboard and pointer input,
focus, semantics, and target size. Include the official section names and read date. Then separately record pinned
Compose files/tests, Fuju public API and Gallery mapping, and focused Fuju behavior/visual test evidence. A source or
test inspection is not a visual or interaction pass.

Status terms: **directory verified** = title/link observed on the rendered directory; **summary read** = the named
official tabs and sections were rendered and summarized below; **indexed only** = directory link observed, details
not yet reviewed; **not implemented** = no corresponding public Fuju factory found in the current inventory;
**not in Gallery** = public implementation exists but no Gallery registration was found; **Fuju test pending** = no
focused headless/UITest result has yet been recorded for that family. These are independent fields, not an overall
pass/fail label.

## Official directory snapshot and implementation cross-check

All 36 official entries below were observed in the rendered directory. “Official variant review” is intentionally
pending unless the component summary below names variants from a rendered official Overview. Fuju APIs/Gallery values
are an initial source inventory from `src/Fuju.Material/Material*.cs` public factories and
`samples/MaterialGallery/MaterialGallery.cs` catalog registrations, checked 2026-12-03; detailed behavior remains to
be audited. The `—` values mean no direct mapping found in that inventory, not a claim that no lower-level composition
can approximate the component.

| Official component and rendered Overview | Official primary variants | Fuju public family (source) | Gallery | Official tabs / Fuju review |
|---|---|---|---|---|
| Button groups — [Overview](https://m3.material.io/components/button-groups/overview) | Standard/connected; XS/S/M/L/XL; single/multi/required selection | `MaterialButtonGroup` | Button groups | [Four tabs summarized below](#button-groups--official-tabs-read-2026-12-03); explicit Standard overflow opt-in and 180px Gallery pointer/keyboard example verified |
| Buttons — [Overview](https://m3.material.io/components/buttons/overview) | Default/toggle; five color styles; XS/S/M/L/XL in Expressive; round/square | `MaterialButton` | Buttons | [Four tabs summarized below](#buttons--official-tabs-read-2026-12-03); included in focused headless run (60 aggregate passes across four families); visual compare pending |
| Extended FABs — [Overview](https://m3.material.io/components/extended-fab/overview) | Small/medium/large; collapse on scroll; 56/80/96dp | `MaterialUI.ExtendedFab` | Floating action buttons | [Four tabs summarized below](#extended-fabs--official-tabs-read-2026-12-03); in 46-test action run; only one Fuju size and no automatic collapse |
| FAB menu — [Overview](https://m3.material.io/components/fab-menu/overview) | 2–6 related actions; one menu size; three color sets | `MaterialFabMenu` | FAB menu | [Four tabs summarized below](#fab-menu--official-tabs-read-2026-12-03); short-window wheel/keyboard reachability verified at 180px and 240px |
| Floating action buttons (FABs) — [Overview](https://m3.material.io/components/floating-action-button/overview) | Small/medium/large; primary/secondary/tertiary colors; medium recommended | `MaterialFab` | Floating action buttons | [Four tabs summarized below](#floating-action-buttons--official-tabs-read-2026-12-03); 6 focused tests passed in 46-test action run |
| Icon buttons — [Overview](https://m3.material.io/components/icon-buttons/overview) | Default/toggle; filled/tonal/outlined/standard; XS/S/M/L/XL; round/square; narrow/default/wide | `MaterialIconButton` | Icon buttons | [Four tabs summarized below](#icon-buttons--official-tabs-read-2026-12-03); 8 focused tests passed in 46-test action run |
| Segmented buttons — [Overview](https://m3.material.io/components/segmented-buttons/overview) | Single/multi-select, 2–5; Expressive recommends connected Button groups instead | `MaterialSegmentedButton` | Segmented buttons | [Four tabs summarized below](#segmented-buttons--official-tabs-read-2026-12-03). Selection animates within a fixed segment width. |
| Split buttons — [Overview](https://m3.material.io/components/split-button) | Five sizes; four treatments; primary + independent trailing action | `MaterialSplitButton` | Split buttons | [Four tabs summarized below](#split-buttons--official-tabs-read-2026-12-03); 8 focused tests passed in 46-test action run; rendered directory path has no `/overview` suffix |
| Date pickers — [Overview](https://m3.material.io/components/date-pickers/overview) | Docked date picker; modal date picker; modal date input | `MaterialDatePicker`, `MaterialDatePickerDocked`, `MaterialDateRangePicker`, `MaterialDatePickerDialog` | Date picker | [Four tabs summarized below](#date-pickers--official-tabs-read-2026-12-03); picker Luna owns implementation validation |
| Time pickers — [Overview](https://m3.material.io/components/time-pickers/overview) | Inline, modal, scroll/dial/input; 12/24-hour; horizontal/vertical | `MaterialTimePicker`, `MaterialTimePickerDialog` | Time picker | [Four tabs summarized below](#time-pickers--official-tabs-read-2026-12-03). The dial, input and scroll forms share one state and pass the family's focused tests. |
| Loading indicator — [Overview](https://m3.material.io/components/loading-indicator/overview) | Uncontained/contained; Expressive component; determinate/indeterminate | `MaterialLoadingIndicator` | Loading indicators | [Four tabs summarized below](#loading-indicator--official-tabs-read-2026-12-03); 3/3 preview.8 targeted render/animation cases passed; full shape-match comparison pending |
| Progress indicators — [Overview](https://m3.material.io/components/progress-indicators/overview) | Linear/circular; determinate/indeterminate; Expressive adds variable thickness/wavy | `MaterialProgress` | Progress indicators | [Four tabs summarized below](#progress-indicators--official-tabs-read-2026-12-03); CircularWavy determinate/indeterminate and reduced-motion targeted cases passed; exact morph match pending |
| Navigation bar — [Overview](https://m3.material.io/components/navigation-bar/overview) | Baseline vertical; Expressive flexible with compact vertical / medium horizontal items | `MaterialNavigationBar` (`Create`, `CreateShort`) | Navigation bar | [Four tabs summarized below](#navigation-bar--official-tabs-read-2026-12-03); focused headless class run below; no fresh screenshot |
| Navigation drawer — [Overview](https://m3.material.io/components/navigation-drawer/overview) | Standard/permanent or dismissible; modal with scrim; Expressive recommends expanded rail instead | `MaterialNavigationDrawer` | Navigation drawer | [Four tabs summarized below](#navigation-drawer--official-tabs-read-2026-12-03). Fuju provides permanent, dismissible and modal variants. |
| Navigation rail — [Overview](https://m3.material.io/components/navigation-rail/overview) | Baseline; Expressive collapsed/expanded, standard/modal expanded | `MaterialNavigationRail` | Navigation rail | [Four tabs summarized below](#navigation-rail--official-tabs-read-2026-12-03). Gallery shows fixed, animated and modal expanded rails. |
| Bottom sheets — [Overview](https://m3.material.io/components/bottom-sheets/overview) | Standard/modal; drag-resizable, compact/medium use | `MaterialBottomSheet` (modal) | `BottomSheetPage` | Modal tested for constrained scroll, close, Escape, scrim, focus, drag and responsive width; Gallery shows long content and modal dismissal/reopen; no resize stops, exit animation or standard bottom variant |
| Side sheets — [Overview](https://m3.material.io/components/side-sheets/overview) | Standard/modal; right edge LTR, mirrored left in RTL; 400dp max | `MaterialSideSheet` (standard/modal) | `SideSheetsPage` | Component tests cover constrained scroll, close, focus, drag, RTL and standard layout; Gallery demonstrates standard close/reopen and modal open/Escape dismissal; background blocking was not separately probed |
| App bars — [Overview](https://m3.material.io/components/app-bars/overview) | Search; small; medium flexible; large flexible | `MaterialAppBar` | App bars | [Four tabs summarized below](#app-bars--official-tabs-read-2026-12-03); dual-title semantic/layout probe passed; alpha still unsampled |
| Badges — [Overview](https://m3.material.io/components/badges/overview) | Small dot / large count; anchored in navigation/icon | `MaterialBadge` | Badges | [Four tabs summarized below](#badges--official-tabs-read-2026-12-03); targeted reactive count, label, overhang and RTL test passed |
| Cards — [Overview](https://m3.material.io/components/cards/overview) | Elevated/filled/outlined; content-defined size; interactive or passive | `MaterialCard` | Cards | [Four tabs summarized below](#cards--official-tabs-read-2026-12-03); four focused treatment/activation/disabled cases passed |
| Carousel — [Overview](https://m3.material.io/components/carousel/overview) | Horizontal snap, free-scroll Uncontained, focal/compact MultiBrowse and centered Hero approximation | `MaterialUI.HorizontalCarousel`, `HorizontalUncontained`, `HorizontalMultiBrowse`, `HorizontalHero` | `CarouselPage` (Horizontal only) | 14 direct MTP tests cover snap/free scroll, keyboard reveal, RTL, focal centers and interpolation, preview overlap, reduced motion, resize, zero-preview narrow fallback and single-item terminal bounds; Hero is a focused pinned-keyline approximation, not the full Compose strategy set; no Gallery Hero or mouse dragging |
| Checkbox — [Overview](https://m3.material.io/components/checkbox/overview) | Two-state/multiple selection; parent supports indeterminate/error | `MaterialCheckbox` | Checkboxes | [Four tabs summarized below](#checkboxes--official-tabs-read-2026-12-03); two focused tests passed for mixed state, 48px row and disabled activation |
| Chips — [Overview](https://m3.material.io/components/chips/overview) | Assist/filter/input/suggestion | `MaterialChip` | Chips | [Four tabs summarized below](#chips--official-tabs-read-2026-12-03); Input Remove/body each 48×48; 32px shell/18px glyph; isolated-snapshot tests 13/13 |
| Dialogs — [Overview](https://m3.material.io/components/dialogs/overview) | Basic/full-screen; single blocking task; high-priority action | `MaterialUI.Dialog` / `ShowFullScreen` | Dialogs | [Four tabs summarized below](#dialogs--official-tabs-read-2026-12-03). The two variants support entry, exit and reduced motion. |
| Divider — [Overview](https://m3.material.io/components/divider/overview) | Full-width/inset horizontal; vertical arrangement | `MaterialDivider` | Dividers | [Four tabs summarized below](#dividers--official-tabs-read-2026-12-03); 1px inset/quads passed in Light/Dark/High Contrast |
| Lists — [Overview](https://m3.material.io/components/lists/overview) | Baseline/Expressive; standard/segmented; single/multi action/select | `MaterialListItem` | Lists | [Four tabs summarized below](#lists--official-tabs-read-2026-12-03); focused row-height, selection, narrow-wrap, hover/ripple tests passed; 48px target unmeasured |
| Menus — [Overview](https://m3.material.io/components/menus/overview) | Baseline dropdown and single-level Expressive standard/vibrant | `MaterialMenus.Attach`, `Toggle`, `Radio` | Menus (`MenusPage.cs`, baseline) | Targeted tests cover popup colors, checked/radio state, keyboard focus and enter motion; group headers and exit motion pending |
| Radio button — [Overview](https://m3.material.io/components/radio-button/overview) | Single-choice group, labeled options; ≤5 before considering menu | `MaterialRadioButton` | Radio buttons | [Four tabs summarized below](#radio-buttons--official-tabs-read-2026-12-03); preview.8 focused group/role/checked/arrow case passed 1/1 |
| Search — [Overview](https://m3.material.io/components/search/overview) | Search bar/view; contained (Expressive) or divided (Baseline); docked/full-screen | `MaterialSearchBar` | Search bar | [Four tabs summarized below](#search--official-tabs-read-2026-12-03); public-path probe reproduces consumed first clear press; no owner-target opt-in |
| Sliders — [Overview](https://m3.material.io/components/sliders/overview) | Standard/centered/range; XS–XL; horizontal/vertical; stops/value label | `MaterialSlider` (single/range/vertical factories) | Sliders | [Four tabs summarized below](#sliders--official-tabs-read-2026-12-03); preview.8 discrete interaction and RTL dual-thumb drag cases passed 2/2 |
| Snackbar — [Overview](https://m3.material.io/components/snackbar/overview) | Temporary/dismissive or persistent/non-dismissive; optional single action | `MaterialSnackbar` / `MaterialSnackbarHost` | Snackbar | [Four tabs summarized below](#snackbars--official-tabs-read-2026-12-03); preview.8 queue, timeout, action, dismissal and unmount cases passed 3/3 |
| Switch — [Overview](https://m3.material.io/components/switch/overview) | Standalone on/off; optional selected/unselected thumb icon | `MaterialSwitch` | Switches | [Four tabs summarized below](#switches--official-tabs-read-2026-12-03); preview.8 target/RTL/Space cases passed 2/2; Enter intentionally did not toggle |
| Tabs — [Overview](https://m3.material.io/components/tabs/overview) | Primary/secondary; fixed/scrollable container configuration | `MaterialTabRow` | Tabs | [Four tabs summarized below](#tabs--official-tabs-read-2026-12-03); pointer/arrow/RTL/scroll tests included below; no fresh screenshot |
| Text fields — [Overview](https://m3.material.io/components/text-fields/overview) | Filled/outlined; single-line, multiline/text-area configurations | `MaterialTextField` | Text fields | [Four tabs summarized below](#text-fields--official-tabs-read-2026-12-03); focused pixel/keyboard/narrow/RTL tests included below |
| Toolbars — [Overview](https://m3.material.io/components/toolbars/overview) | Docked/floating; horizontal/vertical; standard/vibrant; with FAB | `MaterialDockedToolbar`, `MaterialFloatingToolbar` | Floating toolbar (Gallery extension); docked API has no Gallery entry | [Four tabs summarized below](#toolbars--official-tabs-read-2026-12-03); Docked standalone source and targeted tests in `MaterialDockedToolbar.cs` / `MaterialDockedToolbarTests.cs` |
| Tooltips — [Overview](https://m3.material.io/components/tooltips/overview) | Plain label or rich contextual content/action | — | — | [Four tabs summarized below](#tooltips--official-tabs-read-2026-12-03); no Fuju family/Gallery mapping |

### Fuju extensions with no separate entry in the official directory

| Fuju family | Source / Gallery evidence | Status |
|---|---|---|
| Date range picker | `MaterialDateRangePicker`; demonstrated under Date picker | Official date-picker variant alignment pending; picker Luna owns validation |
| Floating toolbar | `MaterialFloatingToolbar`; its own Gallery entry | Treat as a Fuju extension until official Toolbars Overview confirms the relationship |
| Material shapes, color scheme, typography, elevation, motion, ripple/state layer/focus indicator | Public theme/token/helper APIs; used by components, no standalone Gallery component page | Support APIs, not catalog components |

## Reviewed component summaries

As of this batch, all 36 of the 36 directory entries have a four-tab summary: the accepted first six, six
navigation/tab/search/text-field families, eight action families, Time pickers, Sliders, Snackbars, Switches,
Carousels, Bottom sheets, Side sheets, Dialogs, Menus, Tooltips, Badges, Cards, Dividers, Lists, and Radio buttons.
All directory entries now have a four-tab written summary; implementation tests and variant coverage remain
individually bounded by each family row.

### Sliders — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/sliders/overview),
[Specs](https://m3.material.io/components/sliders/specs),
[Guidelines](https://m3.material.io/components/sliders/guidelines),
[Accessibility](https://m3.material.io/components/sliders/accessibility). All four tabs rendered in Tcode preview.
Sections read: Overview `Resources & availability`, `What’s new`; Specs `Variants`, `Configurations`, `Tokens & specs`,
`Anatomy`, `Selection & activation`, `States`, `Measurements`; Guidelines `Usage`, `Anatomy`, `Adaptive design`,
`Behavior`; Accessibility `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`,
`Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Standard, centered, and range sliders; horizontal or vertical; five Expressive sizes XS–XL; optional inset icon, stops, and value indicator. The rendered Overview distinguishes Baseline and Expressive availability; centered is marked web-only in the standard matrix. Sliders update values immediately. |
| Specs / geometry, color, type, states, motion | Expressive track heights XS/S/M/L/XL are 16/24/40/56/96dp; handle heights 44/44/52/68/108dp, 4dp wide, with track corner radii 8/8/12/16/28dp. The page specifies primary/on-primary and secondary-container/on-secondary-container roles, plus inverse-surface value label; enabled, disabled, hover, focus and pressed states. Focus/press narrows the handle and interaction may expose the value label; no complete duration/curve was stated in the rendered sections. |
| Guidelines / operation and adaptation | Standard starts at the minimum, centered emphasizes zero, and range adjusts two endpoints. Avoid vertical range sliders due to higher cognitive load. Stops snap to values; drag or tap the track to change it. On keyboard: Tab focuses the handle; arrows step one value/stop; Space+arrows change by a larger increment; Home/End reach endpoints. Use inset icons only for Standard M/L/XL, and choose XL for prominent hero controls. |
| Accessibility | Name the slider consistently with adjacent text and expose role Slider. Initial focus goes to the handle. Keyboard: arrows move by one step; Space+arrows change by the larger interval; Home/End select the range endpoints. The inactive end needs 3:1 contrast against its background. The rendered guidance calls for a 48×48 CSS px touch target; pointer and touch users can drag or jump to a track position. |
| Pinned Compose / Fuju mapping | Pinned `Slider.kt:202–250,448–475,621–675,2026–2050` provides standard/vertical/range APIs and `CenteredTrack`; the latter passes `isCentered=true` to shared `TrackImpl`. `SliderTokens.kt:23–50,85–114,128–165` has 16dp track, 4×44dp handle, 4dp stops, primary active and secondary-container inactive track, with pressed/focus width 2dp. Fuju `MaterialSlider.cs` exposes horizontal, centered, vertical, and range factories. `Centered` shares the single-slider input, keyboard, drag, and semantics path, with a centered-only track drawing mode. Palette maps active to Primary and inactive to SecondaryContainer (`MaterialSliderTokens.cs:8–19`). Insets/icons, per-size family, and value-label API remain absent. Gallery registration is `MaterialGallery.cs` under `sliders`; no Gallery registration was added. |
| Fuju evidence / status | `MaterialSliderTests` direct MTP run on the independent preview.8 artifacts passed 27/27, including centered positive/negative pixels, RTL discrete midpoint/ticks, shared keyboard and drag behavior, reduced motion, and existing standard/range/vertical regressions. Build: 0 warnings/errors; `git diff --check` passed. This is focused implementation evidence, not the full official visual matrix. |

### Snackbars — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/snackbar/overview),
[Specs](https://m3.material.io/components/snackbar/specs),
[Guidelines](https://m3.material.io/components/snackbar/guidelines),
[Accessibility](https://m3.material.io/components/snackbar/accessibility). All four rendered and read in Tcode preview.
Sections read: Overview `Availability & resources`, `Differences from M2`; Specs `Tokens and specs`, `Color`,
`Measurements`, `Configurations`; Guidelines `Usage`, `Anatomy`, `Placement`, `Responsive layout`, `Behavior`;
Accessibility `Use cases`, `Interaction & style`, `Focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Snackbar gives a brief process update near the bottom, without interrupting the current task. It may dismiss automatically or remain until action; web implementation is marked unavailable in the page’s resource table. M2 comparison notes new dynamic-color mappings and clarified temporary versus persistent behavior. |
| Specs / geometry, color, type, states, motion | Anatomy: container, supporting text, optional action and optional close affordance. Colors use inverse-surface, inverse-on-surface and inverse-primary roles. The Specs page shows single-line, single-line-with-action, two-line, two-line-with-action and long-action configurations, plus measurements; diagram-only values were not transcribed. |
| Guidelines / placement and adaptation | Show one at a time, toward the bottom, in front of main content; move it above a FAB or docked toolbar and avoid covering navigation or currently focused controls. Compact height expands 48→64dp for one/two lines. Medium/expanded layouts grow horizontally; aim for 40–60 character line length and one line with optional action. No-action messages may auto-dismiss after 4–10 seconds; actionable messages stay until acted on/dismissed. Never stack; don’t animate other controls with it. Use short plain text and at most one text action. |
| Accessibility | Announce once with a polite live region; do not steal or trap focus. Actionable snackbar remains until action/dismissal. Web requires inline feedback for auto-dismiss or a persistent actionable message. Tab moves among actions; Escape dismisses when focused. Focus should return to the trigger or a logical next target; web guidance recommends a documented shortcut to reach actionable snackbars. Avoid covering focused controls. |
| Pinned Compose / Fuju mapping | Pinned `Snackbar.kt:101–152` supports optional action/dismiss action and multiline action; `SnackbarHost.kt` contains host queue, durations and transition; `SnackbarTokens.kt` is the role/measurement source. Fuju `MaterialSnackbar.cs:12–58,86–159,185–246` exposes a queueing host, optional action/close, duration, action-on-new-line, and exit/enter transition. Gallery `MaterialGallery.cs:61`. Source inspection shows Fuju can accept a finite duration even with an action; caller must leave duration unset for persistence, unlike official recommendation. Host placement/avoid-focused-target adaptation belongs to caller; no scaffold-aware placement factory is present. |
| Fuju evidence / status | Preview.8 `FiniteTimeoutAdvancesQueuedRequestsAndCompletesEachOnce`, `ActionIsKeyboardOperableAndIndefiniteUntilActivated`, and `DismissButtonAndUnmountSettleRequestsAndCancelTimeout` passed 3/3. This covers timed queue, indefinite action flow, keyboard activation, dismissal and unmount cancellation. Live-region announcement and animation frames were not tested; no screenshot or screen-reader session. |

### Switches — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/switch/overview),
[Specs](https://m3.material.io/components/switch/specs),
[Guidelines](https://m3.material.io/components/switch/guidelines),
[Accessibility](https://m3.material.io/components/switch/accessibility). All four tabs rendered and read in Tcode preview.
Sections read: Overview `Availability & resources`, `Differences from M2`; Specs `Tokens & specs`, `Color`, `States`,
`Measurements`, `Configurations`; Guidelines `Usage`, `Anatomy`, `Placement`, `Behavior`; Accessibility `Use cases`,
`Interaction & style`, `Initial focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Switch toggles a standalone setting immediately on/off. Optional handle icon indicates selected state; M3 makes track wider/taller and updates dynamic-color/non-text contrast roles from M2. Use a switch for independently controlled list settings, not one-of-many or save-batch selections. |
| Specs / geometry, color, type, states, motion | 52×32dp full-round track with 2dp outline; handle 16×16 unselected, 24×24 selected, 28×28 pressed; optional selected/unselected icon 16dp; 40dp state layer; 48dp target. Selected roles Primary/OnPrimary; unselected track SurfaceContainerHighest/Outline; label OnSurface. Hover/focus/pressed/disabled token states. Handle grows on activation and slides; no exact duration/curve was transcribed. |
| Guidelines / operation and placement | Use for one immediate binary preference. Pair with an inline short label describing the effect when on; stack in settings screens. Handle may show clear binary icons such as check/X, not ambiguous symbols. For opposing choices use connected button group; for multiple choices requiring save use checkboxes; never substitute a switch for an action button. |
| Accessibility | Role and accessible name should derive from adjacent label; add descriptive text when the visible label is ambiguous. Tab focuses the handle; Space or Enter toggles. Pointer/touch hover/tap/drag feedback grows handle. Do not reduce density by default: keep target ≥48×48 CSS px. |
| Pinned Compose / Fuju mapping | Pinned `Switch.kt:92–114,136–177,181–205` exposes nullable change callback, optional thumb content, minimum interactive size, Switch role, inset focus ring and `FastSpatial` thumb motion. `SwitchTokens.kt:23–47,56–123,125–148` confirms track 52×32, 2dp outline, handle 16/24/28, 40dp state layer, 48dp target and 16dp icon. Fuju `MaterialSwitch.cs:13–35,46–88,148–173,201–240` exposes `Create` and `WithIcon`, reactive checkable semantics, 48px target, 52×32 track and selected check icon; styles `MaterialSwitchStyles.cs:12–36`. Gallery: `MaterialGallery.cs:46`, `SwitchPage` in `Pages.cs`. |
| Fuju evidence / status | Preview.8 `SwitchTogglesAndMirrorsItsThumbInRtl` and `SpaceTogglesSwitchAndEnterDoesNot` passed 2/2: 48px-high target row, RTL thumb movement, role/name and accessibility click, Space toggles, Enter does not. This differs from the website's Space-or-Enter keyboard line; investigate platform-specific expected behavior before treating it as a defect. Not tested: 48×48 world rect, disabled/icon pixel matrix, accessible-name announcement, or reduced-motion in this run. |

### Carousels — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/carousel/overview),
[Specs](https://m3.material.io/components/carousel/specs),
[Guidelines](https://m3.material.io/components/carousel/guidelines),
[Accessibility](https://m3.material.io/components/carousel/accessibility). All tabs were rendered in Tcode preview;
Guidelines needed a retry after one content-fetch error. Sections read: Overview `Availability & resources`, `Updates`,
`Differences from M2`, `Research`; Specs `Tokens & specs`, `Color`, `States`, `Carousel item dynamic widths`, each layout
and its measurements; Guidelines `Usage`, `Anatomy`, `Adaptive design`, `Behavior`; Accessibility `Use cases`,
`Requirements on scrolling pages`, `Interaction & style`, `Keyboard navigation`, `Labeling elements`, `Reduced motion`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Six layouts: multi-browse, uncontained, uncontained multi-aspect ratio, hero, center-aligned hero, and full-screen; start or center aligned. Items may mix media and brief labels. Scrolling resizes items with parallax; layouts can snap. The site marks it new to M3 and notes November 2025 added uncontained multi-aspect ratio. |
| Specs / geometry, color, type, states, motion | Container/surface roles and enabled/hover/focus/pressed/disabled states. Small dynamic item width 40–56dp; multi-browse, uncontained, hero and centered hero use 16dp side/leading padding, 8dp vertical padding and 8dp gaps, 28dp item corners. Full-screen is edge-to-edge with 0dp outer padding and 16dp item gap. Large item max width is customizable; medium width adapts. Dynamic size/parallax is part of scroll behavior; exact timing not stated. |
| Guidelines / placement and adaptation | Use default free scroll for uncontained; snap for multi-browse, hero and full-screen. Items remain fully visible except uncontained; maintain recognizable large media and concise text. Compact shows up to three items; larger breakpoints add/resize items. Full-screen is immersive vertical media and portrait-only in compact/medium. On vertically scrolling pages provide a Show all route, or a header-aligned arrow for a carousel with header; avoid controls inside/over the carousel. |
| Accessibility | Container has Container role/label; item names announce current index and total. Tab initially enters first item; Tab/arrows navigate; Space/Enter activate; up/down can exit. Provide all-items vertical route on scrolling pages. Reduced motion removes parallax and item expansion and should avoid edge clipping. Touch/cursor activation has shape/ripple feedback. |
| Fuju first implementation / source / status | `Horizontal` is the equal-width snap baseline. `HorizontalUncontained` preserves free offsets and uses keyboard bring-into-view only for clipped targets. `HorizontalMultiBrowse` and `HorizontalHero` share one strip with focal/compact interpolation; Hero centers each snapped focal card, reserves symmetric edge space, reanchors the focused item after resize, and falls back to focal-width stride when previews collapse. Pinned source: `androidx/compose/material3/carousel/Carousel.kt` and `KeylineList.kt`. |
| Fuju evidence / limits | Main checkout direct DLL MTP passed all 14 `MaterialCarouselTests`; build had 0 warnings/errors. Hero tests cover LTR/RTL first/second/last center anchors, non-overlapping previews and motion frame interpolation, reduced-motion anchor, resize reanchoring, 30px preview-collapse fallback, and no single-item phantom scroll. Hero remains a focused pinned-keyline approximation; the full Compose keyline strategy family, native mouse dragging, and Gallery Hero are not implemented. The uncontained and mixed-aspect forms apply the reference parallax effect; the pinned effect is scroll-driven, so it has no reduced-motion branch. Full screen follows the official spec because the pinned source has no such form. |

### Bottom sheets — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/bottom-sheets/overview),
[Specs](https://m3.material.io/components/bottom-sheets/specs),
[Guidelines](https://m3.material.io/components/bottom-sheets/guidelines),
[Accessibility](https://m3.material.io/components/bottom-sheets/accessibility). All four rendered and read in Tcode preview;
Specs/Guidelines/Accessibility were retried after blank body responses. Sections read: Overview `Availability & resources`,
`Differences from M2`; Specs `Tokens and specs`, `Color`, `Measurements`; Guidelines `Usage`, `Anatomy`, `Standard bottom
sheets`, `Modal bottom sheets`, `Responsive layout`, `Behavior`; Accessibility `Use cases`, `Interaction & style`,
`Keyboard navigation`, `Labeling`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Standard and modal sheets hold secondary content; standard coexists with the main UI while modal blocks it. Primarily compact/medium; M3 adds dynamic roles, 28dp top corners, max width 640dp, and optional 48dp drag-handle hit target. |
| Specs / geometry, color, type, states, motion | Both share container specs; modal adds scrim. Surface-container-low sheet, OnSurfaceVariant handle, scrim role. Full width up to 640dp; above that, 56dp top and side margins; variable height. Handle centered, 22dp vertical padding; baseline top margin 72dp. Color role values differ for modal scrim according to platform/system. |
| Guidelines / placement and adaptation | Standard keeps simultaneous interaction available and can have preview/full-screen stops. Modal is a mobile-only blocking surface; initial top position ≤50% screen height, may expand full-screen and scroll internally. Dismiss via action, scrim, swipe down, or close affordance; full-screen modal should expose close. Large windows use max-width; desktop can substitute a side sheet. Drag handle/single-pointer alternative cycles stops; content scrolls when taller than visible area. Predictive back is documented on Android. |
| Accessibility | Resizing must have non-touch alternative. Reserve top 48dp for resize hit area when supported. Focusable drag handle is Button role; Tab focuses, Space/Enter cycles available heights. Any drag-only action needs a single-pointer alternative. Label only the handle. |
| Fuju / pinned implementation mapping | `MaterialUI.ModalBottomSheet` provides the modal variant using public overlay/focus/drag APIs. The implementation has no resize stops, modal exit animation, standard bottom sheet or Gallery entry. |
| Fuju evidence / status | `MaterialSheetsTests` passed 15/15 in the focused run and the full Material test assembly passed 349/349. Standard Bottom supports controlled peek/expanded stops, animated height, named focusable handle with Space/Enter/arrows/click/drag, a usable main region, constrained widths and reduced-motion snap. Modal Bottom and Side animate scrim alpha and size-relative position, retain modal input/focus ownership during exit, and remove/detach/restore focus/call back only at exit completion; Dispose/reduced motion finish synchronously and `Reopen` reverses an in-flight exit. LTR/RTL Side intermediate frames and in-exit panel action/background blocking are tested. Predictive back and Gallery registration remain uncovered. |

### Side sheets — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/side-sheets/overview),
[Specs](https://m3.material.io/components/side-sheets/specs),
[Guidelines](https://m3.material.io/components/side-sheets/guidelines),
[Accessibility](https://m3.material.io/components/side-sheets/accessibility). All four tabs rendered and read in Tcode
preview. Sections read: Overview `Availability & resources`, `Differences from M2`; Specs `Tokens & specs`, `Standard side
sheet`, `Modal side sheet`; Guidelines `Usage`, `Anatomy`, `Adaptive design`, `Behavior`, `Standard side sheet`, `Modal
side sheet`; Accessibility `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`, `Labeling`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Standard side sheet remains alongside primary content; modal blocks it. Can navigate to another region and expose back action. RTL places sheet on the left. M3 notes dynamic colors and modal 16dp corners. |
| Specs / geometry, color, type, states, motion | Standard roles use Surface/OnSurfaceVariant/OutlineVariant; modal uses SurfaceContainerLow plus OnSurfaceVariant and scrim. Both have 24dp horizontal padding, 12dp top-element gap, optional bottom actions 72dp tall with 16dp top/24dp bottom padding; max width 400dp and 16dp detached margin. Modal may reduce leading padding to 16dp with leading icon. Diagram shows states; values on this pass were not transcribed. |
| Guidelines / placement and adaptation | Standard is for medium/expanded desktop/tablet contextual information and can coexist with content; modal suits compact and must be dismissed to interact behind. Edge-aligned, usually right LTR, optional 16dp inset; internal vertical scroll only. Body region should shrink to accommodate standard sheet; larger size may resize; mirror all placement/content in RTL. Predictive-back behavior is documented for Android. |
| Accessibility | Always provide a close affordance. Tab focuses enabled icon actions; Space/Enter activate. Side sheet role is Dialog. Include back affordance where navigation inside the sheet changes regions; maintain action names and focus indication. |
| Fuju / pinned implementation mapping | `MaterialUI.SideSheet` and `.ShowModal` use public layout, overlay, focus and drag APIs. Standard has named nonmodal Dialog semantics and caller close action. No Gallery entry. |
| Fuju evidence / status | Modal Side is implemented with size-relative LTR/RTL slide transitions and animated scrim alpha; intermediate entry/exit geometry is measured in both directions. During exit the panel remains interactive inside the still-modal overlay; a panel action does not dismiss twice or activate the background, and focus remains out of the background until exit completion. Close callback, content detachment and focus restoration occur at the exit terminal frame. Coverage is included in `MaterialSheetsTests` (15/15 focused; full Material suite 349/349). Standard Side geometry/close, modal RTL placement, drag, scroll, focus, and reduced-motion legacy behavior are covered. Predictive back and Gallery registration remain uncovered. |

### Dialogs — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/dialogs/overview),
[Specs](https://m3.material.io/components/dialogs/specs),
[Guidelines](https://m3.material.io/components/dialogs/guidelines),
[Accessibility](https://m3.material.io/components/dialogs/accessibility). All four rendered and read in Tcode preview.
Sections read: Overview `Availability & resources`, `Differences from M2`; Specs `Tokens & specs`, `Basic dialogs`,
`Full-screen dialogs`; Guidelines `Usage`, `Anatomy`, `Basic dialog`, `Full-screen dialog`, `Adaptive design`,
`Behavior`; Accessibility `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`,
`Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Basic and full-screen dialogs interrupt the flow and should require a single high-priority task; common for dangerous confirmation. May include task-relevant information. M3 updates dynamic colors, larger radius/padding/headline, and allows custom basic-dialog position. |
| Specs / geometry, color, type, states, motion | Basic: SurfaceContainerHigh, optional Secondary icon, OnSurface headline, OnSurfaceVariant support, Primary action, scrim; radius 28dp, width 280–560dp, dynamic height, 24dp perimeter, 8dp button gap, 16dp title/body and icon/title gap, 24dp body/action gap, 1dp divider, 24dp icon. Full-screen: flat corners, max width 560dp, 56dp header and action bar, 24dp padding, 8dp element gaps. |
| Guidelines / placement and adaptation | Use only for blocking/high-priority prompts; low/medium feedback is Snackbar. Maximum two actions, trailing-confirm action closest to edge, mirrored in RTL; confirming action clear and enabled as appropriate. Full-screen suits multi-step/input flows on compact screens; close/dismiss with unsaved changes asks a basic discard confirmation. Larger breakpoints use centered or margin-safe custom-positioned basic dialog; full-screen may become basic. Keep title/action areas pinned when content scrolls; field errors inline. Dialog enter/exit motion exists but no timing captured. |
| Accessibility | Dialog receives focus on first interactive element; Tab/Shift+Tab cycle, Space/Enter activate, Escape closes. Accessible label usually title; web basic variant uses AlertDialog role. Must remain modal and unoccluded, preserve all content access/scroll, and keep concise headline at enlarged text. |
| Fuju / pinned implementation mapping | Public APIs: `MaterialUI.Dialog` / `ShowFullScreen` and shared `MaterialDialogSession`; Gallery: `dialogs`. Pinned comparison: `AlertDialog.kt` and `tokens/DialogTokens.kt`. Full-screen adapts the 560dp max to the centered content column while its shell fills the viewport. |
| Fuju evidence / status | Basic fades and scales from 96% while full-screen slides up with a fade. Both fade the scrim and retain modal input until exit completes. These are desktop motions driven by `MaterialMotion.SpatialDefault`. Reduced motion applies the final state immediately. Six focused tests cover shell and scroll geometry, Tab wrapping, painted intermediate frames, pointer blocking, Escape, focus return, reversal on the same overlay and synchronous disposal. The existing `DialogsPage.cs` examples use both variants. Dark-theme pixels, RTL motion and official screenshot parity remain unverified. |

### Menus — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/menus/overview),
[Specs](https://m3.material.io/components/menus/specs),
[Guidelines](https://m3.material.io/components/menus/guidelines),
[Accessibility](https://m3.material.io/components/menus/accessibility). All four rendered and read in Tcode preview.
Sections read: Overview `Availability & resources`, `M3 Expressive update`, `Differences from M2`; Specs `Variants`,
`Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`, `Menu (baseline)`; Guidelines `Usage`,
`Anatomy`, `Flexibility & slots`, `Placement`, `Adaptive design`, `Behavior`, `Focus`, `Density`; Accessibility `Use cases`,
`Interaction & style`, `Flexibility & slots`, `Focus`, `Keyboard navigation`, `Interactability`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Temporary choices/actions; use toolbar for always-visible actions. May open from buttons, split buttons, fields, or secondary-click context. November 2025 Expressive update adds vertical menu, grouped layouts, selection states, standard/vibrant styling and refined submenu motion. Baseline remains supported; Expressive vertical recommended for new design. |
| Specs / geometry, color, type, states, motion | Baseline menu is 112–280dp wide, 4dp corners, 48dp rows, 12dp horizontal padding, 24dp icons, 8dp divider spacing/1dp divider. Baseline roles use surface-based colors. Expressive vertical menu supports Standard (surface) and Vibrant (tertiary) roles, standard/grouped configurations, optional label/supporting text/gaps/dividers, and shape morph for active submenu. Exact vertical token measurements were not available in rendered text. |
| Guidelines / placement and adaptation | Position to avoid clipping by shifting left/right/up; submenus adjacent and non-overlapping. Compact may replace menu with bottom sheet; larger windows support contextual menus/submenus. Context menu opens on right-click/two-finger click. Scrollable menus use dividers, not gaps. Slots must preserve item padding and one action per row; avoid nested direct controls. Menus enter/exit with trigger relationship; dense desktop may open instantly. Selection can stay open for multi-select; desktop density is web-only. |
| Accessibility | Initially focus first item; Tab/Up/Down navigate; Space/Enter opens/selects; left/right opens/closes submenu; letters type-ahead; Escape/outside/system back exits. Disabled rows may receive focus but not activate; dividers/gaps not focusable. Use item text as accessible label and mark redundant icons decorative. Selection needs shape/color cues with 3:1 contrast; custom slots need ≥48×48dp target and a single action per item. |
| Pinned Compose / Fuju mapping | Pinned generic `Menu.kt` and `MenuDefaults.kt` provide baseline dropdown and Expressive vertical standard/vibrant/group APIs; official Guidelines explicitly note Compose currently lacks submenus. Fuju `MaterialMenus.Attach(anchor, Func<MenuEntry[]>)` delegates to public core `MenuFlyout` and existing `MaterialMenuPresenter`; independent of FAB/SplitButton. `MaterialFabMenu.cs` remains the separate FAB action-menu surface. |
| Fuju evidence / status | Default `Attach` retains the core flyout; its opt-in variant overload styles the actual popup using the installed Material presenter. Direct MTP `MaterialMenusTests` passed 7/7, including captured Standard/Vibrant backgrounds without changing the anchor, native toggle/radio selection and reopening, keyboard dismissal and focus return, and actual enter-animation intermediate frame and reduced-motion first frame. Native dismissal remains immediate. A 220×160 top-anchored RTL placement fits. Near-bottom simulated popup host extents may still exceed the window (reported `(144,189,96,232)` in a 240px host); `Click(node)` alone does not establish visible pointer reachability. Grouped surfaces and headings, Expressive submenu motion, exit animation, and bottom-sheet adaptation are not implemented. |

### Tooltips — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/tooltips/overview),
[Specs](https://m3.material.io/components/tooltips/specs),
[Guidelines](https://m3.material.io/components/tooltips/guidelines),
[Accessibility](https://m3.material.io/components/tooltips/accessibility). All four tabs rendered and read in Tcode preview;
Specs was retried once after the page body initially returned only the navigation shell. Sections read: Overview `Availability
& resources`, `Differences from M2`; Specs `Tokens & specs`, `Plain tooltip`, `Rich tooltip`; Guidelines `Usage`, `Anatomy`,
`Placement`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Focus order`, `Keyboard navigation`,
`Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Plain tooltip briefly names an icon-only action; rich tooltip adds context and may include title/link/buttons. M3 uses updated dynamic colors and a rounder rich shape. |
| Specs / geometry, color, type, states, motion | Plain: 24dp height, 8dp padding, InverseSurface / InverseOnSurface. Rich: SurfaceContainer / OnSurfaceVariant / Primary roles; 12dp top, 8dp bottom, 16dp horizontal padding; optional one-line subhead/body and up to two buttons. Exact rich width/radius not available in the rendered text. |
| Guidelines / placement and adaptation | Plain normally 4dp above a visual target or 8dp above text baseline; below app-bar controls. Rich defaults bottom-right and repositions in 8dp increments to stay on-screen without obscuring its trigger; desktop may center below target. Hover or long-press shows transient; rich may persist after click or on new-feature page-load. New tooltip replaces old; transient closes 1.5s after leaving. Avoid duplicating visible labels or hiding critical info. |
| Accessibility | Tooltip can appear on hover/focus; rich may be explicitly selected. Keep it visible long enough, do not block other content or trap focus; Tab reaches optional button, Space/Enter activate. Use Tooltip role and label nested controls by their own rules. Plain tooltip supplements an accessible control name and should not be the only source of critical meaning. |
| Pinned Compose / Fuju mapping | Pinned `Tooltip.kt`, `internal/BasicTooltip.kt`, and `PlainTooltipTokens.kt` / `RichTooltipTokens.kt` implement plain/rich variants and token geometry. No Fuju `MaterialTooltip` public API or Gallery entry found in this inventory; icon-button tooltip guidance is not a tooltip implementation. |
| Fuju evidence / status | Plain presenter/style implemented; preview.8 direct MTP Rich + Plain tooltip tests pass 9/9. Rich has caller-controlled requested/mounted state, hover delay and anchor-gap-to-popup grace, native outside light-dismiss, explicit keyboard/action close, focus-aware restoration, and animated opacity/scale with reduced-motion behavior. Entry/exit opacity and scale are sampled at intermediate frames; narrow RTL placement is constrained to owner WindowHost work area (112px test viewport bounds fit). No Gallery entry. |

### Badges — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/badges/overview),
[Specs](https://m3.material.io/components/badges/specs),
[Guidelines](https://m3.material.io/components/badges/guidelines),
[Accessibility](https://m3.material.io/components/badges/accessibility). All four JS-rendered tabs were read in Tcode
preview. Sections: Overview `Availability & resources`, `Differences from M2`; Specs `Tokens & specs`, `Color`,
`Measurements`, `Configuration`; Guidelines `Usage`, `Anatomy`, `Container`, `Placement`; Accessibility `Use cases`,
`Interaction & style`, `Visual indicators`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Badges report notifications, counts, or status on navigation and icons. Small dot and large text/count. Anchor inside the icon bounds at top-trailing. Content max four characters including `+`; default color mapping. |
| Specs / geometry and roles | Small dot 6dp with 3dp corner; large single digit 16dp high with 8dp corner; max-count four-character pill 16×34dp; label padding 4dp. Offset from icon: dot 6×6dp, large 14×12dp. Error / on-error role pairing; baseline appearance measured from the rendered table. |
| Guidelines / placement | Common anchors: nav bar, rail, app bar, tabs. Hide unread badge after destination selection. Position is fixed relative to icon and must mirror in RTL; use dot where space is tight and count pill where it does not collide with neighbors. Truncate counts to the four-character limit. |
| Accessibility | Badge information follows its navigation destination in the announced label; numeric badge announces its number, non-count badge announces “New notification”. Default colors should reach 3:1 contrast; user must be able to reach the destination to act on the notification. |
| Pinned Compose / Fuju mapping | Pinned `Badge.kt:64–124,151–220` has `BadgedBox`, small/content badges, logical RTL placement and separate dot/content offsets. `BadgeTokens.kt` maps to Error/OnError. Fuju `MaterialBadge.cs:9–63` has Dot/Content/Attached and logical-end positioning; `Content` accepts arbitrary text without the official four-character cap and does not itself react to destination selection. Gallery registration `MaterialGallery.cs:33`; sample uses both standalone and attached badges in `Pages.cs:72–87`. |
| Fuju evidence / status | Preview.8 targeted `BadgeContentUpdatesAndAttachedPlacementMirrorsAtLogicalEnd` passed: reactive count changed 7→99+, LTR/RTL attachment overhang/bounds and accessible label asserted. No four-character limit exists in `MaterialUI.ValueBadge`. No separate frame capture or navigation-announcement test. Divider companion test passed as recorded below; see the targeted execution log. |

### Cards — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/cards/overview),
[Specs](https://m3.material.io/components/cards/specs),
[Guidelines](https://m3.material.io/components/cards/guidelines),
[Accessibility](https://m3.material.io/components/cards/accessibility). All four JS-rendered tabs were read in Tcode
preview. Sections: Overview `Availability & resources`, `Differences from M2`; Specs `Tokens & specs`, `Elevated card`,
`Filled card`, `Outlined card`, `Measurements`; Guidelines `Usage`, `Anatomy`, `Cards in a collection`, `Adaptive
design`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Focus`, `Keyboard navigation`, `Labeling
elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Cards contain related content/actions on one subject, with flexible content-sized geometry; may contain media, text, buttons, lists, or nested components. Elevated, filled, outlined are the three official variants. |
| Specs / geometry, roles, states | 12dp corners, 16dp left/right padding, up to 8dp between cards, start-aligned labels. Elevated uses surface-container-low; filled uses surface-container-highest; outlined uses surface + outline-variant. All variants document hover/focus/press/drag/disabled states. M3 overview notes lower elevation and no default shadow. |
| Guidelines / layout and behavior | Avoid cards when simpler spacing/headings/dividers work. Use grids/lists/carousels for collections with shared resting elevation. Compact screens may replace card collections with lists; large screens can use multiple columns or horizontal arrangement and adjust orientation. Cards may use container-transform for expressive expansion; ordinary hierarchy navigation uses simpler forward/back transitions. |
| Accessibility | Distinguish actionable card (Button or Link role) from passive container with separately focusable child controls; do not place another action on an already-actionable surface. Tab visits actionable items in order; Space/Enter activates; child labels/content are announced. Decorative images are hidden. Ripple/hover only apply to actionable cards. Drag/swipe needs a single-pointer alternative. |
| Pinned Compose / Fuju mapping | Pinned `Card.kt:191–367` implements elevated/filled/outlined passive and clickable surfaces. Fuju `MaterialCard.cs:28–77,93–190` exposes all three passive/clickable variants, explicit name/role and state feedback. Gallery `MaterialGallery.cs:58`, `Pages.cs:739–755` includes treatments and nested child action. |
| Fuju evidence / status | Four preview.8 card cases passed: treatment color/corner/shadow, named button pointer+keyboard+accessibility activation, disabled clickable semantics, and disabled-filled container/content colors. The first disabled-clickable UID invocation ran zero tests (exit 8) and is not counted as a failure; rerun with the correct UID passed 1/1 (`card-disabled.log`). Pixel scene assertions were used; no screenshot saved. Collection/adaptive/card-transform patterns are not part of this individual-card API, and whether higher-level composition supplies them was not established. |

### Checkboxes — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/checkbox/overview),
[Specs](https://m3.material.io/components/checkbox/specs),
[Guidelines](https://m3.material.io/components/checkbox/guidelines),
[Accessibility](https://m3.material.io/components/checkbox/accessibility). All four tabs were rendered. Sections: Overview
`Availability & resources`, `Differences from M2`; Specs `Tokens & specs`, `Checkbox`, `Color`, `States`,
`Measurements`; Guidelines `Usage`, `Anatomy`, `Responsive layout`, `Behavior`; Accessibility `Use cases`,
`Interaction & style`, `Avoid applying density by default`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Checkbox toggles an item or selects one or more related list entries. Prefer it over a switch for multi-select lists. Parent can represent selected, unselected, and indeterminate group state; M3 adds indeterminate and error states. |
| Specs / geometry and color | 18dp box/icon, 2dp corner; 48dp target and 40dp state layer. Adjacent label uses on-surface regardless of selection. Specs show enabled/disabled/hover/focus/press. |
| Guidelines / operation and responsive | Group related options and allow selecting the label or box. Parent becomes indeterminate when only some children are selected; toggling it selects/deselects all. On expanded layouts, a side sheet can group controls. Execute on/off actions immediately. |
| Accessibility | Target ≥48×48 CSS px; avoid density reductions by default. Label describes the choice and should be linked so screen readers announce text plus checkbox role. The rendered Accessibility tab's keyboard table incorrectly names chip roles/actions (Tab to chip, Delete removes input chip, arrows move between chips); recorded as an apparent site-content defect, not checkbox guidance. It does affirm label activation and mixed state. |
| Pinned Compose / Fuju mapping | `Checkbox.kt:93–111,149–217,527–588` has Boolean and `TriStateCheckbox`, animated mark/color, state transitions. `CheckboxTokens.kt` matches box/state-layer geometry and primary/outline roles. Fuju `MaterialCheckbox.cs:9–46` provides bool and nullable bool, label, checkable semantics, and 48px target; Gallery `MaterialGallery.cs:44`, `Pages.cs:468–481`. |
| Fuju evidence / status | Two preview.8 targeted cases passed: tri-state null/mixed→false→true, 48px row bounds, accessible mixed/toggled state, pointer/accessibility/Space activation (Enter intentionally does not activate), and disabled pointer. No fresh screenshot. Official error-state styling is not evident in Fuju API. The rendered Accessibility keyboard subsection contains Chip instructions, so it is marked as a site-content mismatch and not used as checkbox keyboard spec. |

### Dividers — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/divider/overview),
[Specs](https://m3.material.io/components/divider/specs),
[Guidelines](https://m3.material.io/components/divider/guidelines),
[Accessibility](https://m3.material.io/components/divider/accessibility). All four were rendered; Accessibility is a short
decorative-element note rather than a long tab. Sections: Overview `Availability & resources`, `Differences from M2`;
Specs `Tokens and specs`, `Color`, `Measurements`; Guidelines `Usage`, `Anatomy`, `Full-width dividers`, `Inset
dividers`, `Vertical divider`; Accessibility visible statement “Dividers are decorative elements, which have no
contrast minimums”.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Thin lines group content in lists/containers; use sparingly when spacing cannot establish hierarchy. M3 adds vertical orientation; color mapping changes from M2. |
| Specs / geometry and color | Outline-variant color. Full width 100%; default inset margins 16dp start and 0dp end; middle inset 16dp both sides. Supporting-text gap 4dp; right/bottom spacing 8dp. |
| Guidelines / placement | Full-width lines separate larger/unrelated sections or interactive from noninteractive areas. Inset lines separate related items and align with leading content, mirroring in RTL. Vertical divider can separate text/media on large screens. Avoid redundant dividers when spacing is sufficient. |
| Accessibility | Decorative: no contrast minimums and no interaction/focus target. Fuju should keep it out of accessible traversal. The official tab does not add keyboard or hit-target requirements. |
| Pinned Compose / Fuju mapping | Pinned `Divider.kt:49–87,111+` exposes HorizontalDivider and VerticalDivider; token color is OutlineVariant. Fuju `MaterialDivider.cs:6–30` has both orientations, logical horizontal and vertical insets, and explicitly hidden semantics. Gallery `MaterialGallery.cs:56`, `Pages.cs:90–107`. |
| Fuju evidence / status | Preview.8 `BadgeAndDividerTokensResolveInAllMaterialThemesAndDividerInsetsMeasureCorrectly` passed: 1dp scene quad at expected inset bounds for horizontal and vertical rules under Light, Dark, and High Contrast. This validates selected geometry/theme cases, not every container arrangement. No screenshot saved. |

### Lists — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/lists/overview),
[Specs](https://m3.material.io/components/lists/specs),
[Guidelines](https://m3.material.io/components/lists/guidelines),
[Accessibility](https://m3.material.io/components/lists/accessibility). All four rendered tabs read. Sections include Overview
`Availability & resources`, `M3 Expressive update`, `Differences from M2 to M3 baseline`; Specs `Variants`,
`Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`; Guidelines `Usage`, `Anatomy`,
`Adaptive design`, `Behavior`; Accessibility `Use cases`, `Indicate selection with more than color`, `Interaction & style`,
`Focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Lists are vertical scannable indexes. Expressive adds segmented appearance, prominent selected state, and customizable slots; Baseline remains available but is not recommended for new design. Standard/segmented is visual style; interactions can be single/multi-action or single/multi-select. |
| Specs / geometry, roles, states | Item height is determined by tallest content: Baseline 56/72/88dp. Center align until 88dp/three lines, then top-align. Targets 48dp. Expressive selected morph uses unselected inner 4/outer 16dp to selected all 16dp. Colors include surface/on-surface/on-surface-variant, outline-variant, primary-container/on-primary-container. Enabled/disabled/hover/focus/press/drag; one- to three-line measurement sets and leading/trailing media/control configurations. |
| Guidelines / content and adaptive | Align repeated visuals and primary text consistently; keep labels brief and supporting text 1–3 lines. Leading visuals anchor to start; trailing icons indicate noninteractive state, while trailing actions use icon buttons. Compact lists can become two-column/more detailed layouts at expanded sizes; tune line length and content density. Use gaps for contained expressive lists and reserve dividers for uncontained/complex lists. Swipe-to-reveal is Android Views only per Specs. |
| Accessibility | Do not rely on selected color alone. Single-action list focuses selected item or first item; arrows move among rows, Space/Enter activates. Multi-action rows expose independent controls and move focus between them. Names follow label/supporting text. Selectable web list is Listbox/Option; Compose single select maps to RadioButton and multi-select to Checkbox according to the official platform table. Slots require custom semantics and ≥48×48dp targets; use one selection interaction per row. |
| Pinned Compose / Fuju mapping | Pinned `ListItem.kt:139–220,260–368,421–449,507–575` includes baseline and expressive slots, selectable/checkable variants, and standard/segmented shapes. Fuju `MaterialListItem.cs:9–77` supports standard/segmented grouping, text slots, and a bool `Selectable` with CheckBox role; it does not expose radio/single-choice or explicit primary+secondary action modes as named factories. Gallery `MaterialGallery.cs:57`, examples `Pages.cs:113–142`. |
| Fuju evidence / status | Two preview.8 list cases passed: one/two/three-line measured heights, continuous vs segmented gap, checked/disabled semantics, narrow text wrapping, hover and ripple scene changes. No screenshot. Confirmed scope difference: selected rows are CheckBox semantics; no explicit list multi-action composition factory. The 48px target bound was not asserted in these two tests and remains unmeasured; do not infer full list accessibility compliance. |

### Radio buttons — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/radio-button/overview),
[Specs](https://m3.material.io/components/radio-button/specs),
[Guidelines](https://m3.material.io/components/radio-button/guidelines),
[Accessibility](https://m3.material.io/components/radio-button/accessibility). All four tabs rendered and read. Sections:
Overview `Resources & availability`, `What’s new`; Specs `Tokens & specs`, `Color`, `States`, `Measurements`;
Guidelines `Usage`, `Anatomy`, `Placement`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Initial
focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Radio buttons expose one choice from a set; show labels and use when exactly one option is selectable. Better than switches for one-of-many. |
| Specs / geometry and color | 20dp icon, 40dp state layer, 48dp target. Primary color selected, on-surface-variant unselected, adjacent label on-surface independent of checked state. Enabled/hover/focus/pressed/disabled states. |
| Guidelines / placement and behavior | Use for five or fewer choices; if space is constrained consider dropdown but account for extra steps. Stack vertically and label each option. Tapping label or icon selects; changes apply immediately except save-based dialog/page. A selected option should remain selected unless a “none” option or clear affordance is provided. |
| Accessibility | Avoid default density below 48×48 CSS px. Tab enters at selected, else first (Shift+Tab last); arrows move and select with wrap; Space selects focused. Group name follows section title and role is Radio group; option name matches adjacent label. |
| Pinned Compose / Fuju mapping | Pinned `RadioButton.kt:76–153,162–200` gives selected/unselected states, token-driven 20dp indicator/40dp state layer and RadioButton role. Fuju `MaterialRadioButton.cs:10–48` exposes standalone and `RadioGroup.Add`, with selection controlled by caller and label. Gallery `MaterialGallery.cs:45`; `RadioPage` is in `Pages.cs`. |
| Fuju evidence / status | Preview.8 `RadioGroupSelectionAndAccessibleRole` passed 1/1 for group single selection, Radio role, checked state, accessibility activation and arrow navigation. Not covered: wraparound, initial focus, target bounds, disabled visuals, or reduced-motion. No screenshot saved. |

### Button groups — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/button-groups/overview),
[Specs](https://m3.material.io/components/button-groups/specs),
[Guidelines](https://m3.material.io/components/button-groups/guidelines),
[Accessibility](https://m3.material.io/components/button-groups/accessibility). All four tabs were rendered in Tcode
preview. Sections read: Overview use/variants and Expressive update; Specs `Variants`, `Configurations`, `Tokens &
specs`, `Anatomy`, `Selection & activation`, `States`, `Measurements`, `Density`; Guidelines `Usage`, `Anatomy`,
`Adaptive design`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Keyboard navigation`, `Labeling
elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Standard groups animate the pressed/selected button wider; connected groups join corners. Groups can hold buttons and icon buttons and support single, multiple, or required selection. Expressive presents connected groups as the replacement for segmented buttons. Available sizes XS/S/M/L/XL. |
| Specs / geometry, color, states, motion | Standard gaps: XS 18dp, S 12dp, M/L/XL 8dp; connected gap 2dp. Connected inner corner sizes XS 4, S/M 8, L 16, XL 20dp. XS/S connected targets need at least 48dp width; all button targets at least 48×48dp. Group has no independent color scheme; children inherit button/icon-button styles. Standard interaction expands the active child and compresses neighbors; exact duration/curve not included in the captured text. |
| Guidelines / operation and adaptive use | Keep groups on one line without wrapping. For compact width, use smaller/narrower controls and overflow trailing actions; larger windows may allow items to grow. Connected groups should fit the surface and cap maximum width. Keep connected groups visually consistent; do not mix button color styles. |
| Accessibility | Each child is an independent button target ≥48×48dp. The parent is not focusable. Initial focus enters at the first button; Tab enters/leaves the group, arrows move within it, Space/Enter activate. Each child keeps its own button label/action semantics. |
| Pinned Compose / Fuju mapping | Pinned `ButtonGroup.kt:129–175,178–193` provides a caller-owned `overflowIndicator` and menu state, default `expandedRatio=0.15`, and 2dp connected spacing via tokens. Fuju `MaterialUI.ButtonGroupWithOverflow` is an explicit Small Standard opt-in taking one `MaterialButtonGroupAction` per button (inline Node, menu label, equivalent callback); it exposes only currently hidden trailing actions, keeps source-button enabled state, clips the row, hides/focuses slots appropriately, restores caller focusability, transfers focus on resize and closes a stale flyout when the hidden set changes. Legacy `Standard`, `Connected`, and `ConnectedToggle` retain their previous signatures and do not infer menu actions or automatically overflow; Connected overflow remains unsupported. Gallery `ButtonGroupsPage` Standard example is migrated and has a fixed 180px repro example. |
| Fuju evidence / status | The current preview.8 `MaterialButtonGroupTests` class passed 14/14; it covers 180px overflow bounds/semantics, hidden-item focus and pointer clipping, trigger focus and restoration through resize, fresh menu actions after resize, pointer and keyboard selection, disabled menu actions, caller `Focusable(false)` / `AccessibilityHidden(true)` preservation, explicit RTL/LTR geometry and wide restoration, pressed-edge compression, existing 12px/2px gaps, pressed morph/width, selected shape and reduced motion. Gallery's actual `ButtonGroupsPage` was mounted in a 1160×780 UITest: narrow-example trigger `(88,304,48,48)`, menu Paste `(92,360,88,28)` and Cut `(92,388,88,28)`; pointer Cut and keyboard End+Enter both set `LastAction=Cut`, close the popup and restore trigger focus. Full current preview.8 `Material.Tests` passed 300/300. Old 180px/388px findings remain the pre-fix baseline; the opt-in fixes that Standard example, while legacy Standard remains unchanged by design. Logs: `/tmp/fuju-preview8-probe.451wwE/button-group-review-tests.log`, `/tmp/fuju-gallery-button-groups.fuvkJ8/run.log`, `/tmp/fuju-preview8-probe.451wwE/final-material-full.log`. |

### Split buttons — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/split-button/overview),
[Specs](https://m3.material.io/components/split-button/specs),
[Guidelines](https://m3.material.io/components/split-button/guidelines),
[Accessibility](https://m3.material.io/components/split-button/accessibility). Directory entry itself links to `/components/split-button` (without suffix); all tab URLs above were observed on the rendered page. Sections read: Overview variants/Expressive; Specs `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`; Guidelines `Usage`, `Anatomy`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | A split action pairs a primary button with a separate trailing menu action. Expressive has XS/S/M/L/XL and Filled/Elevated/Tonal/Outlined. The trailing icon rotates and changes shape when expanded. |
| Specs / geometry, color, type, states | Trailing icon offsets when closed are −1/−1/−2/−3/−6dp for XS/S/M/L/XL; gap is 2dp. Inner corner sizes XS/S/M 4dp, L 8dp, XL 12dp. Standard button state/color behavior applies. The trailing icon is centered when selected. |
| Guidelines / use and placement | Keep the primary label concise. Rotate the trailing dropdown 180° toward the split. Align menu to the trailing segment with a 4dp gap; mirror layout for RTL. Follow the standard motion scheme. |
| Accessibility | Primary action precedes trailing menu action in focus order; each has an independent ≥48×48dp target. Tab reaches both; Space/Enter activates. The trailing accessible name describes available choices and expanded state. |
| Pinned Compose / Fuju mapping | `SplitButton.kt:120–200,203–225` measures the trailing control first, allocates remaining width to the primary action, places relative for RTL, and defaults spacing from size tokens. Fuju `MaterialSplitButton.cs:15–112,125–220` exposes four treatments, five sizes, separate/custom targets, integrated menu, and animated inner corners. Gallery: `MaterialGallery.cs:36`. |
| Fuju evidence / status | 8 `MaterialSplitButtonTests` passed in the earlier class run. Supplemental preview.8 tests confirmed small target separation and Escape closure. Latest `split-gap.log`: in a 160×100 window, trailing action opens with Enter; Escape closes it and restores focus to the same trailing node; neither primary nor menu action callback ran. This verifies keyboard open/close and focus return only. Placement bounds were not queried, so narrow-window menu placement remains unverified. |

### Icon buttons — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/icon-buttons/overview),
[Specs](https://m3.material.io/components/icon-buttons/specs),
[Guidelines](https://m3.material.io/components/icon-buttons/guidelines),
[Accessibility](https://m3.material.io/components/icon-buttons/accessibility). All four tabs were rendered. Sections read: Specs `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Shape morph`, `Measurements`, `Baseline tokens`; Guidelines `Usage`, `Anatomy`, `Placement`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Keyboard navigation`, `Labeling elements`, `Layout & density`, `Hover`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Default action and toggle variants; standard, filled, tonal, outlined treatments; XS/S/M/L/XL, round/square, narrow/default/wide widths. Web guidance includes a hover tooltip. |
| Specs / geometry, color, states | Visual container sizes are 32/40/56/96/136dp for XS→XL; XS/S need expanded ≥48×48dp targets. Square corner sizes are 12/12/16/28/28dp, pressed corners 8/8/12/16/16dp. State overlays: hover 8%, focus/press 10%. Maintain ≥3:1 icon-to-container contrast. Press morphs toward square; toggle selected style changes. |
| Guidelines / operation and placement | Use recognizable system icons. Use momentary buttons for commands; toggle only for binary persistent choices. A filled selected toggle contrasts with outlined unselected; size/width can express hierarchy. Tooltip on hover can expose action name. |
| Accessibility | Action name must state the action. Target ≥48dp even when nested. Tab focuses; Space/Enter activate. Icon/surface contrast ≥3:1. |
| Pinned Compose / Fuju mapping | Pinned `IconButton.kt` provides all four style families; `IconButtonTokens.kt` and size-specific XSmall/Small/Medium/Large/XLarge tokens supply geometry. Fuju `MaterialIconButton.cs:19–120,135–185` provides styles/toggles, five sizes, round/square, widths, and a separate ≥48px input target. Gallery: `MaterialGallery.cs:37`. |
| Fuju evidence / status | Earlier class run passed 8 `MaterialIconButtonTests`; preview.8 `IconButtonSizesTargets` passed 1/1 for size, width and target bounds. Existing suite also covers names, checked/keyboard, pressed morph/ripple/reduced motion, disabled, RTL, and light/dark roles. No screenshot saved. Official hover-tooltip behavior is not represented in the public factory. |

### Segmented buttons — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/segmented-buttons/overview),
[Specs](https://m3.material.io/components/segmented-buttons/specs),
[Guidelines](https://m3.material.io/components/segmented-buttons/guidelines),
[Accessibility](https://m3.material.io/components/segmented-buttons/accessibility). Sections read: Overview `Availability & resources`, `M3 Expressive update`, `Differences from M2`; Specs `Tokens and specs`, `Color`, `States`, `Measurements`; Guidelines `Usage`, `Anatomy`, `Single-select`, `Multi-select`, `Placement`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Segmented buttons support icon/label segments, single or multiple selection, with 2–5 segments. Official Expressive guidance no longer recommends this family and directs new use to connected Button groups; this remains a legacy/compatibility component. |
| Specs / geometry, color, states | 40dp visual height, 1dp outline, at least 12dp side padding and 8dp icon/label gap; target ≥48dp. Selected/unselected styles must remain distinguishable beyond color. |
| Guidelines / operation and placement | Keep 2–5 fully rounded segments on one line and avoid label wrapping. Single-select changes one value; multi-select toggles independently. Avoid stretching segments across very wide windows. With label+icon, selected icon may change to a check. |
| Accessibility | First logical segment receives initial focus, including RTL. Tab and arrows navigate; Space/Enter activate. Single-select uses radio-group behavior; multi-select checkbox behavior. Outline contrast ≥3:1. |
| Pinned Compose / Fuju mapping | Pinned `SegmentedButton.kt:390–451,644–678` defines label displacement, selected glyph entry and same-slot crossfade. Fuju follows those motions with `SpatialFast` and `EffectsDefault`. Fuju's glyph scales around its center. The fixed slot keeps segment geometry stable; reduced motion snaps to the selected state. Gallery: Segmented buttons. |
| Fuju evidence / status | Focused tests cover single and multi selection, disabled segments, outline and ripple, label and glyph intermediate frames, crossfade reversal, mirrored RTL label movement, stable neighboring segments and reduced-motion endpoints. |

### Floating action buttons — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/floating-action-button/overview),
[Specs](https://m3.material.io/components/floating-action-button/specs),
[Guidelines](https://m3.material.io/components/floating-action-button/guidelines),
[Accessibility](https://m3.material.io/components/floating-action-button/accessibility). All four tabs were rendered. Sections read: Specs `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`, `Baseline tokens`; Guidelines `Usage`, `Actions`, `Anatomy`, `Adaptive design`, `Behaviors`; Accessibility `Use cases`, `Interaction & style`, `Focus`, `Layout & position`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Small, medium and large; medium is the recommended default; small remains available but is no longer recommended. Primary/secondary/tertiary color roles; FAB is for a screen's primary action. |
| Specs / visual and state | Use role-mapped container/icon colors and clear contrast; hover layer 8%, focus/press 10%. Exact diagram-only measurements were not transcribed. No disabled FAB state is specified for unavailable actions. |
| Guidelines / placement and adaptation | Usually one per screen; keep visible on scroll. Large sizes suit larger screens/prominent actions. It can transform to an extended FAB on larger layouts or open a FAB menu; do not show multiple competing FABs. |
| Accessibility | No disabled FAB; omit it when action unavailable. Icon/container contrast ≥3:1. Label the action; Tab then Space/Enter. Order focus strategically; tooltip on focus may help an icon-only FAB. |
| Pinned Compose / Fuju mapping | Pinned `FloatingActionButton.kt` has small/medium/large and extended forms with size tokens. Fuju `MaterialFab.cs` maps Small 40×40/24 icon, Standard 56×56/24, Medium 80×80/28 and Large 96×96/32; Standard stays 56px. Icon FABs expose Primary (default), Secondary and Tertiary container/on-container presets; Extended retains its existing Primary path. All use shared FAB behavior, ripple, focus and hit target. Gallery: `MaterialGallery.cs:38`. |
| Fuju evidence / status | Full `MaterialFabTests`: 14/14 passed. Tests cover accessible semantics, pointer and keyboard activation, disabled state, RTL, Small/Standard/Medium/Large geometry and icon bounds, Extended variants and expansion/reversal, elevation and reduced motion, plus Light/Dark pixels for all three icon-FAB presets. UITest world bounds identify the rendered surface and icon; content pixels use the matching on-container role. Hover, press and release intermediate frames retain the selected container color. Reduced-motion elevation snaps to rest; no default FAB entrance animation is added. Extended sample measures 128×56 when label content grows beyond its 80px `MinWidth`; 128px is content-driven, not a fixed token width. The real Gallery FAB page was mounted from `MaterialGallery.dll`: Medium icon and all three Extended sizes were present. With ReducedMotion=false, the same Create button body measured 162px before collapse, 155.05/121.02/80.85/80/80.13/80.23px at cumulative 16/32/48/64/80/100ms, and 80.23px at 800ms; a strict intermediate width was observed. This validates the Gallery-controlled expansion path, not scroll adaptation. Fuju has no adaptive scroll transform/responsive icon-to-extended conversion. |

### Extended FABs — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/extended-fab/overview),
[Specs](https://m3.material.io/components/extended-fab/specs),
[Guidelines](https://m3.material.io/components/extended-fab/guidelines),
[Accessibility](https://m3.material.io/components/extended-fab/accessibility). All four tabs rendered. Sections read: Specs `Variants`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`, `Baseline extended FAB`; Guidelines `Usage`, `Anatomy`, `Placement`, `Responsive layout`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Label clarifies an icon-only FAB action. Expressive small/medium/large heights are 56/80/96dp; deprecated Baseline extended FAB is 56dp. Shape is larger/boxier than icon FAB and includes a leading icon. |
| Specs / color, type, states | Use FAB role colors and state layers; keep label readable and single-line. Expressive uses larger container/shape variants. Baseline token values are separate from current Expressive values and should not be conflated. |
| Guidelines / placement and adaptation | Use one short label, typically 1–2 words; do not wrap/truncate. May collapse to icon FAB on scroll, with shape/icon/label fade transition; placement changes with breakpoint. Mirror leading icon placement in RTL. Avoid pairing with a floating toolbar. |
| Accessibility | Label and icon are one focusable button. Tab focuses; Space/Enter activates. The visible label normally makes an additional tooltip unnecessary. |
| Pinned Compose / Fuju mapping | Pinned `FloatingActionButton.kt` has extended overloads and `ExtendedFabSmall/Medium/LargeTokens.kt`; `Modifier.animateFloatingActionButton` defines transformation behavior. Fuju shares `MaterialUI.ExtendedFab` at 80×56 only; no small/large size overload or automatic scroll collapse (`MaterialFab.cs:20–27`). Gallery presents it among icon sizes at `MaterialGallery.cs:38`. |
| Fuju evidence / status | Extended appearance, label, leading icon, mouse/keyboard/semantic activation and RTL are covered by `MaterialFabTests`. The actual Gallery demonstrates Small/Medium/Large Extended sizes and a same-node Medium expansion toggle. Its headless interaction probe confirmed a progressive width frame (162px → 121.02px at 32ms → 80px at 64ms; terminal 80.23px). Scroll-driven collapse and a screenshot comparison remain untested. |

### FAB menu — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/fab-menu/overview),
[Specs](https://m3.material.io/components/fab-menu/specs),
[Guidelines](https://m3.material.io/components/fab-menu/guidelines),
[Accessibility](https://m3.material.io/components/fab-menu/accessibility). All tabs rendered. Sections read: Specs `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`; Guidelines `Usage`, `Anatomy`, `Adaptive layout`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`, `Labeling elements`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Opens from a FAB, presents 2–6 related actions, has one menu size, and supports primary/secondary/tertiary sets. Use it in place of a speed-dial/stack of small FABs; not with extended FAB or toolbar/rail. |
| Specs / geometry, color, states | Close control is 56dp; item actions are medium-button-like; 16dp margin and recommended 4dp gap. Opens near the top trailing corner. Use matching role color set. |
| Guidelines / behavior and adaptive | Keep item labels visible; icons generally stay. Mirror for RTL. Large-window outer margin 24dp vs 16dp; menu can scroll behind close control. Keep focus indicators visible. |
| Accessibility | Targets ≥48dp. Initial focus on close/toggle; then traverse items. Toggle announces menu/button and expanded state; each item has Button role/name. Web accessibility groups FAB and menu. |
| Pinned Compose / Fuju mapping | Correction: the pinned source does contain `FloatingActionButtonMenu.kt` in both `androidx-material3/material3/src/commonMain/kotlin/androidx/compose/material3/` and `maven/material3-1.5.0/commonMain/androidx/compose/material3/`; `diff -u` found these copies identical. Compose `FloatingActionButtonMenu.kt:116–155,195–307,331–410,737–753` implements toggle-linked expansion, focus transfer from FAB via Tab/Down, traversal grouping, staggered visibility, independently animated item width/alpha, and 56dp toggle / 56dp item baseline tokens. At `:228–237` it wraps expanded content in `verticalScroll`; `:292–296` enables scrolling if final menu height exceeds the original max height. Device tests `FloatingActionButtonMenuTest.kt:64–155` cover collapsed/expanded focusable nodes and FAB→first-item keyboard navigation; ScreenshotTest includes focused item/focus ring and light/dark states. Fuju `MaterialFabMenu.cs:10–32,57–95,117–149,185–220,257–317` is caller-controlled with height progression, focus dismissal, Escape and focus return, but has no scrollable overflow. Gallery: `MaterialGallery.cs:39`. |
| Fuju evidence / status | Existing `MaterialFloatingToolbarTests` cover independent actions, exit-focus removal, reduced motion, reactive external state, and narrow RTL fit. A preview.8 six-action menu mounted at 300px width receives a vertically bounded viewport: 68px at 180px window height and 128px at 240px. Real wheel input scrolls the final action into the visible viewport at both heights; pointer-selecting it invokes once, closes the menu and restores focus. At 180px, ArrowDown and Tab traverse to the final action, scroll it into view, and Space selects it once with focus returned. Full `MaterialFloatingToolbarTests` class passed 13/13; the final 180/240 and Tab-to-tail scenarios were rerun after the viewport-height assertion and passed 2/2. This follows the official Adaptive layout/Behavior usability intent and pinned Compose's vertical-scroll fallback. The earlier no-scroll/off-window Tab probe is pre-fix baseline. The in-window pointer click on an unfocusable blank area still leaves the menu expanded (`menu-gap.log`); the reviewed Guidelines do not explicitly specify outside-pointer dismissal, and pinned Compose uses an in-layout menu, so it is not classified as an official mismatch. Logs: `/tmp/fuju-preview8-probe.451wwE/fab-scroll-tests-final.log`, `fab-scroll-targeted-final.log`, `menu-gap.log`. |

### Toolbars — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/toolbars/overview),
[Specs](https://m3.material.io/components/toolbars/specs),
[Guidelines](https://m3.material.io/components/toolbars/guidelines),
[Accessibility](https://m3.material.io/components/toolbars/accessibility). The current rendered page was rechecked at Guidelines in Tcode preview; all four tabs were read. Sections read: Specs `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `Measurements`, `Bottom app bar (baseline)`; Guidelines `Usage`, `Anatomy`, `Position & orientation`, `Adaptive design`, `Behavior`; Accessibility `Use cases`, `Interaction & style`, `Keyboard navigation`.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview / variants | Docked toolbars span the window for global actions; floating toolbars serve contextual actions. Floating can be horizontal/vertical and paired with FAB. Standard/vibrant color configurations. Baseline bottom app bar is no longer recommended. |
| Specs / geometry and roles | Default height 64dp; 16dp outside padding and 32dp between controls are stated defaults. Docked uses surface-container; vibrant uses primary-container. No default elevation/shadow. Preserve ≥48×48dp action targets. |
| Guidelines / operation and adaptation | Docked only at bottom; do not combine with bottom navigation bar. Floating horizontal margin ≥16dp; vertical margin ≥24dp, use at expanded breakpoints. Keep floating toolbar fully inside visible pane and overflow excess actions. Avoid square icon buttons in floating toolbar; WithFab should emphasize only one highest-priority action. |
| Accessibility | Web role is Toolbar and first action receives focus; Tab/arrows navigate; Space/Enter activate. Toolbar container itself has no action semantics; child controls retain names and roles. |
| Pinned Compose / Fuju mapping | Pinned `FloatingToolbar.kt:175–205,278–309,351–374,630–650` exposes horizontal/vertical and WithFab overloads. Fuju `MaterialFloatingToolbar.cs:10–29,40–45,122–138` has horizontal/vertical, standard/vibrant, WithFab and desktop `BindScrollHost`. It is a floating-toolbar mapping, not official docked toolbar. Gallery: `MaterialGallery.cs:40`; page examples in `Pages.cs:249+`. |
| Fuju evidence / status | `MaterialDockedToolbar` provides Standard/Vibrant full-width 64dp viewport, 16dp outside padding, 32dp action spacing, ≥48dp action targets, horizontal narrow-window scrolling and Toolbar semantics. Targeted `MaterialDockedToolbarTests` passed 4/4 in preview.8: tab focus/reveal and Enter callback, RTL arrows skipping disabled actions, world-coordinate pointer activation, Standard/PrimaryContainer capture pixels, and action press feedback with ReducedMotion enabled. The ReducedMotion case proves press feedback remains visible; it does not measure intermediate transition frames. No toolbar-specific entrance animation was added; action controls retain their own feedback. The actual Gallery `FloatingToolbarPage` now contains narrow 260px Standard/Vibrant docked examples with eight actions. In the mounted Standard toolbar, ArrowRight traversal from Action 1 reached Action 8 and Enter updated the live action text to “Standard action 8”. The probe confirms keyboard reachability/callback; it did not assert viewport offset or mouse reachability. Pinned Compose uses nested-scroll offset/fling settling; Fuju floating toolbar exposes routed desktop wheel/trackpad deltas without nested offset/fling callbacks. |

### Navigation bar — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/navigation-bar/overview),
[Specs](https://m3.material.io/components/navigation-bar/specs),
[Guidelines](https://m3.material.io/components/navigation-bar/guidelines),
[Accessibility](https://m3.material.io/components/navigation-bar/accessibility). All four tabs were rendered and read
in Tcode preview. Specs include a Baseline table, the current flexible variant, item layouts, colors, states, and sizes.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Top-level, persistent navigation across 3–5 equal-importance destinations. Baseline bar is deprecated for Expressive; flexible bar is shorter and supports horizontal destination items in medium windows. |
| Specs: geometry / color / type / states | Specs chapters: `Variants`, `Baseline variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`. Compact layout uses vertical items; medium layout can use horizontal items. Current color roles include surface-container, secondary/secondary-container, on-secondary-container, and on-surface-variant. Hover/focus/press state layers are 8%/10%/10%. Bar spans full window width; vertical items split available width equally, horizontal items keep fixed widths and distribute remaining margins. Exact image measurement values were not transcribed. |
| Specs: motion | Selection expands the indicator from the icon center along one axis and changes the selected icon to filled. No timing curve/duration appears in the read text. |
| Guidelines: operation / placement / responsive | Chapters: `Usage`, `Anatomy`, `Container`, `Navigation items`, `Icons`, `Active indicator`, `Label text`, `Badges`, `Placement`, `Adaptive design`, `Resizing`, `Presentation`, `Behavior`, `Navigation`, `Scrolling`, `Selection`. Keep 3–5 stable destinations and visible 1–2-word labels; compact uses vertical items, medium uses horizontal; use a rail at expanded/desktop widths. Bottom placement/full width; don’t let a FAB obscure it. Preserve or reset each destination's scroll/tab/search state deliberately; reselecting active destination returns to top. Don’t swipe between destinations. |
| Accessibility: labels / keyboard / focus / state | Chapters: `Use cases`, `Interaction & style`, `Text scaling and truncation`, `Initial focus`, `Visual indicators`, `Keyboard navigation`, `Labeling elements`. Initial focus lands on first item; Tab moves between items and Space/Enter selects. Selected state uses filled icon and bold label, plus indicator; keep contrast. Visible labels must remain readable to 2× text size. Accessibility name should match destination, with more context if ambiguous. Motion/ripple and hover provide feedback. |
| Baseline / Expressive distinction | Baseline vertical bar is still documented but not recommended for Expressive. Flexible bar is Expressive and adds medium-window horizontal arrangement; selected active label color changes to secondary. |
| Fuju mapping / implementation evidence | `MaterialNavigationBar.cs:50–55,104–115` exposes 80px standard and 64px short variants. Pinned `NavigationBar.kt:110–134` uses selectable group, insets, minimum height and weighted destinations; `:185–280` gives each destination Tab role and maps interaction so ripple paints only on its animated indicator. `:298–314` resolves surface/elevation/insets. Tokens at `NavigationBarTokens.kt:30–65` give compact/tall heights; vertical/horizontal item tokens define indicator geometry. `ShortNavigationBar.kt:62–70,95–120` recommends EqualWeight in small, Centered in medium; Fuju arrangement remains caller-selected, without automatic breakpoint. |
| Fuju focused behavior/render result | Current 62/62 preview.8 grouped run includes standard/short reactive selection, indicator motion/reversal, reduced motion, ripple and no-rebuild destination selection. Compose mechanisms provide item-scoped Tab semantics and indicator-only ripple. No fresh screenshot; official medium-window horizontal layout/breakpoint remains unverified. |

### Navigation rail — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/navigation-rail/overview),
[Specs](https://m3.material.io/components/navigation-rail/specs),
[Guidelines](https://m3.material.io/components/navigation-rail/guidelines),
[Accessibility](https://m3.material.io/components/navigation-rail/accessibility). All four tabs were read in the rendered
Tcode preview.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Persistent top-level navigation for medium and larger windows, 3–7 destinations, with optional FAB/menu. Baseline rail is deprecated; Expressive has collapsed rail and expanded rail. Expanded can be standard or modal and replaces the older drawer use case. |
| Specs: geometry / color / type / states | Specs chapters: `Variants`, `Baseline variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Measurements`, `Common layouts`. Expanded modal/standard, hide-when-collapsed, and optional FAB/menu configurations are shown. Destination target spans the full rail width even when the visual indicator wraps content. Current role set includes optional surface-container, secondary/secondary-container, on-secondary-container, on-surface-variant, and error roles. Measurements are diagrammed but exact widths were not transcribed in this pass. |
| Specs: motion | Collapsed/expanded transition and selected indicator grow from icon center are documented; no duration/easing in rendered text. |
| Guidelines: operation / placement / responsive | Chapters: `Usage`, `Collapsed`, `Expanded`, `Anatomy`, menu/FAB/indicator/icon/label/badge/divider guidance, `Placement`, `Adaptive design`, `Resizing`, `Presentation`, `Behavior`, `Scrolling`, `Selection`, `Back`. Place on logical leading edge (right in RTL); collapsed remains visible, expanded opens from menu and may overlay content. Standard expanded sits alongside content; modal is for dense/narrow space. Use rail from medium to XL; compact should use navigation bar. Vertical destinations remain fixed during body scroll. Use tabs as a secondary in-page layer if needed. |
| Accessibility: labels / keyboard / focus / target | Chapters: `Use cases`, `Interaction & style`, `Text scaling and truncation`, `Initial focus`, `Visual indicators`, `Keyboard navigation`, `Labeling elements`. Item target spans full container width. Focus initially goes to menu/FAB/first item; Tab/Arrows traverse; Space/Enter activates. Selected icon fills and changes color, indicator and labels identify state; support text scaling to 2× without clipping. Labels mirror adjacent text or add context. |
| Baseline / Expressive distinction | Baseline rail remains in Specs but is not recommended; collapsed/expanded plus standard/modal/hide-when-collapsed configurations are Expressive. Modal expanded rail has predictive-back behavior in the Android guidance. |
| Fuju mapping / implementation evidence | `Create` provides fixed collapsed and expanded modes. `CreateAnimated` interpolates the width and persistent icon and label placement to a clamped 220–360px expanded width. `ShowModal` slides the rail from logical start, fades the scrim, retains modal input until exit completes and restores opener focus. The Gallery includes both interactive examples. Adaptive expansion and the 80px narrow rail remain pending. |
| Fuju focused behavior/render result | Component tests cover selection and focus retention, RTL, reduced motion, reversal, scrim pixels and background input blocking. The Gallery animated rail uses the same node at 96px initially, 157.98px at 32ms and 220px settled. The modal Gallery example exercises entry, Escape, focus return and reopening. |

### Navigation drawer — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/navigation-drawer/overview),
[Specs](https://m3.material.io/components/navigation-drawer/specs),
[Guidelines](https://m3.material.io/components/navigation-drawer/guidelines),
[Accessibility](https://m3.material.io/components/navigation-drawer/accessibility). All four were read from the rendered
site on 2026-12-03. The official page warns that drawers are no longer recommended in Expressive; expanded rail is the
preferred replacement.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Standard and modal. Standard can be permanent or dismissible and sits alongside content; modal overlays/scrims content. Baseline guidance uses standard for expanded+ windows and modal for compact/medium; Expressive recommends expanded rail instead. |
| Specs: geometry / color / type / states | Specs sections: `Tokens & specs`, `Color`, `States`, `Measurements`, `Standard navigation drawer`, `Modal navigation drawer`. Both measured examples are 360dp wide, full-height, 24dp icons and 336×56dp active indicator with 28dp shape value. Standard LTR container corners are listed `0,16,16,0dp`; content has 28dp side padding and 12dp active-indicator padding. Current color roles include surface-container-low, on-surface-variant, secondary/secondary-container, on-secondary-container and scrim. States: enabled/hovered/focused/pressed. |
| Specs: motion | Guidelines require enter/exit transitions for modal drawers; predictive-back applies to modal rail rather than this drawer in the current guidance. No numeric duration/easing recorded. |
| Guidelines: operation / placement / responsive | Chapters include `Usage`, Standard/Modal variants, `Anatomy`, `Sheet`, `Divider`, `Active indicator`, `Label text and icons`, `Section label`, `Scrim`, `Responsive layout`, per-breakpoint guidance, `Behavior`, `Scrolling`, `Visibility`, `Appearing`. Use for 5+ destinations or deeper hierarchy. Modal is opened externally and dismissed by item, scrim, or swipe toward anchoring edge. Anchor at logical start (left LTR/right RTL). Standard sits beside content; modal blocks it and does not reflow layout. Drawer scroll is independent from body. At widths below 320 CSS px on web, use a navigation bar. Don’t combine competing primary navigation systems without clear hierarchy. |
| Accessibility: names / keyboard / focus / target | Chapters: `Use cases`, `Interaction & style`, `Initial focus`, `Closing`, `Visual indicators`, `Keyboard navigation`, `Labeling elements`. Initial focus enters first destination. Tab focuses/advances, arrows move among destinations, Space/Enter selects; modal can close via scrim. Cursor hover and click feedback accompany touch ripple; selected destination uses filled icon, color, and indicator. Names should match visible destination text or add context if ambiguous. The reviewed page does not provide a general target-size number. |
| Baseline / Expressive distinction | Standard/modal drawer are the baseline variants, but Expressive labels the whole component no longer recommended and points to expanded navigation rail. Keep drawer behavior in Fuju for compatibility, but do not present it as the preferred Expressive navigation pattern. |
| Fuju mapping / implementation evidence | `MaterialNavigationDrawer` exposes permanent, dismissible and modal layouts. The dismissible drawer slides from logical start and pushes its page while preserving page width. The page remains interactive. Escape requests closure. Closed destinations are omitted from focus traversal and accessibility. The drawer uses `MaterialMotion.SpatialDefault` to open and `EffectsFast` to close, following pinned `NavigationDrawer.kt:489`. `NavigationDrawerTokens.kt:42–80,115–125` defines 56px items, a 336px active indicator, a 360px container and 24px icons. |
| Fuju focused behavior/render result | Navigation tests cover permanent and modal sizing and shape, modal focus trapping, background blocking and focus restoration. Dismissible drawer coverage includes LTR and RTL intermediate placement, a narrow viewport, page pointer input, destination focus, Escape, reversal without replacing destinations and reduced motion. The Gallery example exercises opening, visible page motion, clicking a page action while the drawer is open and reopening. Dismissible drag gestures remain pending. |

### Tabs — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/tabs/overview),
[Specs](https://m3.material.io/components/tabs/specs),
[Guidelines](https://m3.material.io/components/tabs/guidelines),
[Accessibility](https://m3.material.io/components/tabs/accessibility). All four pages were read in Tcode preview on
2026-12-03.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Primary tabs divide sibling top-level content views; secondary tabs divide related content within a view. Either can be fixed or horizontally scrollable. Tabs are peers for related content, not steps in a required sequence. |
| Specs: geometry / color / type / states | Specs chapters: `Tokens and specs`, `Primary tabs`, `Secondary tabs`, `Measurements`. Label-only container is 48dp high; icon+label is 64dp; icon 24dp; divider 1dp; primary indicator 3dp, secondary 2dp; indicator min length 24dp and rounded top corners; inline icon gap 8dp, badge gap 4dp. Equal sections by default. Active/inactive colors differ by primary/secondary; enabled/hover/focus/press states are specified. |
| Specs: motion | Tap engages and shifts indicator into selected position; no duration/easing values were given in the rendered docs. |
| Guidelines: placement / responsive / operation | Chapters: `Usage`, `Related content`, `Anatomy`, `Container`, `Icon`, `Label`, `Badges`, `Active indicator`, `Choosing the tab variant`, `Placement`, `Responsive layout`, `Behavior`, `States`, `Fixed tabs`, `Scrollable tabs`, `Scrolling content`. Primary sits beneath app bar; secondary beneath primary. Fixed shows the whole small set (normally up to four); scrollable handles larger/long labels and uses a 52dp leading offset. All tabs have equal widths for fixed groups. Avoid mixing swipeable page content with other swipe controls; don’t put sequential workflow steps in tabs. |
| Accessibility: names / roles / keyboard / focus / target | Chapters: `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`, `Labeling elements`; also density guidance. Arrow navigates/focuses; Space/Enter activates, not arrow movement. Tab/arrow navigation must reveal a visible focus/selected indicator. Don’t loop scrollable tab sets infinitely. Avoid density below 48×48 CSS px by default. Add meaningful labels where visible text/icon is ambiguous. |
| Baseline / Expressive distinction | The reviewed official pages identify primary/secondary and fixed/scrollable but do not present a Baseline/Expressive split. No Expressive-only claim is made. |
| Fuju mapping / implementation evidence | `MaterialTabRow.cs:35–45,113,162–194` exposes primary/secondary and fixed/scrollable layouts with 90px minimum scrollable width. Pinned `Tab.kt:91–177,226–249` provides selectable Tab role; `TabRow.kt:150–221,255–351` defines primary/secondary fixed/scrollable variants, `:401–439` selectable group/default indicator, `:517–640` scrolls selected item into view, and `:713–729` animates offset+width. Pinned `PrimaryNavigationTabTokens.kt:29–61` gives 48/64px row, 24px icon and 3px indicator; `SecondaryNavigationTabTokens.kt:34–71` gives 48px, divider and icon. |
| Fuju focused behavior/render result | Current preview.8 DLL passed the 62-test Navigation/AppBar/Tabs/Search/TextField run. Tab methods cover RTL pointer/keyboard selection and semantics, narrow clipping, selected-tab auto-scroll, animated indicator and reduced motion. No screenshot; exact ≥48px bounds at large text and all fixed/scrollable variants are unverified. |

### Search — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/search/overview),
[Specs](https://m3.material.io/components/search/specs),
[Guidelines](https://m3.material.io/components/search/guidelines),
[Accessibility](https://m3.material.io/components/search/accessibility). All four were read in the rendered Tcode preview
on 2026-12-03.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Search includes a search bar entry point and a search view for queries/results. Baseline offers divided style; Expressive recommends contained style. Results layout may be docked or full-screen. Use search bar for scoped content, app bar for global search, icon button when secondary. |
| Specs: geometry / color / type / states | Chapters: `Variants`, `Configurations`, `Style`, `Layout`, `Tokens & specs`, `Anatomy`, `Examples`, `Color`, `States`, `Measurements`, `Search bar`, `Focused search`. Search bar is 56dp high, width 360–720dp, avatar 30dp; unfocused margins 24dp become 12dp focused, with 4dp icon/text gaps. Docked surface min height 240dp and published max 2/3 screen height; contained style is Expressive, divided Baseline is not recommended. Search field and suggestion/result rows each expose enabled/hover/focus/pressed states; tokens for focused search live separately from unfocused field tokens. |
| Specs: motion | Expressive focus expands the bar, changes side margins 24→12dp, and shows result container. The rendered official text does not state durations/easing. Full screen is full width/height; docked is bounded. |
| Guidelines: placement / adaptive / operation | Chapters: `Usage`, `Different ways to search`, `Focused search`, `Search suggestions & results`, `Gaps`, `Placement`, `Focused search layouts`, `Anatomy`, `Search bar container`, `Icons & icon buttons`, `Text`, `Adaptive design`, `Behavior`, `Scroll`, `Search results`, `Predictive back`. Place near searchable content; docked for medium/expanded and full screen by default in compact. Suggestions may prefill before typing; results can update while typing or after submit. Escape/back releases focus and returns to original state; preserve query while results are visible. Keep suggestions/results in a list and group with gaps. Limit trailing actions to 1–2. |
| Accessibility: naming / keyboard / focus / semantics | Chapters: `Use cases`, `Interaction & style`, `Autosuggest`, `Initial focus`, `Keyboard navigation`, `Labeling elements`. Announce changing suggestion lists. Initial focus goes to the first interactive element (often leading button or text field). Tab/Shift+Tab moves among controls; Space/Enter activates field; arrows move through result items. Use hint as accessible label, search-field role, and accessible names for icon actions; clear input must be available. |
| Baseline / Expressive distinction | Divided style is Baseline and explicitly “not recommended” in Expressive. Contained style, expanding margins/motion, and current visual style are Expressive. Docked/full-screen layouts exist in both. |
| Pinned Compose comparison | `SearchBar.kt:799–838,866–902,904–960` uses a focusable, clipping-disabled popup and retains the same field/state; open request routes through `onDismissRequest`, while owner focus is requested on mount. `:3464–3474` adds IME padding and `:3915–3918` gives min 240dp, with 2/3 window height without gap and 1/2 with gap; `:3937–3971` animates fade+expand/shrink using Long4/Medium3 + Short2 delay and emphasized enter curve. These are platform implementation values; the official site does not establish them as universal docked dimensions/timings. |
| Fuju mapping / implementation evidence | Docked remains `MaterialSearchBar.cs:298–305,354–375,396–405`: 56px field, 2px gap, 240px minimum, half-height cap, resize retarget; existing docked tests unchanged. New `MaterialFullScreenSearch.cs` provides caller-controlled modal overlay, query-observable result rebuild retaining editor, ArrowUp/Down selection, Close/Escape, result ScrollView and a single window-clock progress driving foreground height/opacity while modal ownership persists through exit; dispose stops/removes synchronously, reduced motion closes immediately. `MaterialFullScreenSearchTests.cs` samples initial/middle/end bounds and pixels, exit modal pointer blocking and delayed focus return, reopen reversal, Signal-driven query rebuild/editor focus, result keyboard activation, ReducedMotion, RTL narrow viewport/resize and long-list reveal. Focused MTP: 13/13 passed using ignored `artifacts/fm-search-full/`. A direct headless mount of the real Gallery SearchPage opened the full-screen overlay, typed “card” into its SearchInput, focused Cards with ArrowDown, selected with Enter, and verified close plus trigger focus restoration. It reopened after selection; Escape closed/restored focus and the page reopened again. This is a bounded desktop implementation probe, not a visual comparison against native Android IME/system bars. |
| Confirmed limitation / focused result | Core text field supplies the clear button (`MaterialSearchBar.cs:61–71`); popup is configured `LightDismiss=true`, `Dismissed=Collapse` (`:97–110`). Public-path probe `FirstClearAndOrdinaryOwnerPress` at `/tmp/fuju-chip-verify-c93a53b/tests/Fuju.Material.Tests/SearchClearPublicPathProbe.cs` directly reproduced first press: query/Field.Text remain `palette`, expanded becomes false, Field stays focused and identical; second press clears and re-expands; ordinary owner-background press still dismisses. In Fuju core `PopupLayer.DismissForPress()` consumes the owner press before dispatch to its children; public `PopupOptions` has no owner-subtarget exception, and public TextEditor clear configuration has no replacement callback. A safe future API needs an explicit per-popup owner-target opt-in, preserving ordinary outside dismissal and IME behavior; no product change was attempted. The separate public-host composition probe (`/tmp/fuju-search-ime-audit-20261204/search-ime.log`) keeps the same Field/focus and popup expanded during composition, but is not a native OS IME session. |

### Text fields — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/text-fields/overview),
[Specs](https://m3.material.io/components/text-fields/specs),
[Guidelines](https://m3.material.io/components/text-fields/guidelines),
[Accessibility](https://m3.material.io/components/text-fields/accessibility). All four tabs were rendered/read in Tcode
preview on 2026-12-03. The Guidelines page initially stalled on a token-table fetch; retry rendered the full content and
its chapters were then read.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Collect typed input in forms/dialogs. Two variants, Filled and Outlined, with the same behavior; choose for hierarchy and use each consistently by form region. Single-line, multiline and fixed-height text-area configurations have distinct overflow behavior. |
| Specs: geometry / color / type / states | Specs chapters: `Tokens & specs`, Filled and Outlined field anatomy/color/states/error states/measurements/configurations. Both are 56dp default/min height with 56dp target. Horizontal inset 16dp without icons, 12dp with; icons 24dp centered; icon/text gap 16dp; supporting/error/counter starts 4dp below container and counter gap 16dp. Floating labels, caret/input, supporting text, leading/trailing icon, prefix/suffix are separate slots. Enabled/hover/focus/disabled and empty/populated/error states are diagrammed; text uses on-surface/on-surface-variant/primary roles, with outline or surface-container-high by variant. |
| Specs: motion | Label moves from centered resting position to top when focused or populated; active indicator/stroke changes weight/color. The tabs read do not give transition duration/easing. |
| Guidelines: operation / placement / responsive | Chapters: `Usage`, `Outlined text fields`, `Choosing text fields`, `Anatomy`, `Containers`, `Label text`, `Adjacent label`, `Required text indicator`, `Input text`, `Prefix text`, `Suffix text`, `Supporting text & character counter`, `Error text`, `Error icon`, `Icons & images`, `Read-only fields`, `Adaptive design`, `Density`. Keep a visible concise single-line label; use prefix/suffix for context such as currency/unit/domain. Single-line text scrolls horizontally; multiline grows and wraps; web long responses should use fixed text-area. Replace supporting text with error text instead of appending and shifting layout. RTL moves icons/prefix/suffix to logical positions. In compact view fields may span width; larger layouts need flexible margins and a max-width context. Avoid density by default. |
| Accessibility: names / keyboard / focus / semantics | Chapters: `Use cases`, `Interaction & style`, `Keyboard navigation`, `Labeling elements`. Tab focuses enabled fields; label is the field's accessible name. Interactive trailing icons need action labels; decorative error icon still needs an error announcement. Prefix/suffix should be exposed with distinct ids/names; errors announced as alerts and included with supporting text in the right order. Field outline should meet 3:1 where needed. The official pages do not list text editing key bindings beyond Tab in this section. |
| Baseline / Expressive distinction | The reviewed pages present Filled and Outlined as the two variants, without a Baseline/Expressive availability split. No Expressive-specific variant is asserted. |
| Fuju mapping / implementation evidence | `MaterialTextField.cs:56–62,150–151` documents 56px minimum height, 280px reference width, 16px insets and 4px supporting gap. Pinned `TextField.kt:206–285` uses BasicTextField + error semantics; `TextFieldDefaults.kt:165–208,239–258` routes prefix/suffix and animates indicator color; `internal/TextFieldImpl.kt:141–160,207–285,319–` uses an input-state transition for label progress, conditionally composes affixes, and measures Cutout/Inside layouts for label/input/icons. The motion mechanisms are implementation references; official pages do not publish timings. |
| Fuju focused behavior/render result | Current preview.8 DLL passed all 26 `MaterialTextFieldTests` within the 62/62 grouped run. Coverage includes 48px icon slot, narrow dual affix, RTL, live typing plus IME composition, focus, error/supporting text, disabled focus, reduced-motion label settle and pixel/scene assertions. No screenshot saved; not every density/affix combination is covered. |

### Buttons — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/buttons/overview),
[Specs](https://m3.material.io/components/buttons/specs),
[Guidelines](https://m3.material.io/components/buttons/guidelines),
[Accessibility](https://m3.material.io/components/buttons/accessibility). All four tabs were read in the rendered Tcode
preview; tab labels and exact destinations were visible on the page.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Buttons present discrete actions. The site names default and toggle variants, optional leading icon, five color styles (elevated, filled, tonal, outlined, text), round/square shapes, and XS/S/M/L/XL sizes. Filled is for the primary/committing action; lower-emphasis treatments support secondary actions. |
| Specs: geometry / color / type / states | Specs chapters: `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `States`, `Shape morph`, `Measurements`, `Target areas`, `Corner sizes`, `Baseline tokens`. Baseline lists small/round/five color styles; Expressive adds XS/M/L/XL, square shape, toggle selection, and recommends 16dp small-button horizontal padding (24dp is marked not recommended). Overview gives 40dp default height and 20dp standard icon size. Specs says default/toggle color mappings differ; toggle has no text style. The token page documents enabled/disabled/hovered/focused/pressed states. XS and S icon-button targets must be at least 48×48dp. Expressive square corners are 12/12/16/28/28dp across XS/S/M/L/XL; pressed corners are 8/8/12/16/16dp. |
| Specs: motion | Expressive round buttons morph toward square on press; toggle buttons also change resting shape on selection, and an initially square toggle reverses that selected shape. No duration or easing value was captured from the official page in this pass. |
| Guidelines: operation / placement / responsive | Chapters: `Usage`, `Toggle buttons`, `Anatomy`, `Color styles`, `Adaptive design`. Place buttons at actions in dialogs, modals, forms, cards, toolbars, or related button groups. Preserve label-fit width; widths can stretch with responsive layout but must not clip text. Keep labels concise, sentence case, single line; icon is logically leading (right side in RTL). Use emphasis sparingly and distinguish primary from secondary actions. Toggle is for binary choices and should keep label lengths similar across states. |
| Accessibility: naming / keyboard / focus / target | Chapters: `Use cases`, `Interaction & style`, `Color contrast`, `200% text size`, `Rapid clicks`, `Keyboard navigation`, `Labeling elements`. Labels should match visible text; Tab focuses/navigates and Space or Enter activates. Maintain at least 3:1 contrast using the container for filled/elevated/tonal styles and label for outlined/text. Keep labels usable at enlarged text. XS/S icon targets are at least 48×48dp. The page notes a modified motion curve for rapid repeated activation, but gives no curve value here. |
| Baseline / Expressive distinction | The site marks S/round/default color set as baseline; additional sizes, square, toggle, and selected/pressed morph behavior are Expressive. Do not apply those additions to a Baseline comparison without labeling them Expressive. |
| Fuju mapping / implementation evidence | Public factory source: `MaterialButton.cs`, size/shape enums and style sources: `MaterialButtonSize.cs`, `MaterialButtonVariant.cs`, `MaterialButtonStyles.cs`; Gallery registration/page: `samples/MaterialGallery/MaterialGallery.cs` and `Pages.cs`. Pinned comparison files are `androidx/compose/material3/Button.kt`, `ButtonDefaults.kt` and the corresponding button token sources under the pinned 1.5.0 tree. Detailed source/test comparison is pending. |
| Fuju focused visual/interaction result | Preview.8 `ButtonTargetPointerEdges` and `ButtonSpaceKeyboard` passed 2/2: pointer/touch edge activation at 44/48 target geometry and Space activation. Earlier class batch covered 60 aggregate methods across four families. These focused cases are not a complete button-variant or official screenshot comparison. |

### Progress indicators — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/progress-indicators/overview),
[Specs](https://m3.material.io/components/progress-indicators/specs),
[Guidelines](https://m3.material.io/components/progress-indicators/guidelines),
[Accessibility](https://m3.material.io/components/progress-indicators/accessibility). All four tab labels and rendered
destinations were read in Tcode preview.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Use a progress indicator for ongoing work when progress is meaningful; official variants are linear and circular, with determinate and indeterminate behavior. Keep a consistent indicator type for the same process across a product. A wave is the expressive option for processes where that tone is appropriate. |
| Specs: geometry / color / type / states | Specs chapters: `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `Measurements`, `Baseline tokens`. Default track thickness is 4dp; configurable thickness and wavy shape are Expressive. The active indicator, track, and linear stop indicator are separate anatomy/color roles. Wavy geometry is described using amplitude and wavelength; exact diagram values were not transcribed in this pass. |
| Specs: motion | Guidelines state linear indeterminate motion travels leading to trailing; circular travels from the top clockwise by default. Active progress begins visibly, with a dot at low values where the segment is too short. Indeterminate active segment grows and shrinks along a fixed track. No duration/easing was stated in the pages read. |
| Guidelines: operation / placement / responsive | Chapters: `Usage`, `Anatomy`, `Active indicator`, `Stop indicator`, `Placement`, `Progress indicators in buttons`, `Responsive layout`, `Right-to-left languages`, `Large screens`. No indicator for instant work under 200ms; loading indicator for 200ms–5s; progress indicator for waits over 5s. Put linear indicators at a container edge and circular indicators centered in the loading element; use one indicator for a group. Mirror linear direction in RTL, not circular. Linear fills its host width, has at least 4dp end inset, and should not be used in elements below 40dp. Circular supports 24–240dp based on placement/breakpoint. |
| Accessibility: names / contrast / interaction | Chapters: `Use cases`, `Interaction & style`, `Labeling elements`. Expose a progress-bar role and an accessible label naming the process and affected content. Active/stop indicator contrast should reach 3:1; in a button use label/icon color for active progress and remove the track. A linear stop dot is required when track contrast is below 3:1. The reviewed page did not specify keyboard keys, focus treatment, or a general target-size rule; those remain unasserted here. |
| Baseline / Expressive distinction | Linear/circular, determinate/indeterminate and 4dp are baseline. Variable track thickness and wavy are shown as Expressive-only configurations. |
| Fuju mapping / implementation evidence | Public API `MaterialUI.LinearProgress/Circular/LinearWavy/CircularWavy` is in `MaterialProgress.cs:12–22`; Gallery registers progress. The node exposes `SetThickness`, `SetColors`, `SetStrokeCap`, `SetGap` and `SetStopSize`, the caller-facing subset of the pinned factories' `thickness`, `color`, `trackColor`, `strokeCap`, `gapSize`, `stopSize`, `amplitude`, `wavelength` and `waveSpeed`. Pinned comparison sources are `ProgressIndicator.kt`, `WavyProgressIndicator.kt`, defaults and tokens. CircularWavy builds the reference's rounded star as a `MaterialPolygon` (outer `CornerRounding(.35, .4)`, inner `Arc(.5)`), normalizes it, samples its cubics, and trims the active segment by arc length; the amplitude morphs the inner radius from the circle, and the wave rotates by one vertex with a matching segment offset so the arc starts where the plain circle does. The track stays the plain circular stroke, and its two gaps are placed from the active path's endpoints at their own radii, so the star's uneven arc length and radius do not skew them. The contour is rotated linearly by the wave phase and the active segment starts at a point interpolated at the plain circle's start angle; the determinate arc starts at 12 o'clock (`startAngle = 270`) and the indeterminate arc at 3 (`drawArc`'s 0 plus the global and additional rotations); the wavy form uses the same two starts. The indeterminate flat line draws its track before its active segments, so a short head is not covered. The wavy linear track is a straight stroke, as the official example draws the unloaded part; only the active part waves. The circular wave shifts by one vertex, one wavelength, per phase cycle: the painter had multiplied the phase by the vertex count, so the circular wave moved one wavelength per vertex per second, about nine times the reference's one wavelength per second. |
| Fuju focused visual/interaction result | `CircularWavyDeterminateArcLengthTrimHandlesZeroPartialAndOneProgress` covers zero/0.5/one with a rounded-wave inner share, half contour length and the 8px cap-inclusive track gap. `CircularWavyDeterminateDrawsOnlyItsProgressArc` checks that half progress spans about half the circle; the sweep conversion had been multiplied by 360 after it already returned degrees, which painted the whole ring for every value. `AnIndeterminateCircularIndicatorHasNoVisibleTrack` checks the source's transparent `circularIndeterminateTrackColor`. `CustomProgressColoursPaintTheActiveTrackAndStop` checks that custom roles replace primary and secondary-container, `WavyProgressAcceptsAmplitudeWavelengthAndSpeed` checks that zero amplitude flattens the wave and full amplitude restores it, `AWavyLinearIndicatorsTrackIsStraight` checks the unloaded part of a wavy line, `CircularWavyWaveMovesOneWavelengthPerSecond` checks the circular wave's shift, `AProgressIndicatorCanDropItsTrack` checks the in-button no-track form, and `ProgressSettingsValidateTheirMeasurements` checks the gap and stop-size bounds. `CircularWavyIndeterminateAdvancesTwoPhasesThenSettlesWithoutReducedMotionAllocations` covers moving frames, reduced-motion stillness and zero allocation after warmup. This is a sampled rounded polygon, not the reference's `RoundedPolygon` Morph between a circle polygon and a star; the curvature is close but not feature-matched. |

### Loading indicator — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/loading-indicator/overview),
[Specs](https://m3.material.io/components/loading-indicator/specs),
[Guidelines](https://m3.material.io/components/loading-indicator/guidelines),
[Accessibility](https://m3.material.io/components/loading-indicator/accessibility). All four tabs were rendered and
read in Tcode preview on 2026-12-03.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Added as an Expressive catalog component. Use for short, indeterminate work, typically 200ms–5s, pull-to-refresh, or visual status that does not become determinate. It can be contained or uncontained and shape/motion draws attention; never use as decoration. |
| Specs: geometry / color / type / states | Specs chapters: `Variants`, `Configurations`, `Tokens & specs`, `Anatomy`, `Color`, `Measurements`. Default size is 48dp and the visible shape container is 38dp. Uncontained uses primary; contained uses primary-container with on-primary-container indicator. The active indicator and optional circular container are distinct. |
| Specs: motion | Guidelines specify a looping morph through seven unique Material 3 shapes. The pages read here give no cycle duration/easing. It should not transition to determinate progress; when progress becomes knowable, use the determinate progress-indicator family instead. |
| Guidelines: operation / placement / responsive | Chapters: `Usage`, `Anatomy`, `Active indicator`, `Container (optional)`, `Placement`, `Responsive layout`, `Larger windows`, `Behavior`, `Pull-to-refresh`, `Threshold requirements`. Center over the loading page/container or in newly loading empty space. Use the optional contrasting container over content and with pull-to-refresh. Scale within 24–240dp while preserving the container/indicator ratio; reserve the largest sizes for large windows. Keep pull-to-refresh visible until its work and new content finish; reverse/cancel gesture past threshold cancels refresh. |
| Accessibility: naming / operation / contrast / target | Chapters: `Use cases`, `Interaction & style`, `Labeling elements`. Expose a progress-bar role and a purpose label that names process and affected content. Maintain 3:1 active-indicator contrast; the container itself need not hit 3:1. Pull-to-refresh must also have a one-pointer alternative such as a refresh action button. The read pages do not specify keyboard bindings, focus appearance, or a generic target size. |
| Baseline / Expressive distinction | The component and its contained/uncontained configurations are marked available in M3 Expressive and unavailable in the Baseline column. Do not label it as a Baseline progress variant. |
| Fuju mapping / implementation evidence | `MaterialLoadingIndicator` exposes determinate/indeterminate and contained/uncontained factories, and the node's `SetColors` takes `MaterialLoadingIndicatorColors` (shape, container and on-container roles), the caller-facing subset of the pinned factories' `color`, `containerColor`, `indicatorColor` and `containerShape` (a `MaterialPolygon`, circle when unset). The determinate default pair starts from the reference's 18°-rotated circle. Gallery entry `loading-indicator`; tests are in `MaterialLoadingIndicatorTests.cs`. Pinned implementation comparison: `LoadingIndicator.kt`, `LoadingIndicatorTokens.kt`, and shared shape sources under pinned Compose 1.5.0. |
| Fuju focused visual/interaction result | Preview.8 `LoadingDeterminateFrames`, `LoadingContainedColors`, `LoadingIndeterminateReducedMotion` passed 3/3 for determinate geometry, contained color roles, indeterminate and reduced-motion stable frames; `CustomLoadingColorsReplaceTheDefaultRoles` checks that custom roles replace the defaults, `AContainedLoadingIndicatorCanTakeACustomContainerShape` checks the pinned container-shape parameter, and `LoadingIndicatorsScaleToTheCallersSize` checks the official 24–240 scaling through the node's width and height. This verifies the implemented paths only; it does not establish all official variants or exact shape-morph matching. |

### Chips — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/chips/overview),
[Specs](https://m3.material.io/components/chips/specs),
[Guidelines](https://m3.material.io/components/chips/guidelines),
[Accessibility](https://m3.material.io/components/chips/accessibility). All four tabs were read in the rendered Tcode
preview on 2026-12-03.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Chips are contextual, grouped controls for assist/action, filtering, user-entered input, or product suggestions. Official variants: Assist, Filter, Input, Suggestion. They supplement the current task rather than replace persistent/major button actions. |
| Specs: geometry / color / type / states | Specs chapters are `Tokens & specs`, then each of Assist/Filter/Input/Suggestion with color, states, and measurements. All visible containers are 32dp high with 8dp corners and 18dp icons; icon/label spacing is 8dp. Horizontal padding is generally 16dp without icons, 8dp with icons. Input chip close target is at least 48dp. Color roles vary by kind and selected state; state diagrams include enabled, disabled, hovered, focused, pressed, and dragged. Labels use the same type treatment as buttons; guidelines cap them at 20 characters. |
| Specs: motion | The Specs tab enumerates hover/focus/press/drag and selected states but does not give a timing curve in the sections read. Guidelines say use ripple rather than elevation to indicate press. |
| Guidelines: operation / placement / responsive | Chapters include `Usage`, `Variants`, `Anatomy`, `Container`, `Label text`, leading/trailing slots, per-variant guidance, and `Placement`. Show chips as a set; sets may scroll horizontally. Filter sets may wrap, but over two rows should consider horizontal scroll. Assist chips appear contextually after primary content; filter chips can sit under search, and large filter sets can live in a side sheet. Input removal is required. In medium/expanded contexts trailing filter actions may open/remove; in compact contexts ensure the whole chip can perform the action if its trailing target is too small. |
| Accessibility: names / roles / keyboard / focus / target | Chapters: `Use cases`, `Interaction & style`, `Horizontal overflow`, `Avoid applying density by default`, `Keyboard navigation`, `Labeling elements`, `Multi-select`, `Drop-down list`, `Input chip remove action`, `Showing chip interactivity`. Role/label depend on kind: basic action chip as button; selectable filter as checkbox/radio; a two-action input chip exposes separate label and `Remove {label}` actions. Tab moves into enabled chip/group; arrows move among chips; Space/Enter activates/selects; Backspace/Delete removes focused input. A split remove action is a separate focus stop and needs a 48×48 CSS px target that does not overlap the primary action; guidance says an 88dp minimum chip width or 42dp label can provide room. Labels/outline should preserve 3:1 contrast. The reviewed docs specify pointer/touch behavior but no desktop hover-to-focus equivalence. |
| Baseline / Expressive distinction | The rendered pages identify the 2024 chip updates but do not label chip variants as a Baseline/Expressive availability table. Preserve the official four-type taxonomy; do not attribute a theme-based split without further evidence. |
| Pinned Compose comparison | `Chip.kt` `InputChip` accepts a `trailingIcon` composable slot (around lines 1184–1192); shared `ChipContent` invokes that composable inside a layout box (around lines 3355–3415). That slot alone does not impose a separate button, 48×48 target, or semantics; the official accessibility requirement is design guidance and must be implemented by the caller/component. Pinned token dimensions are in `tokens/ChipsTokens.kt`. |
| Fuju mapping / implementation evidence | `MaterialChip.cs:135–241` builds Input body and Remove as separate semantic/hit cells above one passive shell; `MaterialChipStyles.cs:40–46` supplies selected and disabled trailing roles. `MaterialChipTests.cs` focused isolated-snapshot suite passed 13/13, including target/accessibility bounds, pixels, pointer/keyboard, RTL, narrow layout, neighbor and disabled action isolation. |
| Confirmed Fuju delta / adaptation | The label-free minimum is 96px to fit two adjacent 48px actions. For “Recipient”, measured width is `label width + 56px`: 8px logical start inset and 48px trailing action cell; the glyph is centered with measured 15px label-to-icon and icon-to-shell-edge spacing. The overall width is 22px larger than the former label+34px layout, but the visible 32px shell stretches across and encloses the entire trailing cell; there is no shell-exterior blank tail. This is an explicit 8px desktop width-floor tradeoff versus the cited 88dp official minimum, while retaining the required separate target sizes. |
| Fuju focused visual/interaction result | Current Chip files plus tests were built in isolated HEAD `c93a53b` snapshot at `/tmp/fuju-chip-verify-c93a53b`; direct DLL run `FullyQualifiedName~MaterialChipTests` passed 13/13. Assertions measured two non-overlapping 48×48 bounds, 32px capsule covering both, centered 18×18 glyph, LTR/RTL and narrow-width layout, four remove-edge pointer clicks, Tab+Space, adjacent-button isolation, disabled semantics/actions, shell fill/stroke/radii pixels, selection intermediate shape and reduced-motion settling. This is isolated verification, not an integrated main-worktree suite. |

### App bars — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/app-bars/overview),
[Specs](https://m3.material.io/components/app-bars/specs),
[Guidelines](https://m3.material.io/components/app-bars/guidelines),
[Accessibility](https://m3.material.io/components/app-bars/accessibility). All four tabs were rendered/read in Tcode
preview 2026-12-03. The Overview calls this family “App bars”; the page document title calls it “Top app bar.”

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | App bars provide current-page context plus navigation and 1–2 essential actions. Current variants: Search app bar, Small, Medium flexible, Large flexible. Medium/large baseline are no longer recommended in Expressive; flexible forms add shorter height, larger/wrapping title, subtitle and richer content. |
| Specs: geometry / color / type / states | Specs chapters include `Variants`, `Baseline variants`, `Configurations`, `Text alignment`, `Tokens & specs`, `Anatomy`, `Search`, `Image`, `Filled trailing icon button`, `Subtitle`, `Color`, `Scroll states`, `Measurements`. Expressive adds centered text and flexible variants; small supports centered title. Container fills the window; on scroll it changes from surface to surface-container. Title roles vary by variant: Search body large, Small title large, Medium flexible headline medium, Large flexible display small. Subtitle types progress from label medium/large to title medium. Measurement diagrams are present; numeric height/padding values were not captured in this pass. |
| Specs: motion | Scroll state changes color fill, rather than adding a drop shadow. App bar may hide/reappear with scrolling. No transition duration/easing was stated in the tabs read. |
| Guidelines: operation / placement / responsive | Chapters include `Usage`, `Search app bar`, `Buttons in search app bar`, `Large screens`, `Anatomy`, `Container`, `Adding logos`, `Leading button`, `Headline`, `Subtitle`, `Trailing icon buttons`, `Adaptive design`, `Resizing`, `Presentation`, `Behavior`, `Scrolling`. Keep default height and full window width, straight corners, brief headline (at most two lines in flexible bars), 1–2 actions; overflow trailing actions at narrow widths. Flexible bars collapse on scroll. RTL mirrors leading/trailing roles. Search expands to fill available gap up to 312dp, then grows to at most half the available gap. |
| Accessibility: names / cursor / keyboard / focus | Chapters: `Use cases`, `Interaction & style`, `Touch`, `Cursor`, `Keyboard or switch`, `Initial focus`, `Color`, `Keyboard navigation`, `Labeling elements`. Put initial focus on leading button; Tab advances among controls, Space/Enter activates. Provide hover, ripple and visible focus indicator. Titles should be named from visible text with context as needed; icon buttons need action labels. Search text/container need 3:1 contrast. The page does not set a general touch-size value for app-bar controls. |
| Baseline / Expressive distinction | Baseline Medium/Large remain documented but are explicitly not recommended for Expressive; use Medium/Large Flexible. Search app bar, centered-text alignment, flexible title wrapping, and subtitle configurations are Expressive additions. |
| Fuju mapping / implementation evidence | `MaterialAppBar` exposes Small, MediumFlexible, LargeFlexible, dual-title and Search forms. Pinned `AppBar.kt:2830–2834` sets upper-title alpha through `TopTitleAlphaEasing`; `:2842–2867` places compact title in the top row; `:2868–2912` places expanded title/subtitle in a separately clipped lower row with alpha `1-f`, switching both rows' title semantics together at 0.5. `:3604` defines cubic Bézier `(.8,0,.8,.15)`. Fuju `MaterialAppBar.cs:54,129–135,152,230–250` uses the same curve, lower alpha `1-f`, clipped viewport and same 0.5 semantic switch; `MaterialAppBarAndTabTests.cs:173–230` tests semantics/clipping. Gallery registers App bars. |
| Fuju focused visual/interaction result | Current preview.8 DLL passed the grouped run's AppBar tests, including `DualTitleAppBarKeepsSlotsSeparateAndSwitchesOneAccessibleTitleAtHalfCollapse` across 240/280 widths and LTR/RTL; it verifies title/subtitle semantics switch at 0.5 and compact title avoids nav/actions. A new direct `Capture()` probe at 240/280px, LTR/RTL, and collapse 0/.25/.5/.75/1 estimates opacity by least-squares compositing red/blue glyph pixels against captured surface `(254,247,255)`, considering expanded pixels only inside the viewport. Results match across all four size/direction combinations: expanded red max alpha `1.000/.749/.498/0/0`; compact blue `0/.008/.046/.214/1.000`. Lower viewport bounds are 72/54/36/18/0px and expanded title y=88/70/52/34/16. At .75 the expanded node has nominal alpha .25 but its moving text lies fully outside the 18px viewport, so no visible pixels remain; the pinned bottom-row clip/alpha structure supports this geometry. At the visible sample points pixel estimates are within .01 of expanded `1-f`; compact samples follow the pinned easing within raster estimate. Official pages specify collapse behavior but publish no numeric alpha/easing. Probe source/output: `/tmp/fuju-search-ime-audit-20261204/Program.cs`, `appbar-alpha.log`. |

### Date pickers — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/date-pickers/overview),
[Specs](https://m3.material.io/components/date-pickers/specs),
[Guidelines](https://m3.material.io/components/date-pickers/guidelines),
[Accessibility](https://m3.material.io/components/date-pickers/accessibility). The four tabs and their rendered
destinations were observed in the Tcode preview page. Overview identifies three variants: Docked date picker, Modal
date picker, and Modal date input. It also explains that the older desktop picker name maps to the docked form and that
modal forms suit compact contexts.

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Choose a date or range in context. Keep docked calendar/date-entry and modal calendar/date-input forms distinct. The official page names three variants; the Fuju range API is an additional selection mode to map against those variants. |
| Specs: geometry / color / states | The rendered Specs sections are `Tokens & specs`, `Docked date picker`, `Modal date picker`, `Modal date input`, and `Element states`. Review component-specific token roles and dimensions separately for each variant; do not infer modal measurements from docked measurements. The figures/tokens need to be transcribed during the detailed implementation pass. |
| Specs: type / motion | The date-picker Specs page exposes configuration and state diagrams; detailed type and transition values remain to be transcribed. No numerical motion value is asserted in this first summary. |
| Guidelines: operation / placement / responsive | The rendered chapters are `Usage`, `Anatomy`, `Docked date picker`, `Modal date picker`, `Modal date input`, `Behavior`, `Month selection`, `Year selection`, `Date range selection`, `Compact breakpoint`, `Medium and expanded breakpoints`, `Selection`, `Appearing and disappearing`, and `Responsive layout`. The page places modal dialogs in compact contexts and text-field dropdowns in medium/expanded contexts; the docked picker supports text and calendar entry. |
| Accessibility: names / roles / operation / focus / target | The rendered chapters are `Use cases`, `Interaction & style`, `Date entry methods`, `Accessible date input`, `Optional Clear button`, `Affordance for keyboard shortcuts`, `Truncated labels & tooltips`, `Color contrast between dates`, `Keyboard navigation`, `Labeling elements`, and `Screen reader verbalizations`. The guidance calls for two date-entry routes, separate tab stops, keyboard shortcuts, labels/screen-reader output, adequate contrast, and 48×48 dp interactive targets. These are official touch-target guidance; Fuju desktop bounds must be reported as measured adaptation evidence, not silently equated to dp. |
| Baseline / Expressive | The pages read in this pass describe the component and responsive behavior but do not establish a Baseline-versus-Expressive variant split. Do not infer one from the repository's Expressive theme. |
| Fuju mapping / implementation evidence | Public APIs: `MaterialDatePicker`, `MaterialDatePickerDocked`, `MaterialDateRangePicker`, `MaterialDatePickerDialog`; Gallery entry: `date-picker`. Pinned Compose comparison sources are under `.md3-reference/androidx-material3/material3/src/commonMain/kotlin/androidx/compose/material3/` (`DatePicker.kt`, `DatePickerDialog.kt`, `DateRangePicker.kt`, associated `tokens/`). The exact source/test line references and side-by-side behavior assessment are deferred to picker Luna; this task must not alter picker implementation. |
| Fuju focused visual/interaction result | Pending picker Luna's current-head implementation validation. This official-page read is not a Fuju pass. |

### Time pickers — official tabs read 2026-12-03

**Official pages:** [Overview](https://m3.material.io/components/time-pickers/overview),
[Specs](https://m3.material.io/components/time-pickers/specs),
[Guidelines](https://m3.material.io/components/time-pickers/guidelines),
[Accessibility](https://m3.material.io/components/time-pickers/accessibility). Overview was newly rendered in Tcode
preview this batch; Specs/Guidelines/Accessibility were rendered by Picker Luna and their reported sections are cited
to the prior [implementation audit](tcode-thread://55760e4e-b3d6-451a-8505-7b9c41abb64b#37219).

| Dimension | Original design notes for Fuju review |
|---|---|
| Overview: purpose / variants | Select a specific hour/minute, optionally paired with day-of-week and multiple inputs. The rendered Overview lists inline, modal, and sheet presentation; scroll, dial, and input variants; 12/24-hour and horizontal/vertical layouts. The October 2026 Expressive update adds scroll picker and updates input/dial shape and color. Overview explicitly says only use for hours and minutes and keep selection easy on mobile. |
| Specs: geometry / color / type / states | Specs sections include `Variants`, `Tokens & specs`, `Dial`, `Input`, `Color`, `Measurements`, and Baseline token comparison. Expressive dial/input use Primary, Surface Container Lowest, Primary Container, On Primary Container, and On Surface Variant roles; Baseline tables include older Tertiary Container mappings. Exact official Expressive values were not transcribed as a complete table, so no unverified numeric measurements are asserted here. Current Expressive styling uses higher contrast for hour/minute fields and dial selector; AM/PM buttons use expressive shape/color/behavior and no “select time” label. |
| Guidelines: operation / placement / responsive | Rendered page guidance: expose a keyboard icon to switch dial/input; 12-hour dial displays only outer numbers. Dial is for modal presentation; inline examples should use input/scroll. In constrained layouts switch variant/layout rather than clip the dial. Invalid input should highlight the field and show supporting error text below. |
| Accessibility: names / keyboard / focus / semantics / target | Rendered page sections include `Use cases`, `Interaction & style`, `Initial focus`, `Keyboard navigation`, and `Labeling elements`. AM/PM and mode controls and dial digits need at least 48×48dp targets; initial focus goes to hour; AM/PM is a radio group operated with arrow keys. Provide meaningful hour/minute labels and announce selected state. |
| Baseline / Expressive distinction | Expressive adds scroll picker, updates dial/input shapes and colors, increases hour/minute and selector contrast, restyles AM/PM and removes the “select time” label. The page says Compose calls this styling “vibrant”; do not label Compose default tokens as official Baseline. |
| Fuju/pinned mapping and focused evidence | Public `MaterialUI.TimePicker` and `MaterialTimePickerDialog` cover dial and input. The 16 focused tests include invalid hour/minute messages exposed as accessible labels, retained editor focus, disabled confirmation until correction, and successful confirmation through the actual button. Errors use a polite live region and fade with the input mode. AM/PM visuals remain 52×34 with separate 52×48 hit targets. Coverage also includes keyboard/radio behavior, RTL, compact layout, motion and dialog drafts. |
| Confirmed gaps / scope | Scroll selection and explicit Expressive shape selection remain pending. The pinned Compose source provides `TimeScroll` with centered, cyclic `ScrollField` pages. Gallery's inline example opens in input mode and can still switch to the dial. Native screen reader announcements and touch hardware behavior remain unverified. |

## Next batches

Continue the official pages in directory order. Add a component summary immediately after reading a rendered page; link
the directory row to the summary anchor. Expand official variants into their own matrix rows as the Overview confirms
them. For every implemented family, add pinned Compose source/test references and focused Fuju evidence, and keep
`official guidance`, `pinned implementation`, and `Fuju desktop adaptation` distinct. Date/time implementation
findings will be incorporated from picker Luna without changing its code.

## Focused test execution log

2026-12-03 resource check before the run: `MemAvailable` 6,312,500 kB, swap free 2,791,396 kB; five 1-second
`vmstat` samples showed idle CPU 81–94%, and no sustained swap-in (one initial 2 kB/s sample, then zero). The test DLL
timestamp was 20:29 local, later than the audited source/test timestamps (latest relevant progress source 19:17 and
chip test source 17:37). No source was rebuilt in this documentation batch.

Command (serialized through the shared lock, direct managed test application, telemetry disabled):

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 \
flock -x /tmp/fuju-material-heavy-build.lock \
/home/snarrow/.dotnet/dotnet artifacts/bin/Fuju.Material.Tests/debug/Fuju.Material.Tests.dll \
  --filter 'FullyQualifiedName~MaterialButtonTests|FullyQualifiedName~MaterialChipTests|FullyQualifiedName~MaterialProgressTests|FullyQualifiedName~MaterialLoadingIndicatorTests' \
  --results-directory /tmp/fm-audit --show-test-results failed --output normal --progress off
```

Output: `total: 60; failed: 0; succeeded: 60; skipped: 0; duration: 1s 653ms`. These are headless tests across four
families, not a full visual audit; the grouped run did not report per-family counts. An initial `dotnet vstest` attempt
could not open its TCP test-platform socket under the sandbox and was aborted before executing tests; the direct
Microsoft.Testing.Platform DLL invocation above completed successfully.

2026-12-03 next batch resource check before tests: `MemAvailable` 6,919,612 kB and `SwapFree` 2,385,304 kB;
five 1-second `vmstat` samples showed idle CPU 81–93% with zero swap-in after the initial historical row. The current
test DLL timestamp was 20:29:15 local, later than the relevant test sources (latest 19:31:59), so no rebuild was
needed. Tests were direct-run serially while holding the shared lock, using .NET 11, telemetry off, and a short pipe
directory:

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 TESTINGPLATFORM_PIPE_DIRECTORY=/tmp/fuju-material-navigation-search-audit \
flock -x /tmp/fuju-material-heavy-build.lock \
/home/snarrow/.dotnet/dotnet artifacts/bin/Fuju.Material.Tests/debug/Fuju.Material.Tests.dll \
  --filter 'FullyQualifiedName~MaterialNavigationTests|FullyQualifiedName~MaterialAppBarAndTabTests|FullyQualifiedName~MaterialSearchBarTests|FullyQualifiedName~MaterialTextFieldTests' \
  --results-directory /tmp/fuju-material-navigation-search-audit --show-test-results failed --output normal --progress off --ansi off
```

Output: `total: 56; failed: 0; succeeded: 56; skipped: 0; duration: 1s 013ms`. The filter spans navigation bar and
drawer, tabs (and the AppBar tests in that combined class), docked Search, and TextField. This run reports only a
combined count, not per-class totals. A separate `MaterialNavigationRailTests` invocation on the same DLL passed
`total: 6; failed: 0; succeeded: 6; skipped: 0; duration: 429ms`. Across these invocations, 62 tests passed. The
tests assert pixel/bounds behavior in the headless renderer but do not save screenshots; source/test coverage does
not demonstrate every official variant.

The separate rail command was:

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 TESTINGPLATFORM_PIPE_DIRECTORY=/tmp/fuju-material-rail-audit \
flock -x /tmp/fuju-material-heavy-build.lock \
/home/snarrow/.dotnet/dotnet artifacts/bin/Fuju.Material.Tests/debug/Fuju.Material.Tests.dll \
  --filter 'FullyQualifiedName~MaterialNavigationRailTests' \
  --results-directory /tmp/fuju-material-rail-audit --show-test-results failed --output normal --progress off --ansi off
```

2026-12-03 action-family batch resource check: `nproc` reported 8; `MemAvailable` was 7,299,960 kB and `SwapFree`
2,234,580 kB. Five `vmstat` interval samples showed 82–93% idle CPU and no swap-in after the historical first
sample. At execution time the test DLL timestamp was 21:42:02 local, newer than the audited action test sources
(latest 15:03:35) and implementation sources (latest 15:03:35). The SDK/global.json upgrade was in progress, so no
build was run; this was a direct managed execution of the available workspace artifact. It used .NET at the absolute
path, disabled telemetry, a short pipe path, and the shared lock:

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 TESTINGPLATFORM_PIPE_DIRECTORY=/tmp/fuju-material-action-audit \
flock -x /tmp/fuju-material-heavy-build.lock \
/home/snarrow/.dotnet/dotnet artifacts/bin/Fuju.Material.Tests/debug/Fuju.Material.Tests.dll \
  --filter 'FullyQualifiedName~MaterialButtonGroupTests|FullyQualifiedName~MaterialSplitButtonTests|FullyQualifiedName~MaterialIconButtonTests|FullyQualifiedName~MaterialSegmentedButtonTests|FullyQualifiedName~MaterialFabTests|FullyQualifiedName~MaterialFloatingToolbarTests' \
  --results-directory /tmp/fuju-material-action-audit --show-test-results failed --output normal --progress off --ansi off
```

Output: `total: 46; failed: 0; succeeded: 46; skipped: 0; duration: 865ms`. A later status check in this turn saw
the DLL timestamp advance to 22:14:40; that later artifact was not run or compared to the SDK upgrade, so these
results refer only to the 21:42 artifact. The combined output does not split
counts by class. Tests exercise layout bounds, render pixels, input, semantics, RTL, disabled and reduced-motion cases
listed in the family rows. No screenshots were saved, and this run does not test every official variant or prove
pixel-for-pixel official-site matching. `git diff --check` passed for the reference files after this batch.

Preview.8 targeted supplemental evidence (2026-12-03): source/test artifacts were checked before counting these
results. `global.json` selected .NET SDK `11.0.100` and `Fuju.Sdk 0.1.0-preview.8`; current test DLL timestamp was
22:18:05, newer than the targeted source/test files. The verifier's logs in `/tmp/fuju-preview8-probe.451wwE/` show
10 unique passing methods across Badges, Cards, Checkboxes, Divider and Lists: 1 badge, 4 card, 2 checkbox, 1
divider and 2 list. `families.log` contains a first `DisabledClickableCard...` attempt with zero tests/exit 8 due to
the wrong UID selector; it is not counted as a failure, and `card-disabled.log` records the corrected 1/1 pass. The
remaining checkbox disabled case was separately run against the same current DLL under the shared lock:

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 TESTINGPLATFORM_PIPE_DIRECTORY=/tmp/fuju-preview8-checkbox \
flock -x /tmp/fuju-material-heavy-build.lock \
/home/snarrow/.dotnet/dotnet artifacts/bin/Fuju.Material.Tests/debug/Fuju.Material.Tests.dll \
  --filter 'FullyQualifiedName~DisabledCheckboxIgnoresPointerActivation' \
  --results-directory /tmp/fuju-preview8-checkbox --show-test-results failed --output normal --progress off --ansi off
```

Output: `total: 1; failed: 0; succeeded: 1; skipped: 0; duration: 494ms`. Before that run, resources were checked:
8 CPUs, `MemAvailable` 6,928,696 kB, `SwapFree` 781,356 kB; `vmstat` showed 76–82% idle over the four interval
rows with zero ongoing swap-in. This ten-test set is focused evidence for the named states and bounds; it does not
prove all variants or the entire official accessibility guidance. Probe/test result logs: `families.log`,
`card-disabled.log`; screenshots were not saved.

The verifier's `nav-tabs-textfields.log` records 11/11 passing methods against the same `Fuju.Material.Tests.dll`
path, `net11.0|x64`: Rail scroll retention (1), standard/short bar selection (1), modal drawer focus lifecycle (2),
tabs RTL/narrow clipping/keyboard scroll (3), and text-field icon/narrow affixes/RTL/error support (4). The file
records each selected method and 1/1 output. This confirms only those named behaviors; it does not establish every
rail/drawer/tab/field variant, official pixel equivalence, or full accessibility compliance. No screenshots were
saved. The app-bar/progress selected runs are in `targeted-tests.log` (three methods, each 1/1), with geometry
diagnostics in `appbar.log` and `wavy.log`; the probe's geometry and alpha limitations are documented in their rows.

Preview.8 supplemental action-family evidence (2026-12-03): `/tmp/fuju-preview8-probe.451wwE/action-family.log` contains
13/13 successful focused methods; `toolbar-vertical.log` contains a separate 1/1 success (14 total, zero failures).
The cases cover Button pointer/touch target edge and Space; ButtonGroup reduced motion; Segmented keyboard selection
semantics; IconButton size/width/target; SplitButton small targets and menu Escape; FAB menu Escape/action and staggered
focus traversal; toolbar scroll binding; Loading determinate frames, contained colors, and indeterminate/reduced motion.
An earlier class suite records ButtonGroup disabled coverage. The currently supplied focused logs do not themselves
contain a disabled ButtonGroup method. These narrow checks are not full variant compliance tests and saved no screenshot.
`AppBar` alpha remains unsampled as stated in its row.

Preview.8 focused evidence merged from `/tmp/fuju-preview8-probe.451wwE/radio-switch-slider-snackbar.log`:
8/8 passing methods against `Fuju.Material.Tests.dll` (`net11.0|x64`), no failures: Radio 1, Switch 2, Slider 2,
Snackbar 3. The log records each selected UID and pass output. Radio covers single selection, role/checked semantics,
and arrow movement; wrap, initial focus, and target were not tested. Switch covers 48px row height, RTL thumb, Space
activation, and Enter not activating. Slider covers discrete pointer/key/SetValue/disabled behavior and real RTL range
thumb drags; single-slider endpoint special cases and disabled pixels were not tested. Snackbar covers real timeout
queue progression, keyboard-operable indefinite action, dismissal and unmount; live-region announcements and animation
were not tested. These are bounded test results, not complete component or official-design conformance claims.

2026-12-04 Navigation/AppBar/Tabs/Search/TextField direct run against the available preview.8 artifacts:
the Fuju.Material.Tests.dll timestamp was 2026-12-03 23:39:37 and Fuju.Material.dll 23:39:22, both newer than the
target test sources (latest 19:31). SDK selection was .NET 11.0.100 / Fuju.Sdk 0.1.0-preview.8. No build was run.
Resources before execution: 8 CPU, MemAvailable 8,461,040 kB, SwapFree 1,124,100 kB; interval vmstat idle 79–84%,
no swap-in. Command and result:

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 TESTINGPLATFORM_PIPE_DIRECTORY=/tmp/fuju-navigation-text-audit.2 \
flock -x /tmp/fuju-material-heavy-build.lock \
/home/snarrow/.dotnet/dotnet artifacts/bin/Fuju.Material.Tests/debug/Fuju.Material.Tests.dll \
  --filter 'FullyQualifiedName~MaterialNavigationTests|FullyQualifiedName~MaterialNavigationRailTests|FullyQualifiedName~MaterialAppBarAndTabTests|FullyQualifiedName~MaterialSearchBarTests|FullyQualifiedName~MaterialTextFieldTests' \
  --results-directory /tmp/fuju-navigation-text-audit.2 --show-test-results all --output normal --progress off --ansi off
```

Output: `total: 62; failed: 0; succeeded: 62; skipped: 0; duration: 1s 490ms`. Search cases include public-host
outside dismissal, Escape/reopen, focus/query identity and resize 280→800→280. TextField cases include IME composition;
that grouped run does not itself exercise composition while the Search popup is open or sample AppBar alpha. Supplemental
preview.8 harness probes were then built/run separately against the same test output references. Resource gate before the
AppBar run: 8 CPU, MemAvailable 8,118,072 kB, SwapFree 1,106,920 kB; vmstat interval idle 79–85%, no swap-in. Build
command (shared lock, .NET 11 managed, no AOT/native):

```sh
flock -x /tmp/fuju-material-heavy-build.lock env DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 \
  DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER=1 /home/snarrow/.dotnet/dotnet \
  build /tmp/fuju-search-ime-audit-20261204/SearchImeProbe.csproj --no-restore -m:1 \
  -p:UseSharedCompilation=false -p:PublishAot=false -p:FujuNativeEnabled=false
DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1 \
  TESTINGPLATFORM_PIPE_DIRECTORY=/tmp/fuju-search-ime-audit-20261204/pipe \
  /home/snarrow/.dotnet/dotnet /tmp/fuju-search-ime-audit-20261204/bin/Debug/net11.0/SearchImeProbe.dll
```

Harness build succeeded with 0 warnings/errors. It referenced `artifacts/bin/Fuju.Material.Tests/debug/Fuju.Material.dll`
(2026-12-03 23:51:23), while `MaterialAppBar.cs` was 17:58 and `MaterialSearchBar.cs` 19:32, so the referenced preview.8
artifact postdates these component sources. Search's separate `search-ime.log` confirms composition update keeps the same
Field, focus and expanded popup while editor draft is `paletteあ` and committed query remains `palette`; CompositionEnd
restores editor/query to `palette`. Outside click and Escape each collapse results while retaining the same focused Field.
This exercises public host composition events, not a native OS IME session. AppBar's `appbar-alpha.log` samples actual
capture pixels inside the expanded viewport at 240/280px and LTR/RTL, collapse 0/.25/.5/.75/1. Against the captured
surface `(254,247,255)`, expanded red max alpha is `1.000/.749/.498/0/0`; compact blue is `0/.008/.046/.214/1.000`. Values
match across widths/directions; the expanded title has no visible pixels at .75 because its bounds are outside the 18px
remaining lower viewport. These are measured pixel estimates, not an official numeric requirement; the rendered M3 pages
do not publish alpha or easing values. This audit made no component-source or SDK edits and created no commit.
