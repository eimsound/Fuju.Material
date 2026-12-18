namespace Fuju.Material;

/// <summary>How a modal sheet is dismissed and moved, as Compose's <c>ModalBottomSheet</c> parameters set it.</summary>
/// <remarks>Each default is the reference's: the flags name what is turned off.</remarks>
internal readonly struct MaterialModalSheetOptions
{
    internal MaterialModalSheetOptions(Func<bool>? confirmHide, bool gesturesDisabled = false,
        bool keepsOnClickOutside = false, bool keepsOnEscape = false, float? maxWidth = null, bool hidesDragHandle = false)
    {
        ConfirmHide = confirmHide;
        GesturesDisabled = gesturesDisabled;
        KeepsOnClickOutside = keepsOnClickOutside;
        KeepsOnEscape = keepsOnEscape;
        MaxWidth = maxWidth;
        HidesDragHandle = hidesDragHandle;
    }

    /// <summary>Asked before the sheet hides.</summary>
    internal Func<bool>? ConfirmHide { get; }

    /// <summary>Whether drags leave the sheet where it is.</summary>
    internal bool GesturesDisabled { get; }

    /// <summary>Whether a press on the scrim leaves the sheet open.</summary>
    internal bool KeepsOnClickOutside { get; }

    /// <summary>Whether Escape leaves the sheet open.</summary>
    internal bool KeepsOnEscape { get; }

    /// <summary>The sheet's maximum width, or <see langword="null"/> for its edge's default.</summary>
    internal float? MaxWidth { get; }

    /// <summary>Whether the sheet is shown without its drag handle.</summary>
    internal bool HidesDragHandle { get; }
}
