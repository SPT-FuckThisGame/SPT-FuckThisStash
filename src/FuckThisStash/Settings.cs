using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using FuckThisStash.Planning;
using FuckThisStash.Tiles;

namespace FuckThisStash;

/// <summary>
/// All BepInEx settings. The persisted section and key are short and stable: never rename them once shipped, or users
/// lose their saved values. Everything the user sees is display metadata supplied through <see cref="Describe"/>.
/// </summary>
internal static class Settings
{
    private const string GeneralCategory = "1. General";
    private const string SortCategory = "2. Sort order";
    private const string UnloadCategory = "3. Unload";
    private const string UnloadAmmoCategory = "4. Unload ammo";
    private const string MarkerCategory = "5. Marker";
    private const string CapacityCategory = "6. Free space";
    private const string DebugCategory = "9. Debug";

    private static readonly SortOption[] DefaultCriteria =
    {
        SortOption.LargestContainerFirst, SortOption.LargestItemFirst, SortOption.ItemType, SortOption.Off, SortOption.Off
    };

    private static readonly ConfigEntry<SortOption>[] Criteria = new ConfigEntry<SortOption>[DefaultCriteria.Length];

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<bool> MergeStacks;
    internal static ConfigEntry<bool> FoldWeapons;
    internal static ConfigEntry<bool> FoldPacks;
    internal static ConfigEntry<bool> UnloadEquippedGear;
    internal static ConfigEntry<bool> UnloadSecureContainer;
    internal static ConfigEntry<bool> OrganizeAfterUnload;
    internal static ConfigEntry<KeyboardShortcut> UnloadHotkey;
    internal static ConfigEntry<bool> UnloadAmmoPacks;
    internal static ConfigEntry<bool> Rotate;
    internal static ConfigEntry<bool> BottomUp;
    internal static ConfigEntry<int> FreeRows;
    internal static ConfigEntry<bool> SortTraders;
    internal static ConfigEntry<bool> ShowMarker;
    internal static ConfigEntry<float> MarkerOpacity;
    internal static ConfigEntry<bool> ShowCapacity;
    internal static ConfigEntry<bool> ShowCapacityOnCharacter;
    internal static ConfigEntry<bool> ShowCapacityInFlea;
    internal static ConfigEntry<CounterPosition> CapacityPosition;
    internal static ConfigEntry<CapacityDisplay> CapacityDisplay;
    internal static ConfigEntry<bool> ColorCapacity;
    internal static ConfigEntry<bool> CountNestedContainers;
    internal static ConfigEntry<bool> DebugLogging;
    internal static ConfigEntry<KeyboardShortcut> DebugLoggingHotkey;

    /// <summary>Raised after any setting was changed.</summary>
    internal static event Action Changed;

