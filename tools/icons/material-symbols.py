#!/usr/bin/env python3
"""Generate Fuju.Icons.Material from Google's pinned Material Symbols fonts."""

from __future__ import annotations

import argparse
import hashlib
import re
import sys
import urllib.request
from collections import defaultdict
from pathlib import Path

COMMIT = "10ecc14790612ca8fd164e3f4ffe9c16fc50d5b7"
BASE = f"https://raw.githubusercontent.com/google/material-design-icons/{COMMIT}"
PACKAGE = Path(__file__).resolve().parents[2] / "src/Fuju.Icons.Material"
CACHE = Path(__file__).resolve().parents[2] / "artifacts/material-symbols" / COMMIT
STYLES = {
    "Outlined": ("MaterialSymbolsOutlined", "f7837ba8573d9a7a74931618ced8307bc81f96d49af296bf6c8052c772ed5282"),
    "Rounded": ("MaterialSymbolsRounded", "7e74e36533ccee12c2b81e75bfcf3ccf123d3bb7e7e46d65d94445f23db0c97c"),
    "Sharp": ("MaterialSymbolsSharp", "1fd72f99ec1f44ec461c74f99341c1dcfa8c140d7087a2902e747d4ee01e379b"),
}
CODEPOINT_SHA256 = "a7404d9e5a1b63f496cf05ace45d386075886b5a7f123fba9f29527cb6006fde"
LICENSE_SHA256 = "58d1e17ffe5109a7ae296caafcadfdbe6a7d176f0bc4ab01e12a689b0499d8bd"
AXES = {"FILL": 0, "wght": 400, "GRAD": 0, "opsz": 24}
PRECISION = 1024


def source_files(source: Path) -> dict[str, tuple[Path, str]]:
    result = {}
    for style, (prefix, font_hash) in STYLES.items():
        result[style] = (source / f"{prefix}[FILL,GRAD,opsz,wght].ttf", font_hash)
        result[style + " names"] = (source / f"{prefix}[FILL,GRAD,opsz,wght].codepoints", CODEPOINT_SHA256)
    result["license"] = (source / "LICENSE", LICENSE_SHA256)
    return result


def verify(source: Path) -> None:
    for label, (path, expected) in source_files(source).items():
        if not path.is_file():
            raise RuntimeError(f"missing {label} source asset: {path}")
        actual = hashlib.sha256(path.read_bytes()).hexdigest()
        if actual != expected:
            raise RuntimeError(f"{label} SHA-256 {actual} does not match pinned {expected}: {path}")


def fetch(source: Path) -> None:
    source.mkdir(parents=True, exist_ok=True)
    names = []
    for style, (prefix, _) in STYLES.items():
        names.extend((f"{prefix}[FILL,GRAD,opsz,wght].ttf", f"{prefix}[FILL,GRAD,opsz,wght].codepoints"))
    names.append("LICENSE")
    for name in names:
        path = source / name
        if path.exists():
            continue
        upstream = "variablefont/" + name if name != "LICENSE" else name
        url = f"{BASE}/{upstream}"
        print(f"Downloading {url}")
        request = urllib.request.Request(url, headers={"User-Agent": "Fuju-Material-Symbols-generator"})
        with urllib.request.urlopen(request) as response, path.open("wb") as output:
            output.write(response.read())
    verify(source)
    print(f"Verified Material Symbols {COMMIT} in {source}")


def property_name(name: str) -> str:
    parts = re.findall(r"[a-z]+|[0-9]+", name)
    value = "".join(part[0].upper() + part[1:] for part in parts)
    if not value or value[0].isdigit():
        value = "Icon" + value
    return value


def put(value: int, output: bytearray) -> None:
    while True:
        group = value & 31
        value >>= 5
        if value:
            group |= 32
        output.append(63 + group)
        if not value:
            return


def encode(commands: list[tuple[str, tuple[float, ...]]]) -> bytes:
    output = bytearray()
    put(PRECISION, output)
    put(1, output)
    put(255, output)
    put(len(commands), output)
    verbs = {"M": 0, "L": 1, "Q": 2, "C": 3, "Z": 4}
    for command, _ in commands:
        output.append(63 + verbs[command])
    x = y = 0
    for _, coordinates in commands:
        for index in range(0, len(coordinates), 2):
            nx = round(coordinates[index] * PRECISION)
            ny = round(coordinates[index + 1] * PRECISION)
            put(2 * (nx - x) if nx >= x else 2 * (x - nx) - 1, output)
            put(2 * (ny - y) if ny >= y else 2 * (y - ny) - 1, output)
            x, y = nx, ny
    return bytes(output)


