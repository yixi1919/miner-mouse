using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Economy;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.Rendering;
using MinerMouse.Weapons;
using MinerMouse.World;
using MinerMouse.World.Generation;

namespace MinerMouse.Tests;

public partial class MeadowCombatFeedbackTest : Node2D
{
    private int _checks;
    private void Check(bool value, string message) { if (!value) throw new Exception(message); _checks++; }
    private async Task Frames(int count = 3)
    { for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    private T Spawn<T>(string path, Vector2 at) where T : Node2D
    { var item = GD.Load<PackedScene>(path).Instantiate<T>(); item.Position = at; AddChild(item); return item; }
    public override async void _Ready()
    {
        try
        {
            GetNode<GameManager>("/root/GameManager").ResetRun();
            var player = Spawn<PlayerController>("res://Scenes/Gameplay/Player.tscn", new Vector2(-1000, 0));
            player.SetPhysicsProcess(false);
            var rock = Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/CommonRockA.tscn", new Vector2(400, 0));
            var behind = Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestGreenSlime.tscn", new Vector2(700, 0));
            behind.SetPhysicsProcess(false);
            await Frames();
            float health = behind.CurrentHealth;
            Vector2 arrowHitRestScale = rock.GetNode<Sprite2D>("Sprite2D").Scale;
            var arrow = Spawn<ArrowProjectile>("res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn", new Vector2(200, 0));
            arrow.SetPhysicsProcess(false);
            arrow.Initialize(player, Vector2.Right, 10000, 40, 10000);
            arrow._PhysicsProcess(0.1);
            Check(Mathf.IsEqualApprox(rock.CurrentHealth, 71), "Arrow rock damage must be 40 x 0.1.");
            Check(arrow.IsQueuedForDeletion(), "Rock must absorb an arrow with huge pierce count.");
            Check(behind.CurrentHealth == health, "Arrow damaged the enemy behind a rock.");
            Check(!GetChildren().OfType<FragmentBurst>().Any(), "Nonlethal arrow hit emitted rock chips.");
            await ToSignal(GetTree().CreateTimer(0.06), SceneTreeTimer.SignalName.Timeout);
            Check(rock.GetNode<Sprite2D>("Sprite2D").Scale == arrowHitRestScale, "Arrow hit must not squash the rock.");
            await ToSignal(GetTree().CreateTimer(0.25), SceneTreeTimer.SignalName.Timeout);
            Vector2 restScale = rock.GetNode<Sprite2D>("Sprite2D").Scale;
            AttackDamageRules.Hit(rock, 1, AttackKind.Pickaxe, player);
            Check(GetChildren().OfType<FragmentBurst>().Any(b => !b.Radial && b.ParticleCount == 9 && b.TextureVariantCount == 0), "Mining must use the previous small untextured chips.");
            await Frames();
            Check(rock.GetNode<Sprite2D>("Sprite2D").Scale != restScale, "Rock has no hit squash.");
            AttackDamageRules.Hit(rock, 1000, AttackKind.Pickaxe, player);
            Check(GetChildren().OfType<FragmentBurst>().Any(b => b.Radial && b.ParticleCount == 28), "Rock radial breakup missing.");
            await Frames();
            behind.QueueFree();
            foreach (var drop in GetChildren().OfType<CoinPickup>()) drop.QueueFree();
            await Frames();

            var obstacle = Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/CommonRockB.tscn", new Vector2(400, 400));
            var bee = Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestBee.tscn", new Vector2(320, 400));
            bee.SetPhysicsProcess(false);
            await Frames();
            Check(bee.IsFlying && bee.MovementMode == EnemyMovementMode.Direct && bee.MovementProfile is FlyingMovementProfile,
                "Bee still uses ground movement.");
            Check(bee.CollisionLayer == 2 && bee.CollisionMask == 2, "Flight collision layer incorrect.");
            Check(!bee.TestMove(bee.GlobalTransform, new Vector2(160, 0)), "Flying bee collides with a rock.");
            var otherBee = Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestQueenBee.tscn", new Vector2(440, 400));
            otherBee.SetPhysicsProcess(false);
            await Frames();
            Check(bee.TestMove(bee.GlobalTransform, new Vector2(160, 0)), "Flying enemies do not collide with one another.");
            Check(bee.GetNode<Sprite2D>("VisualRoot/Sprite").Hframes == 2 && otherBee.GetNode<Sprite2D>("VisualRoot/Sprite").Vframes == 2,
                "Four-frame flight art not connected.");
            var sprite = bee.GetNode<Sprite2D>("VisualRoot/Sprite");
            var feedback = bee.GetNode<ActorFeedback>("ActorFeedback");
            int frame = sprite.Frame; feedback._Process(0.08);
            Check(sprite.Frame != frame, "Flight animation does not advance.");
            Check(bee.GetNode<Node2D>("GroundShadow").GetChild(0) is Polygon2D, "Flying enemies need a hovering oval shadow.");
            otherBee.Position = new Vector2(1000, 400);
            await Frames();
            float flyingHealth = otherBee.CurrentHealth;
            var airArrow = Spawn<ArrowProjectile>("res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn", new Vector2(900, 400));
            airArrow.SetPhysicsProcess(false);
            airArrow.Initialize(player, Vector2.Right, 0, 10, 10000);
            airArrow._PhysicsProcess(0.02);
            Check(otherBee.CurrentHealth < flyingHealth, "Arrows cannot hit the new flying collision layer.");
            airArrow.QueueFree();
            float beforeX = bee.Position.X;
            AttackDamageRules.Hit(bee, 1, AttackKind.Pickaxe, player);
            Check(feedback.IsFlashing && bee.KnockbackVelocity.X > 0, "Enemy flash or player knockback missing.");
            bee.ProcessKnockback(1f / 60);
            Check(bee.Position.X > beforeX, "Knockback does not move the body away from the player.");
            bee.GetNode<CoinDropper>("CoinDropper").MinimumCount = 0;
            bee.GetNode<CoinDropper>("CoinDropper").MaximumCount = 0;
            AttackDamageRules.Hit(bee, 1000, AttackKind.Pickaxe, player);
            Check(!bee.IsAlive && bee.Visible && bee.CollisionLayer == 0 && !bee.IsQueuedForDeletion(), "Death must disable combat and keep the body visible for fading.");
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
            Check(IsInstanceValid(bee) && bee.Modulate.A > 0 && bee.Modulate.A < 1, "Death opacity does not fade progressively.");
            await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
            Check(!IsInstanceValid(bee), "Death effect did not release the enemy.");
            int directionalBefore = GetChildren().OfType<FragmentBurst>().Count(b => !b.Radial);
            AttackDamageRules.Hit(obstacle, 10000, AttackKind.Arrow, player);
            Check(GetChildren().OfType<FragmentBurst>().Count(b => !b.Radial) == directionalBefore,
                "Lethal arrow hit must not emit mining chips.");
            Check(GetChildren().OfType<FragmentBurst>().Any(b => b.Radial && b.ParticleCount == 28),
                "An arrow-destroyed rock still needs its radial destruction burst.");

            foreach (string key in new[] { "A", "B", "C" })
            {
                int before = GetChildren().OfType<CoinPickup>().Count();
                var grass = Spawn<GrassClump>($"res://Scenes/Gameplay/Grass/Scene1/Grass{key}.tscn", new Vector2(1000, 1000));
                Check(grass.CollisionLayer == 4 && grass.CollisionMask == 0, "Grass blocks ground actors.");
                var grassSprite = grass.GetNode<Sprite2D>("Sprite2D");
                Transform2D idleTransform = grassSprite.Transform;
                await ToSignal(GetTree().CreateTimer(0.12), SceneTreeTimer.SignalName.Timeout);
                Check(grassSprite.Transform == idleTransform, "Idle grass must stay completely still.");
                AttackDamageRules.Hit(grass, 1, AttackKind.Pickaxe, player);
                await Frames();
                Check(grassSprite.Transform != idleTransform, "Static grass must still react to a hit.");
                Check(GetChildren().OfType<FragmentBurst>().Any(b => b.Name.ToString().Contains("LeafBurst") && !b.Radial), "Grass hit leaves missing.");
                AttackDamageRules.Hit(grass, 1000, AttackKind.Pickaxe, player);
                Check(GetChildren().OfType<CoinPickup>().Count() == before + 1, "Grass must drop exactly one coin.");
                AttackDamageRules.Hit(grass, 1000, AttackKind.Pickaxe, player);
                Check(GetChildren().OfType<CoinPickup>().Count() == before + 1, "Repeated lethal damage duplicated a grass drop.");
                await Frames();
            }
            var config = GD.Load<RandomSpawnConfig>("res://Resources/World/Generation/Region1RandomSpawnConfig.tres");
            Check(config.Pools[0].InitialCount == 81 && config.Pools[0].SpawnRatePerMinute == 12 && config.Pools[0].MaximumAlive == 135,
                "Stone opening density or refill rate is wrong.");
            Check(config.Pools[2].InitialCount == 96 && config.Pools[2].MaximumAlive == 96 && config.Pools[2].Entries.Count == 3,
                "Grass opening density or spawn pool is wrong.");
            Check(config.Pools[1].InitialCount == 2, "Initial enemy population must be halved.");
            await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);
            Check(!GetChildren().OfType<FragmentBurst>().Any(), "Debris did not clean itself up.");
            GD.Print($"MEADOW_COMBAT_FEEDBACK_TEST_PASSED ({_checks} checks)");
            foreach (Node item in GetChildren()) item.QueueFree();
            await Frames(); GetTree().Quit();
        }
        catch (Exception exception) { GD.PushError(exception.ToString()); GetTree().Quit(1); }
    }
}


