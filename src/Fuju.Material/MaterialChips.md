# Material chips

`MaterialChip` provides Assist, Filter, Input and Suggestion chips. Flat chips use the Material outline; selected
Filter and Input chips use the secondary-container fill and no outline. `ElevatedAssist`, `ElevatedFilter` and
`ElevatedSuggestion` use the surface-container-low fill and desktop shadow. Filter and Input take state readers and
writers and expose a CheckBox role with a checked value. Input removal is a separate button action; the body toggles
selection and the remove action does not invoke it.

The component dimensions and roles come from the local androidx.compose.material3 1.5.0 corpus:
`material3/src/commonMain/kotlin/androidx/compose/material3/Chip.kt`, `tokens/ChipsTokens.kt`, and the Assist, Filter,
Input and Suggestion chip token files. The anatomy is a 32 px minimum height, Label Large text, 8 px horizontal content
insets, 18 px icons and the token file's component-specific role colours and outline. Filter and Input chips use the
Expressive selected full shape and the shared medium unselected shape; the pressed state uses the shared small shape.

Filter and Input morph between those shapes with `Animated<CornerRadii>` and Material's `SpatialFast` spring (stiffness
800, damping ratio 0.6), matching Compose Material3 1.5.0's `FastSpatial` assignment in `SelectableChip`. The surface
corner radius and ripple clipping read the same tracked value. Reduced motion settles the morph on the next frame.
Fuju runs on desktop renderers. Compose sends elevation to Android's platform shadow; Fuju's elevated variants draw its
two-layer desktop shadow approximation. Shape and removal-target behavior remain layout stable. Text, state, keyboard
activation, accessibility, high contrast and RTL use Fuju's public core behavior and design tokens.
