namespace UnitTests;

using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using TerminalGuiDesigner.UI.Windows;

[TestFixture]
[TestOf(typeof(Editor))]
[Category("UI")]
[NonParallelizable]
internal class EditorTests : Tests
{
    [Test]
    public void EscapeAtUnsavedChangesPromptKeepsDesignOpenAndFileUnchanged()
    {
        var folder = Directory.CreateTempSubdirectory("tgd-unsaved-");
        try
        {
            var file = new FileInfo(Path.Combine(folder.FullName, "Sample.cs"));
            using var initial = new ViewToCode(App).GenerateNewView(file, "Sample", typeof(Window)).View;
            var designerFile = new SourceCodeFile(file).DesignerFile.FullName;
            var original = File.ReadAllText(designerFile);
            using var editor = new Editor(App);
            bool requestedClose = false;
            bool dismissedPrompt = false;
            bool keptUnsavedChanges = false;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
            {
                if (DateTime.UtcNow >= deadline)
                {
                    editor.LastSavedOperation = OperationManager.Instance.GetLastAppliedOperation()?.UniqueIdentifier;
                    App.RequestStop();
                    return false;
                }

                if (!requestedClose && editor.SubViews.Select(v => v.Data).OfType<Design>().SingleOrDefault() is { } design)
                {
                    design.View.Width = Dim.Absolute(35);
                    OperationManager.Instance.Do(new DummyOperation(App));
                    requestedClose = true;
                    App.Keyboard.RaiseKeyDownEvent(Key.Esc);
                }
                else if (requestedClose && !dismissedPrompt && App.TopRunnableView is ChoicesDialog)
                {
                    dismissedPrompt = true;
                    App.Keyboard.RaiseKeyDownEvent(Key.Esc);
                }
                else if (dismissedPrompt && ReferenceEquals(App.TopRunnableView, editor))
                {
                    keptUnsavedChanges = editor.IsRunning && editor.HasUnsavedChanges;
                    editor.LastSavedOperation = OperationManager.Instance.GetLastAppliedOperation()?.UniqueIdentifier;
                    App.RequestStop();
                    return false;
                }

                return true;
            });

            editor.Run(new Options { Path = designerFile });
            Assert.That(dismissedPrompt, Is.True);
            Assert.That(keptUnsavedChanges, Is.True);
            Assert.That(File.ReadAllText(designerFile), Is.EqualTo(original));
        }
        finally
        {
            foreach (var file in folder.EnumerateFiles())
                file.Delete();
            folder.Delete();
        }
    }

    //TODO: Add more tests to flesh this out and cover Editor better
    [Test]
    public void TestHasUnsavedChanges( )
    {
        //TODO: This test should be re-factored to test only HasUnsavedChanges
        Editor e = new Editor(App);
        Assume.That( e, Is.Not.Null.And.InstanceOf<Editor>( ) );

        Assert.That( e.HasUnsavedChanges, Is.False, "With nothing open there should not be any unsaved changes" );

        DummyOperation dummyOperation1 = new(App );
        Assume.That( dummyOperation1, Is.Not.Null.And.InstanceOf<DummyOperation>( ) );
        Assume.That( dummyOperation1.IsImpossible, Is.False );

        //TODO: This is an inconsistency in the execution model.
        //Unsaved change tracking is dependent on calling Do on the OperationManager and will not work if called on the operation itself.
        //See https://github.com/dodexahedron/TerminalGuiDesigner/issues/34
        bool dummyOperation1Succeeded = false;
        Assert.That( ( ) => dummyOperation1Succeeded = OperationManager.Instance.Do( dummyOperation1 ), Throws.Nothing );
        Assert.That( dummyOperation1Succeeded );

        Assert.That( e.HasUnsavedChanges, "We have performed an operation and not yet saved" );

        // fake a save
        IOperation? saveMock = null;
        Assert.That( ( ) => saveMock = OperationManager.Instance.GetLastAppliedOperation( ), Throws.Nothing );
        Assert.That( saveMock, Is.Not.Null.And.InstanceOf<DummyOperation>( ), "Expected DummyOperation to be known as the last performed" );

        e.LastSavedOperation = saveMock!.UniqueIdentifier;
        Assert.That( e.HasUnsavedChanges, Is.False, "Now that we have saved there should be no unsaved changes" );

        DummyOperation dummyOperation2 = new( App);
        Assume.That( dummyOperation2, Is.Not.Null.And.InstanceOf<DummyOperation>( ) );
        Assume.That( dummyOperation2.IsImpossible, Is.False );

        bool dummyOperation2Succeeded = false;
        Assert.That( ( ) => dummyOperation2Succeeded = OperationManager.Instance.Do( dummyOperation2 ), Throws.Nothing );
        Assert.That( dummyOperation2Succeeded );
        Assert.That( e.HasUnsavedChanges, "When we perform an operation after saving we now have changes again" );

        Assert.That( ( ) => OperationManager.Instance.Undo( ), Throws.Nothing );
        Assert.That( e.HasUnsavedChanges, Is.False, "Undoing the newly performed operation should mean that we are back where we were when we saved (i.e. no changes)" );
    }

    [Test]
    public void DesignerCsIsAllowed()
    {
        var type = new AllowedType("designer", ".Designer.cs");
        Assert.That( type.IsAllowed( "MyView.Designer.cs" ) );
    }

    private class DummyOperation : Operation
    {
        public DummyOperation(IApplication app) : base(app)
        {
        }

        protected override bool DoImpl()
        {
            return true;
        }

        protected override void RedoImpl()
        {
        }

        protected override void UndoImpl()
        {
        }
    }
}
