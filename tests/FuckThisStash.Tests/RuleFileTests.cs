using System.Collections.Generic;
using System.Text.Json;
using FuckThisStash.Planning;
using FuckThisStash.Rules;
using NUnit.Framework;

namespace FuckThisStash.Tests;

/// <summary>The rules file is persisted, so files of version 0.1.0 (SPT 4.1) have to stay readable.</summary>
[TestFixture]
internal sealed class RuleFileTests
{
    /// <summary>What Newtonsoft.Json wrote in version 0.1.0.</summary>
    private const string FileOfVersion010 = """
        {
          "version": 1,
          "containers": {
            "6b2cefd658152f59ccb14520": {
              "enabled": true,
              "priority": "High",
              "fir": "OnlyFir",
              "containers": "Allow",
              "allowByDefault": false,
              "categories": {
                "5B47574386f77428ca22b33e": true
              },
              "items": {
                "5449016a4bdc2d6f028b456f": false
              }
            }
          }
        }
        """;

    [Test]
    public void Parse_ReadsFileOfVersion010()
    {
        var rule = RuleFile.Parse(FileOfVersion010)["6b2cefd658152f59ccb14520"];

        Assert.That((rule.Enabled, rule.ManageWhenLocked, rule.Priority, rule.Fir, rule.Containers, rule.AllowByDefault),
            Is.EqualTo((true, false, ContainerPriority.High, FirFilter.OnlyFir, NestedContainers.Allow, false)));
        Assert.That(rule.Categories, Is.EqualTo(new Dictionary<string, bool> { ["5B47574386f77428ca22b33e"] = true }));
        Assert.That(rule.Items, Is.EqualTo(new Dictionary<string, bool> { ["5449016a4bdc2d6f028b456f"] = false }));
    }

    [Test]
    public void Write_OnlyAddsNewSettingsToTheFormatOfVersion010()
    {
        const string enabled = "\"enabled\": true,\n";
        var current = FileOfVersion010.ReplaceLineEndings("\n").Replace(enabled, enabled + "      \"manageWhenLocked\": true,\n");

        var written = RuleFile.Write(RuleFile.Parse(current));

        Assert.That(written.ReplaceLineEndings("\n"), Is.EqualTo(current));
    }

    [Test]
    public void Parse_AcceptsWhatUsersLeaveBehindWhenEditing()
    {
        var rules = RuleFile.Parse("""{ "Version": 1, /* mine */ "containers": { "a": { "Enabled": true, "priority": "low", }, }, }""");

        Assert.That((rules["a"].Enabled, rules["a"].Priority), Is.EqualTo((true, ContainerPriority.Low)));
    }

    [TestCase("null")]
    [TestCase("""{ "version": 1, "containers": null }""")]
    [TestCase("""{ "version": 2, "containers": {} }""")]
    [TestCase("""{ "version": 1, "containers": { """)]
    public void Parse_RejectsWhatIsNoRulesFile(string json)
    {
        Assert.That(() => RuleFile.Parse(json), Throws.InstanceOf<JsonException>());
    }
}
