namespace UnitTests;

internal class EditorViewTests : Tests
{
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
