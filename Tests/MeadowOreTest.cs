using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Economy;
using MinerMouse.Upgrades;
using MinerMouse.World;
using MinerMouse.World.Generation;

namespace MinerMouse.Tests;

public partial class MeadowOreTest : Node2D
{
    private int _checks;
    private void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        _checks++;
    }
    private async Task Frames(int count = 3)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        int result = 0;
        try
        {
            var save = GetNode<SaveManager>("/root/SaveManager");
            save.SavePath = "user://meadow-ore-test.json";
            save.ResetInMemory();
            string[] names = { "CommonRockA", "CommonRockB", "CommonRockC", "MeadowRock" };
            int[] rewards = { 2, 2, 2, 6 };
            for (int index = 0; index < names.Length; index++)
            {
                var container = new Node2D();
                AddChild(container);
                var rock = GD.Load<PackedScene>($"res://Scenes/Gameplay/Stone/Scene1/{names[index]}.tscn").Instantiate<FlowRock>();
                container.AddChild(rock);
                Check(rock.CurrentHealth == 75, "Ore health changed unexpectedly.");
                Check(((RectangleShape2D)rock.GetNode<CollisionShape2D>("CollisionShape2D").Shape).Size == new Vector2(64, 64), "Ore collision changed.");
                Check(rock.GetNode<Sprite2D>("Sprite2D").Texture.GetSize() == new Vector2(83, 89), "Ore texture footprint changed.");
                rock.TakeDamage(new DamageInfo(1000, Vector2.Zero, Vector2.Zero, null));
                var coins = container.GetChildren().OfType<CoinPickup>().ToArray();
                Check(coins.Length == rewards[index] && coins.Sum(c => c.ValueOverride) == rewards[index], "Breaking ore produced wrong reward: " + names[index]);
                container.QueueFree();
                await Frames();
            }
            var config = GD.Load<RandomSpawnConfig>("res://Resources/World/Generation/Region1RandomSpawnConfig.tres");
            var pool = config.Pools[0];
            Check(pool.Entries.Count == 8 && pool.Entries.Count(e => e.IsRare) == 3, "Resource pool must include four new props and exclude the retired gold rock.");
            Check(Mathf.IsEqualApprox(pool.BaseRareSpawnChance + UpgradeBalanceCatalog.Calculate(UpgradeType.RareOreSpawnChance, 0), 0.1f), "Default combined rare probability should be 10%.");
            Check(pool.InitialCount == 81 && pool.MaximumAlive == 135 && pool.SpawnRatePerMinute == 12,
                "Ore opening population or refill rate is incorrect.");
            int sampleNumber = 0;
            foreach (var sample in new[] { (Base: 0f, Bonus: 0f, Category: 0), (Base: 1f, Bonus: 0f, Category: 1), (Base: 0f, Bonus: 1f, Category: 1), (Base: 0.08f, Bonus: 0.02f, Category: 2) })
            {
                var map = GD.Load<PackedScene>("res://Scenes/Gameplay/Levels/Region1.tscn").Instantiate<Node2D>();
                var spawner = map.GetNode<GridRandomSpawner>("GridRandomSpawner");
                var sampleConfig = (RandomSpawnConfig)config.Duplicate(true);
                sampleConfig.RandomSeed = 12345;
                sampleConfig.Pools[0].BaseRareSpawnChance = sample.Base;
                sampleConfig.Pools[0].InitialCount = sample.Category == 2 ? 500 : 100;
                sampleConfig.Pools[0].MaximumAlive = 500;
                sampleConfig.Pools[1].InitialCount = 0;
                sampleConfig.Pools[2].InitialCount = 0;
                foreach (var entry in sampleConfig.Pools[0].Entries) { entry.ClearanceCells = 0; entry.FootprintRadiusCells = 0; }
                spawner.Config = sampleConfig;
                spawner.ApplyUpgradeStats(new UpgradeRuntimeStats { RareOreSpawnChance = sample.Bonus });
                AddChild(map);
                // Exercise real position selection, weighted selection and scene instantiation.
                spawner._PhysicsProcess(0);
                var spawned = map.GetNode("Generated/Resources").GetChildren().OfType<FlowRock>().ToArray();
                Check(spawned.Length == sampleConfig.Pools[0].InitialCount, "Population sample did not fill.");
                int ordinary = spawned.Count(r => r.SceneFilePath.Contains("CommonRock") || r.SceneFilePath.Contains("Wood"));
                int rare = spawned.Count(r => r.SceneFilePath.EndsWith("/MeadowRock.tscn"));
                int rich = spawned.Count(r => r.SceneFilePath.EndsWith("/LargeGoldBoulder.tscn"));
                if (sample.Category == 0) Check(ordinary == spawned.Length, "Zero base/bonus probability must not spawn rare ore.");
                else if (sample.Category == 1) Check(ordinary == 0 && rare > rich && rich > 0, "Base chance or upgrade bonus failed to spawn weighted rare ores.");
                else Check(ordinary > rare && rare > rich && rich > 0, "Normal/rare/super-rare frequency order is incorrect.");
                GD.Print($"ORE_SAMPLE_{sampleNumber++}: normal={ordinary}, rare={rare}, super={rich}");
                map.QueueFree();
                await Frames();
            }
            var manager = GetNode<GameManager>("/root/GameManager");
            manager.SelectLevel("res://Scenes/Gameplay/Levels/Region1.tscn");
            manager.SetState(GameState.Playing);
            var game = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
            AddChild(game);
            await Frames();
            var hud = game.GetNode<Control>("UI/HUD");
            var activeSpawner = GetTree().GetFirstNodeInGroup("random_spawner") as GridRandomSpawner;
            var resources = activeSpawner!.GetNode("../Generated/Resources").GetChildren();
            Check(resources.OfType<FlowRock>().Count() == 81, "Actual Region1 initial ore population must fill to 81.");
            Check(resources.OfType<GrassClump>().Count() == 96, "Actual Region1 grass population must fill to 96.");
            Check(activeSpawner.GetNode("../Generated/Enemies").GetChildren().OfType<MinerMouse.Enemies.BaseEnemy>().Count() == 2,
                "Actual Region1 initial enemy population must be two.");
            Check(!hud.GetNode<Control>("MarginContainer").IsVisibleInTree(), "Top debug text remains visible.");
            Check(!hud.GetChildren().OfType<Label>().Any(), "Top-left skill debug label remains.");
            Check(hud.GetNode<Control>("LeftStatus").Visible && hud.GetNode<Control>("RightSlots").Visible, "Actual HUD panels must remain visible.");
            game.QueueFree();
            await Frames();
            GD.Print($"MEADOW_ORE_TEST_PASSED ({_checks} checks)");
        }
        catch (Exception exception)
        {
            result = 1;
            GD.PushError("MEADOW_ORE_TEST_FAILED: " + exception);
        }
        GetTree().Paused = false;
        foreach (Node child in GetChildren()) child.QueueFree();
        await Frames();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GetTree().Quit(result);
    }
}
