using System.Reflection;
using System.Text;
using TerminalGuiDesigner.UI.Windows;
using TextEditor = Terminal.Gui.Editor.Editor;

namespace UnitTests.UI;

[NonParallelizable]
internal class EditingDialogTests : Tests
{
    // Interact with each modal on its own event loop, including nested element editors.
    private void OnOpen<T>(Action<T> interact) where T : View
    {
        App.AddTimeout(TimeSpan.FromSeconds(10), () =>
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

    private static void Click(View window, string name) =>
        window.SubViews.Concat(window.SubViews.SelectMany(v => v.SubViews))
            .OfType<Button>().Single(b => b.Text.Trim() == name).InvokeCommand(Command.Accept);

    [Test]
    public void ErrorDetailsToggleWithoutLosingNestedMessages()
    {
        var cause = Assert.Throws<InvalidOperationException>(() => throw new InvalidOperationException("Bad input"));
        var error = new Exception("Cannot read data", cause);
        OnOpen<Dialog>(dialog =>
        {
            var text = dialog.SubViews.OfType<TextEditor>().Single();
            Assert.That(text.ReadOnly, Is.True);
            string summary = text.Text;
            Assert.That(summary, Does.Contain("Opening file").And.Contain("Cannot read data").And.Contain("Bad input"));
            Assert.That(summary, Does.Not.Contain(nameof(EditingDialogTests)));
            dialog.Buttons!.Single(b => b.Text == "Stack").InvokeCommand(Command.Accept);
            Assert.That(text.Text, Does.Contain(nameof(EditingDialogTests)));
            dialog.Buttons!.Single(b => b.Text == "Stack").InvokeCommand(Command.Accept);
            Assert.That(text.Text, Is.EqualTo(summary));
            dialog.Buttons!.Single(b => b.Text == "Ok").InvokeCommand(Command.Accept);
        });

        ExceptionViewer.ShowException(App, "Opening file", error);
    }

    [Test]
    public void LoaderErrorsIncludeNestedCausesAndSkipMissingEntries()
    {
        var error = new ReflectionTypeLoadException([], [
            new Exception("Missing type", new Exception("Missing dependency")), null, new Exception("Bad assembly")]);
        var message = ExceptionHelper.ExceptionToListOfInnerMessages(error);
        Assert.That(message, Does.Contain("Missing type").And.Contain("Missing dependency").And.Contain("Bad assembly"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void RangeOptionEditsStayLocalUntilConfirmed(bool save)
    {
        var root = Get10By10View();
        var original = new List<LinearRangeOption<int>>
        {
            new("One", new Rune('1'), 1),
            new("Two", new Rune('2'), 2)
        };
        OnOpen<ArrayEditor>(editor =>
        {
            var rows = editor.SubViews.OfType<FrameView>().Single().SubViews.OfType<ListView>().Single();
            rows.SelectedItem = 1;
            Click(editor, "Move Up");
            Assert.That(rows.SelectedItem, Is.Zero);
            OnOpen<SliderOptionEditor>(item =>
            {
                var fields = item.SubViews.OfType<TextField>().ToDictionary(f => (string)f.Data!);
                Assert.That(fields["tfLegend"].Text, Is.EqualTo("Two"));
                fields["tfLegend"].Text = "Debit";
                fields["tfLegendAbbr"].Text = "D";
                fields["tfData"].Text = "-4";
                Click(item, "Ok");
            });
            Click(editor, "Edit");
            Click(editor, "Move Down");
            Assert.That(rows.SelectedItem, Is.EqualTo(1));
            rows.SelectedItem = 0;
            Click(editor, "Delete");
            Click(editor, save ? "Ok" : "Cancel");
        });

        bool accepted = ValueFactory.GetNewValue(App, "Options", root, original.GetType(), original, out var result, false);
        Assert.That(accepted, Is.EqualTo(save));
        Assert.That(original.Select(o => o.Legend), Is.EqualTo(new[] { "One", "Two" }));
        if (save)
        {
            var option = ((List<LinearRangeOption<int>>)result!).Single();
            Assert.That(option.Legend, Is.EqualTo("Debit"));
            Assert.That(option.LegendAbbr, Is.EqualTo(new Rune('D')));
            Assert.That(option.Data, Is.EqualTo(-4));
        }
        else
            Assert.That(result, Is.Null);
    }

    [Test]
    public void AddingRangeOptionKeepsStringDataIncludingLeadingZeros()
    {
        var root = Get10By10View();
        var options = new List<LinearRangeOption<string>>();
        OnOpen<ArrayEditor>(editor =>
        {
            OnOpen<SliderOptionEditor>(item =>
            {
                var fields = item.SubViews.OfType<TextField>().ToDictionary(f => (string)f.Data!);
                fields["tfLegend"].Text = "Code";
                fields["tfData"].Text = "007";
                Click(item, "Ok");
            });
            Click(editor, "Add");
            Click(editor, "Ok");
        });

        Assert.That(ValueFactory.GetNewValue(App, "Options", root, options.GetType(), options, out var result, false), Is.True);
        var added = ((List<LinearRangeOption<string>>)result!).Single();
        Assert.That(added.Legend, Is.EqualTo("Code"));
        Assert.That(added.Data, Is.EqualTo("007"));
        Assert.That(options, Is.Empty);
    }

    [Test]
    public void EditingListSourcePreservesBlankRowsAndOriginalItems()
    {
        var root = Get10By10View();
        var source = new[] { "one", "two" }.ToListDataSource();
        OnOpen<Window>(dialog =>
        {
            var text = dialog.SubViews.OfType<TextEditor>().Single();
            Assert.That(text.Text.ReplaceLineEndings("\n"), Is.EqualTo("one\ntwo"));
            text.Text = "first\n\nthird";
            Click(dialog, "Ok");
        });

        Assert.That(ValueFactory.GetNewValue(App, "Source", root, typeof(IListDataSource), source, out var result, false), Is.True);
        Assert.That(result, Is.EqualTo(new[] { "first", "", "third" }));
        Assert.That(source.ToList(), Is.EqualTo(new[] { "one", "two" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SpinnerStylePickerAppliesOnlyConfirmedStyle(bool save)
    {
        using var spinner = ViewFactory.Create<SpinnerView>();
        var design = new Design(App, new SourceCodeFile("Spinner.cs"), "spinner", spinner);
        var property = design.GetDesignableProperty(nameof(SpinnerView.Style))!;
        var old = spinner.Style;
        OnOpen<Window>(dialog =>
        {
            var list = dialog.SubViews.OfType<ListView>().Single();
            var names = list.Source!.ToList().Cast<object>().Select(item => item.ToString()).ToList();
            list.SelectedItem = names.IndexOf(nameof(SpinnerStyle.Triangle));
            Click(dialog, save ? "New Value" : "Cancel");
        });

        Assert.That(EditDialog.SetPropertyToNewValue(App, design, property, old), Is.EqualTo(save));
        if (save)
        {
            Assert.That(spinner.Style, Is.TypeOf<SpinnerStyle.Triangle>());
            OperationManager.Instance.Undo();
        }
        Assert.That(spinner.Style, Is.SameAs(old));
    }
}
