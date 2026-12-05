using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The way a snackbar request completed.</summary>
public enum MaterialSnackbarResult : byte
{
    /// <summary>The message was dismissed by its timeout, close affordance, or host disposal.</summary>
    Dismissed,
    /// <summary>The message action was activated.</summary>
    ActionPerformed,
}
