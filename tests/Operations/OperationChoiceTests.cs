using TerminalGuiDesigner.Operations.TableViewOperations;

namespace UnitTests.Operations;

internal class OperationChoiceTests : Tests
{
    [Test]
    public void EmptySelectionWithoutTargetOffersNoCommands()
    {
        var factory = new OperationFactory(App, (_, value) => value);
        var commands = factory.CreateOperations([], null, null, out var name);
        Assert.That(name, Is.Empty);
        Assert.That(commands, Is.Empty);
    }

    [Test]
    public void RightClickOutsideSelectionTargetsTheClickedTable()
    {
        var root = Get10By10View();
        using var view = root.View;
        var table = ViewFactory.Create<TableView>();
        new AddViewOperation(App, table, root, "orders").Do();
        var target = (Design)table.Data!;
        var factory = new OperationFactory(App, (_, value) => value);
        var commands = factory.CreateOperations([root], null, target, out var name).ToArray();

        Assert.That(name, Is.EqualTo("orders"));
        Assert.That(commands.OfType<AddColumnOperation>().Count(), Is.EqualTo(1));
        Assert.That(commands.OfType<SetPropertyOperation>(), Is.Not.Empty);
        foreach (var edit in commands.OfType<SetPropertyOperation>())
        {
            Assert.That(edit.Designs, Is.EqualTo(new[] { target }));
        }
    }

    [TestCase("two", null)]
    [TestCase("one", "one")]
    public void BulkEditPromptsOnceAndRestoresEachOriginalValue(string second, string? consensus)
    {
        var root = Get10By10View();
        using var view = root.View;
        var label = new Label { Text = "one" };
        var field = new TextField { Text = second };
        new AddViewOperation(App, label, root, "label").Do();
        new AddViewOperation(App, field, root, "field").Do();
        var designs = new[] { (Design)label.Data!, (Design)field.Data! };
        var prompts = new List<object?>();
        var factory = new OperationFactory(App, (_, current) =>
        {
            prompts.Add(current);
            return "both";
        });
        var edits = factory.CreateOperations(designs, null, designs[0], out var name)
            .OfType<SetPropertyOperation>().ToArray();
        Assert.That(name, Is.EqualTo("2 Items"));
        Assert.That(edits.Select(e => e.ToString()), Does.Not.Contain(nameof(TextField.Secret)));
        var edit = edits.Single(e => e.ToString() == nameof(View.Text));
        Assert.That(edit.Designs, Is.EquivalentTo(designs));
        Assert.That(edit.Do(), Is.True);
        Assert.That(label.Text, Is.EqualTo("both"));
        Assert.That(field.Text, Is.EqualTo("both"));
        edit.Undo();
        Assert.That(label.Text, Is.EqualTo("one"));
        Assert.That(field.Text, Is.EqualTo(second));
        edit.Redo();
        Assert.That(label.Text, Is.EqualTo("both"));
        Assert.That(field.Text, Is.EqualTo("both"));
        Assert.That(prompts, Is.EqualTo(new[] { consensus }));
    }

    [Test]
    public void CancelledPropertyEditDoesNotChangeTheView()
    {
        var design = Get10By10View();
        using var view = design.View;
        var before = view.Width;
        var command = new SetPropertyOperation(App, [design], nameof(View.Width),
            (_, _) => throw new OperationCanceledException());
        Assert.That(command.Do(), Is.False);
        Assert.That(view.Width, Is.EqualTo(before));
        Assert.Throws<ArgumentException>(() => new SetPropertyOperation(App, [design], "Unknown", (_, v) => v));
    }
}
