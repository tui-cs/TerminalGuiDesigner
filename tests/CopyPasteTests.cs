using Terminal.Gui.ViewBase;

namespace UnitTests;

[TestFixture]
[TestOf( typeof( CopyOperation ) )]
[TestOf( typeof( PasteOperation ) )]
[Category( "UI" )]
internal class CopyPasteTests : Tests
{
    [Test]
    public void CannotCopyRoot()
    {
        var d = Get10By10View();

        var top = new Runnable();
        top.Add(d.View);

        Assert.That(d.IsRoot);
        var copy = new CopyOperation(App, d);

        Assert.That(copy.IsImpossible);
    }

    [Test]
    public void CopyPasteTableView()
    {
        var d = Get10By10View();

        var tv = ViewFactory.Create<TableView>( );

        Assert.That( new AddViewOperation(App, tv, d, "mytbl").Do() );

        var tvDesign = GetDesign(tv);

        Assert.Multiple( ( ) =>
        {
            Assert.That(
                tv.Style.InvertSelectedCellFirstCharacter, Is.False,
                "Expected default state for this flag to be false");

            Assert.That(
                tv.FullRowSelect, Is.False,
                "Expected default state for this flag to be false");
        } );

        var dt = tv.GetDataTable();

        dt.Rows.Clear();
        dt.Columns.Clear();

        Assume.That( dt.Rows, Is.Empty );
        Assume.That( dt.Columns, Is.Empty );

        const string columnName1 = "Yarg";
        const string columnName2 = "Blerg";
        dt.Columns.Add(columnName1, typeof(int));
        dt.Columns.Add(columnName2, typeof(DateTime));

        // flip these flags, so we can check that it is properly cloned
        tv.Style.InvertSelectedCellFirstCharacter = true;
        tv.FullRowSelect = true;

        OperationManager.Instance.ClearUndoRedo();

        var selectionManager = SelectionManager.Instance;

        var copy = new CopyOperation(App, tvDesign);
        OperationManager.Instance.Do(copy);

        // TODO: Remove this comment once addressed
        // I think it would be a good idea to make the undoStack internal and then
        // expose internals to the test project namespace, so we can actually inspect
        // the collection itself.
        // Using this proxy property only gives the test limited validity.
        Assert.That( OperationManager.Instance.UndoStackSize,
                     Is.Zero,
                     "Since you cannot Undo a Copy we expected undo stack to be empty" );

        selectionManager.Clear();

        Assert.That( selectionManager.Selected, Is.Null.Or.Empty );

        var paste = new PasteOperation(App, d);
        OperationManager.Instance.Do(paste);

        Assert.Multiple( ( ) =>
        {
            Assert.That( OperationManager.Instance.UndoStackSize,
                         Is.EqualTo( 1 ),
                         "Undo stack should contain the paste operation" );

            Assert.That( selectionManager.Selected,
                         Is.Not.Empty,
                         "After pasting, the new clone should be selected" );
        } );

        var tv2Design = selectionManager.Selected.Single();
        var tv2 = (TableView)tv2Design.View;

        // The cloned table style/properties should match the copied ones
        Assert.Multiple( ( ) =>
        {
            Assert.That(tv2.Style.InvertSelectedCellFirstCharacter);
            Assert.That(tv2.FullRowSelect);
        } );

        // The cloned table columns should match the copied ones
        var tableSource = tv2.Table;
        Assume.That( tableSource, Is.Not.Null );
        Assert.Multiple( ( ) =>
        {
            Assert.That( tableSource!.Columns, Is.EqualTo( 2 ) );
            Assert.That( tableSource.Rows, Is.Zero );
            Assert.That( tableSource.ColumnNames[0], Is.EqualTo( columnName1 ) );
            Assert.That( tableSource.ColumnNames[1], Is.EqualTo( columnName2 ) );
        } );

        var dataTableColumns = tv2.GetDataTable().Columns;
        Assert.Multiple( ( ) =>
        {
            Assert.That( dataTableColumns[ 0 ].DataType, Is.EqualTo( typeof( int ) ) );
            Assert.That( dataTableColumns[ 1 ].DataType, Is.EqualTo( typeof( DateTime ) ) );

            Assert.That( tableSource, Is.Not.SameAs( tv.Table ) );
        } );
    }

