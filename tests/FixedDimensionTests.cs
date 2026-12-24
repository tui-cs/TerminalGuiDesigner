using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;

namespace UnitTests;

[NonParallelizable]
internal class FixedDimensionTests : Tests
{
    [TestCase(typeof(TextField))]
    [TestCase(typeof(TextValidateField))]
    [TestCase(typeof(DateEditor))]
    [TestCase(typeof(TimeEditor))]
    [TestCase(typeof(ProgressBar))]
    [TestCase(typeof(NumericUpDown<int>))]
    [TestCase(typeof(NumericUpDown<decimal>))]
    [TestCase(typeof(SpinnerView), false)]
    [TestCase(typeof(TableView), true, true)]
    public void PropertyListExposesOnlyEditableDimensions(Type type, bool width = true, bool height = false)
    {
        using var view = (View)Activator.CreateInstance(type)!;
        var design = new Design(App, Get10By10View().SourceCode, "control", view);
        var names = design.GetDesignableProperties().Select(p => p.PropertyInfo.Name).ToList();
        Assert.That(names.Contains(nameof(View.Width)), Is.EqualTo(width));
        Assert.That(names.Contains(nameof(View.Height)), Is.EqualTo(height));
        Assert.That(names, Does.Contain(nameof(View.X)));
        Assert.That(names, Does.Contain(nameof(View.Y)));
    }

    [TestCase(typeof(ProgressBar))]
    [TestCase(typeof(TextField))]
    [TestCase(typeof(SpinnerView))]
    public void DraggingOnlyAFixedDimensionPreservesRedo(Type type)
    {
        var root = Get10By10View();
        using var view = (View)Activator.CreateInstance(type)!;
        view.Width = 5;
        view.Height = 1;
        var design = new Design(App, root.SourceCode, "control", view);
        view.Data = design;
        root.View.Add(view);
        var history = OperationManager.Instance;
        history.Do(new SetPropertyOperation(App, design, design.GetDesignableProperty(nameof(View.X))!, view.X, Pos.Absolute(1)));
        history.Undo();
        Assert.That(history.RedoStackSize, Is.EqualTo(1));

        history.Do(new ResizeOperation(App, design, view is SpinnerView ? 8 : 4, 3));

        Assert.That(view.Width, Is.EqualTo(Dim.Absolute(5)));
        Assert.That(view.Height, Is.EqualTo(Dim.Absolute(1)));
        Assert.That(history.UndoStackSize, Is.Zero);
        Assert.That(history.RedoStackSize, Is.EqualTo(1));
        history.Redo();
        Assert.That(view.X, Is.EqualTo(Pos.Absolute(1)));
    }

    [TestCase(typeof(TextField))]
    [TestCase(typeof(ProgressBar))]
    [TestCase(typeof(SpinnerView))]
    [TestCase(typeof(SpinnerView), true)]
    public void PastePreservesControlSize(Type type, bool wideSpinner = false)
    {
        var root = Get10By10View();
        using var view = (View)Activator.CreateInstance(type)!;
        Assert.That(new AddViewOperation(App, view, root, "control").Do(), Is.True);
        view.Width = view is SpinnerView ? 1 : 7;
        view.Height = 1;
        if (wideSpinner)
        {
            ((SpinnerView)view).Style = new SpinnerStyle.SimpleDotsScrolling();
        }

        root.View.LayoutSubViews();
        var expected = view.Frame.Size;
        if (wideSpinner)
        {
            Assert.That(expected.Width, Is.GreaterThan(1));
        }

        new CopyOperation(App, (Design)view.Data!).Do();
        new PasteOperation(App, root).Do();
        root.View.LayoutSubViews();
        var clone = SelectionManager.Instance.Selected.Single().View;
        Assert.That(clone, Is.Not.SameAs(view));
        Assert.That(clone.GetType(), Is.EqualTo(type));
        Assert.That(clone.Frame.Size, Is.EqualTo(expected));
    }

