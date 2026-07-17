using System.Globalization;
using System.Text.RegularExpressions;
using DungeonTracker.Models;
using VoK.Sdk.Ddo;
using VoK.Sdk.Enums;
using VoK.Sdk.Properties;

namespace DungeonTracker.Services;

/// <summary>
/// Maps the current in-game character into a DDO Tracker live build document.
/// </summary>
public sealed class LiveSheetBuilder
{
    private static readonly Regex TreeClassSuffix = new(
        @"\s*\([^)]+\)\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Enhancement rank suffix: "..._2" or "..._2_a" / "..._1_f" / "..._2_int" (variant selectors).
    private static readonly Regex EnhancementRankSuffix = new(
        @"^(?<base>.+?)_(?<rank>\d+)(?:_(?<variant>[a-z]+))?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex HeroicPastLifeProp = new(
        @"^Feat_Reincantaion_PastLife_(?<cls>[A-Za-z]+?)(?:_(?<arch>[A-Za-z]+))?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex RacialPastLifeProp = new(
        @"^Feat_Reincarnation_PastLife_(?<race>[A-Za-z]+)_(?<tier>\d)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex HeroicPassivePastLifeProp = new(
        @"^feat_reincarnation_pastlife_(?<cls>[a-z]+)_passive$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex IconicPastLifeProp = new(
        @"^feat_pastlife_(?<name>[a-z]+)_visible$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> DestinyTreeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["draconicincarnation"] = "Draconic Incarnation",
        ["magusoftheeclipse"] = "Magus of the Eclipse",
        ["shadowdancer"] = "Shadowdancer",
        ["exaltedangel"] = "Exalted Angel",
        ["divinecrusader"] = "Divine Crusader",
        ["fatesinger"] = "Fatesinger",
        ["furyofthewild"] = "Fury of the Wild",
        ["grandmasterofflowers"] = "Grandmaster of Flowers",
        ["legendarydreadnought"] = "Legendary Dreadnought",
        ["machrotechnic"] = "Machrotechnic",
        ["primalavatar"] = "Primal Avatar",
        ["shiradichampion"] = "Shiradi Champion",
        ["unyieldingsentinel"] = "Unyielding Sentinel"
    };

    private static readonly Dictionary<string, string> EnhancementTreeKeyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["deepgnome"] = "Deep Gnome",
        ["feydark"] = "Feydark Illusionist",
        ["gnome"] = "Gnome",
        ["halfelf"] = "Half-Elf",
        ["halforc"] = "Half-Orc",
        ["drow"] = "Drow Elf",
        ["drowelf"] = "Drow Elf",
        ["vistani"] = "Vistani Knife Fighter",
        ["inquisitive"] = "Inquisitive",
        ["harper"] = "Harper Agent",
        ["falconry"] = "Falconry",
        ["palemaster"] = "Pale Master"
    };

