using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using TerminalGuiDesigner.Operations;

namespace TerminalGuiDesigner.UI;

/// <summary>
/// Manages responding to root mouse e.g. by
/// dragging <see cref="Design"/> around and/or resizing.
/// </summary>
public class MouseManager
{
    private readonly IApplication app;
    private DragOperation? dragOperation = null;
    private ResizeOperation? resizeOperation = null;

    /// <summary>
    /// If the user is dragging a selection box then this is the current area
    /// that is being pulled over or null if no multi select is underway.
    /// </summary>
    private Point? selectionStart = null;
    private Point? selectionEnd = null;

    public MouseManager(IApplication app)
    {
        this.app = app;
    }

    /// <summary>
    /// Gets the container that 'drag a box' selection is occurring in (if any).
    /// See also <see cref="SelectionBox"/>.
    /// </summary>
    private View? selectionContainer;

    /// <summary>
    /// Gets the current 'drag a box' selection area that is ongoing (if any).
    /// </summary>
    public Rectangle? SelectionBox => RectExtensions.FromBetweenPoints(this.selectionStart, this.selectionEnd);

    /// <summary>
    /// Set to report impossible commands as they are executed i.e. to give info
    /// to user about why operation failed etc.
    /// </summary>
    public IErrorReporter? ErrorReporter;

