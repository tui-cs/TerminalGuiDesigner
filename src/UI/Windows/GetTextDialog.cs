using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace TerminalGuiDesigner.UI.Windows;

/// <summary>
/// Popup prompting user to enter some text.
/// </summary>
internal class GetTextDialog
{
    private readonly IApplication app;
    private readonly DialogArgs args;
    private readonly string? initialValue;
    private readonly Window win;
    private readonly Terminal.Gui.Editor.Editor editor;
    private bool okClicked = false;
    private static CheckState lastKnownEnableNewlines = CheckState.UnChecked;
    private bool? multiLineChecked;

    public GetTextDialog(IApplication app, DialogArgs args, string? initialValue)
    {
        this.app = app;
        this.args = args;
        this.initialValue = initialValue;

        this.win = new Window()
        {
            Title = this.args.WindowTitle ?? string.Empty,
            X = 0,
            Y = 0,
        };

        var description = new Label
        {
            Text = this.args.TaskDescription ?? string.Empty,
            Y = 0,
        };

        this.win.Add(description);

        var entryLabel = new Label
        {
            Text = this.args.EntryLabel ?? string.Empty,
            Y = Pos.Bottom(description),
        };

        this.win.Add(entryLabel);

        this.editor = new Terminal.Gui.Editor.Editor()
        {
            X = 1,
            Y = Pos.Bottom(entryLabel),
            Height = Dim.Fill(2),
            Width = Dim.Fill(2),
            Text = this.initialValue ?? string.Empty,
            Multiline = args.MultiLine,
        };
        this.editor.KeyBindings.Remove(Key.Tab);
        this.editor.KeyBindings.Remove(Key.Tab.WithShift);
        this.editor.KeyDown += this.EditorKeyPress;


        this.win.Add(this.editor);

        if (args.MultiLine)
        {
            SetupMultiLineForced();
        }
        else
        if (args.ToggleableMultiLine)
        {
            SetupMultiLineOptional();
        }

        // No longer supported? 
        // this.editor.CursorPosition = new(0, 0);

        // make it easier for user to replace this text with something else
        // by directly selecting it all so next keypress replaces text
        this.editor.SelectAll();

        var btnOk = new Button()
        {
            Text = "Ok",
            X = 0,
            Y = Pos.Bottom(this.editor),
            IsDefault = !this.args.MultiLine,
        };
        btnOk.Accepting += (s, e) =>
        {
            e.Handled = true;
            this.Accept();
        };

        var btnCancel = new Button()
        {
            Text = "Cancel",
            X = Pos.Right(btnOk),
            Y = Pos.Bottom(this.editor),
            IsDefault = false,
        };
        btnCancel.Accepting += (s, e) =>
        {
            e.Handled = true;
            this.okClicked = false;
            app.RequestStop();
        };

        var btnClear = new Button()
        {
            Text = "Clear",
            X = Pos.Right(btnCancel),
            Y = Pos.Bottom(this.editor),
        };
        btnClear.Accepting += (s, e) =>
        {
            e.Handled = true;
            this.editor.Text = string.Empty;
        };

        this.win.Add(btnOk);
        this.win.Add(btnCancel);
        this.win.Add(btnClear);
    }

    private void SetupMultiLineForced()
    {
        var cbMultiLine = new CheckBox()
        {
            Text = "Enable Newlines",
            X = Pos.AnchorEnd(),
            Value = CheckState.Checked,
            Enabled = false
        };
        win.Add(cbMultiLine);
    }

    private void SetupMultiLineOptional()
    {
        // Initial state
        SetEnableNewlines();

        var cbMultiLine = new CheckBox()
        {
            Text = "Enable Newlines",
            X = Pos.AnchorEnd(),
            Value = lastKnownEnableNewlines
        };
        cbMultiLine.ValueChanged += (s, e) =>
        {
            SetEnableNewlines(e.NewValue);
        };
        win.Add(cbMultiLine);
    }

    private void SetEnableNewlines()
    {
       SetEnableNewlines(lastKnownEnableNewlines);
    }

    private void SetEnableNewlines(CheckState newValue)
    {
        lastKnownEnableNewlines = newValue;
        multiLineChecked = editor.Multiline = newValue == CheckState.Checked;
    }

    public string? ResultText { get; set; }

    public bool ShowDialog()
    {
        app.Run(this.win);

        return this.okClicked;
    }

    private void Accept()
    {
        this.okClicked = true;
        this.ResultText = this.editor.Text.ToString();
        app.RequestStop();
    }

    private void EditorKeyPress(object? sender, Key key)
    {
        if (key == Key.Enter && !IsMultiLine())
        {
            this.Accept();
            key.Handled = true;
        }
    }

    private bool IsMultiLine()
    {
        return this.args.MultiLine || (multiLineChecked ?? false);
    }
}
