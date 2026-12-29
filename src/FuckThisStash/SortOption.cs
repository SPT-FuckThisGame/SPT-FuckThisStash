namespace FuckThisStash;

/// <summary>A sort criterion with its direction, as shown in the settings. The names are persisted.</summary>
internal enum SortOption
{
    Off,
    LargestContainerFirst,
    SmallestContainerFirst,
    LargestItemFirst,
    SmallestItemFirst,
    ItemType,
    ItemTypeReversed,
    HeaviestFirst,
    LightestFirst,
    MostValuableFirst,
    LeastValuableFirst
}
