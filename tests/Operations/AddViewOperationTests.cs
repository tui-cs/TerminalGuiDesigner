using Terminal.Gui.ViewBase;
using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.Operations;

[TestFixture]
[TestOf(typeof(AddViewOperation))]
internal class AddViewOperationTests : Tests
{
    [TestCase(false)]
    [TestCase(true)]
    public void InteractiveAddWarnsOnceForEditorAcrossContainers(bool alreadyHasEditor)
    {
        var root = Get10By10View();
        using var rootView = root.View;
        var warnings = new List<string>();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var timer = App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
        {
            if (DateTime.UtcNow >= deadline)
            {
                App.RequestStop();
                return true;
            }

            if (App.TopRunnableView is ChoicesDialog)
            {
                App.LayoutAndDraw();
                var cells = App.Driver!.Contents!;
                warnings.Add(string.Concat(cells.Cast<Terminal.Gui.Drawing.Cell>().Select(cell => cell.Grapheme)));
                App.Keyboard.RaiseKeyDownEvent(Key.Enter);
            }
            else if (App.TopRunnableView is Window picker)
            {
                var list = picker.SubViews.OfType<ListView>().Single();
                list.SelectedItem = list.Source!.ToList().Cast<object>().ToList().FindIndex(item => item.ToString() == "Editor");
                list.NewMouseEvent(new Mouse { Flags = MouseFlags.LeftButtonDoubleClicked });
            }

            return true;
        });

        try
        {
            var container = ViewFactory.Create<FrameView>();
            new AddViewOperation(App, container, root, "frame").Do();
            if (alreadyHasEditor)
            {
                var existing = ViewFactory.Create<Terminal.Gui.Editor.Editor>();
                new AddViewOperation(App, existing, root, "existing").Do();
            }

            var first = new AddViewOperation(App, (Design)container.Data!);
            Assert.That(first.Do(), Is.True);
            int expectedWarnings = alreadyHasEditor ? 0 : 1;
            Assert.That(warnings, Has.Count.EqualTo(expectedWarnings));
            if (!alreadyHasEditor)
            {
                var version = typeof(Terminal.Gui.Editor.Editor).Assembly.GetName().Version!.ToString(3);
                Assert.That(warnings[0], Does.Contain("<PackageReference Include=\"Terminal.Gui.Editor\""));
                Assert.That(warnings[0], Does.Contain($"Version=\"{version}\" />"));
            }

            first.Undo();
            Assert.That(new AddViewOperation(App, root).Do(), Is.True);
            Assert.That(warnings, Has.Count.EqualTo(expectedWarnings));
            Assert.That(rootView.SubViews.OfType<Terminal.Gui.Editor.Editor>().Count(), Is.EqualTo(alreadyHasEditor ? 2 : 1));
        }
        finally
        {
            App.RemoveTimeout(timer);
        }
    }

    private static Type[] SupportedViewTypes { get; } = ViewFactory.SupportedViewTypes // Add MenuBar last so order is preserved in Assert check.
                                                                   .OrderBy( t => t == typeof( MenuBar ) ? int.MaxValue : 0 )
                                                                   .Select(PickFirstTTypeForGenerics)
                                                                   .ToArray( );
    /// <summary>
    /// Views which add a sibling 'popover' view to parent when added
    /// </summary>
    public static HashSet<Type> PopoverTypes = new HashSet<Type>
    {
        typeof(DropDownList),
        typeof(TextField)
    };

    [Test( Description = "Tests AddViewOperation against all SupportedViewTypes" )]
    public void Do_AddsExpectedSubview( [ValueSource( nameof( SupportedViewTypes ) )] Type candidateType )
    {
        var d = Get10By10View();

        var instance = ViewFactory.Create( candidateType );
        const string instanceFieldName = "blah";
        var op = new AddViewOperation(App, instance, d, instanceFieldName );
        Assert.That( op.Do, Throws.Nothing );

        IList<View> SubViews = d.View.SubViews.ToList();

        var hasInvisPopupViewToo = PopoverTypes.Contains(candidateType);

        Assert.That( SubViews, Has.Count.EqualTo( hasInvisPopupViewToo? 2:1) );

        var theOnlySubView = SubViews[ 0 ];
        Assert.That( theOnlySubView, Is.SameAs( instance ) );
        Assert.That( ( (Design)theOnlySubView.Data ).FieldName, Is.EqualTo( instanceFieldName ) );
    }

    [Test]
    [TestCase( 1, "justOne" )]
    [TestCase( 10, "multiple" )]
    public void Do_SubviewNamesProperlyDeDuplicated( int numberOfViews, string baseName )
    {
        var d = Get10By10View();

        for ( int operationNumber = 1; operationNumber <= numberOfViews; operationNumber++ )
        {
            // Doesn't matter which type we use, here, because this isn't a type test
            // Just needs to be a valid type, which is tested in Do_AddsExpectedSubview
            var instance = ViewFactory.Create<TextField>( );

            var op = new AddViewOperation(App, instance, d, baseName );
            Assert.That( op.Do, Throws.Nothing );

            IList<View> SubViews = d.View.SubViews.ToList();

            var hasInvisPopupViewToo = PopoverTypes.Contains(instance.GetType());

            Assert.That( SubViews, Has.Count.EqualTo( operationNumber * (hasInvisPopupViewToo?2:1)) );

            var lastSubview = SubViews[SubViews.Count - (hasInvisPopupViewToo?2:1)];

            Assert.That( lastSubview, Is.SameAs( instance ) );

            string expectedFieldName = operationNumber == 1 ? baseName : $"{baseName}{operationNumber}";
            Assert.That( ( (Design)lastSubview.Data ).FieldName,
                         Is.EqualTo( expectedFieldName ) );
        }
    }

    [Test]
    public void TestAddView_RoundTrip( [ValueSource( nameof( SupportedViewTypes ) )] Type type )
    {
        using var windowIn = RoundTrip<Runnable, Window>(( d, v ) =>
        {
            var instance = ViewFactory.Create( type );
            var op = new AddViewOperation(App, instance, d, "blah" );
            op.Do( );
        }, out _ );

        IList<View> roundTripViews = windowIn.GetActualSubviews( ).ToList();

        Assert.That( roundTripViews, Has.Count.EqualTo( 1 ) );
        Assert.That( roundTripViews[ 0 ], Is.InstanceOf( type ) );
    }

    [Test]
    public void UnDo_RemovesExpectedViews()
    {
        var d = Get10By10View();

        var snapshots = new Stack<View[]>();
        Assert.That( d.View.SubViews, Is.Empty );

        foreach (var type in SupportedViewTypes)
        {
            var before = d.View.SubViews.ToArray();
            snapshots.Push( before );
            var instance = ViewFactory.Create(type);
            var op = new AddViewOperation(App, instance, d, "blah");
            OperationManager.Instance.Do( op );

            Assert.That( d.View.SubViews.Any( view => ReferenceEquals( view, instance ) ),
                         Is.True, $"Expected adding {type.Name} to attach the control" );
            Assert.That( d.View.SubViews,
                         Has.Count.EqualTo( before.Length + (PopoverTypes.Contains(type) ? 2 : 1) ),
                         $"Unexpected child count after adding {type.Name}" );
        }

        while (snapshots.TryPop(out var before))
        {
            OperationManager.Instance.Undo();
            Assert.That( d.View.SubViews.SequenceEqual( before, ReferenceEqualityComparer.Instance ),
                         Is.True, $"Expected Undo to restore the previous {before.Length} child views" );
        }

        Assert.That( d.View.SubViews, Is.Empty );
    }
}
