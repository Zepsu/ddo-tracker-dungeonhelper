using System.Text.Json;
using System.Text.Json.Serialization;

namespace DungeonTracker.Models;

/// <summary>
/// Companion live / planned build document (API schemaVersion 1).
/// </summary>
public sealed class LiveCharacterDocument
{
    public int SchemaVersion { get; set; } = 1;
    public string Role { get; set; } = "live";
    public LiveCharacterMeta? Meta { get; set; }
    public LiveCharacterLife? Life { get; set; }
    public LiveCharacterTomes? Tomes { get; set; }
    public LiveCharacterBuild? Build { get; set; }
}

/// <summary>
/// Shallow merge patch for PUT …/live/partial.
/// </summary>
public sealed class LiveCharacterPartialPatch
{
    public LiveCharacterMeta? Meta { get; set; }
    public LiveCharacterLife? Life { get; set; }
    public LiveCharacterTomes? Tomes { get; set; }
    public LiveCharacterBuildPartial? Build { get; set; }
}

public sealed class LiveCharacterMeta
{
    public string? Source { get; set; }
    public string? CapturedAt { get; set; }

    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? GameCharacterId { get; set; }

    public List<string>? Incomplete { get; set; }
}

public sealed class LiveCharacterLife
{
    public string? Name { get; set; }
    public string? Race { get; set; }
    public string? Alignment { get; set; }
    public List<LiveSpecialFeat>? SpecialFeats { get; set; }
}

public sealed class LiveSpecialFeat
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "Special";
    public int? Stacks { get; set; }
}

public sealed class LiveCharacterTomes
{
    public int? Str { get; set; }
    public int? Dex { get; set; }
    public int? Con { get; set; }
    public int? Int { get; set; }
    public int? Wis { get; set; }
    public int? Cha { get; set; }
    public Dictionary<string, int>? Skills { get; set; }
}

public sealed class LiveAbilitySpend
{
    public int? Available { get; set; }
    public int? Str { get; set; }
    public int? Dex { get; set; }
    public int? Con { get; set; }
    public int? Int { get; set; }
    public int? Wis { get; set; }
    public int? Cha { get; set; }
}

public sealed class LiveCharacterBuild
{
    public int? Level { get; set; }

    /// <summary>Up to three class names (null padding allowed).</summary>
    public List<string?>? Classes { get; set; }

    public LiveAbilitySpend? AbilitySpend { get; set; }
    public Dictionary<string, string>? LevelAbilityBumps { get; set; }
    public List<LiveBuildLevelEntry>? Levels { get; set; }
    public LiveTreeSpendBlock? EnhancementTrees { get; set; }
    public LiveTreeSpendBlock? DestinyTrees { get; set; }
    public LiveReaperBlock? Reaper { get; set; }
    public List<LiveTrainedSpell>? TrainedSpells { get; set; }
}

/// <summary>Partial build section — only include changed domains.</summary>
public sealed class LiveCharacterBuildPartial
{
    public int? Level { get; set; }
    public List<string?>? Classes { get; set; }
    public LiveAbilitySpend? AbilitySpend { get; set; }
    public Dictionary<string, string>? LevelAbilityBumps { get; set; }
    public List<LiveBuildLevelEntry>? Levels { get; set; }
    public LiveTreeSpendBlock? EnhancementTrees { get; set; }
    public LiveTreeSpendBlock? DestinyTrees { get; set; }
    public LiveReaperBlock? Reaper { get; set; }
    public List<LiveTrainedSpell>? TrainedSpells { get; set; }
}

public sealed class LiveBuildLevelEntry
{
    public string? Class { get; set; }
    public List<LiveFeatEntry>? Feats { get; set; }
    public List<string>? Skills { get; set; }
}

public sealed class LiveFeatEntry
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "Standard";
}

public sealed class LiveTreeSpendBlock
{
    public List<string>? Selected { get; set; }
    public string? Tier5 { get; set; }
    public List<LiveTreeSpendEntry>? Spend { get; set; }
}

public sealed class LiveTreeSpendEntry
{
    public string TreeName { get; set; } = string.Empty;
    public int? TreeVersion { get; set; }
    public List<LiveTrainedEnhancement>? Trained { get; set; }
}

public sealed class LiveTrainedEnhancement
{
    public string EnhancementName { get; set; } = string.Empty;
    public string? Selection { get; set; }
    public int Ranks { get; set; } = 1;
}

public sealed class LiveReaperBlock
{
    public int? PointsAvailable { get; set; }
    public List<LiveTreeSpendEntry>? Spend { get; set; }
}

public sealed class LiveTrainedSpell
{
    public string Class { get; set; } = string.Empty;
    public int Level { get; set; }
    public string Name { get; set; } = string.Empty;
}

public enum LiveTreeDomain
{
    Enhancements,
    Destiny,
    Reaper
}

public sealed class DdoTrackerApiInfo
{
    public int? ApiVersion { get; set; }
    public int? QuestCatalogCount { get; set; }
    public string? Docs { get; set; }
    public string? OpenApi { get; set; }

    [JsonIgnore]
    public Dictionary<string, bool> FeatureFlags { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    public bool FeatureEnabled(string name) =>
        FeatureFlags.TryGetValue(name, out var enabled) && enabled;
}
