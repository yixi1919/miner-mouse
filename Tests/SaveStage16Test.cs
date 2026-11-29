using System.Threading.Tasks;
using System.Linq;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class SaveStage16Test : Node
{
    private const string TestSavePath = "user://stage16_save_test.json";
    private bool _failed;

    public override void _Ready()
    {
        SaveManager saveManager = GetNode<SaveManager>("/root/SaveManager");
        string originalSavePath = saveManager.SavePath;
        RemoveTestSave();
        saveManager.SavePath = TestSavePath;
        saveManager.ResetInMemory();

        Check(!saveManager.LoadGame(), "First launch without a save uses defaults without failing.");
        Check(saveManager.Data.Version == SaveManager.CurrentSaveVersion &&
            saveManager.Data.Settings is not null && saveManager.Data.BestClearTime == 0d,
            "First-launch data contains a current version and safe defaults.");

        Check(saveManager.SaveSettings(new SettingsSaveData
        {
            MasterVolume = 0.45f,
            Fullscreen = true,
            TechTreeZoomInverted = true
        }), "Settings can be saved.");
        saveManager.SetUnlockedTechIds(new[] { "ArrowExtraPierce", "SprintUnlock", "SprintUnlock", "" });
        Check(saveManager.RecordVictory(125.5d, 80, 32.25d), "Victory records can be saved.");
        Check(saveManager.RecordVictory(150d, 40, 40d), "Worse results do not prevent saving.");

        saveManager.ResetInMemory();
        Check(saveManager.LoadGame(), "A valid save reloads successfully.");
        SettingsSaveData loadedSettings = saveManager.Data.Settings ?? new SettingsSaveData();
        Check(Mathf.IsEqualApprox(loadedSettings.MasterVolume, 0.45f) && loadedSettings.Fullscreen &&
            loadedSettings.TechTreeZoomInverted,
            "Settings reload from user storage.");
        Check(Mathf.IsEqualApprox((float)saveManager.Data.BestClearTime, 125.5f) &&
            saveManager.Data.BestGoldCollected == 80 &&
            Mathf.IsEqualApprox((float)saveManager.Data.BestBossTime, 32.25f),
            "Best records retain the better clear, gold, and Boss values.");
        Check(saveManager.GetUnlockedTechIds().SequenceEqual(new[] { "ArrowExtraPierce", "SprintUnlock" }),
            "Persistent tech IDs are normalized and restored.");

        WriteRaw("{\"Version\":1,\"BestGoldCollected\":17}");
        Check(saveManager.LoadGame() && saveManager.Data.BestGoldCollected == 17 &&
            saveManager.Data.Settings is not null && saveManager.Data.BestClearTime == 0d &&
            saveManager.GetUnlockedTechIds().Count == 0,
            "Missing fields receive defaults.");

        WriteRaw("{\"BestGoldCollected\":12}");
        Check(saveManager.LoadGame() && saveManager.Data.Version == SaveManager.CurrentSaveVersion &&
            saveManager.Data.BestGoldCollected == 12,
            "Unversioned data follows the reserved version-upgrade path.");

        WriteRaw("this is not valid json");
        Check(!saveManager.LoadGame() && saveManager.Data.Version == SaveManager.CurrentSaveVersion &&
            saveManager.Data.BestGoldCollected == 0,
            "Damaged save data is ignored and replaced in memory with safe defaults.");

        WriteRaw("{\"Version\":999,\"BestGoldCollected\":999}");
        Check(!saveManager.LoadGame() && saveManager.Data.BestGoldCollected == 0,
            "Unsupported future save versions are not loaded as current data.");

        Check(new TechDefinition().MaxLevel == 1 && new TechDefinition().GroupId == 1,
            "New tech definitions have safe inspector defaults.");
        RemoveTestSave();
        saveManager.SavePath = originalSavePath;
        saveManager.LoadGame();
        GD.Print(_failed ? "SAVE_STAGE_16_TEST_FAILED" : "SAVE_STAGE_16_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    private static void WriteRaw(string text)
    {
        using FileAccess? file = FileAccess.Open(TestSavePath, FileAccess.ModeFlags.Write);
        file?.StoreString(text);
    }

    private static void RemoveTestSave()
    {
        if (FileAccess.FileExists(TestSavePath))
        {
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(TestSavePath));
        }
    }

    private async Task WaitForPhysicsFrames(int count)
    {
        for (int index = 0; index < count; index++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void Check(bool condition, string message)
    {
        if (condition) return;
        _failed = true;
        GD.PushError(message);
    }
}
