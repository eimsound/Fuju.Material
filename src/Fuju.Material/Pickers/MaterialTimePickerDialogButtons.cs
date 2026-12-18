namespace Fuju.Material;

/// <summary>A caller's confirm and dismiss buttons for a time picker dialog, each built around the dialog's own
/// action.</summary>
/// <param name="confirm">Builds the confirm button from the action that commits a valid time; <see langword="null"/>
/// for the dialog's OK.</param>
/// <param name="dismiss">Builds the dismiss button from the action that cancels; <see langword="null"/> for the
/// dialog's Cancel.</param>
internal readonly struct MaterialTimePickerDialogButtons(Func<Action, Node>? confirm, Func<Action, Node>? dismiss)
{
    internal Func<Action, Node>? Confirm { get; } = confirm;

    internal Func<Action, Node>? Dismiss { get; } = dismiss;
}
