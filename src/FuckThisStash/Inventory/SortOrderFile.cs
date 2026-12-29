using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace FuckThisStash.Inventory;

/// <summary>The order of item types, kept in a file the user can edit.</summary>
internal static class SortOrderFile
{
    private static readonly string Location = Path.Combine(ModPaths.ConfigDir, "sort-order.json");
    private static DateTime _readAt;
    private static int[] _ranks = DefaultRanks();

    internal static int RankOf(ItemKind kind) => _ranks[(int)kind];

    /// <summary>Creates the file with the defaults, or reads it again when it changed. Types missing from it come last.</summary>
    internal static void Refresh()
    {
        try
        {
            if (!File.Exists(Location))
            {
                Directory.CreateDirectory(ModPaths.ConfigDir);
                File.WriteAllText(Location, JsonConvert.SerializeObject(Enum.GetNames(typeof(ItemKind)), Formatting.Indented));
            }

            var changedAt = File.GetLastWriteTimeUtc(Location);
            if (changedAt == _readAt) return;
            _readAt = changedAt;
            _ranks = Parse(JsonConvert.DeserializeObject<List<string>>(File.ReadAllText(Location)));
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            Plugin.Log.LogError($"{Location} can't be used, the default item type order applies: {exception.Message}");
            _ranks = DefaultRanks();
        }
    }

    private static int[] Parse(List<string> names)
    {
        var ranks = DefaultRanks().Select(rank => rank + 1000).ToArray();
        for (var i = 0; i < names.Count; i++)
        {
            if (Enum.TryParse(names[i], out ItemKind kind)) ranks[(int)kind] = i;
            else Plugin.Log.LogWarning($"{Location}: unknown item type '{names[i]}'.");
        }

        return ranks;
    }

    private static int[] DefaultRanks() => Enumerable.Range(0, Enum.GetValues(typeof(ItemKind)).Length).ToArray();
}
