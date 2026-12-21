using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Typography;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// The Material text fields through a fake window: the filled and outlined geometry, the floating label and its cutout,
/// the Material state colours, the caret, selection and placeholder, editing and the input method, right-to-left
/// layout, icons and the disabled field. Rendering is checked from the scene and from read-back pixels.
/// </summary>
[TestClass]
public sealed class MaterialTextFieldTests
{
    private static readonly Color Background = Color.White;

    [TestMethod]
    public void AKeyboardHintReachesTheEditorAndPreservesTheKindOfField()
    {
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField("").InputPurpose(TextInputPurpose.Email);
        Assert.AreEqual(TextInputPurpose.Email, field.Editor.InputPurpose);
        MaterialTextFieldNode password = MaterialUI.FilledPasswordTextField(static () => "", static _ => { });
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => password.InputPurpose(TextInputPurpose.Email));
        Assert.AreEqual(TextInputPurpose.Password, password.Editor.InputPurpose);
    }

    private static void AssertPixel(Color expected, Pixel actual, string what)
    {
        Pixel want = Pixel.Of(expected);
        Assert.IsTrue(Pixel.Distance(want, actual) <= 1, $"{what}: expected {want.R},{want.G},{want.B},{want.A}; was {actual.R},{actual.G},{actual.B},{actual.A}");
    }

    private static Color Composite(Color top, Color bottom) =>
        new(
            (top.R * top.A) + (bottom.R * (1 - top.A)),
            (top.G * top.A) + (bottom.G * (1 - top.A)),
            (top.B * top.A) + (bottom.B * (1 - top.A)),
            1);

    private static UITest Show(Node content, Size? size = null) =>
        UITest.Mount(
            () => Column(content).AlignItems(Align.Start).Padding(20).Background(Background).Theme(MaterialTheme.Light),
            size ?? new Size(400, 220));

    private static Color[] GlyphColors(UITest ui, Rect area)
    {
        var colors = new List<Color>();
        foreach (MonoSprite sprite in ui.Scene.MonoSprites)
        {
            if (sprite.Bounds.X >= area.X - 1 && sprite.Bounds.Right <= area.Right + 1 &&
                sprite.Bounds.Y >= area.Y - 1 && sprite.Bounds.Bottom <= area.Bottom + 1 &&
                !colors.Contains(sprite.Color))
                colors.Add(sprite.Color);
        }

        return colors.ToArray();
    }

    private static bool HasGlyph(UITest ui, Rect area, Color color)
    {
        foreach (MonoSprite sprite in ui.Scene.MonoSprites)
        {
            if (sprite.Color == color &&
                sprite.Bounds.X >= area.X - 1 && sprite.Bounds.Right <= area.Right + 1 &&
                sprite.Bounds.Y >= area.Y - 1 && sprite.Bounds.Bottom <= area.Bottom + 1)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasQuad(UITest ui, Color color, Func<Quad, bool>? match = null)
    {
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (Pixel.Of(quad.Background) == Pixel.Of(color) && (match is null || match(quad)))
                return true;
        }

        return false;
    }

    [TestMethod]
    public void AFilledFieldHasTheMaterialHeightWidthAndFillAndFloatsItsLabelWithoutMovingTheEditor()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email"));
        Rect bounds = UITest.BoundsOf(field);
        Assert.AreEqual(280f, bounds.Width, 0.01f, "the 280 px reference width");
        Assert.AreEqual(56f, bounds.Height, 0.01f, "the 56 px minimum height");

        TextNode label = ui.FindByText("Email");
        Rect labelBounds = UITest.BoundsOf(label);
        Assert.AreEqual(24f, labelBounds.Height, 0.01f, "the resting label is body large (16/24)");
        Assert.AreEqual(16f, labelBounds.Y - bounds.Y, 0.01f, "the resting label is centred in the field");

        Image resting = ui.Capture();
        Color container = MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest);
        Color indicator = MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant);
        AssertPixel(container, resting[(int)(bounds.X + 220), (int)(bounds.Y + 28)], "the filled container");
        AssertPixel(indicator, resting[(int)(bounds.X + 220), (int)(bounds.Bottom - 1)], "the resting indicator");
        AssertPixel(Background, resting[(int)bounds.X, (int)bounds.Y], "the top corners are rounded");

        Rect editorBefore = UITest.BoundsOf(field.Editor);
        ui.Click(field);
        ui.RunAnimations();
        Assert.IsTrue(field.Editor.IsFocused, "the editor takes the focus");
        Rect editorAfter = UITest.BoundsOf(field.Editor);
        Assert.AreEqual(editorBefore, editorAfter, "focusing does not move or resize the editor");
        Assert.AreEqual(56f, UITest.BoundsOf(field).Height, 0.01f, "the field does not grow when the label floats");

        labelBounds = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(16f, labelBounds.Height, 0.01f, "the floating label is body small (12/16)");
        Assert.AreEqual(8f, labelBounds.Y - bounds.Y, 0.01f, "the floating label sits at the top of the fill");

        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Image focused = ui.Capture();
        AssertPixel(primary, focused[(int)(bounds.X + 220), (int)(bounds.Bottom - 1)], "the focused indicator");
        AssertPixel(primary, focused[(int)(bounds.X + 220), (int)(bounds.Bottom - 2)], "the focused indicator is 2 px");
        // Source: FilledTextFieldTokens.kt, CaretColor (Primary) and ErrorFocusCaretColor (Error).
        Assert.IsTrue(HasQuad(ui, primary, static q => q.Bounds.Width <= 1.5f && q.Bounds.Height > 4), "the caret is drawn in primary");
        field.ErrorText = "Required";
        ui.RunUntilIdle();
        Assert.IsTrue(HasQuad(ui, MaterialTheme.Light.Get(MaterialColors.Error), static q => q.Bounds.Width <= 1.5f && q.Bounds.Height > 4), "and in error while the field is invalid");
        field.ErrorText = "";
        ui.RunUntilIdle();
        Assert.IsTrue(HasGlyph(ui, labelBounds, primary), "the focused label is drawn in primary");
    }

    [TestMethod]
    public void APopulatedUnfocusedFieldKeepsItsLabelFloated()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email"));
        Rect bounds = UITest.BoundsOf(field);
        Rect editor = UITest.BoundsOf(field.Editor);
        field.Editor.Text = "ada@example.com";
        ui.RunAnimations();
        Assert.IsFalse(field.Editor.IsFocused);
        Rect label = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(16f, label.Height, 0.01f, "text keeps the label minimized");
        Assert.AreEqual(8f, label.Y - bounds.Y, 0.01f);
        Assert.AreEqual(bounds, UITest.BoundsOf(field), "the text does not change the field's bounds");
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "the text does not move the editor");
        Assert.IsFalse(field.Editor.ShowsInnerButton, "the Fluent clear button is not shown in a Material field");
    }

    [TestMethod]
    public void AnOutlinedFieldCutsTheTopStrokeAroundTheFloatedLabelOnly()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.OutlinedTextField().Label("Email"));
        Rect bounds = UITest.BoundsOf(field);
        float top = bounds.Y + 8; // The container starts under the half label line the field keeps above it.
        Color outline = MaterialTheme.Light.Get(MaterialColors.Outline);
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);

        Image resting = ui.Capture();
        AssertPixel(outline, resting[(int)bounds.X, (int)(top + 28)], "the resting left stroke");
        AssertPixel(outline, resting[(int)(bounds.Right - 1), (int)(top + 28)], "the resting right stroke");
        TextNode restingLabel = ui.FindByText("Email");
        Rect restingLabelBounds = UITest.BoundsOf(restingLabel);
        AssertPixel(outline, resting[(int)(restingLabelBounds.Right + 2), (int)top], "an empty unfocused field has no cutout");

        ui.Click(field);
        ui.RunAnimations();
        TextNode label = ui.FindByText("Email");
        Rect labelBounds = UITest.BoundsOf(label);
        float gapX = labelBounds.Right + 2; // Inside the 4 px gap, right of the glyphs.
        float strokeX = labelBounds.X - 6;  // Left of the 4 px gap.
        Image focused = ui.Capture();
        AssertPixel(primary, focused[(int)strokeX, (int)top], "the stroke left of the gap is primary");
        AssertPixel(primary, focused[(int)strokeX, (int)(top + 1)], "the focused stroke is 2 px");
        AssertPixel(Background, focused[(int)gapX, (int)top], "the top stroke is cut out around the label");
        AssertPixel(primary, focused[(int)(labelBounds.Right + 6), (int)top], "the stroke resumes after the 4 px cutout padding");
        Assert.AreEqual(0f, labelBounds.Y - top + (labelBounds.Height / 2), 0.01f, "the label is centred on the top stroke");
        Assert.IsTrue(HasGlyph(ui, labelBounds, primary), "the floated label paints over the top stroke");
    }

    [TestMethod]
    public void AnOutlinedFieldKeepsHalfTheMinimizedLabelsLineAboveItsContainer()
    {
        // Source: internal/TextFieldImpl.kt, topPaddingForLabelCutout: padding(top = minimizedLabelHalfHeight()), half of
        // body small's 16 px line, for a field whose label cuts into the outline; none without a label, for a filled
        // field or for a label above the container.
        MaterialTextFieldNode labelled = null!, plain = null!, filled = null!, above = null!;
        using UITest ui = Show(Column(
            labelled = MaterialUI.OutlinedTextField("x").Label("Email"),
            plain = MaterialUI.OutlinedTextField("x"),
            filled = MaterialUI.FilledTextField("x").Label("Other"),
            above = MaterialUI.OutlinedTextField("x").Label("Name", MaterialTextFieldLabelPosition.Above))
            .AlignItems(Align.Start), new Size(400, 400));
        Rect bounds = UITest.BoundsOf(labelled);
        Assert.AreEqual(64f, bounds.Height, 0.01f, "the 56 px container and the 8 px above it");
        Rect label = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(bounds.Y, label.Y, 0.01f, "the minimized label stays inside the field's own bounds");
        Assert.AreEqual(bounds.Y + 8f, UITest.BoundsOf(labelled.Editor).Y, 0.01f, "the editor starts with the container");
        Color outline = MaterialTheme.Light.Get(MaterialColors.Outline);
        Image image = ui.Capture();
        AssertPixel(outline, image[(int)(bounds.X + 200), (int)(bounds.Y + 8)], "the top stroke is 8 px down");
        AssertPixel(outline, image[(int)(bounds.X + 200), (int)(bounds.Bottom - 1)], "the bottom stroke ends the field");
        Assert.AreEqual(56f, UITest.BoundsOf(plain).Height, 0.01f, "a field without a label reserves nothing");
        Assert.AreEqual(56f, UITest.BoundsOf(filled).Height, 0.01f, "nor does a filled field");
        Assert.AreEqual(16f + 4f + 56f, UITest.BoundsOf(above).Height, 0.01f, "nor a label above the container");
    }

    [TestMethod]
    public void TheSupportingTextAndAnErrorShareTheirSlotAndTheErrorTurnsTheDecorationRed()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email").Supporting("We keep it private"));
        Rect bounds = UITest.BoundsOf(field);
        Rect editor = UITest.BoundsOf(field.Editor);
        Rect help = UITest.BoundsOf(ui.FindByText("We keep it private"));
        Assert.AreEqual(editor.Bottom + 4f, help.Y, 0.01f, "the supporting text is 4 px below the field");
        Assert.AreEqual(16f, help.X - bounds.X, 0.01f, "the supporting text is inset 16 px");

        Color error = MaterialTheme.Light.Get(MaterialColors.Error);
        ui.Click(field);
        ui.RunAnimations();
        field.ErrorText = "Enter an email address";
        ui.RunUntilIdle();
        Assert.IsTrue(field.IsError);
        Rect message = UITest.BoundsOf(ui.FindByText("Enter an email address"));
        Assert.AreEqual(help.Y, message.Y, 0.01f, "the error takes the supporting text's place");
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "the error does not move the editor");
        ui.RunAnimations();
        Image image = ui.Capture();
        AssertPixel(error, image[(int)(bounds.X + 220), (int)(editor.Bottom - 1)], "the indicator turns to error");
        Assert.IsTrue(HasGlyph(ui, UITest.BoundsOf(ui.FindByText("Email")), error), "the error label is drawn in error");

        field.ErrorText = "";
        ui.RunUntilIdle();
        Assert.IsFalse(field.IsError);
        Assert.IsTrue(ui.FindByText("We keep it private").IsVisible, "clearing the error brings the help back");
    }

    [TestMethod]
    public void SelectionUsesTheMaterialSelectionRoleAndThePlaceholderFadesWithTheInputPhase()
    {
        MaterialTextFieldNode field = null!;
        Node other = MaterialUI.TextButton("Other", static () => { });
        using UITest ui = Show(Column(field = MaterialUI.FilledTextField().Label("Name").Placeholder("Your name"), other),
            new Size(400, 300));
        Assert.AreEqual("Your name", field.PlaceholderText);
        Assert.AreEqual(0f, field.Editor.PlaceholderOpacity, "the resting label leaves no room for the placeholder");
        Assert.AreEqual("", field.Editor.PlaceholderText, "a hidden placeholder is not announced");

        // Source: internal/TextFieldImpl.kt, placeholderOpacity: UnfocusedEmpty to Focused on SlowEffects,
        // Focused to UnfocusedEmpty on FastEffects. The placeholder shows while its opacity is above zero.
        ui.Click(field);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float fadedIn = field.Editor.PlaceholderOpacity;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float fading = field.Editor.PlaceholderOpacity;
        Assert.IsTrue(fading is > 0 and < 1, $"focusing fades the placeholder in ({fading})");
        Assert.AreEqual("Your name", field.Editor.PlaceholderText);
        ui.RunAnimations();
        Assert.AreEqual(1f, field.Editor.PlaceholderOpacity);
        Color placeholder = MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant);
        Assert.IsTrue(HasGlyph(ui, UITest.BoundsOf(field.Editor), placeholder), "the placeholder is drawn in the Material placeholder role");
        ui.Type("abc");
        Assert.AreEqual("abc", field.Editor.Text);

        ui.PressShortcut(Key.FromCodePoint('A'));
        ui.RunUntilIdle();
        Color selection = MaterialTheme.Light.Get(MaterialColors.Primary);
        Assert.IsTrue(HasQuad(ui, selection), "the core selection follows the Material primary role");

        field.Editor.Text = "";
        ui.RunUntilIdle();
        Assert.AreEqual(1f, field.Editor.PlaceholderOpacity, "the focused label stays floated, so the placeholder stays");

        Assert.IsTrue(ui.Focus(other));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float leaving = field.Editor.PlaceholderOpacity;
        ui.RunAnimations();
        Assert.AreEqual(0f, field.Editor.PlaceholderOpacity, "an empty field that loses focus hides it again");
        Assert.AreEqual("", field.Editor.PlaceholderText);
        Assert.IsGreaterThan(fadedIn, 1 - leaving, $"and the fade out ({1 - leaving}) is quicker than the fade in ({fadedIn})");
    }

    [TestMethod]
    public void APlaceholderUnderALabelThatNeverExpandsShowsAtOnce()
    {
        MaterialTextFieldNode above = null!;
        Node other = MaterialUI.TextButton("Other", static () => { });
        using UITest ui = Show(Column(above = MaterialUI.OutlinedTextField().Label("Name").LabelAbove().Placeholder("Your name"), other),
            new Size(400, 300));
        Assert.AreEqual(1f, above.Editor.PlaceholderOpacity, "an unfocused empty field with no expanded label shows it");
        Assert.AreEqual("Your name", above.Editor.PlaceholderText);
        ui.Click(above);
        ui.Type("x");
        Assert.IsTrue(ui.Focus(other));
        ui.RunAnimations();
        Assert.AreEqual(0f, above.Editor.PlaceholderOpacity, "an unfocused field holding text hides it");
    }

    [TestMethod]
    public void HoverChangesNoColourOfTheField()
    {
        // Source: TextFieldDefaults.kt, TextFieldColors.indicatorColor and labelColor take enabled, isError and focused:
        // the tokens' Hover colours are read nowhere.
        MaterialTextFieldNode outlined = null!, filled = null!;
        using UITest ui = Show(Column(
            outlined = MaterialUI.OutlinedTextField().Label("Email"),
            filled = MaterialUI.FilledTextField().Label("Name")).AlignItems(Align.Start));
        Rect bounds = UITest.BoundsOf(outlined);
        Rect fill = UITest.BoundsOf(filled);
        Color outline = MaterialTheme.Light.Get(MaterialColors.Outline);
        Color indicator = MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant);
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);

        AssertPixel(outline, ui.Capture()[(int)bounds.X, (int)(bounds.Y + 36)], "resting");
        ui.Hover(outlined.Editor);
        ui.RunAnimations();
        AssertPixel(outline, ui.Capture()[(int)bounds.X, (int)(bounds.Y + 36)], "a hovered outline keeps the Outline role");
        Assert.IsTrue(HasGlyph(ui, UITest.BoundsOf(ui.FindByText("Email")), indicator), "and its label OnSurfaceVariant");

        ui.Hover(filled.Editor);
        ui.RunAnimations();
        AssertPixel(indicator, ui.Capture()[(int)(fill.X + 220), (int)(fill.Bottom - 1)],
            "a hovered indicator keeps OnSurfaceVariant");

        ui.Click(outlined);
        ui.RunAnimations();
        AssertPixel(primary, ui.Capture()[(int)bounds.X, (int)(bounds.Y + 36)], "focus changes it");
    }

    [TestMethod]
    public void TheIndicatorAndOutlineChangeColourAndThicknessOverTime()
    {
        // Source: TextField.kt, IndicatorLineNode.invalidateIndicator, and internal/TextFieldImpl.kt,
        // animateBorderStrokeAsState: the colour on FastEffects and the thickness on FastSpatial.
        MaterialTextFieldNode filled = null!, outlined = null!;
        using UITest ui = Show(Column(
            filled = MaterialUI.FilledTextField().Label("Name"),
            outlined = MaterialUI.OutlinedTextField().Label("Email")).AlignItems(Align.Start));
        Rect fill = UITest.BoundsOf(filled);
        Rect line = UITest.BoundsOf(outlined);
        Pixel resting = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant));
        Pixel focused = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest));

        ui.Click(filled);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image midway = ui.Capture();
        Pixel indicator = midway[(int)(fill.X + 220), (int)(fill.Bottom - 1)];
        Assert.IsTrue(Pixel.Distance(indicator, resting) > 1 && Pixel.Distance(indicator, focused) > 1,
            "a frame after focus the indicator is between its two roles");
        Pixel second = midway[(int)(fill.X + 220), (int)(fill.Bottom - 2)];
        Assert.IsTrue(Pixel.Distance(second, focused) > 1, "and its second pixel is not a whole focused row yet");
        ui.RunAnimations();
        Image settled = ui.Capture();
        Assert.IsTrue(Pixel.Distance(settled[(int)(fill.X + 220), (int)(fill.Bottom - 1)], focused) <= 1, "it settles on Primary");
        Assert.IsTrue(Pixel.Distance(settled[(int)(fill.X + 220), (int)(fill.Bottom - 2)], focused) <= 1, "2 px thick");
        Assert.IsTrue(Pixel.Distance(settled[(int)(fill.X + 220), (int)(fill.Bottom - 3)], container) <= 1, "and no thicker");

        Pixel outline = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Outline));
        ui.Click(outlined);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Pixel stroke = ui.Capture()[(int)line.X, (int)(line.Y + 36)];
        Assert.IsTrue(Pixel.Distance(stroke, outline) > 1 && Pixel.Distance(stroke, focused) > 1,
            "a frame after focus the outline is between its two roles");
        ui.RunAnimations();
        Assert.IsTrue(Pixel.Distance(ui.Capture()[(int)line.X, (int)(line.Y + 36)], focused) <= 1, "and settles on Primary");
    }

    [TestMethod]
    public void ADisabledFieldTakesItsStateAtOnce()
    {
        // Source: TextField.kt, IndicatorLineNode.invalidateIndicator: snap() while the field is disabled.
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Name").Tonal().Enabled(false));
        Rect bounds = UITest.BoundsOf(field);
        Color disabled = Composite(MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer), MaterialStateLayer.Disabled), Background);
        field.ErrorText = "Required";
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        AssertPixel(disabled, ui.Capture()[(int)(bounds.X + 220), (int)(bounds.Y + 28)], "a disabled field keeps its disabled fill in error");
    }

    [TestMethod]
    public void TheFieldFollowsTheStartEdgeInLeftToRightLayout()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email"));
        Rect bounds = UITest.BoundsOf(field);
        Rect label = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(bounds.X + 16f, label.X, 0.01f, "the label starts 16 px from the start edge");
        Assert.AreEqual(16f, label.Y - bounds.Y, 0.01f, "the resting label is centred");
    }

    [TestMethod]
    public void TheFieldMirrorsItsLabelIconsAndInsetsInRightToLeftLayout()
    {
        MaterialTextFieldNode field = null!;
        VectorPath icon = new PathBuilder().AddCircle(new Point(12, 12), 8).ToPath();
        using UITest ui = UITest.Mount(
            () => Column(field = MaterialUI.FilledTextField().Label("Email").LeadingIcon(icon))
                .AlignItems(Align.Start)
                .Direction(LayoutDirection.RightToLeft)
                .Padding(20)
                .Background(Background)
                .Theme(MaterialTheme.Light),
            new Size(400, 220));
        Rect bounds = UITest.BoundsOf(field);
        Rect label = UITest.BoundsOf(ui.FindByText("Email"));
        IconNode iconNode = ui.Find<IconNode>(static i => i.Bounds.Width == 48);
        Rect slot = UITest.BoundsOf(iconNode);
        Assert.AreEqual(bounds.Right - 48f, slot.X, 0.01f, "the leading slot is at the start edge, on the right");
        Assert.AreEqual(bounds.Right - 52f, label.Right, 0.01f, "the label ends 52 px from the start edge");
        Assert.AreEqual(52f, field.Editor.ContentPadding.Start, 0.01f, "the icon slot and its 4 px inset are the start padding");
        Assert.AreEqual(16f, field.Editor.ContentPadding.End, 0.01f);

        ui.Click(field);
        ui.RunAnimations();
        Rect floated = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(bounds.Right - 52f, floated.Right, 0.01f, "the filled floating label keeps the icon inset");
    }

    [TestMethod]
    public void AnIconGetsA48PixelSlotAndTheTextMovesToTheMaterialInset()
    {
        VectorPath icon = new PathBuilder().AddCircle(new Point(12, 12), 8).ToPath();
        int clicks = 0;
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField()
            .Label("Search")
            .LeadingIcon(icon, "Search", () => clicks++));
        Rect bounds = UITest.BoundsOf(field);
        Rect label = UITest.BoundsOf(ui.FindByText("Search"));
        Assert.AreEqual(bounds.X + 52f, label.X, 0.01f, "the label follows the icon slot and the 4 px inset");

        IconNode leading = ui.Find<IconNode>(static i => i.Bounds.Width == 48);
        Rect slot = UITest.BoundsOf(leading);
        Assert.AreEqual(bounds.X, slot.X, 0.01f);
        Assert.AreEqual(48f, slot.Width, 0.01f);
        Assert.AreEqual(52f, field.Editor.ContentPadding.Start, 0.01f, "the text is inset past the icon slot");
        Assert.AreEqual(16f, field.Editor.ContentPadding.End, 0.01f);

        ui.Click(leading);
        Assert.AreEqual(1, clicks, "the icon is a pointer target");
        Assert.IsTrue(leading.IsFocusVisible || leading.IsFocused, "the icon is a keyboard-operable button");
    }

    [TestMethod]
    public void ADecorativeIconPassesThePressToTheField()
    {
        VectorPath icon = new PathBuilder().AddCircle(new Point(12, 12), 8).ToPath();
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.OutlinedTextField().Label("Search").LeadingIcon(icon));
        IconNode decorative = ui.Find<IconNode>(static i => i.Bounds.Width == 48);
        ui.Window.Click(UITest.CenterOf(decorative));
        ui.RunUntilIdle();
        Assert.IsTrue(field.Editor.IsFocused, "a press on a decorative icon focuses the field");
    }

    [TestMethod]
    public void ADisabledFieldUsesTheDisabledRolesAndTakesNoFocus()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Name").Enabled(false));
        Rect bounds = UITest.BoundsOf(field);
        Color container = MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest);
        Color indicator = Composite(
            MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnSurface), MaterialStateLayer.Disabled),
            container);
        Image image = ui.Capture();
        AssertPixel(container, image[(int)(bounds.X + 220), (int)(bounds.Y + 28)], "the disabled fill keeps the pinned container role");
        AssertPixel(indicator, image[(int)(bounds.X + 220), (int)(bounds.Bottom - 1)], "the disabled indicator");
        ui.Click(field);
        Assert.IsFalse(field.Editor.IsFocused, "a disabled field does not take focus");
        ui.Tab();
        Assert.AreNotSame(field.Editor, ui.FocusedNode, "a disabled field is not a tab stop");
    }

    [TestMethod]
    public void TypingAndAnInputMethodCompositionKeepTheDecorationFromMovingTheInput()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Name"));
        Rect fieldBounds = UITest.BoundsOf(field);
        Rect editor = UITest.BoundsOf(field.Editor);
        ui.Click(field);
        ui.Window.CompositionStart();
        ui.Window.CompositionUpdate("ｱ", 0, 1);
        ui.RunAnimations();
        Assert.IsTrue(field.Editor.IsComposing);
        TextNode label = ui.FindByText("Name");
        Assert.AreEqual(16f, UITest.BoundsOf(label).Height, 0.01f, "the label floats for a composition");
        Assert.AreEqual(fieldBounds, UITest.BoundsOf(field), "the composition does not change the field's bounds");
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "the composition does not move the editor");

        ui.Window.CompositionEnd();
        ui.RunUntilIdle();
        Assert.IsFalse(field.Editor.IsComposing);
        ui.Type("Ada");
        Assert.AreEqual("Ada", field.Editor.Text);
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "typing does not move the editor");
        Assert.AreEqual(3, field.Editor.Selection.Caret);
    }

    [TestMethod]
    public void AConstrainedFieldShrinksBelowItsReferenceWidth()
    {
        MaterialTextFieldNode field = null!;
        StackLayout stack = null!;
        using UITest ui = UITest.Mount(
            () =>
            {
                field = MaterialUI.OutlinedTextField().Label("Notes");
                stack = Stack(field);
                return Column(stack.Width(200).AlignItems(Align.Start)).AlignItems(Align.Start).Padding(20).Background(Background).Theme(MaterialTheme.Light);
            },
            new Size(400, 220));
        Assert.AreEqual(200f, UITest.BoundsOf(stack).Width, 0.01f, "the stack is 200 wide");
        Assert.AreEqual(200f, UITest.BoundsOf(field).Width, 0.01f, "a constrained field shrinks below its reference width");
    }

    [TestMethod]
    public void AReplayAfterALayoutProducesTheSameQuadsAndGlyphs()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.OutlinedTextField().Label("Email").Error("Required"));
        Quad[] before = ui.Scene.Quads.ToArray();
        MonoSprite[] glyphs = ui.Scene.MonoSprites.ToArray();
        ui.Direction = ui.Direction; // Lays the window out again, painting every node again.
        CollectionAssert.AreEqual(before, ui.Scene.Quads.ToArray(), "the decoration's quads");
        CollectionAssert.AreEqual(glyphs, ui.Scene.MonoSprites.ToArray(), "the label and message glyphs");
    }

    [TestMethod]
    public void TheFloatingLabelAnimatesReversesAndSettlesWithoutJumping()
    {
        MaterialTextFieldNode field = null!;
        TextEditorNode other = TextField("other");
        using UITest ui = Show(Column(field = MaterialUI.FilledTextField().Label("Email"), other).AlignItems(Align.Start));
        Rect bounds = UITest.BoundsOf(field);
        Rect resting = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(bounds.Y + 16f, resting.Y, 0.01f, "the resting label starts in the input row");
        Assert.AreEqual(24f, resting.Height, 0.01f);
        Rect editor = UITest.BoundsOf(field.Editor);

        Assert.IsTrue(ui.Focus(field.Editor));
        Rect atStart = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(resting, atStart, "moving focus starts at the resting label size and position");
        // When both height and centre move, their first 16 ms can round to the original top pixel.
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Rect middle = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.IsTrue(middle.Y < resting.Y && middle.Y >= bounds.Y + 8f, $"the label is between its places ({bounds.Y} -> {resting.Y}, now {middle.Y})");
        Assert.IsTrue(middle.Height > 16 && middle.Height < 24, $"the label scales as it moves ({middle.Height})");
        Assert.IsTrue(ui.FindByText("Email").TextSize is > 12 and < 16, "the glyph size follows the same transition");
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "the input does not move while the label floats");
        Assert.AreEqual(bounds.Height, UITest.BoundsOf(field).Height, 0.01f, "the field does not grow while the label floats");

        Assert.IsTrue(ui.Focus(other)); // Interrupts the float, as moving to another field does.
        Rect interrupted = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(middle.Y, interrupted.Y, 1f, "an interrupted transition keeps its place rather than jumping");
        Assert.AreEqual(middle.Height, interrupted.Height, "reversing the animation preserves the current type size");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
        Rect stillMoving = UITest.BoundsOf(ui.FindByText("Email"));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        Rect reversing = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.IsGreaterThan(stillMoving.Y, reversing.Y, "the label turns back towards the input row");

        ui.RunAnimations();
        Rect settled = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(bounds.Y + 16f, settled.Y, 0.01f, "it comes back to the resting place");
        Assert.AreEqual(24f, settled.Height, 0.01f);
    }

    [TestMethod]
    public void CustomBodyRolesKeepTheSameEditorRowWhenFocusAndTextScaleChange()
    {
        Theme theme = MaterialTheme.Light.With(b => b
            .Set(MaterialTypography.BodyLarge, new TextStyle(null, 20, 32, 400, LetterSpacing: 0.01f))
            .Set(MaterialTypography.BodySmall, new TextStyle(null, 14, 24, 600, LetterSpacing: 0.05f)));
        MaterialTextFieldNode filled = MaterialUI.FilledTextField().Label("Name");
        MaterialTextFieldNode outlined = MaterialUI.OutlinedTextField().Label("Nickname");
        using UITest ui = Show(Column(filled, outlined).Theme(theme), new Size(420, 360));
        foreach (float scale in new[] { 1.5f, 1f })
        {
            ui.Appearance = ui.Appearance with { TextScale = scale };
            ui.RunUntilIdle();
            Rect filledEditor = UITest.BoundsOf(filled.Editor);
            Rect outlinedEditor = UITest.BoundsOf(outlined.Editor);
            Assert.AreEqual(8 + (24 * scale), filled.Editor.ContentPadding.Top, 0.01f);
            Assert.AreEqual(12 * scale, outlinedEditor.Y - UITest.BoundsOf(outlined).Y, 0.01f);
            Assert.IsTrue(ui.Focus(filled.Editor));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
            TextNode label = ui.FindByText("Name");
            InheritedFont font = label.ResolveInheritedFont(ui.Host.TextSystem);
            Assert.IsTrue(font.Weight is > 400 and < 600, "weight follows the theme's two roles");
            Assert.IsTrue(label.TextSize is > 14 and < 20, "the system scale applies once");
            Assert.AreEqual(filledEditor, UITest.BoundsOf(filled.Editor));
            ui.RunAnimations();
            Rect line = UITest.BoundsOf(label);
            Assert.AreEqual(24 * scale, line.Height, 0.01f);
            Assert.AreEqual(filledEditor.Y + filled.Editor.ContentPadding.Top, line.Bottom, 0.01f);
            Assert.AreEqual(filledEditor, UITest.BoundsOf(filled.Editor));
            Assert.IsTrue(ui.Focus(outlined.Editor));
            ui.RunAnimations();
            Assert.AreEqual(outlinedEditor, UITest.BoundsOf(outlined.Editor));
            Assert.AreEqual(UITest.BoundsOf(outlined).Y, UITest.BoundsOf(ui.FindByText("Nickname")).Y);
        }
    }

    [TestMethod]
    public void AnOutlinedLabelUsesTheWholeCutoutAboveTheIconsAndAffixes()
    {
        VectorPath icon = new PathBuilder().AddCircle(new Point(12, 12), 8).ToPath();
        const string name = "Monthly subscription amount including tax";
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField().Label(name)
            .LeadingIcon(icon).TrailingIcon(icon).Prefix("$").Suffix("USD");
        using UITest ui = Show(field, new Size(260, 160));
        Rect bounds = UITest.BoundsOf(field);
        TextNode label = ui.FindByText(name);
        Rect resting = UITest.BoundsOf(label);
        Assert.AreEqual(bounds.X + 52, resting.X);
        Assert.IsTrue(resting.Right <= bounds.Right - 52);
        Assert.IsGreaterThan(bounds.Right - 72, resting.Right, "hidden affixes leave their space to the resting label");
        ui.Click(field);
        ui.RunAnimations();
        Rect floated = UITest.BoundsOf(label);
        Assert.AreEqual(bounds.X + 16, floated.X);
        Assert.IsTrue(floated.Right > bounds.Right - 52 && floated.Right <= bounds.Right - 16,
            "the text in the outline can extend over the trailing icon, up to the end padding");
        Assert.AreEqual(bounds, UITest.BoundsOf(field));
    }

    [TestMethod]
    public void ThePlaceholderStartsTransparentWhileAnInsideLabelLeavesTheInputRow()
    {
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField().Label("Enter a destination").Placeholder("Berlin");
        using UITest ui = Show(field);
        Assert.IsTrue(ui.Focus(field.Editor));
        Assert.AreEqual(0f, field.Editor.PlaceholderOpacity, "the label still occupies the input row on the first frame");
        ui.RunAnimations();
        Assert.AreEqual(1f, field.Editor.PlaceholderOpacity);
        Assert.AreEqual("Berlin", field.Editor.PlaceholderText);
    }

    [TestMethod]
    public void TheOutlineCutoutOpensAsTheLabelMoves()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.OutlinedTextField().Label("Email"));
        Rect bounds = UITest.BoundsOf(field);
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);

        ui.Click(field);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Rect middle = UITest.BoundsOf(ui.FindByText("Email"));
        Image opening = ui.Capture();
        ui.RunAnimations();
        Rect floated = UITest.BoundsOf(ui.FindByText("Email"));
        float finalGapX = floated.Right + 2f; // Inside the final 4 px cutout padding, outside the label.
        Assert.IsGreaterThan(floated.Y, middle.Y, "the label moved up during the transition");

        Pixel closed = opening[(int)finalGapX, (int)(bounds.Y + 8)];
        Assert.IsTrue(Pixel.Distance(closed, Pixel.Of(Background)) > 1, "the cutout has not opened to its final width yet");
        Image opened = ui.Capture();
        AssertPixel(Background, opened[(int)finalGapX, (int)(bounds.Y + 8)], "the cutout opens with the label");
    }

    [TestMethod]
    public void ReducedMotionPutsTheLabelStraightIntoItsFloatedState()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email"));
        ui.Appearance = ui.Appearance with { ReducesMotion = true };
        Rect bounds = UITest.BoundsOf(field);
        ui.Click(field);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.RunUntilIdle();
        Rect floated = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(bounds.Y + 8f, floated.Y, 0.01f, "no transition is played");
        Assert.AreEqual(16f, floated.Height, 0.01f);
    }

    [TestMethod]
    public void TheRoundedPresetRoundsTheBottomCornersAndTheRoundedOutline()
    {
        MaterialTextFieldNode filled = null!, rounded = null!, outlined = null!;
        using UITest ui = Show(Column(
            filled = MaterialUI.FilledTextField("x").Label("A"),
            rounded = MaterialUI.FilledTextField("x").Label("B").Rounded(),
            outlined = MaterialUI.OutlinedTextField("x").Label("C").Rounded()).AlignItems(Align.Start));
        Color container = MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest);
        Rect plain = UITest.BoundsOf(filled), round = UITest.BoundsOf(rounded), outline = UITest.BoundsOf(outlined);
        Image image = ui.Capture();
        AssertPixel(container, image[(int)plain.X, (int)(plain.Bottom - 3)], "the standard filled field has square bottom corners");
        AssertPixel(Background, image[(int)round.X, (int)(round.Bottom - 3)], "the rounded filled field rounds its bottom corners");
        AssertPixel(Background, image[(int)round.X, (int)(round.Bottom - 1)], "the rounded indicator is clipped by the shape");
        AssertPixel(Background, image[(int)(outline.X + 4), (int)outline.Y], "the rounded outline has left the top corner");
    }

    [TestMethod]
    public void TheTonalFilledPresetUsesSurfaceContainerAndHasNoIndicator()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email").Tonal());
        Rect bounds = UITest.BoundsOf(field);
        Color surface = MaterialTheme.Light.Get(MaterialColors.SurfaceContainer);
        Color error = MaterialTheme.Light.Get(MaterialColors.ErrorContainer);
        Image resting = ui.Capture();
        AssertPixel(surface, resting[(int)(bounds.X + 220), (int)(bounds.Y + 28)], "the tonal fill is SurfaceContainer");
        AssertPixel(surface, resting[(int)(bounds.X + 220), (int)(bounds.Bottom - 1)], "the tonal filled indicator is transparent");

        ui.Click(field);
        ui.RunAnimations();
        Image focused = ui.Capture();
        AssertPixel(surface, focused[(int)(bounds.X + 220), (int)(bounds.Bottom - 1)], "the focused tonal indicator is still transparent");
        Assert.IsTrue(HasGlyph(ui, UITest.BoundsOf(ui.FindByText("Email")), MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant)), "the tonal focused label stays OnSurfaceVariant, not Primary");

        field.ErrorText = "Required";
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Pixel fading = ui.Capture()[(int)(bounds.X + 220), (int)(bounds.Y + 28)];
        Assert.IsTrue(Pixel.Distance(fading, Pixel.Of(surface)) > 1 && Pixel.Distance(fading, Pixel.Of(error)) > 1,
            "the container colour changes over time (TextFieldDefaults.Container, FastEffects)");
        ui.RunAnimations();
        Image invalid = ui.Capture();
        AssertPixel(error, invalid[(int)(bounds.X + 220), (int)(bounds.Y + 28)], "the tonal error fill is ErrorContainer");
        AssertPixel(error, invalid[(int)(bounds.X + 220), (int)(bounds.Bottom - 1)], "the tonal error indicator is transparent");

        field.ErrorText = "";
        field.Enabled(false);
        ui.RunUntilIdle();
        Color disabled = Composite(MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer), MaterialStateLayer.Disabled), Background);
        Image off = ui.Capture();
        AssertPixel(disabled, off[(int)(bounds.X + 220), (int)(bounds.Y + 28)], "the tonal disabled fill is SurfaceContainer at 0.38");
        AssertPixel(disabled, off[(int)(bounds.X + 220), (int)(bounds.Bottom - 1)], "the tonal disabled indicator is transparent");
    }

    [TestMethod]
    public void TheTonalOutlinedPresetUsesOnPrimaryAndOutlineVariant()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.OutlinedTextField().Label("Email").Tonal());
        Rect bounds = UITest.BoundsOf(field);
        Color fill = MaterialTheme.Light.Get(MaterialColors.OnPrimary);
        Color stroke = MaterialTheme.Light.Get(MaterialColors.OutlineVariant);
        Image resting = ui.Capture();
        AssertPixel(fill, resting[(int)(bounds.X + 220), (int)(bounds.Y + 36)], "the tonal outlined fill is OnPrimary");
        AssertPixel(stroke, resting[(int)bounds.X, (int)(bounds.Y + 36)], "the tonal outline is OutlineVariant");

        ui.Click(field);
        ui.RunAnimations();
        AssertPixel(stroke, ui.Capture()[(int)bounds.X, (int)(bounds.Y + 36)], "focus keeps the tonal outline colour");

        field.ErrorText = "Required";
        ui.RunAnimations();
        Color errorFill = MaterialTheme.Light.Get(MaterialColors.ErrorContainer);
        Color error = MaterialTheme.Light.Get(MaterialColors.Error);
        Image invalid = ui.Capture();
        AssertPixel(errorFill, invalid[(int)(bounds.X + 220), (int)(bounds.Y + 36)], "the tonal outlined error fill is ErrorContainer");
        AssertPixel(error, invalid[(int)bounds.X, (int)(bounds.Y + 36)], "the tonal outlined error stroke is Error");

        field.ErrorText = "";
        field.Enabled(false);
        ui.RunUntilIdle();
        Color disabled = Composite(MaterialStateLayer.Over(MaterialTheme.Light.Get(MaterialColors.OnPrimary), MaterialStateLayer.Disabled), Background);
        Image off = ui.Capture();
        AssertPixel(disabled, off[(int)(bounds.X + 220), (int)(bounds.Y + 36)], "the tonal outlined disabled fill is OnPrimary at 0.38");
        AssertPixel(stroke, off[(int)bounds.X, (int)(bounds.Y + 36)], "the tonal outlined disabled stroke stays OutlineVariant");
    }

    [TestMethod]
    public void PrefixAndSuffixReserveTheirSpaceAndFadeWithTheFloatingLabel()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Amount").Prefix("$").Suffix("USD"));
        Rect bounds = UITest.BoundsOf(field);
        Rect editor = UITest.BoundsOf(field.Editor);
        Assert.IsGreaterThan(16f, field.Editor.ContentPadding.Start, "the prefix takes the start padding");
        Assert.IsGreaterThan(16f, field.Editor.ContentPadding.End, "the suffix takes the end padding");
        TextNode prefix = ui.FindByText("$");
        TextNode suffix = ui.FindByText("USD");
        Assert.AreEqual(0f, prefix.GroupOpacity, 0.001f, "the prefix waits for the floating label");
        Assert.AreEqual(bounds.X + 16f, UITest.BoundsOf(prefix).X, 0.01f);

        ui.Click(field);
        ui.RunAnimations();
        Assert.AreEqual(1f, prefix.GroupOpacity, 0.001f);
        Assert.AreEqual(1f, suffix.GroupOpacity, 0.001f);
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "the prefix and suffix do not move the editor");
        Assert.AreEqual(bounds.Right - 16f, UITest.BoundsOf(suffix).Right, 0.01f, "the suffix ends at the end inset");

        field.ErrorText = "Required";
        ui.RunUntilIdle();
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "the error does not move the editor with affixes");
    }

    [TestMethod]
    public void NarrowFieldSharesAffixBudgetWithoutStarvingInputAndKeepsIconTargets()
    {
        MaterialTextFieldNode field = null!;
        VectorPath icon = new PathBuilder().AddCircle(new Point(12, 12), 8).ToPath();
        using UITest ui = UITest.Mount(
            () => Column(field = MaterialUI.FilledTextField().Label("Amount")
                    .LeadingIcon(icon).TrailingIcon(icon)
                    .Prefix("a deliberately long prefix").Suffix("a much longer suffix"))
                .AlignItems(Align.Start).Theme(MaterialTheme.Light),
            new Size(200, 180));

        Rect bounds = UITest.BoundsOf(field);
        Rect editor = UITest.BoundsOf(field.Editor);
        Rect prefix = UITest.BoundsOf(ui.FindByText("a deliberately long prefix"));
        Rect suffix = UITest.BoundsOf(ui.FindByText("a much longer suffix"));
        Assert.AreEqual(200f, bounds.Width, 0.01f);
        Assert.IsGreaterThanOrEqualTo(48f, 200 - field.Editor.ContentPadding.Start - field.Editor.ContentPadding.End,
            "the editor retains a usable 48 px text lane");
        Assert.IsTrue(prefix.X >= bounds.X && suffix.X >= bounds.X && prefix.Right <= bounds.Right && suffix.Right <= bounds.Right,
            "affixes stay inside the field bounds");
        Assert.AreEqual(48f, UITest.BoundsOf(ui.Find<IconNode>(i => i.Bounds.Width == 48 && i.Bounds.X < bounds.X + bounds.Width / 2)).Width,
            "leading icon hit geometry retains its standard target");
        Assert.AreEqual(48f, UITest.BoundsOf(ui.Find<IconNode>(i => i.Bounds.Width == 48 && i.Bounds.X > bounds.X + bounds.Width / 2)).Width,
            "trailing icon hit geometry retains its standard target");

        ui.Click(field);
        ui.Type("123");
        ui.RunUntilIdle();
        Assert.IsTrue(field.Editor.IsFocused);
        Assert.AreEqual("123", field.Editor.Text);
        Assert.AreEqual(3, field.Editor.Selection.Caret);
        Assert.AreEqual(editor, UITest.BoundsOf(field.Editor), "typing and focus do not move the hit target");
    }

    [TestMethod]
    public void SingleLongAffixUsesAvailableWidthAndSupportingTextWrapsInRtl()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = UITest.Mount(
            () => Column(field = MaterialUI.OutlinedTextField().Label("Amount")
                    .LeadingIcon(null).Prefix("a deliberately long prefix")
                    .Supporting("Supporting details wrap across the narrow field"))
                .AlignItems(Align.Start).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light),
            new Size(240, 220));
        Rect bounds = UITest.BoundsOf(field);
        Rect prefix = UITest.BoundsOf(ui.FindByText("a deliberately long prefix"));
        Assert.IsTrue(field.IsRightToLeft);
        Assert.AreEqual(240f, bounds.Width, 0.01f);
        Assert.IsTrue(prefix.Width > 0 && prefix.Width < bounds.Width);
        Assert.IsTrue(bounds.Height > 56, "the supporting row wraps and contributes height");
        Assert.IsNotNull(ui.FindByText("Supporting details wrap across the narrow field"));
        field.ErrorText = "A validation message also wraps across the field";
        ui.RunUntilIdle();
        Assert.IsTrue(UITest.BoundsOf(field).Height > 56, "the validation row wraps and contributes height");
        Assert.IsNotNull(ui.FindByText("A validation message also wraps across the field"));
    }

    [TestMethod]
    public void APrefixInRightToLeftLayoutSitsAtTheMirroredStartAndTheTextDoesNotMove()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = UITest.Mount(
            () => Column(field = MaterialUI.FilledTextField("12").Label("Amount").Prefix("$").Suffix("USD").Tonal().Rounded())
                .AlignItems(Align.Start)
                .Direction(LayoutDirection.RightToLeft)
                .Padding(20)
                .Background(Background)
                .Theme(MaterialTheme.Light),
            new Size(420, 220));
        ui.Click(field);
        ui.RunAnimations();
        Rect bounds = UITest.BoundsOf(field);
        Assert.AreEqual(bounds.Right - 16f, UITest.BoundsOf(ui.FindByText("$")).Right, 0.01f, "the prefix is at the mirrored start");
        Assert.AreEqual(bounds.X + 16f, UITest.BoundsOf(ui.FindByText("USD")).X, 0.01f, "the suffix is at the mirrored end");
    }

    [TestMethod]
    public void TheTonalPresetFollowsAGeneratedSchemeRoleTokens()
    {
        Theme generated = MaterialTheme.Expressive(Color.Hex(0x336699), ThemeVariant.Light);
        MaterialTextFieldNode field = null!;
        using UITest ui = UITest.Mount(
            () => Column(field = MaterialUI.OutlinedTextField().Label("Email").Tonal())
                .AlignItems(Align.Start)
                .Padding(20)
                .Background(Background)
                .Theme(generated),
            new Size(420, 220));
        Rect bounds = UITest.BoundsOf(field);
        Image image = ui.Capture();
        AssertPixel(generated.Get(MaterialColors.OnPrimary), image[(int)(bounds.X + 220), (int)(bounds.Y + 28)], "the generated OnPrimary fills the tonal field");
        AssertPixel(generated.Get(MaterialColors.OutlineVariant), image[(int)bounds.X, (int)(bounds.Y + 28)], "the generated OutlineVariant draws the outline");

        ui.Click(field);
        ui.Type("ab");
        field.Editor.SelectAll();
        ui.RunUntilIdle();
        // Source: MaterialTheme.kt, rememberTextSelectionColors: the selection is primary at 0.4.
        Assert.IsTrue(HasQuad(ui, generated.Get(MaterialColors.Primary).WithAlpha(0.4f)), "the core selection follows the generated Primary role");
    }

    [TestMethod]
    public void TheLabelForegroundFadesOnTheEffectsTokenForFocusAndError()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email"));
        TextNode label = ui.FindByText("Email");
        Color resting = MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant);
        Color focused = MaterialTheme.Light.Get(MaterialColors.Primary);
        Assert.IsTrue(GlyphColors(ui, UITest.BoundsOf(label)).Contains(resting), "the resting label is OnSurfaceVariant");

        ui.Click(field);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Color[] midway = GlyphColors(ui, UITest.BoundsOf(ui.FindByText("Email")));
        Assert.IsTrue(midway.Length > 0, "the label is drawn");
        Assert.IsTrue(midway.Any(c => c != resting && c != focused), $"the label foreground is between its roles ({string.Join(",", midway.Select(c => c.ToString()))})");

        field.ErrorText = "Required";
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Color error = MaterialTheme.Light.Get(MaterialColors.Error);
        Color[] errorMidway = GlyphColors(ui, UITest.BoundsOf(ui.FindByText("Email")));
        Assert.IsTrue(errorMidway.Any(c => c != error && c != focused), "the error label foreground fades from the focused role to Error");

        field.ErrorText = "";
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Color[] backMidway = GlyphColors(ui, UITest.BoundsOf(ui.FindByText("Email")));
        Assert.IsTrue(backMidway.Any(c => c != error && c != focused), "clearing the error fades the label foreground back");
        ui.RunAnimations();
        Assert.IsTrue(HasGlyph(ui, UITest.BoundsOf(ui.FindByText("Email")), focused), "it settles on the focused label role");
    }

    [TestMethod]
    public void AReadOnlyFieldSelectsButDoesNotEdit()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField("abc").Label("Name").ReadOnly(true));
        ui.Click(field);
        ui.RunUntilIdle();
        Assert.IsTrue(field.Editor.IsFocused, "a read-only field still takes focus");
        ui.Type("x");
        Assert.AreEqual("abc", field.Editor.Text, "typing changes nothing");
        field.Editor.SelectAll();
        Assert.AreEqual((0, 3), field.Editor.Selection, "the text can still be selected");
        Assert.IsFalse(HasQuad(ui, MaterialTheme.Light.Get(MaterialColors.Primary), static q => q.Bounds.Width <= 1.5f && q.Bounds.Height > 4), "a read-only field has no caret");
    }

    [TestMethod]
    public void LargerTextGrowsTheFieldAndKeepsTheFloatingLabelOffTheInput()
    {
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField().Label("Email"));
        ui.Appearance = ui.Appearance with { TextScale = 2 };
        Rect bounds = UITest.BoundsOf(field);
        Assert.IsGreaterThan(56f, bounds.Height, "the field grows with the text");
        float textTop = bounds.Y + field.Editor.ContentPadding.Top;

        ui.Click(field);
        ui.RunAnimations();
        Rect floated = UITest.BoundsOf(ui.FindByText("Email"));
        Assert.AreEqual(textTop, floated.Bottom, 0.01f, "the floating label's line ends where the input begins, so they never overlap");
        Assert.AreEqual(bounds, UITest.BoundsOf(field), "the field does not move when the label floats at 200 % text");
    }

    [TestMethod]
    public void ReturningToAFieldDoesNotLeaveItsLabelAndAffixesHalfwayThroughAFocusChange()
    {
        var visible = new Signal<bool>(true);
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField().Label("Duration").Suffix("hours");
        using UITest ui = Show(Dynamic(() => visible.Value ? field : Text("Away")));
        field.Editor.Text = "3";
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Rect moving = UITest.BoundsOf(ui.FindByText("Duration"));
        Assert.IsTrue(moving.Height is > 16 and < 24);
        visible.Value = false;
        ui.RunUntilIdle();
        visible.Value = true;
        ui.RunAnimations();
        Assert.AreEqual(16f, UITest.BoundsOf(ui.FindByText("Duration")).Height);
        Assert.AreEqual(1f, ui.FindByText("hours").GroupOpacity);
        Assert.AreEqual("3", field.Editor.Text);
    }

    [TestMethod]
    public void AnUnstretchedFieldKeepsItsWidthAndInputSpaceWhileTheLabelShrinks()
    {
        MaterialTextFieldNode name = MaterialUI.OutlinedTextField()
            .Label("Full account display name as it will appear on your public profile");
        MaterialTextFieldNode amount = MaterialUI.FilledTextField()
            .Prefix("The account balance in Canadian dollars").Suffix("CAD");
        using UITest ui = Show(Column(name, amount).AlignItems(Align.Start), new Size(700, 260));
        Rect row = UITest.BoundsOf(name.Editor);
        ui.Click(name);
        ui.RunAnimations();
        Assert.AreEqual(row, UITest.BoundsOf(name.Editor), "the label's changing width cannot move the caret or neighbouring controls");
        Insets padding = amount.Editor.ContentPadding;
        Assert.IsGreaterThanOrEqualTo(48f, UITest.BoundsOf(amount.Editor).Width - padding.Start - padding.End);
    }

    [TestMethod]
    public void LongAffixesDoNotDrawOverTheEditingArea()
    {
        const string prefix = "a deliberately long prefix";
        const string suffix = "a deliberately long suffix";
        foreach (bool leading in new[] { true, false })
        {
            MaterialTextFieldNode field = leading
                ? MaterialUI.OutlinedTextField().Prefix(prefix)
                : MaterialUI.FilledTextField().Suffix(suffix);
            using UITest ui = Show(field, new Size(215, 160));
            Rect area = UITest.BoundsOf(ui.FindByText(leading ? prefix : suffix));
            Assert.IsGreaterThan(0, ui.Scene.MonoSprites.Length);
            foreach (MonoSprite glyph in ui.Scene.MonoSprites)
                Assert.IsTrue(glyph.Bounds.X >= area.X - 1 && glyph.Bounds.Right <= area.Right + 1,
                    "the affix ends with an ellipsis inside its own lane");
        }
    }

    [TestMethod]
    public void ALabelAboveTheContainerSitsInItsOwnRowAndDoesNotMove()
    {
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField("").Label("Full name", MaterialTextFieldLabelPosition.Above)
            .Width(280);
        using UITest ui = Show(field);
        Rect whole = UITest.BoundsOf(field);
        Rect label = UITest.BoundsOf(ui.FindByText("Full name"));
        var container = new Rect(whole.X, label.Bottom + 4, whole.Width, 56);

        Assert.AreEqual(MaterialTextFieldLabelPosition.Above, field.LabelPosition, "the position is the one asked for");
        Assert.AreEqual(container.Bottom, whole.Bottom, 0.01f, "the container's 56 px fill the rest of the field");
        Assert.AreEqual(4f, label.X - whole.X, 0.01f, "the label sits 4 px in from the container's edge");
        Assert.AreEqual(4f, container.Y - label.Bottom, 0.01f, "and 4 px above it");

        ui.Click(field);
        ui.RunAnimations();
        Assert.AreEqual(label, UITest.BoundsOf(ui.FindByText("Full name")), "focusing the field does not move an above label");
        Assert.AreEqual(whole, UITest.BoundsOf(field), "nor does it move the field");
    }

    [TestMethod]
    public void ALabelAboveIsMinimizedSoThePlaceholderAndAffixesShowInAnEmptyField()
    {
        // Source: internal/TextFieldImpl.kt, showExpandedLabel is false for TextFieldLabelPosition.Above, so labelProgress,
        // placeholderOpacity and affixOpacity are 1 in InputPhase.UnfocusedEmpty and the label is body small.
        MaterialTextFieldNode field = MaterialUI.OutlinedTextField("").Label("Amount", MaterialTextFieldLabelPosition.Above)
            .Placeholder("0.00").Prefix("$").Suffix("USD");
        using UITest ui = Show(field);
        ui.RunAnimations();
        Assert.IsFalse(field.Editor.IsFocused);
        Assert.AreEqual(16f, UITest.BoundsOf(ui.FindByText("Amount")).Height, 0.01f, "the label above is body small (12/16)");
        Assert.AreEqual("0.00", field.Editor.PlaceholderText, "the placeholder shows in the empty, unfocused field");
        Assert.AreEqual(1f, ui.FindByText("$").GroupOpacity, 0.001f, "so does the prefix");
        Assert.AreEqual(1f, ui.FindByText("USD").GroupOpacity, 0.001f, "and the suffix");
        Rect whole = UITest.BoundsOf(field);
        Color outline = MaterialTheme.Light.Get(MaterialColors.Outline);
        Rect label = UITest.BoundsOf(ui.FindByText("Amount"));
        AssertPixel(outline, ui.Capture()[(int)(label.X + 8), (int)(label.Bottom + 4)], "and the outline is not cut under it");
        Assert.AreEqual(16f + 4f + 56f, whole.Height, 0.01f);
    }

    [TestMethod]
    public void AnAlwaysMinimizedInsideLabelShowsThePlaceholderAndAffixesBesideIt()
    {
        // Source: TextFieldDefaults.kt, TextFieldLabelPosition.Inside(isAlwaysMinimized = true).
        MaterialTextFieldNode field = MaterialUI.FilledTextField("").Label("Amount").LabelAlwaysMinimized()
            .Placeholder("0.00").Prefix("$");
        using UITest ui = Show(field);
        ui.RunAnimations();
        Rect bounds = UITest.BoundsOf(field);
        Rect label = UITest.BoundsOf(ui.FindByText("Amount"));
        Assert.AreEqual(16f, label.Height, 0.01f, "the label is minimized while the field is empty and unfocused");
        Assert.AreEqual(bounds.Y + 8f, label.Y, 0.01f);
        Assert.AreEqual("0.00", field.Editor.PlaceholderText);
        Assert.AreEqual(1f, ui.FindByText("$").GroupOpacity, 0.001f);
    }

    [TestMethod]
    public void ATonalFieldsAffixKeepsOnSurfaceVariantWhenFocusedInError()
    {
        // Source: TextFieldDefaults.kt, TextFieldColors.prefixColor tests isError before focused; tonalTextFieldColors has
        // errorPrefixColor OnSurfaceVariant and focusedPrefixColor OnBackground.
        MaterialTextFieldNode field = null!;
        using UITest ui = Show(field = MaterialUI.FilledTextField("12").Label("Amount").Prefix("$").Tonal());
        ui.Click(field);
        ui.RunAnimations();
        TextNode prefix = ui.FindByText("$");
        Assert.IsTrue(HasGlyph(ui, UITest.BoundsOf(prefix), MaterialTheme.Light.Get(MaterialColors.OnBackground)),
            "a focused tonal prefix is OnBackground");
        field.ErrorText = "Too much";
        ui.RunAnimations();
        Color[] colors = GlyphColors(ui, UITest.BoundsOf(prefix));
        Assert.IsTrue(colors.Contains(MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant)),
            "in error it is OnSurfaceVariant, focused or not");
        Assert.IsFalse(colors.Contains(MaterialTheme.Light.Get(MaterialColors.OnBackground)));
    }

    [TestMethod]
    public void ALabelAboveWrapsInsteadOfWideningTheField()
    {
        MaterialTextFieldNode field = MaterialUI.FilledTextField("").Label(
            "A label long enough that it cannot fit on one narrow line", MaterialTextFieldLabelPosition.Above).Width(320);
        using UITest ui = Show(field, new Size(400, 260));
        Rect container = UITest.BoundsOf(field);
        Rect label = UITest.BoundsOf(ui.FindByText("A label long enough that it cannot fit on one narrow line"));

        Assert.AreEqual(320f, container.Width, 0.01f, "the field keeps the width it was given");
        Assert.IsTrue(label.Width <= container.Width, "the label wraps inside that width rather than widening the field");
        Assert.IsGreaterThan(16f, label.Height, "a long label above occupies multiple lines");
        field.LabelPosition = MaterialTextFieldLabelPosition.Inside;
        ui.RunAnimations();
        Assert.AreEqual(24f, UITest.BoundsOf(ui.FindByText(field.LabelText)).Height, "an inside label goes back to one line");
    }

    [TestMethod]
    public void ASecureFieldDrawsBulletsAndKeepsItsTextOutOfSemantics()
    {
        var password = new Signal<string>("secret");
        MaterialTextFieldNode field = MaterialUI.OutlinedPasswordTextField(() => password.Value, value => password.Value = value)
            .Label("Password").Prefix("Key ").Suffix(" only");
        using UITest ui = Show(field);
        ui.RunAnimations();

        AccessibleElement secure = ui.FindAccessible(SemanticRole.PasswordInput, "Password");
        Assert.IsTrue(string.IsNullOrEmpty(secure.Value), "the password is not the field's readable value");
        Assert.AreEqual("secret", field.Editor.Text, "the field still holds the password for the application");

        // The editor's own text run carries what it draws: one bullet per character, and never the letters.
        var shown = new List<string>();
        foreach (AccessibleElement element in ui.Accessibility.DescendantsAndSelf())
            if (element.Value is { Length: > 0 } value)
                shown.Add(value);
        Assert.IsTrue(shown.Contains(new string('\u25CF', 6)), "the password is drawn as bullets");
        Assert.IsFalse(shown.Exists(static value => value.Contains("secret", StringComparison.Ordinal)), "affixes keep the password out of the tree");

        // Source: SecureTextField.kt, textObfuscationMode defaults to TextObfuscationMode.System.
        Assert.AreEqual(PasswordMasking.System, field.Editor.PasswordMasking, "typed characters are masked as the system's own fields do");
        field.Editor.IsPasswordRevealed = true;
        ui.RunUntilIdle();
        Assert.IsTrue(DrawnValues(ui).Contains("secret"), "a visibility toggle of the application's own can show the text");
        field.Editor.IsPasswordRevealed = false;
        ui.RunUntilIdle();
        Assert.IsFalse(DrawnValues(ui).Contains("secret"));
    }

    private static List<string> DrawnValues(UITest ui)
    {
        var shown = new List<string>();
        foreach (AccessibleElement element in ui.Accessibility.DescendantsAndSelf())
            if (element.Value is { Length: > 0 } value)
                shown.Add(value);
        return shown;
    }

    [TestMethod]
    [DataRow(MaterialTextFieldVariant.Filled, true)]
    [DataRow(MaterialTextFieldVariant.Outlined, false)]
    public void AFieldOfTokensFloatsItsLabelAndReadsTheirWordsBetweenItsAffixes(MaterialTextFieldVariant variant, bool singleLine)
    {
        var ada = new InlineToken("ada", "@Ada");
        var document = new InlineDocument(singleLine);
        document.TryReset(new InlineFragment(InlineSegment.FromToken(ada)));
        InlineTokenContext shown = null!;
        Node Render(InlineTokenContext item)
        {
            shown = item;
            var selected = new Signal<bool>(false);
            return MaterialUI.InputChip(item.Token.AlternativeText, () => selected.Value, value => selected.Value = value,
                () => item.TryRemove(), Glyphs.Close).Enabled(() => item.CanRemove);
        }

        MaterialTextFieldNode field = (variant == MaterialTextFieldVariant.Filled
            ? MaterialUI.FilledTextField(document, Render)
            : MaterialUI.OutlinedTextField(document, Render)).Label("Recipients").Prefix("to ").Suffix(" only").ReadOnly(true);
        Node other = MaterialUI.TextButton("Other", static () => { });
        using UITest ui = Show(Column(field, other).AlignItems(Align.Start));
        ui.RunAnimations();
        Assert.AreEqual(!singleLine, field.Editor.IsMultiline, "the document decides the lines");
        Assert.AreEqual(16f, UITest.BoundsOf(ui.FindByText("Recipients")).Height, 0.01f, "a token alone floats the label");
        AssertReads("to @Ada only");
        Assert.IsFalse(shown.TryRemove(), "a read-only field keeps its tokens");

        field.ReadOnly(false);
        ui.RunUntilIdle();
        ui.Click(ui.FindByTestId("input-remove-target"));
        ui.RunAnimations();
        Assert.AreEqual(0, document.Length);
        Assert.IsTrue(field.Editor.IsFocused, "removing the focused chip returns focus to the editor");
        Assert.AreEqual(16f, UITest.BoundsOf(ui.FindByText("Recipients")).Height, 0.01f, "the focused field keeps its label up");
        Assert.IsTrue(ui.Focus(other));
        ui.RunAnimations();
        Assert.AreEqual(24f, UITest.BoundsOf(ui.FindByText("Recipients")).Height, 0.01f, "the empty field's label rests after focus leaves");
        AssertReads("to  only");

        Assert.IsTrue(ui.Focus(field.Editor));
        ui.Type("hi @a");
        Assert.IsTrue(field.Editor.TryReplaceToken(3, 5, ada));
        ui.RunUntilIdle();
        AssertReads("to hi @Ada only");

        void AssertReads(string value)
        {
            AccessibleElement input = ui.FindAccessible(singleLine ? SemanticRole.TextInput : SemanticRole.MultilineTextInput, "Recipients");
            Assert.AreEqual(value, input.Value);
            Assert.IsFalse(DrawnValues(ui).Exists(static text => text.Contains('\uFFFC')), "no element reads the token's placeholder character");
        }
    }

    [TestMethod]
    public void AMultiLineFieldGrowsAndEnterInsertsALineBreak()
    {
        MaterialTextFieldNode area = null!;
        using UITest ui = Show(area = MaterialUI.FilledTextField("one\ntwo", multiline: true).Label("Notes"));
        Assert.IsTrue(UITest.BoundsOf(area).Height > 56f, "a multi-line field grows with its lines");
        Assert.IsTrue(ui.Focus(area.Editor));
        ui.Type("\nthree");
        Assert.AreEqual("one\ntwo\nthree", area.Editor.Text, "Enter inserts a line break in a multi-line field");
    }
}
