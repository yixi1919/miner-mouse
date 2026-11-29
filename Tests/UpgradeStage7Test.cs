using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;

namespace MinerMouse.Tests;

public partial class UpgradeStage7Test : Node
{
    private static readonly StringName ToggleUpgradePanelAction = "toggle_upgrade_panel";

    private bool _failed;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        GameManager gameManager = GetNode<GameManager>("/root/GameManager");
        gameManager.ResetRunEconomy();
        gameManager.SetState(GameState.Playing);
        gameManager.AddCoins(1000);

        Node2D gameRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/MineDemoGameRoot.tscn").Instantiate<Node2D>();
        AddChild(gameRoot);
        await WaitForProcessFrames(3);

        UpgradeSystem upgrades = gameRoot.GetNode<UpgradeSystem>("UpgradeSystem");
        UpgradePanelController panel = gameRoot.GetNode<UpgradePanelController>("UI/UpgradePanel");
        PlayerController player = gameRoot.GetNode<PlayerController>("World/Player");
        MeleeAttackController melee = player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");

        Check(upgrades.Definitions.Count == 4, "Four upgrade definitions are configured.");
        int attributeRowCount = gameRoot.GetNode<VBoxContainer>("UI/UpgradePanel/CenterContainer/PanelArt/LeftRows").GetChildCount() +
            gameRoot.GetNode<VBoxContainer>("UI/UpgradePanel/CenterContainer/PanelArt/RightRows").GetChildCount();
        Check(attributeRowCount == 21, "The current-attributes panel displays all requested actual values.");

        await TogglePanelWithInput();
        Check(panel.Visible, "U opens the upgrade panel.");
        Check(GetTree().Paused, "Opening the upgrade panel pauses gameplay.");
        Check(gameManager.CurrentState == GameState.Paused, "GameManager enters Paused state.");

        UpgradeDefinition damageDefinition = FindDefinition(upgrades, UpgradeType.MeleeDamage);
        UpgradeDefinition attackSpeedDefinition = FindDefinition(upgrades, UpgradeType.MeleeAttackSpeed);
        UpgradeDefinition healthDefinition = FindDefinition(upgrades, UpgradeType.MaximumHealth);
        UpgradeDefinition moveSpeedDefinition = FindDefinition(upgrades, UpgradeType.MoveSpeed);

        float initialDamage = melee.Damage;
        float initialCooldown = melee.AttackCooldown;
        float initialMoveSpeed = player.MoveSpeed;

        int coinsBeforeDamage = gameManager.CurrentCoins;
        int damagePrice = upgrades.GetCurrentPrice(damageDefinition);
        Check(upgrades.TryPurchase(damageDefinition), "Melee damage upgrade can be purchased.");
        Check(gameManager.CurrentCoins == coinsBeforeDamage - damagePrice, "Purchase deducts the correct coin price.");
        Check(upgrades.GetLevel(damageDefinition) == 1, "Purchased upgrade level increases.");
        Check(Mathf.IsEqualApprox(melee.Damage, initialDamage + damageDefinition.EffectPerLevel), "Melee damage increases by configured effect.");
        Check(upgrades.GetCurrentPrice(damageDefinition) > damagePrice, "Upgrade price grows with level.");

        Check(upgrades.TryPurchase(attackSpeedDefinition), "Attack speed upgrade can be purchased.");
        Check(melee.AttackCooldown < initialCooldown, "Attack speed upgrade reduces attack cooldown.");

        var incomingDamage = new DamageInfo(30f, player.GlobalPosition, Vector2.Zero, null);
        player.TakeDamage(in incomingDamage);
        float injuredHealth = player.CurrentHealth;
        float previousMaximumHealth = player.MaxHealth;
        Check(upgrades.TryPurchase(healthDefinition), "Maximum health upgrade can be purchased.");
        Check(Mathf.IsEqualApprox(player.MaxHealth, previousMaximumHealth + healthDefinition.EffectPerLevel), "Maximum health increases by configured effect.");
        Check(Mathf.IsEqualApprox(player.CurrentHealth, injuredHealth + healthDefinition.EffectPerLevel), "Maximum health upgrade also grants the added health amount.");

        Check(upgrades.TryPurchase(moveSpeedDefinition), "Move speed upgrade can be purchased.");
        Check(Mathf.IsEqualApprox(player.MoveSpeed, initialMoveSpeed + moveSpeedDefinition.EffectPerLevel), "Move speed increases by configured effect.");

        CheckHudValues(gameRoot, player, melee);

        int damageLevelBeforeFailedPurchase = upgrades.GetLevel(damageDefinition);
        gameManager.ResetRunEconomy();
        Check(!upgrades.TryPurchase(damageDefinition), "Purchase fails when coins are insufficient.");
        Check(upgrades.GetLevel(damageDefinition) == damageLevelBeforeFailedPurchase, "Failed purchase does not increase level.");

        await TogglePanelWithInput();
        Check(!panel.Visible, "U closes the upgrade panel.");
        Check(!GetTree().Paused, "Closing the upgrade panel resumes gameplay.");
        Check(gameManager.CurrentState == GameState.Playing, "GameManager returns to Playing state.");

        GD.Print(_failed ? "UPGRADE_STAGE_7_TEST_FAILED" : "UPGRADE_STAGE_7_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree()
    {
        Input.ActionRelease(ToggleUpgradePanelAction);
        GetTree().Paused = false;
    }

    private async Task TogglePanelWithInput()
    {
        Input.ActionRelease(ToggleUpgradePanelAction);
        await WaitForProcessFrames(1);
        Input.ActionPress(ToggleUpgradePanelAction);
        await WaitForProcessFrames(1);
        Input.ActionRelease(ToggleUpgradePanelAction);
        await WaitForProcessFrames(1);
    }

    private static UpgradeDefinition FindDefinition(UpgradeSystem upgrades, UpgradeType type)
    {
        foreach (UpgradeDefinition definition in upgrades.Definitions)
        {
            if (definition.Type == type)
            {
                return definition;
            }
        }

        throw new System.InvalidOperationException($"Missing upgrade definition: {type}");
    }

    private void CheckHudValues(Node2D gameRoot, PlayerController player, MeleeAttackController melee)
    {
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/HealthLabel").Text == $"HP: {player.CurrentHealth:0} / {player.MaxHealth:0}",
            "HUD reflects current and maximum health changes.");
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/MeleeDamageLabel").Text == $"近战伤害: {melee.Damage:0.##}",
            "HUD reflects melee damage changes.");
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/AttackCooldownLabel").Text == $"攻击间隔: {melee.AttackCooldown:0.00}s",
            "HUD reflects attack speed changes.");
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/MoveSpeedLabel").Text == $"移动速度: {player.MoveSpeed:0.##}",
            "HUD reflects move speed changes.");
    }

    private async Task WaitForProcessFrames(int count)
    {
        for (int index = 0; index < count; index++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        _failed = true;
        GD.PushError(message);
    }
}
