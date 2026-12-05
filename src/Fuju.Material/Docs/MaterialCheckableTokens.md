# Material 3 checkable controls

The component values are compared against androidx.compose.material3 1.5.0 at AndroidX revision
`919e948eaa351c590e7e6fc89d4014fad7a6e78c`. The owning Kotlin files in the local source corpus are `Checkbox.kt`,
`RadioButton.kt`, `Switch.kt`, and `tokens/CheckboxTokens.kt`, `tokens/RadioButtonTokens.kt`,
`tokens/SwitchTokens.kt`, and `tokens/StateTokens.kt`.

- Checkbox: 18 dp container, 2 dp outline, 2 dp corners, 40 dp state layer, check path points (0.25, 0.5),
  (0.4, 0.65), and (0.75, 0.3). The uncheck transition delays its snap by 100 ms. The selected container is
  Primary / OnPrimary; the unchecked outline is OnSurfaceVariant; disabled selected fill is OnSurface at 38% with
  Surface mark; unchecked disabled outline is OnSurface at 38%.
- Radio button: 20 dp icon, 2 dp stroke, 12 dp dot, 40 dp state layer. Selected and unselected colors are Primary and
  OnSurfaceVariant; both disabled colors are OnSurface at 38%. Dot motion uses the fast spatial motion scheme.
- Switch: 52 by 32 dp track, 2 dp outline, 16 dp unchecked handle, 24 dp selected or icon handle, 28 dp pressed
  handle, 40 dp thumb state layer. The selected track/handle are Primary/OnPrimary; unselected track/outline/handle
  are SurfaceContainerHighest/Outline/Outline. Disabled track opacity is 12%. The handle uses the fast spatial
  motion scheme and the standard/inset focus indication follows the Material ripple configuration.
- `MaterialUI.SwitchWithIcon` exposes the source-supported selected-thumb-content configuration. The pinned Switch API
  does not expose separate expressive size or shape variants.

The 48 dp minimum target is from Compose's minimum interactive component sizing. On Fuju desktop this becomes a
48 logical-pixel target for pointer, keyboard, and assistive activation alike; this is the package's desktop choice.
The site pages `m3.material.io/components/{checkbox,radio-button,switch}` govern if they differ from the pinned code.
