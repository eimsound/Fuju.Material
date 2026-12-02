# Material sliders

`MaterialSlider.Create` makes a horizontal continuous slider (`steps: 0`) or a discrete slider. `MaterialSlider.Range`
makes a horizontal range slider with independently accessible start and end thumbs. Values are clamped to the declared
range; discrete interactions snap to the endpoints and evenly spaced interior stops. The range thumbs cannot cross and
stay at least one discrete interval apart when steps are present.

The geometry follows [Material slider specs](https://m3.material.io/components/sliders/specs), [guidelines](https://m3.material.io/components/sliders/guidelines) and [accessibility](https://m3.material.io/components/sliders/accessibility), and Compose Material 3 Expressive `SliderTokens.kt` and `Slider.kt`: a 16 dp track, a 4 by 44 dp
vertical pill handle, a 6 dp thumb-to-track gap, 4 dp stop marks and a 48 dp minimum target. Stops are drawn at discrete
interior values, plus the terminal stop for a continuous slider. Fuju applies desktop pointer, keyboard and accessibility input through its public `Draggable` and
`Adjustable` behaviors. This slice does not include centered or vertical sliders, value labels, or touch-specific layout.

The Compose reference is revision `919e948eaa351c590e7e6fc89d4014fad7a6e78c`. Desktop rendering uses Fuju's rounded
quads and shared theme roles. Material 3 does not define a high contrast slider palette; Fuju maps active roles to system
highlight colors and disabled roles to GrayText. Disabled opacity values use the baseline light and dark OnSurface colors, as Fuju tokens cannot alias another role with alpha; app overrides of OnSurface therefore do not change disabled slider colours. Slider states are immediate on desktop, with no state transition; reduced-motion preference has no slider-specific animation to disable.
