using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using FuckThisStash.Planning;

namespace FuckThisStash.Inventory;

/// <summary>
/// Plans Organize, including which empty managed packs are worth opening. A folded pack takes few cells but holds
/// nothing, so both variants are planned and the better one wins.
/// </summary>
internal sealed class OrganizePlanner
{
    /// <summary>Sets of packs to open that are tried besides opening none.</summary>
    private const int MaxAttempts = 5;

    private readonly Func<IReadOnlyDictionary<Item, bool>, GameSnapshot> _createSnapshot;
    private readonly SortSettings _settings;

    /// <param name="createSnapshot">Describes the stash with the given packs folded (true) or open (false).</param>
    internal OrganizePlanner(Func<IReadOnlyDictionary<Item, bool>, GameSnapshot> createSnapshot, SortSettings settings)
    {
        _createSnapshot = createSnapshot;
        _settings = settings;
    }

    /// <param name="packs">Empty managed packs that can be folded or opened.</param>
    /// <returns>Null when the items don't fit into the stash in any order.</returns>
    internal async Task<OrganizeProposal> PlanAsync(IReadOnlyCollection<CompoundItem> packs)
    {
        var best = await ProposeAsync(packs.ToDictionary(pack => (Item)pack, _ => true));
        var opened = packs.OrderByDescending(GainWhenFull).ToList();
        for (var i = 0; i < MaxAttempts && opened.Count > 0; i++)
        {
            var proposal = await ProposeAsync(packs.ToDictionary(pack => (Item)pack, pack => !opened.Contains(pack)));
            if (proposal == null)
            {
                // No room to open that many at once. The space the first ones free is available to the next pass.
                opened.RemoveRange(opened.Count / 2, opened.Count - opened.Count / 2);
                continue;
            }

            if (best == null || proposal.Plan.After.CompareTo(best.Plan.After) > 0) best = proposal;
            if (opened.RemoveAll(pack => !IsWorthOpening(pack, proposal)) == 0) break;
        }

        return best;
    }

    private async Task<OrganizeProposal> ProposeAsync(Dictionary<Item, bool> foldStates)
    {
        var snapshot = _createSnapshot(foldStates);
        var plan = await Task.Run(() => StashPlanner.PlanOrganize(snapshot.Stash, _settings));
        if (plan == null) return null;
        var toOpen = foldStates.Where(pair => !pair.Value && Containers.IsFolded(pair.Key)).Select(pair => pair.Key).ToArray();
        var opening = toOpen.Length == 0 ? null : OpeningPlan.TryCreate(snapshot.Stash, plan, new HashSet<ItemSnapshot>(toOpen.Select(snapshot.SnapshotOf)));
        if (toOpen.Length > 0 && opening == null) return null;
        return new OrganizeProposal
        {
            Snapshot = snapshot,
            Plan = plan,
            ToFold = foldStates.Where(pair => pair.Value && !Containers.IsFolded(pair.Key)).Select(pair => pair.Key).ToArray(),
            ToOpen = toOpen,
            Opening = opening
        };
    }

    /// <summary>Whether the pack takes more cells off the stash than it needs in addition while open.</summary>
    private static bool IsWorthOpening(CompoundItem pack, OrganizeProposal proposal)
    {
        var snapshot = proposal.Snapshot.SnapshotOf(pack);
        var stored = proposal.Plan.Moves.Where(move => move.Value.Container == snapshot).Sum(move => move.Key.Cells);
        return stored > ExtraCellsWhenOpen(pack);
    }

    private static int GainWhenFull(CompoundItem pack) => pack.Grids.Sum(grid => grid.GridWidth * grid.GridHeight) - ExtraCellsWhenOpen(pack);

    private static int ExtraCellsWhenOpen(CompoundItem pack)
    {
        var open = Containers.SizeWhen(pack, folded: false);
        var folded = Containers.SizeWhen(pack, folded: true);
        return open.X * open.Y - folded.X * folded.Y;
    }
}
