using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Horizontal and vertical Material 3 dividers.</summary>
public static class MaterialDivider
{
    /// <summary>Creates a full-width horizontal divider with a logical start/end inset.</summary>
    internal static Node Horizontal(float thickness = MaterialDividerTokens.Thickness, float startInset = 0, float endInset = 0)
    {
        Validate(thickness, startInset, endInset);
        Node line = Stack().Height(thickness).Grow().Background(MaterialDividerTokens.Color);
        return Row(Spacer().Width(startInset), line, Spacer().Width(endInset)).Height(thickness).Semantics(s => s.Hidden());
    }

    /// <summary>Creates a full-height vertical divider with a logical top/bottom inset.</summary>
    internal static Node Vertical(float thickness = MaterialDividerTokens.Thickness, float topInset = 0, float bottomInset = 0)
    {
        Validate(thickness, topInset, bottomInset);
        Node line = Stack().Width(thickness).Grow().Background(MaterialDividerTokens.Color);
        return Column(Spacer().Height(topInset), line, Spacer().Height(bottomInset)).Width(thickness).Semantics(s => s.Hidden());
    }

    private static void Validate(float thickness, float first, float second)
    {
        if (!float.IsFinite(thickness) || thickness <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }
        if (!float.IsFinite(first) || first < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(first));
        }
        if (!float.IsFinite(second) || second < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(second));
        }
    }
}
