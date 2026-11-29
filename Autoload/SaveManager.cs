using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using MinerMouse.Core;

namespace MinerMouse.Autoload;

public interface ISaveManager
{
    bool HasSaveData { get; }
    bool SaveGame();
    bool LoadGame();
}

public partial class SaveManager : Node, ISaveManager
{
    public const int CurrentSaveVersion = 6;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    [Export(PropertyHint.File, "*.json")]
    public string SavePath { get; set; } = "user://savegame.json";

    public bool HasSaveData => FileAccess.FileExists(SavePath);
    public SaveData Data { get; private set; } = CreateDefaultData();

    public override void _Ready()
    {
        LoadGame();
    }

    public bool SaveGame()
    {
        Data.Version = CurrentSaveVersion;
        Normalize(Data);

        using FileAccess? file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PushError($"Failed to open save path {SavePath}: {FileAccess.GetOpenError()}.");
            return false;
        }

        try
        {
            file.StoreString(JsonSerializer.Serialize(Data, JsonOptions));
        }
        catch (System.Exception exception)
        {
            GD.PushError($"Failed to serialize save data: {exception.Message}");
            return false;
        }
        return true;
    }

    public bool LoadGame()
    {
        if (!HasSaveData)
        {
            Data = CreateDefaultData();
            ApplySettings();
            return false;
        }

        try
        {
            string json = FileAccess.GetFileAsString(SavePath);
            SaveData? loaded = JsonSerializer.Deserialize<SaveData>(json, JsonOptions);
            if (loaded is null || !TryUpgrade(loaded))
            {
                Data = CreateDefaultData();
                ApplySettings();
                return false;
            }

            Normalize(loaded);
            Data = loaded;
            ApplySettings();
            return true;
        }
        catch (JsonException exception)
        {
            Data = CreateDefaultData();
            ApplySettings();
            GD.PushWarning($"Save data at {SavePath} is damaged and was ignored: {exception.Message}");
            return false;
        }
        catch (System.Exception exception)
        {
            Data = CreateDefaultData();
            ApplySettings();
            GD.PushWarning($"Save data at {SavePath} could not be loaded and was ignored: {exception.Message}");
            return false;
        }
    }

    public Godot.Collections.Array<string> GetUnlockedTechIds()
    {
        return new Godot.Collections.Array<string>(Data.PersistentTechIds.OrderBy(id => id));
    }

    public void SetUnlockedTechIds(IEnumerable<string> ids)
    {
        Data.PersistentTechIds = ids
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .OrderBy(id => id)
            .ToList();
    }

    public bool SaveSettings(SettingsSaveData settings)
    {
        Data.Settings = new SettingsSaveData
        {
            MasterVolume = settings.MasterVolume,
            MusicVolume = settings.MusicVolume,
            SfxVolume = settings.SfxVolume,
            Fullscreen = settings.Fullscreen,
            TechTreeZoomInverted = settings.TechTreeZoomInverted,
            InputBindings = InputBindingUtility.CloneBindings(settings.InputBindings)
        };
        Normalize(Data);
        ApplySettings();
        return SaveGame();
    }

    public bool RecordVictory(double clearTime, int goldCollected, double bossTime)
    {
        if (clearTime > 0d && (Data.BestClearTime <= 0d || clearTime < Data.BestClearTime))
        {
            Data.BestClearTime = clearTime;
        }
        if (goldCollected > Data.BestGoldCollected)
        {
            Data.BestGoldCollected = goldCollected;
        }
        if (bossTime > 0d && (Data.BestBossTime <= 0d || bossTime < Data.BestBossTime))
        {
            Data.BestBossTime = bossTime;
        }
        return SaveGame();
    }

    public void ResetInMemory()
    {
        Data = CreateDefaultData();
    }

    private static SaveData CreateDefaultData()
    {
        return new SaveData { Version = CurrentSaveVersion };
    }

    private static bool TryUpgrade(SaveData data)
    {
        if (data.Version > CurrentSaveVersion)
        {
            GD.PushWarning($"Save version {data.Version} is newer than supported version {CurrentSaveVersion}.");
            return false;
        }

        // Version 0 represents a file created before explicit versioning.
        if (data.Version <= 0)
        {
            data.Version = 1;
        }

        if (data.Version == 1)
        {
            data.Settings ??= new SettingsSaveData();
            data.Settings.InputBindings ??= new Dictionary<string, ActionBindingSaveData>();
            data.Version = 2;
        }
        if (data.Version == 2)
        {
            data.Settings ??= new SettingsSaveData();
            data.Version = 3;
        }
        if (data.Version == 3)
        {
            data.UpgradeLevels ??= new Dictionary<string, int>();
            data.Version = 4;
        }
        if (data.Version == 4)
        {
            data.TechNodeLevels ??= new Dictionary<string, int>();
            data.Version = 5;
        }
        if (data.Version == 5)
        {
            data.UnlockedLevelCount = 1;
            data.Version = 6;
        }
        return true;
    }

    private static void Normalize(SaveData data)
    {
        data.UnlockedLevelCount = Mathf.Clamp(data.UnlockedLevelCount, 1, LevelCatalog.Names.Length);
        data.Settings ??= new SettingsSaveData();
        data.Settings.MasterVolume = Mathf.Clamp(data.Settings.MasterVolume, 0f, 1f);
        data.Settings.MusicVolume = Mathf.Clamp(data.Settings.MusicVolume, 0f, 1f);
        data.Settings.SfxVolume = Mathf.Clamp(data.Settings.SfxVolume, 0f, 1f);
        data.Settings.InputBindings = InputBindingUtility.CloneBindings(data.Settings.InputBindings);
        data.BestClearTime = Mathf.Max(0d, data.BestClearTime);
        data.BestGoldCollected = Mathf.Max(0, data.BestGoldCollected);
        data.BestBossTime = Mathf.Max(0d, data.BestBossTime);
        data.PersistentTechIds = (data.PersistentTechIds ?? new List<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .OrderBy(id => id)
            .ToList();
        data.UpgradeLevels ??= new Dictionary<string, int>();
        data.TechNodeLevels ??= new Dictionary<string, int>();
        data.EquippedTechNodes ??= new Dictionary<string, string>();
    }

    private void ApplySettings()
    {
        SetBusVolume("Master", Data.Settings.MasterVolume);
        SetBusVolume("Music", Data.Settings.MusicVolume);
        SetBusVolume("SFX", Data.Settings.SfxVolume);
        InputBindingUtility.ApplyBindings(Data.Settings.InputBindings);
        DisplayServer.WindowSetMode(Data.Settings.Fullscreen
            ? DisplayServer.WindowMode.Fullscreen
            : DisplayServer.WindowMode.Windowed);
    }

    private static void SetBusVolume(string busName, float linearVolume)
    {
        int busIndex = AudioServer.GetBusIndex(busName);
        if (busIndex >= 0)
        {
            AudioServer.SetBusVolumeDb(busIndex, Mathf.LinearToDb(linearVolume));
        }
    }
}
