using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 modal bottom sheet surface and dismissal behavior.</summary>
public static class MaterialBottomSheet
{
    /// <summary>Maximum width of a modal bottom sheet.</summary>
    public const float MaximumWidth = 640;
    /// <summary>Shows a modal bottom sheet over the current window and returns a handle to close it.</summary>
    public static MaterialSheetSession Show(WindowHost host, Node content, string accessibleName = "Bottom sheet", Action? onDismiss = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Bottom, accessibleName, onDismiss);
    }
}

/// <summary>Material 3 side sheet variants.</summary>
public static class MaterialSideSheet
{
    /// <summary>Maximum width of a side sheet.</summary>
    public const float MaximumWidth = 400;
    /// <summary>Creates a standard side sheet alongside the caller's content.</summary>
    public static Node Standard(Node content, Node sheet, Action onClose, bool? rightToLeft = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet); ArgumentNullException.ThrowIfNull(onClose);
        Node panel = MaterialSheetSession.Surface(sheet, MaximumWidth, "Side sheet", onClose, SheetEdge.Side, rightToLeft);
        panel.Role(SemanticRole.Dialog).Semantics(s => s.Name("Side sheet").Modal(false));
        var layout = new MaterialStandardSideLayout(content, panel, MaximumWidth, rightToLeft);
        if (rightToLeft is { } rtl) layout.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        return layout;
    }
    /// <summary>Shows a modal side sheet over the current window.</summary>
    public static MaterialSheetSession ShowModal(WindowHost host, Node content, string accessibleName = "Side sheet", Action? onDismiss = null, bool? rightToLeft = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Side, accessibleName, onDismiss, rightToLeft);
    }
}

internal enum SheetEdge { Bottom, Side }

/// <summary>A caller-controlled modal sheet. Dispose or close it to dismiss.</summary>
public sealed class MaterialSheetSession : IDisposable
{
    private readonly WindowHost _host; private readonly Node _overlay; private readonly Action? _onDismiss;
    private readonly Node? _returnFocus; private bool _closed;
    private readonly Node _content; private readonly ScrollViewNode _scroll;
    private MaterialSheetSession(WindowHost host, Node overlay, Action? onDismiss, Node content, ScrollViewNode scroll)
    { _host = host; _overlay = overlay; _onDismiss = onDismiss; _returnFocus = host.FocusedNode ?? host.LastFocused; _content = content; _scroll = scroll; }
    /// <summary>Whether the sheet is still open.</summary>
    public bool IsOpen => !_closed;
    /// <summary>Dismisses the sheet and invokes the dismiss callback.</summary>
    public void Close() => Dismiss(true);
    /// <summary>Dismisses the sheet without invoking the dismiss callback.</summary>
    public void Dispose() => Dismiss(false);
    private void Dismiss(bool notify)
    {
        if (_closed) return; _closed = true; _host.RemoveOverlay(_overlay); _scroll.Detach(_content);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
        if (notify) _onDismiss?.Invoke();
    }
    internal static MaterialSheetSession Show(WindowHost host, Node content, SheetEdge edge, string name, Action? onDismiss, bool? rightToLeft = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        MaterialSheetSession? session = null;
        Node scrim = Stack().Background(MaterialColors.Scrim).Opacity(.32f)
            .Clickable(() => session?.Close()).Focusable(false).TabStop(false).AccessibilityHidden().TestId("material-sheet-scrim");
        ScrollViewNode scroll = ScrollView(content, ScrollAxes.Vertical);
        Node panel = Surface(content, edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth : MaterialSideSheet.MaximumWidth, name, () => session?.Close(), edge, rightToLeft, scroll, allowDrag: true)
            .TestId(edge == SheetEdge.Bottom ? "material-bottom-sheet" : "material-side-sheet");
        Node overlay = new MaterialModalSheetLayout(scrim, panel, edge,
            edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth : MaterialSideSheet.MaximumWidth, rightToLeft, host);
        overlay.FocusScope(contain: true).TestId("material-sheet-overlay")
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(name).Modal(true));
        void Escape(KeyEventArgs e)
        {
            if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape) { session?.Close(); e.Handled = true; }
        }
        overlay.OnControlKeyDown(Escape, first: true);
        session = new MaterialSheetSession(host, overlay, onDismiss, content, scroll);
        host.ShowOverlay(overlay, modal: true);
        if (!FocusFirstFocusable(content))
        {
            panel.Focus();
        }
        return session;
    }
    internal static Node Surface(Node content, float maxWidth, string name, Action? dismiss = null, SheetEdge edge = SheetEdge.Side, bool? rightToLeft = null, ScrollViewNode? scroll = null, bool allowDrag = false)
    {
        scroll ??= ScrollView(content, ScrollAxes.Vertical);
        scroll.Focusable(false).TestId("material-sheet-scroll");
        Node close = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(48).Padding(new Insets(12, 8)).Clickable(dismiss ?? (() => { }))
            .Focusable().Role(SemanticRole.Button).AccessibleName("Close " + name).TestId("material-sheet-close");
        Node surface = new MaterialSheetSurfaceLayout(close, scroll, maxWidth)
            .Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(edge == SheetEdge.Bottom ? new RelativeCornerRadii(28, 28, 0, 0) : new RelativeCornerRadii(16))
            .Focusable().TabStop(false).TestId("material-sheet-surface");
        if (allowDrag && dismiss is not null) surface.Draggable(e =>
        {
            if (e.Phase != DragPhase.Moved) return;
            bool rtl = rightToLeft ?? surface.IsRightToLeft;
            bool outward = edge == SheetEdge.Bottom ? e.Total.Y > 96 : rtl ? e.Total.X < -96 : e.Total.X > 96;
            if (outward) dismiss();
        });
        return surface;
    }
    private static bool FocusFirstFocusable(Node node)
    {
        if (!node.IsVisible || !node.IsEffectivelyEnabled) return false;
        if (node.IsFocusable && node.Focus()) return true;
        foreach (Node child in node.Children) if (FocusFirstFocusable(child)) return true;
        return false;
    }
}

