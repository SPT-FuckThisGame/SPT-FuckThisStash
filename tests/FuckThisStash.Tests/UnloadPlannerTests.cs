using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class UnloadPlannerTests
{
    [Test]
    public void Item_GoesToHighestPriorityContainerThatTakesIt()
    {
        var builder = new StashBuilder(10, 10);
        builder.Container("box", 1, 1, 4, 4, builder.Root, 0, 0, StashBuilder.Managed());
        var best = builder.Container("safe", 1, 1, 4, 4, builder.Root, 1, 0, StashBuilder.Managed(ContainerPriority.High));
        var bolt = builder.Incoming("bolt", 1, 1);

        Assert.That(Plan(builder)[bolt].Container, Is.EqualTo(best));
    }

    [Test]
    public void ExistingItems_StayWhereTheyAre()
    {
        var builder = new StashBuilder(4, 4);
        // Scattered so that a 2x2 item would only fit after sorting.
        for (var i = 0; i < 4; i++) builder.Item("bolt", 1, 1, builder.Root, i, i);
        for (var i = 0; i < 4; i++) builder.Item("bolt", 1, 1, builder.Root, 3 - i, i);
        var big = builder.Incoming("drill", 2, 2);
        var small = builder.Incoming("screw", 1, 1);

        var plan = Plan(builder);

        Assert.That(plan.Keys, Is.EqualTo(new[] { small }));
        Assert.That(plan, Does.Not.ContainKey(big));
    }

    [Test]
    public void ItemsInManagedContainer_AreNotRearranged()
    {
        var builder = new StashBuilder(4, 4);
        var box = builder.Container("box", 1, 1, 3, 3, builder.Root, 0, 0, StashBuilder.Managed());
        builder.Item("bolt", 1, 1, box, 1, 1);
        var drill = builder.Incoming("drill", 2, 2);

        Assert.That(Plan(builder)[drill].Container, Is.EqualTo(builder.Root));
    }

    [Test]
    public void FullContainerAndForbiddenItems_GoToTheStash()
    {
        var builder = new StashBuilder(4, 4);
        var box = builder.Container("box", 1, 1, 1, 1, builder.Root, 0, 0, StashBuilder.Managed());
        var picky = builder.Container("picky", 1, 1, 4, 4, builder.Root, 1, 0, StashBuilder.Managed(fir: FirFilter.OnlyNonFir));
        var items = Enumerable.Range(0, 3).Select(_ => builder.Incoming("bolt", 1, 1, fir: true)).ToArray();

        var plan = Plan(builder);

        Assert.That(items.Count(item => plan[item].Container == box), Is.EqualTo(1));
        Assert.That(items.Count(item => plan[item].Container == builder.Root), Is.EqualTo(2));
        Assert.That(plan.Values.Any(placement => placement.Container == picky), Is.False);
    }

    [Test]
    public void ManagedContainerAmongTheLoot_IsNotFilled()
    {
        var builder = new StashBuilder(4, 4);
        var pack = builder.IncomingContainer("pack", 2, 2, 5, 5, StashBuilder.Managed(ContainerPriority.High));
        var bolt = builder.Incoming("bolt", 1, 1);

        var plan = Plan(builder);

        Assert.That(plan[pack].Container, Is.EqualTo(builder.Root));
        Assert.That(plan[bolt].Container, Is.EqualTo(builder.Root));
    }

    [Test]
    public void FullStash_TakesNothing()
    {
        var builder = new StashBuilder(2, 1);
        builder.Item("drill", 2, 1, builder.Root, 0, 0);
        builder.Incoming("bolt", 1, 1);

        Assert.That(Plan(builder), Is.Empty);
    }

    private static Dictionary<ItemSnapshot, Placement> Plan(StashBuilder builder)
    {
        var stash = builder.Build();
        var moves = UnloadPlanner.Plan(stash, new SortSettings());
        Assert.That(PlanValidator.FindProblem(stash, moves), Is.Null);
        return moves.ToDictionary(move => move.Key, move => move.Value);
    }
}
