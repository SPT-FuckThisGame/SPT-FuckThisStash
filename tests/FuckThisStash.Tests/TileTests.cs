using System.Collections.Generic;
using FuckThisStash.Tiles;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class TileTests
{
    #region Capacity

    [Test]
    public void Capacity_NestedContainerAddsItsCells()
    {
        // 20 cells hold an empty 12-cell container that takes 4 of them, and an item of 3.
        var capacity = Capacity.Combine(20, 7, 4, new Capacity(12, 12), countsNestedAsUsed: true);

        Assert.That((capacity.Used, capacity.Available, capacity.Total), Is.EqualTo((7, 25, 32)));
    }

    [Test]
    public void Capacity_CellsOfNestedContainersCanBeLeftOut()
    {
        var capacity = Capacity.Combine(20, 4, 4, new Capacity(12, 12), countsNestedAsUsed: false);

        Assert.That((capacity.Used, capacity.Total), Is.EqualTo((0, 28)));
    }

    [Test]
    public void Capacity_StaysInRange()
    {
        // Mods can shrink a container that already holds more than fits.
        var capacity = Capacity.Combine(4, 6, 0, default, countsNestedAsUsed: true);

        Assert.That((capacity.Used, capacity.Available, capacity.Fullness), Is.EqualTo((4, 0, 1f)));
        Assert.That(default(Capacity).Fullness, Is.Zero);
    }

    #endregion

    #region Placement

    [TestCase(false, 3f)]
    [TestCase(true, 67f)]
    public void Counter_UsesTheChosenCorner(bool isRight, float left)
    {
        Assert.That(CounterPlacement.TryPlace(100, 60, 30, isRight, [], out var result), Is.True);
        Assert.That((result.Left, result.Top, result.Width), Is.EqualTo((left, 3f, 30f)));
    }

    [Test]
    public void Counter_IgnoresOutlines()
    {
        TileRect[] outline = [new(1, 1, 1, 62), new(1, 1, 62, 1), new(62, 1, 1, 62), new(1, 62, 62, 1)];

        Assert.That(TopOf(64, 64, false, outline), Is.EqualTo(3f));
    }

    [TestCase(false, 3f)]
    [TestCase(true, 16f)]
    public void Counter_OnlyMovesBelowWhatIsInItsWay(bool isRight, float top)
    {
        Assert.That(TopOf(100, 60, isRight, new TileRect(60, 2, 37, 12)), Is.EqualTo(top));
    }

    [Test]
    public void Counter_AvoidsStackedObstaclesInAnyOrder()
    {
        TileRect[] obstacles = [new(60, 0, 40, 14), new(80, 17, 17, 12), new(60, 30, 40, 9)];

        Assert.That(TopOf(100, 80, true, obstacles), Is.EqualTo(41f));
        Assert.That(TopOf(100, 80, true, obstacles[2], obstacles[1], obstacles[0]), Is.EqualTo(41f));
    }

    [Test]
    public void Counter_TakesTheFirstGap()
    {
        Assert.That(TopOf(100, 60, true, new TileRect(0, 0, 100, 12), new TileRect(0, 35, 100, 20)), Is.EqualTo(14f));
    }

    [Test]
    public void Counter_IsHiddenWithoutRoom()
    {
        Assert.That(CounterPlacement.TryPlace(100, 60, 30, true, [new TileRect(0, 0, 100, 44)], out _), Is.False);
        Assert.That(CounterPlacement.TryPlace(6, 60, 30, true, [], out _), Is.False);
        Assert.That(CounterPlacement.TryPlace(float.NaN, 60, 30, true, [], out _), Is.False);
    }

    [Test]
    public void Counter_IgnoresInvalidObstacles()
    {
        Assert.That(TopOf(100, 60, true, new TileRect(float.NaN, 0, 100, 30), new TileRect(0, 0, float.PositiveInfinity, 30), new TileRect(0, 0, 100, -1)), Is.EqualTo(3f));
    }

    private static float TopOf(float width, float height, bool isRight, params TileRect[] obstacles)
    {
        Assert.That(CounterPlacement.TryPlace(width, height, 30, isRight, new List<TileRect>(obstacles), out var result), Is.True);
        return result.Top;
    }

    #endregion
}
