using System.Globalization;
using System.Text;
using DungeonTracker.Models;

namespace DungeonTracker.Services;

public static class QuestCsvExporter
{
    public static string ExportCatalog(IEnumerable<QuestCatalogEntry> entries, string folderPath)
    {
        Directory.CreateDirectory(folderPath);
        var path = Path.Combine(folderPath, "quests-catalog.csv");
        var sb = new StringBuilder();
        sb.AppendLine("name,difficulty,level,soloXP,normalXP,hardXP,eliteXP,duration,pack,patron,favor");
        foreach (var entry in entries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(e => e.Difficulty, StringComparer.OrdinalIgnoreCase))
        {
            sb.Append(Csv(entry.Name)).Append(',')
                .Append(Csv(entry.Difficulty)).Append(',')
                .Append(entry.Level.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(Int(entry.SoloXp)).Append(',')
                .Append(Int(entry.NormalXp)).Append(',')
                .Append(Int(entry.HardXp)).Append(',')
                .Append(Int(entry.EliteXp)).Append(',')
                .Append(Csv(entry.Duration)).Append(',')
                .Append(Csv(entry.Pack)).Append(',')
                .Append(Csv(entry.Patron)).Append(',')
                .Append(Int(entry.Favor))
                .AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        return path;
    }

    public static string ExportHistory(IEnumerable<QuestRunRecord> runs, string folderPath)
    {
        Directory.CreateDirectory(folderPath);
        var path = Path.Combine(folderPath, "quest-history.csv");
        var sb = new StringBuilder();
        sb.AppendLine(
            "questName,questTier,difficulty,runKind,characterName,serverName,outcome,xpTotal,xpHeroic,xpEpic,xpLegendary,xpReaper,durationSeconds,startedAtUtc,completedAtUtc,baseQuestLevel,effectiveQuestLevel");
        foreach (var run in runs.OrderByDescending(r => r.CompletedAtUtc))
        {
            sb.Append(Csv(run.QuestName)).Append(',')
                .Append(Csv(run.QuestTier)).Append(',')
                .Append(Csv(run.Difficulty)).Append(',')
                .Append(Csv(run.RunKind.ToString())).Append(',')
                .Append(Csv(run.CharacterName)).Append(',')
                .Append(Csv(run.ServerName)).Append(',')
                .Append(Csv(run.Outcome)).Append(',')
                .Append(run.XpTotal.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(run.XpHeroic.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(run.XpEpic.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(run.XpLegendary.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(run.XpReaper.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(run.DurationSeconds.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
                .Append(Csv(run.StartedAtUtc.ToUniversalTime().ToString("o"))).Append(',')
                .Append(Csv(run.CompletedAtUtc.ToUniversalTime().ToString("o"))).Append(',')
                .Append(Int(run.BaseQuestLevel)).Append(',')
                .Append(Int(run.EffectiveQuestLevel))
                .AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        return path;
    }

    private static string Int(int? value) =>
        value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";

        return value;
    }
}