class VectorPen:
    """fontTools BasePen storing geometry after the 960-unit glyph-to-24px transform."""

    def __new__(cls, glyph_set):
        from fontTools.pens.basePen import BasePen

        class Pen(BasePen):
            def __init__(self, glyphs):
                super().__init__(glyphs)
                self.commands: list[tuple[str, tuple[float, ...]]] = []

            @staticmethod
            def _point(point):
                x, y = point
                return (x / 40, (960 - y) / 40)

            def _moveTo(self, point):
                self.commands.append(("M", self._point(point)))

            def _lineTo(self, point):
                self.commands.append(("L", self._point(point)))

            def _curveToOne(self, p1, p2, p3):
                self.commands.append(("C", self._point(p1) + self._point(p2) + self._point(p3)))

            def _qCurveToOne(self, p1, p2):
                self.commands.append(("Q", self._point(p1) + self._point(p2)))

            def _closePath(self):
                self.commands.append(("Z", ()))

            def _endPath(self):
                raise RuntimeError("upstream font contains an open contour")

        return Pen(glyph_set)


def read_index(path: Path):
    entries = []
    for line in path.read_text(encoding="utf-8").splitlines():
        fields = line.split()
        if len(fields) != 2:
            raise RuntimeError(f"invalid codepoint line in {path}: {line!r}")
        entries.append((fields[0], int(fields[1], 16)))
    return entries


def literal(data: bytes) -> str:
    text = data.decode("ascii")
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"u8'


