using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class SortTests
{
    [Test]
    public void DefaultOrder_PutsContainersThenLargeItemsThenTypes()
    {
        var builder = new StashBuilder(4, 8);
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 0, 0);
        var armor = builder.Item("armor", 2, 2, builder.Root, 0, 1);
        var wallet = builder.Container("wallet", 1, 1, 2, 2, builder.Root, 0, 3);

        var final = Sort(builder, new SortSettings());

        Assert.That(final(wallet), Is.EqualTo((0, 0)));
        Assert.That(final(armor), Is.EqualTo((1, 0)));
        Assert.That(final(bolt), Is.EqualTo((3, 0)));
    }

    [Test]
    public void ItemThatFitsHigherWhenRotated_IsRotated()
    {
        var builder = new StashBuilder(3, 6);
        builder.Item("block", 2, 2, builder.Root, 0, 0, pin: PinState.Pinned);
        var rifle = builder.Item("rifle", 2, 1, builder.Root, 0, 4);
        var stash = builder.Build();

        var moves = StashPlanner.PlanSort(stash, stash.Root, new SortSettings(), isStash: true);

        Assert.That(moves.Single().Key, Is.EqualTo(rifle));
        Assert.That(moves.Single().Value, Is.EqualTo(new Placement(stash.Root, 0, 2, 0, true)));
    }

    [Test]
    public void FreeRows_StayFreeOnlyWhileEverythingFitsBelow()
    {
        var roomy = new StashBuilder(2, 4);
        var first = roomy.Item("bolt", 1, 1, roomy.Root, 0, 0);
        var tight = new StashBuilder(2, 4);
        for (var i = 0; i < 8; i++) tight.Item("bolt", 1, 1, tight.Root, i % 2, i / 2);
        var settings = new SortSettings { FreeRows = 1 };

        Assert.That(Sort(roomy, settings)(first), Is.EqualTo((0, 1)));
        Assert.That(StashPlanner.PlanSort(tight.Build(), tight.Root, settings, isStash: true), Is.Not.Null);
    }

    [Test]
    public void FreeRows_DoNotApplyToContainers()
    {
        var builder = new StashBuilder(4, 4);
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 2, 2);
        var stash = builder.Build();

        var moves = StashPlanner.PlanSort(stash, stash.Root, new SortSettings { FreeRows = 1 }, isStash: false);

        Assert.That(moves.Single().Key, Is.EqualTo(bolt));
        Assert.That(moves.Single().Value, Is.EqualTo(new Placement(stash.Root, 0, 0, 0, false)));
    }

    [Test]
    public void BottomUp_StartsInTheLastRow()
    {
        var builder = new StashBuilder(3, 5);
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 0, 0);

        Assert.That(Sort(builder, new SortSettings { BottomUp = true })(bolt), Is.EqualTo((2, 4)));
    }

    [Test]
    public void OrderThatDoesNotFit_FallsBackToTheDensestLayout()
    {
        // Small items first leaves no room for the bar; the densest order places the bar first.
        var builder = new StashBuilder(3, 2);
        builder.Item("bar", 3, 1, builder.Root, 0, 0);
        builder.Item("bolt", 1, 1, builder.Root, 0, 1);
        builder.Item("nut", 2, 1, builder.Root, 1, 1);
        var smallFirst = new SortSettings { Criteria = [new SortCriterion(SortKey.ItemSize, descending: false)], Rotate = false };
        var stash = builder.Build();

        var moves = StashPlanner.PlanSort(stash, stash.Root, smallFirst, isStash: true);

        Assert.That(moves, Is.Not.Null);
        Assert.That(PlanValidator.FindProblem(stash, moves), Is.Null);
    }

    private static System.Func<ItemSnapshot, (int X, int Y)> Sort(StashBuilder builder, SortSettings settings)
    {
        var stash = builder.Build();
        var moves = StashPlanner.PlanSort(stash, stash.Root, settings, isStash: true);
        Assert.That(PlanValidator.FindProblem(stash, moves), Is.Null);
        var final = moves.ToDictionary(move => move.Key, move => move.Value);
        return item => final.TryGetValue(item, out var at) ? (at.X, at.Y) : (item.Position.X, item.Position.Y);
    }
}
