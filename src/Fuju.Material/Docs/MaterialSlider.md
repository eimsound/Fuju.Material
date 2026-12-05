# Material sliders

`MaterialSlider.Create` makes a horizontal slider, `MaterialSlider.CreateVertical` a vertical one, and
`MaterialSlider.Range` a horizontal range slider with independently accessible start and end thumbs. Each of them is
continuous (`steps: 0`) or discrete. Values are clamped to the declared range; discrete interactions snap to the
endpoints and evenly spaced interior stops, and the range thumbs cannot cross, staying at least one discrete interval
apart when steps are present.

The geometry follows [Material slider specs](https://m3.material.io/components/sliders/specs),
[guidelines](https://m3.material.io/components/sliders/guidelines) and
[accessibility](https://m3.material.io/components/sliders/accessibility), and Compose Material 3 Expressive
`SliderTokens.kt` and `Slider.kt`:

- a 16 dp active and inactive track with the full 8 dp corner at the track's own ends, and Compose's 2 dp inside
  corner (`TrackInsideCornerSize`) at an end that faces a handle;
- the inactive track breaks off 8 dp — half a handle plus the 6 dp `ActiveHandleLeadingSpace` gap — either side of a
  handle, so the surface shows through the gap rather than the track colour;
- a 4 by 44 dp pill handle, 2 dp wide while pressed, keyboard-held or visibly focused. It swaps that width with no
  animation because the reference has none: Compose Material 3 1.5.0's `Slider.kt` holds no `animate*`, `Animatable`,
  `tween` or `spring`, and `SliderDefaults.Thumb` sizes a spacer to half the width while an interaction is on;
- 4 dp stop marks at the ends of the track, one corner size (8 dp) inside, and for a range slider at the start too;
- discrete ticks spread over the track inside its corners, skipping the ticks the stop marks stand at and the ticks in
  the gaps beside a thumb, drawn in the role Compose gives the stop of an active (inactive container) or an inactive
  (active) part;
- a discrete handle sits on the same inset grid, except at the first and the last step where it sits on the track's own
  end. Pointer input still maps across the whole track, as Compose's does, so a click lands where the pointer is;
- a horizontal slider is 48 dp tall and as wide as its parent allows; a vertical one is 44 dp wide and grows downwards
  by default (`topToBottom: true`), upwards when that is `false`.

A click on the track takes the value at once and then moves the handle over to it on the expressive spatial spring
(`Ours:` Compose's `onTap` sets the value and the handle appears there; the glide is this package's) — reduced motion
puts the handle there at once. Any other change of the value moves the handle over the same way — a keyboard step, a
slider sharing the value with this one, or the application setting it — while a drag never animates: the handle follows
the pointer from where it was pressed, and a press alone changes nothing.

Fuju applies desktop pointer, keyboard and accessibility input through its public `Draggable` and `Adjustable`
behaviours. `Adjustable` gives the arrow keys, `Home` and `End` WinUI's slider semantics — the step counted from zero,
and `Page Up`/`Page Down` left alone — where Compose moves the value by a step and pages through a tenth of the steps.
A vertical slider steps on the up and down arrows, downwards raising a top-to-bottom value. The handle also shows the
pointing-hand cursor, as Compose's slider does.

This slice does not include centered sliders, a value label or touch-specific layout: Compose Material 3 1.5.0 has the
`ValueIndicator` tokens but its public `Slider` renders no label, and a centered track is only reachable through a
custom `Track`.

The Compose reference is revision `919e948eaa351c590e7e6fc89d4014fad7a6e78c`. Desktop rendering uses Fuju's rounded
quads and shared theme roles; the track, its stop marks and its ticks are painted as one shape by the slider node, so
`MaterialSliderStyles` exposes the geometry rather than a track style. Material 3 does not define a high contrast slider
palette; Fuju maps active roles to system highlight colors and disabled roles to GrayText. Disabled opacity values use
the baseline light and dark OnSurface colors, as Fuju tokens cannot alias another role with alpha; app overrides of
OnSurface therefore do not change disabled slider colours.

The handle's width is not animated: the reference swaps it, and so does this package. The click glide is the one motion
here, and it is this package's addition.
