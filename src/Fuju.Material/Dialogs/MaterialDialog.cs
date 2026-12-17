using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material alerts, custom surfaces and full-screen dialogs.</summary>
public static class MaterialDialog
{
    // Source: DialogTokens.ContainerElevation: ElevationTokens.Level3 (6 dp). Ours: AlertDialogContent passes its Surface
    // no shadow elevation, because the platform's dialog window casts the shadow; here the surface casts it.
    internal static readonly ElevationToken ContainerElevation = MaterialElevation.Level3Popup;

    internal static MaterialDialogSession Show(WindowHost host, string title, Node content, Node confirmButton,
        Node? dismissButton, Node? icon, Node? initialFocus, Action? onDismiss, bool dismissOnClickOutside)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);
        return ShowAlert(host, title, confirmButton, Text(title).Wrap(), content, dismissButton, icon, initialFocus,
            onDismiss, dismissOnClickOutside, dismissOnEscape: true, onDismissRequest: null);
    }

    internal static MaterialDialogSession ShowAlert(WindowHost host, string accessibleName, Node confirmButton,
        Node? title, Node? text, Node? dismissButton, Node? icon, Node? initialFocus,
        Action? onDismiss, bool dismissOnClickOutside, bool dismissOnEscape, Action? onDismissRequest)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(confirmButton);
        Node body = MaterialDialogSession.AlertBody(title, text, confirmButton, dismissButton, icon);
        return Open(host, accessibleName, body, initialFocus ?? confirmButton, onDismiss, dismissOnClickOutside,
            dismissOnEscape, onDismissRequest, fullScreen: false, customSurface: false);
    }

    internal static MaterialDialogSession ShowBasic(WindowHost host, string accessibleName, Node content,
        Node? initialFocus, Action? onDismiss, bool dismissOnClickOutside, bool dismissOnEscape, Action? onDismissRequest)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        ArgumentNullException.ThrowIfNull(content);
        return Open(host, accessibleName, new BasicContent(content), initialFocus, onDismiss, dismissOnClickOutside,
            dismissOnEscape, onDismissRequest, fullScreen: false, customSurface: true);
    }

    internal static MaterialDialogSession ShowFullScreen(WindowHost host, string title, Node content, Node confirmButton,
        Node? dismissButton, Node? initialFocus, Action? onDismiss)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(confirmButton);
        Node body = MaterialDialogSession.FullScreenBody(title, content, confirmButton, dismissButton);
        return Open(host, title, body, initialFocus ?? confirmButton, onDismiss, dismissOnClickOutside: false,
            dismissOnEscape: true, onDismissRequest: null, fullScreen: true, customSurface: false);
    }

    private static MaterialDialogSession Open(WindowHost host, string name, Node body, Node? initialFocus,
        Action? onDismiss, bool dismissOnClickOutside, bool dismissOnEscape, Action? onDismissRequest,
        bool fullScreen, bool customSurface)
    {
        bool FocusInitial() => initialFocus is not null && body.IsAncestorOrSelf(initialFocus) && initialFocus.Focus();
        var session = new MaterialDialogSession(host, body, () => name, FocusInitial, onDismiss, dismissOnClickOutside,
            fullScreen, onDismissRequest, dismissOnEscape: dismissOnEscape, customSurface: customSurface);
        session.Show();
        return session;
    }

    // Source: AlertDialog.kt, DialogMinWidth, DialogMaxWidth.
    internal const float MinWidth = 280;
    internal const float MaxWidth = 560;

    // Source: AlertDialog.kt, BasicAlertDialog uses a Box with propagateMinConstraints = true.
    private sealed class BasicContent : Layout
    {
        internal BasicContent(Node content)
        {
            AddChild(content);
            this.MinWidth(MaterialDialog.MinWidth).MaxWidth(MaterialDialog.MaxWidth);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = constraints.Min;
            for (int i = 0; i < children.Count; i++)
            {
                Size child = children[i].Measure(constraints);
                size = new Size(Math.Max(size.Width, child.Width), Math.Max(size.Height, child.Height));
                children[i].Place(0, 0);
            }
            return size;
        }
    }
}
