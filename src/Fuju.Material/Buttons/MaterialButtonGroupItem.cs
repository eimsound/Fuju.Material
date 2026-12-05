using System;
using System.Collections.Generic;

namespace Fuju.Material;

/// <summary>A connected toggle and its controlled selection reader.</summary>
public readonly struct MaterialButtonGroupItem : IEquatable<MaterialButtonGroupItem>
{
    /// <summary>Associates a Material button control with its current selected-state reader.</summary>
    public MaterialButtonGroupItem(Node button, Func<bool> isSelected)
    {
        Button = button ?? throw new ArgumentNullException(nameof(button));
        IsSelected = isSelected ?? throw new ArgumentNullException(nameof(isSelected));
    }

    /// <summary>The independent toggle control.</summary>
    public Node Button { get; }
    /// <summary>Reads whether this connected segment is selected.</summary>
    public Func<bool> IsSelected { get; }

    /// <summary>Compares both the control reference and selected-state reader.</summary>
    public bool Equals(MaterialButtonGroupItem other) =>
        ReferenceEquals(Button, other.Button) && EqualityComparer<Func<bool>>.Default.Equals(IsSelected, other.IsSelected);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialButtonGroupItem other && Equals(other);
    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Button, IsSelected);
}
