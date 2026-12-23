using Terminal.Gui.ViewBase;

namespace UnitTests;

[TestFixture]
[TestOf( typeof( Design ) )]
[Category( "Core" )]
[Category( "UI" )]
internal class DesignTests : Tests
{
    [Test]
    public void ClickingProgressBarPreservesStyle()
    {
        static void Click(ProgressBar bar)
        {
            bar.CanFocus = true;
            var click = new Mouse { Flags = MouseFlags.LeftButtonClicked };
            bar.NewMouseEvent(click);
            Assert.That(click.Handled, Is.True);
        }

        var restored = RoundTrip<Window, ProgressBar>((_, bar) =>
        {
            Assert.That(bar.ProgressBarStyle, Is.EqualTo(ProgressBarStyle.Blocks));
            Assert.That(bar.ProgressBarFormat, Is.EqualTo(ProgressBarFormat.Simple));
            Assert.That(bar.SegmentCharacter, Is.EqualTo(new System.Text.Rune('▌')));

            bar.ProgressBarStyle = ProgressBarStyle.Continuous;
            Click(bar);
            Assert.That(bar.ProgressBarStyle, Is.EqualTo(ProgressBarStyle.Continuous));
        }, out _);

        Click(restored);
        Assert.That(restored.ProgressBarStyle, Is.EqualTo(ProgressBarStyle.Continuous));
    }

    [Test]
    [Category( "Terminal.Gui Compatibility" )]
    [TestCaseSource( nameof( CanDesignExpectedProperties_Cases ) )]
    [TestOf( typeof( Property ) )]
    public void CanDesignExpectedProperty<T>( T viewToTest, string propertyName, Type propertyType )
        where T : View
    {
        var file = new FileInfo( $"FakeFileFor_CanDesignExpectedProperties_{typeof( T ).Name}.cs" );
        var viewToCode = new ViewToCode(App);
        var designOut = viewToCode.GenerateNewView( file, "YourNamespace", typeof( Window ) );

        var op = new AddViewOperation(App, viewToTest, designOut, "myLabel" );
        op.Do( );

        Assume.That( designOut, Is.Not.Null.And.InstanceOf<Design>( ) );
        Assume.That( designOut.View, Is.Not.Null.And.InstanceOf<Window>( ) );

        // the Hello world label
        var viewDesigner = designOut.GetAllDesigns( ).SingleOrDefault( d => d.View is T );
        Assert.That( viewDesigner, Is.Not.Null.And.InstanceOf<Design>( ) );
        Assert.That( viewDesigner!.View, Is.Not.Null.And.InstanceOf<T>( ) );

        var propertyBeingChanged = viewDesigner.GetDesignableProperties( ).SingleOrDefault( p => p.PropertyInfo.Name.Equals( propertyName ) );
        Assert.That( propertyBeingChanged, Is.Not.Null.And.InstanceOf<Property>( ) );
        Assert.That( propertyBeingChanged!.PropertyInfo.Name, Is.EqualTo( propertyName ) );
        Assert.That( propertyBeingChanged.PropertyInfo.PropertyType, Is.EqualTo( propertyType ) );
    }

    private static IEnumerable<TestCaseData> CanDesignExpectedProperties_Cases( )
    {
        foreach ( TestCaseData d in LabelTests.ExpectedDesignableProperties_Cases )
        {
            yield return d;
        }
        
        yield return new( ViewFactory.Create<TextField>( null, 1, "Hello World" ), "X", typeof( Pos ) );
        yield return new( ViewFactory.Create<TextField>( null, 1, "Hello World" ), "Y", typeof( Pos ) );
    }

}