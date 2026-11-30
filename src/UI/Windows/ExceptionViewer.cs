using System.Text.RegularExpressions;
using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace TerminalGuiDesigner.UI.Windows;

/// <summary>
/// Popup dialog that shows an <see cref="Exception"/> including toggle for <see cref="Exception.StackTrace"/>.
/// </summary>
public class ExceptionViewer
{
    /// <summary>
    /// Launches a new modal instance of <see cref="ExceptionViewer"/> showing <paramref name="exception"/>.
    /// </summary>
    /// <param name="app"></param>
    /// <param name="errorText">Message that describes what was going on when <paramref name="exception"/>
    ///     occurred (e.g. "Could not open file x").</param>
    /// <param name="exception"><see cref="Exception"/> to show.</param>
    public static void ShowException(IApplication app, string errorText, Exception exception)
    {
        Logging.Critical(errorText + exception);
        var msg = GetExceptionText(errorText, exception, false);

        var editor = new Terminal.Gui.Editor.Editor()
        {
            Text = msg,
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill() - 2,
            ReadOnly = true,
        };
        editor.KeyBindings.Remove(Key.Tab);
        editor.KeyBindings.Remove(Key.Tab.WithShift);

        bool toggleStack = true;

        var btnOk = new Button()
        {
            Text = "Ok",
            IsDefault = true
        };

        btnOk.Accepting += (s, e) =>
        {
            e.Handled = true;
            app.RequestStop();
        };
        var btnStack = new Button()
        {
            Text = "Stack"
        };
        btnStack.Accepting += (s, e) =>
        {
            e.Handled = true;
            // flip between stack / no stack
            editor.Text = GetExceptionText(errorText, exception, toggleStack);
            editor.SetNeedsDraw();
            toggleStack = !toggleStack;
        };

        var dlg = new Dialog()
        {
            Title = "Error",
            X = Pos.Percent(10),
            Y = Pos.Percent(10),
            Width = Dim.Percent(80),
            Height = Dim.Percent(80),
            Buttons = new[] { btnOk, btnStack }
        };
        dlg.Add(editor);

        app.Run(dlg);
    }

    private static string GetExceptionText(string errorText, Exception exception, bool includeStackTrace)
    {
        return Wrap(errorText + "\n" + ExceptionHelper.ExceptionToListOfInnerMessages(exception, includeStackTrace), 76);
    }

    private static string Wrap(string longString, int width)
    {
        return string.Join("\n", Regex.Matches(longString, ".{1," + width + "}").Select(m => m.Value).ToArray());
    }
}
