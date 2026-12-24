using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.UI;

[NonParallelizable]
internal class KeyBindingsUITests : Tests
{
    [TestCase("Reset", "Cancel")]
    [TestCase("Reset", "Save")]
    [TestCase("Assign", "Cancel")]
    [TestCase("Assign", "Save")]
    [TestCase("Assign", "Escape")]
    [TestCase("Clear", "Cancel")]
    [TestCase("Clear", "Save")]
    [TestCase("CancelPrompt", "Save")]
    public void OnlySaveAppliesPendingShortcuts(string edit, string close)
    {
        var original = new KeyMap { Copy = "F7", Paste = "F9", RightClick = MouseFlags.LeftButtonClicked };
        var live = original with { };
        var expected = edit switch
        {
            "Reset" => new KeyMap { RightClick = original.RightClick },
            "Assign" => original with { Copy = Key.F8.ToString() },
            "Clear" => original with { Copy = new Key(KeyCode.Null).ToString() },
            _ => original
        };
        using var dialog = new KeyBindingsUI(App, live);
        var table = dialog.SubViews.OfType<TableView>().Single();
        var source = table.Table!;
        int row = Enumerable.Range(0, source.Rows).Single(i => Equals(source[i, 0], nameof(KeyMap.Copy)));
        KeyMap? beforeClosing = null;
        object? displayed = null;

        App.AddTimeout(TimeSpan.FromSeconds(5), () =>
        {
            App.RequestStop();
            Assert.Fail("Key Bindings did not close.");
            return false;
        });
        App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
        {
            if (edit == "Reset")
            {
                Click(dialog, "Reset");
            }
            else
            {
                table.SetSelection(1, row, false);
                table.SetFocus();
                App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
                {
                    Assert.That(App.TopRunnableView, Is.TypeOf<LoadingDialog>());
                    App.Keyboard.RaiseKeyDownEvent(edit switch
                    {
                        "Clear" => Key.DeleteChar,
                        "CancelPrompt" => Key.Esc,
                        _ => Key.F8
                    });
                    return false;
                });
                App.Keyboard.RaiseKeyDownEvent(Key.Enter);
            }

            displayed = source[row, 1];
            beforeClosing = live with { };
            if (close == "Escape")
                App.Keyboard.RaiseKeyDownEvent(Key.Esc);
            else
                Click(dialog, close);
            return false;
        });

        App.Run(dialog);

        Assert.Multiple(() =>
        {
            Assert.That(displayed, Is.EqualTo(expected.Copy));
            Assert.That(beforeClosing, Is.EqualTo(original), "Editing must leave active shortcuts unchanged.");
            Assert.That(dialog.Save, Is.EqualTo(close == "Save"));
            Assert.That(live, Is.EqualTo(close == "Save" ? expected : original));
        });
    }

    private static void Click(KeyBindingsUI dialog, string name) =>
        dialog.SubViews.Concat(dialog.SubViews.SelectMany(v => v.SubViews))
            .OfType<Button>().Single(b => b.Text == name).InvokeCommand(Command.Accept);
}
