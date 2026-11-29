using System;
using System.Threading.Tasks;
using System.Linq;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Enemies;
using MinerMouse.Player;

namespace MinerMouse.Tests;

public partial class Scene1EnemiesTest : Node2D
{
    private int _checks;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++;
    }
    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    public override async void _Ready()
    {
        try
        {
            GetNode<GameManager>("/root/GameManager").ResetRun();
            var player = GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>();
            AddChild(player);
            player.SetPhysicsProcess(false);
            string[] names = { "ForestMushroom", "ForestMandrake", "ForestTreant", "ForestSpider", "ForestVenomSpider",
                "ForestRedSlime", "ForestGreenSlime", "ForestPurpleSlime", "ForestBee", "ForestQueenBee" };
            foreach (string name in names)
            {
                var packed = GD.Load<PackedScene>($"res://Scenes/Gameplay/Enemy/Scene1/{name}.tscn");
                Check(packed is not null, $"Missing scene {name}");
                var enemy = packed!.Instantiate<SimpleEnemy>();
                enemy.Position = new Vector2(500, 0);
                AddChild(enemy);
                enemy.SetPhysicsProcess(false);
                Check(enemy.IsAlive && enemy.CurrentHealth == enemy.Config!.MaxHealth, $"Health initialization: {name}");
                Check(enemy.TargetingProfile is not null && enemy.MovementProfile is not null && enemy.AttackProfiles.Count == 1,
                    $"Incomplete AI resources: {name}");
                var sprite = enemy.GetNode<Sprite2D>("VisualRoot/Sprite");
                Check(sprite.Texture is not null && sprite.Texture.ResourcePath.Contains("场景1 森林"), $"Wrong artwork: {name}");
                Check(!enemy.GetNode<Polygon2D>("VisualRoot/PlaceholderVisual").Visible, $"Placeholder visible: {name}");
                Check(enemy.GetNodeOrNull<Node>("WorldDepthSorter") is not null && enemy.GetNodeOrNull<Node>("CoinDropper") is not null,
                    $"Missing template components: {name}");
                var second = packed.Instantiate<SimpleEnemy>();
                Check(enemy.Config != second.Config, $"Config is shared across instances: {name}");
                second.Free();
                enemy.MovementMode = EnemyMovementMode.Direct;
                enemy.MovementProfile!.ApplyMovement(enemy, player, 500, Vector2.Left, 0.1f);
                Check(enemy.Velocity.X < 0, $"Enemy does not approach player: {name}");
                foreach (Node child in GetChildren()) if (child is EnemyProjectile) child.QueueFree();
                enemy.Position = new Vector2(enemy.AttackProfiles[0] is RangedAttackProfile ? 250 : 30, 0);
                await Frames(2);
                float before = player.CurrentHealth;
                var profile = enemy.AttackProfiles[0];
                Check(profile.TryAttack(enemy, player, enemy.Position.Length(), Vector2.Left), $"Attack failed: {name}");
                if (profile is RangedAttackProfile ranged)
                {
                    Check(enemy.GetNodeOrNull<MinerMouse.Rendering.RangedAttackWindup>("RangedWindup") is not null,
                        "Ranged attack did not start a windup.");
                    Check(!GetChildren().OfType<EnemyProjectile>().Any(p => !p.IsQueuedForDeletion()), "Ranged attack fired before its windup.");
                    await ToSignal(GetTree().CreateTimer(ranged.WindupSeconds + 0.06), SceneTreeTimer.SignalName.Timeout);
                    int found = 0;
                    foreach (Node child in GetChildren())
                    {
                        if (child is not EnemyProjectile projectile) continue;
                        found++;
                        Check(projectile.GetNode<Sprite2D>("Sprite").Texture is not null, "Projectile artwork missing");
                        // Advance an emitted projectile into the player's body to verify real collision damage.
                        projectile.Position = player.Position;
                        projectile.SetPhysicsProcess(false);
                    }
                    Check(found == ranged.ProjectileCount, $"Wrong projectile count: {name}");
                    await Frames(3);
                }
                Check(player.CurrentHealth < before, $"Player takes no damage: {name}");
                player.Heal(1000);
                float health = enemy.CurrentHealth;
                enemy.TakeDamage(new DamageInfo(10, Vector2.Zero, Vector2.Zero, player));
                Check(enemy.CurrentHealth < health, $"Enemy cannot receive damage: {name}");
                enemy.GetNode("CoinDropper").Set("MinimumCount", 0);
                enemy.GetNode("CoinDropper").Set("MaximumCount", 0);
                enemy.TakeDamage(new DamageInfo(1000, Vector2.Zero, Vector2.Zero, player));
                Check(!enemy.IsAlive, $"Enemy cannot die: {name}");
                foreach (Node child in GetChildren()) if (child is EnemyProjectile) child.QueueFree();
                await Frames(2);
            }
            foreach (Node child in GetChildren()) child.QueueFree();
            await Frames(3);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GD.Print($"SCENE1_ENEMIES_TEST_PASSED ({_checks} checks): artwork, resources, movement, attacks, projectiles, damage, death");
            GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }
}
