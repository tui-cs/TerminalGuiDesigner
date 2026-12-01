namespace UnitTests;

internal class ShowcaseMenusTests : Tests
{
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
