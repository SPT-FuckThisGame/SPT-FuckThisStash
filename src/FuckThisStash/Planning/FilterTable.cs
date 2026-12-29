namespace FuckThisStash.Planning;

/// <summary>The game's grid filters, evaluated once for every grid type and item template in a snapshot.</summary>
internal sealed class FilterTable
{
    private readonly bool[] _accepted;
    private readonly bool[] _excluded;

    internal FilterTable(int filters, int templates)
    {
        Templates = templates;
        _accepted = new bool[filters * templates];
        _excluded = new bool[filters * templates];
    }

    internal int Templates { get; }

    internal void Set(int filter, int template, bool accepted, bool excluded)
    {
        _accepted[filter * Templates + template] = accepted;
        _excluded[filter * Templates + template] = excluded;
    }

    /// <summary>Whether the grid itself takes the template.</summary>
    internal bool Accepts(int filter, int template) => _accepted[filter * Templates + template];

    /// <summary>Whether the template is banned at any depth below the grid.</summary>
    internal bool Excludes(int filter, int template) => _excluded[filter * Templates + template];
}
