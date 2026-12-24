using Terminal.Gui.ViewBase;

namespace UnitTests;

[TestFixture]
[TestOf( typeof( TerminalGuiDesigner.ViewExtensions ) )]
[Category( "Core" )]
[Category( "UI" )]
internal class ViewExtensionsTests : Tests
{
    [Test]
    public void HitTestLooksThroughDraggedViewAndItsChildren()
    {
        using var root = Get10By10View().View;
        var target = new View { Width = 8, Height = 8 };
        var dragged = new View { Width = 6, Height = 6, CanFocus = true };
        var child = new View { Width = 4, Height = 4 };
        dragged.Add(child);
        root.Add(target, dragged);
        App.TopRunnableView!.LayoutSubViews();

        dragged.SetFocus();
        Assert.That(dragged.HasFocus, Is.True);
        int visibilityChanges = 0;
        dragged.VisibleChanged += (_, _) => visibilityChanges++;
        var mouse = new Mouse { Position = new Point(2, 2) };
        Assert.That(root.HitTest(App, mouse, out _, out _), Is.SameAs(child));
        Assert.That(root.HitTest(App, mouse, out _, out _, dragged), Is.SameAs(target));
        Assert.That(visibilityChanges, Is.Zero);
        Assert.That(dragged.HasFocus, Is.True);
    }

    // upper left corner tests
    [TestCase(1, 1, false, false, false)]
    [TestCase(2, 3, true, true, false)]
    [TestCase(2, 4, true, true, false)]
    [TestCase(3, 3, true, true, false)]
    [TestCase(3, 4, true, false, false)]

    // lower left corner tests
    [TestCase(1, 6, false, false, false)]
    [TestCase(2, 5, true, true, false)]
    [TestCase(2, 3, true, true, false)]
    [TestCase(3, 5, true, true, false)]
    [TestCase(3, 4, true, false, false)]
    public void TestHitTest(int x, int y, bool hit, bool border, bool lowerRight)
    {
        var v = Get10By10View().View;

        v.X = 2;
        v.Y = 3;
        v.Width = 5;
        v.Height = 3;

        // Hit test does not find things that are not designable
        v.Data = new Design(App, new SourceCodeFile("MyView.cs"), "myview", v);

        App.TopRunnableView.Add(v);
        bool isLowerRight;
        bool isBorder;

        var result = v.HitTest(App,
            new Mouse
        {
                Position = new Point(x, y),
        }, out isBorder, out isLowerRight);

        // click didn't land in anything
        if (hit)
        {
            ClassicAssert.AreSame(v, result);
        }
        else
        {
            ClassicAssert.AreSame(App.TopRunnableView,result);
        }

        ClassicAssert.AreEqual(lowerRight, isLowerRight);
        ClassicAssert.AreEqual(border, isBorder);
    }

    [TestCase(typeof(Label), false)]
    [TestCase(typeof(TableView), false)]
    [TestCase(typeof(View), true)]
    [TestCase(typeof(Window), true)]
    public void TestIsContainerView(Type viewType, bool expectIsContainerView)
    {
        var inst = (View?)Activator.CreateInstance(viewType)
            ?? throw new Exception("CreateInstance returned null!");

        ClassicAssert.AreEqual(expectIsContainerView, inst.IsContainerView());
    }

    [TestCase(typeof(Label), false)]
    [TestCase(typeof(TableView), false)]
    [TestCase(typeof(Window), false)]
    [TestCase(typeof(View), true)]
    public void TestOutOfBox_IsBorderlessContainerView(Type viewType, bool expectResult)
    {
        var inst = (View?)Activator.CreateInstance(viewType)
            ?? throw new Exception("CreateInstance returned null!");

        ClassicAssert.AreEqual(expectResult, inst.IsBorderlessContainerView());
    }

    // Claude - Fable 5
    [Test]
    public void TestGetExplicitScheme_NullUntilExplicitlySet()
    {
        var v = Get10By10View().View;

        Assert.That(v.GetExplicitScheme(), Is.Null,
            "View with no explicitly assigned Scheme should report null explicit scheme");

        var scheme = new Terminal.Gui.Drawing.Scheme();
        v.SetScheme(scheme);

        Assert.That(v.GetExplicitScheme(), Is.SameAs(scheme),
            "After SetScheme, GetExplicitScheme should return the assigned Scheme");
    }

    [Test]
    public void TestHitTest_WindowWithFrameView_InBorder()
    {
        var w = new Window();
        var f = new FrameView()
        {
            Width = 5,
            Height = 5,
        };

        // Hit test does not find things that are not designable
        f.Data = new Design(App, new SourceCodeFile("MyView.cs"), "myframe", f);

        w.Add(f);
        Application.Begin(w);
        w.LayoutSubViews();

        ClassicAssert.AreSame(w, w.HitTest(App, new Mouse {Position = new Point(13, 0) }, out var isBorder, out _),
            "Expected 0,0 to be the window border (its client area should start at 1,1)");
        ClassicAssert.IsTrue(isBorder);

        // 1,1
        ClassicAssert.AreSame(f, w.HitTest(App, new Mouse {Position = new Point(1, 1) }, out isBorder, out _),
            "Expected 1,1 to be the Frame border (its client area should start at 1,1)");
        ClassicAssert.IsTrue(isBorder);
    }
}
