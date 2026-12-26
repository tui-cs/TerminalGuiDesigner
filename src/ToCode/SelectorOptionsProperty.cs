using Terminal.Gui.Views;

namespace TerminalGuiDesigner.ToCode;

internal sealed record SelectorOption(string Label, int? Value)
{
    public override string ToString() => $"{{Label={Label}, Value={Value?.ToString() ?? "Auto"}}}";
}

// Give the array editor a single snapshot so moving or undoing an option keeps its label and value together.
internal sealed class SelectorOptionsProperty(Design design)
    : Property(design, typeof(SelectorOptionsProperty).GetProperty(nameof(SelectorOptions))!)
{
    private OptionSelector Selector => (OptionSelector)Design.View;

    public List<SelectorOption> SelectorOptions
    {
        get
        {
            var labels = Selector.Labels ?? [];
            var values = Selector.Values ?? [];
            // Terminal.Gui returns the assigned list, but generates a fresh list for Auto.
            bool automatic = !ReferenceEquals(values, Selector.Values);
            return labels.Select((label, index) => new SelectorOption(label,
                !automatic && index < values.Count ? values[index] : null)).ToList();
        }
    }

    public override string GetHumanReadableName() => "Options";

    protected override string GetHumanReadableValue() => $"{Selector.Labels?.Count ?? 0} options";

    public override object GetValue() => SelectorOptions;

    public override void SetValue(object? value)
    {
        var options = (List<SelectorOption>?)value ?? [];
        Selector.Labels = options.Select(option => option.Label).ToArray();
        Selector.Values = options.Any(option => option.Value.HasValue)
            ? options.Select((option, index) => option.Value ?? index).ToArray()
            : null;
    }

    public override void ToCode(CodeDomArgs args)
    {
        new Property(Design, typeof(OptionSelector).GetProperty(nameof(OptionSelector.Labels))!).ToCode(args);
        if (SelectorOptions.Any(option => option.Value.HasValue))
        {
            new Property(Design, typeof(OptionSelector).GetProperty(nameof(OptionSelector.Values))!).ToCode(args);
        }
    }
}
