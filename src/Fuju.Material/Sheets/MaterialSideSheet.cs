using Fuju.Accessibility;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 side sheet variants.</summary>
/// <remarks>
/// Ours: androidx.compose.material3 has no side sheet. These follow the official side sheet spec for their shape and
/// placement, and share the bottom sheet's scrim, motion and drag.
/// </remarks>
public static class MaterialSideSheet
{
    /// <summary>Maximum width of a side sheet.</summary>
    // Ours: the official side sheet spec's maximum width.
    public const float MaximumWidth = 400;

    /// <summary>Creates a standard side sheet alongside the caller's content.</summary>
    internal static Node Standard(Node content, Node sheet, bool? rightToLeft = null, MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet);
        Node panel = MaterialSheetSession.Surface(sheet, MaximumWidth, SheetEdge.Side, shape: shape);
        panel.Role(SemanticRole.Dialog).DefaultName(static () => MaterialText.SideSheet).Semantics(static s => s.Modal(false));
        var layout = new MaterialStandardSideLayout(content, panel, MaximumWidth, rightToLeft);
        if (rightToLeft is { } rtl)
        {
            layout.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        }
        return layout;
    }

    /// <summary>Shows a modal side sheet over the current window.</summary>
    internal static MaterialSheetSession ShowModal(WindowHost host, Node content, string? accessibleName = null,
        Action? onDismiss = null, bool? rightToLeft = null, MaterialPolygon? shape = null,
        MaterialModalSheetOptions options = default)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Side, accessibleName, onDismiss, rightToLeft, shape,
            options: options);
    }
}
