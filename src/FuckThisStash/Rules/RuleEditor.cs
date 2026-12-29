namespace FuckThisStash.Rules;

/// <summary>Changes a rule by ticking categories and items, and keeps the shown states up to date.</summary>
/// <remarks>Only differences to the surrounding category are stored, so a rule stays small and covers new items too.</remarks>
internal sealed class RuleEditor
{
    private readonly CategoryNode _root;

    internal RuleEditor(CategoryNode root, ContainerRule rule)
    {
        _root = root;
        Rule = rule;
        Refresh();
    }

    internal ContainerRule Rule { get; private set; }

    /// <summary>Continues with another rule, for example a pasted one.</summary>
    internal void Replace(ContainerRule rule)
    {
        Rule = rule;
        Refresh();
    }

    /// <summary>Allows the targets of the line unless they are all allowed completely already; then they are forbidden.</summary>
    internal void Toggle(ListedNode line)
    {
        var allowed = line.State != CheckState.On;
        foreach (var node in line.Targets) Change(node, allowed);
        Refresh();
    }

    internal void Set(CategoryNode node, bool allowed)
    {
        Change(node, allowed);
        Refresh();
    }

    private void Change(CategoryNode node, bool allowed)
    {
        if (node == _root)
        {
            Rule.Categories.Clear();
            Rule.Items.Clear();
            Rule.AllowByDefault = allowed;
        }
        else
        {
            Clear(node);
            if (Inherited(node) != allowed) (node.IsItem ? Rule.Items : Rule.Categories)[node.Id] = allowed;
        }
    }

    private void Refresh() => Refresh(_root, Rule.AllowByDefault);

    private void Refresh(CategoryNode node, bool inherited)
    {
        var allowed = node == _root ? inherited : Own(node) ?? inherited;
        if (node.IsItem)
        {
            node.State = allowed ? CheckState.On : CheckState.Off;
            return;
        }

        CheckState? state = null;
        foreach (var child in node.Children)
        {
            Refresh(child, allowed);
            state = state == null || state == child.State ? child.State : CheckState.Mixed;
        }

        node.State = state ?? (allowed ? CheckState.On : CheckState.Off);
    }

    private void Clear(CategoryNode node)
    {
        (node.IsItem ? Rule.Items : Rule.Categories).Remove(node.Id);
        foreach (var child in node.Children) Clear(child);
    }

    private bool Inherited(CategoryNode node)
    {
        for (var parent = node.Parent; parent != _root; parent = parent.Parent)
        {
            if (Own(parent) is { } allowed) return allowed;
        }

        return Rule.AllowByDefault;
    }

    private bool? Own(CategoryNode node) => (node.IsItem ? Rule.Items : Rule.Categories).TryGetValue(node.Id, out var allowed) ? allowed : null;
}
