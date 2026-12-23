using System.Runtime.ExceptionServices;
using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.UI;

[NonParallelizable]
internal class EditorWorkflowTests : Tests
{
    private DirectoryInfo folder = null!;
    private FileInfo file = null!;

    [SetUp]
    public void CreateWorkspace()
    {
        folder = Directory.CreateTempSubdirectory("tgd-editor-");
        file = new FileInfo(Path.Combine(folder.FullName, "Sample.cs"));
    }

    [TearDown]
    public void RemoveWorkspace()
    {
        folder.Delete(recursive: true);
    }

    // Startup compiles the design asynchronously. Wait for the loaded root before sending commands.
    private void RunEditor(Action<Editor, Design> edit, string? closeChoice = null)
    {
        using var editor = new Editor(App);
        ExceptionDispatchInfo? failure = null;
        bool edited = false;
        bool answered = false;
        App.AddTimeout(TimeSpan.FromSeconds(20), () =>
        {
            failure ??= ExceptionDispatchInfo.Capture(new TimeoutException($"Timed out in {App.TopRunnableView?.Title}."));
            editor.LastSavedOperation = OperationManager.Instance.GetLastAppliedOperation()?.UniqueIdentifier;
            App.RequestStop();
            return App.TopRunnableView != editor;
        });
        App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
        {
            try
            {
                if (!edited && App.TopRunnableView == editor &&
                    editor.SubViews.Select(v => v.Data).OfType<Design>().SingleOrDefault() is { } root)
                {
                    edited = true;
                    edit(editor, root);
                    App.RequestStop();
                }
                else if (edited && closeChoice != null && App.TopRunnableView is ChoicesDialog prompt)
                {
                    answered = true;
                    prompt.SubViews.SelectMany(v => v.SubViews).OfType<Button>()
                        .Single(b => b.Text.Trim() == closeChoice).InvokeCommand(Command.Accept);
                }
            }
            catch (Exception ex)
            {
                // Surface test failures outside the Editor's exception dialog.
                failure ??= ExceptionDispatchInfo.Capture(ex);
                editor.LastSavedOperation = OperationManager.Instance.GetLastAppliedOperation()?.UniqueIdentifier;
                App.RequestStop();
            }

            return !edited || (closeChoice != null && !answered);
        });

