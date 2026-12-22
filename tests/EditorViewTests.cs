namespace UnitTests;

internal class EditorViewTests : Tests
{
    [Test]
    public void PartialBoxSelectionIncludesEmptyEditorAndOverlappingControls()
    {
        var root = Get10By10View();
        using var rootView = root.View;
        var progress = ViewFactory.Create<ProgressBar>(5);
        progress.X = 2;
        progress.Y = 2;
        var field = ViewFactory.Create<TextField>(5);
        field.X = 2;
        field.Y = 3;
        var editor = ViewFactory.Create<Terminal.Gui.Editor.Editor>(7, 5);
        editor.X = 1;
        editor.Y = 1;
        new AddViewOperation(App, progress, root, "progress").Do();
        new AddViewOperation(App, field, root, "field").Do();
        new AddViewOperation(App, editor, root, "editor").Do();
        App.LayoutAndDraw();

        var manager = new MouseManager(App);
        App.Mouse.MouseEvent += (_, mouse) => manager.HandleMouse(mouse, root);
        // Start on empty space and cross all three views without touching the editor's first row.
        App.Mouse.RaiseMouseEvent(new Mouse { ScreenPosition = new Point(8, 7), Flags = MouseFlags.LeftButtonPressed });
        App.Mouse.RaiseMouseEvent(new Mouse { ScreenPosition = new Point(4, 2), Flags = MouseFlags.LeftButtonPressed | MouseFlags.PositionReport });
        App.Mouse.RaiseMouseEvent(new Mouse { ScreenPosition = new Point(4, 2), Flags = MouseFlags.LeftButtonReleased });
        App.LayoutAndDraw();

        Assert.That(SelectionManager.Instance.Selected, Is.EquivalentTo(new[] { progress.Data, field.Data, editor.Data }));
        Assert.That(App.Driver!.Contents![2, 2].Grapheme, Is.EqualTo(progress.SegmentCharacter.ToString()));
        Assert.That(App.Driver.Contents[3, 2].Grapheme, Is.EqualTo("H"));
        Assert.That(App.Driver.Contents[5, 7].Grapheme, Is.EqualTo("╬"));
    }

    [Test]
    public void ClickingEmptyWindowAfterOverlapKeepsEditorVisible()
    {
        using var window = ViewFactory.Create<Window>(24, 12);
        var root = new Design(App, new SourceCodeFile("Overlap.cs"), Design.RootDesignName, window);
        window.Data = root;
        App.TopRunnableView!.Add(window);
        var progress = ViewFactory.Create<ProgressBar>(5);
        progress.X = 2;
        progress.Y = 2;
        var field = ViewFactory.Create<TextField>(5);
        field.X = 2;
        field.Y = 3;
        var editor = ViewFactory.Create<Terminal.Gui.Editor.Editor>(9, 5);
        editor.X = 11;
        editor.Y = 1;
        new AddViewOperation(App, progress, root, "progress").Do();
        new AddViewOperation(App, field, root, "field").Do();
        new AddViewOperation(App, editor, root, "editor").Do();
        var manager = new MouseManager(App);
        App.Mouse.MouseEvent += (_, mouse) => manager.HandleMouse(mouse, root);
        App.LayoutAndDraw();

        void Send(int x, int y, MouseFlags flags)
        {
            App.Mouse.RaiseMouseEvent(new Mouse { ScreenPosition = window.ContentToScreen(new Point(x, y)), Flags = flags });
            App.LayoutAndDraw();
        }

        Send(13, 3, MouseFlags.LeftButtonPressed);
        Send(3, 3, MouseFlags.LeftButtonPressed | MouseFlags.PositionReport);
        Send(3, 3, MouseFlags.LeftButtonReleased);
        Assert.That(editor.Frame.Location, Is.EqualTo(new Point(1, 1)));
        Assert.That(editor.HasFocus, Is.True);

        Send(15, 7, MouseFlags.LeftButtonPressed);
        Send(15, 7, MouseFlags.LeftButtonReleased);
        Send(15, 7, MouseFlags.LeftButtonClicked);
        Assert.That(SelectionManager.Instance.Selected, Is.Empty);
        void AssertOverlapVisible()
        {
            var frame = editor.FrameToScreen();
            Assert.That(App.Driver!.Contents![frame.Y, frame.X + 3].Grapheme, Is.EqualTo("."));
            Assert.That(App.Driver.Contents[frame.Y + 1, frame.X + 1].Grapheme, Is.EqualTo(progress.SegmentCharacter.ToString()));
            Assert.That(App.Driver.Contents[frame.Y + 2, frame.X + 1].Grapheme, Is.EqualTo("H"));
        }

        AssertOverlapVisible();
        App.LayoutAndDraw(true);
        AssertOverlapVisible();

        Send(3, 3, MouseFlags.LeftButtonPressed);
        Send(3, 3, MouseFlags.LeftButtonReleased);
        Send(3, 3, MouseFlags.LeftButtonClicked);
        Assert.That(SelectionManager.Instance.Selected.Single(), Is.SameAs(editor.Data));
    }

