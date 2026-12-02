namespace Fuju.Material;

/// <summary>The icon button's shape at rest.</summary>
public enum MaterialIconButtonShape : byte
{
    /// <summary>A full, circular shape.</summary>
    Round,
    /// <summary>A rounded rectangle using the size's square corner token.</summary>
    Square,
}

/// <summary>The icon button's horizontal sizing option.</summary>
public enum MaterialIconButtonWidth : byte
{
    /// <summary>Uses the narrow horizontal insets.</summary>
    Narrow,
    /// <summary>Uses the uniform horizontal insets.</summary>
    Uniform,
    /// <summary>Uses the wide horizontal insets.</summary>
    Wide,
}

/// <summary>The Material 3 Expressive icon button sizes.</summary>
public enum MaterialIconButtonSize : byte
{
    /// <summary>Extra small: 32 logical pixels high.</summary>
    XSmall,
    /// <summary>Small: 40 logical pixels high.</summary>
    Small,
    /// <summary>Medium: 56 logical pixels high.</summary>
    Medium,
    /// <summary>Large: 96 logical pixels high.</summary>
    Large,
    /// <summary>Extra large: 136 logical pixels high.</summary>
    XLarge,
}

internal readonly struct MaterialIconButtonMetrics(float height, float icon, float narrowInset, float standardInset, float wideInset, float squareCorner, float pressedCorner, float selectedRoundCorner, float outlineWidth)
{
    public float Height { get; } = height;
    public float Icon { get; } = icon;
    public float NarrowInset { get; } = narrowInset;
    public float StandardInset { get; } = standardInset;
    public float WideInset { get; } = wideInset;
    public float SquareCorner { get; } = squareCorner;
    public float PressedCorner { get; } = pressedCorner;
    public float SelectedRoundCorner { get; } = selectedRoundCorner;
    public float OutlineWidth { get; } = outlineWidth;

    // Source: AndroidX Compose Material 3 1.5.0 at revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c,
    // IconButtonDefaults.kt and XSmallIconButtonTokens.kt through XLargeIconButtonTokens.kt.
    public static MaterialIconButtonMetrics For(MaterialIconButtonSize size) => size switch
    {
        MaterialIconButtonSize.XSmall => new(32, 20, 4, 6, 10, 12, 8, 12, 1),
        MaterialIconButtonSize.Small => new(40, 24, 4, 8, 14, 12, 8, 12, 1),
        MaterialIconButtonSize.Medium => new(56, 24, 12, 16, 24, 16, 12, 16, 1),
        MaterialIconButtonSize.Large => new(96, 32, 16, 32, 48, 28, 16, 28, 2),
        _ => new(136, 40, 32, 48, 72, 28, 16, 28, 3),
    };
}
