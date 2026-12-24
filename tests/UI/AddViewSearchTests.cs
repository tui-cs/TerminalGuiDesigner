using Terminal.Gui.Input;

namespace UnitTests.UI;

[NonParallelizable]
internal class AddViewSearchTests : Tests
{
    [TestCase(false, TestName = "EditorHintAndSelectionSurviveFiltering")]
    [TestCase(true, TestName = "EditorHintAndSelectionSurviveClearingSearch")]
    public void AddEditorAfterSearch(bool clearSearch)
    {
        const string hint = "Editor (Requires Terminal.Gui.Editor nuget package)";
        var root = Get10By10View();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        string? initial = null;
        string? filtered = null;
        string? selected = null;
        int originalCount = 0;

        var timer = App.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
        {
            if (DateTime.UtcNow >= deadline)
            {
                App.RequestStop();
                return false;
            }

            var picker = App.TopRunnableView!;
            var list = picker.SubViews.OfType<ListView>().Single();
            var search = picker.SubViews.OfType<TextField>().Single();
            var rows = list.Source!.ToList().Cast<object>().ToList();
            int index = rows.FindIndex(row => row.ToString() == hint || row.Equals(typeof(Terminal.Gui.Editor.Editor)));
            if (index < 0)
            {
                return true;
            }

            if (initial == null)
            {
                originalCount = rows.Count;
                initial = rows[index].ToString();
                search.Text = "Editor";
                return true;
            }

            // Wait for the asynchronous filter to replace the displayed rows.
            if (filtered == null)
            {
                if (rows.Count >= originalCount)
                {
                    return true;
                }

                filtered = rows[index].ToString();
                if (clearSearch)
                {
                    search.Text = string.Empty;
                    return true;
                }
            }

            if (clearSearch && rows.Count != originalCount)
            {
                return true;
            }

            selected = rows[index].ToString();
            list.SelectedItem = index;
            picker.SubViews.OfType<Button>().Single(b => b.Text == "Add").InvokeCommand(Command.Accept);
            return false;
        });

        try
        {
            Assert.That(new AddViewOperation(App, root).Do(), Is.True);
            Assert.That(SelectionManager.Instance.Selected.Single().View, Is.TypeOf<Terminal.Gui.Editor.Editor>());
            Assert.That(initial, Is.EqualTo(hint));
            Assert.That(selected, Is.EqualTo(hint));
            Assert.That(filtered, Is.EqualTo(hint));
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
