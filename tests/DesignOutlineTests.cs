using Terminal.Gui.Drawing;
using Attribute = Terminal.Gui.Drawing.Attribute;

namespace UnitTests;

internal class DesignOutlineTests : Tests
{
    // A view unknown to the designer can paint content without exposing any Text.
    private sealed class CustomView : View { }

    private static Scheme Background(Color color) => new()
    {
        Normal = new Attribute(Color.White, color),
        Focus = new Attribute(Color.White, color)
    };

    private string CellAt(View view, int x, int y)
    {
        var p = view.ContentToScreen(new Point(x, y));
        return App.Driver!.Contents![p.Y, p.X].Grapheme;
    }

    private void Attach(Design root, View child, string name = "child")
    {
        child.SetScheme(Background(Color.Blue));
        child.Data = root.CreateSubControlDesign(name, child);
        root.View.Add(child);
    }

    [TestCase(typeof(Label))]
    [TestCase(typeof(TextField))]
    [TestCase(typeof(CustomView))]
    [TestCase(typeof(View))]
    [TestCase(typeof(Terminal.Gui.Editor.Editor))]
    public void EmptyControlTracksParentBackground(Type type)
    {
        var root = Get10By10View();
        using var parent = root.View;
        parent.SetScheme(Background(Color.Red));
        var child = (View)Activator.CreateInstance(type)!;
        child.X = 1;
        child.Y = 2;
        child.Width = 7;
        child.Height = 3;
        Attach(root, child);
        App.LayoutAndDraw();
        SelectionManager.Instance.SetSelection((Design)child.Data!);
        SelectionManager.Instance.Clear();
        App.LayoutAndDraw(true);
        Assert.That(child.GetExplicitScheme()?.Normal.Background, Is.EqualTo(new Color(Color.Blue)));
        Assert.That(CellAt(child, 3, 0), Is.EqualTo(" "));

        parent.SetScheme(Background(Color.Blue));
        App.LayoutAndDraw(true);
        Assert.That(CellAt(child, 3, 0), Is.EqualTo("."));

        parent.SetScheme(Background(Color.Red));
        App.LayoutAndDraw(true);
        Assert.That(CellAt(child, 3, 0), Is.EqualTo(" "));
    }

    [Test]
    public void LoadedNestedControlsUseTheirImmediateParentForPreview()
    {
        var root = Get10By10View();
        using var parent = root.View;
        var panel = new View { Data = "panel", X = 1, Y = 1, Width = 8, Height = 8 };
        var edge = new Label { Data = "edge", Width = 4, Height = 1, Text = "Edge" };
        var back = new Label { Data = "back", X = 2, Y = 3, Width = 4, Height = 1, Text = "Back" };
        var front = new Label { Data = "front", X = 1, Y = 1, Width = 6, Height = 5 };
        parent.SetScheme(Background(Color.Red));
        panel.SetScheme(Background(Color.Blue));
        front.SetScheme(Background(Color.Blue));
        panel.Add(edge, back, front);
        parent.Add(panel);

        root.CreateSubControlDesigns();
        App.LayoutAndDraw(true);
        Assert.That(CellAt(parent, 0, 0), Is.EqualTo("."));
        Assert.That(CellAt(panel, 0, 0), Is.EqualTo("E"));
        Assert.That(CellAt(panel, 6, 0), Is.EqualTo("."));
        Assert.That(CellAt(front, 2, 0), Is.EqualTo("."));
        Assert.That(CellAt(back, 0, 0), Is.EqualTo("B"));

        front.Text = "Top";
        App.LayoutAndDraw(true);
        Assert.That(front.Frame.Height, Is.EqualTo(5));
        Assert.That(front.ViewportSettings.HasFlag(ViewportSettingsFlags.Transparent), Is.False);
        Assert.That(CellAt(front, 0, 0), Is.EqualTo("T"));
        Assert.That(CellAt(back, 0, 0), Is.EqualTo(" "));
    }

    [Test]
    public void SelectionDoesNotPinAnInheritedScheme()
    {
        var root = Get10By10View();
        using var parent = root.View;
        var child = new CustomView { X = 1, Y = 1, Width = 6, Height = 2 };
        var design = root.CreateSubControlDesign("child", child);
        child.Data = design;
        parent.Add(child);
        SelectionManager.Instance.SetSelection(design);
        parent.SetScheme(Background(Color.Red));
        SelectionManager.Instance.Clear();
        App.LayoutAndDraw(true);
        Assert.That(child.HasScheme, Is.False);
        Assert.That(child.GetScheme(), Is.SameAs(parent.GetScheme()));
        Assert.That(CellAt(child, 2, 0), Is.EqualTo("."));
    }

