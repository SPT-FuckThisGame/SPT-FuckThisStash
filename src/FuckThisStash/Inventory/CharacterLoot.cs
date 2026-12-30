using System.Collections.Generic;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Finds the found-in-raid items on the character.</summary>
/// <remarks>
/// The game takes the mark off everything the player brings into a raid (BaseLocalGame, Profile.SetSpawnedInSession),
/// so after a raid these are the items that were picked up. Ammo and money never carry the mark.
/// </remarks>
internal sealed class CharacterLoot
{
    private CharacterLoot()
    {
    }

    /// <summary>
    /// The items to unload, none of which holds another item in its grids: contents always come out separately. A
    /// container is only listed when nothing would be left in it.
    /// </summary>
    internal List<Item> Items { get; } = new();

    /// <summary>Found-in-raid containers that stay because something else is in them.</summary>
    internal int ContainersInUse { get; private set; }

    internal static CharacterLoot Find(InventoryEquipment equipment)
    {
        var result = new CharacterLoot();
        foreach (var slotName in InventoryEquipment.AllSlotNames)
        {
            if (slotName == EquipmentSlot.Dogtag) continue;
            if (slotName == EquipmentSlot.SecuredContainer && !Settings.UnloadSecureContainer.Value) continue;
            if (equipment.GetSlot(slotName).ContainedItem is not { } worn || worn.PinLockState == EItemPinLockState.Locked) continue;

            // Some slots refuse to give their item away, and a single refused move would stop all others.
            var isRemovable = slotName is not (EquipmentSlot.Pockets or EquipmentSlot.SecuredContainer) && Settings.UnloadEquippedGear.Value &&
                              worn.CurrentAddress.Remove(worn, simulate: true).Succeeded;
            result.Visit(worn, isRemovable);
        }

        return result;
    }

    /// <returns>Whether the item leaves the character.</returns>
    private bool Visit(Item item, bool isRemovable)
    {
        if (item.PinLockState == EItemPinLockState.Locked) return false;
        var isEmptied = true;
        if (item is CompoundItem { Grids: { } grids })
        {
            foreach (var grid in grids)
            {
                foreach (var content in grid.Items) isEmptied &= Visit(content, isRemovable: true);
            }
        }

        if (!isRemovable || !item.SpawnedInSession || item.QuestItem || item.PinLockState != EItemPinLockState.Free) return false;
        if (!isEmptied)
        {
            ContainersInUse++;
            return false;
        }

        Items.Add(item);
        return true;
    }
}
