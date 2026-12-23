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
    /// Tracks focus and design-time appearance for the supplied design.
    /// </summary>
    /// <param name="design">The parent that this class will hold state for.  You
    /// should set it's <see cref="Design.State"/> property to the new instance.
    /// </param>
    public DesignState(Design design)
    {
        this.Design = design;
        this.Design.View.HasFocusChanged += this.Enter;
    }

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

    private bool previewTransparent;

    internal void PrepareChildPreviews(object? sender, DrawEventArgs args)
    {
        var view = this.Design.View;
        // Draw behind the children and leave their stacking order and clipping to Terminal.Gui.
        if (Editor.ShowBorders && view.SubViews.Count > 0 && view.IsBorderlessContainerView())
        {
            this.DrawBorderlessViewFrame(view.Viewport);
        }

        foreach (var child in view.SubViews)
        {
            if (child.Data is Design design)
            {
                design.State.UpdatePreviewTransparency();
            }
        }
    }

    private bool CanOutline(View view) =>
        view.SuperView is { } parent && view.Border.Thickness == Thickness.Empty
        && SelectionManager.Instance.GetSingleSelectionOrNull() != this.Design
        && (SelectionManager.Instance.Selected.Contains(this.Design)
            || view.GetAttributeForRole(VisualRole.Normal).Background == parent.GetAttributeForRole(VisualRole.Normal).Background);

    private void UpdatePreviewTransparency()
    {
        var view = this.Design.View;
        // Leave user-specified transparency alone. Never infer transparency for graphical controls.
        if (!this.previewTransparent && view.ViewportSettings.HasFlag(ViewportSettingsFlags.Transparent))
            return;

        bool emptyTextControl = view switch
        {
            Terminal.Gui.Editor.Editor editor => editor.Document is null or { TextLength: 0 },
            Terminal.Gui.Views.Label or Terminal.Gui.Views.TextField => string.IsNullOrEmpty(view.GetActualText()),
            _ => false
        };
        bool transparent = Editor.ShowBorders && emptyTextControl && this.CanOutline(view);
        if (transparent == this.previewTransparent)
            return;

        this.previewTransparent = transparent;
        view.ViewportSettings = transparent
            ? view.ViewportSettings | ViewportSettingsFlags.Transparent
            : view.ViewportSettings & ~ViewportSettingsFlags.Transparent;
    }

    private bool HasBlankViewport(View view)
    {
        if (this.Design.App.Driver?.Contents is not { } cells)
            return false;

        // A control can draw glyphs or colored cells without setting Text. Inspect only its visible cells.
        var area = view.ViewportToScreen(new Rectangle(Point.Empty, view.Viewport.Size));
        area.Intersect(new Rectangle(0, 0, cells.GetLength(1), cells.GetLength(0)));
        var clip = view.GetClip();
        var background = view.GetAttributeForRole(VisualRole.Normal).Background;
        for (int y = area.Top; y < area.Bottom; y++)
        {
            for (int x = area.Left; x < area.Right; x++)
            {
                if (clip?.Contains(x, y) == false)
                    continue;

                var cell = cells[y, x];
                if (!string.IsNullOrWhiteSpace(cell.Grapheme) || cell.Attribute?.Background != background)
                    return false;
            }
        }

        return true;
    }

    internal void DrawContentComplete(object? sender, DrawEventArgs r)
    {
        if (!Editor.ShowBorders)
            return;

        var view = this.Design.View;
        if (view.SubViews.Count > 0 && view.IsBorderlessContainerView())
            return;

        if (this.Design.IsRoot ? view.IsBorderlessContainerView()
            : this.CanOutline(view) && (this.previewTransparent || this.HasBlankViewport(view)))
        {
            this.DrawBorderlessViewFrame(r.NewViewport);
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
