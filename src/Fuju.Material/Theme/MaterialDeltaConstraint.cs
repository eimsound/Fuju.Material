// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/ToneDeltaPair.java. Copyright 2023 Google LLC, licensed
// under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified
// translation of that source, not the original: the nested enum is a type of its own.

namespace Fuju.Material;

internal enum MaterialDeltaConstraint : byte
{
    // Source: java/dynamiccolor/ToneDeltaPair.java, ToneDeltaPair.DeltaConstraint.
    Exact,
    Nearer,
    Farther,
}
