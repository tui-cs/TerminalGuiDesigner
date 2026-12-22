using System.Runtime.CompilerServices;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;

namespace UnitTests.UI;

[TestFixture]
[TestOf( typeof( MouseManager ) )]
[Category( "UI" )]
internal class MouseManagerTests : Tests
{
    [TestCase(typeof(ProgressBar), 10, 1)]
    [TestCase(typeof(TextField), 10, 1)]
    [TestCase(typeof(DateEditor), 10, 1)]
    [TestCase(typeof(TimeEditor), 10, 1)]
    [TestCase(typeof(SpinnerView), 8, 1)]
    [TestCase(typeof(NumericUpDown<int>), 10, 1)]
    [TestCase(typeof(Line), 10, 1)]
    [TestCase(typeof(Line), 1, 4, true)]
    [TestCase(typeof(TableView), 10, 4)]
    public void DiagonalResizeRespectsViewDimensions(Type type, int width, int height, bool vertical = false)
    {
        Design root = Get10By10View();
        using View view = (View)Activator.CreateInstance(type)!;
        if (vertical)
        {
            ((Line)view).Orientation = Orientation.Vertical;
        }

        int initialWidth = vertical ? 1 : 8;
        int initialHeight = vertical ? 3 : 1;
        view.Width = initialWidth;
        view.Height = initialHeight;
        view.Data = new Design(App, root.SourceCode, "view", view);
        root.View.Add(view);
        MouseManager manager = new(App);

        void CheckSize(int w, int h)
        {
            Assert.That(view.Width, Is.EqualTo(Dim.Absolute(w)));
            Assert.That(view.Height, Is.EqualTo(Dim.Absolute(h)));
        }

        manager.HandleMouse(new Mouse { Position = new Point(initialWidth - 1, initialHeight - 1), Flags = MouseFlags.LeftButtonPressed }, root);
        manager.HandleMouse(new Mouse { Position = new Point(9, 3), Flags = MouseFlags.LeftButtonPressed }, root);
        CheckSize(width, height);
        manager.HandleMouse(new Mouse { Position = new Point(9, 3), Flags = MouseFlags.LeftButtonReleased }, root);
        CheckSize(width, height);
        if (view is SpinnerView)
        {
            Assert.That(OperationManager.Instance.UndoStackSize, Is.Zero);
            return;
        }

        OperationManager.Instance.Undo();
        CheckSize(initialWidth, initialHeight);
        OperationManager.Instance.Redo();
        CheckSize(width, height);
    }

    [Test]
    public void DragResizeView<T>( [ValueSource( nameof( DragResizeView_Types ) )] T dummy )
        where T : View, new( )
    {
        Design d = Get10By10View();
        Assume.That( dummy, Is.TypeOf<T>( ) );

        using T view = ViewFactory.Create<T>( );
        
        if (view is Button btn)
        {
            btn.ShadowStyle = null;
        }

        view.Width = 8;
        view.Height = 1;
        
        Assert.That(view.Viewport.Height, Is.EqualTo(1));
        Assert.That(view.Viewport.Width, Is.EqualTo(8));

        Design design = new(App, d.SourceCode, "myView", view );
        view.Data = design;
        d.View.Add( view );

        Assert.That(view.Viewport.Width, Is.EqualTo(8));


        Assert.That( view.Viewport.Width, Is.EqualTo( 8 ) );
        MouseManager mgr = new(App);

        // we haven't done anything yet
        Assert.Multiple( ( ) =>
        {
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
            Assert.That( view.Viewport.Width, Is.EqualTo( 8 ) );
            Assert.That( view.Viewport.Height, Is.EqualTo( 1 ) );
        } );

        // user presses down in the lower right of control
        Mouse e = new( )
        {
            Position = new Point( 6, 0),
            Flags = MouseFlags.LeftButtonPressed
        };

        mgr.HandleMouse( e, d );

        Assert.Multiple( ( ) =>
        {
            // we still haven't committed to anything
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
        } );

        // user pulled view size +1 width and +1 height
        e = new( )
        {
            Position = new System.Drawing.Point(9,0),
            Flags = MouseFlags.LeftButtonPressed
        };
        mgr.HandleMouse( e, d );

        // we still haven't committed to anything
        Assert.Multiple( ( ) =>
        {
            Assert.That( view.Viewport.Width, Is.EqualTo( 10 ), "Expected resize to increase Width when dragging" );
            Assert.That( view.Viewport.Height, Is.EqualTo( 1 ), "Expected resize of button to ignore Y component" );
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
        } );

        // user releases mouse (in place)
        e = new( )
        {
            Position = new Point(9, 0)
        };
        mgr.HandleMouse( e, d );

        Assert.Multiple( ( ) =>
        {
            Assert.That( view.Viewport.Width, Is.EqualTo( 10 ), "Expected resize to increase Width when dragging" );
            Assert.That( view.Viewport.Height, Is.EqualTo( 1 ) );

            // we have now committed the drag so could undo
            Assert.That( OperationManager.Instance.UndoStackSize, Is.EqualTo( 1 ) );
        } );
    }