    [Test]
    public void CopyPastePosRelative_Simple()
    {
        var d = Get10By10View();

        var lbl = new Label
        {
            Text = "Name:"
        };
        var tb = new TextField
        {
            Width = 10,
            X = Pos.Right(lbl) + 1,
        };

        new AddViewOperation(App, lbl, d, "lbl").Do();
        new AddViewOperation(App, tb, d, "tb").Do();

        var selected = SelectionManager.Instance;
        selected.Clear();
        selected.SetSelection(GetDesign(lbl), GetDesign(tb));

        new CopyOperation(App, SelectionManager.Instance.Selected.ToArray()).Do();
        var cmd = new PasteOperation(App, d);

        Assert.That( cmd.IsImpossible, Is.False );
        OperationManager.Instance.Do(cmd);

        // (Root + 2 original + 2 cloned)
        Assert.That( d.GetAllDesigns().Count(), Is.EqualTo( 5 ) );

        var cloneLabelDesign = selected.Selected.ElementAt(0);
        var cloneTextFieldDesign = selected.Selected.ElementAt(1);

        Assert.That( cloneLabelDesign.View, Is.InstanceOf<Label>( ) );
        Assert.That( cloneTextFieldDesign.View, Is.InstanceOf<TextField>( ) );

        cloneTextFieldDesign.View.X.GetPosType(
            d.GetAllDesigns().ToArray(),
            out var posType, out _, out var relativeTo, out var side, out var offset);

        Assert.That( posType, Is.EqualTo( PosType.Relative ) );
        Assert.That( offset, Is.EqualTo( 1 ) );
        Assert.That( side, Is.EqualTo( Side.Right ) );

        Assert.That( relativeTo, Is.SameAs( cloneLabelDesign ), "Pasted clone should be relative to the also pasted label");
    }

    /// <summary>
    /// Tests copying a TextField that has <see cref="PosType.Relative"/> on another View
    /// but that View is not also being copy/pasted.  In this case we should leave the
    /// Pos how it is (pointing at the original View).
    /// </summary>
    [Test]
    public void CopyPastePosRelative_CopyOnlyDependent()
    {
        var d = Get10By10View();

        var lbl = new Label { Text = "Name:" };
        var tb = new TextField
        {
            Width = 10,
            X = Pos.Right(lbl) + 1,
        };

        new AddViewOperation(App, lbl, d, "lbl").Do();
        new AddViewOperation(App, tb, d, "tb").Do();

        var selected = SelectionManager.Instance;

        // Copy only the TextField and not the View it's Pos points to
        new CopyOperation(App, GetDesign(tb)).Do();

        var cmd = new PasteOperation(App, d);

        Assert.That( cmd.IsImpossible, Is.False );
        OperationManager.Instance.Do(cmd);

        // (Root + 2 original + 1 cloned)
        Assert.That( d.GetAllDesigns().Count(), Is.EqualTo( 4 ) );

        var cloneTextFieldDesign = selected.Selected.ElementAt(0);
        Assert.That( cloneTextFieldDesign.View, Is.InstanceOf<TextField>( ) );

        cloneTextFieldDesign.View.X.GetPosType(
            d.GetAllDesigns().ToArray(),
            out var posType, out _, out var relativeTo, out var side, out var offset);

        Assert.That( posType, Is.EqualTo( PosType.Relative ) );
        Assert.That( offset, Is.EqualTo( 1 ) );
        Assert.That( side, Is.EqualTo( Side.Right ) );

        Assert.That( relativeTo, Is.SameAs( lbl.Data ), "Pasted clone should be relative to the original label");
    }

    [Test]
    public void CopyPasteContainer( [Values] bool alsoSelectSubElements )
    {
        RoundTrip<Window, FrameView>(
            ( d, v ) =>
            {
                Label lbl1 = ViewFactory.Create<Label>( );
                Label lbl2 = ViewFactory.Create<Label>( );
                Assume.That( ( ) => new AddViewOperation(App, lbl1, d, "lbl1" ).Do( ), Throws.Nothing );
                Assume.That( ( ) => new AddViewOperation(App, lbl2, d, "lbl2" ).Do( ), Throws.Nothing );

                View[] actualSubviews = v.GetActualSubviews( ).ToArray( );
                Assume.That( actualSubviews, Has.Length.EqualTo( 2 ) );
                Assume.That( actualSubviews, Has.One.SameAs( lbl1 ) );
                Assume.That( actualSubviews, Has.One.SameAs( lbl2 ) );

                Design[]? toCopy;

                if ( alsoSelectSubElements )
                {
                    Design? lbl1Design = d.View.GetActualSubviews( ).First( ).Data as Design;
                    Assume.That( lbl1Design, Is.Not.Null.And.InstanceOf<Design>( ) );
                    Assume.That( lbl1Design!.FieldName, Is.EqualTo( "lbl1" ) );

                    toCopy = new[] { d, lbl1Design };
                }
                else
                {
                    toCopy = new[] { d };
                }

                CopyOperation copyOperation = new(App, toCopy );
                Assume.That( copyOperation, Is.Not.Null.And.InstanceOf<CopyOperation>( ) );
                Assume.That( copyOperation.SupportsUndo, Is.False );
                Assume.That( copyOperation.IsImpossible, Is.False );
                Assume.That( copyOperation.TimesDone, Is.Zero );

                bool copyOperationSucceeded = false;
                Assert.That( ( ) => copyOperationSucceeded = copyOperation.Do( ), Throws.Nothing );
                Assert.That( copyOperationSucceeded );
                Assert.That( copyOperation.TimesDone, Is.EqualTo( 1 ) );

                var rootDesign = d.GetRootDesign( );

                PasteOperation pasteOperation = new(App, rootDesign );
                Assume.That( pasteOperation, Is.Not.Null.And.InstanceOf<PasteOperation>( ) );
                Assume.That( pasteOperation.SupportsUndo );
                Assume.That( pasteOperation.IsImpossible, Is.False );
                Assume.That( pasteOperation.TimesDone, Is.Zero );

                bool pasteOperationSucceeded = false;
                Assert.That( ( ) => pasteOperationSucceeded = pasteOperation.Do( ), Throws.Nothing );
                Assert.That( pasteOperationSucceeded );
                Assert.That( pasteOperation.TimesDone, Is.EqualTo( 1 ) );

                View[] rootSubviews = rootDesign.View.GetActualSubviews( ).ToArray( );
                Assert.That( rootSubviews.Length, Is.EqualTo( 2 ) );
                Assert.That( rootSubviews, Has.All.InstanceOf<FrameView>( ) );
            }
            , out _
        );
    }

