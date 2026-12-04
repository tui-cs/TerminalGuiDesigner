using TerminalGuiDesigner.UI.Windows;

namespace UnitTests;

internal class ChoicesDialogTests : Tests
{
    [Test]
    public void EscapeDismissesSavePromptWithoutSelectingSave()
    {
        App.AddTimeout(TimeSpan.Zero, () =>
        {
            App.Keyboard.RaiseKeyDownEvent(Key.Esc);
            return false;
        });

        var result = ChoicesDialog.Query(App, "Unsaved Changes", "Save changes?", "Save", "Don't Save", "Cancel");
        Assert.That(result, Is.EqualTo(-1));
    }

    [Test]
    public void EscapeDoesNotConfirmAnAction()
    {
        App.AddTimeout(TimeSpan.Zero, () =>
        {
            App.Keyboard.RaiseKeyDownEvent(Key.Esc);
            return false;
        });

        Assert.That(ChoicesDialog.Confirm(App, "Confirm", "Continue?"), Is.False);
    }

    [Test]
    public void ExplicitlyAcceptingSaveReturnsSaveChoice()
    {
        App.AddTimeout(TimeSpan.Zero, () =>
        {
            App.Keyboard.RaiseKeyDownEvent(Key.Enter);
            return false;
        });

        var result = ChoicesDialog.Query(App, "Unsaved Changes", "Save changes?", "Save", "Don't Save", "Cancel");
        Assert.That(result, Is.Zero);
    }
}