    [Test]
    public void TextAndNativeBordersRemainIntact()
    {
        var root = Get10By10View();
        using var parent = root.View;
        parent.SetScheme(Background(Color.Blue));
        var label = new Label { X = 1, Y = 1, Width = 7, Height = 4, Text = "Hello" };
        Attach(root, label);
        SelectionManager.Instance.Clear();
        App.LayoutAndDraw(true);
        Assert.That(CellAt(label, 0, 0), Is.EqualTo("H"));
        Assert.That(CellAt(label, 6, 0), Is.EqualTo(" "));

        label.Text = "";
        App.LayoutAndDraw(true);
        Assert.That(CellAt(label, 0, 0), Is.EqualTo("."));
        label.BorderStyle = LineStyle.Single;
        App.LayoutAndDraw(true);
        Assert.That(CellAt(label, 0, 0), Is.EqualTo(" "));
        Assert.That(label.Border.Thickness, Is.Not.EqualTo(Thickness.Empty));
    }

    [Test]
    public void SelectingAndEditingPreserveExplicitTransparency()
    {
        var root = Get10By10View();
        using var parent = root.View;
        var label = new Label { X = 1, Y = 1, Width = 6, Height = 2 };
        label.ViewportSettings |= ViewportSettingsFlags.Transparent;
        var original = label.ViewportSettings;
        Attach(root, label);
        App.LayoutAndDraw(true);
        SelectionManager.Instance.SetSelection((Design)label.Data!);
        label.Text = "Name";
        App.LayoutAndDraw(true);
        Assert.That(label.ViewportSettings, Is.EqualTo(original));
        Assert.That(CellAt(label, 0, 0), Is.EqualTo("N"));
    }

    [Test]
    public void CustomDrawingPreventsAnOutlineEvenWhenTextIsEmpty()
    {
        var root = Get10By10View();
        using var parent = root.View;
        parent.SetScheme(Background(Color.Blue));
        var child = new CustomView { X = 1, Y = 1, Width = 6, Height = 3 };
        child.DrawingContent += (_, _) => child.AddRune(2, 1, new System.Text.Rune('*'));
        Attach(root, child);
        App.LayoutAndDraw(true);
        Assert.That(CellAt(child, 2, 1), Is.EqualTo("*"));
        Assert.That(CellAt(child, 0, 0), Is.EqualTo(" "));
    }

    [Test]
    public void ProgressIsNotBlankEvenWithNoText()
    {
        var root = Get10By10View();
        using var parent = root.View;
        parent.SetScheme(Background(Color.Blue));
        var progress = new ProgressBar { X = 1, Y = 2, Width = 6, Fraction = 1 };
        Attach(root, progress);
        App.LayoutAndDraw(true);
        Assert.That(CellAt(progress, 0, 0), Is.EqualTo(progress.SegmentCharacter.ToString()));
        Assert.That(progress.ViewportSettings.HasFlag(ViewportSettingsFlags.Transparent), Is.False);
    }

    [TestCase(typeof(Label))]
    [TestCase(typeof(TextField))]
    [TestCase(typeof(Terminal.Gui.Editor.Editor))]
    public void EmptyOverlayRevealsSiblingOnlyInDesignPreview(Type type)
    {
        var root = Get10By10View();
        using var parent = root.View;
        parent.SetScheme(Background(Color.Blue));
        var back = new Label { X = 2, Y = 3, Width = 4, Height = 1, Text = "Back" };
        Attach(root, back, "back");
        var front = (View)Activator.CreateInstance(type)!;
        front.X = 1;
        front.Y = 1;
        front.Width = 7;
        front.Height = 5;
        var settings = front.ViewportSettings;
        Attach(root, front, "front");
        App.LayoutAndDraw();
        SelectionManager.Instance.Clear();
        App.LayoutAndDraw(true);
        Assert.That(CellAt(front, 3, 0), Is.EqualTo("."));
        Assert.That(CellAt(back, 0, 0), Is.EqualTo("B"));

        var original = Editor.ShowBorders;
        try
        {
            Editor.ShowBorders = false;
            App.LayoutAndDraw(true);
            Assert.That(CellAt(front, 3, 0), Is.EqualTo(" "));
            Assert.That(CellAt(back, 0, 0), Is.EqualTo(" "));
            Assert.That(front.ViewportSettings, Is.EqualTo(settings));
        }
        finally
        {
            Editor.ShowBorders = original;
        }

        App.LayoutAndDraw(true);
        Assert.That(CellAt(back, 0, 0), Is.EqualTo("B"));
        SelectionManager.Instance.SetSelection((Design)front.Data!);
        App.LayoutAndDraw(true);
        Assert.That(CellAt(front, 3, 0), Is.EqualTo(" "));
        Assert.That(front.ViewportSettings, Is.EqualTo(settings));
    }
}
