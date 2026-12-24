namespace UnitTests;

[TestFixture]
[TestOf( typeof( OperationManager ) )]
[TestOf( typeof( CodeToView ) )]
[TestOf( typeof( ViewToCode ) )]
[Category( "Code Generation" )]
internal class OptionSelectorTests : Tests
{
    [Test]
    public void RoundTrip_PreserveOptionSelectors( )
    {
        var rgIn = RoundTrip<Window, OptionSelector>( static ( _, _ ) => { }, out _ );

        Assert.That( rgIn.Labels, Has.Length.EqualTo( 2 ) );

        Assert.Multiple( ( ) =>
        {
            Assert.That( rgIn.Labels![ 0 ], Is.EqualTo( "Option 1" ) );
            Assert.That( rgIn.Labels[ 1 ], Is.EqualTo( "Option 2" ) );
        } );
    }

    [Test]
    public void RoundTrip_PreserveOptionSelectors_Custom( )
    {
        var rgIn = RoundTrip<Window, OptionSelector>( static ( _, r ) => { r.Labels = ["Fish", "Cat", "Balloon"]; }, out _ );

        Assert.That( rgIn.Labels, Has.Length.EqualTo( 3 ) );

        Assert.Multiple( ( ) =>
        {
            Assert.That( rgIn.Labels![ 0 ], Is.EqualTo( "Fish" ) );
            Assert.That( rgIn.Labels[ 1 ], Is.EqualTo( "Cat" ) );
            Assert.That( rgIn.Labels[ 2 ], Is.EqualTo( "Balloon" ) );
        } );
    }

    [Test]
    public void RoundTrip_PreserveOptionSelectors_Empty( )
    {
        var rgIn = RoundTrip<Window, OptionSelector>( static ( _, r ) => { r.Labels = []; }, out _ );

        Assert.That( rgIn.Labels, Is.Empty );
    }
}
