// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/ToneDeltaPair.java. Copyright 2023 Google LLC, licensed
// under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified
// translation of that source, not the original: the code is translated to C#.

namespace Fuju.Material;

internal sealed class MaterialToneDeltaPair
{
    // Source: java/dynamiccolor/ToneDeltaPair.java, ToneDeltaPair.
    internal MaterialToneDeltaPair(
        MaterialDynamicColor roleA, MaterialDynamicColor roleB, double delta, MaterialTonePolarity polarity, MaterialDeltaConstraint constraint)
    {
        RoleA = roleA;
        RoleB = roleB;
        Delta = delta;
        Polarity = polarity;
        Constraint = constraint;
    }

    internal MaterialDynamicColor RoleA { get; }

    internal MaterialDynamicColor RoleB { get; }

    internal double Delta { get; }

    internal MaterialTonePolarity Polarity { get; }

    internal MaterialDeltaConstraint Constraint { get; }
}
