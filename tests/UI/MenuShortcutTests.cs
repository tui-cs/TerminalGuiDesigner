namespace UnitTests.UI;

[NonParallelizable]
internal class MenuShortcutTests : Tests
{
    private MenuBarItem OpenMenu(Design root, MenuItem selected)
    {
        var bar = ViewFactory.Create<MenuBar>();
        var heading = bar.SubViews.OfType<MenuBarItem>().Single();
        heading.PopoverMenu = new PopoverMenu([new MenuItem { Title = "First" }, selected, new MenuItem { Title = "Last" }]);
        Assert.That(new AddViewOperation(App, bar, root, "menuBar").Do(), Is.True);
        App.TopRunnableView!.LayoutSubViews();
        Assert.That(selected.OpenAndSelect(true), Is.True);
        Assert.That(MenuTracker.GetFocusedMenuItemIfAny(App), Is.SameAs(selected));
        return heading;
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ShiftArrowMovesMenuItemOnePlace(bool up)
    {
        var root = Get10By10View();
        using var view = root.View;
        var item = new MenuItem { Title = "Middle" };
        var heading = OpenMenu(root, item);
        var keyboard = new KeyboardManager(App, new KeyMap());
        var key = up ? Key.CursorUp.WithShift : Key.CursorDown.WithShift;

        keyboard.HandleKey(item, key);

        Assert.That(heading.GetMenuItems(out _).Select(child => child.Title),
            Is.EqualTo(up ? new[] { "Middle", "First", "Last" } : new[] { "First", "Last", "Middle" }));
        Assert.That(key, Is.EqualTo(up ? Key.CursorUp : Key.CursorDown));
    }

    [Test]
    public void ShiftRightNestsItemUnderPreviousSibling()
    {
        var root = Get10By10View();
        using var view = root.View;
        var item = new MenuItem { Title = "Child" };
        var heading = OpenMenu(root, item);
        var parent = heading.GetMenuItems(out _).First();
        var keyboard = new KeyboardManager(App, new KeyMap());

        keyboard.HandleKey(item, Key.CursorRight.WithShift);

        Assert.That(heading.GetMenuItems(out _), Does.Not.Contain(item));
        Assert.That(parent.GetMenuItems(out _).Single(), Is.SameAs(item));
        OperationManager.Instance.Undo();
        Assert.That(heading.GetMenuItems(out _)[1], Is.SameAs(item));
        OperationManager.Instance.Redo();
        Assert.That(parent.GetMenuItems(out _).Single(), Is.SameAs(item));
    }

    [TestCase("Save file", "Ok", "saveFile")]
    [TestCase(" ", "Ok", "original")]
    [TestCase("Save file", "Cancel", "original")]
    public void RenameChangesGeneratedFieldOnly(string text, string button, string expected)
    {
        var root = Get10By10View();
        using var view = root.View;
        var item = new MenuItem { Title = "Save", Data = "original" };
        OpenMenu(root, item);
        var keyboard = new KeyboardManager(App, new KeyMap());
        App.AddTimeout(TimeSpan.FromSeconds(10), () =>
        {
            App.RequestStop();
            Assert.Fail("Rename dialog did not close.");
            return false;
        });
        App.AddTimeout(TimeSpan.FromMilliseconds(10), () =>
        {
            var controls = App.TopRunnableView!.SubViews;
            controls.OfType<Terminal.Gui.Editor.Editor>().Single().Text = text;
            controls.OfType<Button>().Single(b => b.Text == button).InvokeCommand(Command.Accept);
            return false;
        });

        Assert.That(keyboard.HandleKey(item, Key.R.WithCtrl), Is.True);
        Assert.That(item.Title, Is.EqualTo("Save"));
        Assert.That(item.Data, Is.EqualTo(expected));
        Assert.That(OperationManager.Instance.UndoStackSize, Is.EqualTo(expected == "original" ? 0 : 1));
        if (expected != "original")
        {
            OperationManager.Instance.Undo();
            Assert.That(item.Data, Is.EqualTo("original"));
            OperationManager.Instance.Redo();
            Assert.That(item.Data, Is.EqualTo(expected));
        }
    }

    [TestCase(" as", true)]
    [TestCase("  ", false)]
    [TestCase("two\nlines", false)]
    [TestCase("two\rlines", false)]
    public void PasteAppendsOnlySimpleMenuText(string text, bool accepted)
    {
        var root = Get10By10View();
        using var view = root.View;
        var item = new MenuItem { Title = "Save" };
        OpenMenu(root, item);
        Assert.That(App.Driver!.Clipboard!.TrySetClipboardData(text), Is.True);
        var keyboard = new KeyboardManager(App, new KeyMap());

        keyboard.HandleKey(item, Key.V.WithCtrl);

        Assert.That(item.Title, Is.EqualTo(accepted ? "Save as" : "Save"));
        Assert.That(OperationManager.Instance.UndoStackSize, Is.EqualTo(accepted ? 1 : 0));
        if (accepted)
        {
            OperationManager.Instance.Undo();
            Assert.That(item.Title, Is.EqualTo("Save"));
        }
    }
}
