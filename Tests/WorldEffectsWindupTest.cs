using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using MinerMouse.Autoload;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.Rendering;
using MinerMouse.World;
using MinerMouse.Combat;

namespace MinerMouse.Tests;

public partial class WorldEffectsWindupTest : Node2D
{
    private int _checks;
    private void Check(bool value, string message) { if (!value) throw new Exception(message); _checks++; }
    private async Task Wait(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    private T Spawn<T>(string path, Vector2 position) where T : Node2D
    { var item = GD.Load<PackedScene>(path).Instantiate<T>(); item.Position = position; AddChild(item); return item; }
    public override async void _Ready()
    {
        try
        {
            GetNode<GameManager>("/root/GameManager").ResetRun();
            var player = Spawn<PlayerController>("res://Scenes/Gameplay/Player.tscn", new Vector2(-1000, 0));
            player.SetPhysicsProcess(false);
            var rock = Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/CommonRockA.tscn", new Vector2(0, 500));
            var shadow = rock.GetNode<ArtworkShadow>("GroundShadow");
            var source = rock.GetNode<Sprite2D>("Sprite2D");
            var copy = shadow.GetChild<Sprite2D>(0);
            Check(copy.Transform.X.IsEqualApprox(source.Transform.X) && copy.Transform.Y.IsEqualApprox(source.Transform.Y),
                "Silhouette must retain both original dimensions rather than being flattened.");
            Check(copy.Position.Y > source.Position.Y && shadow.Modulate.R == 0 && shadow.Modulate.A < 1,
                "Silhouette must be black, translucent and offset below the source.");
            var burst = FragmentBurst.Spawn(rock, Vector2.Right, true);
            Check(burst.TextureVariantCount == 6 && burst.ParticleCount == 28, "Stone destruction must mix six textured shard shapes.");
            var grass = Spawn<GrassClump>("res://Scenes/Gameplay/Grass/Scene1/GrassB.tscn", new Vector2(200, 500));
            var leaves = FragmentBurst.Spawn(grass, Vector2.Right, true, true);
            Check(leaves.TextureVariantCount == 6 && leaves.ParticleCount == 72, "Grass destruction must mix six leaf shapes.");
            var bee = Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestBee.tscn", new Vector2(400, 500));
            bee.SetPhysicsProcess(false);
            var oval = bee.GetNode("GroundShadow").GetChild<Polygon2D>(0).Polygon;
            float width = oval.Max(p => p.X) - oval.Min(p => p.X), height = oval.Max(p => p.Y) - oval.Min(p => p.Y);
            Check(height / width > 0.4f && oval.Min(p => p.Y) - WorldVisualPresentation.GetArtworkBounds(bee).End.Y > 6, "Bee shadow is too flat or too close to its body.");

            var a = Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestPurpleSlime.tscn", new Vector2(500, 0));
            var b = Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestPurpleSlime.tscn", new Vector2(800, 0));
            a.SetPhysicsProcess(false); b.SetPhysicsProcess(false);
            var profile = (RangedAttackProfile)a.AttackProfiles[0];
            b.AttackProfiles.Clear(); b.AttackProfiles.Add(profile);
            Check(profile.ProjectileScene!.ResourcePath.Contains("PurpleOrb"), "Purple slime must fire its own purple orb scene.");
            Check(profile.TryAttack(a, player, 500, Vector2.Left) && profile.TryAttack(b, player, 500, Vector2.Left),
                "Shared attack resource must permit independent windups.");
            Check(!GetChildren().OfType<EnemyProjectile>().Any(), "Projectiles appeared before charging.");
            Check(!profile.TryAttack(a, player, 500, Vector2.Left), "One enemy started overlapping windups.");
            a._PhysicsProcess(0.016);
            Check(a.Velocity.IsZeroApprox(), "Charging enemy did not stop moving.");
            await Wait(profile.WindupSeconds * 0.4f);
            Check(!GetChildren().OfType<EnemyProjectile>().Any(), "Windup released projectiles too early.");
            b.TakeDamage(new DamageInfo(10000, Vector2.Zero, Vector2.Zero, null));
            await Wait(profile.WindupSeconds + 0.06f);
            var shots = GetChildren().OfType<EnemyProjectile>().ToArray();
            Check(shots.Length == profile.ProjectileCount, "Dead caster fired or surviving caster failed to fire exactly one volley.");
            Check(a.GetNodeOrNull<RangedAttackWindup>("RangedWindup") is null, "Windup did not clean itself up.");
            Check(shots.All(s => s.GetNode<Sprite2D>("Sprite").Texture.ResourcePath.EndsWith("PurpleOrb.png")), "Wrong projectile visual after charging.");
            var shot = shots[0]; shot.SetPhysicsProcess(false);
            Vector2 original = shot.GetNode<Sprite2D>("Sprite").Scale;
            shot._Process(0.04);
            Check(shot.GetNode<Sprite2D>("Sprite").Scale != original, "Projectile visibility pulse is missing.");
            var seed = Spawn<EnemyProjectile>("res://Scenes/Gameplay/Enemy/Scene1/ForestSeedProjectile.tscn", new Vector2(0, 1000));
            seed.SetPhysicsProcess(false);
            Check(seed.FlashGreenYellow && !seed.PulseVisual, "Green seed should use flashing rather than a halo.");
            var flashMaterial = (ShaderMaterial)seed.GetNode<Sprite2D>("Sprite").Material;
            seed._Process(0);
            float phase = flashMaterial.GetShaderParameter("yellow").AsSingle();
            seed._Process(0.18);
            Check(flashMaterial.GetShaderParameter("yellow").AsSingle() != phase, "Green/yellow projectile colors do not alternate.");
            await Wait(0.4f);
            Check(!IsInstanceValid(burst) && !IsInstanceValid(leaves), "Texture debris leaked past its lifetime.");
            foreach (Node child in GetChildren()) child.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GD.Print($"WORLD_EFFECTS_WINDUP_TEST_PASSED ({_checks} checks)");
            GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }
}

