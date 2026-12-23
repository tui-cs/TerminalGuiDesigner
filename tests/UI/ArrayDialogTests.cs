using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.UI;

[NonParallelizable]
internal class ArrayDialogTests : Tests
{
    private void Edit(string text, string button = "Ok")
    {
        App.AddTimeout(TimeSpan.FromSeconds(5), () =>
        {
            App.RequestStop();
            Assert.Fail("Array dialog did not close.");
            return false;
        });
        App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
        {
            var window = (Window)App.TopRunnableView!;
            window.SubViews.OfType<Terminal.Gui.Editor.Editor>().Single().Text = text;
            window.SubViews.OfType<Button>().Single(b => b.Text == button).InvokeCommand(Command.Accept);
            return false;
        });
    }

    [Test]
    public void IntegerLinesReplaceOriginalValues()
    {
        var original = new[] { 1, 2 };
        Edit("3\r\n-4");
        Assert.That(Modals.GetArray(App, "Items", "Values", typeof(int), original, out var result), Is.True);
        Assert.That(result, Is.TypeOf<int[]>().And.EqualTo(new[] { 3, -4 }));
        Assert.That(original, Is.EqualTo(new[] { 1, 2 }));
    }

    [TestCase("3\ninvalid")]
    [TestCase("3\n2147483648")]
    [TestCase("3\n\n4")]
    public void InvalidIntegerReturnsNoPartialArray(string text)
    {
        var original = new[] { 1, 2 };
        Edit(text);
        Assert.That(Modals.GetArray(App, "Items", "Values", typeof(int), original, out var result), Is.False);
        Assert.That(result, Is.Null);
        Assert.That(original, Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void ClearingReturnsEmptyIntegerArray()
    {
        Edit(string.Empty);
        Assert.That(Modals.GetArray(App, "Items", "Values", typeof(int), new[] { 1 }, out var result), Is.True);
        Assert.That(result, Is.TypeOf<int[]>().And.Empty);
    }

    [Test]
    public void CancelDiscardsEdits()
    {
        Edit("3", "Cancel");
        Assert.That(Modals.GetArray(App, "Items", "Values", typeof(int), new[] { 1 }, out var result), Is.False);
        Assert.That(result, Is.Null);
    }

    [Test]
    public void StringListPreservesSpacesAndEmptyLines()
    {
        Edit(" 3 \n\n-4");
        Assert.That(Modals.TryGetArray<string>(App, "Items", "Values", null, out var result), Is.True);
        Assert.That(result, Is.EqualTo(new[] { " 3 ", "", "-4" }));
    }
}
