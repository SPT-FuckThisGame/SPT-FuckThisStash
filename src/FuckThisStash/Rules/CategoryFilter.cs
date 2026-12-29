using System;
using System.Collections.Generic;

namespace FuckThisStash.Rules;

/// <summary>Works out which lines of the category tree are listed.</summary>
internal sealed class CategoryFilter
{
    private readonly List<ListedNode> _lines = new();
    private readonly ICollection<CategoryNode> _expanded;
    private readonly string _search;
    private readonly bool _isOwnedOnly;

    private CategoryFilter(ICollection<CategoryNode> expanded, string search, bool isOwnedOnly)
    {
        _expanded = expanded;
        _search = search;
        _isOwnedOnly = isOwnedOnly;
    }

    /// <param name="expanded">Categories whose contents are listed. A search ignores this and lists every match.</param>
    /// <param name="search">Text to look for in names, or empty.</param>
    internal static List<ListedNode> List(CategoryNode root, ICollection<CategoryNode> expanded, string search, bool isOwnedOnly)
    {
        var filter = new CategoryFilter(expanded, search, isOwnedOnly);
        if (search.Length == 0) filter.AddExpanded(root, 0);
        else filter.AddMatches(root, 0, new List<CategoryNode>());
        return filter._lines;
    }

    private void AddExpanded(CategoryNode node, int depth)
    {
        if (_isOwnedOnly && node.OwnedCount == 0) return;
        _lines.Add(new ListedNode(node, depth) { Targets = new[] { node } });
        if (!_expanded.Contains(node)) return;
        foreach (var child in node.Children) AddExpanded(child, depth + 1);
    }

    /// <param name="matches">Receives the topmost matching nodes.</param>
    private void AddMatches(CategoryNode node, int depth, List<CategoryNode> matches)
    {
        if (_isOwnedOnly && node.OwnedCount == 0) return;
        if (node.SearchText != null && node.SearchText.IndexOf(_search, StringComparison.CurrentCultureIgnoreCase) >= 0)
        {
            matches.Add(node);
            AddAll(node, depth);
            return;
        }

        var index = _lines.Count;
        var below = new List<CategoryNode>();
        foreach (var child in node.Children) AddMatches(child, depth + 1, below);
        if (below.Count == 0) return;
        _lines.Insert(index, new ListedNode(node, depth) { Targets = below });
        matches.AddRange(below);
    }

    /// <summary>A category that matches is listed with everything in it.</summary>
    private void AddAll(CategoryNode node, int depth)
    {
        if (_isOwnedOnly && node.OwnedCount == 0) return;
        _lines.Add(new ListedNode(node, depth) { Targets = new[] { node } });
        foreach (var child in node.Children) AddAll(child, depth + 1);
    }
}
