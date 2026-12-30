using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FuckThisStash.Rules;

/// <summary>The rules file of one profile. Its format is persisted and the same as on SPT 4.1.</summary>
internal sealed class RuleFile
{
    private const int CurrentVersion = 1;

    /// <remarks>Reading is as lenient as on SPT 4.1, because users edit the file.</remarks>
    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() }
    };

    public int Version { get; set; }

    public Dictionary<string, ContainerRule> Containers { get; set; } = new();

    /// <exception cref="JsonException">The text is no rules file, or one of a newer version of the mod.</exception>
    internal static Dictionary<string, ContainerRule> Parse(string json)
    {
        var file = JsonSerializer.Deserialize<RuleFile>(json, Format);
        if (file?.Containers == null) throw new JsonException("it contains no rules");
        if (file.Version > CurrentVersion) throw new JsonException("it was written by a newer version of the mod");
        return file.Containers;
    }

    internal static string Write(Dictionary<string, ContainerRule> rules)
    {
        return JsonSerializer.Serialize(new RuleFile { Version = CurrentVersion, Containers = rules }, Format);
    }
}
