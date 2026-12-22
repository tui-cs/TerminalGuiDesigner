using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.ViewBase;

namespace TerminalGuiDesigner.Operations;

/// <summary>
/// <see cref="Operation"/> that removes one or more <see cref="Design"/> from their
/// current host containing <see cref="View"/> (effectively deleting them).
/// </summary>
public class DeleteViewOperation : Operation
{
    private readonly Design[] delete;
    private readonly View?[] from;
    private readonly Design[] originalSelection;

    /// <summary>
    /// Views which reference the <see cref="Design"/> being operated on and so would
    /// crash or break if the view were deleted
    /// </summary>
    public Design[] PreventDeleting { get; set; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteViewOperation"/> class.
    /// </summary>
    /// <param name="app">The application instance.</param>
    /// <param name="delete">Wrappers for the <see cref="View"/> you want to delete.</param>
    public DeleteViewOperation(IApplication app, params Design[] delete) : base(app)
    {
        this.delete = delete;
        this.from = delete.Select(d => d.View.SuperView).ToArray();

        this.originalSelection = SelectionManager.Instance.Selected.ToArray();

        foreach (var design in delete)
        {
            // don't delete the root view!
            if (design.IsRoot)
            {
                this.IsImpossible = true;
            }

            // there are view(s) that depend on us (e.g. for positioning)
            // that are not also being deleted themselves
            PreventDeleting = design.GetDependantDesigns().Where(dep => !delete.Contains(dep)).ToArray();
            
            if (PreventDeleting.Length > 0)
            {
                // Prevent deleting - so there are no orphan references from existing Views e.g. Pos.Right(thingIJustDeleted);
                this.IsImpossible = true;
            }
        }
    }

    /// <inheritdoc/>
    protected override void RedoImpl()
    {
        this.Do();
    }

    /// <inheritdoc/>
    protected override void UndoImpl()
    {
        for (int i = 0; i < this.delete.Length; i++)
        {
            this.from[i]?.Add(this.delete[i].View);
        }

        SelectionManager.Instance.ForceSetSelection(this.originalSelection);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return "Delete";
    }

    /// <inheritdoc/>
    protected override bool DoImpl()
    {
        bool removedAny = false;

        for (int i = 0; i < this.delete.Length; i++)
        {
            if (this.from[i] is View parent)
            {
                parent.Remove(this.delete[i].View);
                removedAny = true;
            }
        }

        SelectionManager.Instance.Clear(false);

        return removedAny;
    }
}
