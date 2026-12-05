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


/// <summary>A caller-defined tab label and optional leading icon/content slot.</summary>
public sealed record MaterialTab(string Label, Node? Icon = null, bool IsEnabled = true);
