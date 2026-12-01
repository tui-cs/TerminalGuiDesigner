namespace UnitTests;

internal class ShowcaseMenusTests : Tests
{
    [TestCase("_New", "Project/Solution...", "_New->Project/Solution...")]
    [TestCase("_Open", "Project/Solution...", "_Open->Project/Solution...")]
    [TestCase("A_dd", "New Project...", "A_dd->New Project...")]
    [TestCase("Clon_e Repository...", null, "Clon_e Repository...")]
    public void ActionedMenuDisplaysTheSelectedItemPath(string parent, string? leaf, string expected)
    {
        using var menus = new Showcase.Menus();
        var bar = menus.SubViews.OfType<MenuBar>().Single();
        var file = bar.SubViews.OfType<MenuBarItem>().Single(item => item.Title == "_File");
        var item = file.GetMenuItems(out _).Single(item => item.Title == parent);
        if (leaf != null)
        {
            item = item.GetMenuItems(out _).Single(child => child.Title == leaf);
        }

        Assert.That(item.Action, Is.Not.Null);
        item.Action!.Invoke();

        var label = menus.SubViews.OfType<Label>().Single(view => Equals(view.Data, "lblActionedMenu"));
        Assert.That(label.Text, Is.EqualTo("Actioned Menu: " + expected));
    }

    [Test]
    public void MenuShortcutsLeaveEscapeAvailableForDialogDismissal()
    {
        using var menus = new Showcase.Menus();
        var menuBar = menus.SubViews.OfType<MenuBar>().Single();
        var menuItems = menuBar.SubViews.OfType<MenuBarItem>()
            .SelectMany(item => item.GetMenuItems(out _))
            .ToArray();
        var commandPalette = menuItems.Single(item => item.Title == "Command Palette...");

        Assert.Multiple(() =>
        {
            Assert.That(menuItems.Where(item => item.BindKeyToApplication && item.Key == Key.Esc), Is.Empty);
            Assert.That(commandPalette.BindKeyToApplication, Is.True);
            Assert.That(commandPalette.Key, Is.EqualTo(new Key("P, CtrlMask, ShiftMask")));
        });
    }
}
