# Fuju.Material

`Fuju.Material` is an opt-in Material 3 Expressive package built on the public `Fuju` API. It has no dependency on
`Fuju.Fluent` and adds no module initializer.

## Install for an application

For an application created with `Fuju.Sdk`, reference a `Fuju.Material` version available from your configured package
source (replace the example `1.0.0` below with that version), disable the SDK's Fluent reference, and install Material
explicitly before creating its first window. This repository currently builds `0.1.0-dev` locally; that version is not
a claim of public NuGet availability:

```xml
<PropertyGroup>
  <FujuFluent>false</FujuFluent>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="Fuju.Material" Version="1.0.0" />
</ItemGroup>
```

```csharp
using Fuju.Material;

MaterialDesign.Install();
```

Applications that do not use the SDK can reference `Fuju.Material` directly and make the same call before the first
window. The package never changes `AppTheme.Design` merely because a Material theme or control is used. `Install()` is
the explicit application-wide choice. An application can derive from `MaterialDesign` and replace one presenter.

## Themes and controls

`MaterialTheme.Light`, `Dark`, `HighContrast` and `Expressive(seed, variant, contrast)` are ordinary `Theme` values. Assign
them to `AppTheme.Light`/`Dark` or use `.Theme(MaterialTheme.Light)` on one subtree. Core roles in those themes are
aliases of Material roles, so a theme override of `MaterialColors.Primary`, for example, also updates
`ThemeColors.Accent`. Using a Material theme as a subtree does not replace the application's design or presenters.

Material controls are explicit package factories. Use `MaterialButton.Filled(...)` and its sibling factories, or
`MaterialTextField.Filled(...)` / `.Outlined(...)` with their modifiers. Their input, focus, semantics, text bindings and
IME behavior come from Fuju's core editor and behavior APIs. The core's popups, menus and text-field frame use Material's
presenters when `MaterialDesign` is installed.

## Scope and parity

Fuju main has no public text tracking API, so `MaterialTypography` preserves role size, line height and weight but does
not apply Compose's letter spacing. Core editor decoration hooks are also not public: Material text fields use the
core's caret and selection colors and placeholder renderer. The floating label changes between the two public text-style
roles when the float state changes, rather than interpolating their glyph metrics. Their editing, binding, selection
operations and IME are still the core editor's.

The core's overlay API does not expose hit-test-transparent nodes. A `MaterialRipple` draws over its content and can
receive input ahead of independently interactive descendants; use it around content without nested interactive controls.
The standard Material buttons meet that constraint because their content is a label and optional icon.

`MaterialDesign` presenters are application-scoped, as in Fuju's public contract. A subtree `Theme` changes token values;
it does not dispatch a different presenter inside that subtree. Material controls remain explicit factory calls.
