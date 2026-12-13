namespace Fuju.Material.Tests;

/// <summary>
/// Opts the components built inside a test into the inset focus ring, as an application providing
/// RippleDefaults.InsetFocusRingThemeConfiguration does, and puts the default back afterwards.
/// </summary>
internal sealed class InsetFocusRing : IDisposable
{
    private readonly MaterialFocusIndicator _previous = MaterialRipple.DefaultFocusIndicator;

    private InsetFocusRing() => MaterialRipple.DefaultFocusIndicator = MaterialFocusIndicator.InsetRing;

    public static InsetFocusRing Use() => new();

    public void Dispose() => MaterialRipple.DefaultFocusIndicator = _previous;
}
