namespace FuckThisStash.Planning;

/// <summary>What the containers hold before the planner fills them. Each start leads to a different plan; the best one wins.</summary>
internal enum StartingPoint
{
    /// <summary>Everything that doesn't break a rule stays where it is.</summary>
    CurrentContents,

    /// <summary>Only nested containers stay where they are.</summary>
    NestedContainers,

    /// <summary>Everything is assigned anew.</summary>
    Empty
}
