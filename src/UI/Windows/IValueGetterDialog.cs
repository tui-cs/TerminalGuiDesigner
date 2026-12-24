namespace TerminalGuiDesigner.UI.Windows;

/// <summary>Provides the result of a property editor dialog.</summary>
public interface IValueGetterDialog
{
    /// <summary>Gets the value chosen in the dialog.</summary>
    public object? ActualResult { get; }
    /// <summary>Gets whether the user cancelled the edit.</summary>
    public bool Cancelled { get; }
}