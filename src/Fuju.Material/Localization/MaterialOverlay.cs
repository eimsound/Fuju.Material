namespace Fuju.Material;

/// <summary>Shows each modal layer as if it were placed inside the control which opened it.</summary>
internal static class MaterialOverlay
{
    // The layer inherits the opening subtree's theme, language, direction and provided values, and
    // follows them while it is up. A layer returned to the page loses its origin when it is removed.
    internal static void Show(WindowHost host, Node overlay, Node? owner = null)
    {
        // A command can have disabled its button by the time its handler opens the dialog.
        Node? source = owner ?? host.FocusedNode ?? host.LastFocused ?? host.Root;
        bool inherits = source is { IsMounted: true } && source.WindowHost == host && !overlay.IsAncestorOrSelf(source);
        host.ShowOverlay(overlay, modal: true, inherits ? source : null);
    }

    /// <summary>
    /// Gives focus back to <paramref name="had"/> after a press on a modal layer's scrim, which cleared it, when the layer
    /// <paramref name="stays"/> open and the node is still in it.
    /// </summary>
    internal static void KeepFocus(WindowHost host, Node overlay, Node? had, bool stays)
    {
        if (stays && host.FocusedNode is null && had is { IsMounted: true, IsFocusable: true } && overlay.IsAncestorOrSelf(had))
            had.Focus();
    }

    internal static void Remove(WindowHost? host, Node overlay) => (host ?? overlay.WindowHost)?.RemoveOverlay(overlay);
}