def generate(source: Path, destination: Path) -> None:
    try:
        from fontTools.ttLib import TTFont
        from fontTools.varLib.instancer import instantiateVariableFont
    except ImportError as error:
        raise RuntimeError("install tools/icons/material-symbols-requirements.txt to run the generator") from error

    verify(source)
    generated = destination / "Generated"
    if generated.exists():
        for path in generated.glob("*.g.cs"):
            path.unlink()
    generated.mkdir(parents=True, exist_ok=True)
    names_by_style: dict[str, list[tuple[str, str, bytes]]] = {}
    exceptions = []

    for style, (prefix, _) in STYLES.items():
        font_path = source / f"{prefix}[FILL,GRAD,opsz,wght].ttf"
        index_path = source / f"{prefix}[FILL,GRAD,opsz,wght].codepoints"
        variable = TTFont(font_path)
        if variable["head"].unitsPerEm != 960:
            raise RuntimeError(f"unexpected unitsPerEm in {font_path}")
        axes = {axis.axisTag: AXES[axis.axisTag] for axis in variable["fvar"].axes}
        static = instantiateVariableFont(variable, axes, inplace=False)
        glyph_set = static.getGlyphSet()
        cmap = static.getBestCmap()
        records = []
        seen = set()
        encoded_by_codepoint = {}
        for official, codepoint in read_index(index_path):
            name = property_name(official)
            if name in seen:
                raise RuntimeError(f"C# property name collision in {style}: {name}")
            seen.add(name)
            glyph_name = cmap.get(codepoint)
            if glyph_name is None:
                exceptions.append(f"{style}\t{official}\tcodepoint U+{codepoint:04X} is absent from font cmap")
                continue
            encoded = encoded_by_codepoint.get(codepoint)
            if encoded is None:
                pen = VectorPen(glyph_set)
                glyph_set[glyph_name].draw(pen)
                if not pen.commands:
                    exceptions.append(f"{style}\t{official}\tempty glyph U+{codepoint:04X}")
                    continue
                encoded = encode(pen.commands)
                encoded_by_codepoint[codepoint] = encoded
            records.append((official, name, encoded))
        records.sort(key=lambda record: record[1])
        names_by_style[style] = records
        print(f"{style}: {len(records)} icons; {len(encoded_by_codepoint)} unique glyphs")

    catalog_data = {}
    for style, records in names_by_style.items():
        by_letter = defaultdict(list)
        for official, name, data in records:
            by_letter[name[0].upper()].append(data)
        letters = sorted(by_letter)
        offsets = {letter: 0 for letter in letters}
        rows = []
        name_offset = 0
        for official, name, data in records:
            letter = name[0].upper()
            offset = offsets[letter]
            offsets[letter] += len(data)
            rows.append((letters.index(letter), offset, len(data), name_offset, len(name)))
            name_offset += len(name)
        catalog_data[style] = (letters, by_letter, rows)

        for letter in letters:
            lines = [
                "// <auto-generated />",
                f"// Generated from Material Symbols {COMMIT}; FILL 0, wght 400, GRAD 0, opsz 24.",
                "// Each icon keeps its path in a holder class of its own: a static field on the style class would make every",
                "// application that reads one icon allocate the class's statics for all of them.",
                "#nullable enable",
                "namespace Fuju;",
                "",
                "public static partial class MaterialIcons",
                "{",
                f"    public static partial class {style}",
                "    {",
            ]
            for official, name, data in records:
                if name[0].upper() != letter:
                    continue
                lines.extend((
                    f'        /// <summary>The official Material Symbol <c>{official}</c> in the {style} style.</summary>',
                    f'        public static global::Fuju.VectorPath {name} => _{name}.Value;',
                    "",
                    f"        private static class _{name}",
                    "        {",
                    "            internal static readonly global::Fuju.VectorPath Value =",
                    f"                global::Fuju.VectorPath.FromEncoded({literal(data)}, 24);",
                    "        }",
                    "",
                ))
            lines.extend(("    }", "}", ""))
            (generated / f"MaterialIcons.{style}.{letter}.g.cs").write_text("\n".join(lines), encoding="utf-8", newline="\n")

            data_lines = [
                "// <auto-generated />",
                f"// Generated from Material Symbols {COMMIT}; catalogue data for {style} {letter}.",
                "#nullable enable",
                "namespace Fuju;",
                "",
                "public static partial class MaterialIconCatalog",
                "{",
                f"    private static global::System.ReadOnlySpan<byte> {style}{letter} => {literal(b''.join(by_letter[letter]))};",
                "}",
                "",
            ]
            (generated / f"MaterialIconCatalog.{style}.{letter}.g.cs").write_text("\n".join(data_lines), encoding="utf-8", newline="\n")

    catalog_lines = [
        "// <auto-generated />",
        f"// Generated from Material Symbols {COMMIT}; names are the generated MaterialIcons property names.",
        "#nullable enable",
        "using System;",
        "using System.Text;",
        "namespace Fuju;",
        "",
        "/// <summary>Opt-in lookup across every included Material Symbol and style.</summary>",
        "/// <remarks>",
        "/// <para><b>Cost.</b> The catalogue is opt-in: an application that names its icons keeps only those, and nothing of",
        "/// this class. One that uses the catalogue keeps every icon's data as one table, and no code per icon. Reading a",
        "/// name allocates its string the first time; drawing an icon decodes its path the first time and keeps it.</para>",
        "/// <para>The catalogue holds its own copy of each icon's data, so the path it returns is equal in shape to the",
        "/// property's but not the same instance.</para>",
        "/// </remarks>",
        "public static partial class MaterialIconCatalog",
        "{",
        "    private const int RecordSize = 5;",
        "",
    ]
    for style, records in names_by_style.items():
        names = "".join(name for _, name, _ in records)
        catalog_lines.append(f"    private static global::System.ReadOnlySpan<byte> {style}Names => {literal(names.encode('ascii'))};")
        catalog_lines.append("")
    for style, (letters, _, rows) in catalog_data.items():
        catalog_lines.append(f"    private static global::System.ReadOnlySpan<int> {style}Records =>")
        catalog_lines.append("    [")
        catalog_lines.extend("        " + ", ".join(str(value) for value in row) + "," for row in rows)
        catalog_lines.append("    ];")
        catalog_lines.append("")
    for style in names_by_style:
        catalog_lines.append(f"    private static string?[]? s_{style.lower()}Names;")
        catalog_lines.append(f"    private static global::Fuju.VectorPath?[]? s_{style.lower()}Paths;")
    catalog_lines.extend((
        "",
        "    /// <summary>The count of names in a style.</summary>",
        "    public static int Count(MaterialIconStyle style) => Records(style).Length / RecordSize;",
        "",
        "    /// <summary>The property name at an index, in ordinal order.</summary>",
        "    public static string NameAt(MaterialIconStyle style, int index)",
        "    {",
        "        int i = CheckedIndex(style, index);",
        "        string?[] names = NameCache(style);",
        "        if (names[i] is { } name) return name;",
        "        global::System.ReadOnlySpan<int> record = RecordAt(style, i);",
        "        return names[i] = Encoding.UTF8.GetString(Names(style).Slice(record[3], record[4]));",
        "    }",
        "",
        "    /// <summary>The path at an index, in ordinal name order.</summary>",
        "    public static global::Fuju.VectorPath Get(MaterialIconStyle style, int index)",
        "    {",
        "        int i = CheckedIndex(style, index);",
        "        global::Fuju.VectorPath?[] paths = PathCache(style);",
        "        if (paths[i] is { } path) return path;",
        "        global::System.ReadOnlySpan<int> record = RecordAt(style, i);",
        "        return paths[i] = global::Fuju.VectorPath.FromEncoded(Data(style, record[0]).Slice(record[1], record[2]), 24);",
        "    }",
        "",
        "    /// <summary>The index of the generated property name, compared ordinally, or -1.</summary>",
        "    public static int IndexOf(MaterialIconStyle style, string name)",
        "    {",
        "        ArgumentNullException.ThrowIfNull(name);",
        "        if (name.Length is 0 or > 255) return -1;",
        "        Span<byte> key = stackalloc byte[name.Length];",
        "        for (int i = 0; i < name.Length; i++)",
        "        {",
        "            char c = name[i];",
        "            if (c > 0x7F) return -1;",
        "            key[i] = (byte)c;",
        "        }",
        "        global::System.ReadOnlySpan<byte> names = Names(style);",
        "        int low = 0, high = Count(style) - 1;",
        "        while (low <= high)",
        "        {",
        "            int mid = low + ((high - low) >> 1);",
        "            global::System.ReadOnlySpan<int> record = RecordAt(style, mid);",
        "            int comparison = names.Slice(record[3], record[4]).SequenceCompareTo(key);",
        "            if (comparison == 0) return mid;",
        "            if (comparison < 0) low = mid + 1;",
        "            else high = mid - 1;",
        "        }",
        "        return -1;",
        "    }",
        "",
        "    /// <summary>The path whose generated property name exactly matches <paramref name=\"name\"/>, or null.</summary>",
        "    public static global::Fuju.VectorPath? TryGet(MaterialIconStyle style, string name)",
        "    {",
        "        int index = IndexOf(style, name);",
        "        return index >= 0 ? Get(style, index) : null;",
        "    }",
        "",
        "    /// <summary>The path whose generated property name exactly matches <paramref name=\"name\"/>.</summary>",
        "    public static global::Fuju.VectorPath Get(MaterialIconStyle style, string name) =>",
        "        TryGet(style, name) ?? throw new KeyNotFoundException(\"Material Symbols has no \" + style + \" icon named \\\"\" + name + \"\\\".\");",
        "",
        "    private static global::System.ReadOnlySpan<byte> Names(MaterialIconStyle style) => style switch",
        "    {",
    ))
    for style in names_by_style:
        catalog_lines.append(f"        MaterialIconStyle.{style} => {style}Names,")
    catalog_lines.extend((
        "        _ => throw new ArgumentOutOfRangeException(nameof(style)),",
        "    };",
        "",
        "    private static global::System.ReadOnlySpan<int> Records(MaterialIconStyle style) => style switch",
        "    {",
    ))
    for style in names_by_style:
        catalog_lines.append(f"        MaterialIconStyle.{style} => {style}Records,")
    catalog_lines.extend((
        "        _ => throw new ArgumentOutOfRangeException(nameof(style)),",
        "    };",
        "",
        "    private static string?[] NameCache(MaterialIconStyle style) => style switch",
        "    {",
    ))
    for style in names_by_style:
        catalog_lines.append(f"        MaterialIconStyle.{style} => s_{style.lower()}Names ??= new string?[Count(MaterialIconStyle.{style})],")
    catalog_lines.extend((
        "        _ => throw new ArgumentOutOfRangeException(nameof(style)),",
        "    };",
        "",
        "    private static global::Fuju.VectorPath?[] PathCache(MaterialIconStyle style) => style switch",
        "    {",
    ))
    for style in names_by_style:
        catalog_lines.append(f"        MaterialIconStyle.{style} => s_{style.lower()}Paths ??= new global::Fuju.VectorPath?[Count(MaterialIconStyle.{style})],")
    catalog_lines.extend((
        "        _ => throw new ArgumentOutOfRangeException(nameof(style)),",
        "    };",
        "",
        "    private static global::System.ReadOnlySpan<int> RecordAt(MaterialIconStyle style, int index) =>",
        "        Records(style).Slice(index * RecordSize, RecordSize);",
        "",
        "    private static global::System.ReadOnlySpan<byte> Data(MaterialIconStyle style, int bucket) => style switch",
        "    {",
    ))
    for style, (letters, _, _) in catalog_data.items():
        catalog_lines.append(f"        MaterialIconStyle.{style} => bucket switch")
        catalog_lines.append("        {")
        for index, letter in enumerate(letters):
            catalog_lines.append(f"            {index} => {style}{letter},")
        catalog_lines.append("            _ => default,")
        catalog_lines.append("        },")
    catalog_lines.extend((
        "        _ => throw new ArgumentOutOfRangeException(nameof(style)),",
        "    };",
        "",
        "    private static int CheckedIndex(MaterialIconStyle style, int index)",
        "    {",
        "        if ((uint)index >= (uint)Count(style))",
        '            throw new ArgumentOutOfRangeException(nameof(index), "Must be from 0 to Count(style) - 1.");',
        "        return index;",
        "    }",
        "}",
        "",
    ))
    (generated / "MaterialIconCatalog.g.cs").write_text("\n".join(catalog_lines), encoding="utf-8", newline="\n")
    (destination / "MaterialIcons.cs").write_text(
        """namespace Fuju;

/// <summary>Google's Material Symbols in the three supported drawing styles.</summary>
/// <remarks>
/// <para>
/// <b>Names.</b> The generated property names are PascalCase conversions of Google's snake_case codepoint names;
/// aliases remain separate properties. Each property's summary gives the official codepoint name.
/// </para>
/// <para>
/// <b>Cost.</b> Each property decodes its own data the first time it is read and keeps the path. A Native AOT
/// application keeps only the icons it reads, each about the size of its data, and only the path decoder those icons
/// use.
/// </para>
/// <para>
/// <b>Catalogue.</b> The opt-in <see cref="MaterialIconCatalog"/> lists and retrieves every icon by name and style.
/// An application that names its icons keeps only those and nothing of the catalogue; one that uses the catalogue
/// keeps every icon's data as one table, with no code per icon.
/// </para>
/// <para>
/// Generated by <c>tools/icons/material-symbols.py</c> from Material Symbols
/// <c>10ecc14790612ca8fd164e3f4ffe9c16fc50d5b7</c>: FILL 0, wght 400, GRAD 0, opsz 24.
/// </para>
/// </remarks>
public static partial class MaterialIcons
{
    /// <summary>The official Outlined drawings.</summary>
    public static partial class Outlined { }
    /// <summary>The official Rounded drawings.</summary>
    public static partial class Rounded { }
    /// <summary>The official Sharp drawings.</summary>
    public static partial class Sharp { }
}
""",
        encoding="utf-8", newline="\n")
    (destination / "MaterialIconStyle.cs").write_text(
        "namespace Fuju;\n\n/// <summary>The three official Material Symbols drawing styles included in this package.</summary>\n"
        "public enum MaterialIconStyle\n{\n"
        "    /// <summary>Material Symbols Outlined.</summary>\n    Outlined,\n"
        "    /// <summary>Material Symbols Rounded.</summary>\n    Rounded,\n"
        "    /// <summary>Material Symbols Sharp.</summary>\n    Sharp,\n}\n",
        encoding="utf-8", newline="\n")
    (generated / "excluded.txt").write_text(
        "# Official names excluded because their glyphs cannot be represented by Fuju.VectorPath.\n" +
        "\n".join(exceptions) + ("\n" if exceptions else ""), encoding="utf-8", newline="\n")
    print(f"Generated {sum(map(len, names_by_style.values()))} properties; {len(exceptions)} auditable exclusions")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("fetch", "generate"))
    parser.add_argument("--source-dir", type=Path, default=CACHE,
                        help="directory with the three pinned fonts, three codepoint files and upstream LICENSE")
    parser.add_argument("--output-dir", type=Path, default=PACKAGE, help="package directory to generate into")
    args = parser.parse_args()
    try:
        if args.command == "fetch":
            fetch(args.source_dir)
        else:
            generate(args.source_dir, args.output_dir)
    except Exception as error:
        print(f"error: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
