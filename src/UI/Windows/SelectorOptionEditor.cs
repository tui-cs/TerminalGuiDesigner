using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using TerminalGuiDesigner.ToCode;

namespace TerminalGuiDesigner.UI.Windows;

internal sealed class SelectorOptionEditor : Dialog, IValueGetterDialog
{
    public bool Cancelled { get; private set; } = true;
    public object? ActualResult { get; private set; }

    public SelectorOptionEditor(IApplication app, SelectorOption? option)
    {
        Title = option == null ? "Add Option" : "Edit Option";
        Width = 48;
        Height = 10;

        var label = new TextField { X = 8, Width = Dim.Fill(), Text = option?.Label ?? string.Empty };
        var value = new TextField { X = 8, Y = 2, Width = Dim.Fill(), Text = option?.Value?.ToString() ?? string.Empty };
        var hint = new Label { Y = 3, Text = "Leave blank to use the row index." };
        var ok = new Button { Y = 5, Text = "Ok", IsDefault = true };
        var cancel = new Button { X = Pos.Right(ok) + 2, Y = 5, Text = "Cancel" };

        Add(new Label { Text = "Label:" }, label, new Label { Y = 2, Text = "Value:" }, value, hint, ok, cancel);

        ok.Accepting += (_, e) =>
        {
            e.Handled = true;
            int? number = null;
            if (!string.IsNullOrWhiteSpace(value.Text))
            {
                if (!int.TryParse(value.Text, out int parsed))
                {
                    hint.Text = "Enter a whole number or leave blank.";
                    value.SetFocus();
                    return;
                }

                number = parsed;
            }

            ActualResult = new SelectorOption(label.Text, number);
            Cancelled = false;
            app.RequestStop();
        };
        cancel.Accepting += (_, e) =>
        {
            e.Handled = true;
            app.RequestStop();
        };
    }
}