    /// <summary>Binds all entries; ConfigurationManager lists categories in this order and settings by descending Order.</summary>
    internal static void Bind(ConfigFile config)
    {
        Enabled = config.Bind("General", "Enabled", true,
            Describe(GeneralCategory, "Enabled", 100, "Replaces the game's sort button and adds Organize. Restart required."));
        MergeStacks = config.Bind("General", "MergeStacks", true,
            Describe(GeneralCategory, "Merge stacks", 90, "Merge partial stacks before sorting. Found-in-raid and other items are never merged with each other."));
        FoldWeapons = config.Bind("General", "FoldWeapons", true,
            Describe(GeneralCategory, "Fold weapons", 80, "Fold weapons before sorting. With the Foldables mod also headsets."));
        FoldPacks = config.Bind("General", "FoldPacks", true,
            Describe(GeneralCategory, "Fold empty packs", 70, "Fold empty backpacks and rigs. Needs the Foldables mod."));

        for (var i = 0; i < Criteria.Length; i++)
        {
            Criteria[i] = config.Bind("Sorting", "Criterion" + (i + 1), DefaultCriteria[i],
                Describe(SortCategory, "Sort by (" + (i + 1) + ")", 100 - i,
                    "Later criteria only decide between items that are equal in all earlier ones. The order of the item types is in BepInEx/config/FuckThisStash/sort-order.json."));
        }

        Rotate = config.Bind("Sorting", "Rotate", true,
            Describe(SortCategory, "Rotate items", 50, "Rotate an item when it then fits further up. When off, items are only rotated if they fit nowhere otherwise."));
        FreeRows = config.Bind("Sorting", "FreeRows", 0,
            Describe(SortCategory, "Free rows at the top", 40, "Rows of the stash that stay empty. They are used when the items don't fit otherwise. Containers don't have free rows.",
                new AcceptableValueRange<int>(0, 10)));
        BottomUp = config.Bind("Sorting", "BottomUp", false,
            Describe(SortCategory, "Sort from the bottom up", 30, "Fill containers from the last row instead of the first."));
        SortTraders = config.Bind("Sorting", "SortTraders", false,
            Describe(SortCategory, "Sort trader stock", 20, "Use the same order for the goods of traders. Applies the next time a trader is opened."));

        UnloadEquippedGear = config.Bind("Unload", "EquippedGear", false,
            Describe(UnloadCategory, "Include equipped gear", 100, "Also take off found-in-raid weapons, armor, rig, backpack and other gear. Their contents are unloaded either way."));
        UnloadSecureContainer = config.Bind("Unload", "SecureContainer", true,
            Describe(UnloadCategory, "Include secure container", 90, "Also unload found-in-raid items from your secure container."));
        OrganizeAfterUnload = config.Bind("Unload", "OrganizeAfterwards", false,
            Describe(UnloadCategory, "Organize afterwards", 80, "Run Organize after unloading. Items that didn't fit before are then tried again."));
        UnloadHotkey = config.Bind("Unload", "Hotkey", KeyboardShortcut.Empty,
            Describe(UnloadCategory, "Unload hotkey", 70, "Works while the stash is shown. Unbound by default."));

        UnloadAmmoPacks = config.Bind("UnloadAmmo", "Packs", false,
            Describe(UnloadAmmoCategory, "Include ammo packs", 100, "Unload ammo also empties ammo packs and throws the empty packs away. When off, only magazines and chambers are emptied."));

        ShowMarker = config.Bind("Marker", "Show", true,
            Describe(MarkerCategory, "Show cogwheel", 100, "Show a cogwheel on managed containers, colored by priority."));
        MarkerOpacity = config.Bind("Marker", "Opacity", 0.8f,
            Describe(MarkerCategory, "Opacity", 90, "Opacity of the cogwheel.", new AcceptableValueRange<float>(0.1f, 1f)));

        ShowCapacity = config.Bind("Capacity", "Show", true,
            Describe(CapacityCategory, "Show free space", 100, "Show on every container how full it is, including containers inside it. Has no effect while SPT-FreeSpace is installed, which shows the same."));
        ShowCapacityOnCharacter = config.Bind("Capacity", "ShowOnCharacter", true,
            Describe(CapacityCategory, "Show on character and in raid", 98, "Also show the number on what you wear and carry. When off, it is only shown on containers in the stash."));
        ShowCapacityInFlea = config.Bind("Capacity", "ShowInFlea", true,
            Describe(CapacityCategory, "Show on the flea market", 96, "Also show the number on offers and while you pick items for your own offer."));
        CapacityPosition = config.Bind("Capacity", "Position", CounterPosition.TopLeft,
            Describe(CapacityCategory, "Position", 90, "In a corner, the number moves down to stay clear of names and icons, and is hidden when there is no room. Under the cogwheel, it is always in the middle, also on containers without a cogwheel."));
        CapacityDisplay = config.Bind("Capacity", "Display", Tiles.CapacityDisplay.Used,
            Describe(CapacityCategory, "First number", 80, "Show the used or the available cells before the total."));
        ColorCapacity = config.Bind("Capacity", "Color", true,
            Describe(CapacityCategory, "Color by fullness", 70, "Green when empty, yellow at half, red when full."));
        CountNestedContainers = config.Bind("Capacity", "CountNested", true,
            Describe(CapacityCategory, "Count containers inside as used", 60, "When off, the cells that containers inside take are left out of the total."));

        DebugLogging = config.Bind("Debug", "Logging", false,
            Describe(DebugCategory, "Debug logging", 100, "Write extra diagnostics to BepInEx/LogOutput.log.", advanced: true));
        DebugLoggingHotkey = config.Bind("Debug", "LoggingHotkey", KeyboardShortcut.Empty,
            Describe(DebugCategory, "Toggle debug logging hotkey", 90, "Toggles Debug logging on and off. Unbound by default.", advanced: true));

        config.SettingChanged += (_, _) => Changed?.Invoke();
    }

    /// <param name="only">Replaces all configured criteria, for one-off sorts.</param>
    internal static SortSettings GetSortSettings(SortOption only = SortOption.Off)
    {
        var criteria = new List<SortCriterion>();
        if (only != SortOption.Off) criteria.Add(ToCriterion(only));
        else
        {
            foreach (var entry in Criteria)
            {
                if (entry.Value != SortOption.Off) criteria.Add(ToCriterion(entry.Value));
            }
        }

        return new SortSettings { Criteria = criteria, Rotate = Rotate.Value, BottomUp = BottomUp.Value, FreeRows = FreeRows.Value };
    }

    private static SortCriterion ToCriterion(SortOption option)
    {
        return option switch
        {
            SortOption.LargestContainerFirst => new SortCriterion(SortKey.ContainerSize, descending: true),
            SortOption.SmallestContainerFirst => new SortCriterion(SortKey.ContainerSize, descending: false),
            SortOption.LargestItemFirst => new SortCriterion(SortKey.ItemSize, descending: true),
            SortOption.SmallestItemFirst => new SortCriterion(SortKey.ItemSize, descending: false),
            SortOption.ItemType => new SortCriterion(SortKey.ItemType, descending: false),
            SortOption.ItemTypeReversed => new SortCriterion(SortKey.ItemType, descending: true),
            SortOption.HeaviestFirst => new SortCriterion(SortKey.Weight, descending: true),
            SortOption.LightestFirst => new SortCriterion(SortKey.Weight, descending: false),
            SortOption.MostValuableFirst => new SortCriterion(SortKey.Value, descending: true),
            SortOption.LeastValuableFirst => new SortCriterion(SortKey.Value, descending: false),
            _ => throw new ArgumentOutOfRangeException(nameof(option), option, null)
        };
    }

    private static ConfigDescription Describe(string category, string displayName, int order, string description,
        AcceptableValueBase range = null, bool advanced = false)
    {
        return new ConfigDescription(description, range, new ConfigurationManagerAttributes
        {
            Category = category,
            DispName = displayName,
            Order = order,
            Description = description,
            IsAdvanced = advanced
        });
    }
}
