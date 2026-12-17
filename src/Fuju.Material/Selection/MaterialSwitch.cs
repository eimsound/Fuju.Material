using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Controls;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 Expressive switch with the standard and checked-icon configurations supported by Compose.</summary>
public static class MaterialSwitch
{
    // Source: androidx.compose.material3 1.5.0, tokens/SwitchTokens.kt and Switch.kt.
    // The measurements a caller reads off the control, kept here rather than in the styles, which draw with them
    // and declare no constants of their own.
    /// <summary>The track width.</summary>
    public const float TrackWidth = 52;
    /// <summary>The track height.</summary>
    public const float TrackHeight = 32;
    /// <summary>The thumb indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The unselected handle size.</summary>
    public const float UnselectedHandleSize = 16;
    /// <summary>The selected and icon handle size.</summary>
    public const float SelectedHandleSize = 24;
    /// <summary>The pressed handle size.</summary>
    public const float PressedHandleSize = 28;
    /// <summary>The track outline width.</summary>
    public const float TrackOutlineWidth = 2;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;
    /// <summary>The unselected thumb's start offset, centered within the track.</summary>
    public const float UncheckedOffset = 8;
    /// <summary>The selected thumb's start offset.</summary>
    public const float CheckedOffset = 24;
    /// <summary>The pressed unselected thumb's start offset.</summary>
    public const float PressedUncheckedOffset = 2;
    /// <summary>The pressed selected thumb's start offset.</summary>
    public const float PressedCheckedOffset = 22;
    /// <summary>The disabled track opacity.</summary>
    public const float DisabledTrackOpacity = 0.12f;

    /// <summary>Creates a standard switch with an optional accessible label.</summary>
    internal static RowLayout Create(Func<bool> isChecked, Action<bool> setChecked, string? label = null) => Build(isChecked, setChecked, label, false);
    /// <summary>Creates a switch that shows the Compose-supported check icon in its selected thumb.</summary>
    internal static RowLayout WithIcon(Func<bool> isChecked, Action<bool> setChecked, string? label = null) => Build(isChecked, setChecked, label, true);

    private static RowLayout Build(Func<bool> isChecked, Action<bool> setChecked, string? label, bool withIcon)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(setChecked);
        RowLayout target = Row().MinWidth(MaterialSwitch.TouchTargetSize)
            .MinHeight(MaterialSwitch.TouchTargetSize).AlignItems(Align.Center)
            // Source: Clickable.kt, KeyEvent.isEnter: Enter toggles as Space does.
            .Style(MaterialSwitchStyles.Root).Checkable(isChecked, setChecked, keypad: false).ClicksOnEnter()
            .Role(SemanticRole.Switch);
        if (label is not null)
            target.AccessibleName(label);

        var track = new MaterialSwitchTrack(isChecked, target, withIcon)
            .Width(MaterialSwitch.TrackWidth).Height(MaterialSwitch.TrackHeight);
        // Source: Switch.kt draws the inset focus ring around the track when the theme asks for it, and nothing else there;
        // the thumb's ripple shows hover, press and, otherwise, the focus layer.
        bool insetRing = MaterialRipple.DefaultFocusIndicator == MaterialFocusIndicator.InsetRing;
        var trackFeedback = new MaterialRipple(MaterialColors.Secondary, MaterialCorners.Full)
        {
            KeyboardRipple = false,
            FocusIndicator = MaterialFocusIndicator.InsetRing,
            FollowsHover = false,
            FollowsFocus = insetRing,
        };
        Node visual = trackFeedback.Wrap(track, target);
        target.Add(visual);
        if (label is not null)
            target.Add(SelectionIndication.Label(label));
        return target;
    }
}

