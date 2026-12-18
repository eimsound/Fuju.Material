using Fuju.Testing;

namespace Fuju.Material.Tests;

internal static class ShownText
{
    /// <summary>What a field shows, which assistive technology reads: its value after its output transformation.</summary>
    internal static string Of(UITest ui, MaterialTextFieldNode field) => ui.AccessibleElementOf(field.Editor)?.Value ?? "";
}
