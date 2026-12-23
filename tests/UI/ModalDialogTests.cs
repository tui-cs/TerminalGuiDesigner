using TerminalGuiDesigner.UI.Windows;
using TextEditor = Terminal.Gui.Editor.Editor;

namespace UnitTests.UI;

[NonParallelizable]
internal class ModalDialogTests : Tests
{
    // Run after the modal window has become active. A missed accept must fail instead of hanging the suite.
    private void OnOpen(Action<Window> interact)
    {
        App.AddTimeout(TimeSpan.FromSeconds(5), () =>
        {
            App.RequestStop();
            Assert.Fail("Dialog did not close.");
            return false;
        });
        App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
        {
            interact((Window)App.TopRunnableView!);
            return false;
        });
    }

    private static void Click(Window window, string name)
    {
        window.SubViews.OfType<Button>().Single(b => b.Text == name).InvokeCommand(Command.Accept);
    }

    [Test]
    public void EnterAcceptsEditedSingleLineText()
    {
        var dialog = new GetTextDialog(App, new DialogArgs { ToggleableMultiLine = false }, "original");
        OnOpen(window =>
        {
            var editor = window.SubViews.OfType<TextEditor>().Single();
            Assert.That(editor.Text, Is.EqualTo("original"));
            editor.Text = "replacement";
            editor.SetFocus();
            App.Keyboard.RaiseKeyDownEvent(Key.Enter);
        });

        Assert.That(dialog.ShowDialog(), Is.True);
        Assert.That(dialog.ResultText, Is.EqualTo("replacement"));
    }

    [Test]
    public void OptionalNewlinesCanBeEnabledAndDisabled()
    {
        OnOpen(window =>
        {
            var toggle = window.SubViews.OfType<CheckBox>().Single();
            var editor = window.SubViews.OfType<TextEditor>().Single();
            var original = toggle.Value;
            try
            {
                toggle.Value = CheckState.Checked;
                Assert.That(editor.Multiline, Is.True);
                toggle.Value = CheckState.UnChecked;
                Assert.That(editor.Multiline, Is.False);
            }
            finally
            {
                toggle.Value = original;
            }

            Click(window, "Cancel");
        });

        Assert.That(Modals.GetString(App, "Text", "Value", "old", out var result), Is.False);
        Assert.That(result, Is.Null);
    }

    [TestCase("-42", true, -42)]
    [TestCase(" ", true, null)]
    [TestCase("invalid", false, 0)]
    public void IntegerEntryDistinguishesBlankFromInvalid(string text, bool accepted, int? expected)
    {
        OnOpen(window =>
        {
            window.SubViews.OfType<TextEditor>().Single().Text = text;
            Click(window, "Ok");
        });

        Assert.That(Modals.GetInt(App, "Width", "Columns", 12, out var result), Is.EqualTo(accepted));
        Assert.That(result, Is.EqualTo(expected));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ArrayEntrySplitsLinesOrClearsValues(bool clear)
    {
        OnOpen(window =>
        {
            var editor = window.SubViews.OfType<TextEditor>().Single();
            Assert.That(editor.Multiline, Is.True);
            Assert.That(window.SubViews.OfType<CheckBox>().Single().Enabled, Is.False);
            Assert.That(editor.Text.ReplaceLineEndings("\n"), Is.EqualTo("red\nblue"));
            if (clear)
                Click(window, "Clear");
            else
                editor.Text = "green\n\nyellow";

            Click(window, "Ok");
        });

        Assert.That(Modals.GetArray(App, "Items", "Values", typeof(string), new[] { "red", "blue" }, out var result), Is.True);
        Assert.That(result, Is.EqualTo(clear ? Array.Empty<string>() : new[] { "green", "", "yellow" }));
    }

    [TestCase("abc", 'a')]
    [TestCase("", null)]
    public void CharacterEntryUsesFirstCharacterOrNull(string text, char? expected)
    {
        OnOpen(window =>
        {
            window.SubViews.OfType<TextEditor>().Single().Text = text;
            Click(window, "Ok");
        });

        Assert.That(Modals.GetChar(App, "Marker", "Character", '!', out var result), Is.True);
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void NullableEnumKeepsCurrentValueAfterSorting()
    {
        OnOpen(window => Click(window, "Choose"));
        Assert.That(Modals.GetEnum(App, "Day", "Choose", typeof(DayOfWeek?), DayOfWeek.Wednesday, out var day), Is.True);
        Assert.That(day, Is.EqualTo(DayOfWeek.Wednesday));
    }

    [Test]
    public void SearchMatchesDisplayTextIgnoringCaseAndReturnsOriginalItem()
    {
        OnOpen(window =>
        {
            var list = window.SubViews.OfType<ListView>().Single();
            window.SubViews.OfType<TextField>().Single().Text = "lPh";
            App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
            {
                if (list.Source!.Count != 1)
                    return true;

                list.SelectedItem = 0;
                Click(window, "Choose");
                return false;
            });
        });

        var dialog = new BigListBox<int>(App, "Items", "Choose", true, new[] { 1, 2 },
            value => value == 1 ? "Zulu" : "Alpha", false, 1, sort: false);
        Assert.That(dialog.ShowDialog(), Is.True);
        Assert.That(dialog.Selected, Is.EqualTo(2));
    }

    [TestCase(true, null, "Alpha")]
    [TestCase(false, null, "Zulu")]
    [TestCase(true, "Zulu", "Zulu")]
    public void ListRespectsSortingAndCurrentSelection(bool sort, string? current, string expected)
    {
        OnOpen(window => Click(window, "Choose"));
        var items = new[] { "Zulu", "Alpha" };
        Assert.That(Modals.Get(App, "Items", "Choose", items, current, out var selected, sort), Is.True);
        Assert.That(selected, Is.EqualTo(expected));
    }

    [TestCase("Choose", true)]
    [TestCase("Cancel", false)]
    public void ExplicitNullChoiceIsDistinctFromCancellation(string button, bool accepted)
    {
        OnOpen(window =>
        {
            var list = window.SubViews.OfType<ListView>().Single();
            list.SelectedItem = 1;
            Click(window, button);
        });

        var dialog = new BigListBox<string>(App, "Items", "Choose", false, new[] { "A" },
            value => value ?? "None", true, "A");
        Assert.That(dialog.ShowDialog(), Is.EqualTo(accepted));
        Assert.That(dialog.Selected, Is.Null);
    }
}