    private static readonly Dictionary<string, string> IconicPastLifeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bladeforged"] = "Bladeforged",
        ["morninglord"] = "Morninglord",
        ["purpledragonknight"] = "Purple Dragon Knight",
        ["shadarkai"] = "Shadar-kai",
        ["aasimarscourge"] = "Aasimar Scourge",
        ["dhampiriconic"] = "Dhampir",
        ["tieflingscoundrel"] = "Tiefling Scoundrel",
        ["razorclawshifter"] = "Razorclaw Shifter",
        ["trailblazertabaxi"] = "Trailblazer Tabaxi",
        ["eladrinchaosmage"] = "Eladrin Chaosmage",
        ["duergarstonesinger"] = "Duergar Stonesinger"
    };

    private static readonly Dictionary<string, string> PastLifeRaceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["drowelf"] = "Drow Elf",
        ["halfelf"] = "Half-Elf",
        ["halforc"] = "Half-Orc"
    };

    private static readonly (string Label, DdoProperty Property)[] SkillBaseProperties =
    [
        ("Balance", DdoProperty.Skill_Balance_Base),
        ("Bluff", DdoProperty.Skill_Bluff_Base),
        ("Concentration", DdoProperty.Skill_Concentration_Base),
        ("Diplomacy", DdoProperty.Skill_Diplomacy_Base),
        ("Disable Device", DdoProperty.Skill_DisableDevice_Base),
        ("Haggle", DdoProperty.Skill_Haggle_Base),
        ("Heal", DdoProperty.Skill_Heal_Base),
        ("Hide", DdoProperty.Skill_Hide_Base),
        ("Intimidate", DdoProperty.Skill_Intimidate_Base),
        ("Jump", DdoProperty.Skill_Jump_Base),
        ("Listen", DdoProperty.Skill_Listen_Base),
        ("Move Silently", DdoProperty.Skill_MoveSilently_Base),
        ("Open Lock", DdoProperty.Skill_OpenLock_Base),
        ("Perform", DdoProperty.Skill_Perform_Base),
        ("Repair", DdoProperty.Skill_Repair_Base),
        ("Search", DdoProperty.Skill_Search_Base),
        ("Spellcraft", DdoProperty.Skill_Spellcraft_Base),
        ("Spot", DdoProperty.Skill_Spot_Base),
        ("Swim", DdoProperty.Skill_Swim_Base),
        ("Tumble", DdoProperty.Skill_Tumble_Base),
        ("Use Magic Device", DdoProperty.Skill_UseMagicDevice_Base)
    ];

    private static readonly (string Label, string Property)[] EpicPastLifeSpheres =
    [
        ("Epic Past Life: Arcane", "Feat_Epic_PastLife_FeatCount_Arcane"),
        ("Epic Past Life: Divine", "Feat_Epic_PastLife_FeatCount_Divine"),
        ("Epic Past Life: Martial", "Feat_Epic_PastLife_FeatCount_Martial"),
        ("Epic Past Life: Primal", "Feat_Epic_PastLife_FeatCount_Primal")
    ];

    private readonly IDdoGameDataProvider _provider;
    private readonly DevelopmentLog? _devLog;

    public LiveSheetBuilder(IDdoGameDataProvider provider, DevelopmentLog? devLog = null)
    {
        _provider = provider;
        _devLog = devLog;
    }

    public LiveCharacterDocument BuildFullSheet()
    {
        var incomplete = new List<string>();
        var bags = CollectPropertyBags();
        var primary = bags.FirstOrDefault();
        var name = _provider.GetCurrentCharacterName()?.Trim();
        var gameId = _provider.GetCurrentCharacterId();

        var classLevels = GameCharacterDiscovery.ReadClasses(primary);
        var classSlots = classLevels.Select(c => (string?)c.Name).ToList();
        var totalLevel = ReadIntAny(bags, DdoProperty.Character_TotalLevel)
            ?? classLevels.Sum(c => c.Levels);

        var race = ReadRace(bags);
        var alignment = ReadAlignment(bags);
        var pastLives = ReadPastLives(bags);
        var tomes = ReadTomes(bags, incomplete);
        var abilitySpend = ReadAbilitySpend(bags, totalLevel, out var levelBumps);
        var skills = ReadTrainedSkills(bags);
        var feats = ReadFeats(bags);
        var spells = ReadTrainedSpells(bags);

        var unresolved = false;
        var enhancementTrees = TryGetTrees(() => _provider.Enhancements);
        var destinyTrees = TryGetTrees(() => _provider.DestinyTrees);
        var reaperTrees = TryGetTrees(() => _provider.ReaperTrees);

        var enhancementBlock = BuildTreeSpendBlock(enhancementTrees, ref unresolved);
        var destinyBlock = BuildTreeSpendBlock(destinyTrees, ref unresolved);
        var reaperBlock = BuildReaperBlock(reaperTrees, ref unresolved);

        // The SDK tree providers are usually empty while in-game; the trained
        // enhancements are still visible as individual enh_* character properties.
        var propertyTrees = BuildTreesFromProperties(bags);
        if (!HasTreeData(enhancementBlock, enhancementTrees) && propertyTrees.Enhancements.Spend is { Count: > 0 })
            enhancementBlock = propertyTrees.Enhancements;
        if (!HasTreeData(destinyBlock, destinyTrees) && propertyTrees.Destiny.Spend is { Count: > 0 })
            destinyBlock = propertyTrees.Destiny;
        if (!HasReaperData(reaperBlock, reaperTrees) && propertyTrees.Reaper.Spend is { Count: > 0 })
            reaperBlock = propertyTrees.Reaper;

        _devLog?.Log(
            "LiveSheet",
            $"Sheet sources bags={bags.Count} feats={feats.Count} skills={skills.Count} spells={spells.Count} " +
            $"pastLives={pastLives.Count} enhSpend={enhancementBlock.Spend?.Count ?? 0} destinySpend={destinyBlock.Spend?.Count ?? 0} reaperSpend={reaperBlock.Spend?.Count ?? 0}");

        if (feats.Count == 0)
            incomplete.Add("feats");
        if (skills.Count == 0)
            incomplete.Add("skills");
        if (spells.Count == 0)
            incomplete.Add("spells");
        if (abilitySpend == null)
            incomplete.Add("abilities");
        if (enhancementBlock.Spend is not { Count: > 0 })
            incomplete.Add("enhancements");
        if (destinyBlock.Spend is not { Count: > 0 })
            incomplete.Add("destiny");
        if (reaperBlock.Spend is not { Count: > 0 })
            incomplete.Add("reaper");

        DeduplicateIncomplete(incomplete);

        var primaryClass = classSlots.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));
        var levels = BuildFlatLevels(primaryClass, feats, skills);

        return new LiveCharacterDocument
        {
            SchemaVersion = 1,
            Role = "live",
            Meta = new LiveCharacterMeta
            {
                Source = "companion",
                CapturedAt = DateTime.UtcNow.ToString("o"),
                GameCharacterId = gameId is > 0 ? gameId.ToString() : null,
                Incomplete = incomplete.Count > 0 ? incomplete : null
            },
            Life = new LiveCharacterLife
            {
                Name = GameCharacterDiscovery.IsPlausibleCharacterName(name) ? name : null,
                Race = race,
                Alignment = alignment,
                SpecialFeats = pastLives.Count > 0 ? pastLives : null
            },
            Tomes = tomes,
            Build = new LiveCharacterBuild
            {
                Level = totalLevel > 0 ? totalLevel : null,
                Classes = PadClassSlots(classSlots),
                AbilitySpend = abilitySpend,
                LevelAbilityBumps = levelBumps is { Count: > 0 } ? levelBumps : null,
                Levels = levels,
                EnhancementTrees = enhancementBlock,
                DestinyTrees = destinyBlock,
                Reaper = reaperBlock,
                TrainedSpells = spells.Count > 0 ? spells : null
            }
        };
    }

    public LiveCharacterPartialPatch BuildTreePartial(LiveTreeDomain domain)
    {
        var incomplete = new List<string>();
        var unresolved = false;
        var build = new LiveCharacterBuildPartial();
        var bags = CollectPropertyBags();
        var propertyTrees = BuildTreesFromProperties(bags);

        switch (domain)
        {
            case LiveTreeDomain.Enhancements:
            {
                var trees = TryGetTrees(() => _provider.Enhancements);
                var block = BuildTreeSpendBlock(trees, ref unresolved);
                if (!HasTreeData(block, trees) && propertyTrees.Enhancements.Spend is { Count: > 0 })
                    block = propertyTrees.Enhancements;
                build.EnhancementTrees = block;
                if (block.Spend is not { Count: > 0 })
                    incomplete.Add("enhancements");
                break;
            }
            case LiveTreeDomain.Destiny:
            {
                var trees = TryGetTrees(() => _provider.DestinyTrees);
                var block = BuildTreeSpendBlock(trees, ref unresolved);
                if (!HasTreeData(block, trees) && propertyTrees.Destiny.Spend is { Count: > 0 })
                    block = propertyTrees.Destiny;
                build.DestinyTrees = block;
                if (block.Spend is not { Count: > 0 })
                    incomplete.Add("destiny");
                break;
            }
            case LiveTreeDomain.Reaper:
            {
                var trees = TryGetTrees(() => _provider.ReaperTrees);
                var block = BuildReaperBlock(trees, ref unresolved);
                if (!HasReaperData(block, trees) && propertyTrees.Reaper.Spend is { Count: > 0 })
                    block = propertyTrees.Reaper;
                build.Reaper = block;
                if (block.Spend is not { Count: > 0 })
                    incomplete.Add("reaper");
                break;
            }
        }

        DeduplicateIncomplete(incomplete);

        return new LiveCharacterPartialPatch
        {
            Meta = new LiveCharacterMeta
            {
                Source = "companion",
                CapturedAt = DateTime.UtcNow.ToString("o"),
                GameCharacterId = _provider.GetCurrentCharacterId() is ulong id and > 0 ? id.ToString() : null,
                Incomplete = incomplete.Count > 0 ? incomplete : null
            },
            Build = build
        };
    }

    private List<IPropertyCollection> CollectPropertyBags() =>
        CollectLabeledPropertyBags().Select(b => b.Bag).ToList();

    private List<(string Source, IPropertyCollection Bag)> CollectLabeledPropertyBags()
    {
        var bags = new List<(string Source, IPropertyCollection Bag)>();

        try
        {
            var current = _provider.GetCurrentCharacter()?.PropertyCollection;
            if (current != null)
                bags.Add(("GetCurrentCharacter().PropertyCollection", current));
        }
        catch (Exception ex)
        {
            _devLog?.Log("LiveSheet", $"Current character properties unavailable: {ex.Message}");
        }

        try
        {
            var gameId = _provider.GetCurrentCharacterId();
            if (gameId is ulong id and > 0)
            {
                var buildData = _provider.GetCharacterBuildData(id);
                if (buildData != null && !ReferenceEquals(buildData, bags.FirstOrDefault().Bag))
                    bags.Add(($"GetCharacterBuildData(0x{id:X})", buildData));
            }
        }
        catch (Exception ex)
        {
            _devLog?.Log("LiveSheet", $"GetCharacterBuildData unavailable: {ex.Message}");
        }

        try
        {
            var roster = _provider.GetAllCharacters();
            var currentName = _provider.GetCurrentCharacterName()?.Trim();
            var currentId = _provider.GetCurrentCharacterId();
            if (roster != null)
            {
                foreach (var character in roster)
                {
                    if (character?.Properties == null)
                        continue;

                    var matchId = currentId is > 0 && character.Id == currentId;
                    var matchName = !string.IsNullOrWhiteSpace(currentName)
                        && string.Equals(character.Name?.Trim(), currentName, StringComparison.OrdinalIgnoreCase);
                    if (!matchId && !matchName)
                        continue;

                    if (bags.All(b => !ReferenceEquals(b.Bag, character.Properties)))
                        bags.Add(($"GetAllCharacters() roster entry '{character.Name}'", character.Properties));
                }
            }
        }
        catch
        {
            // Roster only after character select.
        }

        return bags;
    }

    private LiveTreeSpendBlock BuildTreeSpendBlock(
        IReadOnlyCollection<IEnhancementTree>? trees,
        ref bool unresolvedNames)
    {
        var selected = new List<string>();
        var spend = new List<LiveTreeSpendEntry>();

        if (trees == null || trees.Count == 0)
            return new LiveTreeSpendBlock { Selected = selected, Spend = spend };

        foreach (var tree in trees)
        {
            if (tree == null)
                continue;

            var treeName = CleanTreeName(tree.Name);
            if (string.IsNullOrWhiteSpace(treeName))
                treeName = $"Tree_{tree.Did:X8}";

            var selectedCount = tree.SelectedEnhancements?.Count ?? 0;
            if (tree.ActionPointSpend > 0 || selectedCount > 0)
                selected.Add(treeName);

            var trainedByName = new Dictionary<string, LiveTrainedEnhancement>(StringComparer.OrdinalIgnoreCase);
            if (tree.SelectedEnhancements != null)
            {
                foreach (var did in tree.SelectedEnhancements)
                {
                    var enhancementName = ResolveDidName(did);
                    if (string.IsNullOrWhiteSpace(enhancementName))
                    {
                        unresolvedNames = true;
                        enhancementName = $"DID_0x{did:X8}";
                        _devLog?.Log("LiveSheet", $"Unresolved enhancement DID 0x{did:X8} in tree '{treeName}' — using fallback id");
                    }

                    if (trainedByName.TryGetValue(enhancementName, out var existing))
                        existing.Ranks = Math.Max(1, existing.Ranks + 1);
                    else
                    {
                        trainedByName[enhancementName] = new LiveTrainedEnhancement
                        {
                            EnhancementName = enhancementName,
                            Ranks = 1
                        };
                    }
                }
            }

            if (trainedByName.Count > 0 || tree.ActionPointSpend > 0)
            {
                spend.Add(new LiveTreeSpendEntry
                {
                    TreeName = treeName,
                    Trained = trainedByName.Values.ToList()
                });
            }
        }

        return new LiveTreeSpendBlock
        {
            Selected = selected.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            Tier5 = null,
            Spend = spend
        };
    }

    private LiveReaperBlock BuildReaperBlock(
        IReadOnlyCollection<IEnhancementTree>? trees,
        ref bool unresolvedNames)
    {
        var treeBlock = BuildTreeSpendBlock(trees, ref unresolvedNames);
        var pointsSpent = trees?.Sum(t => t?.ActionPointSpend ?? 0) ?? 0;
        return new LiveReaperBlock
        {
            PointsAvailable = pointsSpent > 0 ? pointsSpent : null,
            Spend = treeBlock.Spend
        };
    }

    private sealed record PropertyTreeBlocks(
        LiveTreeSpendBlock Enhancements,
        LiveTreeSpendBlock Destiny,
        LiveReaperBlock Reaper);

    /// <summary>
    /// Rebuilds enhancement / destiny / reaper tree spend from raw character
    /// properties (enh_*, Enh_*), since the SDK tree providers are empty in-game.
    /// Rank suffixes (_1.._5, with optional variant like _a / _int) collapse into
    /// a single trained entry with the highest rank.
    /// </summary>
    private PropertyTreeBlocks BuildTreesFromProperties(IReadOnlyList<IPropertyCollection> bags)
    {
        var values = CollectIntPropertiesByName(bags);

        // treeName -> enhancement base key -> (display name, ranks)
        var enhancements = new Dictionary<string, Dictionary<string, (string Name, int Ranks)>>(StringComparer.OrdinalIgnoreCase);
        var destiny = new Dictionary<string, Dictionary<string, (string Name, int Ranks)>>(StringComparer.OrdinalIgnoreCase);
        var reaper = new Dictionary<string, Dictionary<string, (string Name, int Ranks)>>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, value) in values)
        {
            if (value <= 0)
                continue;

            if (name.Contains("_Agent_", StringComparison.OrdinalIgnoreCase)
                || name.Contains("_m_", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith("_toggle", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("Enhancement_Agent", StringComparison.OrdinalIgnoreCase))
                continue;

            if (name.StartsWith("enh_destiny2_", StringComparison.OrdinalIgnoreCase))
            {
                var rest = name["enh_destiny2_".Length..];
                var split = rest.IndexOf('_');
                if (split <= 0)
                    continue;

                var treeKey = rest[..split];
                var abilityKey = rest[(split + 1)..];
                var treeName = DestinyTreeNames.TryGetValue(treeKey, out var known)
                    ? known
                    : FormatEnumLabel(treeKey);
                AddTreeEntry(destiny, treeName, abilityKey, value);
                continue;
            }

            if (name.StartsWith("enh_reaper_", StringComparison.OrdinalIgnoreCase))
            {
                var abilityKey = name["enh_reaper_".Length..];
                AddTreeEntry(reaper, ClassifyReaperTree(abilityKey), abilityKey, value);
                continue;
            }

            if (name.StartsWith("enh_wiz_palemaster_", StringComparison.OrdinalIgnoreCase))
            {
                AddTreeEntry(enhancements, "Pale Master", name["enh_wiz_palemaster_".Length..], value);
                continue;
            }

            if (name.StartsWith("enh_", StringComparison.OrdinalIgnoreCase))
            {
                var rest = name["enh_".Length..];
                var split = rest.IndexOf('_');
                if (split <= 0)
                    continue;

                var treeKey = rest[..split];
                var abilityKey = rest[(split + 1)..];
                var treeName = EnhancementTreeKeyNames.TryGetValue(treeKey, out var known)
                    ? known
                    : FormatEnumLabel(treeKey);
                AddTreeEntry(enhancements, treeName, abilityKey, value);
            }
        }

        return new PropertyTreeBlocks(
            ToSpendBlock(enhancements),
            ToSpendBlock(destiny),
            ToReaperBlock(reaper));
    }

    private static void AddTreeEntry(
        Dictionary<string, Dictionary<string, (string Name, int Ranks)>> trees,
        string treeName,
        string abilityKey,
        int value)
    {
        var baseKey = abilityKey;
        var rank = value;

        var match = EnhancementRankSuffix.Match(abilityKey);
        if (match.Success)
        {
            baseKey = match.Groups["base"].Value;
            if (int.TryParse(match.Groups["rank"].Value, out var suffixRank))
                rank = Math.Max(suffixRank, value > 1 ? value : 1);
        }

        if (!trees.TryGetValue(treeName, out var abilities))
        {
            abilities = new Dictionary<string, (string, int)>(StringComparer.OrdinalIgnoreCase);
            trees[treeName] = abilities;
        }

        var display = FormatEnumLabel(baseKey);
        if (abilities.TryGetValue(baseKey, out var existing))
            abilities[baseKey] = (existing.Name, Math.Max(existing.Ranks, rank));
        else
            abilities[baseKey] = (display, rank);
    }

    private static string ClassifyReaperTree(string abilityKey)
    {
        var key = abilityKey.ToLowerInvariant();

        if (key.Contains("caster") || key.Contains("spell") || key.StartsWith("int"))
            return "Dire Thaumaturge";

        if (key.Contains("defense") || key.Contains("fortitude") || key.Contains("mrr")
            || key.Contains("dodge") || key.Contains("tank") || key.StartsWith("con"))
            return "Grim Barricade";

        if (key.Contains("weapon") || key.Contains("melee") || key.Contains("ranged")
            || key.StartsWith("dex") || key.StartsWith("str"))
            return "Dread Adversary";

        return "Reaper";
    }

    private static LiveTreeSpendBlock ToSpendBlock(
        Dictionary<string, Dictionary<string, (string Name, int Ranks)>> trees)
    {
        var spend = trees
            .OrderBy(t => t.Key, StringComparer.OrdinalIgnoreCase)
            .Select(t => new LiveTreeSpendEntry
            {
                TreeName = t.Key,
                Trained = t.Value.Values
                    .OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(v => new LiveTrainedEnhancement { EnhancementName = v.Name, Ranks = v.Ranks })
                    .ToList()
            })
            .ToList();

        return new LiveTreeSpendBlock
        {
            Selected = spend.Select(s => s.TreeName!).ToList(),
            Tier5 = null,
            Spend = spend
        };
    }

    private static LiveReaperBlock ToReaperBlock(
        Dictionary<string, Dictionary<string, (string Name, int Ranks)>> trees)
    {
        var block = ToSpendBlock(trees);
        var totalRanks = trees.Sum(t => t.Value.Values.Sum(v => v.Ranks));
        return new LiveReaperBlock
        {
            PointsAvailable = totalRanks > 0 ? totalRanks : null,
            Spend = block.Spend
        };
    }

    /// <summary>All integer-valued properties across the bags, keyed by property name (first bag wins).</summary>
    private static Dictionary<string, int> CollectIntPropertiesByName(IReadOnlyList<IPropertyCollection> bags)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var bag in bags)
        {
            IReadOnlyDictionary<uint, IProperty>? properties;
            try
            {
                properties = bag.Properties;
            }
            catch
            {
                continue;
            }

            if (properties == null)
                continue;

            foreach (var property in properties.Values)
            {
                var name = property?.PropertyName;
                if (property == null || string.IsNullOrWhiteSpace(name) || result.ContainsKey(name))
                    continue;

                try
                {
                    var value = property.Value switch
                    {
                        int i => i,
                        uint u and <= int.MaxValue => (int)u,
                        long l and >= 0 and <= int.MaxValue => (int)l,
                        _ => (int?)null
                    };
                    if (value is { } v)
                        result[name] = v;
                }
                catch
                {
                    // Skip unreadable values.
                }
            }
        }

        return result;
    }

    private string? ResolveDidName(uint did)
    {
        try
        {
            var properties = _provider.PropertyMaster?.GetPropertyCollection(did);
            if (properties == null)
                return null;

            foreach (var propertyId in new[]
                     {
                         (uint)DdoProperty.Name_Qualified,
                         (uint)DdoProperty.Name,
                         (uint)DdoProperty.Name_Cached,
                         (uint)DdoProperty.PluralName
                     })
            {
                var name = PropertyTextReader.Read(_provider, properties, propertyId);
                if (!string.IsNullOrWhiteSpace(name))
                    return name.Trim();
            }
        }
        catch (Exception ex)
        {
            _devLog?.Log("LiveSheet", $"PropertyMaster lookup failed for 0x{did:X8}: {ex.Message}");
        }

        return null;
    }

    private List<LiveSpecialFeat> ReadPastLives(IReadOnlyList<IPropertyCollection> bags)
    {
        var values = CollectIntPropertiesByName(bags);
        var results = new Dictionary<string, LiveSpecialFeat>(StringComparer.OrdinalIgnoreCase);

        void Add(string name, string type, int stacks)
        {
            if (stacks <= 0)
                return;

            if (results.TryGetValue(name, out var existing))
            {
                if (stacks > (existing.Stacks ?? 0))
                    existing.Stacks = stacks;
                return;
            }

            results[name] = new LiveSpecialFeat { Name = name, Type = type, Stacks = stacks };
        }

        foreach (var (propName, value) in values)
        {
            if (value <= 0)
                continue;

            // Racial past lives are three tier properties, each with value 1;
            // stacks = highest tier present.
            var racial = RacialPastLifeProp.Match(propName);
            if (racial.Success)
            {
                var raceKey = racial.Groups["race"].Value;
                var race = PastLifeRaceNames.TryGetValue(raceKey, out var pretty)
                    ? pretty
                    : FormatEnumLabel(raceKey);
                if (int.TryParse(racial.Groups["tier"].Value, out var tier))
                    Add($"Past Life: {race}", "RacialPastLife", tier);
                continue;
            }

            // Heroic class past lives (note the SDK's "Reincantaion" spelling); value = stacks.
            var heroic = HeroicPastLifeProp.Match(propName);
            if (heroic.Success)
            {
                var cls = FormatEnumLabel(heroic.Groups["cls"].Value);
                var archetype = heroic.Groups["arch"].Success
                    ? FormatEnumLabel(heroic.Groups["arch"].Value)
                    : null;
                var name = archetype == null
                    ? $"Past Life: {cls}"
                    : $"Past Life: {archetype} ({cls})";
                Add(name, "HeroicPastLife", value);
                continue;
            }

            // Warlock / alchemist heroic past lives use *_passive properties.
            var passive = HeroicPassivePastLifeProp.Match(propName);
            if (passive.Success)
            {
                Add($"Past Life: {FormatEnumLabel(passive.Groups["cls"].Value)}", "HeroicPastLife", value);
                continue;
            }

            // Iconic past lives.
            var iconic = IconicPastLifeProp.Match(propName);
            if (iconic.Success)
            {
                var key = iconic.Groups["name"].Value;
                var label = IconicPastLifeNames.TryGetValue(key, out var pretty)
                    ? pretty
                    : FormatEnumLabel(key);
                Add($"Iconic Past Life: {label}", "IconicPastLife", value);
            }
        }

        foreach (var (label, propName) in EpicPastLifeSpheres)
        {
            if (values.TryGetValue(propName, out var count))
                Add(label, "EpicPastLife", count);
        }

        if (values.TryGetValue("feat_reincarnation_pastlife_sorcerer_wildmage", out var wildMage))
            Add("Past Life: Wild Mage (Sorcerer)", "HeroicPastLife", wildMage);
        if (values.TryGetValue("feat_reincarnation_pastlife_arcane_trickster", out var trickster))
            Add("Past Life: Arcane Trickster (Rogue)", "HeroicPastLife", trickster);

        if (values.TryGetValue("Feat_Reincarnation_PastLife_Completionist", out var completionist))
            Add("Completionist", "Completionist", completionist);
        if (values.TryGetValue("Feat_Reincarnation_PastLife_Completionist_Epic", out var epicComp))
            Add("Epic Completionist", "Completionist", epicComp);
        if (values.TryGetValue("feat_reincarnation_pastlife_completionist_racial", out var racialComp))
            Add("Racial Completionist", "Completionist", racialComp);

        return results.Values
            .OrderBy(f => f.Type, StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private List<LiveFeatEntry> ReadFeats(IReadOnlyList<IPropertyCollection> bags)
    {
        var feats = new Dictionary<string, LiveFeatEntry>(StringComparer.OrdinalIgnoreCase);

        foreach (var bag in bags)
        {
            foreach (var did in EnumerateArrayDids(bag, DdoProperty.Feat_Array))
                TryAddFeat(feats, did, "Standard");

            foreach (var did in EnumerateGrantedFeatDids(bag))
                TryAddFeat(feats, did, "Granted");

            foreach (var did in EnumerateFeatChoiceDids(bag))
                TryAddFeat(feats, did, "Standard");
        }

        return feats.Values
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// FeatRespec_FeatChoicesArray holds one entry per feat choice:
    /// [classDid, flags…, level, [featDid, …], level]. The chosen feat DIDs sit
    /// in the nested arrays; the top-level ints are class DIDs and levels.
    /// </summary>
    private IEnumerable<uint> EnumerateFeatChoiceDids(IPropertyCollection bag)
    {
        IArrayProperty? array;
        try
        {
            var prop = TryParseProp("FeatRespec_FeatChoicesArray");
            if (prop == 0)
                yield break;
            array = bag.GetArrayProperty((uint)prop);
        }
        catch
        {
            yield break;
        }

        if (array?.Properties == null)
            yield break;

        foreach (var entry in array.Properties)
        {
            if (entry is not IArrayProperty choice || choice.Properties == null)
                continue;

            foreach (var child in choice.Properties)
            {
                if (child is not IArrayProperty featList || featList.Properties == null)
                    continue;

                foreach (var featProp in featList.Properties)
                {
                    foreach (var did in ExtractDidCandidates(featProp))
                    {
                        // Real DIDs are large; small ints here are levels/flags.
                        if (did >= 0x0100_0000)
                            yield return did;
                    }
                }
            }
        }
    }

    private void TryAddFeat(IDictionary<string, LiveFeatEntry> feats, uint did, string type)
    {
        var name = ResolveDidName(did);
        if (string.IsNullOrWhiteSpace(name))
            return;

        // Past-life display feats are exported via specialFeats.
        if (name.Contains("Past Life", StringComparison.OrdinalIgnoreCase)
            || name.Contains("PastLife", StringComparison.OrdinalIgnoreCase))
            return;

        if (!feats.ContainsKey(name))
            feats[name] = new LiveFeatEntry { Name = name, Type = type };
    }

    private List<string> ReadTrainedSkills(IReadOnlyList<IPropertyCollection> bags)
    {
        // Skill properties are floats (half ranks for cross-class skills).
        var skills = new List<string>();
        foreach (var (label, property) in SkillBaseProperties)
        {
            var ranks = ReadNumberAny(bags, property);
            if (ranks is > 0)
                skills.Add(label);
        }

        return skills;
    }

    private List<LiveTrainedSpell> ReadTrainedSpells(IReadOnlyList<IPropertyCollection> bags)
    {
        var spells = new Dictionary<string, LiveTrainedSpell>(StringComparer.OrdinalIgnoreCase);

        foreach (var bag in bags)
        {
            foreach (var did in EnumerateArrayDids(bag, DdoProperty.Spell_Array))
            {
                try
                {
                    var props = _provider.PropertyMaster?.GetPropertyCollection(did);
                    if (props == null)
                        continue;

                    var spellName = ResolveDidName(did);
                    if (string.IsNullOrWhiteSpace(spellName))
                        continue;

                    var level = ReadInt(props, DdoProperty.Spell_Level) ?? 0;
                    var className = ReadSpellClass(props) ?? "Unknown";
                    var key = $"{className}|{level}|{spellName}";
                    if (!spells.ContainsKey(key))
                    {
                        spells[key] = new LiveTrainedSpell
                        {
                            Class = className,
                            Level = level,
                            Name = spellName
                        };
                    }
                }
                catch
                {
                    // Skip unreadable spell DIDs.
                }
            }
        }

        return spells.Values
            .OrderBy(s => s.Class, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Level)
            .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private string? ReadSpellClass(IPropertyCollection properties)
    {
        try
        {
            var enumProperty = properties.GetEnumProperty((uint)DdoProperty.Spell_Class);
            var text = enumProperty?.Value?.ToString();
            if (!string.IsNullOrWhiteSpace(text) && !text.Equals("Invalid", StringComparison.OrdinalIgnoreCase))
                return FormatEnumLabel(text);
        }
        catch
        {
            // Ignore.
        }

        return null;
    }

    private LiveAbilitySpend? ReadAbilitySpend(
        IReadOnlyList<IPropertyCollection> bags,
        int totalLevel,
        out Dictionary<string, string>? levelBumps)
    {
        levelBumps = null;

        // *_Advancement = points the player put into the stat (point buy + the
        // +1 every 4 levels). *_Base is the racial starting value, so it cannot
        // be used to derive spend.
        var advancement = new Dictionary<string, int>
        {
            ["str"] = ReadIntAny(bags, DdoProperty.Strength_Advancement) ?? 0,
            ["dex"] = ReadIntAny(bags, DdoProperty.Dexterity_Advancement) ?? 0,
            ["con"] = ReadIntAny(bags, DdoProperty.Constitution_Advancement) ?? 0,
            ["int"] = ReadIntAny(bags, DdoProperty.Intelligence_Advancement) ?? 0,
            ["wis"] = ReadIntAny(bags, DdoProperty.Wisdom_Advancement) ?? 0,
            ["cha"] = ReadIntAny(bags, DdoProperty.Charisma_Advancement) ?? 0
        };

        var hasAdvancement = bags.Any(b => ReadInt(b, DdoProperty.Strength_Advancement) != null);
        if (!hasAdvancement)
            return null;

        // Level-up +1s (every 4 levels) are folded into *_Advancement. The game
        // doesn't record which stat each bump went to, so assume they all went to
        // the stat with the most points — true for virtually every real build.
        var bumpCount = Math.Max(0, totalLevel / 4);
        var bumpStat = advancement.OrderByDescending(kv => kv.Value).First();
        var pointBuy = new Dictionary<string, int>(advancement);
        if (bumpCount > 0 && bumpStat.Value >= bumpCount)
        {
            pointBuy[bumpStat.Key] = bumpStat.Value - bumpCount;
            levelBumps = new Dictionary<string, string>();
            for (var level = 4; level <= totalLevel && level <= 28; level += 4)
                levelBumps[level.ToString(CultureInfo.InvariantCulture)] = bumpStat.Key;
        }

        var available = ReadIntAny(bags, TryParseProp("Advancement_BuildPoints_Used"))
            ?? ReadIntAny(bags, DdoProperty.CharGen_AbilityPointsAllowed)
            ?? 28;

        return new LiveAbilitySpend
        {
            Available = available,
            Str = pointBuy["str"],
            Dex = pointBuy["dex"],
            Con = pointBuy["con"],
            Int = pointBuy["int"],
            Wis = pointBuy["wis"],
            Cha = pointBuy["cha"]
        };
    }

    private LiveCharacterTomes? ReadTomes(IReadOnlyList<IPropertyCollection> bags, List<string> incomplete)
    {
        var tomes = new LiveCharacterTomes
        {
            Str = ReadIntAny(bags, DdoProperty.Strength_Inherent),
            Dex = ReadIntAny(bags, DdoProperty.Dexterity_Inherent),
            Con = ReadIntAny(bags, DdoProperty.Constitution_Inherent),
            Int = ReadIntAny(bags, DdoProperty.Intelligence_Inherent),
            Wis = ReadIntAny(bags, DdoProperty.Wisdom_Inherent),
            Cha = ReadIntAny(bags, DdoProperty.Charisma_Inherent)
        };

        var skillTomes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (label, property) in SkillBaseProperties)
        {
            // Skill tomes use Skill_*_Inherent when present.
            var inherentName = property.ToString().Replace("_Base", "_Inherent", StringComparison.Ordinal);
            if (!Enum.TryParse(inherentName, ignoreCase: true, out DdoProperty inherentProp))
                continue;

            var value = ReadNumberAny(bags, inherentProp);
            if (value is > 0)
                skillTomes[label] = value.Value;
        }

        if (skillTomes.Count > 0)
            tomes.Skills = skillTomes;

        if (tomes.Str is null && tomes.Dex is null && tomes.Con is null
            && tomes.Int is null && tomes.Wis is null && tomes.Cha is null
            && skillTomes.Count == 0)
        {
            incomplete.Add("tomes");
            return null;
        }

        return tomes;
    }

    private string? ReadRace(IReadOnlyList<IPropertyCollection> bags)
    {
        // Creature_Species resolves to a readable name (e.g. DeepGnome) in the
        // build-data bag; Race_Type is often an unresolved numeric enum.
        var candidates = new[]
        {
            TryParseProp("Creature_Species"),
            DdoProperty.Race_Type,
            TryParseProp("Iconic_Type")
        };

        foreach (var properties in bags)
        {
            foreach (var candidate in candidates)
            {
                if (candidate == 0)
                    continue;

                try
                {
                    var enumProperty = properties.GetEnumProperty((uint)candidate);
                    var text = enumProperty?.Value?.ToString();
                    if (!string.IsNullOrWhiteSpace(text)
                        && !text.Equals("Invalid", StringComparison.OrdinalIgnoreCase)
                        && !text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                        return FormatEnumLabel(text);
                }
                catch
                {
                    // Try next candidate / bag.
                }
            }

            try
            {
                var text = PropertyTextReader.Read(_provider, properties, (uint)DdoProperty.CharGen_Race);
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }
            catch
            {
                // Try next bag.
            }
        }

        return null;
    }

    private string? ReadAlignment(IReadOnlyList<IPropertyCollection> bags)
    {
        foreach (var properties in bags)
        {
            try
            {
                var bitField = properties.GetBitFieldProperty((uint)DdoProperty.Creature_Traits);
                if (bitField?.Value == null)
                    continue;

                var raw = bitField.Value.ToString() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(raw) || raw.Equals("None", StringComparison.OrdinalIgnoreCase)
                    || raw.Equals("0", StringComparison.Ordinal))
                    continue;

                var tokens = raw
                    .Split(new[] { ',', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(FormatEnumLabel)
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .ToList();

                var law = tokens.Any(t => t.Contains("Lawful", StringComparison.OrdinalIgnoreCase)) ? "Lawful"
                    : tokens.Any(t => t.Contains("Chaotic", StringComparison.OrdinalIgnoreCase)) ? "Chaotic"
                    : "Neutral";
                var moral = tokens.Any(t => t.Equals("Good", StringComparison.OrdinalIgnoreCase)
                                            || t.Contains(" Good", StringComparison.OrdinalIgnoreCase)) ? "Good"
                    : tokens.Any(t => t.Equals("Evil", StringComparison.OrdinalIgnoreCase)
                                      || t.Contains(" Evil", StringComparison.OrdinalIgnoreCase)) ? "Evil"
                    : "Neutral";

                if (law == "Neutral" && moral == "Neutral")
                    return "True Neutral";

                return $"{law} {moral}";
            }
            catch
            {
                // Try next bag.
            }
        }

        return null;
    }

    private static List<LiveBuildLevelEntry>? BuildFlatLevels(
        string? primaryClass,
        List<LiveFeatEntry> feats,
        List<string> skills)
    {
        if (feats.Count == 0 && skills.Count == 0)
            return null;

        return
        [
            new LiveBuildLevelEntry
            {
                Class = primaryClass,
                Feats = feats.Count > 0 ? feats : null,
                Skills = skills.Count > 0 ? skills : null
            }
        ];
    }

    private IEnumerable<uint> EnumerateArrayDids(IPropertyCollection bag, DdoProperty arrayProperty)
    {
        IArrayProperty? array;
        try
        {
            array = bag.GetArrayProperty((uint)arrayProperty);
        }
        catch
        {
            yield break;
        }

        if (array?.Properties == null)
            yield break;

        foreach (var property in array.Properties)
        {
            foreach (var did in ExtractDidCandidates(property))
                yield return did;
        }
    }

    private IEnumerable<uint> EnumerateGrantedFeatDids(IPropertyCollection bag)
    {
        IArrayProperty? array;
        try
        {
            array = bag.GetArrayProperty((uint)DdoProperty.GrantedFeats_Array);
        }
        catch
        {
            yield break;
        }

        if (array?.Properties == null)
            yield break;

        foreach (var entry in array.Properties)
        {
            // Nested entry collections often expose GrantedFeat_Feat.
            if (entry is IArrayProperty nested && nested.Properties != null)
            {
                foreach (var child in nested.Properties)
                {
                    if (child.PropertyId == (uint)DdoProperty.GrantedFeat_Feat)
                    {
                        foreach (var did in ExtractDidCandidates(child))
                            yield return did;
                    }
                }

                continue;
            }

            foreach (var did in ExtractDidCandidates(entry))
                yield return did;
        }
    }

    private static IEnumerable<uint> ExtractDidCandidates(IProperty? property)
    {
        if (property == null)
            return Array.Empty<uint>();

        var results = new List<uint>();
        try
        {
            if (property is IInt32Property intProp && intProp.Value is int i && i > 0)
                results.Add(unchecked((uint)i));
            else if (property is IUInt32Property uintProp && uintProp.Value is uint u && u > 0)
                results.Add(u);
            else
            {
                var raw = property.Value;
                if (raw is uint u2 && u2 > 0)
                    results.Add(u2);
                else if (raw is int i2 && i2 > 0)
                    results.Add(unchecked((uint)i2));
                else if (raw is long l && l > 0 && l <= uint.MaxValue)
                    results.Add((uint)l);
            }
        }
        catch
        {
            // Ignore unreadable property values.
        }

        return results;
    }

    private static List<string?> PadClassSlots(List<string?> classes)
    {
        var padded = new List<string?>(3);
        for (var i = 0; i < 3; i++)
            padded.Add(i < classes.Count ? classes[i] : null);
        return padded;
    }

    private static IReadOnlyCollection<IEnhancementTree>? TryGetTrees(
        Func<IReadOnlyCollection<IEnhancementTree>?> getter)
    {
        try
        {
            return getter();
        }
        catch
        {
            return null;
        }
    }

    private static bool HasTreeData(LiveTreeSpendBlock block, IReadOnlyCollection<IEnhancementTree>? trees) =>
        (block.Spend is { Count: > 0 } && block.Spend.Any(s => s.Trained is { Count: > 0 }))
        || (trees != null && trees.Any(t => t != null && (t.ActionPointSpend > 0 || (t.SelectedEnhancements?.Count ?? 0) > 0)));

    private static bool HasReaperData(LiveReaperBlock block, IReadOnlyCollection<IEnhancementTree>? trees) =>
        (block.Spend is { Count: > 0 } && block.Spend.Any(s => s.Trained is { Count: > 0 }))
        || (trees != null && trees.Any(t => t != null && (t.ActionPointSpend > 0 || (t.SelectedEnhancements?.Count ?? 0) > 0)));

    private static string CleanTreeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        return TreeClassSuffix.Replace(name.Trim(), string.Empty).Trim();
    }

    private static string FormatEnumLabel(string value)
    {
        var spaced = value.Replace('_', ' ').Trim();
        if (spaced.Length == 0)
            return spaced;

        // CamelCase → spaced words when no underscores were present.
        if (!value.Contains('_', StringComparison.Ordinal) && value.Any(char.IsLower) && value.Any(char.IsUpper))
        {
            spaced = Regex.Replace(value, "([a-z])([A-Z])", "$1 $2");
        }

        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(spaced.ToLowerInvariant());
    }

    private static int? ReadIntAny(IReadOnlyList<IPropertyCollection> bags, DdoProperty property)
    {
        foreach (var bag in bags)
        {
            var value = ReadInt(bag, property);
            if (value != null)
                return value;
        }

        return null;
    }

    /// <summary>Reads an int or float property (skills are floats) as a rounded int.</summary>
    private static int? ReadNumberAny(IReadOnlyList<IPropertyCollection> bags, DdoProperty property)
    {
        foreach (var bag in bags)
        {
            var intValue = ReadInt(bag, property);
            if (intValue != null)
                return intValue;

            try
            {
                var floatValue = bag.GetFloatPropertyValue((uint)property);
                if (floatValue is { } f)
                    return (int)Math.Round(f);
            }
            catch
            {
                // Not present as float either — try next bag.
            }
        }

        return null;
    }

    private static int? ReadInt(IPropertyCollection? properties, DdoProperty property)
    {
        if (properties == null)
            return null;

        try
        {
            return properties.GetInt32PropertyValue((uint)property);
        }
        catch
        {
            return null;
        }
    }

    private static DdoProperty TryParseProp(string name) =>
        Enum.TryParse(name, ignoreCase: true, out DdoProperty prop) ? prop : 0;

    private static void DeduplicateIncomplete(List<string> incomplete)
    {
        var unique = incomplete
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        incomplete.Clear();
        incomplete.AddRange(unique);
    }

    /// <summary>
    /// Human-readable diagnostics: the exact API payload plus everything the SDK exposed
    /// (trees, selected DIDs, and full property dumps per source), so missing data can be traced.
    /// </summary>
    public string BuildDebugReport()
    {
        var sb = new System.Text.StringBuilder(64 * 1024);

        sb.AppendLine("==================================================================");
        sb.AppendLine("LIVE CHARACTER SHEET DEBUG");
        sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss} (local)");
        sb.AppendLine("==================================================================");

        string? name = null;
        ulong? gameId = null;
        try
        {
            name = _provider.GetCurrentCharacterName()?.Trim();
            gameId = _provider.GetCurrentCharacterId();
        }
        catch (Exception ex)
        {
            sb.AppendLine($"! Current character lookup failed: {ex.Message}");
        }

        sb.AppendLine($"Current character: {(string.IsNullOrWhiteSpace(name) ? "<none>" : name)}");
        sb.AppendLine($"Game character id: {(gameId is > 0 ? $"0x{gameId:X} ({gameId})" : "<none>")}");
        sb.AppendLine();

        sb.AppendLine("------------------------------------------------------------------");
        sb.AppendLine("1) DOCUMENT SENT TO API  (PUT /characters/:id/live)");
        sb.AppendLine("------------------------------------------------------------------");
        try
        {
            var document = BuildFullSheet();
            sb.AppendLine(DdoTrackerApiClient.SerializeIndented(document));
        }
        catch (Exception ex)
        {
            sb.AppendLine($"! BuildFullSheet failed: {ex}");
        }

        sb.AppendLine();
        AppendTreeDebug(sb, "2) ENHANCEMENT TREES (raw SDK)", () => _provider.Enhancements);
        AppendTreeDebug(sb, "3) DESTINY TREES (raw SDK)", () => _provider.DestinyTrees);
        AppendTreeDebug(sb, "4) REAPER TREES (raw SDK)", () => _provider.ReaperTrees);

        sb.AppendLine("------------------------------------------------------------------");
        sb.AppendLine("5) PROPERTY SOURCES (raw SDK values)");
        sb.AppendLine("------------------------------------------------------------------");
        var bags = CollectLabeledPropertyBags();
        if (bags.Count == 0)
        {
            sb.AppendLine("<no property collections available — is a character logged in?>");
        }

        for (var i = 0; i < bags.Count; i++)
        {
            var (source, bag) = bags[i];
            sb.AppendLine();
            sb.AppendLine($"--- Source {i + 1}: {source} ---");
            AppendPropertyDump(sb, bag);
        }

        return sb.ToString();
    }

    private void AppendTreeDebug(
        System.Text.StringBuilder sb,
        string title,
        Func<IReadOnlyCollection<IEnhancementTree>?> getter)
    {
        sb.AppendLine("------------------------------------------------------------------");
        sb.AppendLine(title);
        sb.AppendLine("------------------------------------------------------------------");

        IReadOnlyCollection<IEnhancementTree>? trees;
        try
        {
            trees = getter();
        }
        catch (Exception ex)
        {
            sb.AppendLine($"! Tree provider threw: {ex.Message}");
            sb.AppendLine();
            return;
        }

        if (trees == null || trees.Count == 0)
        {
            sb.AppendLine("<no trees reported by SDK>");
            sb.AppendLine();
            return;
        }

        foreach (var tree in trees)
        {
            if (tree == null)
                continue;

            int selectedCount;
            try
            {
                selectedCount = tree.SelectedEnhancements?.Count ?? 0;
            }
            catch
            {
                selectedCount = -1;
            }

            sb.AppendLine($"Tree: '{tree.Name}'  did=0x{tree.Did:X8}  pointsSpent={tree.ActionPointSpend}  selectedDids={selectedCount}");

            if (selectedCount <= 0 || tree.SelectedEnhancements == null)
                continue;

            foreach (var did in tree.SelectedEnhancements)
            {
                string resolved;
                try
                {
                    resolved = ResolveDidName(did) ?? "<unresolved>";
                }
                catch (Exception ex)
                {
                    resolved = $"<lookup failed: {ex.Message}>";
                }

                sb.AppendLine($"    0x{did:X8} -> {resolved}");
            }
        }

        sb.AppendLine();
    }

    private static void AppendPropertyDump(System.Text.StringBuilder sb, IPropertyCollection bag)
    {
        IReadOnlyDictionary<uint, IProperty>? properties;
        try
        {
            properties = bag.Properties;
        }
        catch (Exception ex)
        {
            sb.AppendLine($"! Could not enumerate properties: {ex.Message}");
            return;
        }

        if (properties == null)
        {
            sb.AppendLine("<null property list>");
            return;
        }

        var rows = new List<(string Name, string Type, string Value)>();
        foreach (var (propertyId, property) in properties)
        {
            if (property == null)
                continue;

            var propName = property.PropertyName;
            if (string.IsNullOrWhiteSpace(propName))
                propName = $"0x{propertyId:X8}";

            rows.Add((propName, SafeText(() => property.Type), FormatPropertyValue(property, depth: 0)));
        }

        sb.AppendLine($"Properties: {rows.Count}");
        foreach (var (propName, type, value) in rows.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase))
            sb.AppendLine($"    {propName} [{type}] = {value}");
    }

    private static string FormatPropertyValue(IProperty property, int depth)
    {
        try
        {
            if (property is IArrayProperty array)
            {
                var children = array.Properties?.ToList();
                if (children == null || children.Count == 0)
                    return "<empty array>";

                if (depth >= 3)
                    return $"<array of {children.Count}>";

                var parts = children
                    .Take(64)
                    .Select(child => child == null ? "<null>" : FormatPropertyValue(child, depth + 1));
                var suffix = children.Count > 64 ? $", … +{children.Count - 64} more" : string.Empty;
                return $"[{string.Join(", ", parts)}{suffix}]";
            }

            var value = property.Value;
            if (value == null)
                return "<null>";

            var text = value.ToString() ?? "<null>";
            if (text.Length > 300)
                text = text[..300] + "…";

            // DIDs / large uints are easier to cross-reference in hex.
            if (value is uint u && u > 0x0100_0000)
                return $"{text} (0x{u:X8})";
            if (value is int i && i > 0x0100_0000)
                return $"{text} (0x{i:X8})";

            return text;
        }
        catch (Exception ex)
        {
            return $"<value read failed: {ex.Message}>";
        }
    }

    private static string SafeText(Func<string?> getter)
    {
        try
        {
            return getter() ?? "?";
        }
        catch
        {
            return "?";
        }
    }
}
