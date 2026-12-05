# Icon buttons

Icon button variants, shapes, interaction states and accessibility follow the [Material 3 icon button specs](https://m3.material.io/components/icon-buttons/specs)
and [guidelines](https://m3.material.io/components/icon-buttons). The implementation reference is
[AndroidX Compose Material 3 1.5.0 `IconButton.kt`](https://github.com/androidx/androidx/blob/919e948eaa351c590e7e6fc89d4014fad7a6e78c/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/IconButton.kt).

The pinned AndroidX token files provide this verified geometry (all values in logical dp):

| Size | Height | Icon | Narrow inset (each side) | Uniform inset (each side) | Wide inset (each side) | Square radius | Pressed radius | Outline |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Extra small | 32 | 20 | 4 | 6 | 10 | 12 | 8 | 1 |
| Small | 40 | 24 | 4 | 8 | 14 | 12 | 8 | 1 |
| Medium | 56 | 24 | 12 | 16 | 24 | 16 | 12 | 1 |
| Large | 96 | 32 | 16 | 32 | 48 | 28 | 16 | 2 |
| Extra large | 136 | 40 | 32 | 48 | 72 | 28 | 16 | 3 |

Each visual container width is the icon size plus twice the selected horizontal inset. Round shape is full. For toggle
shapes, checked round is the size's `SelectedContainerShapeRound`; checked square is full. Outline width follows each
size token. These values are in `XSmallIconButtonTokens.kt` through `XLargeIconButtonTokens.kt`; selected and
pressed shapes are also recorded there. Container and content roles, disabled opacities, and selected/unselected
assignments follow `StandardIconButtonTokens`, `FilledIconButtonTokens`, `FilledTonalIconButtonTokens`, and
`OutlinedIconButtonTokens`; `IconButtonDefaults.kt` is the resolver for the default versus vibrant and toggle variants.

Compose uses a 48dp minimum interactive size. Fuju keeps the full 48-pixel input target for pointer and keyboard input
because its public node layout has one hit area for every modality; this is the desktop choice. The visual stays at its
selected container dimensions. Pressed and selected shapes animate with `DefaultEffects` (the pinned resolver chooses
that motion to prevent bounce). The current shape drives the ripple clip. `MaterialRipple` supplies Fuju's mouse, focus,
and reduced-motion feedback.
