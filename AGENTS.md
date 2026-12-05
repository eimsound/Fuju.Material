# Working rules for Fuju.Material

## Read the reference before you touch the code

**This is not optional and the user must not have to ask for it.** Before implementing, fixing, or judging the
behaviour of any control, open the pinned reference and read it. Do not work from memory, from a previous session's
summary, or from what Material "usually" does.

1. `src/Fuju.Material/.md3-reference/README.md` — the index: it maps every component to its official guidance page and
   to the exact Compose source file to inspect. Start here, every time.
2. The pinned source itself:
   - `src/Fuju.Material/.md3-reference/maven/material3-1.5.0/commonMain/...` — the published 1.5.0 sources (default
     authority for behaviour),
   - `src/Fuju.Material/.md3-reference/androidx-material3/material3/src/...` — the AndroidX tree, for samples,
     tests and platform variants,
   - `src/Fuju.Material/.md3-reference/mcu/...` — colour utilities.
   Read the component's factory **and** its defaults resolver, not only the generated tokens: families such as buttons
   override measurements in the factory.
3. `/home/snarrow/Projects/code/cs/Fuju/docs/skills/fuju-ui/SKILL.md` and its `reference/` files — how Fuju code is
   written here (nodes, layout, animation, input, semantics, tests). **This is the authority on API shape.** Where this
   file and the Fuju skill disagree, the skill wins; this file adds Material-specific detail on top of it.

Read for the whole behaviour, not just the pixels: geometry, colour roles, motion (durations, easing, which property
animates), gestures (thresholds, velocity, drag settle, fling), focus order, keyboard handling, semantics, RTL, and
reduced motion.

### When the reference answers

Implement what it says. Put a `// Source:` comment naming the file you read where the code is non-obvious.

### When the reference is silent

Say so, in the code comment and in the docs, in the same words: "official spec, absent from the pinned source". Then
implement from the official spec (m3.material.io) or, if that is silent too, from the user's design direction — and
record the decision in `src/Fuju.Material/Docs/MaterialVariantTodo.md` under "Decisions on record".

### When our code diverges

A divergence is a decision, so it gets written down with its reason, next to the code and in
`src/Fuju.Material/Docs/MaterialVariantTodo.md`. Never leave an unexplained difference from the pinned source.

## Verifying a report

A reported bug is reproduced before it is fixed, in the harness (`UITest`) or on the running gallery, and the fix is
verified the same way afterwards. If a symptom is reproducible only in the live app, get the live app working (see
"Running the gallery") rather than assuming the harness covers it.

## Before every commit

- `dotnet build Fuju.Material.slnx -p:FujuNativeEnabled=false` — 0 warnings, 0 errors.
- `dotnet test tests/Fuju.Material.Tests/Fuju.Material.Tests.csproj -p:FujuNativeEnabled=false` — all green.
- `global.json` asks for SDK `11.0.100`; on this machine that is `~/.dotnet/dotnet` (the system `dotnet` has 8 and
  10 only).
- Pixel-level tests for anything visual: geometry, motion, painting.
- Temporary probes (`tests/Fuju.Material.Tests/ZzProbe*.cs`) are deleted before the commit.
- No half-migrated states: if a migration cannot be finished, revert it instead of committing something broken.
- Commit messages carry no AI or tool footers, and are pushed after the suite passes.

## Documentation rules

- Public docs (`README.md`, XML `<Description>`) describe Material 3 Expressive for Fuju; they never mention Compose or
  androidx. `// Source:` comments keep the Apache-2.0 attribution and may name the reference file.
- The gallery (`samples/MaterialGallery`) is the definition of done: a form counts as implemented only when its
  family's page shows it.

## Running the gallery for manual checks

```sh
unset WAYLAND_DISPLAY WAYLAND_SOCKET          # otherwise it opens on the desktop, not on Xvfb
Xvfb :75 -screen 0 1280x900x24 -nolisten tcp &
DISPLAY=:75 LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe \
  MESA_LOADER_DRIVER_OVERRIDE=llvmpipe DOTNET_ROOT=$HOME/.dotnet \
  artifacts/bin/MaterialGallery/debug/MaterialGallery &
import -window root /tmp/shot.png             # capture
python3 artifacts/acceptance-appbars/xtest_input.py click X Y
```

## Public API conventions

The Fuju skill's five parts are the rule: **token → style → behaviour → presenter → design**. This package is a design
system (the skill's branch A) whose controls are written as branch B: a control's look is a shared frozen `Style`, its
input is a core behaviour, and everything it draws is a token.

### One factory entry

Factories live in one `public static partial class MaterialUI`, grouped by family under
`src/Fuju.Material/MaterialUI/`. A control's own type (`MaterialButton`, `MaterialSlider`, …) keeps its public
constants, nested enums and metrics; its factory methods are `internal`, and `MaterialUI` is the only public way to
create a control. Method names use the reference's vocabulary, not the family's (`FilledButton`, `OutlinedTextField`,
`ModalBottomSheet`, `NavigationRail`, `AttachBadge`). Modifiers go in one `MaterialModifiers` static class of
extension methods.

### What each name holds

| Suffix | What it holds | Shape |
| --- | --- | --- |
| `…Styles` | How it is drawn: `Style` objects, `Elevation` values, and helpers that compute a value from a metric | Static class of frozen `Style`s; public and XML-documented when it exposes its looks, internal with internal members when it is implementation |
| `…Tokens` | Reference values quoted from the pinned source, or a set of aliases the design names | Static class of constants or token fields; public when a caller can read it, internal when it is implementation |
| `…Metrics` | Measurements a caller can vary, when a control exposes them | `readonly struct : IEquatable`, `Default`, `With(...)`, validating constructor |
| `…State` | What the caller observes and controls: selection, fraction, open | `sealed class` with events |
| `…Size`, `…Variant`, `…Shape`, `…Value` | Enumerated variants of one property, or the named stops a control rests at | `enum` |

Rules:

- **No public member behind an internal type.** A style or token class that exposes anything publicly is itself public
  and documented; an implementation class whose parameters are internal keeps its members internal.
- **Tokens, not values.** Every colour a control draws is a `ColorToken` with a high-contrast role; lengths, motions and
  text styles are tokens where the design has one (`MaterialCorners`, `MaterialElevation`, `MaterialTypography`,
  `MaterialMotion`). A literal duration, curve or shadow opacity carries `// Source:` or `// Ours:` next to it.
- **Styles are built once.** A shared `Style` is frozen in a static property on first read; a steady frame allocates
  nothing.
- **A switch changes behaviour explicitly.** A factory parameter names it (`onDismiss`, `dragHandle`) or, if it grows
  into a set, a `Material<Thing>Behaviour`. "Options" is not a name this package uses: it invites behaviour switches into
  a bag of numbers.
- A control that takes measurements names the parameter `metrics` and defaults it to
  `Material<Thing>Metrics.Default`, so `metrics: null` and "not given" mean the same thing. A struct's parameterless
  constructor is its zero value, so `default` is never a safe fallback; metrics validate themselves and blame the
  argument that was wrong.

### Verification checklist

Every control ends at the skill's checklist: pointer, keyboard (`Tab`, `Space`, `Enter`, arrows) and disabled; the role
and name assistive technology sees; light, dark and high contrast each resolve every token it uses; right-to-left
mirrors it; hover, press and steady frames allocate nothing; and the gallery starts and shows it.
