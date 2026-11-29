using System.Collections.Generic;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.Weapons;

namespace MinerMouse.Upgrades;

public partial class UpgradeSystem : Node
{
    [Signal]
    public delegate void UpgradePurchasedEventHandler(int upgradeType, int newLevel);

    [Export]
    public Godot.Collections.Array<UpgradeDefinition> Definitions { get; set; } = new();

    [Export]
    public NodePath PlayerPath { get; set; } = "../World/Player";

    private readonly Dictionary<UpgradeType, int> _levels = new();
    private GameManager _gameManager = null!;
    private PlayerController _player = null!;
    private MeleeAttackController _melee = null!;
    private UpgradeProgress _progress = null!;
    public UpgradeRuntimeStats RuntimeStats { get; private set; } = UpgradeRuntimeStats.Calculate(new Dictionary<UpgradeType, int>());

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _progress = GetNode<UpgradeProgress>("/root/UpgradeProgress");
        _player = GetNode<PlayerController>(PlayerPath);
        _melee = _player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");

        foreach (UpgradeDefinition definition in Definitions)
        {
            if (!_levels.TryAdd(definition.Type, _progress.GetLevel(definition.Type)))
            {
                GD.PushError($"Duplicate upgrade definition for {definition.Type}.");
            }
        }
        RefreshRuntimeStats();
    }

    public int GetLevel(UpgradeDefinition definition)
    {
        return _levels.GetValueOrDefault(definition.Type);
    }

    public int GetCurrentPrice(UpgradeDefinition definition)
    {
        return definition.GetPrice(GetLevel(definition));
    }

    public bool TryPurchase(UpgradeDefinition definition)
    {
        if (!UpgradeBalanceCatalog.All.ContainsKey(definition.Type) ||
            !_levels.TryGetValue(definition.Type, out int currentLevel))
        {
            return false;
        }

        int price = definition.GetPrice(currentLevel);
        if (!_gameManager.TrySpendCoins(price))
        {
            return false;
        }

        ApplyEffect(definition);
        int newLevel = currentLevel + 1;
        _levels[definition.Type] = newLevel;
        _progress.SetLevel(definition.Type, newLevel);
        RefreshRuntimeStats();
        EmitSignal(SignalName.UpgradePurchased, (int)definition.Type, newLevel);
        return true;
    }

    private void ApplyEffect(UpgradeDefinition definition)
    {
        switch (definition.Type)
        {
            case UpgradeType.MeleeDamage:
                _melee.AddDamage(definition.EffectPerLevel);
                break;
            case UpgradeType.MeleeAttackSpeed:
                _melee.AddAttackSpeed(definition.EffectPerLevel);
                break;
            case UpgradeType.MaximumHealth:
                _player.AddMaximumHealth(definition.EffectPerLevel);
                break;
            case UpgradeType.MoveSpeed:
                _player.AddMoveSpeed(definition.EffectPerLevel);
                break;
        }
    }

    public float GetCalculatedValue(UpgradeType type) => RuntimeStats.GetValue(type);

    private void RefreshRuntimeStats() => RuntimeStats = UpgradeRuntimeStats.Calculate(_levels);
}
