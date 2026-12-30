using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

/// <summary>Containers that hold one of each item, as the streamer case does.</summary>
[TestFixture]
internal sealed class SetTests
{
    private static ContainerSettings Set(params int[] denied) => StashBuilder.Managed(ContainerPriority.Low, FirFilter.OnlyFir, oneOfEach: true, denied: denied);

    [Test]
    public void Set_TakesOneOfEachBeforeContainersWithAHigherPriority()
    {
        var builder = new StashBuilder(10, 10);
        var set = builder.Container("streamer", 2, 2, 4, 4, builder.Root, 0, 0, Set());
        var box = builder.Container("box", 2, 2, 6, 6, builder.Root, 2, 0, StashBuilder.Managed(ContainerPriority.High));
        for (var i = 0; i < 3; i++) builder.Item("mug", 1, 1, box, i, 0, fir: true);
        for (var i = 0; i < 2; i++) builder.Item("tape", 1, 2, builder.Root, i, 5, fir: true);
        builder.Item("sprats", 1, 1, builder.Root, 5, 5, fir: true);
        builder.Reject(set, "box");
        var stash = builder.Build();

        var plan = OrganizeTwice(stash);

        Assert.That(Templates(stash, set), Is.EqualTo(new[] { "mug", "sprats", "tape" }));
        Assert.That(Templates(stash, box), Is.EqualTo(new[] { "mug", "mug", "tape" }));
        Assert.That(plan.Unresolved, Is.Empty);
    }

    [Test]
    public void SurplusCopies_AreMovedOut()
    {
        var builder = new StashBuilder(10, 10);
        var set = builder.Container("streamer", 2, 2, 4, 4, builder.Root, 0, 0, Set());
        for (var i = 0; i < 3; i++) builder.Item("mug", 1, 1, set, i, 0, fir: true);
        var stash = builder.Build();

        OrganizeTwice(stash);

        Assert.That(Templates(stash, set), Is.EqualTo(new[] { "mug" }));
        Assert.That(Templates(stash, builder.Root), Is.EqualTo(new[] { "mug", "mug", "streamer" }));
    }

