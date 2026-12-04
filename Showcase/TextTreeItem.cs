namespace Showcase;

/// <summary>A sample tree item that lazily creates two children.</summary>
internal sealed class TextTreeItem
{
    private readonly string name = Guid.NewGuid().ToString();

    public Lazy<IEnumerable<TextTreeItem>> Children { get; } =
        new(() => [new TextTreeItem(), new TextTreeItem()]);

    public override string ToString() => name;
}
