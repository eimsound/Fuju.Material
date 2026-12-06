# Fuju.Icons.Material

Google's Material Symbols, as `Fuju.VectorPath` values for `Fuju.UI.Icon`:

```csharp
using static Fuju.UI;

Icon(MaterialIcons.Outlined.Home).Width(24).Height(24);
Icon(MaterialIcons.Rounded.Settings);
Icon(MaterialIcons.Sharp.ArrowBack);
```

The package contains every name in Google's pinned Outlined, Rounded and Sharp Material Symbols codepoint indexes.
Properties decode their path on first use, so an application using named properties retains only the icons it reads.
The opt-in `MaterialIconCatalog` lists and retrieves every icon by name and style; using it retains every icon's data
as one table, but not the generated property code. An application that names its icons keeps only those and nothing of
the catalog. `MaterialIcons.Outlined`, `.Rounded` and `.Sharp` are separate styles, not legacy Material Icons.

The paths are 24 × 24 snapshots at FILL 0, wght 400, GRAD 0 and opsz 24. Google's variable fonts support additional
axis values; this package does not expose them. It packages geometry, not font files, ligatures, CSS behavior, or an
RTL mirroring policy. Icons are drawn as supplied geometry without inferred mirroring or extra clipping. A small
number of official outlines extend beyond their nominal view box.

For a name stored at runtime, the opt-in catalog supports lookup:

```csharp
VectorPath? icon = MaterialIconCatalog.TryGet(MaterialIconStyle.Outlined, "Home");
```

Public property names are PascalCase conversions of Google's snake_case codepoint names; aliases remain separate names.

## Reproduce

The generated properties are committed and package builds need no source download. To regenerate, install
`fonttools==4.69.1` from `tools/icons/material-symbols-requirements.txt`, then run:

```sh
python3 tools/icons/material-symbols.py fetch
python3 tools/icons/material-symbols.py generate
```

`fetch` retrieves the pinned official fonts, codepoint indexes and license into `artifacts/material-symbols/` and
checks every SHA-256. After `fetch`, `generate` works offline. To use already supplied assets, pass
`--source-dir <directory>` containing the seven verified files documented by `--help`.

The immutable upstream revision, date, exact axis snapshot, files, hashes and licensing are recorded in
`THIRD-PARTY-NOTICES.md`. `Generated/excluded.txt` records any source names not representable by Fuju's path model.
