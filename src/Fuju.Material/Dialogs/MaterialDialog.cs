using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A modal Material 3 basic dialog. Content is caller supplied and shown in a blocking overlay.</summary>
public static class MaterialDialog
{
    internal static readonly ElevationToken ContainerElevation = ElevationToken.Define(Elevation.ForDepth(6, false), Elevation.ForDepth(6, true), default);
    internal static readonly ColorToken Scrim = ColorToken.Define(
        Color.Hex(0x000000).WithAlpha(.32f), // Source: pinned Compose Material3 Dialog default scrim.
        Color.Hex(0x000000).WithAlpha(.32f), // Source: pinned Compose Material3 Dialog default scrim.
        HighContrastRole.Transparent);
    /// <summary>Shows a basic dialog with caller-built content and actions. The confirmation action receives initial focus by default.</summary>
    internal static MaterialDialogSession Show(WindowHost host, string title, Node content, Node confirmButton,
        Node? dismissButton = null, Node? icon = null, Node? initialFocus = null,
        Action? onDismiss = null, bool dismissOnClickOutside = true)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(confirmButton);
        var session = new MaterialDialogSession(host, title, content, confirmButton, dismissButton, icon, initialFocus, onDismiss, dismissOnClickOutside, fullScreen: false);
        session.Show();
        return session;
    }

    /// <summary>Shows a full-screen dialog with a pinned title and action bar. Dismissal is explicit or via Escape.</summary>
    internal static MaterialDialogSession ShowFullScreen(WindowHost host, string title, Node content, Node confirmButton,
        Node? dismissButton = null, Node? initialFocus = null, Action? onDismiss = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(confirmButton);
        var session = new MaterialDialogSession(host, title, content, confirmButton, dismissButton, null, initialFocus, onDismiss, false, fullScreen: true);
        session.Show();
        return session;
    }
}

