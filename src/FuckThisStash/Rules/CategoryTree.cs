using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.HandBook;
using EFT.InventoryLogic;
using FuckThisStash.Inventory;

namespace FuckThisStash.Rules;

/// <summary>Builds the category tree of the rule window from the handbook.</summary>
internal static class CategoryTree
{
    /// <summary>All categories and items the container can hold.</summary>
    /// <remarks>
    /// Leaves out items without a handbook entry or in a category without a name. Those are parts such as armor inserts,
    /// which never lie in a grid on their own.
    /// </remarks>
    /// <param name="ownedCounts">Number of items in the stash by template.</param>
    internal static CategoryNode Build(CompoundItem container, IReadOnlyDictionary<string, int> ownedCounts)
    {
        var handbook = Singleton<Handbook>.Instance;
        var templates = Singleton<ItemFactory>.Instance.ItemTemplates;
        var children = handbook.Categories.Concat(handbook.Items).ToLookup(data => data.ParentId ?? "");
        var itemIds = new HashSet<string>(handbook.Items.Select(data => data.Id));
        var root = new CategoryNode(null, "Everything", isItem: false);
        AddChildren(root, "");
        return root;

        void AddChildren(CategoryNode parent, string parentId)
        {
            var nodes = new List<(int Order, CategoryNode Node)>();
            foreach (var data in children[parentId])
            {
                var node = itemIds.Contains(data.Id) ? CreateItem(templates, container, data.Id, ownedCounts) : CreateCategory(data.Id);
                if (node != null) nodes.Add((data.Order, node));
            }

            foreach (var (_, node) in nodes.OrderBy(entry => entry.Node.IsItem).ThenBy(entry => entry.Order).ThenBy(entry => entry.Node.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                parent.Add(node);
                parent.OwnedCount += node.OwnedCount;
            }
        }

        CategoryNode CreateCategory(string id)
        {
            var name = id.Localized();
            // The game leaves categories unnamed that only hold fixed parts and technical items.
            if (string.IsNullOrWhiteSpace(name)) return null;
            var node = new CategoryNode(id, name, isItem: false) { SearchText = name };
            AddChildren(node, id);
            return node.Children.Count > 0 ? node : null;
        }
    }

    private static CategoryNode CreateItem(Il2CppSystem.Collections.Generic.Dictionary<MongoID, ItemTemplate> templates, CompoundItem container, string id,
        IReadOnlyDictionary<string, int> ownedCounts)
    {
        if (!templates.TryGetValue(id, out var template) || template.QuestItem || !GridFilters.Accepts(container, template)) return null;
        var name = template.NameLocalizationKey.Localized();
        ownedCounts.TryGetValue(id, out var owned);
        return new CategoryNode(id, name, isItem: true) { SearchText = name + "\n" + template.ShortNameLocalizationKey.Localized(), OwnedCount = owned };
    }
}
