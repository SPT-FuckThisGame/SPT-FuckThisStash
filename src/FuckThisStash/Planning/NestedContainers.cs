namespace FuckThisStash.Planning;

/// <summary>What a managed container does with containers directly inside it.</summary>
internal enum NestedContainers
{
    /// <summary>Containers already inside stay; none are added.</summary>
    Keep = 0,

    /// <summary>Containers are treated like any other item.</summary>
    Allow = 1,

    /// <summary>Containers already inside are moved out; none are added.</summary>
    Deny = 2
}
