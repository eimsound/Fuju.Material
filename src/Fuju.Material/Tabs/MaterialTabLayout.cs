using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>Evenly distributed fixed tabs or content-sized horizontally scrollable tabs.</summary>
public enum MaterialTabLayout : byte
{
    /// <summary>Equal-width tabs filling the row.</summary>
    Fixed,
    /// <summary>Content-sized tabs in a horizontal scroll view.</summary>
    Scrollable
}
