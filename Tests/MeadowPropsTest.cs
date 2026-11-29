using Godot;
using System;
using System.Linq;
using MinerMouse.World;
using MinerMouse.World.Generation;
using MinerMouse.Combat;
using MinerMouse.Economy;
namespace MinerMouse.Tests;
public partial class MeadowPropsTest : Node2D
{
    public override async void _Ready()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            string[] names = { "WoodCrate", "WoodBarrel", "LargeStoneWall", "LargeGoldBoulder" };
            int[] health = { 30, 75, 300, 450 }, rewards = { 3, 4, 8, 18 };
            var config = GD.Load<RandomSpawnConfig>("res://Resources/World/Generation/Region1RandomSpawnConfig.tres");
            if (config.Pools[0].Entries.Any(e => e.Scene!.ResourcePath.Contains("RichGoldRock"))) throw new Exception("Retired rock in generator.");
            for (int i = 0; i < names.Length; i++)
            {
                var holder = new Node2D(); AddChild(holder);
                var prop = GD.Load<PackedScene>($"res://Scenes/Gameplay/Stone/Scene1/{names[i]}.tscn").Instantiate<FlowRock>();
                holder.AddChild(prop);
                if (prop.CurrentHealth != health[i]) throw new Exception("Wrong HP: " + names[i]);
                if (prop.GetNode<Sprite2D>("Sprite2D").Texture.GetWidth() < 70 || prop.GetNodeOrNull<Node2D>("GroundShadow") is null) throw new Exception("Art/shadow missing.");
                var entry = config.Pools[0].Entries.Single(e => e.Scene!.ResourcePath.EndsWith("/" + names[i] + ".tscn"));
                if (i >= 2 && entry.FootprintRadiusCells < 1) throw new Exception("Large prop footprint missing.");
                prop.TakeDamage(new DamageInfo(10000, Vector2.Zero, Vector2.Zero, null));
                if (holder.GetChildren().OfType<CoinPickup>().Sum(c => c.ValueOverride) != rewards[i]) throw new Exception("Wrong drops: " + names[i]);
                holder.QueueFree();
            }
            var wall = config.Pools[0].Entries.Single(e => e.DisplayName == "大块石墙");
            var gold = config.Pools[0].Entries.Single(e => e.DisplayName == "镶金巨石");
            if (!wall.IsRare || !gold.IsRare || wall.Weight <= gold.Weight) throw new Exception("Rarity order wrong.");
            GD.Print("MEADOW_PROPS_TEST_PASSED: HP, drops, art, shadows, footprints, retirement and rarity.");
            GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }
}

