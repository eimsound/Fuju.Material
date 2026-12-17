# Fuju.Material third-party notices

The Fuju.Material package contains Material 3 design tokens, translations and dynamic-colour algorithms derived from these Apache
License 2.0 projects. The package's `LICENSE` file contains the license text.

## AndroidX Compose Material 3 design tokens

Version 1.5.0, revision `919e948eaa351c590e7e6fc89d4014fad7a6e78c`.

Source: <https://github.com/androidx/androidx/tree/androidx-main/compose/material3>

The Material 3 colour roles, type scale, shape and elevation levels, motion, state-layer opacities, ripple geometry and
focus ring in this package are transcribed from the Compose Material 3 design-token and ripple sources. See
`MaterialTokens.md` for the relevant files. The menu pivot and exposed dropdown layout, matching and
interaction adapt `Menu.kt`, `ExposedDropdownMenu.kt` and `ExposedDropdownMenuSamples.kt`, copyright
The Android Open Source Project, licensed under the Apache License 2.0.

## Scrolling and motion

The scroll connections, gesture handling and settling logic adapt Compose Material 3 1.5.0
(`AppBar.kt`, `FloatingToolbar.kt`, `PullToRefresh.kt`, `BottomSheet.kt`, `SheetDefaults.kt`,
`WideNavigationRail.kt` and `carousel/Carousel.kt`) and [Compose Foundation](https://github.com/androidx/androidx/tree/androidx-main/compose/foundation)
1.12.0 (`AnchoredDraggable.kt`, `SnapFlingBehavior.kt` and `PagerSnapLayoutInfoProvider.kt`).
The app bar and carousel decay adapts `FlingCalculator.kt` and `SplineBasedDecay.kt`
from [Compose Animation](https://github.com/androidx/androidx/tree/androidx-main/compose/animation) 1.12.0.
The C# implementation works in logical pixels and evaluates the spline directly using Fuju's easing.
Copyright The Android Open Source Project, licensed under the Apache License 2.0.

## Localised control text

The tables in `Localization/Strings` adapt AndroidX Compose Material 3 1.5.0 (`material3-android`) and
Compose UI 1.12.0 (`ui-android`) resources from `res/values*/values*.xml`, and the Android 37 platform's
`frameworks/base/core/res/res/values*/strings.xml`. Copyright The Android Open Source Project,
licensed under the Apache License 2.0. The keys follow `internal/Strings.android.kt`. Android's numbered
arguments are named here. The tables also contain Fuju.Material's own accessibility names and messages.

## Material Color Utilities

Commit `dd62982dfdefdfc9232ce8d76e122fb1c6d188ae`.

Source: <https://github.com/material-foundation/material-color-utilities>

Copyright 2021–2025 Google LLC, licensed under the Apache License 2.0. The repository ships no `NOTICE` file.

The HCT/CAM16 solver, tonal palettes, contrast curves and the SPEC_2025 Expressive and TonalSpot dynamic-colour rules
for the phone platform in `src/Fuju.Material/Theme/` are C# translations of the Java implementation at this commit,
changed as each file's header says:

| File | Ported from |
| --- | --- |
| `MaterialHct`, `MaterialHctSolver`, `MaterialCam16`, `MaterialViewingConditions` | `java/hct/Hct.java`, `HctSolver.java`, `Cam16.java`, `ViewingConditions.java` |
| `MaterialColorMath`, `MaterialColorData` | `java/utils/MathUtils.java`, `java/utils/ColorUtils.java` and the constant tables of `HctSolver.java` and `Cam16.java` |
| `MaterialTonalPalette` | `java/palettes/TonalPalette.java` |
| `MaterialContrast` | `java/contrast/Contrast.java` |
| `MaterialContrastCurve`, `MaterialToneDeltaPair`, `MaterialDeltaConstraint`, `MaterialTonePolarity`, `MaterialDynamicVariant` | `java/dynamiccolor/ContrastCurve.java`, `ToneDeltaPair.java`, `TonePolarity.java`, `Variant.java` |
| `MaterialDynamicColor`, `MaterialColorSpec2025` | `java/dynamiccolor/DynamicColor.java`, `ColorSpec2025.java` |
| `MaterialDynamicScheme` | `java/dynamiccolor/DynamicScheme.java`, `ColorSpec2025.java`, `java/scheme/SchemeExpressive.java`, `SchemeTonalSpot.java` |

## AndroidX graphics shapes

Version 1.0.1. The rounded polygon construction, measuring and morphing in `src/Fuju.Material/Shapes/` — `MaterialPolygon`,
`MaterialPolygonCubic`, `MaterialMeasuredPolygon`, `MaterialFeatureMapping` and `MaterialPolygonMorph` — are adapted from
`RoundedPolygon.kt`, `PolygonMeasure.kt`, `FeatureMapping.kt`, `FloatMapping.kt` and `Morph.kt`, Copyright 2022–2024 The
Android Open Source Project, licensed under the Apache License 2.0.
Source: <https://github.com/androidx/androidx/tree/androidx-main/graphics/graphics-shapes>