    [Test]
    public void DragResize_ShadowButton()
    {
        Design d = Get10By10View();

        using Button btn = ViewFactory.Create<Button>();
        btn.Width = 8;
        btn.Height = 2;
        btn.ShadowStyle = ShadowStyles.Opaque;

        Design design = new(App, d.SourceCode, "myView", btn);
        btn.Data = design;
        d.View.Add(btn);

        Assert.That(btn.Margin, Is.Not.Null);
        var shadow = btn.Margin.View!.SubViews.ElementAt(0);
        Assert.That(shadow,Is.InstanceOf<ShadowView>());
        Assert.That(shadow.IsAdornment,Is.True);
        Assert.That(shadow.GetAdornmentParent(),Is.SameAs(btn));


        // View width is 8 but 1 is taken up by the shadow so content width is 7
        Assert.That(btn.GetContentSize().Width, Is.EqualTo(7));
        // View height is 2 but 1 is taken up by the shadow so content height is 1
        Assert.That(btn.GetContentSize().Height, Is.EqualTo(1));
        MouseManager mgr = new(App);

        // we haven't done anything yet
        Assert.Multiple(() =>
        {
            Assert.That(OperationManager.Instance.UndoStackSize, Is.Zero);
            Assert.That(btn.GetContentSize().Width, Is.EqualTo(7));
            Assert.That(btn.GetContentSize().Height, Is.EqualTo(1));
        });

        // user presses down in the lower right of control
        Mouse e = new()
        {
            Position = new Point(7, 1),
            Flags = MouseFlags.LeftButtonPressed
        };
        
        mgr.HandleMouse(e, d);

        Assert.Multiple(() =>
        {
            // we still haven't committed to anything
            Assert.That(OperationManager.Instance.UndoStackSize, Is.Zero);
        });

        // user pulled view size +1 width and +1 height
        e = new()
        {
            Position = new System.Drawing.Point(8, 2),
            Flags = MouseFlags.LeftButtonPressed
        };
        mgr.HandleMouse(e, d);

        // we still haven't committed to anything
        Assert.Multiple(() =>
        {
            Assert.That(btn.GetContentSize().Width, Is.EqualTo(8), "Expected resize to increase Width when dragging");
            Assert.That(btn.GetContentSize().Height, Is.EqualTo(2), "Expected resize to increase Height when dragging");
            Assert.That(OperationManager.Instance.UndoStackSize, Is.Zero);
        });

        // user releases mouse (in place)
        e = new()
        {
            Position = new Point(8, 2)
        };
        mgr.HandleMouse(e, d);

        Assert.Multiple(() =>
        {
            Assert.That(btn.GetContentSize().Width, Is.EqualTo(8), "Expected release in place not to further resize");
            Assert.That(btn.GetContentSize().Height, Is.EqualTo(2), "Expected release in place not to further resize");

            // we have now committed the drag so could undo
            Assert.That(OperationManager.Instance.UndoStackSize, Is.EqualTo(1));
        });
    }