    [Test]
    public void ExistingDesignLoadsExplicitDimensionsEvenWhenTheyAreNoLongerEditable()
    {
        var folder = Directory.CreateTempSubdirectory("tgd-legacy-");
        try
        {
            var file = new FileInfo(Path.Combine(folder.FullName, "Legacy.cs"));
            var root = new ViewToCode(App).GenerateNewView(file, "Samples", typeof(Window));
            using var window = root.View;
            File.WriteAllText(root.SourceCode.DesignerFile.FullName, """
                using Terminal.Gui.Views;
                namespace Samples;
                public partial class Legacy : Window
                {
                    private TextField field;
                    private ProgressBar bar;
                    private SpinnerView spinner;

                    private void InitializeComponent()
                    {
                        field = new TextField { Width = 17, Height = 2, Data = "field" };
                        bar = new ProgressBar { Width = 23, Height = 3, Data = "bar" };
                        spinner = new SpinnerView { Width = 8, Height = 2, Data = "spinner" };
                        Add(field, bar, spinner);
                    }
                }
                """);

            using var loaded = new CodeToView(App, root.SourceCode).CreateInstance().View;
            App.TopRunnableView!.Add(loaded);
            App.TopRunnableView.LayoutSubViews();
            var controls = loaded.GetActualSubviews();
            Assert.That(controls.OfType<TextField>().Single().Frame.Size, Is.EqualTo(new Size(17, 2)));
            Assert.That(controls.OfType<ProgressBar>().Single().Frame.Size, Is.EqualTo(new Size(23, 3)));
            Assert.That(controls.OfType<SpinnerView>().Single().Frame.Size, Is.EqualTo(new Size(8, 2)));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void GeneratedDesignPreservesDimensionsAfterReopening(bool wideSpinner)
    {
        var folder = Directory.CreateTempSubdirectory("tgd-dimensions-");
        try
        {
            var file = new FileInfo(Path.Combine(folder.FullName, "Dimensions.cs"));
            var generator = new ViewToCode(App);
            var root = generator.GenerateNewView(file, "Samples", typeof(Window));
            using var window = root.View;
            var field = ViewFactory.Create<TextField>();
            var bar = ViewFactory.Create<ProgressBar>();
            var spinner = ViewFactory.Create<SpinnerView>();
            new AddViewOperation(App, field, root, "field").Do();
            new AddViewOperation(App, bar, root, "bar").Do();
            new AddViewOperation(App, spinner, root, "spinner").Do();
            field.Width = 17;
            bar.Width = 23;
            if (wideSpinner)
            {
                spinner.Style = new SpinnerStyle.SimpleDotsScrolling();
            }

            generator.GenerateDesignerCs(root, typeof(Window));
            var path = root.SourceCode.DesignerFile.FullName;
            var loaded = new CodeToView(App, root.SourceCode).CreateInstance();
            using var reopened = loaded.View;
            generator.GenerateDesignerCs(loaded, typeof(Window));
            var saved = File.ReadAllText(path);
            Assert.That(saved, Does.Not.Contain("this.field.Height ="));
            Assert.That(saved, Does.Not.Contain("this.bar.Height ="));
            Assert.That(saved, Does.Not.Contain("this.spinner.Width ="));
            Assert.That(saved, Does.Not.Contain("this.spinner.Height ="));

            using var final = new CodeToView(App, root.SourceCode).CreateInstance().View;
            App.TopRunnableView!.Add(final);
            App.TopRunnableView.LayoutSubViews();
            var controls = final.GetActualSubviews();
            Assert.That(controls.OfType<TextField>().Single().Frame.Size, Is.EqualTo(new Size(17, 1)));
            Assert.That(controls.OfType<ProgressBar>().Single().Frame.Size, Is.EqualTo(new Size(23, 1)));
            Assert.That(controls.OfType<SpinnerView>().Single().Frame.Size, Is.EqualTo(new Size(wideSpinner ? 3 : 1, 1)));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