    [Test]
    public void EmptyEditorRemainsVisibleAfterClickingAnotherView()
    {
        var root = Get10By10View();
        using var rootView = root.View;
        var field = ViewFactory.Create<TextField>();
        var editor = ViewFactory.Create<Terminal.Gui.Editor.Editor>(7, 4);
        editor.Y = 2;
        new AddViewOperation(App, field, root, "field").Do();
        new AddViewOperation(App, editor, root, "editor").Do();
        App.TopRunnableView!.LayoutSubViews();
        var manager = new MouseManager(App);
        App.Mouse.MouseEvent += (_, mouse) => manager.HandleMouse(mouse, root);

        void Click(Point point)
        {
            foreach (var flags in new[] { MouseFlags.LeftButtonPressed, MouseFlags.LeftButtonReleased, MouseFlags.LeftButtonClicked })
            {
                App.Mouse.RaiseMouseEvent(new Mouse { ScreenPosition = point, Flags = flags });
            }

            App.LayoutAndDraw();
        }

        Click(new Point(3, 3));
        Assert.That(editor.HasFocus, Is.True);
        Click(new Point(1, 0));
        Assert.That(field.HasFocus, Is.True);
        Assert.That(editor.Text, Is.Empty);
        Assert.That(App.Driver!.Contents![2, 3].Grapheme, Is.EqualTo("."));
        Assert.That(App.Driver.Contents[5, 3].Grapheme, Is.EqualTo("."));

        var showBorders = Editor.ShowBorders;
        try
        {
            Editor.ShowBorders = false;
            App.LayoutAndDraw(true);
            Assert.That(App.Driver.Contents[2, 3].Grapheme, Is.EqualTo(" "));
        }
        finally
        {
            Editor.ShowBorders = showBorders;
        }

        App.LayoutAndDraw(true);
        Assert.That(App.Driver.Contents[2, 3].Grapheme, Is.EqualTo("."));
        Click(new Point(3, 3));
        Assert.That(editor.HasFocus, Is.True);
        Assert.That(App.Driver.Contents[2, 3].Grapheme, Is.Not.EqualTo("."));

        editor.Text = "Sample";
        Click(new Point(1, 0));
        Assert.That(App.Driver.Contents[2, 3].Grapheme, Is.EqualTo("p"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ClickingOrDraggingEditorKeepsItFocusedAndSelected(bool drag)
    {
        var root = Get10By10View();
        using var rootView = root.View;
        var progress = ViewFactory.Create<ProgressBar>();
        var field = ViewFactory.Create<TextField>();
        field.Y = 1;
        var editor = ViewFactory.Create<Terminal.Gui.Editor.Editor>(7, 4);
        editor.Y = 2;
        new AddViewOperation(App, progress, root, "progress").Do();
        new AddViewOperation(App, field, root, "field").Do();
        new AddViewOperation(App, editor, root, "editor").Do();
        App.TopRunnableView!.LayoutSubViews();
        progress.SetFocus();
        Assert.That(progress.HasFocus, Is.True);

        var manager = new MouseManager(App);
        App.Mouse.MouseEvent += (_, mouse) => manager.HandleMouse(mouse, root);
        var point = new Point(3, 3);
        void Send(MouseFlags flags) => App.Mouse.RaiseMouseEvent(new Mouse { ScreenPosition = point, Flags = flags });

        Send(MouseFlags.LeftButtonPressed);
        if (drag)
        {
            point = new Point(5, 4);
            Send(MouseFlags.LeftButtonPressed | MouseFlags.PositionReport);
        }

        Send(MouseFlags.LeftButtonReleased);
        if (!drag)
        {
            Send(MouseFlags.LeftButtonClicked);
        }

        Assert.That(editor.Frame.Location, Is.EqualTo(drag ? new Point(2, 3) : new Point(0, 2)));
        Assert.That(editor.HasFocus, Is.True);
        Assert.That(SelectionManager.Instance.Selected.Single(), Is.SameAs(editor.Data));
    }

    [Test]
    public void RoundTripPreservesEditorTextAndSettings()
    {
        const string text = "First line\nSecond line";
        using var reopened = RoundTrip<Window, Terminal.Gui.Editor.Editor>((_, editor) =>
        {
            editor.Text = text;
            editor.Multiline = true;
            editor.WordWrap = true;
        }, out var original);
        using var originalEditor = original;

        Assert.That(reopened.Text, Is.EqualTo(text));
        Assert.That(reopened.Multiline, Is.True);
        Assert.That(reopened.WordWrap, Is.True);
    }

    [Test]
    public void TestSettingToNull()
    {
        using var tv = new Terminal.Gui.Editor.Editor();

        var d = new Design(App, new SourceCodeFile("Blah.cs"), "mytv", tv);
        tv.Data = d;
        tv.Text = "fff";

        var op = new SetPropertyOperation(App,
            d,
            d.GetDesignableProperty("Text") ?? throw new System.Exception("Did not find expected designable property"),
            tv.Text, null);

        op.Do();

        ClassicAssert.IsTrue(string.IsNullOrEmpty(tv.Text));
    }
}
