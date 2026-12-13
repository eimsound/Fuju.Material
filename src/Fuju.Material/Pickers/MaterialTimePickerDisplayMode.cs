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

/// <summary>Time input mode presented by <see cref="MaterialTimePickerNode"/>.</summary>
public enum MaterialTimePickerDisplayMode : byte
{
    /// <summary>Displays the clock dial, which is TimePickerDialog.kt's TimePickerDisplayMode's <c>Picker</c> mode.</summary>
    Picker,
    /// <summary>Displays validated hour and minute text fields.</summary>
    Input,

    /// <summary>Displays two scrolling wheels, one for hours and one for minutes, as TimeScroll does.</summary>
    Scroll
}
