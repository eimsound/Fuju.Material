using Fuju.Styling;

namespace Fuju.Material;

internal static class MaterialNavigationRailStyleExtensions
{
    internal static Style FreezeAndReturn(this Style style)
    {
        style.Freeze();
        return style;
    }
}
