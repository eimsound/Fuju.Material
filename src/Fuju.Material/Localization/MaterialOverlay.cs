namespace Fuju.Material;

/// <summary>Connects each modal layer to the locale and direction of the control which opened it.</summary>
internal static class MaterialOverlay
{
    // Ours: the window mounts a modal layer outside the opening subtree. Some layers return to the
    // page and are shown again. Only subscribe to the opening subtree while the layer is up.
    private sealed class Connection(Node source, Node overlay)
    {
        private readonly Scope _lifetime = new();
        private readonly bool _inherit = overlay.FlowDirection == LayoutDirection.Inherit;
        internal Node Layer => overlay;

        internal void Attach()
        {
            overlay.Provide(UiLocale.Key, UiLocale.System);
            _lifetime.Run(() => overlay.Provide(UiLocale.Key, Locale));
            FollowDirection();
        }

        private UiLocale Locale() => source.IsMounted ? UiLocale.At(source) : UiLocale.System;

        // An explicit direction on the window or a parent can differ from the language's direction.
        // Follow the actual layout, including changes made while the layer is open.
        internal void FollowDirection()
        {
            if (_inherit && source.IsMounted)
                overlay.FlowDirection = source.ResolvedDirection;
        }

        internal void Detach()
        {
            _lifetime.Dispose();
            if (_inherit)
                overlay.FlowDirection = LayoutDirection.Inherit;
        }
    }

    private sealed class Layers : WindowExtension
    {
        internal readonly List<Connection> Open = [];

        public override void OnAfterLayout()
        {
            foreach (var connection in Open)
                connection.FollowDirection();
        }

        public override void OnClosed()
        {
            foreach (var connection in Open)
                connection.Detach();
            Open.Clear();
        }
    }

    private static readonly WindowExtensionSlot<Layers> Slot = new();

    internal static void Show(WindowHost host, Node overlay, Node? owner = null)
    {
        // A command can have disabled its button by the time its handler opens the dialog.
        Node? source = owner ?? host.FocusedNode ?? host.LastFocused ?? host.Root;
        if (source is { IsMounted: true } && !overlay.IsAncestorOrSelf(source))
        {
            var connection = new Connection(source, overlay);
            connection.Attach();
            host.GetOrCreateExtension(Slot, static () => new Layers()).Open.Add(connection);
        }
        host.ShowOverlay(overlay, modal: true);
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

    internal static void Remove(WindowHost? host, Node overlay)
    {
        host ??= overlay.WindowHost;
        host?.RemoveOverlay(overlay);
        if (host?.GetExtension(Slot) is not { } layers)
            return;
        for (int i = 0; i < layers.Open.Count; i++)
        {
            Connection connection = layers.Open[i];
            if (connection.Layer != overlay)
                continue;
            layers.Open.RemoveAt(i);
            connection.Detach();
            if (layers.Open.Count == 0)
                host.SetExtension(Slot, null);
            break;
        }
    }
}
