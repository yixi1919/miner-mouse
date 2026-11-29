using System.Collections.Generic;
using Godot;
using MinerMouse.Upgrades;

namespace MinerMouse.Autoload;

public partial class UpgradeProgress : Node
{
    [Signal] public delegate void LevelChangedEventHandler(int upgradeType, int level);

    private SaveManager _saveManager = null!;
    private readonly Dictionary<UpgradeType, int> _levels = new();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _saveManager = GetNode<SaveManager>("/root/SaveManager");
        foreach ((UpgradeType type, UpgradeBalance balance) in UpgradeBalanceCatalog.All)
        {
            int saved = _saveManager.Data.UpgradeLevels.GetValueOrDefault(type.ToString());
            _levels[type] = Mathf.Clamp(saved, 0, balance.MaxLevel);
        }
        SyncSaveDictionary(true);
    }

    public int GetLevel(UpgradeType type) => _levels.GetValueOrDefault(type);

    public IReadOnlyDictionary<UpgradeType, int> GetAllLevels() => _levels;

    public bool SetLevel(UpgradeType type, int level, bool saveImmediately = true)
    {
        if (!UpgradeBalanceCatalog.All.TryGetValue(type, out UpgradeBalance balance))
        {
            GD.PushWarning($"No upgrade balance is configured for {type}.");
            return false;
        }
        int normalized = Mathf.Clamp(level, 0, balance.MaxLevel);
        // These are permanent purchases. Only the explicit editor reset clears them.
        if (type is UpgradeType.DashUnlock or UpgradeType.InvincibleDashUnlock && normalized < GetLevel(type)) return false;
        if (GetLevel(type) == normalized) return false;
        _levels[type] = normalized;
        SyncSaveDictionary(saveImmediately);
        EmitSignal(SignalName.LevelChanged, (int)type, normalized);
        return true;
    }

    public bool AddLevel(UpgradeType type) => SetLevel(type, GetLevel(type) + 1);

    public void ResetAllLevels()
    {
        if (!OS.HasFeature("editor")) return;
        _saveManager.Data.PersistentTechIds.Clear();
        _saveManager.Data.TechNodeLevels.Clear();
        _saveManager.Data.EquippedTechNodes.Clear();
        var changed = new List<UpgradeType>();
        foreach (UpgradeType type in new List<UpgradeType>(_levels.Keys))
        {
            if (_levels[type] == 0) continue;
            _levels[type] = 0;
            changed.Add(type);
        }
        SyncSaveDictionary(true);
        foreach (UpgradeType type in changed) EmitSignal(SignalName.LevelChanged, (int)type, 0);
    }

    public UpgradeRuntimeStats CalculateStats() => UpgradeRuntimeStats.Calculate(_levels);

    private void SyncSaveDictionary(bool writeFile)
    {
        var serialized = new Dictionary<string, int>();
        foreach ((UpgradeType type, int level) in _levels) serialized[type.ToString()] = level;
        _saveManager.Data.UpgradeLevels = serialized;
        if (writeFile) _saveManager.SaveGame();
    }
}
