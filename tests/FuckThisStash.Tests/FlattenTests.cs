using System;
using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class FlattenTests
{
    #region Size

    [Test]
    public void Size_CountsOnlyTheLargestExtentPerSide()
    {
        var gun = Gun(4, 1, Part("mag", 1, 2, down: 1), Part("grip", 1, 1, down: 1), Part("scope", 2, 1, up: 1), Part("stock", 2, 1, right: 1));

        Assert.That(gun.SizeWithout([]), Is.EqualTo((5, 3)));
    }

    [Test]
    public void Size_AddsUpForcedExtents()
    {
        var gun = Gun(1, 1, Part("barrel", 1, 1, right: 1, forced: true, children: Part("muzzle", 1, 1, right: 1, forced: true)), Part("mag", 1, 1, right: 1));

        Assert.That(gun.SizeWithout([]), Is.EqualTo((4, 1)));
    }

    [Test]
    public void Size_FoldedGunIsShorterAndHidesItsStock()
    {
        var gun = new GunPart
        {
            Id = "gun", Width = 4, Height = 1, IsFolded = true, FoldReduction = 1,
            Children = [new GunPart { Id = "stock", Width = 2, Height = 1, Extent = new PartExtent(0, 1, 0, 1), IsHiddenByFolding = true }]
        };

        Assert.That(gun.SizeWithout([]), Is.EqualTo((3, 1)));
    }

    #endregion

    #region Options

    [Test]
    public void Options_MagazineAloneIsNoOptionWhenTheGripIsAsLow()
    {
        var options = FlattenOptions.Find(Rifle("ak"));

        Assert.That(options, Has.Count.EqualTo(1));
        Assert.That(Ids(options[0]), Is.EquivalentTo(new[] { "ak-mag", "ak-grip" }));
        Assert.That((options[0].Width, options[0].Height, options[0].SavedCells), Is.EqualTo((5, 1, 5)));
    }

    [Test]
    public void Options_OfferEveryReachableHeight()
    {
        var gun = Gun(6, 1, Part("box", 2, 2, down: 2), Part("grip", 1, 1, down: 1));

        var options = FlattenOptions.Find(gun);

        Assert.That(options.Select(option => option.Height), Is.EqualTo(new[] { 1, 2 }));
        Assert.That(Ids(options[0]), Is.EquivalentTo(new[] { "box", "grip" }));
        Assert.That(Ids(options[1]), Is.EqualTo(new[] { "box" }));
    }

    [Test]
    public void Options_TakeOffTheScopeInsteadOfTheRailThatHoldsIt()
    {
        var scope = Part("scope", 2, 1, up: 1);
        var gun = Gun(4, 1, Part("rail", 1, 1, children: scope));

        Assert.That(Ids(FlattenOptions.Find(gun).Single()), Is.EqualTo(new[] { "scope" }));
    }

    [Test]
    public void Options_FixedPartIsReachedThroughWhatHoldsIt()
    {
        var gun = Gun(4, 1, Part("receiver", 2, 1, children: Part("sight", 1, 1, up: 1, removable: false)));

        Assert.That(Ids(FlattenOptions.Find(gun).Single()), Is.EqualTo(new[] { "receiver" }));
    }

    [Test]
    public void Options_NoneForLowGunsAndFixedParts()
    {
        Assert.That(FlattenOptions.Find(Gun(5, 1, Part("stock", 2, 1, right: 1))), Is.Empty);
        Assert.That(FlattenOptions.Find(Gun(5, 1, Part("mag", 1, 2, down: 1, removable: false))), Is.Empty);
    }

    #endregion

    #region Plan

    [Test]
    public void Plan_PartsGoToManagedContainersAndGunStays()
    {
        var plan = Plan(new[] { Rifle("ak") }, builder => builder.Container("box", 1, 1, 4, 4, builder.Root, 9, 9, StashBuilder.Managed()), out var stash);

        Assert.That(plan.SavedCells, Is.EqualTo(5));
        Assert.That(plan.PartCount, Is.EqualTo(2));
        Assert.That(plan.Moves[0].Key.Id, Is.EqualTo("ak"));
        Assert.That(plan.Moves[0].Value, Is.EqualTo(plan.Moves[0].Key.Position));
        Assert.That(plan.Moves.Skip(1).All(move => move.Value.Container != stash.Root), Is.True);
    }

    [Test]
    public void Plan_CountsTheCellsOfLooseParts()
    {
        var plan = Plan(new[] { Rifle("ak") }, _ => { }, out _);

        Assert.That(plan.SavedCells, Is.EqualTo(5 - 2 - 1));
    }

    [Test]
    public void Plan_LeavesGunsAloneWhoseLoosePartsTakeAsMuchAsTheySave()
    {
        var plan = Plan(new[] { Gun("smg", 3, 1, Part("smg-mag", 1, 2, down: 1), Part("smg-grip", 1, 1, down: 1)), Rifle("ak") }, _ => { }, out _);

        Assert.That(plan.Choices.Select(choice => choice.Gun.Id), Is.EqualTo(new[] { "ak" }));
        Assert.That(Plan(new[] { Gun("smg", 3, 1, Part("smg-mag", 1, 2, down: 1), Part("smg-grip", 1, 1, down: 1)) }, _ => { }, out _), Is.Null);
    }

    [Test]
    public void Plan_FallsBackToTheHeightThatPaysOff()
    {
        // One row lower saves 2 cells for a 1-cell part; the lowest height would cost more than it saves.
        var gun = Gun("gun", 2, 1, Part("sight", 1, 1, up: 1), Part("drum", 3, 2, down: 1));

        var plan = Plan(new[] { gun }, _ => { }, out _);

        Assert.That(Ids(plan.Choices.Single().Option), Is.EqualTo(new[] { "sight" }));
        Assert.That(plan.SavedCells, Is.EqualTo(1));
    }

    [Test]
    public void Plan_LoosePartsMayUseTheRowTheGunFrees()
    {
        var plan = Plan(new[] { Rifle("ak") }, builder =>
        {
            for (var y = 2; y < 10; y++) builder.Item("filler", 10, 1, builder.Root, 0, y);
            builder.Item("filler", 5, 2, builder.Root, 5, 0);
        }, out _);

        Assert.That(plan.Moves.Skip(1).Select(move => move.Value.Y), Is.All.EqualTo(1));
    }

    #endregion

    #region Helpers

    /// <summary>Puts the guns below each other into a 10x10 stash.</summary>
    private static FlattenPlan Plan(IReadOnlyList<GunPart> guns, Action<StashBuilder> fill, out StashSnapshot stash)
    {
        StashSnapshot last = null;
        var plan = FlattenPlanner.Plan(guns.Select(gun => (gun, FlattenOptions.Find(gun))).ToArray(), choices =>
        {
            var builder = new StashBuilder(10, 10);
            fill(builder);
            var y = 0;
            foreach (var gun in guns)
            {
                var (width, height) = gun.SizeWithout([]);
                var choice = choices.Where(c => c.Gun == gun).Select(c => c.Option).SingleOrDefault();
                builder.Item(gun.Id, choice?.Width ?? width, choice?.Height ?? height, builder.Root, 0, y, id: gun.Id);
                y += height;
            }

            foreach (var part in choices.SelectMany(choice => choice.Option.Parts))
            {
                var (width, height) = part.SizeWithout([]);
                builder.Incoming(part.Id, width, height, id: part.Id);
            }

            return last = builder.Build();
        }, new SortSettings());
        stash = last;
        if (plan != null) Assert.That(PlanValidator.FindProblem(last, plan.Moves), Is.Null);
        return plan;
    }

    /// <summary>A 5x2 rifle of which the magazine and the grip stick out equally far.</summary>
    private static GunPart Rifle(string id) => Gun(id, 4, 1, Part(id + "-mag", 1, 2, down: 1), Part(id + "-grip", 1, 1, down: 1), Part(id + "-stock", 2, 1, right: 1));

    private static GunPart Gun(int width, int height, params GunPart[] parts) => Gun("gun", width, height, parts);

    private static GunPart Gun(string id, int width, int height, params GunPart[] parts) => new() { Id = id, Width = width, Height = height, Children = parts };

    private static GunPart Part(string id, int width, int height, int left = 0, int right = 0, int up = 0, int down = 0, bool forced = false,
        bool removable = true, params GunPart[] children)
    {
        return new GunPart
        {
            Id = id, Width = width, Height = height, Extent = new PartExtent(left, right, up, down, forced), IsRemovable = removable, Children = children
        };
    }

    private static string[] Ids(FlattenOption option) => option.Parts.Select(part => part.Id).ToArray();

    #endregion
}
