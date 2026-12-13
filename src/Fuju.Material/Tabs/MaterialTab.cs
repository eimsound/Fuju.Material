namespace Fuju.Material;

/// <summary>One tab of a tab row: its label and an optional icon.</summary>
/// <param name="Label">The tab's text, which is also its accessible name.</param>
/// <param name="Icon">An icon, or <see langword="null"/>.</param>
/// <param name="IsEnabled">Whether the tab can be selected.</param>
/// <param name="IconAbove">
/// Whether the icon sits above the label in a 72-pixel tab, as Tab.kt's <c>Tab(text, icon)</c> lays them out, rather than
/// before it in a 48-pixel one, as <c>LeadingIconTab</c> does.
/// </param>
public sealed record MaterialTab(string Label, Node? Icon = null, bool IsEnabled = true, bool IconAbove = false);