internal sealed class MaterialSheetSurfaceLayout : Layout
{
    private const float Inset = 16, CloseHeight = 48, MaxHeight = 720;
    private readonly float _maxWidth;
    public MaterialSheetSurfaceLayout(Node close, ScrollViewNode scroll, float maxWidth) { _maxWidth = maxWidth; AddChild(close); AddChild(scroll); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = Math.Min(_maxWidth, constraints.HasBoundedWidth ? constraints.MaxWidth : _maxWidth);
        float maxHeight = Math.Min(MaxHeight, constraints.HasBoundedHeight ? constraints.MaxHeight : MaxHeight);
        float insideWidth = Math.Max(0, width - 2 * Inset);
        float closeHeight = Math.Min(CloseHeight, maxHeight);
        children[0].Measure(Constraints.Tight(new Size(insideWidth, closeHeight)));
        float scrollHeight = Math.Max(0, maxHeight - closeHeight - 2 * Inset);
        children[1].Measure(new Constraints(insideWidth, insideWidth, 0, scrollHeight));
        float height = Math.Min(maxHeight, closeHeight + children[1].Size.Height + 2 * Inset);
        Size size = constraints.Constrain(new Size(width, height));
        children[0].Place(Inset, Math.Min(Inset, Math.Max(0, size.Height - closeHeight)));
        children[1].Place(Inset, Math.Min(size.Height, Inset + closeHeight));
        return size;
    }
}

internal sealed class MaterialModalSheetLayout : Layout
{
    private readonly SheetEdge _edge; private readonly float _maxWidth; private readonly WindowHost _host;
    public MaterialModalSheetLayout(Node scrim, Node panel, SheetEdge edge, float maxWidth, bool? rightToLeft, WindowHost host)
    { _edge = edge; _maxWidth = maxWidth; _host = host; AddChild(scrim); AddChild(panel); if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? Math.Min(constraints.MaxWidth, _host.Size.Width) : _host.Size.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, _host.Size.Height) : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));
        children[0].Measure(Constraints.Tight(size)); children[0].Place(0, 0);
        float panelWidth = Math.Min(size.Width, _maxWidth);
        float panelHeight = Math.Min(size.Height, 720);
        children[1].Measure(new Constraints(panelWidth, panelWidth, 0, panelHeight));
        panelHeight = children[1].Size.Height;
        if (_edge == SheetEdge.Bottom) children[1].Place((size.Width - panelWidth) / 2, size.Height - panelHeight);
        else children[1].Place(size.Width - panelWidth, (size.Height - panelHeight) / 2);
        return size;
    }
}

internal sealed class MaterialStandardSideLayout : Layout
{
    private readonly float _maxPanelWidth;
    public MaterialStandardSideLayout(Node content, Node panel, float maxPanelWidth, bool? rightToLeft) { _maxPanelWidth = maxPanelWidth; AddChild(content); AddChild(panel); if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : children[0].Measure(constraints).Width + _maxPanelWidth;
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight : Math.Max(children[0].Measure(constraints).Height, children[1].Measure(constraints).Height);
        Size size = constraints.Constrain(new Size(width, height));
        float panelWidth = Math.Min(_maxPanelWidth, size.Width / 2);
        float contentWidth = Math.Max(0, size.Width - panelWidth);
        children[0].Measure(new Constraints(contentWidth, contentWidth, size.Height, size.Height)); children[0].Place(0, 0);
        children[1].Measure(new Constraints(panelWidth, panelWidth, 0, size.Height)); children[1].Place(contentWidth, 0);
        return size;
    }
}
