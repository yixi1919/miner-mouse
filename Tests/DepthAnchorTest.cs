using Godot;
using System;
using MinerMouse.Rendering;
using MinerMouse.Economy;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class DepthAnchorTest : Node2D
{
    private int _checks;

    public override void _Ready()
    {
        try
        {
            string[] paths =
            {
                "res://Scenes/Gameplay/Player.tscn",
                "res://Scenes/Gameplay/Enemy/Simple/SimpleEnemy.tscn",
                "res://Scenes/Gameplay/Stone/FlowRock.tscn",
                "res://Scenes/Gameplay/Stone/Scene1/LargeStoneWall.tscn",
                "res://Scenes/Gameplay/Stone/Scene1/LargeGoldBoulder.tscn",
                "res://Scenes/Gameplay/Stone/Scene1/WoodCrate.tscn",
                "res://Scenes/Gameplay/Stone/Scene1/WoodBarrel.tscn",
                "res://Scenes/Gameplay/Grass/Scene1/GrassA.tscn",
                "res://Scenes/Gameplay/Grass/Scene1/GrassB.tscn",
                "res://Scenes/Gameplay/Grass/Scene1/GrassC.tscn",
                "res://Scenes/Gameplay/Pickups/CoinPickup.tscn",
                "res://Scenes/Gameplay/Pickups/GemPickup.tscn",
                "res://Scenes/Gameplay/Pickups/MagicParticlePickup.tscn",
                "res://Scenes/Gameplay/Pickups/EquipmentPickup.tscn",
                "res://Scenes/Gameplay/Weapons/GrenadeProjectile.tscn",
                "res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn",
            };

            foreach (string path in paths)
            {
                var node = GD.Load<PackedScene>(path).Instantiate<Node2D>();
                if (node is EquipmentPickup pickup) pickup.ItemType = UpgradeType.EnergyPotion;
                node.Position = new Vector2(500, 500);
                AddChild(node);
                var anchor = node.GetNode<Marker2D>("SortAnchor");
                var sorter = node.GetNode<WorldDepthSorter>("WorldDepthSorter");
                Check(sorter.SortOriginPath.ToString() == "../SortAnchor", path + " must sort from its marker");
                sorter.RefreshDepth();
                Check(node.ZIndex == Mathf.RoundToInt(anchor.GlobalPosition.Y), path + " initial depth differs from marker");
                anchor.Position += new Vector2(0, 47);
                sorter.RefreshDepth();
                Check(node.ZIndex == Mathf.RoundToInt(anchor.GlobalPosition.Y), path + " marker movement did not change depth");
                node.QueueFree();
            }
            GD.Print($"DEPTH_ANCHOR_TEST_PASS checks={_checks}");
            GetTree().Quit();
        }
        catch (Exception e)
        {
            GD.PushError("DEPTH_ANCHOR_TEST_FAIL " + e);
            GetTree().Quit(1);
        }
    }

    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++;
    }
}