    /// <summary>
    /// Responds to <see cref="Application.MouseEventArgs"/>(by changing a 'drag a box' selection area
    /// or starting a resize etc).
    /// </summary>
    /// <param name="m">The <see cref="MouseEventArgs"/> reported by <see cref="Application.MouseEventArgs"/>.</param>
    /// <param name="viewBeingEdited">The root <see cref="Design"/> that is open in the <see cref="Editor"/>.</param>
    public void HandleMouse(Mouse m, Design viewBeingEdited)
    {
        // start dragging
        if (m.Flags.HasFlag(MouseFlags.LeftButtonPressed)
            && this.resizeOperation == null && this.dragOperation == null && this.selectionStart == null)
        {
            View? drag = viewBeingEdited.View.HitTest(app, m, out bool isBorder, out bool isLowerRight);

            // if user is ctrl+click
            if (m.Flags.HasFlag(MouseFlags.Ctrl) && drag != null)
            {
                // then add or remove the clicked item from the group selection
                var addOrRemove = drag.GetNearestDesign();
                var selection = SelectionManager.Instance.Selected.ToList();

                if (addOrRemove != null && selection.Any())
                {
                    if (selection.Contains(addOrRemove))
                    {
                        selection.Remove(addOrRemove);
                    }
                    else
                    {
                        selection.Add(addOrRemove);
                    }

                    SelectionManager.Instance.ForceSetSelection(selection.ToArray());
                    return;
                }
            }

            // Clicking empty space can clear selection without changing keyboard focus.
            if (drag is Terminal.Gui.Editor.Editor { HasFocus: true, Data: Design focusedEditor }
                && SelectionManager.Instance.Selected.Count == 0)
            {
                SelectionManager.Instance.SetSelection(focusedEditor);
            }

            // if mousing down in empty space
            if (drag != null && drag.IsContainerView() && !isLowerRight && !isBorder)
            {
                // start dragging a selection box
                this.selectionContainer = drag;
                this.selectionStart = m.Position;
            }

            // if nothing is going on yet
            if (drag != null && drag.Data is Design design && drag.SuperView != null
             && this.resizeOperation == null && this.dragOperation == null && this.selectionStart == null)
            {
                var parent = drag.SuperView;

                var dest = parent.ScreenToViewport(m.Position ?? Point.Empty);

                if (isLowerRight)
                {
                    this.resizeOperation = new ResizeOperation(this.app, design, dest.X, dest.Y);
                }
                else
                {
                    var multiSelected = SelectionManager.Instance.Selected.ToArray();

                    // if user is click and drag moving a single view
                    // in a multi selection.
                    if (multiSelected.Contains(design))
                    {
                        // drag all the views at once
                        this.dragOperation = new DragOperation(
                            this.app,
                            design,
                            dest.X,
                            dest.Y,
                            multiSelected.Except(new[] { design }).ToArray());
                    }
                    else
                    {
                        // else drag only the non selected one
                        this.dragOperation = new DragOperation(this.app, design, dest.X, dest.Y, new Design[0]);
                    }

                    // don't begin an impossible drag!
                    if (this.dragOperation.IsImpossible)
                    {
                        this.dragOperation = null;
                    }
                }
            }
        }

        // continue dragging a selection box
        if (m.Flags.HasFlag(MouseFlags.LeftButtonPressed) && this.selectionStart != null)
        {
            // move selection box to new mouse position
            this.selectionEnd = m.Position;
            viewBeingEdited.View.SetNeedsDraw();
            return;
        }

        // continue dragging a view
        if (m.Flags.HasFlag(MouseFlags.LeftButtonPressed) && this.dragOperation?.BeingDragged.View?.SuperView != null && m.Position.HasValue)
        {
            var dest = this.dragOperation?.BeingDragged.View.SuperView.ScreenToViewport(m.Position.Value);

            if (dest != null && this.dragOperation != null)
            {
                this.dragOperation.ContinueDrag(dest.Value);
                viewBeingEdited.View.SetNeedsDraw();
                // BUG: Method is gone, will this functionality work still without it?
                // Application.DoEvents();
            }
        }

        // continue resizing
        if (m.Flags.HasFlag(MouseFlags.LeftButtonPressed)
            && this.resizeOperation != null
            && this.resizeOperation.BeingResized.View.SuperView != null
            && m.Position.HasValue)
        {
            var dest = this.resizeOperation.BeingResized.View.SuperView.ScreenToViewport(m.Position.Value);

            this.resizeOperation.ContinueResize(dest);

            viewBeingEdited.View.SetNeedsDraw();
            // BUG: Method is gone, will this functionality work still without it?
            // Application.DoEvents();
        }

        // end things (because mouse released)
        if (!m.Flags.HasFlag(MouseFlags.LeftButtonPressed))
        {
            // end selection box
            if (this.selectionStart != null && this.SelectionBox != null && this.selectionContainer != null)
            {
                SelectionManager.Instance.SetSelection(
                    this.selectionContainer.GetActualSubviews()
                    .Where(v => v.IntersectsScreenRect(this.SelectionBox.Value))
                    .Select(v => v.GetNearestDesign())
                    .Where(d => d != null && !d.IsRoot)
                    .Cast<Design>()
                    .ToArray());

                this.selectionStart = null;
                this.selectionEnd = null;
                this.selectionContainer = null;
                viewBeingEdited.View.SetNeedsDraw();
                // BUG: Method is gone, will this functionality work still without it?
                // Application.DoEvents();
            }

            // end dragging
            if (this.dragOperation != null)
            {
                // see if we are dragging into a new container
                var dropInto = viewBeingEdited.View.HitTest(app, m, out _, out _, this.dragOperation.BeingDragged.View);

                // TODO: this is quite hacky workaround for dropping on things like TabView top row.  Need
                // a better solution to this.

                // HitTest might return a sub-control (e.g. TabView top row tabs)
                // So grab the nearest user designable view.  That's probably what
                // they want to move into anyway.
                var into = dropInto?.GetNearestDesign();

                var drag = this.dragOperation;
                this.dragOperation = null;
                drag.DropInto = into?.View;

                if (drag.IsImpossible && drag.PreventDrag.Any())
                {
                    ErrorReporter?.ShowErrorThatViewIsUsedByOthers(drag.PreventDrag);
                    drag.Abandon();
                }

                OperationManager.Instance.Do(drag);
            }

            // end resize
            if (this.resizeOperation != null)
            {
                // end resize
                OperationManager.Instance.Do(this.resizeOperation);
                this.resizeOperation = null;
            }
        }
    }
}
