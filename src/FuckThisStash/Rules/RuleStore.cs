using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace FuckThisStash.Rules;

/// <summary>The rules of one profile, by container item id. Every change is written to disk at once.</summary>
internal sealed class RuleStore
{
    private static RuleStore _current;

    private readonly string _profileId;
    private readonly string _path;
    private readonly Dictionary<string, ContainerRule> _rules;

    private RuleStore(string profileId)
    {
        _profileId = profileId;
        _path = Path.Combine(ModPaths.ConfigDir, profileId + ".json");
        _rules = Load();
    }

    /// <summary>Raised after a rule changed, so that markers can update.</summary>
    internal static event Action Changed;

    internal static RuleStore For(string profileId)
    {
        if (_current?._profileId != profileId) _current = new RuleStore(profileId);
        return _current;
    }

    /// <summary>The rule of a container, or null when it was never configured.</summary>
    internal ContainerRule Find(string containerId) => _rules.TryGetValue(containerId, out var rule) ? rule : null;

    /// <summary>The rule of a container the user switched on, or null.</summary>
    internal ContainerRule FindEnabled(string containerId) => Find(containerId) is { Enabled: true } rule ? rule : null;

    internal void Set(string containerId, ContainerRule rule) => Set(new[] { new KeyValuePair<string, ContainerRule>(containerId, rule) });

    internal void Set(IEnumerable<KeyValuePair<string, ContainerRule>> rules)
    {
        foreach (var pair in rules) _rules[pair.Key] = pair.Value;
        Save();
        Changed?.Invoke();
    }

    private Dictionary<string, ContainerRule> Load()
    {
        if (!File.Exists(_path)) return new Dictionary<string, ContainerRule>();
        try
        {
            return RuleFile.Parse(File.ReadAllText(_path));
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            // The next save would overwrite the user's rules, so the unreadable file is kept under another name.
            var backup = _path + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unreadable";
            File.Copy(_path, backup, overwrite: true);
            Plugin.Log.LogError($"{_path} can't be read, no container is managed. A copy was saved as {backup}. {exception.Message}");
            return new Dictionary<string, ContainerRule>();
        }
    }

    private void Save()
    {
        Directory.CreateDirectory(ModPaths.ConfigDir);
        // Writing to a second file first keeps the old rules intact when the game is closed in between.
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, RuleFile.Write(_rules));
        if (File.Exists(_path)) File.Replace(temporary, _path, null);
        else File.Move(temporary, _path);
    }
}
