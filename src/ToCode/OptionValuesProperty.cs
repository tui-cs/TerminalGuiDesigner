using Terminal.Gui.Views;

namespace TerminalGuiDesigner.ToCode;

internal sealed class OptionValuesProperty(Design design)
    : Property(design, typeof(OptionSelector).GetProperty(nameof(OptionSelector.Values))!)
{
    private OptionSelector Selector => (OptionSelector)Design.View;

    // The default getter returns a list. The array editor and undo history need a snapshot.
    public override object? GetValue() => Selector.Values?.ToArray();

    private static bool IsAutomatic(OptionSelector selector, IReadOnlyList<int>? values) =>
        values == null || values.SequenceEqual(Enumerable.Range(0, selector.Labels?.Count ?? 0));

    internal static bool CountsMatch(Property property, object? value)
    {
        if (property.DeclaringObject is not OptionSelector selector)
            return true;

        if (property is OptionValuesProperty && value is IReadOnlyList<int> values)
            return values.Count == 0 || values.Count == selector.Labels?.Count;

        if (property.PropertyInfo.Name == nameof(OptionSelector.Labels) && !IsAutomatic(selector, selector.Values))
            return value is IReadOnlyList<string> labels && labels.Count == selector.Values?.Count;

        return true;
    }

    public override void SetValue(object? value)
    {
        var values = (IReadOnlyList<int>?)value;
        base.SetValue(values is { Count: 0 } || IsAutomatic(Selector, values) ? null : values);
    }

    public override void ToCode(CodeDomArgs args)
    {
        // Keep default numbering tied to the labels after reloading the design.
        if (!IsAutomatic(Selector, Selector.Values))
        {
            base.ToCode(args);
        }
    }
}
