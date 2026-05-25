using System.Linq;
using Godot;

public static class SaveModel
{
    private static string SingleplayerSavePath =>
        Path.Combine(OS.GetUserDataDir(), "CardTracker", "singleplayer_save.json");
    private static string MultiplayerSavePath =>
        Path.Combine(OS.GetUserDataDir(), "CardTracker", "multiplayer_save.json");

    private static string RunHistoryPath =>
        Path.Combine(OS.GetUserDataDir(), "CardTracker", "RunHistory");

    public static void SaveSingleplayerSave(
        Dictionary<string, ICardInfo> cardStats,
        int currentCombatID,
        int currentRound
    )
    {
        try
        {
            ModLog.Info("Saving singleplayer save...");

            // Godot's JSON parser works best with Godot.Collections
            var dataToSave = new Godot.Collections.Dictionary
            {
                { "CurrentCombatID", currentCombatID },
                { "CurrentRound", currentRound },
                { "CardStats", ConvertToGodotDict(cardStats) },
            };

            string jsonString = Json.Stringify(dataToSave, "\t");

            string? dir = Path.GetDirectoryName(SingleplayerSavePath);
            if (dir != null && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(SingleplayerSavePath, jsonString);
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error saving singleplayer save!", e);
        }
    }

    public static SingleplayerSaveData? LoadSingleplayerSave()
    {
        try
        {
            if (!File.Exists(SingleplayerSavePath))
                return null;

            string jsonText = File.ReadAllText(SingleplayerSavePath);
            var json = new Json();

            if (json.Parse(jsonText) != Error.Ok)
            {
                ModLog.Warning(
                    $"JSON Parse Error: {json.GetErrorMessage()} at line {json.GetErrorLine()}"
                );
                return null;
            }

            var data = json.Data.AsGodotDictionary();

            return new SingleplayerSaveData
            {
                CurrentCombatID = (int)data["CurrentCombatID"],
                CurrentRound = (int)data["CurrentRound"],
                CardStats = ConvertToCSharpDict(data["CardStats"].AsGodotDictionary()),
            };
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error loading singleplayer save!", e);
            return null;
        }
    }

    public static void SaveMultiplayerSave(
        Dictionary<string, ICardInfo> cardStats,
        int currentCombatID,
        int currentRound
    )
    {
        try
        {
            ModLog.Info("Saving multiplayer save...");

            var dataToSave = new Godot.Collections.Dictionary
            {
                { "CurrentCombatID", currentCombatID },
                { "CurrentRound", currentRound },
                { "CardStats", ConvertToGodotDict(cardStats) },
            };

            string jsonString = Json.Stringify(dataToSave, "\t");

            string? dir = Path.GetDirectoryName(MultiplayerSavePath);
            if (dir != null && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(MultiplayerSavePath, jsonString);
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error saving multiplayer save!", e);
        }
    }

    public static MultiplayerSaveData? LoadMultiplayerSave()
    {
        try
        {
            if (!File.Exists(MultiplayerSavePath))
                return null;

            string jsonText = File.ReadAllText(MultiplayerSavePath);
            var json = new Json();

            if (json.Parse(jsonText) != Error.Ok)
            {
                ModLog.Warning(
                    $"JSON Parse Error: {json.GetErrorMessage()} at line {json.GetErrorLine()}"
                );
                return null;
            }

            var data = json.Data.AsGodotDictionary();

            return new MultiplayerSaveData
            {
                CurrentCombatID = (int)data["CurrentCombatID"],
                CurrentRound = (int)data["CurrentRound"],
                CardStats = ConvertToCSharpDict(data["CardStats"].AsGodotDictionary()),
            };
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error loading multiplayer save!", e);
            return null;
        }
    }

    public static void DeleteMultiplayerSave()
    {
        try
        {
            if (File.Exists(MultiplayerSavePath))
            {
                File.Delete(MultiplayerSavePath);
                ModLog.Info("Multiplayer save deleted.");
            }
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error deleting multiplayer save!", e);
        }
    }

    public static void DeleteSingleplayerSave()
    {
        try
        {
            if (File.Exists(SingleplayerSavePath))
            {
                File.Delete(SingleplayerSavePath);
                ModLog.Info("Singleplayer save deleted.");
            }
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error deleting singleplayer save!", e);
        }
    }

    public static void SaveRunHistory(Dictionary<string, ICardInfo> cardStats, long runStartTime)
    {
        try
        {
            ModLog.Info("Saving run history...");

            var dataToSave = ConvertToGodotDict(cardStats);
            string jsonString = Json.Stringify(dataToSave, "\t");

            // Use RunHistoryPath directly
            if (!Directory.Exists(RunHistoryPath))
                Directory.CreateDirectory(RunHistoryPath);

            string filePath = Path.Combine(RunHistoryPath, $"{runStartTime}.json");
            ModLog.Info($"Saving run history to: {filePath}");

            File.WriteAllText(filePath, jsonString);
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error saving run history!", e);
        }
    }

    public static Dictionary<string, ICardInfo>? LoadRunHistory(string filename)
    {
        try
        {
            var runID = filename.Replace(".run", "");
            ModLog.Info($"Loading {runID} run history...");
            string path = Path.Combine(RunHistoryPath, $"{runID}.json");
            if (!File.Exists(path))
                return null;

            string jsonText = File.ReadAllText(path);
            var json = new Json();

            if (json.Parse(jsonText) != Error.Ok)
            {
                ModLog.Warning(
                    $"JSON Parse Error: {json.GetErrorMessage()} at line {json.GetErrorLine()}"
                );
                return null;
            }

            var data = json.Data.AsGodotDictionary();
            return ConvertToCSharpDict(data);
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error loading run history!", e);
            return null;
        }
    }

    /// <summary>
    /// Checks the filenames which are in Epoch time format, and deletes those older than a month.
    /// </summary>
    public static void CleanupOldRunHistory()
    {
        try
        {
            if (!Directory.Exists(RunHistoryPath))
                return;

            var files = Directory.GetFiles(RunHistoryPath);
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long oneMonthInSeconds = 30L * 24 * 60 * 60;

            foreach (var file in files)
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                if (long.TryParse(fileName, out long fileTime))
                {
                    if (currentTime - fileTime > oneMonthInSeconds)
                    {
                        File.Delete(file);
                        ModLog.Info($"Deleted old run history file: {file}");
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            ModLog.Error("Error during cleanup of old run history files.", e);
        }
    }

    #region Helper Methods for Godot Conversion

    private static Godot.Collections.Dictionary ConvertToGodotDict(
        Dictionary<string, ICardInfo> cardStats
    )
    {
        var dict = new Godot.Collections.Dictionary();
        foreach (var kvp in cardStats)
        {
            // We manually build a dictionary for each info object
            var stats = new Godot.Collections.Dictionary
            {
                { "Type", kvp.Value.GetType().Name },
                { "TimesPlayed", kvp.Value.TimesPlayed },
                { "TimesDrawn", kvp.Value.TimesDrawn },
            };

            // Add specific logic for PowerCardInfo if needed
            if (kvp.Value is PowerCardInfo p)
            {
                stats["RoundsActive"] = p.RoundsActive;
                stats["TotalRoundsPassed"] = p.TotalRoundsPassed;
            }

            dict[kvp.Key] = stats;
        }
        return dict;
    }

    private static Dictionary<string, ICardInfo> ConvertToCSharpDict(
        Godot.Collections.Dictionary godotDict
    )
    {
        var result = new Dictionary<string, ICardInfo>();
        foreach (var key in godotDict.Keys)
        {
            var stats = godotDict[key].AsGodotDictionary();
            string type = (string)stats["Type"];

            ICardInfo info = type switch
            {
                nameof(AttackCardInfo) => new AttackCardInfo(),
                nameof(SkillCardInfo) => new SkillCardInfo(),
                nameof(PowerCardInfo) => new PowerCardInfo(),
                _ => new AttackCardInfo(), // Default
            };

            info.TimesPlayed = (int)stats["TimesPlayed"];
            info.TimesDrawn = (int)stats["TimesDrawn"];

            if (info is PowerCardInfo p)
            {
                p.RoundsActive = (int)stats["RoundsActive"];
                p.TotalRoundsPassed = (int)stats["TotalRoundsPassed"];
            }

            result[key.AsString()] = info;
        }
        return result;
    }

    #endregion
}

public class SingleplayerSaveData
{
    public required Dictionary<string, ICardInfo> CardStats { get; set; }
    public int CurrentCombatID { get; set; }
    public int CurrentRound { get; set; }
}

public class MultiplayerSaveData
{
    public required Dictionary<string, ICardInfo> CardStats { get; set; }
    public int CurrentCombatID { get; set; }
    public int CurrentRound { get; set; }
}
