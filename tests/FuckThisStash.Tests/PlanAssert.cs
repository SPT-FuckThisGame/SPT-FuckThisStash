using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

internal static class PlanAssert
{
    /// <summary>Organizes the stash and checks what must hold for every plan.</summary>
    internal static StashPlan Organize(StashSnapshot stash, SortSettings settings = null)
    {
        var plan = StashPlanner.PlanOrganize(stash, settings ?? new SortSettings());
        Assert.That(plan, Is.Not.Null, "no plan");
        Assert.That(PlanValidator.FindProblem(stash, plan.Moves), Is.Null);
        Assert.That(plan.After.CompareTo(plan.Before), Is.GreaterThanOrEqualTo(0), $"worse: {plan.Before} -> {plan.After}");
        return plan;
    }

    /// <summary>Moves the items in the snapshot, as the game would.</summary>
    internal static void Apply(StashPlan plan)
    {
        foreach (var move in plan.Moves)
        {
            move.Key.Position.Container.Children.Remove(move.Key);
            move.Value.Container.Children.Add(move.Key);
            move.Key.Position = move.Value;
        }
    }

    internal static Placement Final(this StashPlan plan, ItemSnapshot item)
    {
        foreach (var move in plan.Moves)
        {
            if (move.Key == item) return move.Value;
        }

        return item.Position;
    }

    internal static IEnumerable<ItemSnapshot> ContentsOf(this StashPlan plan, StashSnapshot stash, ItemSnapshot container)
    {
        return stash.Items.Where(item => plan.Final(item).Container == container);
    }
}
