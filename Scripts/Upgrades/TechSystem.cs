using System.Collections.Generic;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Economy;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Weapons;
using MinerMouse.World.Generation;

namespace MinerMouse.Upgrades;

public enum TechNodeState
{
    HiddenGroup,
    Locked,
    Available,
    Leveled,
    Maxed,
    Selected
}

public partial class TechSystem : Node
{
    public const int MaximumGroupCount = 10;
    public const string TechSystemGroup = "tech_system";

    [Signal] public delegate void TechNodeChangedEventHandler(string techId, int level, int state);
    [Signal] public delegate void TechGroupChangedEventHandler(int groupId, bool unlocked);

    public int RegisteredNodeCount => _nodesById.Count;
    public UpgradeRuntimeStats RuntimeStats { get; private set; } = UpgradeRuntimeStats.Calculate(new Dictionary<UpgradeType, int>());

    private readonly Dictionary<string, TechNodeController> _nodesById = new();
    private readonly Dictionary<string, int> _levels = new();
    private readonly HashSet<int> _unlockedGroups = new() { 0 };
    private readonly HashSet<int> _debugUnlockedGroups = new();
    private readonly Dictionary<string, string> _roundChoices = new();
    private GameManager _gameManager = null!;
    private UpgradeProgress _progress = null!;
    private SaveManager _saveManager = null!;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddToGroup(TechSystemGroup);
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _progress = GetNode<UpgradeProgress>("/root/UpgradeProgress");
        _saveManager = GetNode<SaveManager>("/root/SaveManager");
        _progress.LevelChanged += OnPersistentLevelChanged;
        _gameManager.RoundStarted += OnRoundStarted;
        _gameManager.RoundEnded += OnRoundEnded;
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_progress)) _progress.LevelChanged -= OnPersistentLevelChanged;
        if (IsInstanceValid(_gameManager))
        {
            _gameManager.RoundStarted -= OnRoundStarted;
            _gameManager.RoundEnded -= OnRoundEnded;
        }
    }

    public void RegisterNodes(IEnumerable<TechNodeController> nodes)
    {
        _nodesById.Clear();
        _levels.Clear();
        foreach (TechNodeController node in nodes)
        {
            TechDefinition? definition = node.Definition;
            string id = node.TechId;
            if (definition is null || string.IsNullOrWhiteSpace(id) || !_nodesById.TryAdd(id, node))
            {
                GD.PushError($"Invalid or duplicate tech node id on {node.Name}.");
                continue;
            }
            int storedLevel = definition.Kind switch
            {
                TechNodeKind.NextRoundBoost => _gameManager.GetTemporaryTechLevel(id),
                _ => _saveManager.Data.TechNodeLevels.GetValueOrDefault(id,
                    id == "MouseSelf" ? _progress.GetLevel(UpgradeType.MouseSelf) : 0)
            };
            _levels[id] = Mathf.Clamp(storedLevel, 0, node.EffectiveMaxLevel);
        }
        RebuildUnlockedGroups();
        RefreshRuntimeStats();
    }

    public TechNodeController? GetNodeById(string id) => _nodesById.GetValueOrDefault(id);
    public int GetLevel(string id) => _levels.GetValueOrDefault(id);
    public bool IsGroupUnlocked(int groupId) => _unlockedGroups.Contains(groupId);
    public bool IsSelected(TechNodeController node) => node.Definition is { Kind: TechNodeKind.ExclusiveChoice } definition &&
        GetLevel(node.TechId) > 0 && GetSelectedId(definition.EffectiveChoiceGroup) == node.TechId;
    public string GetSelectedId(string group) => (_gameManager.IsRunActive ? _roundChoices : _saveManager.Data.EquippedTechNodes)
        .GetValueOrDefault(group, string.Empty);
    public TechDefinition? GetSelectedDefinition(string group) => GetLevel(GetSelectedId(group))>0
        ? GetNodeById(GetSelectedId(group))?.Definition : null;
    public List<UpgradeType> GetUnlockedDropItems()
    {
        var result = new List<UpgradeType>();
        foreach (var node in _nodesById.Values)
            if (node.Definition is { ChoiceCategory: TechChoiceCategory.DropItem } definition &&
                definition.UpgradeType != UpgradeType.MixedPickup && GetLevel(node.TechId) > 0 && !result.Contains(definition.UpgradeType))
                result.Add(definition.UpgradeType);
        return result;
    }

    public bool CanAffordUpgrade(TechNodeController node)
    {
        TechDefinition? definition = node.Definition;
        TechNodeState state = GetState(node);
        if (definition is null || state is TechNodeState.HiddenGroup or TechNodeState.Locked or TechNodeState.Maxed)
            return false;
        if (GetLevel(node.TechId) >= node.EffectiveMaxLevel) return false;
        if (definition.Kind == TechNodeKind.NextRoundBoost && _gameManager.IsRunActive) return false;
        if (definition.ProvidesUpgrade && !UpgradeBalanceCatalog.All.ContainsKey(definition.UpgradeType))
            return false;
        return _gameManager.GetCurrency(definition.CostCurrency) >=
            definition.GetCost(GetLevel(node.TechId), node.EffectiveMaxLevel);
    }

    public double GetRoundDurationBonusSeconds()
    {
        double bonus = RuntimeStats.MaximumStamina - UpgradeBalanceCatalog.Calculate(UpgradeType.MaximumStamina, 0);
        foreach ((string id, TechNodeController node) in _nodesById)
        {
            if (node.Definition is { } definition &&
                definition.UpgradeType != UpgradeType.MaximumStamina &&
                (definition.Kind != TechNodeKind.ExclusiveChoice || IsSelected(node)))
                bonus += GetLevel(id) * definition.RoundDurationBonusSecondsPerLevel;
        }
        return Mathf.Max(0d, bonus);
    }

    public TechNodeState GetState(TechNodeController node)
    {
        TechDefinition? definition = node.Definition;
        if (definition is null || !IsGroupUnlocked(node.EffectiveGroupId)) return TechNodeState.HiddenGroup;
        int level = GetLevel(node.TechId);
        if (IsSelected(node)) return TechNodeState.Selected;
        if (level >= node.EffectiveMaxLevel) return TechNodeState.Maxed;
        if (level > 0) return TechNodeState.Leveled;
        if (node.PrerequisiteTechNodes.Count == 0 || ArePrerequisitesMet(node))
            return TechNodeState.Available;
        return TechNodeState.Locked;
    }

    public bool TryUpgrade(TechNodeController node)
    {
        TechDefinition? definition = node.Definition;
        TechNodeState state = GetState(node);
        if (definition is null || state is TechNodeState.HiddenGroup or TechNodeState.Locked or TechNodeState.Maxed ||
            GetLevel(node.TechId) >= node.EffectiveMaxLevel)
            return false;
        if (definition.Kind == TechNodeKind.NextRoundBoost && _gameManager.IsRunActive) return false;
        if (definition.ProvidesUpgrade && !UpgradeBalanceCatalog.All.ContainsKey(definition.UpgradeType))
            return false;

        string id = node.TechId;
        int level = GetLevel(id);
        int cost = definition.GetCost(level, node.EffectiveMaxLevel);
        if (!_gameManager.TrySpendCurrency(definition.CostCurrency, cost)) return false;
        level++;
        _levels[id] = level;
        if (definition.Kind == TechNodeKind.NextRoundBoost)
            _gameManager.SetTemporaryTechLevel(id, level);
        else if (definition.Kind is TechNodeKind.PermanentUpgrade or TechNodeKind.ExclusiveChoice)
        {
            _saveManager.Data.TechNodeLevels[id] = level;
            _saveManager.SaveGame();
        }
        else
            _gameManager.SetSessionTechLevel(id, level);
        if (definition.UnlocksGroupId != 0) UnlockGroup(definition.UnlocksGroupId);
        RefreshRuntimeStats();
        EmitSignal(SignalName.TechNodeChanged, id, level, (int)GetState(node));

        foreach (NodePath path in node.SubsequentTechNodes)
        {
            if (node.GetNodeOrNull<TechNodeController>(path) is { } subsequent && subsequent.Definition is not null)
                EmitSignal(SignalName.TechNodeChanged, subsequent.TechId, GetLevel(subsequent.TechId), (int)GetState(subsequent));
        }
        return true;
    }

    public float GetCalculatedValue(UpgradeType type) => RuntimeStats.GetValue(type);

    public int CalculateResourceReward(CurrencyType currency, int baseAmount) =>
        RuntimeStats.CalculateResourceReward(currency, baseAmount);

    private void RefreshRuntimeStats()
    {
        var levels = new Dictionary<UpgradeType, int>(_progress.GetAllLevels());
        var bonuses = new Dictionary<UpgradeType, float>();
        foreach ((string id, TechNodeController node) in _nodesById)
        {
            if (node.Definition is not { ProvidesUpgrade: true } definition || GetLevel(id) == 0) continue;
            if (definition.Kind == TechNodeKind.ExclusiveChoice &&
                definition.UpgradeType is not (UpgradeType.DashUnlock or UpgradeType.InvincibleDashUnlock) && !IsSelected(node)) continue;
            if (definition.Kind == TechNodeKind.NextRoundBoost &&
                (!_gameManager.IsRunActive || _gameManager.GetActiveTemporaryTechLevel(id) == 0)) continue;
            if (!UpgradeBalanceCatalog.All.ContainsKey(definition.UpgradeType)) continue;
            if (!Mathf.IsZeroApprox(node.ValuePerLevel))
                bonuses[definition.UpgradeType] = bonuses.GetValueOrDefault(definition.UpgradeType) +
                    node.ValuePerLevel * GetLevel(id);
            else if (definition.UpgradeType is UpgradeType.AutoAttackUnlock or UpgradeType.DashUnlock or UpgradeType.InvincibleDashUnlock)
                levels[definition.UpgradeType] = 1;
            else
                levels[definition.UpgradeType] = levels.GetValueOrDefault(definition.UpgradeType) + GetLevel(id);
        }
        RuntimeStats = UpgradeRuntimeStats.Calculate(levels, bonuses);
        ApplyRuntimeStats();
    }

    public void ResetAllTech()
    {
        if (!OS.HasFeature("editor")) return;
        _debugUnlockedGroups.Clear();
        _saveManager.Data.BossUnlockedTechGroup = 0;
        _gameManager.ResetSessionTechLevels();
        _gameManager.ClearTechChoicesAndTemporary();
        _saveManager.Data.EquippedTechNodes.Clear();
        _roundChoices.Clear();
        _progress.ResetAllLevels();
        foreach (string id in new List<string>(_levels.Keys)) _levels[id] = 0;
        RebuildUnlockedGroups();
        RefreshRuntimeStats();
        EmitSignal(SignalName.TechGroupChanged, 0, true);
    }

    public bool TryToggleSelection(TechNodeController node)
    {
        if (node.Definition is not { Kind: TechNodeKind.ExclusiveChoice } definition ||
            _gameManager.IsRunActive || GetLevel(node.TechId) <= 0 || !IsGroupUnlocked(node.EffectiveGroupId)) return false;
        string group = definition.EffectiveChoiceGroup;
        if (string.IsNullOrWhiteSpace(group)) return false;
        if (GetSelectedId(group) == node.TechId) _saveManager.Data.EquippedTechNodes.Remove(group);
        else _saveManager.Data.EquippedTechNodes[group] = node.TechId;
        _saveManager.SaveGame();
        foreach ((string id, TechNodeController candidate) in _nodesById)
        {
            if (candidate.Definition is not { Kind: TechNodeKind.ExclusiveChoice } choice ||
                choice.EffectiveChoiceGroup != group) continue;
            EmitSignal(SignalName.TechNodeChanged, id, _levels[id], (int)GetState(candidate));
        }
        RebuildUnlockedGroups();
        RefreshRuntimeStats();
        EmitSignal(SignalName.TechGroupChanged, 0, true);
        return true;
    }

    private void RebuildUnlockedGroups()
    {
        _unlockedGroups.Clear();
        _unlockedGroups.Add(0);
        foreach ((string id, TechNodeController node) in _nodesById)
            if (node.Definition is { } definition && definition.UnlocksGroupId != 0 && GetLevel(id) > 0)
                _unlockedGroups.Add(definition.UnlocksGroupId);
        foreach (int group in _debugUnlockedGroups) _unlockedGroups.Add(group);
        for (int group = 1; group <= Mathf.Clamp(_saveManager.Data.BossUnlockedTechGroup, 0, 6); group++)
            _unlockedGroups.Add(group);
        for (int group = 2; group <= 6; group++)
            if (!_unlockedGroups.Contains(group - 1)) _unlockedGroups.Remove(group);
    }

    private void OnRoundStarted()
    {
        _roundChoices.Clear();
        foreach (var pair in _saveManager.Data.EquippedTechNodes)
            if (GetLevel(pair.Value) > 0) _roundChoices[pair.Key] = pair.Value;
        RefreshRuntimeStats();
    }

    private void OnRoundEnded(int reason)
    {
        _roundChoices.Clear();
        foreach ((string id, TechNodeController node) in _nodesById)
            if (node.Definition?.Kind == TechNodeKind.NextRoundBoost) _levels[id] = 0;
        RebuildUnlockedGroups();
        RefreshRuntimeStats();
        EmitSignal(SignalName.TechGroupChanged, 0, true);
    }

    private void ApplyRuntimeStats()
    {
        if (GetTree().GetFirstNodeInGroup("player") is PlayerController player)
        {
            player.ApplyUpgradeStats(RuntimeStats);
            player.Combat.QuickShotUnlocked = GetLevel("QuickShotUnlock") > 0;
            player.Combat.BombThrowUnlocked = GetLevel("BombThrowUnlock") > 0;
            player.Combat.SetSelectedSkill(GetSelectedDefinition("active_skill")?.ActiveSkill ?? ActiveSkillKind.None);
        }
        if (GetTree().GetFirstNodeInGroup("melee_weapon") is MeleeAttackController melee) melee.ApplyUpgradeStats(RuntimeStats);
        if (GetTree().GetFirstNodeInGroup("bow_weapon") is BowController bow) bow.ApplyUpgradeStats(RuntimeStats);
        if (GetTree().GetFirstNodeInGroup("grenade_weapon") is GrenadeController grenade) grenade.ApplyUpgradeStats(RuntimeStats);
        if (GetTree().GetFirstNodeInGroup("random_spawner") is GridRandomSpawner spawner) spawner.ApplyUpgradeStats(RuntimeStats);
    }

    private void OnPersistentLevelChanged(int upgradeType, int level)
    {
        RefreshRuntimeStats();
    }

    public bool UnlockGroup(int groupId)
    {
        if (groupId is >= 2 and <= 6 && !IsGroupUnlocked(groupId - 1)) return false;
        if (!_unlockedGroups.Add(groupId)) return false;
        EmitSignal(SignalName.TechGroupChanged, groupId, true);
        return true;
    }

    public bool UnlockBossGroup(int groupId)
    {
        if (groupId is < 2 or > 6 || !IsGroupUnlocked(groupId - 1) ||
            groupId <= _saveManager.Data.BossUnlockedTechGroup) return false;
        _saveManager.Data.BossUnlockedTechGroup = groupId;
        _saveManager.SaveGame();
        RebuildUnlockedGroups();
        EmitSignal(SignalName.TechGroupChanged, groupId, true);
        return true;
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!OS.HasFeature("editor") || inputEvent is not InputEventKey { Pressed: true, Echo: false } key) return;
        int group = key.Keycode switch
        {
            Key.Kp1 => 1, Key.Kp2 => 2, Key.Kp3 => 3, Key.Kp4 => 4, Key.Kp5 => 5, Key.Kp6 => 6, _ => 0
        };
        if (group == 0) return;
        if (UnlockGroup(group))
        {
            _debugUnlockedGroups.Add(group);
            GD.Print($"Debug: unlocked tech group {group}.");
        }
        else if (!IsGroupUnlocked(group - 1)) GD.Print($"Unlock tech group {group - 1} first.");
        GetViewport().SetInputAsHandled();
    }

    private bool ArePrerequisitesMet(TechNodeController node)
    {
        if (node.PrerequisiteTechNodes.Count == 0) return false;
        foreach (NodePath path in node.PrerequisiteTechNodes)
        {
            TechNodeController? prerequisite = node.GetNodeOrNull<TechNodeController>(path);
            if (prerequisite?.Definition is null || GetLevel(prerequisite.TechId) < 1) return false;
        }
        return true;
    }
}
