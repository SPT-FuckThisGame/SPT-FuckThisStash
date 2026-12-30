using System.Collections.Generic;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class PlanValidatorTests
{
    [Test]
    public void Overlap_IsFound()
    {
        var builder = new StashBuilder(4, 4);
        builder.Item("bolt", 1, 1, builder.Root, 0, 0);
        var moved = builder.Item("armor", 2, 2, builder.Root, 2, 2);

        AssertProblem(builder, "overlap", (moved, At(builder.Root, 0, 0)));
    }

    [Test]
    public void OutOfBoundsAfterRotation_IsFound()
    {
        var builder = new StashBuilder(4, 4);
        var moved = builder.Item("rifle", 3, 1, builder.Root, 0, 0);

        AssertProblem(builder, "outside", (moved, new Placement(builder.Root, 0, 0, 2, true)));
    }

    [Test]
    public void RejectedItem_IsFound()
    {
        var builder = new StashBuilder(4, 4);
        var box = builder.Container("box", 1, 1, 2, 2, builder.Root, 0, 0);
        var moved = builder.Item("bolt", 1, 1, builder.Root, 1, 0);
        builder.Reject(box, "bolt");

        AssertProblem(builder, "does not take", (moved, At(box, 0, 0)));
    }

    [Test]
    public void TwoContainersInsideEachOther_AreFound()
    {
        var builder = new StashBuilder(4, 4);
        var first = builder.Container("box", 1, 1, 2, 2, builder.Root, 0, 0);
        var second = builder.Container("box", 1, 1, 2, 2, builder.Root, 1, 0);

        AssertProblem(builder, "inside itself", (first, At(second, 0, 0)), (second, At(first, 0, 0)));
    }

    [Test]
    public void ContainerMovedWithExcludedContents_IsFound()
    {
        var builder = new StashBuilder(6, 6);
        var outer = builder.Container("case", 1, 1, 4, 4, builder.Root, 0, 0);
        var inner = builder.Container("box", 1, 1, 2, 2, builder.Root, 1, 0);
        builder.Item("dogtag", 1, 1, inner, 0, 0);
        builder.Exclude(outer, "dogtag");

        AssertProblem(builder, "does not allow", (inner, At(outer, 0, 0)));
    }

    [Test]
    public void TooManyNestedBackpacks_AreFoundThroughOtherContainers()
    {
        var builder = new StashBuilder(6, 6, maxNestedBackpacks: 1);
        var outer = builder.Container("pack", 2, 2, 4, 4, builder.Root, 0, 0, backpack: true);
        var box = builder.Container("box", 1, 1, 3, 3, outer, 0, 0);
        var moved = builder.Container("pack", 2, 2, 2, 2, builder.Root, 3, 0, backpack: true);

        AssertProblem(builder, "too deep", (moved, At(box, 0, 0)));
    }

    [Test]
    public void ItemTakenFromALockedContainer_IsFound()
    {
        var builder = new StashBuilder(6, 6);
        var box = builder.Container("box", 1, 1, 3, 3, builder.Root, 0, 0, pin: PinState.Locked);
        var moved = builder.Item("bolt", 1, 1, box, 0, 0);

        AssertProblem(builder, "locked", (moved, At(builder.Root, 3, 3)));
    }

    [Test]
    public void ItemTakenFromAContainerManagedWhenLocked_IsValid()
    {
        var builder = new StashBuilder(6, 6);
        var box = builder.Container("box", 1, 1, 3, 3, builder.Root, 0, 0, StashBuilder.Managed(whenLocked: true), PinState.Locked);
        var moved = builder.Item("bolt", 1, 1, box, 0, 0);

        Assert.That(Find(builder, (moved, At(builder.Root, 3, 3))), Is.Null);
        AssertProblem(builder, "pinned or locked", (box, At(builder.Root, 4, 4)));
    }

    [Test]
    public void SwapOfTwoItems_IsValid()
    {
        var builder = new StashBuilder(4, 4);
        var first = builder.Item("bolt", 1, 1, builder.Root, 0, 0);
        var second = builder.Item("nut", 1, 1, builder.Root, 1, 0);

        Assert.That(Find(builder, (first, At(builder.Root, 1, 0)), (second, At(builder.Root, 0, 0))), Is.Null);
    }

    private static Placement At(ItemSnapshot container, int x, int y) => new(container, 0, x, y, false);

    private static void AssertProblem(StashBuilder builder, string expected, params (ItemSnapshot Item, Placement To)[] moves)
    {
        Assert.That(Find(builder, moves), Does.Contain(expected));
    }

    private static string Find(StashBuilder builder, params (ItemSnapshot Item, Placement To)[] moves)
    {
        var list = new List<KeyValuePair<ItemSnapshot, Placement>>();
        foreach (var move in moves) list.Add(new KeyValuePair<ItemSnapshot, Placement>(move.Item, move.To));
        return PlanValidator.FindProblem(builder.Build(), list);
    }
}
