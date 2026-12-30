using System;
using System.Diagnostics;
using System.Linq;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

/// <summary>Runs the planner on real stashes, where the interesting combinations are.</summary>
[TestFixture]
internal sealed class ProfileTests
{
    private static readonly string[] Profiles = ["a", "b", "c", "d", "e"];

    [Test]
    public void OrganizeCases_FreesSpace([ValueSource(nameof(Profiles))] string profile, [Values] bool allowNesting)
    {
        var nested = allowNesting ? NestedContainers.Allow : NestedContainers.Keep;
        Run(profile, (isCase, templates) => isCase ? Everything(templates, nested) : null);
    }

    [Test]
    public void OrganizeEverything_FreesSpace([ValueSource(nameof(Profiles))] string profile)
    {
        var plan = Run(profile, (_, templates) => Everything(templates, NestedContainers.Allow));

        Assert.That(plan.After.LooseCells, Is.LessThan(plan.Before.LooseCells));
    }

    [Test]
    public void OrganizeWithMixedRules_StaysValid([ValueSource(nameof(Profiles))] string profile, [Values(1, 2, 3)] int seed)
    {
        var random = new Random(seed);
        Run(profile, (_, templates) => random.Next(4) == 0 ? null : new ContainerSettings
        {
            Priority = (ContainerPriority)random.Next(3), Fir = (FirFilter)random.Next(3), Nested = (NestedContainers)random.Next(3),
            AllowedTemplates = Enumerable.Range(0, templates).Select(_ => random.Next(3) > 0).ToArray()
        });
    }

    [Test]
    public void OrganizeTwice_MovesNothingTheSecondTime([ValueSource(nameof(Profiles))] string profile, [Values] bool allowNesting)
    {
        var nested = allowNesting ? NestedContainers.Allow : NestedContainers.Keep;
        var stash = ProfileFixture.Load(profile, (_, templates) => Everything(templates, nested));

        PlanAssert.Apply(PlanAssert.Organize(stash));
        var second = PlanAssert.Organize(stash);

        Assert.That(second.Moves, Is.Empty, $"{second.Before} -> {second.After}");
    }

    [Test]
    public void SortStash_AlwaysFits([ValueSource(nameof(Profiles))] string profile)
    {
        var stash = ProfileFixture.Load(profile, (_, _) => null);

        var moves = StashPlanner.PlanSort(stash, stash.Root, new SortSettings(), isStash: true);

        Assert.That(moves, Is.Not.Null);
        Assert.That(PlanValidator.FindProblem(stash, moves), Is.Null);
    }

    private static ContainerSettings Everything(int templates, NestedContainers nested)
    {
        return new ContainerSettings { Nested = nested, AllowedTemplates = Enumerable.Repeat(true, templates).ToArray() };
    }

    private static StashPlan Run(string profile, Func<bool, int, ContainerSettings> settings)
    {
        var stash = ProfileFixture.Load(profile, settings);
        var watch = Stopwatch.StartNew();
        var plan = PlanAssert.Organize(stash);
        TestContext.Out.WriteLine($"{profile}: {stash.Items.Count} items, {plan.Moves.Count} moves, {watch.ElapsedMilliseconds} ms | {plan.Before} -> {plan.After} | unresolved {plan.Unresolved.Count}");
        return plan;
    }
}
