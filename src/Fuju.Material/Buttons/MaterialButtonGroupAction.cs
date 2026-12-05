using System;

namespace Fuju.Material;

/// <summary>A visible button and its caller-supplied equivalent action when a narrow group overflows.</summary>
public readonly struct MaterialButtonGroupAction
{
    /// <summary>Associates the button shown inline with the action shown in the overflow menu.</summary>
    public MaterialButtonGroupAction(Node button, string overflowLabel, Action onOverflow)
    {
        Button = button ?? throw new ArgumentNullException(nameof(button));
        ArgumentException.ThrowIfNullOrWhiteSpace(overflowLabel);
        OverflowLabel = overflowLabel;
        OnOverflow = onOverflow ?? throw new ArgumentNullException(nameof(onOverflow));
    }

    /// <summary>The button shown while space permits.</summary>
    public Node Button { get; }
    /// <summary>The accessible label of the action in the overflow menu.</summary>
    public string OverflowLabel { get; }
    /// <summary>The action invoked from the overflow menu.</summary>
    public Action OnOverflow { get; }
}
