using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.UI;

[NonParallelizable]
internal class OptionSelectorEditorTests : Tests
{
    private static void Click(View dialog, string name) =>
        dialog.SubViews.OfType<Button>().Single(b => b.Text == name).InvokeCommand(Command.Accept);

    private void OnOpen<T>(Action<T> interact) where T : View
    {
        App.AddTimeout(TimeSpan.FromSeconds(5), () =>
        {
            App.RequestStop();
            Assert.Fail($"{typeof(T).Name} did not close.");
            return false;
        });
        App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
        {
            interact((T)App.TopRunnableView!);
            return false;
        });
    }

    private bool Edit(OptionSelector selector, Action<ArrayEditor> interact)
    {
        var design = new Design(App, new SourceCodeFile("Options.cs"), "options", selector);
        var property = design.GetDesignableProperties().Single(p => p.GetHumanReadableName() == "Options");
        Assert.That(design.GetDesignableProperty(nameof(OptionSelector.Labels)), Is.Null);
        Assert.That(design.GetDesignableProperty(nameof(OptionSelector.Values)), Is.Null);
        OnOpen(interact);
        return EditDialog.SetPropertyToNewValue(App, design, property, property.GetValue());
    }

    private static ListView Rows(ArrayEditor editor) =>
        editor.SubViews.OfType<FrameView>().Single().SubViews.OfType<ListView>().Single();

    [Test]
    public void AddAndEditCommitBothListsAsOneUndoStep()
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        selector.Labels = ["Credit"];
        bool saved = Edit(selector, editor =>
        {
            Rows(editor).SelectedItem = 0;
            OnOpen<SelectorOptionEditor>(item =>
            {
                var fields = item.SubViews.OfType<TextField>().ToArray();
                Assert.That(fields[0].Text, Is.EqualTo("Credit"));
                Assert.That(fields[1].Text, Is.Empty);
                fields[1].Text = "3";
                Click(item, "Ok");
            });
            Click(editor, "Edit");

            OnOpen<SelectorOptionEditor>(item =>
            {
                var fields = item.SubViews.OfType<TextField>().ToArray();
                fields[0].Text = "Debit";
                fields[1].Text = "invalid";
                Click(item, "Ok");
                Assert.That(item.Cancelled, Is.True);
                Assert.That(fields[1].HasFocus, Is.True);
                fields[1].Text = "-4";
                Click(item, "Ok");
            });
            Click(editor, "Add");
            Assert.That(selector.Labels, Is.EqualTo(new[] { "Credit" }));
            Click(editor, "Ok");
        });

        Assert.That(saved, Is.True);
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Credit", "Debit" }));
        Assert.That(selector.Values, Is.EqualTo(new[] { 3, -4 }));
        Assert.That(OperationManager.Instance.UndoStackSize, Is.EqualTo(1));
        OperationManager.Instance.Undo();
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Credit" }));
        Assert.That(selector.Values, Is.EqualTo(new[] { 0 }));
        OperationManager.Instance.Redo();
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Credit", "Debit" }));
        Assert.That(selector.Values, Is.EqualTo(new[] { 3, -4 }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ReorderAndDeleteKeepValuesWithLabels(bool save)
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        selector.Labels = ["Credit", "Debit", "Other"];
        selector.Values = [3, -4, 10];
        bool saved = Edit(selector, editor =>
        {
            var rows = Rows(editor);
            rows.SelectedItem = 1;
            Click(editor, "Move Up");
            rows.SelectedItem = 2;
            Click(editor, "Delete");
            Click(editor, save ? "Ok" : "Cancel");
        });

        Assert.That(saved, Is.EqualTo(save));
        Assert.That(selector.Labels, Is.EqualTo(save ? new[] { "Debit", "Credit" } : new[] { "Credit", "Debit", "Other" }));
        Assert.That(selector.Values, Is.EqualTo(save ? new[] { -4, 3 } : new[] { 3, -4, 10 }));
        Assert.That(OperationManager.Instance.UndoStackSize, Is.EqualTo(save ? 1 : 0));
    }

    [Test]
    public void CancellingAnEditKeepsTheOriginalPairWhenTheListIsAccepted()
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        selector.Labels = ["Credit", "Debit"];
        selector.Values = new[] { 3, -4 };
        bool saved = Edit(selector, editor =>
        {
            Rows(editor).SelectedItem = 1;
            OnOpen<SelectorOptionEditor>(item =>
            {
                var fields = item.SubViews.OfType<TextField>().ToArray();
                Assert.That(fields[0].Text, Is.EqualTo("Debit"));
                Assert.That(fields[1].Text, Is.EqualTo("-4"));
                fields[0].Text = "Changed";
                fields[1].Text = "99";
                Click(item, "Cancel");
            });
            Click(editor, "Edit");
            Click(editor, "Ok");
        });

        Assert.That(saved, Is.True);
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Credit", "Debit" }));
        Assert.That(selector.Values, Is.EqualTo(new[] { 3, -4 }));
    }

    [Test]
    public void DeletingTheLastOptionClearsBothLists()
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        selector.Labels = ["Debit"];
        selector.Values = [-4];
        bool saved = Edit(selector, editor =>
        {
            Rows(editor).SelectedItem = 0;
            Click(editor, "Delete");
            Click(editor, "Ok");
        });

        Assert.That(saved, Is.True);
        Assert.That(selector.Labels, Is.Empty);
        Assert.That(selector.Values, Is.Empty);
        OperationManager.Instance.Undo();
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Debit" }));
        Assert.That(selector.Values, Is.EqualTo(new[] { -4 }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ReopeningOptionsDistinguishesExplicitIndicesFromAutomaticValues(bool automatic)
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        Assert.That(Edit(selector, editor =>
        {
            for (int i = 0; i < 2; i++)
            {
                Rows(editor).SelectedItem = i;
                OnOpen<SelectorOptionEditor>(item =>
                {
                    var fields = item.SubViews.OfType<TextField>().ToArray();
                    fields[0].Text = i == 0 ? "Credit" : "Debit";
                    fields[1].Text = automatic ? string.Empty : i.ToString();
                    Click(item, "Ok");
                });
                Click(editor, "Edit");
            }

            Click(editor, "Ok");
        }), Is.True);

        MoveDebitUp(selector);
        var expected = automatic ? new[] { 0, 1 } : new[] { 1, 0 };
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Debit", "Credit" }));
        Assert.That(selector.Values, Is.EqualTo(expected));
        OperationManager.Instance.Undo();
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Credit", "Debit" }));
        Assert.That(selector.Values, Is.EqualTo(new[] { 0, 1 }));
        OperationManager.Instance.Redo();
        Assert.That(selector.Values, Is.EqualTo(expected));
    }

    [Test]
    public void ExplicitIndicesRemainPairedAfterCodeGeneration()
    {
        using var selector = RoundTrip<Window, OptionSelector>(static (_, view) =>
        {
            view.Labels = ["Credit", "Debit"];
            view.Values = new[] { 0, 1 };
        }, out var original);
        using var source = original;
        MoveDebitUp(selector);
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Debit", "Credit" }));
        Assert.That(selector.Values, Is.EqualTo(new[] { 1, 0 }));
    }

    private void MoveDebitUp(OptionSelector selector)
    {
        Assert.That(Edit(selector, editor =>
        {
            Rows(editor).SelectedItem = 1;
            Click(editor, "Move Up");
            Click(editor, "Ok");
        }), Is.True);
    }

    [Test]
    public void AutomaticValuesFollowPositionsAfterMove()
    {
        using var selector = ViewFactory.Create<OptionSelector>();
        bool saved = Edit(selector, editor =>
        {
            Rows(editor).SelectedItem = 0;
            Click(editor, "Move Down");
            Click(editor, "Ok");
        });

        Assert.That(saved, Is.True);
        Assert.That(selector.Labels, Is.EqualTo(new[] { "Option 2", "Option 1" }));
        selector.Labels = ["One", "Two", "Three"];
        Assert.That(selector.Values, Is.EqualTo(new[] { 0, 1, 2 }));
    }
}
