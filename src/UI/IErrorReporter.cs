namespace TerminalGuiDesigner.UI;

/// <summary>Reports errors raised by designer operations.</summary>
public interface IErrorReporter
{
    /// <summary>Lists the views that depend on the view being edited.</summary>
    public void ShowErrorThatViewIsUsedByOthers(Design[] usedBy);
}