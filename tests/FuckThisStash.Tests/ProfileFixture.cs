using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using FuckThisStash.Planning;
using NUnit.Framework;

namespace FuckThisStash.Tests;

/// <summary>Loads the reduced copies of real SPT 4.0 stashes. They hold sizes, positions and filters, but no ids or names.</summary>
internal static class ProfileFixture
{
    [Flags]
    private enum ItemFlags
    {
        Fir = 1,
        Backpack = 2,
        Folded = 4,
        Case = 8
    }

    /// <param name="settings">Rules for a container, from whether it is a case (not a backpack or rig) and the number of templates.</param>
    internal static StashSnapshot Load(string name, Func<bool, int, ContainerSettings> settings)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", $"profile-{name}.json")));
        var data = document.RootElement;
        var filterData = data.GetProperty("filters").EnumerateArray().Select(filter => (Accepted: filter[0].GetString(), Excluded: filter[1].GetString())).ToArray();
        var templates = filterData[0].Accepted.Length;
        var filters = new FilterTable(filterData.Length, templates);
        for (var filter = 0; filter < filterData.Length; filter++)
        {
            for (var template = 0; template < templates; template++)
            {
                filters.Set(filter, template, filterData[filter].Accepted[template] == '1', filterData[filter].Excluded[template] == '1');
            }
        }

        var gridSets = data.GetProperty("gridSets").EnumerateArray()
            .Select(set => set.EnumerateArray().Select(grid => new GridSnapshot(grid[0].GetInt32(), grid[1].GetInt32(), grid[2].GetInt32())).ToArray()).ToArray();
        var root = new ItemSnapshot
        {
            Id = "stash", TemplateId = "stash",
            Grids = [new GridSnapshot(data.GetProperty("width").GetInt32(), data.GetProperty("height").GetInt32(), 0)]
        };
        var rows = data.GetProperty("items").EnumerateArray().Select(row => row.EnumerateArray().Select(value => value.GetInt32()).ToArray()).ToArray();
        var items = new ItemSnapshot[rows.Length];
        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            var flags = (ItemFlags)row[8];
            var parent = row[1] < 0 ? root : items[row[1]];
            var isContainer = row[11] >= 0;
            items[i] = new ItemSnapshot
            {
                Id = i.ToString("00000"), Template = row[0], TemplateId = $"t{row[0]:0000}", Width = row[6], Height = row[7],
                IsFir = flags.HasFlag(ItemFlags.Fir), IsBackpack = flags.HasFlag(ItemFlags.Backpack), IsFolded = flags.HasFlag(ItemFlags.Folded),
                Pin = (PinState)row[9], TypeRank = row[10], Grids = isContainer ? gridSets[row[11]] : [],
                Settings = isContainer ? settings(flags.HasFlag(ItemFlags.Case), templates) : null,
                Position = new Placement(parent, row[2], row[3], row[4], row[5] == 1)
            };
            parent.Children.Add(items[i]);
        }

        return new StashSnapshot(root, filters, data.GetProperty("maxNestedBackpacks").GetInt32());
    }
}