    [Test]
    public void CopyThatWasNotFoundInRaid_MakesRoomForOneThatWas()
    {
        var builder = new StashBuilder(10, 10);
        var set = builder.Container("streamer", 2, 2, 1, 1, builder.Root, 0, 0, Set());
        var bought = builder.Item("mug", 1, 1, set, 0, 0);
        var found = builder.Item("mug", 1, 1, builder.Root, 5, 5, fir: true);

        OrganizeTwice(builder.Build());

        Assert.That(found.Position.Container, Is.EqualTo(set));
        Assert.That(bought.Position.Container, Is.EqualTo(builder.Root));
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public void PinnedCopy_CountsOnlyWhenFoundInRaid(bool isPinnedFir, bool takesOther)
    {
        var builder = new StashBuilder(10, 10);
        var set = builder.Container("streamer", 2, 2, 4, 4, builder.Root, 0, 0, Set());
        var pinned = builder.Item("mug", 1, 1, set, 2, 2, fir: isPinnedFir, pin: PinState.Pinned);
        var other = builder.Item("mug", 1, 1, set, 0, 0, fir: true);

        var plan = OrganizeTwice(builder.Build());

        Assert.That(plan.Unresolved, Is.Empty);
        Assert.That(pinned.Position, Is.EqualTo(new Placement(set, 0, 2, 2, false)));
        Assert.That(other.Position.Container, Is.EqualTo(takesOther ? set : builder.Root));
    }

    [Test]
    public void SurplusCopyWithoutRoomElsewhere_StaysAndIsReported()
    {
        var builder = new StashBuilder(2, 2);
        var set = builder.Container("streamer", 2, 2, 2, 1, builder.Root, 0, 0, Set());
        for (var i = 0; i < 2; i++) builder.Item("mug", 1, 1, set, i, 0, fir: true);
        var stash = builder.Build();

        var plan = PlanAssert.Organize(stash);

        Assert.That(plan.ContentsOf(stash, set).Count(), Is.EqualTo(2));
        Assert.That(plan.Unresolved.Count, Is.EqualTo(1));
    }

    [Test]
    public void ContainerThatBelongsToTheSet_IsTakenOutOfAContainerThatKeepsIts()
    {
        var builder = new StashBuilder(10, 10);
        var set = builder.Container("streamer", 2, 2, 4, 4, builder.Root, 0, 0, Set());
        var box = builder.Container("box", 2, 2, 6, 6, builder.Root, 2, 0, StashBuilder.Managed());
        var wallet = builder.Container("wallet", 1, 1, 2, 2, box, 0, 0, fir: true);
        var coin = builder.Item("coin", 1, 1, wallet, 0, 0);
        foreach (var other in new[] { "box", "coin" }) builder.Reject(set, other);

        OrganizeTwice(builder.Build());

        Assert.That(wallet.Position.Container, Is.EqualTo(set));
        Assert.That(coin.Position.Container, Is.EqualTo(wallet));
    }

    [Test]
    public void SetInsideAnotherContainer_RespectsWhatThatOneExcludes()
    {
        var builder = new StashBuilder(10, 10);
        var outer = builder.Container("case", 2, 2, 6, 6, builder.Root, 0, 0, StashBuilder.Managed());
        var set = builder.Container("streamer", 2, 2, 4, 4, outer, 0, 0, Set());
        var mug = builder.Item("mug", 1, 1, builder.Root, 5, 5, fir: true);
        builder.Exclude(outer, "mug");

        OrganizeTwice(builder.Build());

        Assert.That(set.Position.Container, Is.EqualTo(outer));
        Assert.That(mug.Position.Container, Is.EqualTo(builder.Root));
    }

    [Test]
    public void TwoSets_AreFilledOneAfterTheOther()
    {
        var builder = new StashBuilder(10, 10);
        var first = builder.Container("streamer", 2, 2, 4, 4, builder.Root, 0, 0, Set());
        var second = builder.Container("streamer", 2, 2, 4, 4, builder.Root, 2, 0, Set());
        builder.Reject(first, "streamer");
        builder.Reject(second, "streamer");
        for (var i = 0; i < 3; i++) builder.Item("mug", 1, 1, second, i, 0, fir: true);
        builder.Item("tape", 1, 2, second, 0, 1, fir: true);
        var stash = builder.Build();

        OrganizeTwice(stash);

        Assert.That(Templates(stash, first), Is.EqualTo(new[] { "mug", "tape" }));
        Assert.That(Templates(stash, second), Is.EqualTo(new[] { "mug" }));
    }

    /// <summary>The sizes of the items Collector asks for. On SPT 4.1, all 39 fit and leave 2 of 77 cells free. On 5.0, 44 items need 95 of 88 cells.</summary>
    [TestCase(7, 11, new[] { 20, 10, 3, 5, 0, 1 }, 39)]
    [TestCase(8, 11, new[] { 19, 11, 3, 9, 1, 1 }, 43)]
    public void StreamerCase_HoldsAsManyDifferentItemsAsPossible(int width, int height, int[] counts, int expected)
    {
        var sizes = new[] { (1, 1), (1, 2), (2, 1), (2, 2), (3, 1), (3, 3) };
        var builder = new StashBuilder(10, 60);
        var set = builder.Container("streamer", 4, 3, width, height, builder.Root, 0, 57, Set());
        for (var size = 0; size < sizes.Length; size++)
        {
            for (var i = 0; i < counts[size]; i++)
            {
                for (var copy = 0; copy < 2; copy++) builder.Item($"{sizes[size]}-{i:00}", sizes[size].Item1, sizes[size].Item2, builder.Root, 0, 0, fir: copy == 1);
            }
        }

        PlaceWithoutOverlap(builder);
        var stash = builder.Build();

        OrganizeTwice(stash);

        var templates = Templates(stash, set);
        Assert.That(templates, Is.Unique);
        Assert.That(templates.Length, Is.EqualTo(expected));
        Assert.That(set.Children.All(item => item.IsFir), Is.True);
    }

    [Test]
    public void Unload_AddsOnlyWhatTheSetLacks()
    {
        var builder = new StashBuilder(10, 10);
        var set = builder.Container("streamer", 2, 2, 4, 4, builder.Root, 0, 0, Set());
        builder.Item("mug", 1, 1, set, 0, 0, fir: true);
        var mug = builder.Incoming("mug", 1, 1, fir: true);
        var tapes = new[] { builder.Incoming("tape", 1, 2, fir: true), builder.Incoming("tape", 1, 2, fir: true) };
        var stash = builder.Build();

        var moves = UnloadPlanner.Plan(stash, new SortSettings()).ToDictionary(move => move.Key, move => move.Value);

        Assert.That(PlanValidator.FindProblem(stash, moves), Is.Null);
        Assert.That(moves[mug].Container, Is.EqualTo(builder.Root));
        Assert.That(tapes.Count(tape => moves[tape].Container == set), Is.EqualTo(1));
    }

    /// <summary>Organizes, applies the plan and checks that there is nothing left to do.</summary>
    /// <returns>The first plan.</returns>
    private static StashPlan OrganizeTwice(StashSnapshot stash)
    {
        var plan = PlanAssert.Organize(stash);
        PlanAssert.Apply(plan);
        Assert.That(PlanAssert.Organize(stash).Moves, Is.Empty);
        return plan;
    }

    private static string[] Templates(StashSnapshot stash, ItemSnapshot container)
    {
        return stash.Items.Where(item => item.Position.Container == container).Select(item => item.TemplateId).OrderBy(id => id, System.StringComparer.Ordinal).ToArray();
    }

    /// <summary>Spreads the loose items over the stash.</summary>
    private static void PlaceWithoutOverlap(StashBuilder builder)
    {
        var grid = new PackingGrid(10, 57);
        foreach (var item in new List<ItemSnapshot>(builder.Root.Children))
        {
            if (item.IsContainer) continue;
            Assert.That(grid.TryFind(item.Width, item.Height, rotate: false, bottomUp: false, 0, out var x, out var y, out _), Is.True);
            grid.Occupy(x, y, item.Width, item.Height);
            item.Position = new Placement(builder.Root, 0, x, y, false);
        }
    }
}
