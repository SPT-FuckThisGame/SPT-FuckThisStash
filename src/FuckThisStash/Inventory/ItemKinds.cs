using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Maps the game's item classes to <see cref="ItemKind"/>.</summary>
/// <remarks>Classification and default order are taken from StashManagementHelper by Markosz (MIT, see THIRD_PARTY_NOTICES.md).</remarks>
internal static class ItemKinds
{
    internal static ItemKind Of(Item item)
    {
        // Derived classes come before their base: SpecialWeapon is a Weapon, SpecialScope a Mod, headgear and face covers ArmoredEquipment.
        return item switch
        {
            SpecialScope or SpecialWeapon => ItemKind.NightAndThermalVision,
            Armor => ItemKind.Armor,
            ArmorPlate => ItemKind.BallisticPlates,
            Visors => ItemKind.Eyewear,
            Headwear => ItemKind.Headgear,
            FaceCover => ItemKind.Facecovers,
            ArmoredEquipment => ItemKind.HeadgearArmor,
            Knife => ItemKind.Melee,
            Weapon => ItemKind.Weapons,
            Magazine => ItemKind.Magazines,
            Ammo or AmmoBox => ItemKind.Ammo,
            Meds => ItemKind.Meds,
            Food => ItemKind.Food,
            Drink => ItemKind.Drink,
            Mod => ItemKind.Mods,
            ThrowWeap => ItemKind.Grenades,
            BarterItem => ItemKind.Barter,
            Vest => ItemKind.Rigs,
            Headphones => ItemKind.Headsets,
            Key => ItemKind.Keys,
            SimpleContainer => ItemKind.Containers,
            Backpack => ItemKind.Backpacks,
            RepairKit => ItemKind.RepairKits,
            SpecItem => ItemKind.SpecialEquipment,
            Money => ItemKind.Money,
            Info => ItemKind.Info,
            ArmBand => ItemKind.Armband,
            _ => ItemKind.Other
        };
    }
}
