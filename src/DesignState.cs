using System.Text;
using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using TerminalGuiDesigner.UI;

namespace TerminalGuiDesigner;

/// <summary>
/// Describes state based changes and custom callbacks on a <see cref="Design"/>
/// e.g. <see cref="OriginalScheme"/>.
/// </summary>
public class DesignState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DesignState"/> class. Registers
    /// events on the <see cref="Design.View"/> that track entering, redrawing etc
    /// as well as capturing initial state e.g. <see cref="OriginalScheme"/>.
    /// </summary>
    /// <param name="design">The parent that this class will hold state for.  You
    /// should set it's <see cref="Design.State"/> property to the new instance.
    /// </param>
    public DesignState(Design design)
    {
        this.Design = design;
        this.Design.View.DrawComplete += this.DrawContentComplete;
        this.Design.View.HasFocusChanged += this.Enter;
        if (design.View is Terminal.Gui.Editor.Editor editor)
        {
            this.originallyTransparent = editor.ViewportSettings.HasFlag(ViewportSettingsFlags.Transparent);
            editor.ContentChanged += (_, _) => this.UpdateEditorTransparency(editor);
            this.UpdateEditorTransparency(editor);
        }
    }

    private readonly bool originallyTransparent;

    /// <summary>
    /// Gets or Sets the explicitly defined <see cref="Scheme"/> that the user wants for their <see cref="View"/>.
    /// This is what is used when writing to code/showing properties in editor.  This may differ from the
    /// actual color the <see cref="View"/> currently has within the editor (e.g. if it is selected and
    /// has a temporary color indicating it is selected - see <see cref="SelectionManager.SelectedScheme"/>).
    /// </summary>
    public Scheme? OriginalScheme { get; set; }

    /// <summary>
    /// Gets the parent <see cref="Design"/> that this class stores state for.
    /// </summary>
    public Design Design { get; }

    private void Enter(object? sender, HasFocusEventArgs obj)
    {
        // it's not enter
        if (!obj.NewValue)
        {
            return;
        }
        // when tabbing or clicking into this View when nothing complicated is going on (e.g. Ctrl+Click multi select)
        if (SelectionManager.Instance.Selected.Count <= 1)
        {
            // set the selection to the View that has focus
            SelectionManager.Instance.SetSelection(this.Design);
        }
    }

    private bool ShowEditorOutline => this.Design.View is Terminal.Gui.Editor.Editor { Document: null or { TextLength: 0 } }
        && SelectionManager.Instance.GetSingleSelectionOrNull() != this.Design;

    internal void SetSelected(bool selected)
    {
        var view = this.Design.View;
        view.SetScheme(selected ? SelectionManager.Instance.SelectedScheme : this.OriginalScheme);
        if (view is Terminal.Gui.Editor.Editor editor)
        {
            this.UpdateEditorTransparency(editor);
        }
    }

    private void UpdateEditorTransparency(Terminal.Gui.Editor.Editor editor)
    {
        // Let covered controls show through the empty editor without passing mouse clicks through it.
        editor.ViewportSettings = this.originallyTransparent || this.ShowEditorOutline
            ? editor.ViewportSettings | ViewportSettingsFlags.Transparent
            : editor.ViewportSettings & ~ViewportSettingsFlags.Transparent;
    }

    private void DrawContentComplete(object? sender, DrawEventArgs r)
    {
        if (!Editor.ShowBorders)
        {
            return;
        }

        // Keep an empty editor visible against its parent without changing its text or layout.
        if (this.ShowEditorOutline)
        {
            this.DrawBorderlessViewFrame(r.NewViewport);
            return;
        }

        if (this.Design.View.IsBorderlessContainerView())
        {
            this.DrawBorderlessViewFrame(r.NewViewport);

            foreach(var child in this.Design.View.SubViews)
            {
                child.SetNeedsDraw();
                child.Draw(r.DrawContext);
            }
        }
    }

    private void DrawBorderlessViewFrame(Rectangle r)
    {
        bool isSelected = SelectionManager.Instance.Selected.Contains(this.Design);

        var color = isSelected ?
            SelectionManager.Instance.SelectedScheme.Normal :
            this.Design.View.GetScheme().Normal;

        Design.App.Driver!.SetAttribute(color);

        var v = this.Design.View;

        for (int x = 0; x < r.Width; x++)
        {
            for (int y = 0; y < r.Height; y++)
            {
                if (y == 0 || y == r.Height - 1 || x == 0 || x == r.Width - 1)
                {
                    var rune = (y == r.Height - 1 && x == r.Width - 1 && isSelected) ? '╬' : '.';
                    v.AddRune(x, y, new Rune(rune));
                }
            }
        }
    }
}