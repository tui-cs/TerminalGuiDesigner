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
    public void OptionValuesCanBeEditedUndoneAndRedone()
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        var design = new Design(App, new SourceCodeFile("Options.cs"), "options", selector);
        var property = design.GetDesignableProperty(nameof(OptionSelector.Values))!;
        Assert.That(property.GetValue(), Is.EqualTo(new[] { 0, 1 }));

        Edit("3\n-4");
        Assert.That(EditDialog.SetPropertyToNewValue(App, design, property, property.GetValue()), Is.True);
        Assert.That(selector.Values, Is.EqualTo(new[] { 3, -4 }));
        OperationManager.Instance.Undo();
        Assert.That(selector.Values, Is.EqualTo(new[] { 0, 1 }));
        OperationManager.Instance.Redo();
        Assert.That(selector.Values, Is.EqualTo(new[] { 3, -4 }));
    }

    [Test]
    public void ClearingCustomValuesRestoresAutomaticNumbering()
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        selector.Values = new[] { 3, -4 };
        var design = new Design(App, new SourceCodeFile("Options.cs"), "options", selector);
        var property = design.GetDesignableProperty(nameof(OptionSelector.Values))!;
        Edit(string.Empty);
        Assert.That(EditDialog.SetPropertyToNewValue(App, design, property, property.GetValue()), Is.True);
        selector.Labels = ["One", "Two", "Three"];
        Assert.That(selector.Values, Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [TestCase(nameof(OptionSelector.Values))]
    [TestCase(nameof(OptionSelector.Labels))]
    public void MismatchedOptionCountsLeaveSelectorUnchanged(string name)
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        selector.Values = new[] { 3, -4 };
        var design = new Design(App, new SourceCodeFile("Options.cs"), "options", selector);
        var property = design.GetDesignableProperty(name)!;
        Edit("5");
        App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
        {
            if (App.TopRunnableView?.Title != "Option count mismatch")
                return true;

            App.Keyboard.RaiseKeyDownEvent(Key.Enter);
            return false;
        });

        Assert.That(EditDialog.SetPropertyToNewValue(App, design, property, property.GetValue()), Is.False);
        Assert.That(selector.Values, Is.EqualTo(new[] { 3, -4 }));
        Assert.That(selector.Labels, Has.Count.EqualTo(2));
        Assert.That(OperationManager.Instance.UndoStackSize, Is.Zero);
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
