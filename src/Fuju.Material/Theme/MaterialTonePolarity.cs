// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/TonePolarity.java. Copyright 2022 Google LLC, licensed
// under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified
// translation of that source, not the original: the code is translated to C#.

namespace Fuju.Material;

internal enum MaterialTonePolarity : byte
{
    // Source: java/dynamiccolor/TonePolarity.java, TonePolarity.
    Darker,
    Lighter,
    RelativeDarker,
    RelativeLighter,
}
