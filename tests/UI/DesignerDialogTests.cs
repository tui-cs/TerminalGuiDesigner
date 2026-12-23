using TerminalGuiDesigner.UI.Windows;
using TextEditor = Terminal.Gui.Editor.Editor;

namespace UnitTests.UI;

[NonParallelizable]
internal class DesignerDialogTests : Tests
{
    // Interact with the dialog on its own event loop. Fail if a command leaves it open.
    private void OnOpen<T>(Action<T> interact) where T : View
    {
        App.AddTimeout(TimeSpan.FromSeconds(5), () =>
        {
            App.RequestStop();
            Assert.Fail($"The {typeof(T).Name} dialog did not close.");
            return false;
        });
        App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
        {
            interact((T)App.TopRunnableView!);
            return false;
        });
    }

    private static void Click(View dialog, string text)
    {
        dialog.SubViews.Concat(dialog.SubViews.SelectMany(v => v.SubViews))
            .OfType<Button>().Single(b => b.Text.Trim() == text).InvokeCommand(Command.Accept);
    }

    [TestCase("Save", true)]
    [TestCase("Cancel", false)]
    public void ResetDisplaysDefaultShortcutsAndSaveRequiresConfirmation(string button, bool save)
    {
        var map = new KeyMap { Copy = "F8", Paste = "F9", RightClick = MouseFlags.LeftButtonClicked };
        var defaults = new KeyMap { RightClick = map.RightClick };
        using var dialog = new KeyBindingsUI(App, map);
        OnOpen<KeyBindingsUI>(window =>
        {
            Click(window, "Reset");
            var source = window.SubViews.OfType<TableView>().Single().Table!;
            var rows = Enumerable.Range(0, source.Rows).ToDictionary(i => (string)source[i, 0]!, i => source[i, 1]);
            Assert.That(rows[nameof(KeyMap.Copy)], Is.EqualTo(defaults.Copy));
            Assert.That(rows[nameof(KeyMap.Paste)], Is.EqualTo(defaults.Paste));
            Click(window, button);
        });

        App.Run(dialog);

        Assert.That(dialog.Save, Is.EqualTo(save));
        if (save)
            Assert.That(map, Is.EqualTo(defaults));
    }

    [TestCase(KeyCode.F8)]
    [TestCase(KeyCode.Esc)]
    [TestCase(KeyCode.Delete)]
    public void SavingShortcutChangesOnlySelectedCommand(KeyCode key)
    {
        var map = new KeyMap();
        using var dialog = new KeyBindingsUI(App, map);
        App.Begin(dialog);
        var table = dialog.SubViews.OfType<TableView>().Single();
        var source = table.Table!;
        int row = Enumerable.Range(0, source.Rows).Single(i => Equals(source[i, 0], nameof(KeyMap.Copy)));
        table.SetSelection(1, row, false);
        bool prompted = false;
        OnOpen<LoadingDialog>(_ =>
        {
            prompted = true;
            App.Keyboard.RaiseKeyDownEvent(new Key(key));
        });

        table.SetFocus();
        App.Keyboard.RaiseKeyDownEvent(Key.Enter);

        Assert.That(prompted, Is.True);
        var expected = key switch
        {
            KeyCode.Esc => new KeyMap().Copy,
            KeyCode.Delete => new Key(KeyCode.Null).ToString(),
            _ => new Key(key).ToString()
        };
        Assert.That(source[row, 1], Is.EqualTo(expected));
        Click(dialog, "Save");
        Assert.That(dialog.Save, Is.True);
        Assert.That(map, Is.EqualTo(new KeyMap { Copy = expected }));
    }

    [Test]
    public void RootPropertiesExcludeName()
    {
        var root = Get10By10View();
        using var dialog = new EditDialog(App, root);
        var properties = dialog.SubViews.OfType<ListView>().Single().Source!.ToList().Cast<Property>();
        Assert.That(properties.Any(p => p is NameProperty), Is.False);
        Assert.That(properties.Any(p => p.PropertyInfo.Name == nameof(View.Width)), Is.True);
    }

    [TestCase("Yes", true)]
    [TestCase("No", false)]
    public void BooleanChoiceReturnsSelectedValue(string choice, bool expected)
    {
        var design = Get10By10View();
        OnOpen<ChoicesDialog>(dialog => Click(dialog, choice));

        Assert.That(ValueFactory.GetNewValue(App, "Enabled", design, typeof(bool), !expected, out var value, false), Is.True);
        Assert.That(value, Is.EqualTo(expected));
    }

    [TestCase("-42", -42)]
    [TestCase("", null)]
    public void NumericEntryConvertsTextOrClearsValue(string text, int? expected)
    {
        var design = Get10By10View();
        OnOpen<Window>(dialog =>
        {
            var editor = dialog.SubViews.OfType<TextEditor>().Single();
            Assert.That(editor.Text, Is.EqualTo("7"));
            editor.Text = text;
            Click(dialog, "Ok");
        });

        Assert.That(ValueFactory.GetNewValue(App, "Count", design, typeof(int), 7, out var value, false), Is.True);
        Assert.That(value, Is.EqualTo(expected));
    }

    [TestCase(typeof(DayOfWeek))]
    [TestCase(typeof(DayOfWeek?))]
    public void EnumEditorReturnsSelectedMember(Type type)
    {
        var design = Get10By10View();
        OnOpen<Window>(dialog =>
        {
            var list = dialog.SubViews.OfType<ListView>().Single();
            var names = list.Source!.ToList().Cast<object>().Select(item => item.ToString()).ToList();
            list.SelectedItem = names.IndexOf(nameof(DayOfWeek.Friday));
            Click(dialog, "New Enum Value");
        });

        Assert.That(ValueFactory.GetNewValue(App, "Day", design, type, DayOfWeek.Monday, out var value, false), Is.True);
        Assert.That(value, Is.EqualTo(DayOfWeek.Friday));
    }

    [TestCase("Ok")]
    [TestCase("Cancel")]
    public void PointEditorReturnsIntegerCoordinatesOnlyOnConfirmation(string button)
    {
        var design = Get10By10View();
        OnOpen<PointEditor>(dialog =>
        {
            var fields = dialog.SubViews.OfType<TextField>().ToDictionary(field => (string)field.Data!);
            fields["tbX"].Text = "-2";
            fields["tbY"].Text = "8";
            Click(dialog, button);
        });

        bool accepted = ValueFactory.GetNewValue(App, "Origin", design, typeof(Point), new Point(1, 3), out var value, false);
        Assert.That(accepted, Is.EqualTo(button == "Ok"));
        Assert.That(value, Is.EqualTo(accepted ? new Point(-2, 8) : (Point?)null));
    }

    [TestCase("Set", "Ok", "new")]
    [TestCase("Enter", "Ok", "new")]
    [TestCase("Enter", "Cancel", "old")]
    [TestCase("Delete", "Yes", "")]
    [TestCase("Delete", "Cancel", "old")]
    public void EditingLabelKeepsSelectionAndTracksOnlyAcceptedChanges(string action, string button, string expected)
    {
        using var label = ViewFactory.Create<Label>();
        label.Text = "old";
        var design = new Design(App, new SourceCodeFile("Example.cs"), "label", label);
        using var dialog = new EditDialog(App, design);
        App.Begin(dialog);
        var list = dialog.SubViews.OfType<ListView>().Single();
        var properties = list.Source!.ToList().Cast<Property>().ToList();
        Assert.That(properties.First(), Is.TypeOf<NameProperty>());
        int index = properties.FindIndex(p => p.PropertyInfo.Name == nameof(View.Text));
        Assert.That(index, Is.GreaterThan(0));
        list.SelectedItem = index;
        list.SetFocus();
        bool prompted = false;

        if (action == "Delete")
        {
            OnOpen<ChoicesDialog>(choice =>
            {
                prompted = true;
                Click(choice, button);
            });
            App.Keyboard.RaiseKeyDownEvent(Key.DeleteChar);
        }
        else
        {
            OnOpen<Window>(entry =>
            {
                prompted = true;
                entry.SubViews.OfType<TextEditor>().Single().Text = "new";
                Click(entry, button);
            });
            if (action == "Set")
                Click(dialog, "Set");
            else
                App.Keyboard.RaiseKeyDownEvent(Key.Enter);
        }

        Assert.That(prompted, Is.True);
        Assert.That(label.Text, Is.EqualTo(expected));
        Assert.That(list.SelectedItem, Is.EqualTo(index));
        Assert.That(OperationManager.Instance.UndoStackSize, Is.EqualTo(expected == "old" ? 0 : 1));
        if (expected != "old")
        {
            OperationManager.Instance.Undo();
            Assert.That(label.Text, Is.EqualTo("old"));
            OperationManager.Instance.Redo();
            Assert.That(label.Text, Is.EqualTo(expected));
        }
    }
}