    [Test]
    public void CopyPasteContainer_Empty_View_Into_Root()
    {
        RoundTrip<Window, View>(
            ( d, v ) =>
            {
                Assume.That( d, Is.Not.Null.And.InstanceOf<Design>( ) );
                Assume.That( v, Is.Not.Null.And.InstanceOf<View>( ) );
                Assume.That( v.GetActualSubviews( ), Is.Empty );

                // copy the ScrollView
                CopyOperation copyOperation = new(App, d );
                Assume.That( copyOperation, Is.Not.Null.And.InstanceOf<CopyOperation>( ) );
                Assume.That( copyOperation.SupportsUndo, Is.False );
                Assume.That( copyOperation.IsImpossible, Is.False );
                Assume.That( copyOperation.TimesDone, Is.Zero );

                bool copyOperationSucceeded = false;
                Assert.That( ( ) => copyOperationSucceeded = copyOperation.Do( ), Throws.Nothing );
                Assert.That( copyOperationSucceeded );
                Assert.That( copyOperation.TimesDone, Is.EqualTo( 1 ) );

                var rootDesign = d.GetRootDesign( );

                // Paste into the root
                PasteOperation pasteOperation = new(App, rootDesign );
                Assume.That( pasteOperation, Is.Not.Null.And.InstanceOf<PasteOperation>( ) );
                Assume.That( pasteOperation.SupportsUndo );
                Assume.That( pasteOperation.IsImpossible, Is.False );
                Assume.That( pasteOperation.TimesDone, Is.Zero );

                bool pasteOperationSucceeded = false;
                Assert.That( ( ) => pasteOperationSucceeded = pasteOperation.Do( ), Throws.Nothing );
                Assert.That( pasteOperationSucceeded );
                Assert.That( pasteOperation.TimesDone, Is.EqualTo( 1 ) );

                var rootSubviews = rootDesign.View.GetActualSubviews( );
                Assert.That( rootSubviews, Has.Count.EqualTo( 2 ) );
                Assert.That( rootSubviews, Has.All.InstanceOf<View>( ) );
            }
            , out _
        );
    }

    [Test]
    public void CopyPasteContainer_EmptyView_Into_Itself( )
    {
        RoundTrip<Window, View>(
            ( d, v ) =>
            {
                Assume.That( d, Is.Not.Null.And.InstanceOf<Design>( ) );
                Assume.That( v, Is.Not.Null.And.InstanceOf<View>( ) );
                Assume.That( v.GetActualSubviews( ), Is.Empty );

                CopyOperation copyOperation = new(App, d );
                Assume.That( copyOperation, Is.Not.Null.And.InstanceOf<CopyOperation>( ) );
                Assume.That( copyOperation.SupportsUndo, Is.False );
                Assume.That( copyOperation.IsImpossible, Is.False );
                Assume.That( copyOperation.TimesDone, Is.Zero );

                bool copyOperationSucceeded = false;
                Assert.That( ( ) => copyOperationSucceeded = copyOperation.Do( ), Throws.Nothing );
                Assert.That( copyOperationSucceeded );
                Assert.That( copyOperation.TimesDone, Is.EqualTo( 1 ) );

                var rootDesign = d.GetRootDesign( );

                // Paste into itself
                PasteOperation pasteOperation = new(App, d );
                Assume.That( pasteOperation, Is.Not.Null.And.InstanceOf<PasteOperation>( ) );
                Assume.That( pasteOperation.SupportsUndo );
                Assume.That( pasteOperation.IsImpossible, Is.False );
                Assume.That( pasteOperation.TimesDone, Is.Zero );

                bool pasteOperationSucceeded = false;
                Assert.That( ( ) => pasteOperationSucceeded = pasteOperation.Do( ), Throws.Nothing );
                Assert.That( pasteOperationSucceeded );
                Assert.That( pasteOperation.TimesDone, Is.EqualTo( 1 ) );

                var rootSubviews = rootDesign.View.GetActualSubviews( );
                Assert.That( rootSubviews, Has.Count.EqualTo( 2 ) );
                Assert.That( rootSubviews, Has.All.InstanceOf<View>( ) );
            }
            , out _
        );
    }

}