namespace FuckThisStash.Planning;

/// <summary>One step of the sort order.</summary>
internal readonly struct SortCriterion
{
    internal SortCriterion(SortKey key, bool descending)
    {
        Key = key;
        Descending = descending;
    }

    internal SortKey Key { get; }

    internal bool Descending { get; }
}
