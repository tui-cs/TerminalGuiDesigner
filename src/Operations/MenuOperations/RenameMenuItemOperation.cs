using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Views;
using TerminalGuiDesigner.ToCode;
using TerminalGuiDesigner.UI.Windows;

namespace TerminalGuiDesigner.Operations.MenuOperations;

/// <summary>
/// Renames a <see cref="MenuItem"/>.  Normally names are automatically
/// generated from the menu item title.  If this operation is
/// used then a user provided name will be used instead.  This name will
/// become the private field of the class being designed when written out
/// to a .Designer.cs file.
/// </summary>
public class RenameMenuItemOperation : MenuItemOperation
{
    private string? originalName;
    private string? newName;

    /// <summary>
    /// Initializes a new instance of the <see cref="RenameMenuItemOperation"/> class.
    /// Note that this operation renames the field name in .Designer.cs not the menu item title.
    /// </summary>
    /// <param name="app">The application instance.</param>
    /// <param name="toRename">The column to choose a new private field name for.</param>
    public RenameMenuItemOperation(IApplication app, MenuItem toRename)
        : base(app, toRename)
    {
        this.originalName = toRename.Data as string;
    }

    /// <inheritdoc/>
    protected override void RedoImpl()
    {
        if (this.OperateOn != null)
        {
            this.OperateOn.Data = this.newName;
        }
    }

    /// <inheritdoc/>
    protected override void UndoImpl()
    {
        if (this.OperateOn != null)
        {
            this.OperateOn.Data = this.originalName;
        }
    }

    /// <inheritdoc/>
    protected override bool DoImpl()
    {
        if (this.OperateOn == null)
        {
            return false;
        }

        // TODO: make this an optional constructor field so it can be unit tested
        if (Modals.GetString(App!, "Menu Item Name", "Name", this.originalName, out string? newName))
        {
            if (string.IsNullOrWhiteSpace(newName))
            {
                return false;
            }

            this.newName = CodeDomArgs.MakeValidFieldName(newName);
            this.OperateOn.Data = this.newName;

            return true;
        }

        return false;
    }
}
