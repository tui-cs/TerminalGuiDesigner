using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.UI;

[NonParallelizable]
internal class EditorStartupTests : Tests
{
    private void WhenVisible<T>(Action<T> interact) where T : View
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
        {
            if (App.TopRunnableView is T dialog)
            {
                interact(dialog);
                return false;
            }

            if (DateTime.UtcNow >= deadline)
            {
                App.RequestStop();
                Assert.Fail($"Expected {typeof(T).Name}, found {App.TopRunnableView?.Title}.");
            }
            return true;
        });
    }

    [TestCase(0, typeof(Window))]
    [TestCase(1, typeof(OpenDialog))]
    [TestCase(2, typeof(ChoicesDialog))]
    [TestCase(3, typeof(KeyBindingsUI))]
    public void DismissingStartupCommandReturnsToSameSelection(int index, Type expected)
    {
        using var editor = new Editor(App);
        App.Begin(editor);
        var list = editor.SubViews.OfType<ListView>().Single();
        list.SelectedItem = index;
        list.SetFocus();
        Type? dialog = null;
        App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
        {
            dialog = App.TopRunnableView?.GetType();
            App.RequestStop();
            return false;
        });

        App.Keyboard.RaiseKeyDownEvent(Key.Enter);

        Assert.That(dialog, Is.EqualTo(expected));
        Assert.That(App.TopRunnableView, Is.SameAs(editor));
        Assert.That(list.SelectedItem, Is.EqualTo(index));
        Assert.That(editor.HasUnsavedChanges, Is.False);
    }

    [Test]
    public void NarrowStartupScreenShowsCompactTitle()
    {
        using var editor = new Editor(App);
        editor.Width = 44;
        editor.Height = 18;
        App.Begin(editor);
        App.LayoutAndDraw(true);

        var cells = App.Driver!.Contents!;
        var lines = Enumerable.Range(0, 18).Select(y =>
            string.Concat(Enumerable.Range(0, 44).Select(x => cells[y, x].Grapheme)));
        Assert.That(lines.Any(line => line.Contains("Terminal Gui Designer")), Is.True);
    }

    [Test]
    public void OpenRemembersTheDesignDirectoryAndCancelPreservesTheLoadedView()
    {
        var folder = Directory.CreateTempSubdirectory("tgd-open-");
        try
        {
            var file = new FileInfo(Path.Combine(folder.FullName, "Existing.cs"));
            using var initial = new ViewToCode(App).GenerateNewView(file, "Samples", typeof(Window)).View;
            var source = new SourceCodeFile(file);
            var before = File.ReadAllText(source.DesignerFile.FullName);
            using var editor = new Editor(App);
            App.Begin(editor);
            WhenVisible<OpenDialog>(open =>
            {
                open.Path = source.DesignerFile.FullName;
                open.Buttons!.Last().InvokeCommand(Command.Accept);
            });
            App.AddTimeout(TimeSpan.FromSeconds(15), () =>
            {
                App.RequestStop();
                Assert.Fail("Open did not finish.");
                return false;
            });
            Assert.That(editor.HandleKey(Key.O.WithCtrl), Is.True);
            var loaded = editor.SubViews.Single(v => v.Data is Design);
            Assert.That(loaded.GetType().Name, Is.EqualTo("Existing"));

            string? path = null;
            WhenVisible<OpenDialog>(open =>
            {
                path = open.Path;
                App.RequestStop();
            });
            editor.HandleKey(Key.O.WithCtrl);
            Assert.That(path, Is.Not.Null);
            Assert.That(Path.TrimEndingDirectorySeparator(path!), Is.EqualTo(folder.FullName));
            Assert.That(editor.SubViews, Does.Contain(loaded));
            Assert.That(File.ReadAllText(source.DesignerFile.FullName), Is.EqualTo(before));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Test]
    public void NewDesignUsesSelectedRootAndNamespace()
    {
        var folder = Directory.CreateTempSubdirectory("tgd-new-");
        try
        {
            var file = new FileInfo(Path.Combine(folder.FullName, "Sample.cs"));
            using var editor = new Editor(App);
            App.Begin(editor);
            var list = editor.SubViews.OfType<ListView>().Single();
            list.SetFocus();
            App.AddTimeout(TimeSpan.FromSeconds(15), () =>
            {
                App.RequestStop();
                Assert.Fail($"Unexpected dialog: {App.TopRunnableView?.Title}");
                return false;
            });
            WhenVisible<Window>(window =>
            {
                var choices = window.SubViews.OfType<ListView>().Single();
                var names = choices.Source!.ToList().Cast<object>().Select(o => o.ToString()).ToList();
                choices.SelectedItem = names.IndexOf(nameof(Dialog));
                window.SubViews.OfType<Button>().Single(b => b.Text == "Ok").InvokeCommand(Command.Accept);
            });
            WhenVisible<SaveDialog>(save =>
            {
                save.Path = file.FullName;
                save.Buttons!.Last().InvokeCommand(Command.Accept);
                WhenVisible<Window>(window =>
                {
                    Assert.That(window.Title, Is.EqualTo("Namespace"));
                    window.SubViews.OfType<Terminal.Gui.Editor.Editor>().Single().Text = "Examples";
                    window.SubViews.OfType<Button>().Single(b => b.Text == "Ok").InvokeCommand(Command.Accept);
                });
            });

            App.Keyboard.RaiseKeyDownEvent(Key.Enter);

            Assert.That(File.Exists(file.FullName), Is.True);
            using var loaded = new CodeToView(App, new SourceCodeFile(file)).CreateInstance().View;
            Assert.That(loaded, Is.InstanceOf<Dialog>());
            Assert.That(loaded.GetType().Namespace, Is.EqualTo("Examples"));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
