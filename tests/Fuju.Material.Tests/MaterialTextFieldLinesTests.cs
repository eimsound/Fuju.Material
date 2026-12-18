using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>A multi-line field's least and most lines, against TextField.kt's minLines and maxLines.</summary>
[TestClass]
public sealed class MaterialTextFieldLinesTests
{
    private static float Line(MaterialTextFieldNode field) =>
        field.Editor.ResolveInheritedFont(field.WindowHost!.TextSystem).LineHeight;

    private static float Padding(MaterialTextFieldNode field) =>
        field.Editor.ContentPadding.Top + field.Editor.ContentPadding.Bottom;

    [TestMethod]
    [DataRow(MaterialTextFieldVariant.Filled)]
    [DataRow(MaterialTextFieldVariant.Outlined)]
    public void AFieldIsAtLeastItsLeastLinesAndScrollsPastItsMost(MaterialTextFieldVariant variant)
    {
        var text = new Signal<string>("one");
        MaterialTextFieldNode field = variant == MaterialTextFieldVariant.Filled
            ? MaterialUI.FilledTextField(() => text.Value, v => text.Value = v, multiline: true)
            : MaterialUI.OutlinedTextField(() => text.Value, v => text.Value = v, multiline: true);
        field.MinLines = 3;
        field.MaxLines = 5;
        using var ui = UITest.Mount(() => Column(field.Label("Notes")).Theme(MaterialTheme.Light), new Size(320, 600));
        float line = Line(field);
        Assert.IsTrue(line > 0);
        // Source: TextFieldImpl.kt and HeightInLinesModifier.kt, heightInLines(minLines, maxLines): the input is at least
        // minLines and at most maxLines tall.
        Assert.AreEqual(Padding(field) + 3 * line, UITest.BoundsOf(field.Editor).Height, .6f, "one line of text, three lines tall");
        text.Value = "1\n2\n3\n4";
        ui.RunUntilIdle();
        Assert.AreEqual(Padding(field) + 4 * line, UITest.BoundsOf(field.Editor).Height, .6f, "four lines grow it");
        text.Value = "1\n2\n3\n4\n5\n6\n7\n8";
        ui.RunUntilIdle();
        Assert.AreEqual(Padding(field) + 5 * line, UITest.BoundsOf(field.Editor).Height, .6f, "eight lines stop at five");
        Assert.IsTrue(ui.Focus(field.Editor));
        ui.Press(Key.End, KeyModifiers.Control);
        ui.RunUntilIdle();
        Assert.AreEqual(Padding(field) + 5 * line, UITest.BoundsOf(field.Editor).Height, .6f, "the editor scrolls instead");
        field.MaxLines = 6;
        ui.RunUntilIdle();
        Assert.AreEqual(Padding(field) + 6 * line, UITest.BoundsOf(field.Editor).Height, .6f, "a new limit takes effect at once");
        text.Value = "x";
        ui.RunUntilIdle();
        Assert.AreEqual(Padding(field) + 3 * line, UITest.BoundsOf(field.Editor).Height, .6f);
        field.MinLines = 4;
        ui.RunUntilIdle();
        Assert.AreEqual(Padding(field) + 4 * line, UITest.BoundsOf(field.Editor).Height, .6f, "so does a new least");
    }

    [TestMethod]
    public void TheLinesAreCheckedAndDefaultToGrowingWithoutLimit()
    {
        MaterialTextFieldNode field = MaterialUI.FilledTextField("", multiline: true);
        Assert.AreEqual(1, field.MinLines);
        Assert.AreEqual(int.MaxValue, field.MaxLines);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => field.MinLines = 0);
        field.MaxLines = 2;
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => field.MinLines = 3);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => field.MaxLines = 0);
        MaterialTextFieldNode single = MaterialUI.FilledTextField("");
        Assert.ThrowsExactly<InvalidOperationException>(() => single.MaxLines = 3, "a single-line field has one line");
    }
}