    [Test]
    public void DragResizeView_CannotResize_1By1View( [Values( 0, 3 )] int locationOfViewX, [Values( 0, 3 )] int locationOfViewY )
    {
        Design d = Get10By10View( );

        using View view = ViewFactory.Create<View>( );
        view.Width = Dim.Fill( );
        view.X = locationOfViewX;
        view.Y = locationOfViewY;
        view.Width = 1;
        view.Height = 1;

        Design design = new(App, d.SourceCode, "myView", view );
        view.Data = design;
        d.View.Add( view );

        d.View.LayoutSubViews( );

        MouseManager mgr = new(App);

        // we haven't done anything yet
        Assert.Multiple( ( ) =>
        {
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
            Assert.That( view.Frame.X, Is.EqualTo( locationOfViewX ) );
            Assert.That( view.Frame.Y, Is.EqualTo( locationOfViewY ) );
            Assert.That( view.GetContentSize().Width, Is.EqualTo( 1 ) );
            Assert.That( view.GetContentSize().Height, Is.EqualTo( 1 ) );
        } );

        // user presses down in the lower right of control
        Mouse e = new( )
        {
            Position = new Point(locationOfViewX,locationOfViewY),
            Flags = MouseFlags.LeftButtonPressed
        };

        View? hit = view.HitTest( App, e, out bool isBorder, out bool isLowerRight );
        Assert.Multiple( ( ) =>
        {
            Assert.That( hit, Is.SameAs( view ) );
            Assert.That( isBorder );
            Assert.That( isLowerRight, Is.False, "Upper left should never be considered lower right even if view is 1x1" );
        } );

        mgr.HandleMouse( e, d );

        Assert.Multiple( ( ) =>
        {
            Assert.That( view.Frame.Y, Is.EqualTo( locationOfViewY ) );

            // we still haven't committed to anything
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
        } );

        // user pulled view size down and left
        e = new( )
        {
            Position = new Point(6,3),
            Flags = MouseFlags.LeftButtonPressed
        };
        mgr.HandleMouse( e, d );

        Assert.Multiple( ( ) =>
        {
            Assert.That( view.GetContentSize().Width, Is.EqualTo( 1 ) );
            Assert.That( view.GetContentSize().Height, Is.EqualTo( 1 ) );
        } );
    }

    [Test]
    [TestCaseSource( nameof( DragResizeView_CannotResize_DimFill_Types ) )]
    public void DragResizeView_CannotResize_DimFill<T>( T dummy )
        where T : View, new( )
    {
        Design d = Get10By10View( );
        Assume.That( dummy, Is.TypeOf<T>( ) );

        using T view = ViewFactory.Create<T>( );
        view.Width = Dim.Fill( );
        view.Height = 1;

        Design design = new(App, d.SourceCode, "myView", view );
        view.Data = design;
        d.View.Add( view );

        MouseManager mgr = new( App);

        // we haven't done anything yet
        Assert.Multiple( ( ) =>
        {
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
            Assert.That( view.GetContentSize().Width, Is.EqualTo( 10 ) );
            Assert.That( view.GetContentSize().Height, Is.EqualTo( 1 ) );
        } );

        // user presses down in the lower right of control
        Mouse e = new( )
        {
            Position = new Point(9,0),
            Flags = MouseFlags.LeftButtonPressed
        };

        mgr.HandleMouse( e, d );

        Assert.Multiple( ( ) =>
        {
            // we still haven't committed to anything
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
        } );

        // user pulled view size down and left
        e = new( )
        {
            Position = new Point(6,3),
            Flags = MouseFlags.LeftButtonPressed
        };
        mgr.HandleMouse( e, d );
        
        Assert.Multiple( ( ) =>
        {
            Assert.That( view.GetContentSize().Width, Is.EqualTo( 10 ), "Expected Width to remain constant because it is Dim.Fill()" );
            Assert.That( view.GetContentSize().Height, Is.EqualTo( 4 ), "Expected resize to update Y component" );
            Assert.That( view.Width, Is.EqualTo( Dim.Fill( ) ) );
            Assert.That( view.Height, Is.EqualTo( Dim.Absolute( 4 ) ) );
        } );

        // we still haven't committed to anything
        Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );

        // user releases mouse (in place)
        e = new( )
        {
            Position = new Point(6,3)
        };
        mgr.HandleMouse( e, d );

        Assert.Multiple( ( ) =>
        {
            Assert.That( view.GetContentSize().Width, Is.EqualTo( 10 ), "Expected Width to remain constant because it is Dim.Fill()" );
            Assert.That( view.GetContentSize().Height, Is.EqualTo( 4 ), "Expected resize to update Y component" );
            Assert.That( view.Width, Is.EqualTo( Dim.Fill( ) ) );
            Assert.That( view.Height, Is.EqualTo( Dim.Absolute( 4 ) ) );
        } );

