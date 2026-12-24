using System.Text;
using TerminalGuiDesigner.UI.Windows;

namespace UnitTests.UI;

internal class PropertyEditorTests : Tests
{
    private static void Press(View dialog, string caption)
    {
        dialog.SubViews.OfType<Button>().Single(b => b.Text == caption).InvokeCommand(Command.Accept);
    }

    [TestCase("absolute", 7)]
    [TestCase("percent", 40)]
    [TestCase("fill", 3)]
    [TestCase("auto", 0)]
    public void DimensionPreservesModeAndOffset(string mode, int value)
    {
        var design = Get10By10View();
        using var root = design.View;
        var dimension = mode switch
        {
            "absolute" => Dim.Absolute(value),
            "percent" => Dim.Percent(value) + 2,
            "fill" => Dim.Fill(value),
            _ => Dim.Auto()
        };
        using var dialog = new DimEditor(App, design, dimension);
        Assert.That(dialog.Cancelled, Is.True);
        Assert.That(dialog.SubViews.OfType<TextField>().Count(f => f.Visible),
            Is.EqualTo(mode switch { "auto" => 0, "percent" => 2, _ => 1 }));
        Press(dialog, "Ok");
        Assert.That(dialog.Cancelled, Is.False);
        Assert.That(dialog.ActualResult, Is.EqualTo(dimension));
    }

    [Test]
    public void ChangingDimensionModeExposesOnlyApplicableFields()
    {
        var design = Get10By10View();
        using var root = design.View;
        using var dialog = new DimEditor(App, design, Dim.Absolute(5));
        var mode = dialog.SubViews.OfType<OptionSelector>().Single();
        var fields = dialog.SubViews.OfType<TextField>().ToArray();
        mode.Value = 3;
        Assert.That(fields.All(f => !f.Visible), Is.True);
        mode.Value = 1;
        Assert.That(fields.All(f => f.Visible), Is.True);
        fields[0].Text = "35";
        fields[1].Text = "-2";
        Press(dialog, "Ok");
        Assert.That(dialog.ActualResult, Is.EqualTo(Dim.Percent(35) + -2));
    }

    [TestCase("absolute")]
    [TestCase("percent")]
    [TestCase("relative")]
    [TestCase("center")]
    [TestCase("anchor")]
    public void PositionPreservesReferenceAndOffset(string mode)
    {
        var root = Get10By10View();
        using var view = root.View;
        var anchor = new Label();
        var target = new Label();
        new AddViewOperation(App, anchor, root, "anchor").Do();
        new AddViewOperation(App, target, root, "target").Do();
        var position = mode switch
        {
            "absolute" => Pos.Absolute(7),
            "percent" => Pos.Percent(25) + 3,
            "relative" => Pos.Right(anchor) + 1,
            "center" => Pos.Center() + 2,
            _ => Pos.AnchorEnd(4)
        };
        using var dialog = new PosEditor(App, (Design)target.Data!, position);
        Press(dialog, "Ok");
        Assert.That(dialog.Cancelled, Is.False);
        Assert.That(dialog.ActualResult, Is.EqualTo(position));
    }

    [Test]
    public void ArrayReorderingAndDeletionLeaveInputUntouched()
    {
        var design = Get10By10View();
        using var root = design.View;
        string[] input = ["one", "two", "three"];
        using var dialog = new ArrayEditor(App, design, typeof(string), input);
        var list = dialog.SubViews.OfType<FrameView>().Single().SubViews.OfType<ListView>().Single();
        list.SelectedItem = 0;
        Press(dialog, "Move Up");
        Assert.That(dialog.ResultAsList, Is.EqualTo(input));
        Press(dialog, "Move Down");
        Assert.That(dialog.ResultAsList, Is.EqualTo(new[] { "two", "one", "three" }));
        Assert.That(list.SelectedItem, Is.EqualTo(1));
        Press(dialog, "Move Up");
        Assert.That(dialog.ResultAsList, Is.EqualTo(input));
        Press(dialog, "Delete");
        Assert.That(dialog.ResultAsList, Is.EqualTo(new[] { "two", "three" }));
        Press(dialog, "Ok");
        Assert.That(dialog.Cancelled, Is.False);
        Assert.That(dialog.ActualResult, Is.EqualTo(new[] { "two", "three" }));
        Assert.That(input, Is.EqualTo(new[] { "one", "two", "three" }));
    }

    [Test]
    public void CancellingSizeEditPreservesOriginalDimensions()
    {
        var original = new Size(12, 8);
        using var dialog = new SizeEditor(App, original);
        dialog.SubViews.OfType<TextField>().First().Text = "99";
        Press(dialog, "Cancel");
        Assert.That(dialog.Cancelled, Is.True);
        Assert.That(dialog.ActualResult, Is.EqualTo(original));
    }

    [Test]
    public void SizeUsesEditedDimensions()
    {
        using var dialog = new SizeEditor(App, new Size(12, 8));
        var fields = dialog.SubViews.OfType<TextField>().ToArray();
        Assert.That(fields.Select(f => f.Text), Is.EqualTo(new[] { "12", "8" }));
        fields[0].Text = "24";
        Press(dialog, "Ok");
        Assert.That(dialog.Cancelled, Is.False);
        Assert.That(dialog.ActualResult, Is.EqualTo(new Size(24, 8)));
    }

    [Test]
    public void PointAcceptsNegativeCoordinates()
    {
        using var dialog = new PointEditor(App, 3, 5);
        var fields = dialog.SubViews.OfType<TextField>().ToArray();
        fields[1].Text = "-4";
        Press(dialog, "Ok");
        Assert.That(dialog.Cancelled, Is.False);
        Assert.That(dialog.ActualResult, Is.EqualTo(new PointF(3, -4)));
    }

    [TestCase(typeof(int), 42)]
    [TestCase(typeof(string), "blue")]
    public void RangeOptionPreservesTypedDataAndUnicodeAbbreviation(Type type, object data)
    {
        var symbol = new Rune(0x1F431);
        object option = type == typeof(int)
            ? new LinearRangeOption<int>("Cat", symbol, (int)data)
            : new LinearRangeOption<string>("Cat", symbol, (string)data);
        using var dialog = new SliderOptionEditor(App, type, option);
        var legend = dialog.SubViews.OfType<TextField>().Single(f => f.Text == "Cat");
        legend.Text = "Kitten";
        Press(dialog, "Ok");
        Assert.That(dialog.Cancelled, Is.False);
        Assert.That(dialog.ActualResult, Is.Not.SameAs(option));
        Assert.That(dialog.ActualResult, Has.Property("Legend").EqualTo("Kitten"));
        Assert.That(dialog.ActualResult, Has.Property("LegendAbbr").EqualTo(symbol));
        Assert.That(dialog.ActualResult, Has.Property("Data").EqualTo(data));
    }
}
