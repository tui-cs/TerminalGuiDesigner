using Terminal.Gui.ViewBase;

namespace UnitTests.Operations;

[TestFixture]
[TestOf(typeof(AddViewOperation))]
internal class AddViewOperationTests : Tests
{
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
        typeof(TextField),

        // Has popover
        typeof(TextView)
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
