using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.Weapons;
using MinerMouse.World;

namespace MinerMouse.Tests;

public partial class CoinPickupStage6Test : Node
{
    private bool _failed;

    public override async void _Ready()
    {
        GameManager gameManager = GetNode<GameManager>("/root/GameManager");
        gameManager.ResetRunEconomy();

        Node2D gameRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/MineDemoGameRoot.tscn").Instantiate<Node2D>();
        AddChild(gameRoot);
        await WaitForPhysicsFrames(3);

        Node2D map = gameRoot.GetNode<Node2D>("World/MineDemoMap");
        PlayerController player = gameRoot.GetNode<PlayerController>("World/Player");
        MeleeAttackController melee = player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");
        Label coinLabel = gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/CoinLabel");

        CheckHudDefaults(gameRoot, coinLabel);

        Ore ore = map.GetNode<Ore>("Destructibles/Ore01");
        player.GlobalPosition = ore.GlobalPosition + Vector2.Left * 60f;
        melee.TryAttack(Vector2.Right);
        await WaitForCooldown(melee.Config!.AttackCooldown);
        melee.TryAttack(Vector2.Right);

        int oreCoinCount = GetTree().GetNodesInGroup("coin_pickup").Count;
        Check(ore.IsDestroyed, "Player melee destroys the ore.");
        Check(oreCoinCount is >= 3 and <= 5, "Destroyed ore spawns its configured coin count.");

        await WaitForCoinTotal(gameManager, oreCoinCount);
        Check(gameManager.CurrentCoins == oreCoinCount, "Nearby ore coins are attracted and collected automatically.");
        Check(coinLabel.Text == $"金币: {oreCoinCount}", "HUD updates when ore coins are collected.");

        await WaitForCooldown(melee.Config.AttackCooldown);
        Crate crate = map.GetNode<Crate>("Destructibles/Crate01");
        player.GlobalPosition = crate.GlobalPosition + Vector2.Left * 60f;
        melee.TryAttack(Vector2.Right);

        int crateCoinCount = GetTree().GetNodesInGroup("coin_pickup").Count;
        Check(crate.IsDestroyed, "Player melee destroys the crate.");
        Check(crateCoinCount is >= 2 and <= 4, "Destroyed crate spawns its configured coin count.");

        int expectedTotal = oreCoinCount + crateCoinCount;
        await WaitForCoinTotal(gameManager, expectedTotal);
        Check(gameManager.CurrentCoins == expectedTotal, "Crate coins add to the current run total.");
        Check(coinLabel.Text == $"金币: {expectedTotal}", "HUD coin count stays synchronized with GameManager events.");
        Check(GetTree().GetNodesInGroup("coin_pickup").Count == 0, "Collected coins remove themselves.");

        GD.Print(_failed ? "COIN_PICKUP_STAGE_6_TEST_FAILED" : "COIN_PICKUP_STAGE_6_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    private void CheckHudDefaults(Node2D gameRoot, Label coinLabel)
    {
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/HealthLabel").Text.StartsWith("HP: 100"), "HUD displays player HP.");
        Check(coinLabel.Text == "金币: 0", "HUD starts with zero coins.");
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/MagicParticleLabel").Text == "魔法微粒: 0", "HUD displays magic particles.");
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/ArrowLabel").Text == "箭矢: 6 / 6", "HUD displays configured arrows.");
        Check(gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/GrenadeLabel").Text == "手雷: 3 / 3", "HUD displays configured grenades.");
    }

    private async Task WaitForCoinTotal(GameManager gameManager, int expectedTotal)
    {
        const int maximumFrames = 180;
        for (int frame = 0; frame < maximumFrames && gameManager.CurrentCoins < expectedTotal; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private async Task WaitForCooldown(float seconds)
    {
        await WaitForPhysicsFrames(Mathf.CeilToInt(seconds * 60f) + 2);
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
        if (condition)
        {
            return;
        }

        _failed = true;
        GD.PushError(message);
    }
}
