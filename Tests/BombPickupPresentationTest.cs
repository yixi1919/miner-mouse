using System;
using Godot;
using MinerMouse.Economy;
using MinerMouse.Player;
using MinerMouse.Rendering;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;

namespace MinerMouse.Tests;

public partial class BombPickupPresentationTest : Node2D
{
    private int _checks;
    private void Check(bool okay, string message)
    {
        if (!okay) throw new Exception(message);
        _checks++;
    }

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            var player = GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>();
            player.Position = new Vector2(500, 500);
            AddChild(player);
            player.SetPhysicsProcess(false);
            var camera = new PlayerCameraController { Position = new Vector2(800, 500), BoundsShapePath = new NodePath("") };
            AddChild(camera);
            Check(!camera.IsShaking, "Camera begins still.");

            var bomb = GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/GrenadeProjectile.tscn").Instantiate<GrenadeProjectile>();
            AddChild(bomb);
            bomb.Position = camera.Position;
            bomb.SetPhysicsProcess(false);
            bomb.Initialize(player, bomb.GlobalPosition);
            var bombVisual = bomb.GetNode<Sprite2D>("GrenadeVisual");
            var bombShadow = bomb.GetNode<Sprite2D>("GroundShadow");
            var explosion = bomb.GetNode<AnimatedSprite2D>("ExplosionVisual");
            Check(Mathf.IsEqualApprox(bomb.Config!.FuseDelay, 4f), "Bomb fuse is four seconds.");
            Check(bombShadow.Texture == bombVisual.Texture && Mathf.IsEqualApprox(bombShadow.Modulate.A, WorldVisualPresentation.ShadowOpacity), "Bomb has a matching semi-transparent shadow.");
            Check(Mathf.IsEqualApprox(bombVisual.Scale.X / 0.6f, Mathf.Sqrt(2)), "Bomb area is doubled.");
            float previousExplosionScale = Mathf.Max(140f, bomb.Config.ExplosionRadius * 2f) / 340f * Mathf.Sqrt(2f);
            Check(Mathf.IsEqualApprox(explosion.Scale.X, previousExplosionScale * 2f * 0.65f),
                "Initial explosion radius and visual must be 65 percent of the former size.");
            Check(Mathf.IsEqualApprox(bomb.ExplosionRadius, explosion.Scale.X * 170f), "Explosion damage radius matches the enlarged visual.");
            float baseBlastRadius = bomb.ExplosionRadius;
            bomb.Initialize(player, bomb.GlobalPosition, 8f);
            Check(Mathf.IsEqualApprox(bomb.ExplosionRadius, baseBlastRadius + 16f),
                "Grenade range upgrades must add half of the former radius bonus.");
            float firstInterval = bomb.FlashInterval;
            bomb._PhysicsProcess(0.66);
            Check((float)((ShaderMaterial)bombVisual.Material).GetShaderParameter("flash") == 1f, "Fuse visibly flashes white.");
            bomb._PhysicsProcess(2.8);
            Check(!explosion.Visible && bomb.FlashInterval < firstInterval * 0.5f, "Fuse is still ticking and flash interval accelerates.");
            bomb._PhysicsProcess(0.53);
            Check(!explosion.Visible, "Bomb does not explode early.");
            bomb._PhysicsProcess(0.02);
            Check(explosion.Visible && !bombVisual.Visible && !bombShadow.Visible, "Bomb explodes at four seconds and hides its shadow.");
            Check(camera.IsShaking && camera.CurrentShakeStrength <= 3.01f, "Explosion triggers mild camera shake.");
            var thrown = GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/GrenadeProjectile.tscn").Instantiate<GrenadeProjectile>();
            AddChild(thrown);
            thrown.Position = new Vector2(1200, 500);
            thrown.SetPhysicsProcess(false);
            thrown.Initialize(player, thrown.Position + Vector2.Right * 400, throwMode: true);
            thrown._PhysicsProcess(3.99);
            Check(!thrown.GetNode<AnimatedSprite2D>("ExplosionVisual").Visible, "Thrown bomb also respects the four-second fuse.");
            thrown._PhysicsProcess(0.02);
            Check(thrown.GetNode<AnimatedSprite2D>("ExplosionVisual").Visible, "Thrown bomb explodes when its fuse ends.");

            UpgradeType[] types = { UpgradeType.EnergyPotion, UpgradeType.HealthPack, UpgradeType.Shield,
                UpgradeType.AttackSpeedBuff, UpgradeType.Stimulant, UpgradeType.LifeSteal,
                UpgradeType.SpinningFire, UpgradeType.MixedPickup, UpgradeType.InvincibleDashUnlock,
                UpgradeType.ArrowTower };
            foreach (UpgradeType type in types)
            {
                Texture2D? texture = EquipmentPickupArt.Get(type);
                Check(texture is not null && texture.GetWidth() == 128 && texture.GetHeight() == 128, "Missing item art: " + type);
                var pickup = new EquipmentPickup { ItemType = type, Position = new Vector2(900 + (int)type * 70, 700) };
                AddChild(pickup);
                var visual = pickup.GetNode<Sprite2D>("ItemVisual");
                var shadow = pickup.GetNode<Sprite2D>("GroundShadow");
                Vector2 fixedShadow = shadow.Position;
                Check(!pickup.HasLanded && !pickup.TryCollect(player) && visual.Position.Y < -100, "Pickup starts high and cannot be collected: " + type);
                float screenTop = (GetViewport().GetCanvasTransform().AffineInverse() * Vector2.Zero).Y;
                Check(visual.GlobalPosition.Y + 41f < screenTop,
                    "Airborne pickup must begin entirely above the visible screen: " + type);
                pickup.SetProcess(false);
                pickup._Process(0.63);
                Check(pickup.HasLanded && shadow.Position == fixedShadow, "Pickup becomes collectible at first contact with a fixed shadow: " + type);
                pickup._Process(0.2);
                Check(visual.Position.Y < 0 && shadow.Position == fixedShadow, "Pickup bounces while shadow remains still: " + type);
                float firstBounceHeight = -visual.Position.Y;
                pickup._Process(0.41);
                Check(visual.Position.Y < 0 && -visual.Position.Y < firstBounceHeight * 0.5f,
                    "Pickup makes a smaller second bounce: " + type);
                pickup._Process(2);
                Check(Mathf.IsEqualApprox(visual.Scale.X * texture!.GetWidth(), 81f),
                    "Settled pickup art must be 1.5 times the previous 54-pixel size: " + type);
                pickup.QueueFree();
            }
            var collectable = new EquipmentPickup { ItemType = UpgradeType.EnergyPotion, Position = new Vector2(1500, 900) };
            AddChild(collectable);
            collectable.SetProcess(false);
            collectable._Process(0.63);
            Check(collectable.TryCollect(player) && !collectable.TryCollect(player), "Pickup works exactly once after landing.");
            var underPlayer = new EquipmentPickup { ItemType = UpgradeType.HealthPack, Position = player.Position };
            AddChild(underPlayer);
            underPlayer.SetProcess(false);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            Check(!underPlayer.IsQueuedForDeletion() && !underPlayer.HasLanded, "Player cannot pick up an item while it is airborne over them.");
            underPlayer._Process(0.63);
            Check(underPlayer.IsQueuedForDeletion(), "Item is collected at first contact even when player already overlaps its landing spot.");
            GD.Print($"BOMB_PICKUP_PRESENTATION_TEST_PASSED ({_checks} checks)");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
