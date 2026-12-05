using Fuju.Styling;

namespace Fuju.Material;

/// <summary>The one place the package freezes a shared style, so every <c>…Styles</c> class reads the same.</summary>
internal static class MaterialStyle
{
    /// <summary>Freezes a style that is being built and returns it, for <c>s_x ??= Freeze(new Style()…)</c>.</summary>
    internal static Style Freeze(Style style)
    {
        ArgumentNullException.ThrowIfNull(style);
        style.Freeze();
        return style;
    }

    /// <summary>Freezes a style at the end of its chain: <c>new Style()….Frozen()</c>.</summary>
    internal static Style Frozen(this Style style) => Freeze(style);
}
