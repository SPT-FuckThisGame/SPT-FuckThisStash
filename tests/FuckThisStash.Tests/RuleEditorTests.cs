using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Rules;
using NUnit.Framework;

namespace FuckThisStash.Tests;

[TestFixture]
internal sealed class RuleEditorTests
{
    private CategoryNode _root;
    private CategoryNode _barter;
    private CategoryNode _tools;
    private CategoryNode _pliers;
    private CategoryNode _drill;
    private CategoryNode _coffee;
    private ContainerRule _rule;
    private RuleEditor _editor;

    [SetUp]
    public void SetUp()
    {
        _root = new CategoryNode(null, "Everything", isItem: false);
        _barter = Add(_root, "barter", isItem: false);
        _tools = Add(_barter, "tools", isItem: false);
        _pliers = Add(_tools, "pliers", isItem: true);
        _drill = Add(_tools, "drill", isItem: true);
        _coffee = Add(_barter, "coffee", isItem: true);
        _rule = new ContainerRule();
        _editor = new RuleEditor(_root, _rule);
    }

    [Test]
    public void NewRule_AllowsEverything()
    {
        Assert.That(_root.State, Is.EqualTo(CheckState.On));
        Assert.That(_rule.Allows("unknown", []), Is.True);
    }

    [Test]
    public void OnlyOneItem_CanBeAllowed()
    {
        _editor.Toggle(Line(_root));
        _editor.Toggle(Line(_pliers));

        Assert.That(new[] { _root.State, _tools.State, _pliers.State, _drill.State }, Is.EqualTo(new[] { CheckState.Mixed, CheckState.Mixed, CheckState.On, CheckState.Off }));
        Assert.That(_rule.Allows("pliers", ["tools", "barter"]), Is.True);
        Assert.That(_rule.Allows("drill", ["tools", "barter"]), Is.False);
        Assert.That(_rule.Allows("coffee", ["barter"]), Is.False);
    }

    [Test]
    public void CategoryWithException_CoversItemsAddedLater()
    {
        _editor.Set(_root, false);
        _editor.Set(_barter, true);
        _editor.Set(_drill, false);

        Assert.That(_rule.Allows("new tool", ["tools", "barter"]), Is.True);
        Assert.That(_rule.Allows("drill", ["tools", "barter"]), Is.False);
    }

    [Test]
    public void SettingACategory_RemovesExceptionsBelowIt()
    {
        _editor.Set(_drill, false);
        _editor.Set(_barter, true);

        Assert.That(_barter.State, Is.EqualTo(CheckState.On));
        Assert.That(_rule.Items, Is.Empty);
        Assert.That(_rule.Categories, Is.Empty);
    }

    [Test]
    public void TogglingAMixedCategory_AllowsAllOfIt()
    {
        _editor.Set(_drill, false);
        _editor.Toggle(Line(_tools));

        Assert.That(_tools.State, Is.EqualTo(CheckState.On));
        Assert.That(_rule.Allows("drill", ["tools", "barter"]), Is.True);
    }

    [Test]
    public void TurningAnExceptionBack_LeavesNoEntry()
    {
        _editor.Toggle(Line(_coffee));
        _editor.Toggle(Line(_coffee));

        Assert.That(_rule.Items, Is.Empty);
        Assert.That(_root.State, Is.EqualTo(CheckState.On));
    }

    [Test]
    public void ToggleDuringSearch_ChangesOnlyTheMatches()
    {
        _editor.Toggle(Line(_barter, "drill"));

        Assert.That(_rule.Categories, Is.Empty);
        Assert.That(_rule.Items, Is.EqualTo(new Dictionary<string, bool> { ["drill"] = false }));
        Assert.That(new[] { _pliers.State, _drill.State, _coffee.State }, Is.EqualTo(new[] { CheckState.On, CheckState.Off, CheckState.On }));
    }

    [Test]
    public void StateDuringSearch_IsThatOfTheMatches()
    {
        _editor.Set(_drill, false);

        Assert.That(Line(_barter, "drill").State, Is.EqualTo(CheckState.Off));
        Assert.That(Line(_barter, "pliers").State, Is.EqualTo(CheckState.On));
        Assert.That(Line(_barter).State, Is.EqualTo(CheckState.Mixed));
    }

    [Test]
    public void ToggleDuringSearch_Twice_RestoresTheRule()
    {
        // "i" is in pliers and drill, but not in tools or coffee.
        _editor.Toggle(Line(_root, "i"));
        Assert.That(new[] { _pliers.State, _drill.State, _coffee.State }, Is.EqualTo(new[] { CheckState.Off, CheckState.Off, CheckState.On }));

        _editor.Toggle(Line(_root, "i"));
        Assert.That(_rule.Items, Is.Empty);
        Assert.That(_root.State, Is.EqualTo(CheckState.On));
    }

    [Test]
    public void SearchForACategory_ChangesAllOfIt()
    {
        _editor.Toggle(Line(_barter, "tools"));

        Assert.That(_rule.Categories, Is.EqualTo(new Dictionary<string, bool> { ["tools"] = false }));
        Assert.That(_rule.Allows("new tool", ["tools", "barter"]), Is.False);
        Assert.That(_coffee.State, Is.EqualTo(CheckState.On));
    }

    [Test]
    public void Search_ListsMatchesWithTheirCategories()
    {
        Assert.That(List("drill").Select(line => (line.Node, line.Depth, line.IsPartial)),
            Is.EqualTo(new[] { (_root, 0, true), (_barter, 1, true), (_tools, 2, true), (_drill, 3, false) }));
        Assert.That(List("nothing"), Is.Empty);
    }

    [Test]
    public void OwnedOnly_HidesTheRestAlsoDuringSearch()
    {
        _root.OwnedCount = _barter.OwnedCount = _tools.OwnedCount = _pliers.OwnedCount = 1;

        Assert.That(CategoryFilter.List(_root, new[] { _root, _barter, _tools }, "", isOwnedOnly: true).Select(line => line.Node), Is.EqualTo(new[] { _root, _barter, _tools, _pliers }));
        Assert.That(CategoryFilter.List(_root, [], "i", isOwnedOnly: true).Last().Node, Is.EqualTo(_pliers));
    }

    [Test]
    public void Clone_IsIndependent()
    {
        var copy = _rule.Clone();
        _editor.Set(_drill, false);

        Assert.That(copy.Allows("drill", new List<string> { "tools", "barter" }), Is.True);
    }

    private ListedNode Line(CategoryNode node, string search = "") => List(search).Single(line => line.Node == node);

    private List<ListedNode> List(string search) => CategoryFilter.List(_root, new[] { _root, _barter, _tools }, search, isOwnedOnly: false);

    private static CategoryNode Add(CategoryNode parent, string id, bool isItem)
    {
        var node = new CategoryNode(id, id, isItem) { SearchText = id };
        parent.Add(node);
        return node;
    }
}
