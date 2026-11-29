using Godot;
using System.Threading.Tasks;
using System.Linq;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.World;
using MinerMouse.Weapons;
using MinerMouse.Economy;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

// Render-only showcase; all setup and removals belong to this temporary run.
public partial class WorldEffectsPreview : Node
{
    private async Task Wait(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    private async Task Capture(string name)
    {
        GetTree().Paused = true;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"res://Docs/{name}.png");
        GetTree().Paused = false;
    }
    public override async void _Ready()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var save = GetNode<SaveManager>("/root/SaveManager");
        save.SavePath = "user://world-effects-preview.json"; save.ResetInMemory();
        bool unlockedHud = OS.GetCmdlineUserArgs().Contains("--hud-unlocked");
        bool combatPolish = OS.GetCmdlineUserArgs().Contains("--combat-polish");
        if (unlockedHud)
        {
            save.Data.TechNodeLevels["ArrowCapacity"] = 1;
            save.Data.TechNodeLevels["GrenadeCapacity"] = 1;
            save.Data.TechNodeLevels["SkillPoison"] = 1;
            save.Data.EquippedTechNodes["active_skill"] = "SkillPoison";
            save.Data.BossUnlockedTechGroup = 6;
        }
        var manager = GetNode<GameManager>("/root/GameManager");
        manager.SelectLevel("res://Scenes/Gameplay/Levels/Region1.tscn"); manager.SetState(GameState.Playing);
        var game = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
        GetTree().Root.AddChild(game); GetTree().CurrentScene = game;
        if (OS.GetCmdlineUserArgs().Contains("--opening"))
        {
            await Wait(0.18f); await Capture("RoundOpeningEarly");
            await Wait(0.26f); await Capture("RoundOpeningMiddle");
            await Wait(0.75f); await Capture("RoundOpeningComplete");
            var showcasePlayer = (PlayerController)GetTree().GetFirstNodeInGroup("player");
            showcasePlayer.SetPhysicsProcess(false); showcasePlayer.Combat.SetPhysicsProcess(false);
            foreach (string woodName in new[] { "WoodCrate", "WoodBarrel" })
            {
                var wood = GD.Load<PackedScene>($"res://Scenes/Gameplay/Stone/Scene1/{woodName}.tscn").Instantiate<FlowRock>();
                game.AddChild(wood);
                wood.GlobalPosition = showcasePlayer.GlobalPosition + new Vector2(woodName == "WoodCrate" ? -130 : 130, 90);
                wood.TakeDamage(new DamageInfo(10000, wood.GlobalPosition, Vector2.Up, showcasePlayer));
            }
            var foliage = GD.Load<PackedScene>("res://Scenes/Gameplay/Grass/Scene1/GrassA.tscn").Instantiate<GrassClump>();
            game.AddChild(foliage); foliage.GlobalPosition = showcasePlayer.GlobalPosition + new Vector2(0, 170);
            foliage.TakeDamage(new DamageInfo(10000, foliage.GlobalPosition, Vector2.Up, showcasePlayer));
            await Wait(0.14f); await Capture("WoodLeafFragmentsV9");
            GetTree().Quit(); return;
        }
        await Wait(0.3f);
        var player = (PlayerController)GetTree().GetFirstNodeInGroup("player");
        player.SetPhysicsProcess(false);
        if (OS.GetCmdlineUserArgs().Contains("--bomb-pickups"))
        {
            player.Combat.SetPhysicsProcess(false);
            await Wait(0.85f);
            UpgradeType[] items = { UpgradeType.EnergyPotion, UpgradeType.HealthPack, UpgradeType.Shield,
                UpgradeType.AttackSpeedBuff, UpgradeType.Stimulant, UpgradeType.LifeSteal,
                UpgradeType.SpinningFire, UpgradeType.MixedPickup, UpgradeType.InvincibleDashUnlock,
                UpgradeType.ArrowTower };
            for (int i = 0; i < items.Length; i++)
            {
                var pickup = new EquipmentPickup { ItemType = items[i] };
                game.AddChild(pickup);
                pickup.GlobalPosition = player.GlobalPosition + new Vector2(-300 + (i % 5) * 150, 90 + (i / 5) * 120);
            }
            var gemPreview = GD.Load<PackedScene>("res://Scenes/Gameplay/Pickups/GemPickup.tscn").Instantiate<CoinPickup>();
            game.AddChild(gemPreview); gemPreview.GlobalPosition = player.GlobalPosition + new Vector2(-150, -150);
            gemPreview.SetPhysicsProcess(false);
            var magicPreview = GD.Load<PackedScene>("res://Scenes/Gameplay/Pickups/MagicParticlePickup.tscn").Instantiate<MagicParticlePickup>();
            game.AddChild(magicPreview); magicPreview.GlobalPosition = player.GlobalPosition + new Vector2(0, -170);
            magicPreview.SetPhysicsProcess(false);
            var sampleBomb = GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/GrenadeProjectile.tscn").Instantiate<GrenadeProjectile>();
            game.AddChild(sampleBomb);
            sampleBomb.GlobalPosition = player.GlobalPosition + new Vector2(250, -115);
            sampleBomb.SetPhysicsProcess(false);
            sampleBomb.Initialize(player, sampleBomb.GlobalPosition);
            await Wait(0.12f); await Capture("BombPickupsFallingV14");
            await Wait(0.58f); await Capture("BombPickupsFirstBounceV14");
            await Wait(0.50f); await Capture("BombPickupsSecondBounceV14");
            await Wait(0.45f); await Capture("BombPickupsSettledV14");
            sampleBomb._PhysicsProcess(3.8);
            await Capture("BombFuseLateV14");
            sampleBomb._PhysicsProcess(0.21);
            await Wait(0.12f); await Capture("BombExplosionLargeV14");
            GetTree().Quit(); return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--ammo-bomb"))
        {
            player.Combat.SetPhysicsProcess(false); await Wait(0.85f);
            player.ApplyUpgradeStats(new MinerMouse.Upgrades.UpgradeRuntimeStats { MaximumHealth = 100, MaximumStamina = 30,
                MoveSpeed = 156, ArrowCapacity = 2, GrenadeCapacity = 2, ArrowReplenishmentPerSecond = 0.2f, GrenadeReplenishmentPerSecond = 0.05f });
            while (player.TryConsumeArrow()) { } while (player.TryConsumeGrenade()) { }
            player._PhysicsProcess(2);
            player.Combat.TryUseSkill(); player.Combat._PhysicsProcess(0.25);
            var shownBomb = GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/GrenadeProjectile.tscn").Instantiate<GrenadeProjectile>();
            game.AddChild(shownBomb); shownBomb.GlobalPosition = player.GlobalPosition + new Vector2(120, 80);
            shownBomb.Initialize(player, shownBomb.GlobalPosition); shownBomb.SetPhysicsProcess(false);
            game.GetNode<MinerMouse.UI.HudController>("UI/HUD").RefreshInteractionSlots();
            await Capture("AmmoBombHudV12");
            shownBomb._PhysicsProcess(4.01);
            await Wait(0.16f); await Capture("BombExplosionV12");
            GetTree().Quit(); return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--combat-feedback"))
        {
            player.Combat.SetPhysicsProcess(false);
            await Wait(0.85f);
            var wall = GD.Load<PackedScene>("res://Scenes/Gameplay/Stone/Scene1/LargeStoneWall.tscn").Instantiate<FlowRock>();
            game.AddChild(wall); wall.GlobalPosition = player.GlobalPosition + new Vector2(-180, 100);
            var gold = GD.Load<PackedScene>("res://Scenes/Gameplay/Stone/Scene1/LargeGoldBoulder.tscn").Instantiate<FlowRock>();
            game.AddChild(gold); gold.GlobalPosition = player.GlobalPosition + new Vector2(180, 100);
            AttackDamageRules.Hit(wall, 20, AttackKind.Pickaxe, player);
            AttackDamageRules.Hit(gold, 45, AttackKind.Pickaxe, player, true);
            player.TakeDamage(new DamageInfo(10, player.GlobalPosition, Vector2.Zero, null));
            await Wait(0.07f); await Capture("CombatDamageFeedbackV10");
            var wood = GD.Load<PackedScene>("res://Scenes/Gameplay/Stone/Scene1/WoodCrate.tscn").Instantiate<FlowRock>();
            game.AddChild(wood); wood.GlobalPosition = player.GlobalPosition + new Vector2(0, 180);
            wood.TakeDamage(new DamageInfo(1000, wood.GlobalPosition, Vector2.Up, player));
            await Wait(0.16f); await Capture("WoodFragmentsLargeV10");
            var techPanel = game.GetNode<MinerMouse.UI.TechTreePanelController>("UI/TechTreePanel");
            techPanel.OpenPanel();
            var hoveredCell = techPanel.TechNodes.First(n => n.IsVisibleInTree());
            hoveredCell.EmitSignal(Control.SignalName.MouseEntered);
            await Wait(0.18f); await Capture("TechHoverV10");
            hoveredCell._GuiInput(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left });
            await Wait(0.1f); await Capture("TechClickV10");
            GetTree().Quit(); return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--meadow-props"))
        {
            player.Combat.SetPhysicsProcess(false);
            string[] propNames = { "WoodCrate", "WoodBarrel", "LargeStoneWall", "LargeGoldBoulder" };
            for (int i = 0; i < propNames.Length; i++)
            {
                var prop = GD.Load<PackedScene>($"res://Scenes/Gameplay/Stone/Scene1/{propNames[i]}.tscn").Instantiate<FlowRock>();
                game.AddChild(prop); prop.GlobalPosition = player.GlobalPosition + new Vector2(-300 + i * 200, 140);
                prop.GetNode<MinerMouse.Rendering.WorldDepthSorter>("WorldDepthSorter").RefreshDepth();
            }
            await Wait(0.05f); await Capture("MeadowNewProps"); GetTree().Quit(); return;
        }
        if (unlockedHud)
        {
            while (player.TryConsumeArrow()) { }
            while (player.TryConsumeGrenade()) { }
            game.GetNode<MinerMouse.UI.HudController>("UI/HUD").RefreshInteractionSlots();
            await Capture("HudInteractionUnlocked");
        }
        if (combatPolish)
        {
            player.Combat.SetPhysicsProcess(false);
            player.AddArrowAmmo(player.MaxArrowAmmo);
            var bow = player.GetNode<BowController>("CombatMount/Bow");
            bow.BeginCharge(); bow.TickCharge(0.25f, false); await Capture("CombatChargeRedV6");
            bow.TickCharge(0.4f, false); await Capture("CombatChargeYellowV6"); bow.CancelCharge();
            for (int i = 0; i < 2; i++)
            {
                var arrowArt = GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn").Instantiate<ArrowProjectile>();
                game.AddChild(arrowArt); arrowArt.GlobalPosition = player.GlobalPosition + new Vector2(115 + i * 55, 30 + i * 20);
                arrowArt.Initialize(player, new Vector2(1, i * -0.3f)); arrowArt.SetPhysicsProcess(false);
                arrowArt.GetNode<MinerMouse.Rendering.WorldDepthSorter>("WorldDepthSorter").RefreshDepth();
            }
        }
        foreach (Node enemy in GetTree().GetNodesInGroup("enemy")) enemy.SetPhysicsProcess(false);
        foreach (Node resource in game.GetNode("World/SelectedLevel/Generated/Resources").GetChildren())
            if (resource is Node2D item && item.GlobalPosition.DistanceTo(player.GlobalPosition) < 420) item.QueueFree();
        await Wait(0.05f);
        T Spawn<T>(string path, Vector2 offset) where T : Node2D
        {
            var item = GD.Load<PackedScene>(path).Instantiate<T>();
            game.AddChild(item); item.GlobalPosition = player.GlobalPosition + offset;
            item.GetNodeOrNull<MinerMouse.Rendering.WorldDepthSorter>("WorldDepthSorter")?.RefreshDepth();
            return item;
        }
        var rock = Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/CommonRockA.tscn", new Vector2(-180, 130));
        var grass = Spawn<GrassClump>("res://Scenes/Gameplay/Grass/Scene1/GrassB.tscn", new Vector2(180, 130));
        var bee = Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestBee.tscn", new Vector2(0, 150));
        bee.SetPhysicsProcess(false);
        string[] names = { "ForestMushroom", "ForestMandrake", "ForestPurpleSlime" };
        Vector2[] offsets = { new(-280,-100), new(280,-100), new(0,-235) };
        for (int i = 0; i < names.Length; i++)
        {
            var enemy = Spawn<SimpleEnemy>($"res://Scenes/Gameplay/Enemy/Scene1/{names[i]}.tscn", offsets[i]);
            enemy.SetPhysicsProcess(false);
            if (combatPolish) enemy.TakeDamage(new DamageInfo(enemy.MaxHealth * 0.6f, enemy.GlobalPosition, Vector2.Zero, null));
            var direction = player.GlobalPosition - enemy.GlobalPosition;
            enemy.AttackProfiles[0].TryAttack(enemy, player, direction.Length(), direction.Normalized());
        }
        await Wait(0.20f); await Capture("WorldEffectsWindup");
        await Wait(0.36f); await Capture("WorldEffectsProjectiles");
        if (combatPolish) await Capture("CombatPolishV6");
        var greenShot = game.GetChildren().OfType<EnemyProjectile>().FirstOrDefault(p => p.FlashGreenYellow);
        if (greenShot?.GetNode<Sprite2D>("Sprite").Material is ShaderMaterial flashing)
        {
            greenShot.SetProcess(false);
            flashing.SetShaderParameter("yellow", 0f); await Capture("WorldEffectsGreenFlash");
            flashing.SetShaderParameter("yellow", 1f); await Capture("WorldEffectsYellowFlash");
            greenShot.SetProcess(true);
        }
        if (combatPolish)
        {
            var arrow = GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn").Instantiate<ArrowProjectile>();
            game.AddChild(arrow); arrow.GlobalPosition = rock.GlobalPosition + new Vector2(-100, 0);
            arrow.Initialize(player, Vector2.Right, 0, 10, 10000); arrow.SetPhysicsProcess(false); arrow._PhysicsProcess(0.016);
            await Wait(0.04f); await Capture("ArrowImpactV6");
            var orb = GD.Load<PackedScene>("res://Scenes/Gameplay/Enemy/Scene1/ForestPurpleOrbProjectile.tscn").Instantiate<EnemyProjectile>();
            game.AddChild(orb); orb.Initialize(rock.GlobalPosition + new Vector2(100, 0), Vector2.Left, 10000, 1, 2, bee);
            orb.SetPhysicsProcess(false); orb._PhysicsProcess(0.016);
            await Wait(0.1f); await Capture("OrbImpactV6");
        }
        AttackDamageRules.Hit(rock, 10000, AttackKind.Pickaxe, player);
        AttackDamageRules.Hit(grass, 10000, AttackKind.Pickaxe, player);
        await Wait(0.22f); await Capture("WorldEffectsDebris");
        game.QueueFree(); await Wait(0.05f); GetTree().Quit();
    }
}

