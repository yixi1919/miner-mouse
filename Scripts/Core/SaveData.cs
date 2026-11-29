using System.Collections.Generic;

namespace MinerMouse.Core;

public sealed class SaveData
{
    public int Version { get; set; }
    public SettingsSaveData Settings { get; set; } = new();
    public double BestClearTime { get; set; }
    public int BestGoldCollected { get; set; }
    public double BestBossTime { get; set; }
    public List<string> PersistentTechIds { get; set; } = new();
    public Dictionary<string, int> UpgradeLevels { get; set; } = new();
    public Dictionary<string, int> TechNodeLevels { get; set; } = new();
    public Dictionary<string, string> EquippedTechNodes { get; set; } = new();
    public int BossUnlockedTechGroup { get; set; }
    public int UnlockedLevelCount { get; set; } = 1;
}

public sealed class SettingsSaveData
{
    public float MasterVolume { get; set; } = 1f;
    public float MusicVolume { get; set; } = 1f;
    public float SfxVolume { get; set; } = 1f;
    public bool Fullscreen { get; set; }
    public bool TechTreeZoomInverted { get; set; } = false;
    public Dictionary<string, ActionBindingSaveData> InputBindings { get; set; } = new();
}

public sealed class ActionBindingSaveData
{
    public InputBindingSaveData? KeyboardMouse { get; set; }
    public InputBindingSaveData? Gamepad { get; set; }
}

public sealed class InputBindingSaveData
{
    public string Type { get; set; } = string.Empty;
    public long Code { get; set; }
    public bool PhysicalKey { get; set; }
    public float AxisValue { get; set; }
}
