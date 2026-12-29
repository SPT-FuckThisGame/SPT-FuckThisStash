namespace FuckThisStash.Planning;

/// <summary>Which managed container is preferred when several take the same item. Higher values win.</summary>
internal enum ContainerPriority
{
    Low = 0,
    Medium = 1,
    High = 2
}
