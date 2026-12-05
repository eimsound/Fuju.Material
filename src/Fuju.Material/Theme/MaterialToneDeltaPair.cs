// The values transcribed here are from material-color-utilities, Copyright 2025 Google LLC, and the
// androidx.compose.material3 colour scheme, Copyright (C) 2021 The Android Open Source Project, both
// licensed under the Apache License 2.0.



namespace Fuju.Material;

internal sealed class MaterialToneDeltaPair
{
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
