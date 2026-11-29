using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using MinerMouse.Enemies;
using MinerMouse.UI;
using MinerMouse.Upgrades;
using MinerMouse.World.Generation;

namespace MinerMouse.Tests;

public partial class RegionMonsterRefreshTest : Node2D
{
    public override void _Ready()
    {
        try
        {
            var levels = new Dictionary<UpgradeType, int>
            {
                [UpgradeType.SmallMonsterRefreshRate] = 2,
                [UpgradeType.Region1MonsterRefreshRate] = 10
            };
            UpgradeRuntimeStats stats = UpgradeRuntimeStats.Calculate(levels);
            Check(Mathf.IsEqualApprox(stats.SmallMonsterRefreshRateMultiplier, 1.1f) &&
                stats.Region1MonsterRefreshLevel == 10, "Upgrade values are not transmitted");

            var panel = GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<Control>();
            var regionNode = panel.GetNode<TechNodeController>("TreeViewport/Canvas/TechNodes/Group1/Region1MonsterRefreshRate");
            Check(regionNode.EffectiveMaxLevel == 10 && regionNode.ValuePerLevel == 1f &&
                regionNode.PrerequisiteTechNodes.Count == 1 &&
                regionNode.PrerequisiteTechNodes[0].ToString() == "../RareOreSpawnChance",
                "Scene-1 tech node cap or prerequisite is incorrect");
            panel.Free();
            for (int region = 1; region <= 6; region++)
            {
                Texture2D icon = GD.Load<Texture2D>($"res://Art/UI/图标/小怪刷新_区域{region}.png");
                Check(icon is not null && icon.GetWidth() == 256 && icon.GetHeight() == 256,
                    $"Region{region} monster-refresh icon is missing or the wrong size");
                var config = GD.Load<RandomSpawnConfig>($"res://Resources/World/Generation/Region{region}RandomSpawnConfig.tres");
                Check(config.RegionId == region, $"Region{region} spawn config lacks its identity");
            }

            var camera = new Camera2D { Position = new Vector2(1000, 1000) };
            AddChild(camera);
            camera.MakeCurrent();
            CheckRegion(1, stats, 10f, 5);
            CheckRegion(2, stats, 1.1f, 4);
            GD.Print("REGION_MONSTER_REFRESH_TEST_PASSED (region isolation, 5 initial enemies, 10x refresh)");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError("REGION_MONSTER_REFRESH_TEST_FAILED " + error);
            GetTree().Quit(1);
        }
    }

    private void CheckRegion(int regionId, UpgradeRuntimeStats stats, float expectedMultiplier, int expectedInitial)
    {
        var map = GD.Load<PackedScene>($"res://Scenes/Gameplay/Levels/Region{regionId}.tscn").Instantiate<Node2D>();
        var spawner = map.GetNode<GridRandomSpawner>("GridRandomSpawner");
        spawner.ApplyUpgradeStats(stats);
        AddChild(map);
        Check(spawner.Config!.RegionId == regionId, "Incorrect spawn-config region identity");
        Check(Mathf.Abs(spawner.EffectiveMonsterRefreshRateMultiplier - expectedMultiplier) < 0.001f,
            $"Region{regionId} effective monster refresh multiplier is wrong");
        spawner.SpawnInitialPopulation();
        int actual = spawner.GetNode("../Generated/Enemies").GetChildren().OfType<BaseEnemy>().Count();
        Check(actual == expectedInitial, $"Region{regionId} should start with {expectedInitial} enemies, got {actual}");
        map.QueueFree();
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