        // we have now committed the drag so could undo
        Assert.That( OperationManager.Instance.UndoStackSize, Is.EqualTo( 1 ) );

        OperationManager.Instance.Undo( );

        // Should reset us to the initial state
        Assert.Multiple( ( ) =>
        {
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
            Assert.That( view.GetContentSize().Width, Is.EqualTo( 10 ) );
            Assert.That( view.GetContentSize().Height, Is.EqualTo( 1 ) );
            Assert.That( view.Width, Is.EqualTo( Dim.Fill( ) ) );
            Assert.That( view.Height, Is.EqualTo( Dim.Absolute( 1 ) ) );
        } );
    }

    [Test]
    [TestCaseSource( nameof( DragSelectionBox_Cases ) )]
    public void DragSelectionBox( int xStart, int yStart, int xEnd, int yEnd, int[] expectSelected )
    {
        Design d = Get10By10View( );

        /*
          Hi
            Hi
          Hi
        */

        using Label lbl1 = new()
        {
            X = 2,
            Y = 1,
            Text = "Hi"
        };
        using Label lbl2 = new()
        {
            X = 4,
            Y = 2,
            Text = "Hi"
        };

        using Label lbl3 = new()
        {
            X = 2,
            Y = 3,
            Text = "Hi"
        };

        Design[] labels =
        [
            new(App, d.SourceCode, "lbl1", lbl1 ),
            new(App, d.SourceCode, "lbl2", lbl2 ),
            new(App, d.SourceCode, "lbl3", lbl3 )
        ];

        lbl1.Data = labels[ 0 ];
        lbl2.Data = labels[ 1 ];
        lbl3.Data = labels[ 2 ];

        d.View.Add( lbl1 );
        d.View.Add( lbl2 );
        d.View.Add( lbl3 );

        SelectionManager selection = SelectionManager.Instance;
        selection.Clear( );
        MouseManager mgr = new(App);

        // user presses down
        Mouse e = new( )
        {
            Position = new Point(xStart,yStart),
            Flags = MouseFlags.LeftButtonPressed
        };

        mgr.HandleMouse( e, d );

        // user pulled selection box to destination
        e = new( )
        {
            Position = new Point(xEnd,yEnd),
            Flags = MouseFlags.LeftButtonPressed
        };
        mgr.HandleMouse( e, d );

        // user releases mouse (in place)
        e = new( )
        {
            Position = new Point(xEnd,yEnd)
        };
        mgr.HandleMouse( e, d );

        // do not expect dragging selection box to change anything
        // or be undoable
        Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );

        // for each selectable thing
        for ( int i = 0; i < labels.Length; i++ )
        {
            // its selection status should match the expectation
            // passed in the test case
            Assert.That(
                selection.Selected.ToList( ).Contains( labels[ i ] ), Is.EqualTo( expectSelected.Contains( i ) ),
                $"Expectation wrong for label index {i} (indexes are 0 based)" );
        }
    }

    [Test]
    public void DragView<T>( [ValueSource( nameof( GetDummyViewsForDrag ) )] T dummy, [Values( -5, -1, 0, 1, 5 )] int deltaX, [Values( -5, -1, 0, 1, 5 )] int deltaY )
        where T : View, new( )
    {
        const int initialViewXPos = 0;
        const int initialViewYPos = 0;
        const int startDragX = 1;
        const int startDragY = 0;

        Assume.That( dummy.GetType( ), Is.EqualTo( typeof( T ) ) );
        Design d = Get10By10View( );
        using T view = ViewFactory.Create<T>( null, null, "Hi there buddy" );
        Design viewDesign = new(App, d.SourceCode, $"my{typeof( T ).Name}", view );
        view.Data = viewDesign;
        d.View.Add( view );

        MouseManager mgr = new(App );

        // we haven't done anything yet
        Assume.That( OperationManager.Instance.UndoStackSize, Is.Zero );
        Assume.That( OperationManager.Instance.RedoStackSize, Is.Zero );
        Assume.That( view.X, Is.EqualTo( (Pos)initialViewXPos ) );
        Assume.That( view.Y, Is.EqualTo( (Pos)initialViewYPos ) );

        // user presses down over the control
        Mouse firstClick = new( )
        {
            Position = new Point(startDragX,startDragY),
            Flags = MouseFlags.LeftButtonPressed
        };

        mgr.HandleMouse( firstClick, d );

        // we still haven't committed to anything
        Assert.Multiple( ( ) =>
        {
            Assert.That( view.X, Is.EqualTo( (Pos)initialViewXPos ) );
            Assert.That( view.Y, Is.EqualTo( (Pos)initialViewYPos ) );
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
            Assert.That( OperationManager.Instance.RedoStackSize, Is.Zero );
        } );

        // user moved view but still has mouse down
        Mouse dragWithMouseButton1Down = new( )
        {
            Position = new Point(
                startDragX + deltaX,
                startDragY + deltaY),
            Flags = MouseFlags.LeftButtonPressed
        };
        mgr.HandleMouse( dragWithMouseButton1Down, d );

        // we still haven't committed to anything
        Assert.Multiple( ( ) =>
        {
            Assert.That( view.X, Is.EqualTo( (Pos)( initialViewXPos + deltaX ) ) );
            Assert.That( view.Y, Is.EqualTo( (Pos)( initialViewYPos + deltaY ) ) );
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
            Assert.That( OperationManager.Instance.RedoStackSize, Is.Zero );
        } );

        // user releases mouse
        Mouse releaseMouseButton1AtNewCoordinates = new( )
        {
            Position = new Point(
                startDragX + deltaX,
                startDragY + deltaY),
            Flags = MouseFlags.LeftButtonReleased
        };
        mgr.HandleMouse( releaseMouseButton1AtNewCoordinates, d );

        // We have now committed the drag.
        // Check position
        Assert.Multiple( ( ) =>
        {
            Assert.That( OperationManager.Instance.RedoStackSize, Is.Zero );
            Assert.That( view.X, Is.EqualTo( (Pos)( initialViewXPos + deltaX ) ) );
            Assert.That( view.Y, Is.EqualTo( (Pos)( initialViewYPos + deltaY ) ) );
        } );

        // Now check that undo state was properly tracked.
        // TODO: This should condense down after the bugs are fixed.
        // Verbose for now for easier debugging.
        bool moved = deltaX != 0 || deltaY != 0;
        Assert.That( OperationManager.Instance.UndoStackSize, Is.EqualTo( moved ? 1 : 0 ) );

        OperationManager.Instance.Undo();
        Assert.Multiple( () =>
        {
            Assert.That( view.X, Is.EqualTo( (Pos)initialViewXPos ) );
            Assert.That( view.Y, Is.EqualTo( (Pos)initialViewYPos ) );
            Assert.That( OperationManager.Instance.UndoStackSize, Is.Zero );
            Assert.That( OperationManager.Instance.RedoStackSize, Is.EqualTo( moved ? 1 : 0 ) );
        } );

        OperationManager.Instance.Redo();
        Assert.Multiple( () =>
        {
            Assert.That( view.X, Is.EqualTo( (Pos)( initialViewXPos + deltaX ) ) );
            Assert.That( view.Y, Is.EqualTo( (Pos)( initialViewYPos + deltaY ) ) );
            Assert.That( OperationManager.Instance.UndoStackSize, Is.EqualTo( moved ? 1 : 0 ) );
            Assert.That( OperationManager.Instance.RedoStackSize, Is.Zero );
        } );
    }

    private static IEnumerable<TestCaseData> DragResizeView_CannotResize_DimFill_Types( )
    {
        yield return new( (View)RuntimeHelpers.GetUninitializedObject( typeof( View ) ) ) { TestName = "DragResizeView_CannotResize_DimFill<View>" };
    }

    private static IEnumerable<View> DragResizeView_Types( )
    {
        yield return (Label)RuntimeHelpers.GetUninitializedObject( typeof( Label ) );
        yield return (Button)RuntimeHelpers.GetUninitializedObject( typeof( Button ) );
        yield return (TableView)RuntimeHelpers.GetUninitializedObject( typeof( TableView ) );
        yield return (View)RuntimeHelpers.GetUninitializedObject( typeof( View ) );
    }

    private static IEnumerable<TestCaseData> DragSelectionBox_Cases( )
    {
        yield return new( 1, 1, 4, 6, new[] { 0, 2 } );
        yield return new( 1, 1, 10, 10, new[] { 0, 1, 2 } );
    }

    private static IEnumerable<View> GetDummyViewsForDrag( )
    {
        yield return (Label)RuntimeHelpers.GetUninitializedObject( typeof( Label ) );
    }
}
