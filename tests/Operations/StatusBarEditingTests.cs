using TerminalGuiDesigner.Operations.StatusBarOperations;

namespace UnitTests.Operations;

internal class StatusBarEditingTests : Tests
{
    [Test]
    public void HitTestingRespectsLeadingSpaceAndWideCharacters()
    {
        using var bar = new StatusBar();
        Assert.That(bar.ScreenToMenuBarItem(1), Is.Null);
        var first = new Shortcut(Key.F1, "界", null);
        var second = new Shortcut(Key.F2, "Go", null);
        bar.SetShortcuts([first, second]);

        Assert.That(bar.CountShortcuts(), Is.EqualTo(2));
        Assert.That(bar.ScreenToMenuBarItem(0), Is.Null);
        Assert.That(bar.ScreenToMenuBarItem(1), Is.SameAs(first));
        Assert.That(bar.ScreenToMenuBarItem(5), Is.SameAs(first));
        Assert.That(bar.ScreenToMenuBarItem(6), Is.SameAs(second));
        Assert.That(bar.ScreenToMenuBarItem(11), Is.Null);
    }

    [Test]
    public void ImpossibleMovePreventsPartialCompositeEdit()
    {
        var root = Get10By10View();
        using var view = root.View;
        var bar = new StatusBar();
        var item = new Shortcut(Key.F1, "Open", null);
        bar.Add(item);
        new AddViewOperation(App, bar, root, "actions").Do();
        var design = (Design)bar.Data!;
        var edit = new CompositeOperation(App,
            new RenameStatusItemOperation(App, design, item, "Save"),
            new MoveStatusItemOperation(App, design, item, -1));

        Assert.That(edit.IsImpossible, Is.True);
        Assert.That(edit.Do(), Is.False);
        Assert.That(item.Title, Is.EqualTo("Open"));
        Assert.That(bar.GetShortcuts(), Is.EqualTo(new[] { item }));
    }

    [Test]
    public void CompositeEditRestoresBothTitleAndBinding()
    {
        var root = Get10By10View();
        using var view = root.View;
        var bar = new StatusBar();
        var item = new Shortcut(Key.F1, "Open", null);
        bar.Add(item);
        new AddViewOperation(App, bar, root, "actions").Do();
        var design = (Design)bar.Data!;
        var rename = new RenameStatusItemOperation(App, design, item, "Save");
        var rebind = new SetShortcutOperation(App, design, item, Key.F2);
        var edit = new CompositeOperation(App, rename, rebind);
        Assert.That(edit.Operations, Is.EqualTo(new Operation[] { rename, rebind }));
        Assert.That(edit.Do(), Is.True);
        Assert.That(item.Title, Is.EqualTo("Save"));
        Assert.That(item.Key, Is.EqualTo(Key.F2));
        edit.Undo();
        Assert.That(item.Title, Is.EqualTo("Open"));
        Assert.That(item.Key, Is.EqualTo(Key.F1));
        edit.Redo();
        Assert.That(item.Title, Is.EqualTo("Save"));
        Assert.That(item.Key, Is.EqualTo(Key.F2));
    }

    [Test]
    public void AddMoveAndRemoveRestoreShortcutOrderOnUndo()
    {
        var root = Get10By10View();
        using var view = root.View;
        var bar = new StatusBar();
        var first = new Shortcut(Key.F1, "Open", null);
        bar.Add(first);
        new AddViewOperation(App, bar, root, "actions").Do();
        var design = (Design)bar.Data!;
        var add = new AddStatusItemOperation(App, design, "Save");
        Assert.That(add.Do(), Is.True);
        var second = bar.GetShortcuts().Single(s => s.Title == "Save");
        Assert.That(bar.GetShortcuts(), Is.EqualTo(new[] { first, second }));
        var move = new MoveStatusItemOperation(App, design, second, -1);
        Assert.That(move.Do(), Is.True);
        Assert.That(bar.GetShortcuts(), Is.EqualTo(new[] { second, first }));
        var remove = new RemoveStatusItemOperation(App, design, first);
        Assert.That(remove.Do(), Is.True);
        Assert.That(bar.GetShortcuts(), Is.EqualTo(new[] { second }));
        remove.Undo();
        Assert.That(bar.GetShortcuts(), Is.EqualTo(new[] { second, first }));
        move.Undo();
        Assert.That(bar.GetShortcuts(), Is.EqualTo(new[] { first, second }));
        add.Undo();
        Assert.That(bar.GetShortcuts(), Is.EqualTo(new[] { first }));
    }
}
