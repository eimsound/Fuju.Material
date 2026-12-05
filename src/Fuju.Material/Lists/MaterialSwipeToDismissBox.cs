namespace Fuju.Material;

/// <summary>Material 3's swipe-to-dismiss box: a row that dismisses to either side, over a background showing what it does.</summary>
public static class MaterialSwipeToDismissBox
{
    /// <summary>
    /// Creates a dismissible row.
    /// </summary>
    /// <param name="state">The row's state, which the caller keeps to reset or dismiss it from elsewhere.</param>
    /// <param name="content">The row itself, which is what moves.</param>
    /// <param name="background">
    /// What shows beneath the row while it moves — usually the action the swipe performs. It fills the row's box.
    /// </param>
    /// <param name="onDismiss">
    /// Called once each time the row comes to rest dismissed: <see langword="true"/> when it went towards the reading
    /// direction's end. <paramref name="state"/>'s <see cref="MaterialSwipeToDismissBoxState.SettledValue"/> names the
    /// direction as a value. A delegate carries a bool rather than the enum, since a delegate over an enum boxes it
    /// (FUJU0205).
    /// </param>
    /// <param name="enableStartToEnd">Whether a swipe towards the reading direction's end dismisses it.</param>
    /// <param name="enableEndToStart">Whether a swipe against the reading direction dismisses it.</param>
    /// <param name="gesturesEnabled">Whether the row can be dragged at all; the state still scriptable when it cannot.</param>
    internal static MaterialSwipeToDismissBoxNode Create(
        MaterialSwipeToDismissBoxState state,
        Node content,
        Node? background = null,
        Action<bool>? onDismiss = null,
        bool enableStartToEnd = true,
        bool enableEndToStart = true,
        bool gesturesEnabled = true) =>
        new(state, content, background, enableStartToEnd, enableEndToStart, gesturesEnabled, onDismiss);
}
