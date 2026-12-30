using System.Collections.Generic;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>The rounds in magazines, guns, launchers and ammo packs at one moment.</summary>
internal sealed class LoadedAmmo
{
    private readonly bool _includesPacks;

    private LoadedAmmo(bool includesPacks)
    {
        _includesPacks = includesPacks;
    }

    /// <summary>Everything that rounds can be taken out of. Guns and launchers are only listed for their chambers.</summary>
    internal List<ContainerCollection> Holders { get; } = new();

    /// <summary>The stacks that can be taken out now. The game only gives away the topmost stack of a magazine or pack.</summary>
    internal List<Item> Next { get; } = new();

    /// <summary>Number of rounds in all <see cref="Holders"/>.</summary>
    internal int Rounds { get; private set; }

    /// <param name="items">Items in grids; the parts on them are looked at as well.</param>
    /// <param name="includePacks">Whether ammo packs count.</param>
    internal static LoadedAmmo Find(IEnumerable<Item> items, bool includePacks)
    {
        var result = new LoadedAmmo(includePacks);
        foreach (var item in items) result.Visit(item);
        return result;
    }

    private void Visit(Item item)
    {
        // Disposable launchers can't be loaded again.
        if (item is not ContainerCollection holder || (item is AmmoBox && !_includesPacks) || item is Weapon { IsOneOff: true }) return;
        var rounds = 0;
        foreach (var container in holder.Containers)
        {
            switch (container)
            {
                case StackSlot { Last: { } next } stack:
                    rounds += stack.Count;
                    Next.Add(next);
                    break;

                // Chambers and the cylinders of revolvers. A jammed gun keeps its round.
                case Slot { ContainedItem: Ammo round }:
                    if (round.IsUsed || !round.CurrentAddress.Remove(round, simulate: true).Succeeded) break;
                    rounds += round.StackObjectsCount;
                    Next.Add(round);
                    break;

                case Slot { ContainedItem: { } part }:
                    Visit(part);
                    break;
            }
        }

        if (rounds == 0) return;
        Rounds += rounds;
        Holders.Add(holder);
    }
}
