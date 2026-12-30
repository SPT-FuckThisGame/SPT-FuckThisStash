using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class StackCountTests
{
    [TestCase(new int[0], new[] { 30, 30 }, 1, TestName = "Two halves share one cell")]
    [TestCase(new int[0], new[] { 30, 30, 1 }, 2, TestName = "One round too many takes another cell")]
    [TestCase(new[] { 10, 50 }, new[] { 30, 30 }, 0, TestName = "Exactly filled partial stacks need no cell")]
    [TestCase(new[] { 10, 50 }, new[] { 30, 31 }, 1, TestName = "What partial stacks can't take needs a cell")]
    [TestCase(new[] { 1 }, new int[0], 0, TestName = "Nothing to store needs nothing")]
    public void CountNew_ReturnsFewestCells(int[] partial, int[] incoming, int expected)
    {
        Assert.That(StackCount.CountNew(60, partial, incoming), Is.EqualTo(expected));
    }
}
