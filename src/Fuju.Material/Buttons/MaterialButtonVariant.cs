namespace Fuju.Material;

/// <summary>The five Material 3 button treatments: how much emphasis a momentary action takes.</summary>
public enum MaterialButtonVariant : byte
{
    /// <summary>A tonal fill with a shadow, for an action that needs separating from a patterned or busy surface.</summary>
    Elevated = 0,

    /// <summary>The primary fill: the highest-emphasis button.</summary>
    Filled = 1,

    /// <summary>The secondary-container fill: between filled and outlined.</summary>
    FilledTonal = 2,

    /// <summary>A transparent button with an outline: medium emphasis.</summary>
    Outlined = 3,

    /// <summary>A transparent, borderless button: the lowest emphasis.</summary>
    Text = 4,
}

/// <summary>The two button shapes Material 3 Expressive defines. Both become a small rounded rectangle while pressed.</summary>
public enum MaterialButtonShape : byte
{
    /// <summary>The round shape: a pill at rest, <c>cornerFull</c>.</summary>
    Round = 0,

    /// <summary>The square shape: 12-pixel corners at rest, <c>cornerMedium</c>.</summary>
    Square = 1,
}