        editor.Run(new Options { Path = file.FullName, Namespace = "Samples", ViewType = nameof(Window) });
        failure?.Throw();
        Assert.That(edited, Is.True);
        Assert.That(answered, Is.EqualTo(closeChoice != null));
    }

    private Label AddLabel(Design root, string name, int x)
    {
        var label = ViewFactory.Create<Label>();
        label.X = x;
        label.Y = 5;
        label.Text = name;
        Assert.That(OperationManager.Instance.Do(new AddViewOperation(App, label, root, name)), Is.True);
        return label;
    }

    [TestCase("Save", true)]
    [TestCase("Don't Save", false)]
    public void ClosingNewDesignPersistsOnlyConfirmedChanges(string choice, bool saved)
    {
        RunEditor((editor, root) =>
        {
            Assert.That(root.View, Is.InstanceOf<Window>());
            Assert.That(editor.HasUnsavedChanges, Is.False);
            AddLabel(root, "caption", 2);
            Assert.That(editor.HasUnsavedChanges, Is.True);
        }, choice);

        using var reopened = new CodeToView(App, new SourceCodeFile(file)).CreateInstance().View;
        Assert.That(reopened.GetType().Namespace, Is.EqualTo("Samples"));
        Assert.That(reopened.SubViews.OfType<Label>().Select(l => l.Text),
            Is.EqualTo(saved ? new[] { "caption" } : Array.Empty<string>()));
    }

    [Test]
    public void MovingAllControlsIsOneUndoStepAndSavePreservesPositions()
    {
        RunEditor((editor, root) =>
        {
            root.View.Width = 50;
            root.View.Height = 18;
            root.View.Layout();
            var first = AddLabel(root, "first", 6);
            var second = AddLabel(root, "second", 14);
            Assert.That(editor.HandleKey(Key.A.WithCtrl), Is.True);
            Assert.That(SelectionManager.Instance.Selected.Select(d => d.View), Is.EquivalentTo(new[] { first, second }));
            int count = OperationManager.Instance.UndoStackSize;
            Assert.That(editor.HandleKey(Key.CursorRight.WithCtrl), Is.True);
            Assert.That(OperationManager.Instance.UndoStackSize, Is.EqualTo(count + 1));
            Assert.That(first.X, Is.EqualTo(Pos.Absolute(11)));
            Assert.That(second.X, Is.EqualTo(Pos.Absolute(19)));
            editor.HandleKey(Key.Z.WithCtrl);
            Assert.That(first.X, Is.EqualTo(Pos.Absolute(6)));
            Assert.That(second.X, Is.EqualTo(Pos.Absolute(14)));
            editor.HandleKey(Key.Y.WithCtrl);
            editor.HandleKey(Key.S.WithCtrl);
            Assert.That(editor.HasUnsavedChanges, Is.False);
        });

        using var reopened = new CodeToView(App, new SourceCodeFile(file)).CreateInstance().View;
        var labels = reopened.SubViews.OfType<Label>().ToDictionary(label => label.Text);
        Assert.That(labels["first"].X, Is.EqualTo(Pos.Absolute(11)));
        Assert.That(labels["second"].X, Is.EqualTo(Pos.Absolute(19)));
    }

    [Test]
    public void DeleteAndUndoRestoreTheSelectedControl()
    {
        RunEditor((editor, root) =>
        {
            var label = AddLabel(root, "caption", 2);
            editor.HandleKey(Key.S.WithCtrl);
            editor.HandleKey(Key.DeleteChar);
            Assert.That(root.View.SubViews, Does.Not.Contain(label));
            Assert.That(editor.HasUnsavedChanges, Is.True);
            editor.HandleKey(Key.Z.WithCtrl);
            Assert.That(root.View.SubViews, Does.Contain(label));
            Assert.That(editor.HasUnsavedChanges, Is.False);
        });
    }

    [Test]
    public void SingleControlMovesByOneCellOrByTheAcceleratedStep()
    {
        RunEditor((editor, root) =>
        {
            root.View.Width = 50;
            root.View.Height = 18;
            root.View.Layout();
            var label = AddLabel(root, "caption", 10);
            editor.HandleKey(Key.S.WithCtrl);

            void Move(Key key, int x, int y)
            {
                App.Keyboard.RaiseKeyDownEvent(key);
                Assert.That(label.X, Is.EqualTo(Pos.Absolute(x)), key.ToString());
                Assert.That(label.Y, Is.EqualTo(Pos.Absolute(y)), key.ToString());
            }

            Move(Key.CursorUp.WithShift, 10, 4);
            Move(Key.CursorLeft.WithShift, 9, 4);
            Move(Key.CursorDown.WithShift, 9, 5);
            Move(Key.CursorRight.WithShift, 10, 5);
            Move(Key.CursorDown.WithCtrl, 10, 8);
            Move(Key.CursorRight.WithCtrl, 15, 8);
            Move(Key.CursorUp.WithCtrl, 15, 5);
            Move(Key.CursorLeft.WithCtrl, 10, 5);
            Assert.That(editor.HasUnsavedChanges, Is.True);
        }, "Don't Save");
    }

    [Test]
    public void CopyPasteClonesTheSelectionAndUndoRemovesOnlyTheCopy()
    {
        RunEditor((editor, root) =>
        {
            var label = AddLabel(root, "caption", 2);
            editor.HandleKey(Key.S.WithCtrl);
            editor.HandleKey(Key.C.WithCtrl);
            Assert.That(editor.HasUnsavedChanges, Is.False);
            editor.HandleKey(Key.V.WithCtrl);
            var clone = root.View.SubViews.OfType<Label>().Single(v => v != label);
            Assert.That(clone.Text, Is.EqualTo(label.Text));
            Assert.That(((Design)clone.Data!).FieldName, Is.Not.EqualTo("caption"));
            editor.HandleKey(Key.Z.WithCtrl);
            Assert.That(root.View.SubViews.OfType<Label>().Single(), Is.SameAs(label));
            Assert.That(editor.HasUnsavedChanges, Is.False);
        });
    }

    [TestCase(KeyCode.F1, typeof(ChoicesDialog))]
    [TestCase(KeyCode.F4, typeof(EditDialog))]
    [TestCase(KeyCode.F5, typeof(EditDialog))]
    public void DismissingShortcutDialogLeavesDesignUnchanged(KeyCode key, Type expected)
    {
        RunEditor((editor, root) =>
        {
            AddLabel(root, "caption", 2);
            editor.HandleKey(Key.S.WithCtrl);
            var before = File.ReadAllText(root.SourceCode.DesignerFile.FullName);
            Type? opened = null;
            bool? hasName = null;
            App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
            {
                opened = App.TopRunnableView?.GetType();
                if (App.TopRunnableView is EditDialog dialog)
                {
                    var list = dialog.SubViews.OfType<ListView>().Single();
                    hasName = list.Source!.ToList().OfType<NameProperty>().Any();
                }

                App.RequestStop();
                return false;
            });

            Assert.That(editor.HandleKey(new Key(key)), Is.True);
            Assert.That(opened, Is.EqualTo(expected));
            if (expected == typeof(EditDialog))
                Assert.That(hasName, Is.EqualTo(key == KeyCode.F4));
            Assert.That(SelectionManager.Instance.LockSelection, Is.False);
            Assert.That(editor.HasUnsavedChanges, Is.False);
            Assert.That(File.ReadAllText(root.SourceCode.DesignerFile.FullName), Is.EqualTo(before));
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ContextMenuCanBeDismissedWithoutEditingTheSelection(bool useMouse)
    {
        RunEditor((editor, root) =>
        {
            var label = AddLabel(root, "caption", 2);
            editor.HandleKey(Key.S.WithCtrl);
            if (useMouse)
            {
                App.LayoutAndDraw(true);
                var location = label.FrameToScreen().Location;
                App.Mouse.RaiseMouseEvent(new Mouse { ScreenPosition = location, Flags = MouseFlags.RightButtonClicked });
            }
            else
            {
                Assert.That(editor.HandleKey(Key.Enter), Is.True);
            }
            var menu = App.Popovers!.Popovers!.OfType<PopoverMenu>().Single(m => m.Visible);
            Assert.That(menu.Data, Is.EqualTo(Editor.DesignerCorePopoverName));
            App.Keyboard.RaiseKeyDownEvent(Key.Esc);
            Assert.That(menu.Visible, Is.False);
            Assert.That(SelectionManager.Instance.GetSingleSelectionOrNull()?.View, Is.SameAs(label));
            Assert.That(editor.HasUnsavedChanges, Is.False);
        });
    }
}
