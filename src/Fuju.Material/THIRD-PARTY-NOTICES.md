# Fuju.Material third-party notices

The Fuju.Material package contains Material 3 design tokens and dynamic-colour algorithms derived from these Apache
License 2.0 projects. The package's `LICENSE` file contains the license text.

## AndroidX Compose Material 3 design tokens

Version 1.5.0, revision `919e948eaa351c590e7e6fc89d4014fad7a6e78c`.

Source: <https://github.com/androidx/androidx/tree/androidx-main/compose/material3>

The Material 3 colour roles, type scale, shape and elevation levels, motion, state-layer opacities, ripple geometry and
focus ring in this package are transcribed from the Compose Material 3 design-token and ripple sources. See
`MaterialTokens.md` for the relevant files.

## Material Color Utilities

Commit `dd62982dfdefdfc9232ce8d76e122fb1c6d188ae`.

Source: <https://github.com/material-foundation/material-color-utilities>

The HCT/CAM16 solver, tonal palettes, contrast curves and SPEC_2025 Expressive dynamic-colour rules in this package
are ported from the Java implementation at this commit. See `MaterialTokens.md` for the relevant files.

## AndroidX graphics shapes

Version 1.0.1. The rounded polygon construction, measuring and morphing in `src/Fuju.Material/Shapes/` — `MaterialPolygon`,
`MaterialPolygonCubic`, `MaterialMeasuredPolygon`, `MaterialFeatureMapping` and `MaterialPolygonMorph` — are adapted from
`RoundedPolygon.kt`, `PolygonMeasure.kt`, `FeatureMapping.kt`, `FloatMapping.kt` and `Morph.kt`, Copyright 2022–2024 The
Android Open Source Project, licensed under the Apache License 2.0.
Source: <https://github.com/androidx/androidx/tree/androidx-main/graphics/graphics-shapes>
