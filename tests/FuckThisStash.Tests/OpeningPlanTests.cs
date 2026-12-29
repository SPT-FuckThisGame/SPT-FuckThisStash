using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class OpeningPlanTests
{
    /// <summary>The pack is described as open (4x4), although its folded form shares cells with the loose items now.</summary>
    private static (StashSnapshot Stash, ItemSnapshot Pack) CreateStash(int height, int items)
    {
        var builder = new StashBuilder(6, height);
        var pack = builder.Container("pack", 4, 4, 5, 6, builder.Root, 0, 0, StashBuilder.Managed(), backpack: true);
        for (var i = 0; i < items; i++) builder.Item("drill", 1, 2, builder.Root, i % 6, 2 + i / 6 * 2);
        return (builder.Build(), pack);
    }

    [Test]
    public void Contents_AreParkedLooseBeforeTheyGoIn()
    {
        var (stash, pack) = CreateStash(height: 12, items: 15);
        var plan = PlanAssert.Organize(stash);

        var opening = OpeningPlan.TryCreate(stash, plan, new HashSet<ItemSnapshot> { pack });

        Assert.That(opening.Second, Has.Count.EqualTo(15));
        Assert.That(opening.Second.All(move => move.Value.Container == pack), Is.True);
        Assert.That(opening.First.Any(move => move.Value.Container == pack), Is.False);
        // The first part alone has to be a valid layout with room for the open pack.
        Assert.That(PlanValidator.FindProblem(stash, opening.First), Is.Null);
        var parked = opening.First.ToDictionary(move => move.Key, move => move.Value);
        Assert.That(opening.Second.All(move => !Overlaps(plan.Final(pack), parked.TryGetValue(move.Key, out var at) ? at : move.Key.Position)), Is.True);
    }

    [Test]
    public void NoRoomToPark_GivesNoPlan()
    {
        var (stash, pack) = CreateStash(height: 8, items: 17);
        var plan = PlanAssert.Organize(stash);

        Assert.That(OpeningPlan.TryCreate(stash, plan, new HashSet<ItemSnapshot> { pack }), Is.Null);
    }

    private static bool Overlaps(Placement pack, Placement item)
    {
        var width = item.Rotated ? 2 : 1;
        var height = item.Rotated ? 1 : 2;
        return item.X < pack.X + 4 && item.X + width > pack.X && item.Y < pack.Y + 4 && item.Y + height > pack.Y;
    }
}
