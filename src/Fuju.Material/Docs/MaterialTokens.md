# Material 3 Expressive values and their sources

This page records where the values of `src/Fuju.Material` come from. The design system is
[androidx.compose.material3 1.5.0](https://developer.android.com/jetpack/androidx/releases/compose-material3#1.5.0), source
revision `919e948eaa351c590e7e6fc89d4014fad7a6e78c`; the design authority is <https://m3.material.io/>. Dynamic
colour uses Material Color Utilities at commit `dd62982dfdefdfc9232ce8d76e122fb1c6d188ae`. The token file paths below
are relative to `compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/`, and
`material3-ripple/src/commonMain/kotlin/androidx/compose/material3/ripple/` for the ripple.

## Colours

`tokens/ColorLightTokens.kt`, `tokens/ColorDarkTokens.kt` and their palette `tokens/PaletteTokens.kt`. Each role is a
`ColorToken.Define` with the light value, the dark value and the system colour it takes in high contrast.

| Role | Light | Dark | High contrast role |
|---|---|---|---|
| primary | `#6750A4` | `#D0BCFF` | Highlight |
| onPrimary | `#FFFFFF` | `#381E72` | HighlightText |
| primaryContainer | `#EADDFF` | `#4F378B` | Highlight |
| onPrimaryContainer | `#4F378B` | `#EADDFF` | HighlightText |
| primaryFixed | `#EADDFF` | `#EADDFF` | Highlight |
| primaryFixedDim | `#D0BCFF` | `#D0BCFF` | Highlight |
| onPrimaryFixed | `#21005D` | `#21005D` | HighlightText |
| onPrimaryFixedVariant | `#4F378B` | `#4F378B` | HighlightText |
| secondary | `#625B71` | `#CCC2DC` | Highlight |
| onSecondary | `#FFFFFF` | `#332D41` | HighlightText |
| secondaryContainer | `#E8DEF8` | `#4A4458` | ButtonFace |
| onSecondaryContainer | `#4A4458` | `#E8DEF8` | ButtonText |
| secondaryFixed | `#E8DEF8` | `#E8DEF8` | ButtonFace |
| secondaryFixedDim | `#CCC2DC` | `#CCC2DC` | ButtonFace |
| onSecondaryFixed | `#1D192B` | `#1D192B` | ButtonText |
| onSecondaryFixedVariant | `#4A4458` | `#4A4458` | ButtonText |
| tertiary | `#7D5260` | `#EFB8C8` | Highlight |
| onTertiary | `#FFFFFF` | `#492532` | HighlightText |
| tertiaryContainer | `#FFD8E4` | `#633B48` | ButtonFace |
| onTertiaryContainer | `#633B48` | `#FFD8E4` | ButtonText |
| tertiaryFixed | `#FFD8E4` | `#FFD8E4` | ButtonFace |
| tertiaryFixedDim | `#EFB8C8` | `#EFB8C8` | ButtonFace |
| onTertiaryFixed | `#31111D` | `#31111D` | ButtonText |
| onTertiaryFixedVariant | `#633B48` | `#633B48` | ButtonText |
| error | `#B3261E` | `#F2B8B5` | Highlight |
| onError | `#FFFFFF` | `#601410` | HighlightText |
| errorContainer | `#F9DEDC` | `#8C1D18` | ButtonFace |
| onErrorContainer | `#8C1D18` | `#F9DEDC` | ButtonText |
| background | `#FEF7FF` | `#141218` | Window |
| onBackground | `#1D1B20` | `#E6E0E9` | WindowText |
| surface | `#FEF7FF` | `#141218` | Window |
| onSurface | `#1D1B20` | `#E6E0E9` | WindowText |
| surfaceVariant | `#E7E0EC` | `#49454F` | ButtonFace |
| onSurfaceVariant | `#49454F` | `#CAC4D0` | ButtonText |
| surfaceTint | `#6750A4` | `#D0BCFF` | Highlight |
| inverseSurface | `#322F35` | `#E6E0E9` | ButtonFace |
| inverseOnSurface | `#F5EFF7` | `#322F35` | ButtonText |
| inversePrimary | `#D0BCFF` | `#6750A4` | Highlight |
| outline | `#79747E` | `#938F99` | ButtonText |
| outlineVariant | `#CAC4D0` | `#49454F` | ButtonText |
| scrim | `#000000` | `#000000` | Transparent |
| surfaceBright | `#FEF7FF` | `#3B383E` | Window |
| surfaceDim | `#DED8E1` | `#141218` | Window |
| surfaceContainerLowest | `#FFFFFF` | `#0F0D13` | Window |
| surfaceContainerLow | `#F7F2FA` | `#1D1B20` | Window |
| surfaceContainer | `#F3EDF7` | `#211F26` | Window |
| surfaceContainerHigh | `#ECE6F0` | `#2B2930` | Window |
| surfaceContainerHighest | `#E6E0E9` | `#36343B` | Window |

The light values are `ColorScheme.kt`'s `expressiveLightColorScheme`: `lightColorScheme` with
`onPrimaryContainer = PaletteTokens.Primary30`, `onSecondaryContainer = PaletteTokens.Secondary30`,
`onTertiaryContainer = PaletteTokens.Tertiary30` and `onErrorContainer = PaletteTokens.Error30`, which is why those
four light values are tone 30 (`#4F378B`, `#4A4458`, `#633B48`, `#8C1D18`) rather than the baseline tone 10. The dark
values are the baseline `darkColorScheme`, because stable Compose has no `expressiveDarkColorScheme`; the Expressive
theme uses the dark baseline in dark mode. `MaterialColors` therefore holds the static Expressive desktop presets.

Material has no high-contrast palette of its own. The high-contrast column is ours: each role takes the system colour
that keeps its pair legible, following the pairing `onX` on `x` and the containers' use of `ButtonFace`/`ButtonText`.
`MaterialTheme.Expressive` returns the static high-contrast theme for `ThemeVariant.HighContrast`, so a desktop
application keeps the system's forced colours instead of an HCT palette.

### Dynamic Expressive schemes

`MaterialColorScheme.Expressive(seed, dark, contrast)` generates the 48 roles with Material Color Utilities'
`SchemeExpressive` at commit `dd62982dfdefdfc9232ce8d76e122fb1c6d188ae`, explicitly `SpecVersion.SPEC_2025` and
`Platform.PHONE`. The port is in `MaterialColorScheme`, `MaterialDynamicColor`, `MaterialHct` and `MaterialColorMath`;
the role definitions are `ColorSpec2025`'s, including its palette hues/rotations and its tone-delta and contrast rules.
`MaterialTheme.Expressive(seed, variant, contrast)` applies the generated roles to a `Theme` and updates the core's
window and text tokens as well, so `AppTheme` windows, `.Theme(...)` subtrees and high-contrast fallback keep working.

The exact role vectors were generated by compiling and running the pinned Java source at SPEC_2025/PHONE and compared
with the C# implementation for seeds `#6750A4`, `#4285F4`, `#FF0000`, `#00FF00`, `#000000` and `#FFFFFF`, in light and
dark, at contrast -1, 0, 0.5 and 1: all 2,304 ARGB role values match. `MaterialColorSchemeTests` pins representative vectors
and the four corrected static values. The static presets remain available alongside the generator; generating a
dynamic scheme does not change `MaterialColors`.

## Typography

`tokens/TypeScaleTokens.kt` and `tokens/TypefaceTokens.kt`. Every role uses the platform's interface sans
(`FontFamily.System`), as Compose's `FontFamily.SansSerif` is the platform's sans. Sizes and line heights are in logical
pixels. Weights are `FontWeight` values. The last two columns give the tracking in sp from `TypeScaleTokens.kt`.
Each role divides its tracking by its size to set `TextStyle.LetterSpacing` in ems.

| Role | Size | Line height | Weight | Emphasized weight | Tracking | Emphasized tracking |
|---|---|---|---|---|---|---|
| displayLarge | 57 | 64 | 400 | 500 | -0.2 | 0 |
| displayMedium | 45 | 52 | 400 | 500 | 0 | 0 |
| displaySmall | 36 | 44 | 400 | 500 | 0 | 0 |
| headlineLarge | 32 | 40 | 400 | 500 | 0 | 0 |
| headlineMedium | 28 | 36 | 400 | 500 | 0 | 0 |
| headlineSmall | 24 | 32 | 400 | 500 | 0 | 0 |
| titleLarge | 22 | 28 | 400 | 500 | 0 | 0 |
| titleMedium | 16 | 24 | 500 | 700 | 0.2 | 0.15 |
| titleSmall | 14 | 20 | 500 | 700 | 0.1 | 0.1 |
| bodyLarge | 16 | 24 | 400 | 500 | 0.5 | 0.15 |
| bodyMedium | 14 | 20 | 400 | 500 | 0.2 | 0.25 |
| bodySmall | 12 | 16 | 400 | 500 | 0.4 | 0.4 |
| labelLarge | 14 | 20 | 500 | 700 | 0.1 | 0.1 |
| labelMedium | 12 | 16 | 500 | 700 | 0.5 | 0.5 |
| labelSmall | 11 | 16 | 500 | 700 | 0.5 | 0.5 |

## Shape

`tokens/ShapeTokens.kt`: `extraSmall` 4, `small` 8, `medium` 12, `large` 16, `largeIncreased` 20, `extraLarge` 28,
`extraLargeIncreased` 32, `extraExtraLarge` 48, `cornerNone` 0. They are `MetricToken`s.

`cornerFull` is a circle or a pill, not a length. Fuju's renderer clamps corner radii proportionally when they exceed
the shape, so `MaterialCorners.Full` is 999, which is half the shortest side for any component less than 1998 logical
pixels across: a pill on a button and a circle on a square. That value is ours.

Fuju has a token only for rounding every corner. A shape that rounds some corners, such as the filled text field's
rounded top, writes its `CornerRadii` values in `Style.CornerRadius`; it cannot take a `MetricToken`.

## Elevation

`tokens/ElevationTokens.kt`: level 0 is 0, level 1 is 1, level 2 is 3, level 3 is 6, level 4 is 8 and level 5 is 12
logical pixels. They are `MetricToken`s. In Compose the level is a length handed to the platform's shadow; Fuju's own
shadow tokens (`ElevationToken`) cannot be defined outside the core, so this package exposes the levels as lengths and
leaves the shadow recipe to the control. Material surfaces mostly separate themselves by surface-container tone.

A surface, card or FAB drawn as a polygon casts its shadow from the polygon, as `Surface.kt` hands its shape to
`graphicsLayer(shadowElevation)`: the outline, 1 pixel smaller and moved down, blurred with the Gaussian Fuju's style
shadow uses for the same `Shadow`, so it matches a rounded control at the same level. It is not cut out under the
control, as Android's platform shadow is not. It moves between the levels of the control's states as
`internal/Elevation.kt` and `Card.kt` do: the most recent interaction decides, a new state comes in over 120 ms, a return to
rest leaves over 150 ms, or 120 ms from hover, and a disabled control snaps. A style shadow cannot tell which state it
leaves, so a rounded control leaves every state over 150 ms.

## Motion

`tokens/ExpressiveMotionTokens.kt`, `tokens/StandardMotionTokens.kt` and `tokens/MotionTokens.kt`.

| Spring | Stiffness | Damping ratio |
|---|---|---|
| spatial default | 380 | 0.8 |
| spatial fast | 800 | 0.6 |
| spatial slow | 200 | 0.8 |
| effects default | 1600 | 1 |
| effects fast | 3800 | 1 |
| effects slow | 800 | 1 |

The durations are short 50/100/150/200 ms, medium 250/300/350/400 ms, long 450/500/550/600 ms and extra long
700/800/900/1000 ms. The easing curves are standard `cubic-bezier(0.2, 0, 0, 1)`, standard accelerate
`(0.3, 0, 1, 1)`, standard decelerate `(0, 0, 0, 1)`, emphasized `(0.2, 0, 0, 1)`, emphasized accelerate
`(0.3, 0, 0.8, 0.15)`, emphasized decelerate `(0.05, 0.7, 0.1, 1)`, legacy `(0.4, 0, 0.2, 1)`, legacy accelerate
`(0.4, 0, 1, 1)`, legacy decelerate `(0, 0, 0.2, 1)` and linear `(0, 0, 1, 1)`.

## State layers

`tokens/StateTokens.kt`: hover 0.08, focus 0.10, pressed 0.10, dragged 0.16. `tokens/FilledButtonTokens.kt`: disabled
content 0.38 and disabled container 0.10. A layer is the content colour at that alpha, multiplied by the colour's own
alpha and composited over the pixels underneath; it is never an opaque blend.

## Ripple

`material3-ripple/src/commonMain/.../RippleAnimation.kt` and `.../Ripple.kt`.

- Radius: from `max(width, height) * 0.3` to `distance((0, 0), (width, height)) / 2 + 10` logical pixels for a bounded
  ripple, over 225 ms with Compose's `FastOutSlowInEasing` `(0.4, 0, 0.2, 1)`.
- Origin: the press point, moving linearly to the component's centre over the same 225 ms.
- Alpha fades in linearly over 75 ms. If released before expansion completes, the ripple finishes growing at full
  alpha. It then fades out linearly over 150 ms. The ripple uses the content colour at
  `contentAlpha * 0.10 * animatedAlpha`.
- The feedback is clipped to the current shape, its rounded rectangle or its polygon, as `Surface.kt` clips the
  clickable to `shape`. A hit-test-transparent canvas draws the ripple, state layer and focus ring above the content.
  The disabled container fill is drawn below the content.

## Focus

`material3-ripple/src/commonMain/.../Ripple.kt`, `RippleDefaults` and `RippleThemeConfiguration`.

- The hover layer enters and exits linearly in 15 ms. The opacity focus layer enters in 45 ms and exits in 15 ms.
  The most recent applicable interaction owns the state layer.
- `MaterialRipple` uses a two-stroke inset ring for visible keyboard focus by default. The outer stroke uses
  `Secondary`, inset 0 and width 2. The inner stroke uses `OnSecondary`, inset 1 and width 3. Fast spatial motion
  animates entry and fast effects animates exit. `MaterialFocusIndicator.Opacity` selects Compose's 0.10 focus layer.
- Reduced motion brings the feedback animations to their endpoints immediately.

## Common buttons

The [button specifications](https://m3.material.io/components/buttons/specs), `Button.kt` and the five
size token files from `ButtonXSmallTokens.kt` through `ButtonXLargeTokens.kt` supply the dimensions. The button reserves a
48 logical pixel minimum input target. Its painted surface uses the height below at normal text size, and the
momentary button has a 58 logical pixel minimum width from `ButtonDefaults.MinWidth`.

| Size | Height | Horizontal inset | Vertical inset | Icon | Icon gap | Square radius | Pressed radius | Outline | Type |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| Extra small | 32 | 12 | 6 | 20 | 4 | 12 | 8 | 1 | Label Large |
| Small | 40 | 16 | 10 | 20 | 8 | 12 | 8 | 1 | Label Large |
| Medium | 56 | 24 | 16 | 24 | 8 | 16 | 12 | 1 | Title Medium |
| Large | 96 | 48 | 32 | 32 | 12 | 28 | 16 | 2 | Headline Small |
| Extra large | 136 | 64 | 48 | 40 | 16 | 28 | 16 | 3 | Headline Large |

Extra small takes its 12-pixel inset and 4-pixel icon gap from the specifications and the values consumed by
`ButtonDefaults`. Those values differ from the 16 and 8 in `ButtonXSmallTokens.kt`. The round shape uses half the
visual height. Material button styles take their colour assignments from the individual button tokens and the
checked assignments from `ToggleButton.kt` and its defaults. The momentary morph uses default effects and the
toggle morph uses fast spatial.

The shadow transition uses `internal/Elevation.kt` for the 120 ms incoming timing and 150 ms outgoing timing.
Fuju applies the outgoing motion when hover returns to rest and animates when a disabled button is re-enabled.
The two-layer ambient and directional shadow is Fuju's rendering of the reference elevation levels.

## Text fields

`TextFieldDefaults.kt` and `internal/TextFieldImpl.kt` set the standard 56 logical pixel minimum container height,
280 default width, 16 horizontal inset and 4 supporting-text gap. `OutlinedTextField.kt` uses 4 logical pixels of
cutout padding on either side of the label. `FilledTextFieldTokens.kt` and `OutlinedTextFieldTokens.kt` supply the
resting and focused boundary widths, label styles and colour roles. The default filled colour resolver uses
`SurfaceContainerHighest` for the disabled container as well as the enabled container.

The label interpolates from Body Large to Body Small using the Expressive fast spatial spring.
In `TextFieldImpl.kt` the placeholder enters with slow effects and exits with fast effects. Fuju's editor
shows its placeholder as soon as the floating label clears the input row and hides it on blur if the label
will expand. The label colour and the prefix and suffix opacity use fast effects.
The editor and its text remain in place while the label and cutout animate. The field reserves the prefix and suffix space in both label positions so the caret stays in place when the
affixes fade.

`TextFieldDefaults.kt` supplies the optional rounded shape with 12 logical pixel corners and the tonal colours.
The tonal filled field has a transparent indicator and uses `SurfaceContainer` at rest. The tonal outlined field uses
`OnPrimary` fill and `OutlineVariant` border at rest. Both use `ErrorContainer` fill in error. The selection uses the
resolved `Primary` role at 0.4 opacity, including under a generated colour scheme.

## Exposed dropdowns and menus

`ExposedDropdownMenu.kt` supplies the anchor width and 16 dp horizontal item padding. The editable
dropdown follows `EditableExposedDropdownMenuSample` in `ExposedDropdownMenuSamples.kt` for Body Large
labels and underlined matches. The classic menu in `Menu.kt` has 8 dp vertical padding and a 48 dp
minimum row height. `calculateMaxHeight` reserves the 48 dp `MenuVerticalMargin` above or below the
field when fitting the editable menu to the visible part of the window.

`Menu.kt`'s `calculateTransformOrigin` uses the middle of the overlap on each axis, or the nearest
edge if the anchor and menu do not overlap on that axis. The menu scales from 0.8 to 1 as its opacity
goes from 0 to 1, reversing on dismissal.

## Search

`SearchBar.kt`, `SearchBarDefaults`, `AppBarWithSearchImpl`, `FullScreenSearchBarLayout` and
`DockedSearchBarLayoutImpl`, with `tokens/SearchBarTokens.kt` and `tokens/SearchViewTokens.kt`.

| Part | Values |
|---|---|
| Field | 56 dp high, 28 dp corner, 4 dp icon offset, BodyLarge, OnSurface text and leading icon, OnSurfaceVariant trailing icon |
| App bar | Surface and SurfaceContainerHigh become SurfaceContainer and SurfaceContainerHighest past 1% overlap. Only the outer surface animates, with DefaultEffects. |
| Full screen | 8 dp above and below the field, Outline divider, SlowSpatial out and DefaultSpatial back |
| Contained | SurfaceContainerHigh field over SurfaceContainerLow, 8 dp at the sides, 4 dp above, 8 dp below, FastSpatial both ways |
| Docked | 240 dp minimum within two thirds of the window height. The separate dropdown uses half the window, a 2 dp gap and a 12 dp corner. |

## Date picker

The single and range calendar, year selection, localized text entry, docked popup and modal dialog follow the
`DatePicker.kt`, `DateRangePicker.kt`, `DatePickerDialog.kt` and date-picker token sources in AndroidX Compose Material 3
1.5.0. Calendar constraints and draft commit/cancel are exposed as caller-owned Fuju state. Desktop popup placement,
focus and dismissal use Fuju's public popup and overlay APIs. The regional first day and weekday headings follow
`internal/CalendarModelImpl.android.kt`. The numeric editor follows `datePatternAsInputFormat` in
`internal/CalendarModel.kt` and `DateInputTextField` in `DateInput.kt`. Fuju supplies the Gregorian patterns.
The package's tables follow `internal/Strings.android.kt`. Their sources are listed in `THIRD-PARTY-NOTICES.md`.

## Loading indicator

`LoadingIndicator.kt` supplies the 48 logical pixel container, 38 pixel active shape, progress intervals, global
rotation, shape order and spring timing. The polygon profiles are based on AndroidX Compose Material 3's
`MaterialCorners.kt`; rounded polygon corner construction follows `androidx.graphics:graphics-shapes` 1.0.1
`RoundedPolygon.kt` (Apache-2.0, Copyright 2022–2024 The Android Open Source Project). Fuju samples the morph into a
fixed polygon path for allocation-free desktop frames, so a few intermediate contours differ from Compose's
continuous rounded-polygon rendering.

## Scrollbars

`Scrollbar.kt` supplies the non-interactive scrollbar. The default thumb uses Outline at 70 percent
opacity over a transparent track. The track is 4 logical pixels wide with a 2 pixel inset at either
end. The thumb spans at least 24 pixels and normally at most 90 percent of the track. After 400 ms
without movement the bar fades over 250 ms on the legacy easing curve.

## Pull to refresh

`PullToRefresh.kt` supplies the 80 logical pixel threshold, 0.5 drag multiplier and overpull tension.
The classic indicator draws a 16 pixel arrow or spinner with a 2.5 pixel stroke in a 40 pixel circle
at elevation level 2. The Expressive indicator uses the 48 pixel contained loading indicator, with
up to a half turn of extra rotation beyond the threshold. Both crossfade on the default effects spring.

## Time picker

`tokens/TimePickerTokens.kt` defines a 256 logical pixel clock face, 48 pixel selector handle, 2 pixel selector track,
8 pixel centre marker, 96 by 80 pixel hour/minute segments and 52 by 80 pixel vertical period selector. The dial uses
`SurfaceContainerHighest`, `Primary` and `OnPrimary`; selected time segments use `PrimaryContainer` and
`OnPrimaryContainer`; selected AM/PM uses `TertiaryContainer` and `OnTertiaryContainer`. `MaterialTimePickerTokens`
aliases these roles with explicit system high-contrast mappings. `MaterialTimePickerState` stores canonical 24-hour
time. A mounted picker tracks its own partial input and preserves the last valid time during an invalid edit.
Clock selection follows `TimePicker.kt`, `rememberTimePickerState`. The input fields and wheels keep their
left-to-right order as in `TimeInputImpl` and `TimeScrollImpl`.

## Copyright

The token values and the ripple and focus algorithms recorded here are from AndroidX Compose Material 3,
Copyright (C) 2021 The Android Open Source Project, licensed under the Apache License 2.0
(<https://www.apache.org/licenses/LICENSE-2.0>), the same licence as Fuju. The package description names the source.
