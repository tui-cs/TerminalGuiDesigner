using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.UI;

[NonParallelizable]
internal class UnsavedChangesTests : Tests
{
    [Test]
    public void ReplacingDesignRespectsUnsavedChanges(
        [Values("Open", "New")] string command,
        [Values("Save", "Don't Save", "Cancel", "Escape", "Clean", "Save failure", "Dismiss picker")] string action)
    {
        var folder = Directory.CreateTempSubdirectory("tgd-unsaved-replace-");
        try
        {
            var first = CreateWindow("First");
            var second = new FileInfo(Path.Combine(folder.FullName, "Second.cs"));
            var target = command == "Open" ? CreateWindow("Second") : second;
            var before = File.ReadAllText(first.FullName);
            using var editor = new Editor(App);
            App.Begin(editor);
            DriveDialogs(() => editor.HandleKey(Key.O.WithCtrl), first, "Clean");
            var loaded = editor.SubViews.Single(v => v.Data is Design);
            var design = (Design)loaded.Data!;
            var history = OperationManager.Instance;
            if (action != "Clean")
            {
                var title = design.GetDesignableProperties().Single(p => p.PropertyInfo.Name == nameof(Window.Title));
                history.Do(new SetPropertyOperation(App, design, title, title.GetValue(), "Unsaved title"));
                Assert.That(editor.HasUnsavedChanges, Is.True);
            }

            var edit = history.GetLastAppliedOperation();
            var key = command == "Open" ? Key.O.WithCtrl : Key.N.WithCtrl;
            using (var fileLock = action == "Save failure"
                       ? File.Open(first.FullName, FileMode.Open, FileAccess.Read, FileShare.None)
                       : null)
            {
                DriveDialogs(() => editor.HandleKey(key), target, action);
            }

            if (action == "Save")
            {
                Assert.That(File.ReadAllText(first.FullName), Does.Contain("Unsaved title"));
            }
            else
            {
                Assert.That(File.ReadAllText(first.FullName), Is.EqualTo(before));
            }

            if (action is "Save" or "Don't Save" or "Clean")
            {
                Assert.That(editor.SubViews.Single(v => v.Data is Design).GetType().Name, Is.EqualTo("Second"));
                Assert.That(editor.HasUnsavedChanges, Is.False);
                Assert.That(history.UndoStackSize, Is.Zero);
            }
            else
            {
                Assert.That(editor.SubViews, Does.Contain(loaded));
                Assert.That(loaded.Title, Is.EqualTo("Unsaved title"));
                Assert.That(editor.HasUnsavedChanges, Is.True);
                Assert.That(history.GetLastAppliedOperation(), Is.SameAs(edit));
                if (command == "New")
                {
                    Assert.That(File.Exists(second.FullName), Is.False);
                }
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }

        FileInfo CreateWindow(string name)
        {
            var file = new FileInfo(Path.Combine(folder.FullName, name + ".cs"));
            using var view = new ViewToCode(App).GenerateNewView(file, "Samples", typeof(Window)).View;
            return new SourceCodeFile(file).DesignerFile;
        }
    }

    private void DriveDialogs(Action start, FileInfo target, string action)
    {
        bool prompted = false;
        bool sawPicker = false;
        bool sawError = false;
        string? timeout = null;
        var deadline = DateTime.UtcNow.AddSeconds(15);
        var timer = App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
        {
            var top = App.TopRunnableView;
            if (DateTime.UtcNow >= deadline)
            {
                timeout = $"Unexpected dialog: {top?.GetType().Name} {top?.Title}";
                App.RequestStop();
                return true;
            }

            switch (top)
            {
                case ChoicesDialog prompt:
                    prompted = true;
                    if (action == "Escape")
                    {
                        App.Keyboard.RaiseKeyDownEvent(Key.Esc);
                        break;
                    }

                    var choice = action switch
                    {
                        "Save failure" => "Save",
                        "Dismiss picker" => "Don't Save",
                        "Clean" => "Cancel",
                        _ => action,
                    };
                    prompt.SubViews.SelectMany(v => v.SubViews).OfType<Button>()
                        .Single(b => b.Text.Trim() == choice).InvokeCommand(Command.Accept);
                    break;
                case { Title: "Error" }:
                    sawError = true;
                    App.RequestStop();
                    break;
                case OpenDialog open:
                    sawPicker = true;
                    if (action == "Dismiss picker")
                    {
                        App.RequestStop();
                        break;
                    }

                    open.Path = target.FullName;
                    open.Buttons!.Last().InvokeCommand(Command.Accept);
                    break;
                case SaveDialog save:
                    save.Path = target.FullName;
                    save.Buttons!.Last().InvokeCommand(Command.Accept);
                    break;
                case Window { Title: "Namespace" } ns:
                    ns.SubViews.OfType<Terminal.Gui.Editor.Editor>().Single().Text = "Samples";
                    ns.SubViews.OfType<Button>().Single(b => b.Text == "Ok").InvokeCommand(Command.Accept);
                    break;
                case Window window when window.SubViews.OfType<ListView>().Any():
                    sawPicker = true;
                    if (action == "Dismiss picker")
                    {
                        App.RequestStop();
                        break;
                    }

                    var list = window.SubViews.OfType<ListView>().Single();
                    var names = list.Source!.ToList().Cast<object>().Select(o => o.ToString()).ToList();
                    list.SelectedItem = names.IndexOf(nameof(Window));
                    window.SubViews.OfType<Button>().Single(b => b.Text == "Ok").InvokeCommand(Command.Accept);
                    break;
            }

            return true;
        });
        try
        {
            start();
            Assert.That(timeout, Is.Null);
            Assert.That(prompted, Is.EqualTo(action != "Clean"));
            Assert.That(sawError, Is.EqualTo(action == "Save failure"));
            Assert.That(sawPicker, Is.EqualTo(action is "Save" or "Don't Save" or "Clean" or "Dismiss picker"));
        }
        finally
        {
            if (timer != null)
            {
                App.RemoveTimeout(timer);
            }
        }
    }
}
