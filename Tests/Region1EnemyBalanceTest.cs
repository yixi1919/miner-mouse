using Godot;
using System;
using MinerMouse.Combat;
using MinerMouse.Enemies;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class Region1EnemyBalanceTest : Node2D
{
    public override void _Ready()
    {
        try
        {
            const string prefix = "res://Scenes/Gameplay/Enemy/Scene1/";
            string[] ordinary =
            {
                "ForestBee", "ForestSpider", "ForestVenomSpider", "ForestGreenSlime",
                "ForestMushroom", "ForestMandrake", "ForestRedSlime", "ForestPurpleSlime"
            };
            float startingDamage = UpgradeBalanceCatalog.Calculate(UpgradeType.MeleeDamage, 0);
            float groupOneFullDamage = startingDamage + 6 * 2f;
            int checks = 0;
            foreach (string name in ordinary)
            {
                var enemy = GD.Load<PackedScene>(prefix + name + ".tscn").Instantiate<BaseEnemy>();
                AddChild(enemy);
                enemy.SetPhysicsProcess(false);
                AttackDamageRules.Hit(enemy, startingDamage * 1.5f, AttackKind.Pickaxe, null);
                Check(enemy.IsAlive, name + " died to a starting critical strike"); checks++;
                enemy.QueueFree();

                enemy = GD.Load<PackedScene>(prefix + name + ".tscn").Instantiate<BaseEnemy>();
                AddChild(enemy);
                enemy.SetPhysicsProcess(false);
                int hits = HitsToKill(enemy, groupOneFullDamage);
                int minimum = name == "ForestBee" ? 1 : 2;
                Check(hits >= minimum && hits <= 4, name + " needs " + hits + " full-Group-1 hits"); checks++;
            }
            foreach ((string name, int expectedHits) in new[] { ("ForestQueenBee", 6), ("ForestTreant", 7) })
            {
                var enemy = GD.Load<PackedScene>(prefix + name + ".tscn").Instantiate<BaseEnemy>();
                AddChild(enemy);
                enemy.SetPhysicsProcess(false);
                Check(enemy.Elite && HitsToKill(enemy, groupOneFullDamage) == expectedHits,
                    name + " elite health does not match its target hit count"); checks++;
            }
            GD.Print($"REGION1_ENEMY_BALANCE_TEST_PASSED ({checks} checks)");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError("REGION1_ENEMY_BALANCE_TEST_FAILED " + error);
            GetTree().Quit(1);
        }
    }

    private static int HitsToKill(BaseEnemy enemy, float damage)
    {
        int hits = 0;
        while (enemy.IsAlive && hits < 20)
        {
            AttackDamageRules.Hit(enemy, damage, AttackKind.Pickaxe, null);
            hits++;
        }
        return hits;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
