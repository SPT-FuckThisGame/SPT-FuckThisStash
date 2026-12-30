using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using FuckThisStash.Planning;
using FuckThisStash.Rules;

namespace FuckThisStash.Inventory;

/// <summary>Reads guns into <see cref="GunPart"/> trees and plans which parts to take off.</summary>
internal static class GunFlattener
{
    /// <param name="build">Creates a snapshot of the stash with the given parts as incoming items and the given sizes for the guns.</param>
    /// <returns>The plan and the snapshot it belongs to, or null when no gun would save space.</returns>
    internal static (FlattenPlan Plan, GameSnapshot Snapshot)? Plan(IEnumerable<Weapon> guns,
        Func<IReadOnlyList<Item>, IReadOnlyDictionary<Item, IntVec2>, GameSnapshot> build, SortSettings settings)
    {
        var items = new Dictionary<string, Item>();
        var candidates = new List<(GunPart, IReadOnlyList<FlattenOption>)>();
        foreach (var gun in guns)
        {
            if (Read(gun, items) is not { } tree) continue;
            var options = FlattenOptions.Find(tree);
            if (options.Count > 0) candidates.Add((tree, options));
        }

        GameSnapshot snapshot = null;
        var plan = FlattenPlanner.Plan(candidates, choices =>
        {
            var parts = choices.SelectMany(choice => choice.Option.Parts).Select(part => items[part.Id]).ToArray();
            var sizes = choices.ToDictionary(choice => items[choice.Gun.Id], choice => new IntVec2(choice.Option.Width, choice.Option.Height));
            snapshot = build(parts, sizes);
            return snapshot.Stash;
        }, settings);
        return plan == null ? null : (plan, snapshot);
    }

    /// <summary>Whether the gun may be touched and taking parts off would make it lower.</summary>
    internal static bool CanFlatten(Weapon gun, RuleStore rules)
    {
        if (gun.PinLockState != EItemPinLockState.Free || gun.GetAllParentItems().Any(parent => Containers.IsContentLocked(parent, rules))) return false;
        return Read(gun, new Dictionary<string, Item>()) is { } tree && FlattenOptions.Find(tree).Count > 0;
    }

    /// <returns>Null when the game comes to a different size, for example because a mod changes how it is calculated.</returns>
    private static GunPart Read(Weapon gun, Dictionary<string, Item> items)
    {
        var tree = Read(gun, isRemovable: false, isHiddenByFolding: false, items);
        var (width, height) = tree.SizeWithout(Array.Empty<GunPart>());
        var size = gun.CalculateCellSize();
        if (size.X == width && size.Y == height) return tree;
        Plugin.LogDebug($"Flatten: skipped {gun.StringTemplateId}, expected {width}x{height} but the game says {size.X}x{size.Y}");
        return null;
    }

    private static GunPart Read(Item item, bool isRemovable, bool isHiddenByFolding, Dictionary<string, Item> items)
    {
        items[item.Id] = item;
        var template = item.Template;
        var foldable = item.GetItemComponent<FoldableComponent>();
        var foldedSlot = foldable?.FoldedSlot;
        var children = new List<GunPart>();
        if (item is ContainerCollection { MergesWithChildren: true } collection)
        {
            foreach (var container in collection.Containers)
            {
                if (!container.MergesWithChildren()) continue;
                foreach (var child in container.Items)
                {
                    if (child == null) continue;
                    var canRemove = container is Slot && child.CurrentAddress.Remove(child, simulate: true).Succeeded;
                    children.Add(Read(child, canRemove, foldedSlot != null && container.Pointer == foldedSlot.Pointer, items));
                }
            }
        }

        return new GunPart
        {
            Id = item.Id,
            Width = item.Width,
            Height = item.Height,
            Extent = new PartExtent(template.ExtraSizeLeft, template.ExtraSizeRight, template.ExtraSizeUp, template.ExtraSizeDown, template.ExtraSizeForceAdd),
            IsRemovable = isRemovable,
            IsFolded = foldable is { Folded: true },
            FoldReduction = foldable?.SizeReduceRight ?? 0,
            IsHiddenByFolding = isHiddenByFolding,
            Children = children
        };
    }
}
