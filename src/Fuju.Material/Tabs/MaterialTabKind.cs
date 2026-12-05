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


/// <summary>Primary (top-level) or secondary (within-page) Material tab treatment.</summary>
public enum MaterialTabKind : byte
{
    /// <summary>Top-level destination tabs.</summary>
    Primary,
    /// <summary>Tabs within a content area.</summary>
    Secondary
}
