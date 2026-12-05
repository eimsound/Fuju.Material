using Fuju.Accessibility;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 side sheet variants.</summary>
public static class MaterialSideSheet
{
    /// <summary>Maximum width of a side sheet.</summary>
    public const float MaximumWidth = 400;
    /// <summary>Creates a standard side sheet alongside the caller's content.</summary>
    internal static Node Standard(Node content, Node sheet, bool? rightToLeft = null, MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet);
        Node panel = MaterialSheetSession.Surface(sheet, MaximumWidth, "Side sheet", null, SheetEdge.Side, rightToLeft);
        panel.Role(SemanticRole.Dialog).Semantics(s => s.Name("Side sheet").Modal(false));
        var layout = new MaterialStandardSideLayout(content, panel, MaximumWidth, rightToLeft);
        if (rightToLeft is { } rtl)
        {
            layout.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        }
        return layout;
    }
    /// <summary>Shows a modal side sheet over the current window.</summary>
    internal static MaterialSheetSession ShowModal(WindowHost host, Node content, string accessibleName = "Side sheet",
        Action? onDismiss = null, bool? rightToLeft = null, MaterialSheetMetrics? metrics = null,
        MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Side, accessibleName, onDismiss, rightToLeft, metrics);
    }
}
