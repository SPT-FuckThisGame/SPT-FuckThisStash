using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class OrganizeTests
{
    [Test]
    public void LooseItem_GoesIntoManagedContainer()
    {
        var builder = new StashBuilder(10, 10);
        var box = builder.Container("box", 2, 2, 4, 4, builder.Root, 0, 0, StashBuilder.Managed());
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(bolt).Container, Is.EqualTo(box));
    }

    [Test]
    public void StoredItem_MovesToHigherPriorityContainerWithRoom()
    {
        var builder = new StashBuilder(10, 10);
        var wallet = builder.Container("wallet", 1, 1, 2, 2, builder.Root, 0, 0, StashBuilder.Managed());
        var luxury = builder.Container("luxury", 1, 1, 2, 2, builder.Root, 1, 0, StashBuilder.Managed(ContainerPriority.High));
        builder.Item("dollar", 1, 1, luxury, 0, 0);
        var rouble = builder.Item("rouble", 1, 1, wallet, 0, 0);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(rouble).Container, Is.EqualTo(luxury));
    }

    /// <summary>Filling everything anew from the top is no way out here: it leaves more loose than the current contents do.</summary>
    [Test]
    public void StoredItem_IsPromotedEvenWhenRefillingFromScratchWouldBeWorse()
    {
        var builder = new StashBuilder(10, 10);
        var wallet = builder.Container("wallet", 1, 1, 2, 2, builder.Root, 0, 0, StashBuilder.Managed());
        var luxury = builder.Container("luxury", 1, 1, 2, 2, builder.Root, 1, 0, StashBuilder.Managed(ContainerPriority.High));
        builder.Reject(luxury, "bar");
        builder.Reject(luxury, "gem");
        builder.Reject(wallet, "gem");
        var rouble = builder.Item("rouble", 1, 1, wallet, 0, 0);
        // Greedy filling by size can't reproduce this tight packing of 3x3 with a 2x2, 1x2s and 2x1s around the center.
        var box = builder.Container("box", 1, 1, 5, 5, builder.Root, 2, 0, StashBuilder.Managed());
        builder.Reject(box, "rouble");
        for (var i = 0; i < 2; i++) builder.Item("bar", 2, 3, box, i * 3, i * 2);
        for (var i = 0; i < 2; i++) builder.Item("bar", 3, 2, box, 2 - i * 2, i * 3);
        builder.Item("gem", 1, 1, box, 2, 2);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(rouble).Container, Is.EqualTo(luxury));
        Assert.That(plan.After.LooseCells, Is.EqualTo(3));
    }

    [Test]
    public void UnmanagedContainer_IsNeitherFilledNorEmptiedNorRearranged()
    {
        var builder = new StashBuilder(10, 10);
        var box = builder.Container("box", 2, 2, 4, 4, builder.Root, 0, 0);
        var stored = builder.Item("bolt", 1, 1, box, 3, 3);
        builder.Item("bolt", 1, 1, builder.Root, 5, 5);
        var managed = builder.Container("crate", 1, 1, 1, 1, builder.Root, 4, 0, StashBuilder.Managed());
        builder.Reject(managed, "bolt");
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.ContentsOf(stash, box), Is.EqualTo(new[] { stored }));
        Assert.That(plan.Final(stored), Is.EqualTo(stored.Position));
    }

    [TestCase(false, TestName = "Container that nothing is added to is sorted")]
    [TestCase(true, TestName = "Container that gets an item is sorted")]
    public void ManagedContainer_IsSortedFromTheFirstRow(bool addsItem)
    {
        var builder = new StashBuilder(10, 10);
        var box = builder.Container("box", 2, 2, 4, 4, builder.Root, 0, 1, StashBuilder.Managed());
        var stored = builder.Item("bolt", 1, 1, box, 2, 3);
        var pinned = builder.Item("bolt", 1, 1, box, 3, 3, pin: PinState.Pinned);
        if (addsItem) builder.Item("nut", 1, 1, builder.Root, 5, 5);
        var stash = builder.Build();
        var settings = new SortSettings { FreeRows = 1 };

        var plan = PlanAssert.Organize(stash, settings);

        Assert.That(plan.Final(stored), Is.EqualTo(new Placement(box, 0, 0, 0, false)));
        Assert.That(plan.Final(pinned), Is.EqualTo(pinned.Position));
        Assert.That(plan.Final(box).Y, Is.EqualTo(1));
        PlanAssert.Apply(plan);
        Assert.That(PlanAssert.Organize(stash, settings).Moves, Is.Empty);
    }

    [Test]
    public void ManagedContainerInsideUnmanagedOne_IsStillFilled()
    {
        var builder = new StashBuilder(10, 10);
        var pack = builder.Container("pack", 4, 4, 4, 4, builder.Root, 0, 0, backpack: true);
        var box = builder.Container("box", 1, 1, 2, 2, pack, 0, 0, StashBuilder.Managed());
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(bolt).Container, Is.EqualTo(box));
        Assert.That(plan.Final(box), Is.EqualTo(box.Position));
    }

    [Test]
    public void JunkBoxSwitchedToOnlyFir_SendsNonFirItemsToTheOtherBox()
    {
        var builder = new StashBuilder(10, 10);
        var firBox = builder.Container("junk", 4, 4, 6, 6, builder.Root, 0, 0, StashBuilder.Managed(fir: FirFilter.OnlyFir));
        var anyBox = builder.Container("junk", 4, 4, 6, 6, builder.Root, 4, 0, StashBuilder.Managed());
        for (var i = 0; i < 72; i++) builder.Item("bolt", 1, 1, i < 36 ? firBox : anyBox, i % 6, i / 6 % 6, fir: i % 2 == 0);
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.ContentsOf(stash, firBox).ToList(), Has.Count.EqualTo(36));
        Assert.That(plan.ContentsOf(stash, firBox).All(item => item.IsFir));
        Assert.That(plan.ContentsOf(stash, anyBox).ToList(), Has.Count.EqualTo(36));
    }

    [Test]
    public void HigherPriorityBox_GivesWayWhenAnItemFitsNowhereElse()
    {
        var builder = new StashBuilder(10, 10);
        var high = builder.Container("junk", 4, 4, 2, 2, builder.Root, 0, 0, StashBuilder.Managed(ContainerPriority.High));
        var low = builder.Container("junk", 4, 4, 2, 2, builder.Root, 4, 0, StashBuilder.Managed(ContainerPriority.Low, FirFilter.OnlyFir));
        for (var i = 0; i < 4; i++) builder.Item("bolt", 1, 1, builder.Root, i, 8, fir: true);
        for (var i = 0; i < 4; i++) builder.Item("bolt", 1, 1, builder.Root, i, 9);
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.ContentsOf(stash, high).Count(), Is.EqualTo(4));
        Assert.That(plan.ContentsOf(stash, low).Count(), Is.EqualTo(4));
    }

    [Test]
    public void EqualRules_FillTheHigherPriorityFirst()
    {
        var builder = new StashBuilder(10, 10);
        builder.Container("junk", 2, 2, 4, 4, builder.Root, 0, 0, StashBuilder.Managed(ContainerPriority.Low));
        var high = builder.Container("junk", 2, 2, 4, 4, builder.Root, 2, 0, StashBuilder.Managed(ContainerPriority.High));
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(bolt).Container, Is.EqualTo(high));
    }

    [Test]
    public void SpecializedContainer_IsFilledBeforeGeneralStorage()
    {
        var builder = new StashBuilder(10, 10);
        builder.Container("thicc", 2, 2, 4, 4, builder.Root, 0, 0, StashBuilder.Managed());
        var wallet = builder.Container("wallet", 1, 1, 2, 2, builder.Root, 4, 0, StashBuilder.Managed());
        var money = builder.Item("money", 1, 1, builder.Root, 5, 5);
        builder.Item("bolt", 1, 1, builder.Root, 6, 5);
        foreach (var other in new[] { "bolt", "thicc", "wallet" }) builder.Reject(wallet, other);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(money).Container, Is.EqualTo(wallet));
    }

    [Test]
    public void ScarceSpace_GoesToBulkyItems()
    {
        var builder = new StashBuilder(10, 10);
        var box = builder.Container("box", 2, 2, 2, 2, builder.Root, 0, 0, StashBuilder.Managed());
        for (var i = 0; i < 4; i++) builder.Item("bolt", 1, 1, box, i % 2, i / 2);
        var armor = builder.Item("armor", 2, 2, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(armor).Container, Is.EqualTo(box));
        Assert.That(plan.After.LooseBulkyItems, Is.EqualTo(plan.Before.LooseBulkyItems - 1));
    }

    [Test]
    public void ForbiddenItem_LeavesTheContainer()
    {
        var builder = new StashBuilder(10, 10);
        var bolt = builder.Template("bolt");
        var box = builder.Container("box", 2, 2, 4, 4, builder.Root, 0, 0, StashBuilder.Managed(denied: bolt));
        var stored = builder.Item("bolt", 1, 1, box, 0, 0);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(stored).Container, Is.EqualTo(builder.Root));
        Assert.That(plan.Unresolved, Is.Empty);
    }

    [Test]
    public void ForbiddenItemWithoutRoomAnywhere_StaysAndIsReported()
    {
        var builder = new StashBuilder(2, 2);
        var bolt = builder.Template("bolt");
        var box = builder.Container("box", 2, 2, 3, 3, builder.Root, 0, 0, StashBuilder.Managed(denied: bolt));
        var stored = builder.Item("bolt", 1, 1, box, 1, 1);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(stored).Container, Is.EqualTo(box));
        Assert.That(plan.Unresolved, Is.EqualTo(new[] { stored }));
    }

    [TestCase(NestedContainers.Keep, false, true)]
    [TestCase(NestedContainers.Allow, true, true)]
    [TestCase(NestedContainers.Deny, false, false)]
    public void NestedContainers_FollowTheSetting(int nested, bool looseGoesIn, bool storedStaysIn)
    {
        var builder = new StashBuilder(12, 12);
        var thicc = builder.Container("thicc", 5, 3, 8, 8, builder.Root, 0, 0, StashBuilder.Managed(nested: (NestedContainers)nested));
        var stored = builder.Container("pack", 3, 3, 3, 3, thicc, 0, 0, backpack: true);
        var loose = builder.Container("pack", 3, 3, 3, 3, builder.Root, 6, 6, backpack: true);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(loose).Container == thicc, Is.EqualTo(looseGoesIn));
        Assert.That(plan.Final(stored).Container == thicc, Is.EqualTo(storedStaysIn));
    }

    [Test]
    public void KeptContainer_StaysAlthoughItsTypeIsNotAllowed()
    {
        var builder = new StashBuilder(12, 12);
        var pack = builder.Template("pack");
        var outer = builder.Container("thicc", 5, 3, 8, 8, builder.Root, 0, 0, StashBuilder.Managed(denied: pack));
        var stored = builder.Container("pack", 3, 3, 3, 3, outer, 4, 4, backpack: true);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(stored).Container, Is.EqualTo(outer));
        Assert.That(plan.Unresolved, Is.Empty);
    }

    [TestCase(3, 3)]
    [TestCase(0, 5)]
    public void Backpacks_AreStackedUpToTheLimit(int limit, int expectedDepth)
    {
        var builder = new StashBuilder(20, 20, limit);
        var packs = new List<ItemSnapshot>();
        for (var i = 0; i < 5; i++)
        {
            packs.Add(builder.Container("pack", 4, 4, 4, 4, builder.Root, i * 4, 0, StashBuilder.Managed(nested: NestedContainers.Allow), backpack: true));
        }

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(packs.Max(Depth), Is.EqualTo(expectedDepth));
        return;

        int Depth(ItemSnapshot pack) => pack == builder.Root ? 0 : 1 + Depth(plan.Final(pack).Container);
    }

    [Test]
    public void ExclusionOfAnOuterContainer_AppliesInsideNestedOnes()
    {
        var builder = new StashBuilder(12, 12);
        var outer = builder.Container("case", 4, 4, 5, 5, builder.Root, 0, 0);
        var inner = builder.Container("box", 1, 1, 4, 4, outer, 0, 0, StashBuilder.Managed());
        var dogtag = builder.Item("dogtag", 1, 1, builder.Root, 6, 6);
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 7, 6);
        builder.Exclude(outer, "dogtag");

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(dogtag).Container, Is.EqualTo(builder.Root));
        Assert.That(plan.Final(bolt).Container, Is.EqualTo(inner));
    }

    [Test]
    public void PinnedContainer_KeepsItsPlaceButGetsFilled()
    {
        var builder = new StashBuilder(10, 10);
        var box = builder.Container("box", 2, 2, 4, 4, builder.Root, 7, 7, StashBuilder.Managed(), PinState.Pinned);
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(box), Is.EqualTo(box.Position));
        Assert.That(plan.Final(bolt).Container, Is.EqualTo(box));
    }

    [Test]
    public void LockedContainer_IsNotTouched()
    {
        var builder = new StashBuilder(10, 10);
        var box = builder.Container("box", 2, 2, 4, 4, builder.Root, 7, 7, StashBuilder.Managed(), PinState.Locked);
        var nested = builder.Container("wallet", 1, 1, 2, 2, box, 0, 0, StashBuilder.Managed());
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 5, 5);
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.Final(bolt).Container, Is.EqualTo(builder.Root));
        Assert.That(plan.ContentsOf(stash, box), Is.EqualTo(new[] { nested }));
    }

    [Test]
    public void ContainerManagedWhenLocked_KeepsItsPlaceButIsFilledAndSorted()
    {
        var builder = new StashBuilder(10, 10);
        var box = builder.Container("box", 2, 2, 4, 4, builder.Root, 7, 7, StashBuilder.Managed(whenLocked: true, denied: builder.Template("nut")), PinState.Locked);
        var stored = builder.Item("bolt", 1, 1, box, 3, 3);
        var nut = builder.Item("nut", 1, 1, box, 2, 2);
        var loose = builder.Item("bolt", 1, 1, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(box), Is.EqualTo(box.Position));
        Assert.That(plan.Final(loose).Container, Is.EqualTo(box));
        Assert.That(plan.Final(nut).Container, Is.EqualTo(builder.Root));
        Assert.That(plan.Final(stored), Is.Not.EqualTo(stored.Position));
    }

    [Test]
    public void ContainerManagedWhenLocked_IsNotTouchedInsideALockedOne()
    {
        var builder = new StashBuilder(10, 10);
        var outer = builder.Container("box", 2, 2, 4, 4, builder.Root, 7, 7, StashBuilder.Managed(), PinState.Locked);
        var inner = builder.Container("wallet", 1, 1, 2, 2, outer, 0, 0, StashBuilder.Managed(whenLocked: true), PinState.Locked);
        var stored = builder.Item("bolt", 1, 1, inner, 1, 1);
        var loose = builder.Item("bolt", 1, 1, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(loose).Container, Is.EqualTo(builder.Root));
        Assert.That(plan.Final(stored), Is.EqualTo(stored.Position));
    }

    [Test]
    public void FoldedContainer_IsNotFilled()
    {
        var builder = new StashBuilder(10, 10);
        builder.Container("pack", 2, 2, 5, 5, builder.Root, 0, 0, StashBuilder.Managed(), backpack: true, folded: true);
        var bolt = builder.Item("bolt", 1, 1, builder.Root, 5, 5);

        var plan = PlanAssert.Organize(builder.Build());

        Assert.That(plan.Final(bolt).Container, Is.EqualTo(builder.Root));
    }

    [Test]
    public void Moves_ListAContainerBeforeItsNewContents()
    {
        var builder = new StashBuilder(12, 12);
        builder.Item("bolt", 1, 1, builder.Root, 11, 11);
        builder.Container("box", 2, 2, 2, 2, builder.Root, 8, 8, StashBuilder.Managed());
        builder.Container("thicc", 5, 3, 8, 8, builder.Root, 0, 0, StashBuilder.Managed(ContainerPriority.Low, nested: NestedContainers.Allow));

        var plan = PlanAssert.Organize(builder.Build());

        var order = plan.Moves.Select(move => move.Key).ToList();
        foreach (var move in plan.Moves)
        {
            var container = order.IndexOf(move.Value.Container);
            Assert.That(container, Is.LessThan(order.IndexOf(move.Key)));
        }
    }

    [Test]
    public void StoredItems_FillNestedContainersFirst()
    {
        var builder = new StashBuilder(10, 10);
        var outer = builder.Container("case", 4, 4, 8, 8, builder.Root, 0, 0, StashBuilder.Managed(ContainerPriority.High, nested: NestedContainers.Allow));
        var pack = builder.Container("pack", 4, 5, 2, 2, outer, 0, 0, StashBuilder.Managed(), backpack: true);
        var box = builder.Container("box", 4, 4, 4, 4, builder.Root, 4, 0, StashBuilder.Managed());
        for (var i = 0; i < 6; i++) builder.Item("bolt", 1, 1, box, i % 4, i / 4);
        builder.Reject(outer, "bolt");
        builder.Reject(outer, "box");
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(stash.Items.Count(item => plan.Final(item).Container == pack), Is.EqualTo(4));
        Assert.That(stash.Items.Count(item => plan.Final(item).Container == box), Is.EqualTo(2));
        PlanAssert.Apply(plan);
        Assert.That(PlanAssert.Organize(stash).Moves, Is.Empty);
    }

    /// <summary>A box for found-in-raid items keeps them, although the larger one takes them, too.</summary>
    [TestCase(FirFilter.Any, 16)]
    [TestCase(FirFilter.OnlyFir, 14)]
    public void StoredItems_FillLargerContainersFirst(int fir, int inLarge)
    {
        var builder = new StashBuilder(10, 10);
        var large = builder.Container("large", 4, 4, 4, 4, builder.Root, 0, 0, StashBuilder.Managed());
        var small = builder.Container("small", 2, 2, 3, 3, builder.Root, 4, 0, StashBuilder.Managed(fir: (FirFilter)fir));
        for (var i = 0; i < 14; i++) builder.Item("nut", 1, 1, large, i % 4, i / 4);
        for (var i = 0; i < 5; i++) builder.Item("bolt", 1, 1, small, i % 3, i / 3, fir: true);
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.ContentsOf(stash, large).Count(), Is.EqualTo(inLarge));
        Assert.That(plan.ContentsOf(stash, small).Count(), Is.EqualTo(19 - inLarge));
        PlanAssert.Apply(plan);
        Assert.That(PlanAssert.Organize(stash).Moves, Is.Empty);
    }

    /// <summary>An ammo case comes first, then a container the user limited to ammo, and both before general storage.</summary>
    [TestCase(true, true, "case")]
    [TestCase(false, true, "pack")]
    [TestCase(true, false, "case")]
    [TestCase(false, false, "general")]
    public void StoredAmmo_GoesToTheMostSpecialContainer(bool hasCase, bool hasPack, string expected)
    {
        var builder = new StashBuilder(12, 12);
        var general = builder.Container("general", 4, 4, 8, 8, builder.Root, 0, 0, StashBuilder.Managed());
        var ammo = builder.Item("ammo", 1, 1, general, 0, 0);
        var bolt = builder.Item("bolt", 1, 1, general, 1, 0);
        var onlyAmmo = Enumerable.Range(0, 64).Where(template => template != ammo.Template).ToArray();
        // The pack is nested and larger, which must not count against an ammo case.
        if (hasPack) builder.Container("pack", 4, 4, 4, 4, general, 0, 1, StashBuilder.Managed(denied: onlyAmmo), backpack: true);
        if (hasCase)
        {
            var box = builder.Container("case", 2, 2, 2, 2, builder.Root, 4, 0, StashBuilder.Managed());
            foreach (var other in new[] { "general", "bolt", "pack", "case" }) builder.Reject(box, other);
        }

        var stash = builder.Build();
        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.Final(ammo).Container.TemplateId, Is.EqualTo(expected));
        Assert.That(plan.Final(bolt).Container, Is.EqualTo(general));
        PlanAssert.Apply(plan);
        Assert.That(PlanAssert.Organize(stash).Moves, Is.Empty);
    }

    /// <summary>Only the full box takes other containers, so one of its bolts has to make room.</summary>
    [TestCase(1, 1)]
    [TestCase(2, 3)]
    public void StoredCase_SwapsPlacesWithItemsOfAFullContainer(int width, int height)
    {
        var builder = new StashBuilder(12, 12);
        var allowing = builder.Container("thicc", 5, 3, 6, 6, builder.Root, 0, 0, StashBuilder.Managed(nested: NestedContainers.Allow));
        var other = builder.Container("thicc", 5, 3, 6, 6, builder.Root, 5, 0, StashBuilder.Managed());
        var small = builder.Container("items", 4, 4, 4, 4, builder.Root, 0, 3, StashBuilder.Managed(nested: NestedContainers.Allow));
        builder.Reject(allowing, "items");
        builder.Reject(allowing, "thicc");
        builder.Reject(small, "thicc");
        for (var i = 0; i < 36; i++) builder.Item($"bolt{i}", 1, 1, allowing, i % 6, i / 6);
        var tags = builder.Container("tags", width, height, 5, 5, small, 0, 0);
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.Final(tags).Container, Is.EqualTo(allowing));
        Assert.That(plan.ContentsOf(stash, other).Count(), Is.EqualTo(width * height));
        Assert.That(plan.ContentsOf(stash, small), Is.Empty);
        PlanAssert.Apply(plan);
        Assert.That(PlanAssert.Organize(stash).Moves, Is.Empty);
    }

    /// <summary>
    /// The backpacks are full as well and come first, and the money case makes hundreds of hopeless swaps look possible.
    /// They must not use up the attempts that the case for dogtags needs.
    /// </summary>
    [Test]
    public void StoredCase_SwapsPlacesInALargeStash()
    {
        var builder = new StashBuilder(10, 30);
        var allowing = builder.Container("thicc", 5, 3, 14, 14, builder.Root, 0, 0, StashBuilder.Managed(nested: NestedContainers.Allow));
        var full = builder.Container("thicc", 5, 3, 14, 14, builder.Root, 5, 0, StashBuilder.Managed());
        var spare = builder.Container("thicc", 5, 3, 14, 14, builder.Root, 0, 3, StashBuilder.Managed());
        var small = builder.Container("items", 4, 4, 8, 8, builder.Root, 5, 3, StashBuilder.Managed(nested: NestedContainers.Allow));
        var packs = Enumerable.Range(0, 3).Select(i => builder.Container("pack", 4, 5, 4, 5, allowing, i * 4, 0, StashBuilder.Managed(), backpack: true)).ToArray();
        var cash = builder.Container("cash", 2, 3, 7, 7, allowing, 12, 0, StashBuilder.Managed(ContainerPriority.High));
        var bolts = 0;
        void Fill(ItemSnapshot container, int width, int height, int count)
        {
            for (var cell = 0; cell < width * height && count > 0; cell++)
            {
                var (x, y) = (cell % width, cell / width);
                if (container == allowing && (x < 12 && y < 5 || x >= 12 && y < 3)) continue;
                builder.Item($"bolt{bolts++ % 40}", 1, 1, container, x, y);
                count--;
            }
        }

        Fill(allowing, 14, 14, 196);
        Fill(full, 14, 14, 196);
        Fill(spare, 14, 14, 4);
        foreach (var pack in packs) Fill(pack, 4, 5, 20);
        var tags = builder.Container("tags", 1, 1, 10, 10, small, 0, 0);
        for (var i = 0; i < 40; i++) builder.Reject(cash, $"bolt{i}");
        foreach (var other in new[] { "tags", "thicc", "items", "pack", "cash" }) builder.Reject(cash, other);
        foreach (var other in new[] { "thicc", "items" }) builder.Reject(allowing, other);
        foreach (var other in new[] { "thicc", "items" }) builder.Reject(small, other);
        var stash = builder.Build();

        // Only the attempt that starts with the current contents. The others solve such a small stash without swaps.
        var containers = StashPlanner.FindManagedContainers(stash);
        var assignment = new Assignment(stash, stash.Items.ToArray(), containers, new ContainerTypes(stash, containers), new HashSet<ItemSnapshot>(),
            StartingPoint.CurrentContents, stash.Items.Select(item => item.Position).ToArray(), ItemOrder.BulkyFirst);
        assignment.Run();

        Assert.That(assignment.PlacementOf(tags).Container, Is.EqualTo(allowing));
        Assert.That(stash.Items.Count(item => assignment.PlacementOf(item).Container == spare), Is.EqualTo(5));
    }

    [Test]
    public void EqualContainers_AreFilledUpOneAfterTheOther()
    {
        var builder = new StashBuilder(12, 12);
        var used = new[] { 3, 10, 6, 0, 14 };
        var boxes = used.Select((count, box) =>
        {
            var container = builder.Container("box", 2, 2, 4, 4, builder.Root, box * 2, 0, StashBuilder.Managed());
            for (var i = 0; i < count; i++) builder.Item("bolt", 1, 1, container, i % 4, i / 4);
            return container;
        }).ToArray();
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(boxes.Select(box => plan.ContentsOf(stash, box).Count()), Is.EqualTo(new[] { 0, 16, 1, 0, 16 }));
        PlanAssert.Apply(plan);
        Assert.That(PlanAssert.Organize(stash).Moves, Is.Empty);
    }

    [Test]
    public void HigherPriorityContainer_KeepsItsItemsFromNestedOnes()
    {
        var builder = new StashBuilder(10, 10);
        var outer = builder.Container("case", 4, 4, 8, 8, builder.Root, 0, 0, StashBuilder.Managed(ContainerPriority.High, nested: NestedContainers.Allow));
        builder.Container("pack", 4, 5, 2, 2, outer, 0, 0, StashBuilder.Managed(), backpack: true);
        var bolt = builder.Item("bolt", 1, 1, outer, 6, 6);

        Assert.That(PlanAssert.Organize(builder.Build()).Final(bolt).Container, Is.EqualTo(outer));
    }

    [Test]
    public void SpecialContainer_KeepsItsItemsFromNestedOnes()
    {
        var builder = new StashBuilder(10, 10);
        var outer = builder.Container("case", 4, 4, 8, 8, builder.Root, 0, 0, StashBuilder.Managed(nested: NestedContainers.Allow));
        builder.Container("pack", 4, 5, 2, 2, outer, 0, 0, StashBuilder.Managed(), backpack: true);
        var special = builder.Container("special", 2, 2, 4, 4, builder.Root, 4, 0, StashBuilder.Managed());
        builder.Reject(outer, "special");
        builder.Reject(outer, "ammo");
        builder.Item("ammo", 1, 1, special, 0, 0);
        foreach (var other in new[] { "case", "pack", "special" }) builder.Reject(special, other);

        Assert.That(PlanAssert.Organize(builder.Build()).Moves, Is.Empty);
    }
}
