using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The active clock hand.</summary>
public enum MaterialTimePickerPart : byte
{
    /// <summary>The hour hand or field.</summary>
    Hour,
    /// <summary>The minute hand or field.</summary>
    Minute
}
