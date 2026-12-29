using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT.HandBook;

namespace FuckThisStash.Rules;

/// <summary>The handbook category of every item.</summary>
internal static class ItemCategories
{
    private static readonly Dictionary<string, IReadOnlyList<string>> Paths = new();
    private static readonly Dictionary<string, string> Parents = new();
    private static Handbook _source;

    /// <summary>Categories of an item or category, innermost first. Empty for items without a handbook entry.</summary>
    internal static IReadOnlyList<string> PathOf(string id)
    {
        Refresh();
        if (Paths.TryGetValue(id, out var path)) return path;
        var result = new List<string>();
        for (var current = id; Parents.TryGetValue(current, out var parent) && !string.IsNullOrEmpty(parent) && !result.Contains(parent); current = parent)
        {
            result.Add(parent);
        }

        Paths.Add(id, result);
        return result;
    }

    private static void Refresh()
    {
        var handbook = Singleton<Handbook>.Instance ?? throw new InvalidOperationException("The handbook is not loaded yet.");
        if (handbook == _source) return;
        _source = handbook;
        Paths.Clear();
        Parents.Clear();
        foreach (var category in handbook.Categories) Parents[category.Id] = category.ParentId;
        foreach (var item in handbook.Items) Parents[item.Id] = item.ParentId;
    }
}
